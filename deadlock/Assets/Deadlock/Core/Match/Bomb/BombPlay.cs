using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public static class BombPlayRules
    {
        /// <summary>Lugar do jogador na partida.</summary>
        public const int Human = 0;
    }

    /// <summary>Partida em rodadas (Bomba ou Eliminação) dentro da simulação: monta as rodadas, avisa quedas à regra e entrega as ordens aos bots.</summary>
    public sealed class BombPlay
    {
        private const int Human = BombPlayRules.Human;
        /// <summary>Quanto à frente o jogador põe a bomba, em metros.</summary>
        private const float Place = 0.55f;
        /// <summary>Segundos olhando a própria queda, e a do aliado assistido, antes de passar a outro.</summary>
        private const float FallView = 2, LossView = 1.5f;
        /// <summary>Mais rápido que isto não é estar parado.</summary>
        private const float Still = 0.2f;
        private static bool Reach(Vec3 a, Vec3 b, float r) => Vec3.Flat(a, b) <= r && MathF.Abs(a.Y - b.Y) < 1;

        public BombMatch Rules { get; }
        /// <summary>Cópia da escolha do jogador; o fogo amigo pode mudar no meio da partida.</summary>
        public RoundConfig Config { get; }
        /// <summary>Números da partida para o placar.</summary>
        public Tally Tally { get; }
        /// <summary>Meio de cada ponto.</summary>
        public BySite<Vec3> Sites { get; }
        public Arena Arena { get; }
        private readonly MatchWorld _w;
        /// <summary>Ordens da Bomba; nula na Eliminação, em que os bots só caçam.</summary>
        private readonly Tactics _tactics;
        /// <summary>Bases da Eliminação, sorteadas uma vez: a do ataque e a da defesa.</summary>
        private readonly Vec3 _attackBase, _defenseBase;
        private readonly List<ITargetView> _prey = new List<ITargetView>();
        /// <summary>Quem está em campo nesta rodada, por lugar na partida.</summary>
        private readonly Dictionary<int, ITargetView> _bodies = new Dictionary<int, ITargetView>();
        /// <summary>Lugar na partida de cada corpo, inclusive de quem já caiu.</summary>
        private readonly Dictionary<int, int> _seats = new Dictionary<int, int>();
        private readonly List<Bot> _bots = new List<Bot>();
        /// <summary>Aliado que o jogador caído assiste, ou nulo.</summary>
        public Enemy Watching { get; private set; }
        /// <summary>Segundos desde que o jogador caiu.</summary>
        public float DownFor { get; private set; }
        private float _switchIn, _yaw;
        private bool _clicked;
        /// <summary>Rumo em que o jogador nasceu nesta rodada, até a mira dele receber.</summary>
        private float? _facing;
        private readonly List<Enemy> _view = new List<Enemy>();

        public BombPlay(RoundConfig config, MatchWorld w)
        {
            _w = w;
            Config = config is BombConfig b ? b.Clone() : (RoundConfig)((EliminationConfig)config).Clone();
            Rules = new BombMatch(w.Rng, config.Side, Config);
            Tally = new Tally(Config.SizeOf(0), Config.SizeOf(1));
            if (Rules.HasBomb)
            {
                Arena = ArenaRules.Get(w.Level.Id) ?? throw new ArgumentException($"Cenário sem pontos de bomba: {w.Level.Id}");
                Sites = new BySite<Vec3>(Arena.Sites.A.Center, Arena.Sites.B.Center);
                _tactics = new Tactics(w, Rules, Arena, config.Skill);
            }
            else (_attackBase, _defenseBase) = SpawnsRules.PickBases(w.Nav, w.Phys, w.Rng);
            if (config.Watch) w.Bench();
            Relay();
        }

        public bool FriendlyFire => Config.FriendlyFire;
        /// <summary>Participante dono de um corpo, ou nulo.</summary>
        public int? MemberOf(int body) => _seats.TryGetValue(body, out int id) ? id : (int?)null;
        public ITargetView BodyOf(int id) => _bodies.TryGetValue(id, out ITargetView b) ? b : null;

        public Vec3? Goal(Enemy e)
        {
            foreach (Bot b in _bots) if (b.Body == e) return _tactics != null ? _tactics.Goal(e, b) : Hunt(e);
            return null;
        }

        /// <summary>Sem pontos para atacar ou defender: vai atrás da briga, com uma ideia vaga de onde ela está.</summary>
        private Vec3? Hunt(Enemy e)
        {
            if (Rules.Phase != Phase.Live) return null;
            _prey.Clear();
            foreach (ITargetView t in _w.Targets) if (t.Team != e.Team) _prey.Add(t);
            if (_prey.Count > 0 && _w.Rng.Next() < 0.8) return SpawnsRules.Near(_w.Nav, _w.Rng, _w.Rng.Pick(_prey).Pos, 13);
            for (int i = 0; i < 8; i++)
            {
                Vec3 p = _w.Nav.Point(_w.Nav.Open[_w.Rng.Int(0, _w.Nav.Open.Length - 1)]);
                float d = Vec3.Flat(p, e.Pos);
                if (d > 12 && d < 60) return p;
            }
            return null;
        }

        public void Fell(ITargetView victim, Author by, bool head)
        {
            if (!_seats.TryGetValue(victim.Id, out int id) || BodyOf(id) != victim) return;
            int? killer = by.Who == victim ? null : MemberOf(by.Who.Id);
            Remove(id);
            Tally.Kill(killer, id, head, Rules);
            Rules.Kill(killer, id, victim.Pos);
            _tactics?.Fell(id);
            _w.Emit(new Kill { By = killer, Victim = id, Weapon = by.Weapon, Head = head });
        }

        /// <summary>Vitrine do jogador: tudo o que existe, com o motivo do que não dá para levar agora.</summary>
        public List<Offer> Offers
        {
            get
            {
                var list = new List<Offer>();
                foreach (Purchase p in ArsenalRules.Catalog) if (Rules.HasBomb || p.Id != BombRules.Kit) list.Add(new Offer(p.Id, p.Price, Refuse(p)));
                return list;
            }
        }
        private Refusal Refuse(Purchase p)
        {
            Fighter m = Rules.Members[Human];
            if (Rules.Phase != Phase.Buy || Config.Watch) return Refusal.Closed;
            Refusal r = ArsenalRules.Unfit(p.Id, m.Items, Rules.SideOf(m.Team));
            return r != Refusal.None ? r : p.Price > Rules.Money(Human) ? Refusal.Money : Refusal.None;
        }
        /// <summary>O jogador compra e já veste. Falso se não pôde.</summary>
        public bool Purchase(string id)
        {
            foreach (Purchase p in ArsenalRules.Catalog)
            {
                if (p.Id != id || (!Rules.HasBomb && id == BombRules.Kit)) continue;
                if (Refuse(p) != Refusal.None || !Rules.Buy(Human, id, p.Price)) return false;
                _w.Equip(ArsenalRules.Outfit(Rules.Members[Human].Items));
                return true;
            }
            return false;
        }

        /// <summary>Um bot gastou uma granada.</summary>
        public void Spend(int body, string item) { if (_seats.TryGetValue(body, out int id)) Rules.Use(id, item); }
        public void Spend(int body, GrenadeId item) => Spend(body, Names.Of(item));

        /// <summary>O que o jogador pode fazer com a bomba de onde está.</summary>
        public ActKind Chance
        {
            get
            {
                ISafeTarget me = _w.Me;
                Bomb bomb = Rules.Bomb;
                BombAction? act = Rules.Action;
                if (BodyOf(Human) != me || (act != null && act.Value.By != Human)) return ActKind.None;
                if (bomb.State == BombState.Carried) return Rules.Phase == Phase.Live && bomb.By == Human && ArenaRules.SiteAt(Arena, me.Pos) != Site.None ? ActKind.Plant : ActKind.None;
                return bomb.State == BombState.Planted && Rules.Phase == Phase.Planted && Rules.SideOf(me.Team) == Side.Defense && Reach(me.Pos, bomb.At, BombRules.DefuseRange) ? ActKind.Defuse : ActKind.None;
            }
        }

        /// <summary>Comandos que valem agora: na compra ninguém sai do lugar nem atira, e quem planta ou desarma está com as mãos ocupadas.</summary>
        public PlayerInput Limit(PlayerInput input)
        {
            bool buying = Rules.Phase == Phase.Buy, busy = input.Interact && Chance != ActKind.None;
            if (!buying && !busy) return input;
            PlayerInput q = input.Clone();
            q.Right = q.Forward = 0;
            q.Jump = q.Sprint = q.Fire = q.FireTap = q.Quick = q.Butt = false;
            if (busy) { q.Aim = q.AimTap = q.Interact = q.Reload = q.Inspect = false; q.Slot = SlotPick.None; }
            // Ações de um toque já foram entregues na cópia.
            input.Slot = SlotPick.None;
            input.Reload = input.Inspect = input.Quick = false;
            return q;
        }

        /// <summary>Chão logo à frente do jogador, ou sob ele se houver algo no caminho.</summary>
        private Vec3 Ahead()
        {
            Vec3 p = _w.Me.Pos, at = new Vec3(p.X - MathF.Sin(_yaw) * Place, p.Y, p.Z - MathF.Cos(_yaw) * Place), up = new Vec3(0, 0.3f, 0);
            return _w.Phys.Clear(p + up, at + up, G.Solid) ? at : p;
        }

        /// <summary>Recolher ao passar; plantar e desarmar com o botão apertado.</summary>
        private void Act(PlayerInput input)
        {
            ISafeTarget me = _w.Me;
            Bomb bomb = Rules.Bomb;
            if (BodyOf(Human) != me) return;
            if (bomb.State == BombState.Dropped && Reach(me.Pos, bomb.At, float.PositiveInfinity)) Rules.Pickup(Human, Vec3.Flat(me.Pos, bomb.At));
            ActKind what = input.Interact ? Chance : ActKind.None;
            bool still = me.Vel.Length < Still;
            if (what == ActKind.Plant) Rules.Plant(Human, ArenaRules.SiteAt(Arena, me.Pos), Ahead(), still);
            else if (what == ActKind.Defuse) Rules.Defuse(Human, Vec3.Flat(me.Pos, bomb.At), still);
            else Rules.Release(Human);
        }

        /// <summary>Caído, o jogador acompanha um aliado; atirar passa ao próximo e mirar volta ao anterior.</summary>
        private void Spectate(float dt, PlayerInput input)
        {
            ISafeTarget me = _w.Me;
            if (me.Alive) { Watching = null; DownFor = 0; _switchIn = FallView; _clicked = true; return; }
            DownFor += dt;
            bool watched = Watching != null && Watching.Alive;
            if (!watched) _switchIn -= dt;
            bool click = input.Fire || input.Aim, fresh = click && !_clicked;
            _clicked = click;
            if (!fresh && (watched || _switchIn > 0)) return;
            _view.Clear();
            foreach (Bot b in _bots) if (Config.Watch || b.Team == me.Team) _view.Add(b.Body);
            if (_view.Count == 0) return;
            int at = Watching != null ? _view.IndexOf(Watching) : -1;
            Vec3 from = Watching != null ? Watching.Pos : me.Pos;
            Enemy next = _view[0];
            // Quem estava na tela caiu, ou ainda não havia ninguém: o mais perto.
            if (at >= 0) next = _view[(at + (input.Fire ? 1 : _view.Count - 1)) % _view.Count];
            else foreach (Enemy q in _view) if (Vec3.Flat(q.Pos, from) < Vec3.Flat(next.Pos, from)) next = q;
            if (next == Watching) return;
            Watching = next;
            _switchIn = LossView;
            input.Yaw = next.Yaw;
            input.Pitch = -0.15f;
        }

        public void Update(float dt, PlayerInput input)
        {
            Rules.Update(dt);
            Relay();
            if (_facing != null)
            {
                // A mira é da entrada: sem isto o jogador nasceria olhando para onde olhava antes.
                input.Yaw = _facing.Value;
                input.Pitch = 0;
                _facing = null;
                _w.Emit(new PlayerSpawn());
            }
            _yaw = input.Yaw;
            Act(input);
            Spectate(dt, input);
            Bomb bomb = Rules.Bomb;
            if (_tactics == null) return;
            _tactics.Carrier = bomb.State == BombState.Carried ? BodyOf(bomb.By) : null;
            _tactics.Update(dt, _bots);
        }

        private void Relay() { foreach (SimEvent e in Rules.Drain()) { React(e); _w.Emit(e); } }

        private void React(SimEvent e)
        {
            Tally.On(e, Rules);
            switch (e)
            {
                case BombExploded x: _w.Explode(x.At); break;
                case BombRound _: Deploy(); break;
                case BombPhase p when p.Phase == Phase.Live:
                    foreach (ITargetView b in _bodies.Values) ((ISafeTarget)b).Safe = false;
                    _tactics?.Go(_bots);
                    break;
                case BombMatchEnd _: _w.Finish(); break;
            }
        }

        private void Remove(int id)
        {
            ITargetView body = BodyOf(id);
            _bodies.Remove(id);
            for (int i = _bots.Count - 1; i >= 0; i--) if (_bots[i].Id == id) _bots.RemoveAt(i);
            if (body != null) _w.Targets.Remove(body);
        }

        /// <summary>Nova rodada: sai quem sobrou, os bots compram e todos nascem protegidos na base do seu lado.</summary>
        private void Deploy()
        {
            foreach (Bot b in _bots) b.Body.Die(_w.Phys);
            foreach (int id in new List<int>(_bodies.Keys)) Remove(id);
            _seats.Clear();
            for (int team = 0; team < 2; team++) Enter(team);
            _tactics?.Plan(_bots);
        }

        private void Enter(int team)
        {
            Side side = Rules.SideOf(team);
            List<Vec3> spots; float yaw;
            if (Arena != null)
            {
                Area home = Arena.Bases[side], a = Arena.Sites.A, b = Arena.Sites.B;
                spots = ArenaRules.BaseSpots(_w.Nav, _w.Rng, home, Rules.TeamSize(team));
                // De frente para o meio do mapa.
                yaw = MathF.Atan2(-((a.X0 + b.X1) / 2 - (home.X0 + home.X1) / 2), -((a.Z0 + b.Z1) / 2 - (home.Z0 + home.Z1) / 2));
            }
            else
            {
                Vec3 mine = side == Side.Attack ? _attackBase : _defenseBase, theirs = side == Side.Attack ? _defenseBase : _attackBase;
                spots = SpawnsRules.Around(_w.Nav, _w.Phys, _w.Rng, mine, new[] { theirs }, Rules.TeamSize(team));
                yaw = SpawnsRules.OpenYaw(_w.Phys, mine);
            }
            int seat = 0;
            foreach (Fighter f in Rules.Members)
            {
                if (f.Team != team) continue;
                Vec3 at = spots[seat];
                ISafeTarget body;
                if (f.Id == Human && !Config.Watch)
                {
                    _w.Equip(ArsenalRules.Outfit(f.Items));
                    _w.Revive(at, yaw);
                    _facing = yaw;
                    body = _w.Me;
                    _w.Targets.Add(body);
                }
                else
                {
                    foreach (Purchase p in ArsenalRules.Shopping(seat, Rules.Money(f.Id), f.Items, side, _w.Level.Difficulty.Doctrine != null)) Rules.Buy(f.Id, p.Id, p.Price);
                    EnemyDef def = ArsenalRules.FighterDef(f.Items, Rules.Squads[team]);
                    Enemy e = _w.Spawn(new EnemySpawn { Kind = def.Kind, P = at, Yaw = yaw }, team, def);
                    e.Nades.Set(ArsenalRules.Outfit(f.Items).Grenades);
                    _bots.Add(new Bot(f.Id, team, e));
                    body = e;
                }
                body.Safe = true;
                _bodies[f.Id] = body;
                _seats[body.Id] = f.Id;
                seat++;
            }
        }
    }
}
