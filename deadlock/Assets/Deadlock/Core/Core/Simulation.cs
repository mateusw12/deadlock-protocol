using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public static class SimulationRules
    {
        public const float FixedDt = 1f / 60f;
        /// <summary>Segundos até um item recolhido voltar, só na Partida Livre.</summary>
        public const float Restock = 30;
        /// <summary>Id da bomba do ponto como autora: não é de ninguém e fere os dois times.</summary>
        public const int BombId = -100;
    }

    /// <summary>Partida em rede: quem joga além do primeiro e com o quê.</summary>
    public sealed class NetCrew
    {
        public IReadOnlyList<Crew> Crew;
        public IReadOnlyList<Loadout> Loadouts;
        /// <summary>No aparelho de quem joga: a posição dela na lista do servidor.</summary>
        public int? Index;
    }

    /// <summary>A pessoa vista pelos outros. Posição e velocidade são as do corpo; o resto muda em momentos certos do passo.</summary>
    public sealed class Me : ISafeTarget
    {
        private readonly Player _player;
        internal Me(int id, int team, Player player) { Id = id; Team = team; _player = player; EyeY = player.EyeY; }
        public int Id { get; }
        public int Team { get; }
        public Vec3 Pos => _player.Pos;
        public Vec3 Vel => _player.Vel;
        public float EyeY { get; private set; }
        public bool Crouched { get; private set; }
        public bool Alive { get; private set; } = true;
        public bool Safe { get; set; }
        internal void Sync() { EyeY = _player.EyeY; Crouched = _player.Crouched; Alive = _player.Alive; }
    }

    /// <summary>Uma pessoa na partida e o que só interessa a ela.</summary>
    public sealed class Human
    {
        public int Crew { get; internal set; }
        public Player Player { get; internal set; }
        /// <summary>Segundos até poder marcar de novo.</summary>
        internal float CallIn;
        /// <summary>Ela como alvo e como autora.</summary>
        public Me Me { get; internal set; }
        public int Kills;
        /// <summary>Porta ou esteira ao alcance; NearUse é o aviso em texto.</summary>
        public UseHint NearHint { get; internal set; }
        public string NearUse => FixturesRules.Text(NearHint);
        /// <summary>Arma no chão que a tecla de usar pega agora; NearSwap é verdadeiro se outra fica no lugar.</summary>
        public DroppedGun NearGun { get; internal set; }
        public bool NearSwap { get; internal set; }
        /// <summary>Objeto nas mãos e o que a tecla de usar pega agora.</summary>
        public Carried Carry { get; internal set; }
        public LooseItem NearThing { get; internal set; }
        internal bool UseHeld, TookGun;
        internal float EmptyFor;
        /// <summary>Só na partida livre.</summary>
        public FreeShop Shop { get; internal set; }
        public Action<SimEvent> Emit { get; internal set; }
    }

    /// <summary>Regras de uma partida, sem render, áudio ou motor. Roda igual no jogo, nos testes e em servidor.</summary>
    public partial class Simulation
    {
        private const float PickupRange = 1.1f;
        /// <summary>Faca acertando corpo ou parede só chama quem está ao lado.</summary>
        private const float BladeNoise = 3;
        private const float RicochetRange = 30;
        /// <summary>Quique e chiado da fumaça chamam quem está perto; explosão e clarão, bem além da audição normal.</summary>
        private const float BounceNoise = 9, SmokeNoise = 12, BurstLoud = 1.6f;
        /// <summary>Linhas de um golpe, da mira para fora, em frações da abertura: vale o primeiro inimigo encontrado.</summary>
        private static readonly (float x, float y)[] Sweep = { (0, 0), (0.5f, 0), (-0.5f, 0), (0, -0.4f), (0, 0.4f), (1, 0), (-1, 0), (0.8f, -0.5f), (-0.8f, -0.5f), (0, -0.8f) };

        private sealed class SiteBomb : ITargetView
        {
            public int Id => SimulationRules.BombId; public int Team => Teams.Rival; public Vec3 Pos => Vec3.Zero; public float EyeY => 0; public Vec3 Vel => Vec3.Zero;
            public bool Crouched => false; public bool Alive => false; public bool Safe => false;
        }
        private static readonly Author BombAuthor = new Author(new SiteBomb(), CauseId.BombSite);

        private struct Wound { public int Id; public float Dmg; public bool Head; public Vec3 P; }

        public LevelDef Level { get; }
        public IPhysicsWorld Phys { get; }
        public NavGrid Nav { get; }
        /// <summary>Sozinho, só a primeira posição existe.</summary>
        public readonly List<Human> Humans = new List<Human>();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public GrenadeSystem Grenades { get; }
        public Fixtures Fixtures { get; }
        public Drops Drops { get; }
        private int _round;
        public Climate Climate { get; }
        public Rng Rng { get; }
        public readonly bool[] PickupsTaken;
        /// <summary>Instante em que cada item recolhido volta.</summary>
        private readonly double[] _restockAt;
        /// <summary>Só na Partida Livre. Em rede, o cliente põe aqui a cópia do placar.</summary>
        public IMatchState Match;
        private readonly TeamMatch _rules;
        /// <summary>Só nos modos em rodadas (Bomba e Eliminação; ver Bomb.Rules.HasBomb).</summary>
        public BombPlay Bomb { get; }
        public SimStatus Status { get; protected set; } = SimStatus.Running;
        private double _time;
        public float Time => (float)_time;
        private List<SimEvent> _events = new List<SimEvent>(), _spare = new List<SimEvent>();
        /// <summary>De quem é cada evento da fila; -1 é de todos, e -2 para baixo, de todos menos aquela pessoa, que já o viu.</summary>
        private List<int> _owners = new List<int>(), _spareOwners = new List<int>();
        /// <summary>Quem lançou cada granada no ar.</summary>
        private readonly Dictionary<int, ITargetView> _throwers = new Dictionary<int, ITargetView>();
        private readonly AIContext _ctx;
        private readonly List<ITargetView> _targets = new List<ITargetView>();
        private readonly List<Player> _walkers = new List<Player>();
        private readonly List<Wound> _wounds = new List<Wound>();
        private readonly int _seed;
        private readonly NetCrew _net;
        private readonly Action<SimEvent> _emit;
        private readonly PlayerInput[] _one = new PlayerInput[1];
        private PlayerInput[] _acts;
        private readonly BotSkill _skill;

        /// <param name="mode">Um ModeConfig (MatchConfig, ConquestConfig, FreeForAllConfig, BombConfig, EliminationConfig) ou nulo para um cenário solto, sem regra de fim (testes).</param>
        /// <param name="physics">Outro motor no lugar do ManagedPhysics.</param>
        public Simulation(LevelDef level, Loadout loadout, int seed = 1, ModeConfig mode = null, NetCrew net = null, Func<LevelDef, IPhysicsWorld> physics = null)
        {
            Level = level; _seed = seed; _net = net; _skill = mode?.Skill ?? BotSkill.Easy;
            _emit = e => Emit(e);
            Rng = new Rng(seed);
            Phys = physics != null ? physics(level) : new ManagedPhysics(level);
            Nav = new NavGrid(Phys, level);
            Fixtures = new Fixtures(Phys, level, Rng, _emit) { Puff = PuffCloud };
            Climate = new Climate(Phys, level, mode != null ? mode.Sky : Sky.Clear, seed);
            var crew = net?.Crew ?? ScoreboardRules.Solo;
            for (int i = 0; i < crew.Count; i++)
            {
                int who = i, id = Teams.PlayerId - i;
                var gear = net != null && i < net.Loadouts.Count ? net.Loadouts[i] : loadout;
                // Sem compra, o visor vem de fábrica.
                if (mode == null && net == null) { gear = gear.Clone(); gear.Nvg = true; }
                var p = new Player(Phys, level, gear, crew[i].Team, id) { Climate = Climate };
                Humans.Add(new Human { Crew = i, Player = p, Me = new Me(id, crew[i].Team, p), Shop = net != null || mode is MatchConfig ? new FreeShop(p) : null, Emit = e => Emit(e, who) });
                _targets.Add(Humans[i].Me); _walkers.Add(p);
            }
            _acts = new PlayerInput[Humans.Count];
            Grenades = new GrenadeSystem(Phys, level);
            PickupsTaken = new bool[level.Pickups.Count];
            _restockAt = new double[level.Pickups.Count];
            _ctx = new AIContext
            {
                Phys = Phys, Nav = Nav, Rng = Rng, Level = level, Climate = Climate, Lamps = Fixtures, Others = Enemies, Grenades = Grenades, Emit = _emit, Targets = _targets,
                Hurt = (id, a, head, from, at, dir, by) =>
                {
                    var author = new Author(by, by.Def.Weapon);
                    var h = HumanOf(id);
                    if (h != null) HurtPlayer(h, a, from, at, dir, author, 0, at, h.Player.IsHead(at)); else HurtEnemy(id, a, head, at, dir, false, author);
                },
                Heard = by => { by.Safe = false; Noise(by, Carry(by.Def.Quiet), by.Pos); },
                Goal = e => _rules != null ? _rules.Goal(e) : Bomb?.Goal(e),
                Shoot = (Vec3 from, Vec3 dir, float max, int filter, out RayHit hit, Enemy by) => Fixtures.Shot(from, dir, max, Friendly ? filter | (by.Team == Teams.Player ? G.Ally | G.Player : G.Enemy | G.Rival) : filter, out hit, by.Def.Damage, new Author(by, by.Def.Weapon), by.Body),
                Thin = (from, to, by) => Fixtures.Thin(from, to, by.Def.Damage),
                Waits = (at, dx, dz) => Fixtures.Waits(at, dx, dz),
                Deflect = (from, dir, max, by) => Deflect(from, dir, max, by),
                Smash = (by, t, dmg) =>
                {
                    var author = new Author(by, by.Def.Weapon);
                    Vec3 from = new Vec3(by.Pos.X, by.EyeY, by.Pos.Z), at = new Vec3(t.Pos.X, t.Pos.Y + (t.Crouched ? 0.72f : 1.18f), t.Pos.Z), line = at - from, dir = line.Normalized;
                    by.Safe = false;
                    Noise(by, BladeNoise, by.Pos);
                    if (Deflect(from, dir, line.Length, by).HasValue) return;
                    var h = HumanOf(t.Id);
                    if (h != null) HurtPlayer(h, dmg, by.Pos, null, dir, author, 1.2f, at, false, true); else HurtEnemy(t.Id, dmg, false, at, dir, true, author, 0, true);
                },
                // Granada do próprio time não fere: não há por que correr dela.
                Threat = e => Grenades.Threat(new Vec3(e.Pos.X, e.EyeY, e.Pos.Z), g => Harms(_throwers.TryGetValue(g.Uid, out var who) ? who : Me, e.Team)),
                Toss = (by, id, from, v) =>
                {
                    var g = Grenades.Throw(id, new Vec3(by.Pos.X, by.EyeY, by.Pos.Z), from, v);
                    by.Safe = false;
                    _throwers[g.Uid] = by;
                    Bomb?.Spend(by.Id, id);
                    Emit(new GrenadeThrow { Id = id, Uid = g.Uid, How = ThrowKind.Long, From = from });
                },
            };
            if (mode != null)
            {
                var people = new List<ISafeTarget>(); foreach (var h in Humans) people.Add(h.Me);
                var world = new MatchWorld
                {
                    Level = level, Nav = Nav, Phys = Phys, Rng = Rng, Me = Me, People = people, Targets = _targets, Emit = Emit,
                    Spawn = SpawnBot,
                    Revive = (at, yaw, i) => { Humans[i].Player.Respawn(at, yaw); Humans[i].Me.Sync(); },
                    Finish = () => Status = SimStatus.Over,
                    Equip = o => Player.Equip(o, _emit),
                    Explode = at => { var p = new Vec3(at.X, at.Y + 0.6f, at.Z); Blast(p, BombAuthor, ShockRules.BombBlast); Noise(Me, float.PositiveInfinity, p, BurstLoud); },
                    Bench = () => { Player.Health = 0; Player.Fall(); _targets.Clear(); Me.Sync(); },
                };
                // Ponto de escolha do modo.
                switch (mode)
                {
                    case RoundConfig round: Bomb = new BombPlay(round, world); break;
                    case MatchConfig match: Match = _rules = new TeamMatch(match, world, crew); break;
                    default: throw new ArgumentException($"Modo sem regra: {mode.GetType().Name}");
                }
            }
            Drops = new Drops(Phys, level, Bomb != null ? float.PositiveInfinity : Drops.Life);
            _ctx.Drops = Drops; _ctx.Take = BotTake; _ctx.Grab = BotGrab; _ctx.Incoming = Incoming;
            Phys.Step(SimulationRules.FixedDt);
        }

        /// <summary>Quem joga neste aparelho; em rede, o servidor trata todos por Humans.</summary>
        public Player Player => Humans[0].Player;
        public Me Me => Humans[0].Me;
        public int Kills => Humans[0].Kills;
        public string NearUse => Humans[0].NearUse;
        public UseHint NearHint => Humans[0].NearHint;
        public float Accuracy => Player.Shots > 0 ? (float)Player.Hits / Player.Shots : 0;
        /// <summary>Pessoas têm número negativo; bots, o índice em Enemies.</summary>
        private Human HumanOf(int id) { int i = Teams.PlayerId - id; return id < 0 && i < Humans.Count ? Humans[i] : null; }
        private Enemy EnemyOf(int id) => id >= 0 && id < Enemies.Count ? Enemies[id] : null;

        /// <summary>Partida em times, também a que roda no servidor.</summary>
        public bool IsTeams => Match != null || Bomb != null;
        /// <summary>Regra da partida em times que roda aqui; em rede, só o servidor a tem.</summary>
        private bool InMode => _rules != null || Bomb != null;
        private bool Friendly => _rules != null ? _rules.Config.FriendlyFire || _rules.Board.Solo : Bomb != null && Bomb.Config.FriendlyFire;
        private void Fell(ITargetView who, Author by, bool head) { if (_rules != null) _rules.Fell(who, by, head); else Bomb?.Fell(who, by, head); }
        /// <summary>Quem ataca pode ferir alguém deste time.</summary>
        private bool Harms(ITargetView by, int team) => by.Id == SimulationRules.BombId || by.Team != team || Friendly;
        /// <summary>O que barra o tiro e a faca de uma pessoa.</summary>
        private int AimMask(Human h)
        {
            bool ours = h.Me.Team == Teams.Player; int mask = ours ? G.PlayerShot : G.EnemyShot;
            return Friendly ? mask | (ours ? G.Ally | G.Player : G.Enemy | G.Rival) : mask;
        }
        /// <summary>Em rede cada disparo tem sorteio próprio: quem atira o repete no aparelho dele e vê o tiro no lugar certo sem esperar a resposta.</summary>
        private Rng Dice(Human h) => _net != null ? new Rng(unchecked((_seed ^ (((_net.Index ?? h.Crew) + 1) * (int)0x9e3779b1)) + h.Player.Shots * 7919)) : Rng;

        protected void Emit(SimEvent e, int crew = -1) { _events.Add(e); _owners.Add(crew); }

        /// <summary>Inimigo posto à mão no cenário solto.</summary>
        public Enemy AddEnemy(EnemySpawn s)
        {
            var e = new Enemy(Enemies.Count, s.Clone(), Phys, Nav, Level, Rng);
            Enemies.Add(e);
            Emit(new EnemySpawned { Id = e.Id });
            return e;
        }

        private Enemy SpawnBot(EnemySpawn s, int team, EnemyDef def, int slot = -1)
        {
            var e = new Enemy(slot < 0 ? Enemies.Count : slot, s, Phys, Nav, Level, Rng, team, AttachmentRules.Fit(def, AttachmentRules.BotKit(def.Weapon, _skill, slot < 0 ? Enemies.Count : slot)));
            if (slot < 0) Enemies.Add(e); else Enemies[slot] = e;
            _targets.Add(e);
            Emit(new EnemySpawned { Id = e.Id });
            return e;
        }

        // ------------------------------------------------ passo

        /// <summary>Partida de uma pessoa só.</summary>
        public void Step(PlayerInput input) { _one[0] = input; Step(_one); }

        /// <summary>Avança um passo fixo, com a entrada de cada pessoa na ordem de Humans.</summary>
        public virtual void Step(params PlayerInput[] inputs)
        {
            if (Status != SimStatus.Running) return;
            const float dt = SimulationRules.FixedDt;
            _time += 1.0 / 60;
            Climate.Update(dt, _emit);
            // Quem planta ou desarma não anda nem atira.
            for (int i = 0; i < Humans.Count; i++) _acts[i] = Bomb != null ? Bomb.Limit(inputs[i]) : inputs[i];
            for (int i = 0; i < Humans.Count; i++)
            {
                var h = Humans[i]; var input = _acts[i];
                Trade(h, input);
                // Trocar de arma larga o objeto.
                if (h.Carry != null && h.Player.Alive && (input.Slot != SlotPick.None || input.Quick)) PutDown(h);
                if (h.Player.Alive) { h.Player.Update(dt, input, h.Emit); Tumble(h); }
                if (h.Player.Alive) { Attack(h, dt, input); Call(h, dt, input); }
                // Consumidos também por quem está caído: o clique não espera o renascimento.
                input.FireTap = input.AimTap = input.Butt = input.Call = input.Visor = false;
                inputs[i].FireTap = inputs[i].AimTap = inputs[i].Butt = inputs[i].Call = inputs[i].Visor = false;
            }
            var signals = Grenades.Update(dt);
            for (int i = 0; i < signals.Count; i++) Signal(signals[i]);
            var bursts = Fixtures.Update(dt, _walkers, Enemies, Grenades.Live);
            for (int i = 0; i < bursts.Count; i++)
            {
                var b = bursts[i];
                Emit(new GrenadeBurst { Id = GrenadeId.Frag, Uid = -1, P = b.P });
                Blast(b.P, b.By, ShockRules.FragBlast);
                Noise(b.By.Who, float.PositiveInfinity, b.P, BurstLoud);
            }
            CanisterBursts();
            if (Match != null) Restock();
            Drops.Update(dt);
            for (int i = 0; i < Humans.Count; i++)
            {
                var h = Humans[i]; var p = h.Player; var input = _acts[i];
                if (p.Alive) { Pickups(h); UseKey(h, input, inputs[i].Interact, i); EmergencyAmmo(h, dt); }
                var gun = p.Alive && !Busy(h) && h.Carry == null ? AimedGun(h) : null;
                h.NearGun = gun; h.NearSwap = gun != null && p.Slots[Player.SlotOf(gun.Def)] is WeaponState held && held.Def.Id != gun.Def.Id;
                h.NearThing = gun == null && !Busy(h) ? BestThing(h) : null;
                h.NearHint = p.Alive && gun == null && h.NearThing == null && h.Carry == null ? Fixtures.Hint(p.Pos, p.Yaw) : UseHint.None;
                h.Me.Sync();
            }
            _ctx.Time = (float)_time;
            _ctx.Friendly = Friendly;
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].Update(dt, _ctx);
            CarryHeld();
            Phys.Step(dt);
            CarryFlown(dt);
            if (_rules != null) _rules.Update(dt, inputs);
            else Bomb?.Update(dt, inputs[0]);
            // Rodada nova: o chão começa limpo.
            if (Bomb != null && Bomb.Rules.Round != _round) { _round = Bomb.Rules.Round; Drops.Clear(); CarryClear(); }
        }

        /// <summary>Entrega os eventos acumulados e esvazia a fila. A lista é reutilizada: consuma antes do próximo passo.</summary>
        public IReadOnlyList<SimEvent> Drain()
        {
            var o = _events; _events = _spare; _events.Clear(); _spare = o;
            var w = _owners; _owners = _spareOwners; _owners.Clear(); _spareOwners = w;
            return o;
        }
        /// <summary>De quem é o evento i da última entrega: -1 é de todos; -2 para baixo, de todos menos a pessoa -2 - valor.</summary>
        public int OwnerOf(int i) => i >= 0 && i < _spareOwners.Count ? _spareOwners[i] : -1;

        // ------------------------------------------------ marcação para o time

        /// <summary>Alcance da marca e de quem a ouve; quantos vão ao lugar, por quanto tempo, e a pausa entre marcas.</summary>
        private const float CallReach = 150, CallHeard = 55, CallSeconds = 20, CallPause = 1;
        private const int CallCrew = 3;
        /// <summary>Folga da mira para marcar um inimigo: cosseno de 3 graus.</summary>
        private const float CallAim = 0.9986f;

        /// <summary>Inimigo na mira e à vista: os aliados por perto vão atrás dele. Lugar: os mais próximos correm para lá.</summary>
        private void Call(Human h, float dt, PlayerInput input)
        {
            h.CallIn -= dt;
            if (!input.Call || h.CallIn > 0) return;
            var p = h.Player; Axes(p, out Vec3 f, out _, out _); Vec3 eye = p.Eye; Enemy foe = null; float best = CallAim;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Team == h.Me.Team) continue;
                var chest = new Vec3(e.Pos.X, e.Pos.Y + e.BodyHeight * 0.7f, e.Pos.Z); Vec3 d = chest - eye; float l = d.Length, k = l > 0 ? Vec3.Dot(d * (1 / l), f) : 0;
                if (l < CallReach && k > best && Phys.Clear(eye, chest, G.Sight)) { best = k; foe = e; }
            }
            var mates = Enemies.FindAll(e => e.Alive && e.Team == h.Me.Team && Vec3.Flat(e.Pos, p.Pos) < CallHeard);
            Vec3 at; int crew = 0;
            if (foe != null) { at = foe.Pos; foreach (var e in mates) { e.Hear(at, _ctx, foe, true); crew++; } }
            else
            {
                if (!Phys.Raycast(eye, f, CallReach, G.Sight, out var hit)) return;
                Vec3 spot = eye + f * MathF.Max(0, hit.Dist - 0.3f); int n = Nav.Nearest(spot, 3, 4); if (n < 0) return;
                at = Nav.Point(n); mates.Sort((a, b) => Vec3.Flat(a.Pos, at).CompareTo(Vec3.Flat(b.Pos, at)));
                foreach (var e in mates) if (crew < CallCrew && e.Answer(at, CallSeconds)) crew++;
            }
            h.CallIn = CallPause;
            Emit(new Called { By = h.Me.Id, Foe = foe?.Id ?? -1, P = at, Crew = crew });
        }

        // ------------------------------------------------ ataque de quem joga

        protected virtual void Attack(Human h, float dt, PlayerInput input)
        {
            if (h.Carry != null) { h.Player.Weapon.Forget(); Haul(h, dt, input); return; }
            var p = h.Player; bool ready = p.Switching <= 0, slash = (input.Fire || input.FireTap) && !p.Guarding, blade = p.Weapon.Def.Melee != null;
            if (p.Guarding || p.VisorBusy) p.Weapon.Forget(); else if (input.FireTap && !p.Holding) p.Weapon.Press();
            // Clique dado no fim do saque fica guardado.
            if (!p.Alive || p.VisorBusy || (!ready && (p.Holding || !blade))) return;
            if (p.Holding) { Toss(h, dt, input); return; }
            // Com escudo, o botão direito é dele; levantado, a outra mão espera.
            if (!blade) { if (!Smash(h, dt, input.Butt && !p.Guarding)) Fire(h, input.Fire && !p.Guarding); return; }
            var t = p.Melee.Update(dt, slash, (input.Aim || input.AimTap) && !p.Shield, ready);
            if (t.Start != null) { var a = p.Melee.Def[t.Start.Kind]; h.Emit(new SwingStart { Kind = t.Start.Kind, SwingSide = t.Start.Side, Seconds = a.Interval, Windup = a.Windup }); }
            if (t.Land != null) Strike(h, t.Land, p.Melee, false);
        }

        /// <summary>Coronhada: larga a recarga e, enquanto dura, a arma não atira.</summary>
        private bool Smash(Human h, float dt, bool tap)
        {
            var w = h.Player.Weapon; var t = w.Butt.Update(dt, tap, false);
            if (t.Start != null)
            {
                if (w.Reloading > 0) h.Emit(new ReloadEnd { Cut = true });
                w.Still();
                h.Me.Safe = false;
                var a = w.Butt.Attack(MeleeKind.Slash);
                h.Emit(new SwingStart { Kind = MeleeKind.Butt, SwingSide = 1, Seconds = a.Interval, Windup = a.Windup });
            }
            if (t.Land != null) Strike(h, t.Land, w.Butt, true);
            return w.Butting;
        }

        /// <summary>Puxa o pino, segura e solta a granada da mão.</summary>
        private void Toss(Human h, float dt, PlayerInput input)
        {
            var p = h.Player; var t = p.Hand.Update(dt, input.Fire || input.FireTap, input.Aim || input.AimTap);
            if (t.Pin) h.Emit(new GrenadePin { Id = p.Belt.Selected });
            if (t.Release.HasValue)
            {
                var id = p.Belt.Take();
                if (id != GrenadeId.None) { Bomb?.Rules.Use(0, Names.Of(id)); Lob(h, id, t.Release.Value); }
            }
            if (t.Done) p.Stow(h.Emit);
        }
        protected virtual void Lob(Human h, GrenadeId id, ThrowKind how)
        {
            var p = h.Player; var l = GrenadesRules.Launch(new Thrower(p.Pos, p.EyeY, p.Yaw, p.Pitch, p.Vel), how);
            var g = Grenades.Throw(id, p.Eye, l.P, l.V);
            _throwers[g.Uid] = h.Me;
            h.Emit(new GrenadeThrow { Id = id, Uid = g.Uid, How = how });
        }

        private void Signal(SimEvent s)
        {
            int uid = s is GrenadeBounce q ? q.Uid : ((GrenadeBurst)s).Uid;
            var me = _throwers.TryGetValue(uid, out var who) ? who : Me;
            Emit(s);
            if (s is GrenadeBounce b) { Noise(me, BounceNoise, b.P); return; }
            var g = (GrenadeBurst)s;
            _throwers.Remove(uid);
            if (g.Id == GrenadeId.Frag) Blast(g.P, new Author(me, GrenadeId.Frag), ShockRules.FragBlast);
            else if (g.Id == GrenadeId.Flash) Flash(g.P, me);
            bool smoke = g.Id == GrenadeId.Smoke;
            Noise(me, smoke ? SmokeNoise : float.PositiveInfinity, g.P, smoke ? 1 : BurstLoud);
        }

        private void Blast(Vec3 at, Author by, Blast b)
        {
            Fixtures.Blast(at, by);
            Hit(at, by, b);
        }
        /// <summary>O que uma explosão faz em quem está em volta.</summary>
        private void Hit(Vec3 at, Author by, Blast b)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                // Sem fogo amigo, o time de quem detonou não se fere.
                if (!e.Alive || e.Safe || !Harms(by.Who, e.Team)) continue;
                var x = GrenadesRules.Exposure(Phys, at, new Body(e.Pos, e.BodyHeight));
                // Parede inteira na frente: nem estilhaço nem sopro.
                if (x.Shown <= 0) continue;
                float dmg = GrenadesRules.BlastDamage(x.Near, b) * x.Shown, bulk = e.Def.Kind == EnemyKind.Heavy ? 0.7f : 1;
                var c = new Vec3(e.Pos.X, e.Pos.Y + e.Def.Height * 0.55f, e.Pos.Z); Vec3 dir = ShockRules.BlastDir(at, c);
                if (dmg > 0) HurtEnemy(e.Id, dmg, false, c, dir, false, by, ShockRules.ThrowSpeed(x.Near, b) * bulk);
                float s = e.Alive ? ShockRules.ShockStrength(x.Near, x.Shown, b) : 0, seconds = ShockRules.StaggerSeconds(s), v = ShockRules.ShoveSpeed(s) * bulk;
                if (seconds > 0) { e.Shove(dir.X * v, dir.Z * v, seconds); Emit(new EnemyStunned { Id = e.Id, Seconds = seconds }); }
            }
            foreach (var h in Humans) if (h.Player.Alive) BlastPlayer(h, at, by, b);
        }

        /// <summary>Dano, empurrão e atordoamento. Atrás de parede sobra só o abalo.</summary>
        private void BlastPlayer(Human h, Vec3 at, Author by, Blast b)
        {
            var p = h.Player; var x = GrenadesRules.Exposure(Phys, at, new Body(p.Pos, p.Height));
            float own = GrenadesRules.BlastDamage(x.Near, b) * x.Shown * (by.Who == h.Me ? GrenadesRules.SelfBlast : 1);
            bool covered = p.Guarding && GrenadesRules.Facing(p.Yaw, 0, p.Pos, new Vec3(at.X, p.Pos.Y, at.Z)) > 0.35f;
            var c = new Vec3(p.Pos.X, p.Pos.Y + p.Height * 0.55f, p.Pos.Z); Vec3 dir = ShockRules.BlastDir(at, c);
            if (own > 0) HurtPlayer(h, own * (covered ? ShieldRules.GuardBlast : 1), at, null, dir, by, ShockRules.ThrowSpeed(x.Near, b), null, false);
            if (!p.Alive || !Open(h, by.Who)) return;
            float dist = x.Shown > 0 ? x.Near : Vec3.Distance(c, at), strength = ShockRules.ShockStrength(dist, x.Shown, b) * (covered ? 0.6f : 1), v = x.Shown > 0 ? ShockRules.ShoveSpeed(strength) : 0;
            if (ShockRules.DazeSeconds(strength) <= 0) return;
            if (v > 0) p.Shove(dir.X * v, dir.Y * v, dir.Z * v);
            h.Emit(new Shocked { Strength = strength, From = at });
        }

        /// <summary>Clarão: quem tem linha limpa e está olhando sofre mais; de costas quase não sente.</summary>
        private void Flash(Vec3 at, ITargetView by)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                float seconds = e.Alive && Harms(by, e.Team) ? GrenadesRules.StunSeconds(Seen(e.Yaw, 0, new Vec3(e.Pos.X, e.EyeY, e.Pos.Z), at)) : 0;
                if (seconds > 0) { e.Stun(seconds); Emit(new EnemyStunned { Id = e.Id, Seconds = seconds }); }
            }
            foreach (var h in Humans)
            {
                var p = h.Player;
                float strength = p.Alive && (h.Me == by || Harms(by, h.Me.Team)) ? Seen(p.Yaw, p.Pitch, p.Eye, at) : 0;
                if (p.Visor >= 1) strength = MathF.Min(1, strength * GearRules.VisorGlare);
                if (strength > 0) h.Emit(new Flashed { Strength = strength });
            }
        }
        private float Seen(float yaw, float pitch, Vec3 eye, Vec3 at) => Grenades.Sees(eye, at) ? GrenadesRules.FlashStrength(Vec3.Distance(at, eye), GrenadesRules.Facing(yaw, pitch, eye, at)) : 0;

        /// <summary>Eixos da mira, já com o recuo: frente, direita e cima.</summary>
        private static void Axes(Player p, out Vec3 f, out Vec3 r, out Vec3 u)
        {
            float yaw = p.Yaw + p.KickYaw, pitch = p.Pitch + p.KickPitch, cy = MathF.Cos(yaw), sy = MathF.Sin(yaw), cp = MathF.Cos(pitch), sp = MathF.Sin(pitch);
            f = new Vec3(-sy * cp, sp, -cy * cp); r = new Vec3(cy, 0, -sy); u = new Vec3(sy * sp, cp, cy * sp);
        }

        /// <summary>A lâmina passa: parede no caminho protege, e inimigo na mira tem prioridade sobre os lados. Chamado até acertar algo ou o arco acabar.</summary>
        private void Strike(Human hu, Swing s, MeleeState m, bool blunt)
        {
            var p = hu.Player; var a = m.Def[s.Kind]; var author = new Author(hu.Me, p.Weapon.Def.Id);
            Axes(p, out Vec3 f, out Vec3 r, out Vec3 u);
            float k = MathF.Tan(a.Arc * Mathx.Deg);
            Impact wall = null; int mask = AimMask(hu); Vec3 eye = p.Eye;
            foreach (var (sx, sy) in Sweep)
            {
                Vec3 d = (f + (r * sx + u * sy) * k).Normalized;
                if (!Phys.Raycast(eye, d, a.Reach, mask, out var h, true, p.Body)) continue;
                Vec3 at = eye + d * h.Dist;
                var e = h.Tag.Kind == HitKind.Enemy ? EnemyOf(h.Tag.EnemyId) : null;
                if (e != null && e.Alive)
                {
                    bool back = MeleeRules.IsBehind(p.Pos.X, p.Pos.Z, e.Pos.X, e.Pos.Z, e.Yaw);
                    HurtEnemy(e.Id, s.Damage * (back ? a.Back : 1), false, at, f, true, author, 0, blunt);
                    Noise(hu.Me, BladeNoise, p.Pos);
                    m.Spend();
                    return;
                }
                var rival = h.Tag.Kind == HitKind.Player ? HumanOf(h.Tag.EnemyId) : null;
                if (rival != null)
                {
                    var o = rival.Player;
                    HurtPlayer(rival, s.Damage * (MeleeRules.IsBehind(p.Pos.X, p.Pos.Z, o.Pos.X, o.Pos.Z, o.Yaw) ? a.Back : 1), p.Pos, null, f, author, 1.2f, at, false, blunt);
                    Noise(hu.Me, BladeNoise, p.Pos);
                    m.Spend();
                    return;
                }
                if (sx != 0 || sy != 0) continue;
                Fixtures.Stab(at, f, h.Tag, author);
                wall = new Impact { P = at, N = h.Normal, Surface = h.Tag.Surface, Prop = h.Tag.Prop, ByPlayer = true, Blade = true, Blunt = blunt };
            }
            if (wall == null) return;
            m.Spend();
            Emit(wall, -2 - hu.Crew);
            Noise(hu.Me, BladeNoise, p.Pos);
        }

        /// <summary>Avisa os adversários próximos de quem fez o barulho. Sem alcance, vale a audição de cada um.</summary>
        private void Noise(ITargetView by, float range, Vec3 p, float loud = 1)
        {
            for (int i = 0; i < Enemies.Count; i++) { var e = Enemies[i]; if (e.Alive && e.Team != by.Team && Vec3.Flat(e.Pos, p) < MathF.Min(range, e.Def.Hearing * loud) * Climate.Sound(e.Pos, p)) e.Hear(p, _ctx, by); }
        }

        private void Fire(Human hu, bool pull)
        {
            var p = hu.Player; var rng = Dice(hu); var author = new Author(hu.Me, p.Weapon.Def.Id); var w = p.Weapon;
            float spread = p.Spread * Mathx.Deg;
            bool loading = w.Reloading > 0; var res = w.Trigger(pull);
            if (loading && w.Reloading <= 0) hu.Emit(new ReloadEnd { Cut = true });
            if (res == TriggerResult.Dry) hu.Emit(new DryFire()); else if (res == TriggerResult.Spin) hu.Emit(new SpinUp());
            if (res != TriggerResult.Fire) return;
            p.Shots++;
            hu.Me.Safe = false;
            Axes(p, out Vec3 f, out Vec3 r, out Vec3 u);
            Vec3 eye = p.Eye; int mask = AimMask(hu); bool landed = false; float max = w.Def.RangeMax * 1.5f;
            var dirs = new Vec3[w.Def.Pellets]; var ends = new Vec3[w.Def.Pellets];
            _wounds.Clear();
            for (int i = 0; i < w.Def.Pellets; i++)
            {
                float a = rng.Range(0, MathF.PI * 2), k = MathF.Tan(spread) * MathF.Sqrt((float)rng.Next());
                Vec3 dir = (f + r * (MathF.Cos(a) * k) + u * (MathF.Sin(a) * k)).Normalized;
                bool got = Fixtures.Shot(eye, dir, max, mask, out var h, w.Def.Damage, author, p.Body, w.Def.Pierce);
                float reach = got ? h.Dist : max; Vec3 at = eye + dir * reach;
                // O escudo de um adversário para a bala.
                Vec3? stop = _net != null ? Deflect(eye, dir, reach, hu.Me) : null;
                dirs[i] = dir; ends[i] = stop ?? at;
                if (!got || stop.HasValue) continue;
                if (h.Tag.Kind == HitKind.Enemy || h.Tag.Kind == HitKind.Player)
                {
                    int id = h.Tag.EnemyId; var rival = HumanOf(id); var foe = EnemyOf(id);
                    if ((rival != null ? rival.Me.Team : foe != null ? foe.Team : -1) != hu.Me.Team) landed = true;
                    // Na cabeça de uma pessoa o bônus entra em HurtPlayer, que também conta o capacete.
                    bool head = rival != null ? rival.Player.IsHead(at) : h.Tag.Head;
                    int n = _wounds.FindIndex(q => q.Id == id);
                    var acc = n >= 0 ? _wounds[n] : new Wound { Id = id, P = at };
                    acc.Dmg += DamageRules.DamageAtDistance(w.Def, reach) * (1 - h.Lost) * (h.Tag.Head ? w.Def.Headshot : 1);
                    acc.Head |= head;
                    if (n >= 0) _wounds[n] = acc; else _wounds.Add(acc);
                }
                else Emit(new Impact { P = at, N = h.Normal, Surface = h.Tag.Surface, Prop = h.Tag.Prop, ByPlayer = true }, -2 - hu.Crew);
            }
            if (landed) p.Hits++;
            hu.Emit(new PlayerShot { Weapon = w.Def.Id, Dirs = dirs, Ends = ends, Quiet = w.Def.Quiet > 0 });
            float up = w.Def.Recoil * rng.Range(0.85f, 1.15f), side = w.Def.RecoilSide * rng.Range(-1, 1);
            p.AddKick(up, side);
            foreach (var d in _wounds.ToArray())
            {
                var rival = HumanOf(d.Id);
                if (rival != null) HurtPlayer(rival, d.Dmg, p.Pos, d.P, dirs[0], author, 0, d.P, d.Head); else HurtEnemy(d.Id, d.Dmg, d.Head, d.P, dirs[0], false, author);
            }
            Noise(hu.Me, Carry(w.Def.Quiet), p.Pos);
        }
        private static float Carry(float quiet) => quiet > 0 ? quiet : float.PositiveInfinity;

        // ------------------------------------------------ dano

        /// <summary>Dano vindo do jogador principal, com a arma da mão.</summary>
        public void HurtEnemy(int id, float amount, bool head, Vec3 at, Vec3 dir, bool blade = false) => HurtEnemy(id, amount, head, at, dir, blade, new Author(Me, Player.Weapon.Def.Id));

        /// <param name="thrown">Velocidade do arremesso quando a causa é explosão.</param>
        public void HurtEnemy(int id, float amount, bool head, Vec3 at, Vec3 dir, bool blade, Author by, float thrown = 0, bool blunt = false)
        {
            var e = EnemyOf(id);
            if (e == null || !e.Alive || e.Safe || !Harms(by.Who, e.Team)) return;
            bool armored = e.Armor > 0;
            var res = DamageRules.ApplyDamage(e, amount);
            Emit(new EnemyHit { Id = id, P = at, Head = head, Killed = res.Killed, Armored = armored, Blade = blade, Blunt = blunt, Dir = dir, Dealt = res.Dealt, By = by.Who.Id });
            // Bala de aliado dói, mas não vira briga.
            if (!res.Killed) { if (e.Team != by.Who.Team && by.Who.Id != SimulationRules.BombId) e.OnDamaged(by.Who); return; }
            DropGun(e);
            e.Die(Phys);
            Fell(e, by, head);
            Reward(by.Who, e.Team, id);
            Emit(new EnemyDeath { Id = id, P = e.Pos, Dir = dir, Head = head, By = by.Who.Id, Power = thrown > 0 ? thrown : blade ? 1.2f : Mathx.Clamp(amount / 24, 1.5f, 4.5f), Blast = thrown > 0 });
        }

        /// <summary>Compra pedida pela tela ou vinda da rede.</summary>
        private void Trade(Human h, PlayerInput input)
        {
            if (h.Shop == null) return;
            if (input.Buy == 0) input.Buy = h.Shop.Take();
            if (input.Buy != 0 && h.Shop.Buy(input.Buy, h.Emit) == null) { var a = h.Player.Arms; h.Emit(new PurchaseDenied { Primary = a.Primary, Sidearm = a.Sidearm, Vest = a.Vest }); }
            input.Buy = 0;
        }

        /// <summary>Pessoa que derruba um adversário soma o abate e recolhe munição dele.</summary>
        private void Reward(ITargetView by, int fallen, int victim)
        {
            var h = HumanOf(by.Id);
            if (h != null && by.Id != victim) h.Shop?.Kill(h.Me.Team == fallen);
            if (h == null || h.Me.Team == fallen) return;
            h.Kills++;
            foreach (var w in h.Player.Slots) w?.AddReserve(0.08f);
        }

        /// <summary>Esta pessoa pode ser ferida por quem ataca.</summary>
        private bool Open(Human h, ITargetView by) => !h.Me.Safe && (by == h.Me || Harms(by, h.Me.Team));

        /// <summary>Causa da queda: nenhuma arma.</summary>
        private static readonly CauseId Ground = WeaponId.None;
        /// <summary>Queda alta fere, sem desconto do colete e sem agressor.</summary>
        private void Tumble(Human h)
        {
            float amount = FallRules.Damage(h.Player.Landing);
            if (amount > 0) HurtPlayer(h, amount, h.Player.Pos, null, Vec3.Zero, new Author(h.Me, Ground), 0, null, false);
        }

        /// <param name="at">Ponto do corpo atingido por tiro; explosão não tem.</param>
        /// <param name="mark">Onde os outros veem o acerto.</param>
        private void HurtPlayer(Human h, float amount, Vec3 from, Vec3? at, Vec3 dir, Author by, float thrown, Vec3? mark, bool head, bool blunt = false)
        {
            var p = h.Player;
            if (!p.Alive || !Open(h, by.Who)) return;
            if (h.Carry != null && !head && (at.HasValue || blunt)) amount = Shielded(h, amount, from, by);
            bool bare = by.Who == h.Me && by.Weapon.Equals(Ground), armored = p.Armor > 0 && !bare; float was = p.Health;
            h.Emit(new PlayerHit { Amount = p.Damage(amount, head, bare), From = from });
            // Os outros aparelhos veem o corpo desta pessoa reagir como o de qualquer personagem.
            Vec3 spot = mark ?? at ?? new Vec3(p.Pos.X, p.Pos.Y + p.Height * 0.55f, p.Pos.Z); int id = h.Me.Id; bool blade = thrown == 1.2f;
            if (_net != null) Emit(new EnemyHit { Id = id, P = spot, Head = head, Killed = !p.Alive, Armored = armored, Blade = blade, Blunt = blunt, Dir = dir, Dealt = was - p.Health, By = by.Who.Id });
            if (!p.Alive) DropGun(h);
            if (p.Alive || !InMode) return;
            if (_net != null) Emit(new EnemyDeath { Id = id, P = p.Pos, Dir = dir, Head = head, By = by.Who.Id, Power = thrown > 0 ? thrown : Mathx.Clamp(amount / 24, 1.5f, 4.5f), Blast = thrown > 1.2f });
            p.Fall();
            h.Me.Sync();
            h.Emit(new PlayerDeath());
            Fell(h.Me, by, head);
            Reward(by.Who, h.Me.Team, id);
        }

        /// <summary>Tiro contra o escudo de alguém que ele pode ferir: devolve onde parou, ou nulo se passou por fora.</summary>
        private Vec3? Deflect(Vec3 from, Vec3 dir, float max, ITargetView by)
        {
            foreach (var h in Humans)
            {
                var p = h.Player;
                if (!p.Shield || !p.Alive || h.Me == by || !Harms(by, h.Me.Team)) continue;
                var s = ShieldRules.ShieldHit(new Bearer(p.Pos, p.Yaw, p.Pitch, p.Crouched, p.Guard), from, dir, max);
                if (s.HasValue) return Ricochet(h, from, dir, s.Value);
            }
            return null;
        }
        private Vec3 Ricochet(Human hu, Vec3 from, Vec3 dir, ShieldHit s)
        {
            float x = Rng.Range(-1, 1), y = Rng.Range(-1, 1), z = Rng.Range(-1, 1);
            Vec3 r = ShieldRules.Ricochet(dir, s.N, x, y, z);
            bool hit = Phys.Raycast(s.P, r, RicochetRange, G.Solid, out var h);
            Vec3 to = s.P + r * (hit ? h.Dist : RicochetRange);
            hu.Emit(new ShieldStruck { P = s.P, To = to, From = from, U = s.U, V = s.V, Raised = hu.Player.Guarding });
            if (hit) Emit(new Impact { P = to, N = h.Normal, Surface = h.Tag.Surface, Prop = h.Tag.Prop });
            return s.P;
        }

        /// <summary>Pessoa que saiu da partida em rede: o corpo cai e não volta.</summary>
        public void Dismiss(int i)
        {
            var h = Humans[i]; var p = h.Player;
            if (p.Alive)
            {
                Emit(new EnemyDeath { Id = h.Me.Id, P = p.Pos, Dir = new Vec3(0, 0, 1), By = h.Me.Id });
                p.Health = 0;
                p.Fall();
                h.Me.Sync();
            }
            _rules?.Retire(i);
        }

        // ------------------------------------------------ itens

        private void Restock()
        {
            for (int i = 0; i < PickupsTaken.Length; i++)
            {
                if (!PickupsTaken[i] || _time < _restockAt[i]) continue;
                PickupsTaken[i] = false;
                Emit(new Restock { Index = i });
            }
        }

        private void Pickups(Human h)
        {
            var p = h.Player;
            for (int i = 0; i < Level.Pickups.Count; i++)
            {
                var k = Level.Pickups[i];
                if (PickupsTaken[i] || Vec3.Flat(k.P, p.Pos) > PickupRange || MathF.Abs(k.P.Y - p.Pos.Y) > 1.2f) continue;
                bool used = false; float full = p.Loadout.Stats.MaxHealth;
                if (k.Kind == PickupKind.Ammo) { foreach (var w in p.Slots) if (w != null) used |= w.AddReserve(0.5f); }
                else if (k.Kind == PickupKind.Health && p.Health < full) { p.Health = MathF.Min(full, p.Health + 50); used = true; }
                else if (k.Kind == PickupKind.Armor && p.Armor < p.MaxArmor) { p.Armor = MathF.Min(p.MaxArmor, p.Armor + 50); used = true; }
                if (!used) continue;
                PickupsTaken[i] = true;
                _restockAt[i] = _time + SimulationRules.Restock;
                h.Emit(new Pickup { Kind = k.Kind, Index = i });
            }
        }

        /// <summary>Sem nenhuma munição, a pistola recebe um pente de emergência: ninguém fica sem saída.</summary>
        private void EmergencyAmmo(Human h, float dt)
        {
            bool empty = true;
            foreach (var w in h.Player.Slots) if (w != null && w.Ammo + w.Reserve != 0) empty = false;
            h.EmptyFor = empty ? h.EmptyFor + dt : 0;
            if (h.EmptyFor < 3) return;
            h.EmptyFor = 0;
            var s = h.Player.Slots[1];
            s.Reserve = s.Capacity;
            h.Emit(new Pickup { Kind = PickupKind.Ammo, Index = -1 });
        }
    }
}
