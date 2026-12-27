using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public enum BombState { Carried, Dropped, Planted }

    /// <summary>Onde está a bomba. By só vale carregada; At, no chão ou plantada; Site, plantada.</summary>
    public readonly struct Bomb
    {
        public readonly BombState State; public readonly int By; public readonly Site Site; public readonly Vec3 At;
        private Bomb(BombState state, int by, Site site, Vec3 at) { State = state; By = by; Site = site; At = at; }
        public static Bomb Carried(int by) => new Bomb(BombState.Carried, by, Site.None, Vec3.Zero);
        public static Bomb Dropped(Vec3 at) => new Bomb(BombState.Dropped, -1, Site.None, at);
        public static Bomb Planted(Site site, Vec3 at) => new Bomb(BombState.Planted, -1, site, at);
    }

    public enum ActKind { None, Plant, Defuse }
    /// <summary>Quem está plantando ou desarmando, com progresso de 0 a 1.</summary>
    public readonly struct BombAction
    {
        public readonly ActKind Kind; public readonly int By; public readonly float Progress;
        public BombAction(ActKind kind, int by, float progress) { Kind = kind; By = by; Progress = progress; }
    }

    public sealed class Fighter
    {
        /// <summary>Posição na lista: 0 a 4 são do time 0, 5 a 9 do time 1.</summary>
        public int Id { get; }
        public int Team { get; }
        public bool Alive { get; internal set; } = true;
        /// <summary>O que comprou e ainda carrega. A lista é trocada, nunca alterada.</summary>
        public IReadOnlyList<string> Items { get; internal set; } = Array.Empty<string>();
        internal Fighter(int id, int team) { Id = id; Team = team; }
    }

    public static class BombMatchRules
    {
        /// <summary>Quem ataca é sempre a Ferrugem: na troca de lado, os jogadores trocam também de roupa.</summary>
        public static SquadId SquadOf(Side side) => side == Side.Attack ? SquadId.Rust : SquadId.Police;
    }

    /// <summary>
    /// Partida de rodadas com bomba. Lógica pura: não conhece mapa, relógio nem personagens.
    /// Quem chama avisa mortes e ações e depois avança o tempo; mortes avisadas entre dois Update valem como simultâneas.
    /// O relógio é em double: em float, passos de 1/60 não cairiam no mesmo instante que um passo grande.
    /// </summary>
    public sealed class BombMatch
    {
        /// <summary>Folga para somas de dt: passos pequenos e um passo grande precisam cair no mesmo instante.</summary>
        private const double Eps = 1e-6;
        private static readonly int[] TeamIds = { 0, 1 };
        private static int Rival(int team) => team == 0 ? 1 : 0;

        /// <summary>Plantar ou desarmar em andamento.</summary>
        private sealed class Act { public ActKind Kind; public int By; public double Left, Total; public Site Site; public Vec3 At; }

        public Phase Phase { get; private set; } = Phase.Buy;
        private double _left;
        /// <summary>Segundos que faltam na fase.</summary>
        public float Left => (float)_left;
        /// <summary>Rodada atual, a partir de 1.</summary>
        public int Round { get; private set; }
        public int Attacker { get; private set; }
        public Bomb Bomb { get; private set; } = Bomb.Carried(0);
        /// <summary>O que cada time recebeu pelo fim da última rodada.</summary>
        public int[] Prizes { get; private set; } = { 0, 0 };
        /// <summary>Rodadas vencidas por time.</summary>
        public int[] Score { get; } = { 0, 0 };
        private readonly List<Fighter> _crew = new List<Fighter>();
        private readonly Wallet _wallet;
        private readonly Rng _rng;
        private Act _act;
        private List<SimEvent> _events = new List<SimEvent>(), _spare = new List<SimEvent>();

        /// <summary>Opções da partida; nulo é o padrão.</summary>
        public RoundConfig Options { get; }
        public int TeamSize(int team) => Options.SizeOf(team);
        /// <summary>Lugar dentro do time.</summary>
        public int SeatOf(int id) => id < TeamSize(0) ? id : id - TeamSize(0);

        /// <param name="side">Lado inicial do time 0.</param>
        public BombMatch(Rng rng, Side side = Side.Attack, RoundConfig options = null)
        {
            _rng = rng;
            Options = options ?? new BombConfig();
            var teams = new int[TeamSize(0) + TeamSize(1)];
            for (int id = 0; id < teams.Length; id++) { teams[id] = id < TeamSize(0) ? 0 : 1; _crew.Add(new Fighter(id, teams[id])); }
            _wallet = new Wallet(teams, Options.StartMoney);
            Attacker = side == Side.Attack ? 0 : 1;
            StartRound();
        }

        public IReadOnlyList<Fighter> Members => _crew;
        /// <summary>Falso na Eliminação: não há o que plantar nem desarmar, e a rodada pode empatar.</summary>
        public bool HasBomb => !(Options is EliminationConfig);
        /// <summary>Sem bomba há empate; para a partida não ser infinita, ela tem no máximo as rodadas de uma sem empates.</summary>
        public int MaxRounds => Options.WinRounds * 2 - 1;
        /// <summary>Acabaram as rodadas da Eliminação: leva quem tem mais, e igual é empate da partida.</summary>
        private bool Spent => !HasBomb && Round >= MaxRounds && (Phase == Phase.Ended || Phase == Phase.Over);
        /// <summary>Quem fechou a partida; já vale durante a pausa da última rodada.</summary>
        public int? Winner => Score[0] >= Options.WinRounds ? 0 : Score[1] >= Options.WinRounds ? 1
            : Spent && Score[0] != Score[1] ? (Score[0] > Score[1] ? 0 : 1) : (int?)null;
        /// <summary>Quem está plantando ou desarmando, ou nulo.</summary>
        public BombAction? Action => _act == null ? (BombAction?)null : new BombAction(_act.Kind, _act.By, (float)Math.Min(1, Math.Max(0, 1 - _act.Left / _act.Total)));
        /// <summary>Chão onde a bomba está sendo posta, ou nulo.</summary>
        public Vec3? Placing => _act != null && _act.Kind == ActKind.Plant ? _act.At : (Vec3?)null;
        /// <summary>Identidade atual de cada time.</summary>
        public IReadOnlyList<SquadId> Squads => _squads[Attacker];
        private static readonly SquadId[][] _squads = { new[] { SquadId.Rust, SquadId.Police }, new[] { SquadId.Police, SquadId.Rust } };
        public Side SideOf(int team) => team == Attacker ? Side.Attack : Side.Defense;
        public int Money(int id) => _wallet.Of(id);
        public int Alive(int team) { int n = 0; foreach (Fighter m in _crew) if (m.Team == team && m.Alive) n++; return n; }
        /// <summary>Entrega os eventos (BombPhase, BombRound...) e esvazia a fila. A lista é reaproveitada na segunda entrega seguinte.</summary>
        public List<SimEvent> Drain()
        {
            List<SimEvent> list = _events;
            _events = _spare;
            _events.Clear();
            _spare = list;
            return list;
        }
        private Fighter Of(int id) => id >= 0 && id < _crew.Count ? _crew[id] : null;
        /// <summary>Arma recolhida do chão: entra no lugar da que era do mesmo espaço. A principal vai por último, que é a que os bots usam.</summary>
        public void Carry(int id, WeaponId gun)
        {
            Fighter m = Of(id);
            if (m == null) return;
            var slot = Weapons.Get(gun).Slot;
            var items = new List<string>(m.Items);
            items.RemoveAll(i => Names.TryParse(i, out WeaponId w) && Weapons.Get(w).Slot == slot);
            if (slot == WeaponSlot.Primary) items.Add(Names.Of(gun)); else if (gun != WeaponId.Pistol) items.Insert(0, Names.Of(gun));
            m.Items = items;
        }

        private static bool Has(Fighter m, string item) { foreach (string i in m.Items) if (i == item) return true; return false; }

        /// <summary>Compra um item; falso fora da fase de compra, sem saldo ou se o item não é do lado dele.</summary>
        public bool Buy(int id, string item, int price)
        {
            Fighter m = Of(id);
            if (m == null || Phase != Phase.Buy || (item == BombRules.Kit && SideOf(m.Team) != Side.Defense) || !_wallet.Spend(id, price)) return false;
            m.Items = new List<string>(m.Items) { item };
            return true;
        }

        /// <summary>Gasta um item de uso único, como granada.</summary>
        public void Use(int id, string item)
        {
            Fighter m = Of(id);
            if (m == null || !Has(m, item)) return;
            var items = new List<string>(m.Items);
            items.Remove(item);
            m.Items = items;
        }

        /// <summary>Morte de <paramref name="victim"/> em <paramref name="at"/>; autor nulo é queda sem autor. O fim por eliminação sai no próximo Update.</summary>
        public void Kill(int? by, int victim, Vec3 at)
        {
            Fighter v = Of(victim);
            // Entre o fim da rodada e a próxima não há prêmio, mas quem cai também perde o que levava.
            bool over = Phase == Phase.Ended;
            if (v == null || !v.Alive || (!Fighting && !over)) return;
            v.Alive = false;
            v.Items = Array.Empty<string>();
            if (over) return;
            if (by != null) _wallet.Kill(by.Value, victim);
            Release(victim);
            if (Bomb.State != BombState.Carried || Bomb.By != victim) return;
            Bomb = Bomb.Dropped(at);
            _events.Add(new BombDropped { By = victim, At = at });
        }

        /// <summary>Atacante vivo recolhe a bomba do chão, se estiver perto.</summary>
        public bool Pickup(int id, float distance)
        {
            if (Phase != Phase.Live || Bomb.State != BombState.Dropped || !Ready(id, Side.Attack) || !(distance <= BombRules.PickupRange)) return false;
            Bomb = Bomb.Carried(id);
            _events.Add(new BombPicked { By = id });
            return true;
        }

        /// <summary>Começa ou continua a plantar; pode ser chamado a cada quadro. Sem ponto ou em movimento, interrompe.</summary>
        public bool Plant(int id, Site site, Vec3 at, bool still = true)
        {
            if (Phase != Phase.Live || Bomb.State != BombState.Carried || Bomb.By != id || site == Site.None || !still) { Release(id); return false; }
            if (_act == null || _act.Kind != ActKind.Plant || _act.Site != site) _act = new Act { Kind = ActKind.Plant, By = id, Left = BombRules.PlantTime, Total = BombRules.PlantTime, Site = site, At = at };
            return true;
        }

        /// <summary>Começa ou continua a desarmar; pode ser chamado a cada quadro. Longe ou em movimento, interrompe.</summary>
        public bool Defuse(int id, float distance, bool still = true)
        {
            if (Phase != Phase.Planted || !Ready(id, Side.Defense) || !(distance <= BombRules.DefuseRange) || !still) { Release(id); return false; }
            if (_act != null) return _act.By == id;
            float total = DefuseTime(id);
            _act = new Act { Kind = ActKind.Defuse, By = id, Left = total, Total = total };
            return true;
        }

        /// <summary>Segundos que este participante leva para desarmar.</summary>
        public float DefuseTime(int id) { Fighter m = Of(id); return m != null && Has(m, BombRules.Kit) ? BombRules.KitTime : BombRules.DefuseTime; }

        /// <summary>Mover, soltar o botão ou morrer: o progresso volta a zero.</summary>
        public void Release(int id) { if (_act != null && _act.By == id) _act = null; }

        /// <summary>Avança o tempo; o que sobra de uma fase é gasto nas seguintes.</summary>
        public void Update(double dt)
        {
            double rest = dt > 0 ? dt : 0;
            CheckWipe();
            while (Phase != Phase.Over)
            {
                // No empate com o relógio, plantar e desarmar valem.
                Act act = _act != null && _act.Left <= _left + Eps ? _act : null;
                double next = act != null ? act.Left : _left;
                if (rest < next - Eps)
                {
                    _left -= rest;
                    if (_act != null) _act.Left -= rest;
                    return;
                }
                // Pode ficar um pouco negativo; a diferença volta para a fase seguinte.
                rest -= next;
                if (act != null) Finish(act); else Timeout();
            }
        }

        private bool Fighting => Phase == Phase.Live || Phase == Phase.Planted;
        private bool Ready(int id, Side side) { Fighter m = Of(id); return m != null && m.Alive && SideOf(m.Team) == side; }

        private void Enter(Phase phase, double left)
        {
            Phase = phase;
            _left = left;
            _act = null;
            _events.Add(new BombPhase { Phase = phase, Round = Round });
        }

        private void StartRound()
        {
            Round++;
            int half = Options.WinRounds - 1;
            bool decisive = Round == half * 2 + 1;
            if (decisive || Round == half + 1)
            {
                Attacker = decisive ? _rng.Pick(TeamIds) : Rival(Attacker);
                _wallet.Reset();
                foreach (Fighter m in _crew) m.Items = Array.Empty<string>();
                _events.Add(new BombSides { Attacker = Attacker, Decisive = decisive });
            }
            foreach (Fighter m in _crew) m.Alive = true;
            int carrier = HasBomb ? _rng.Pick(_crew.FindAll(m => m.Team == Attacker)).Id : -1;
            Bomb = Bomb.Carried(carrier);
            _events.Add(new BombRound { Round = Round, Attacker = Attacker, Carrier = carrier });
            Enter(Phase.Buy, BombRules.BuyTime);
        }

        /// <summary>Eliminação. Com a bomba plantada, só a queda da defesa encerra, e só se sobrou atacante.</summary>
        private void CheckWipe()
        {
            if (!Fighting) return;
            int attack = Alive(Attacker), defense = Alive(Rival(Attacker));
            if (!HasBomb && attack == 0 && defense == 0) { EndRound(Side.Defense, EndReason.Elimination, true); return; }
            if (Phase == Phase.Live && attack == 0) EndRound(Side.Defense, EndReason.Elimination);
            else if (defense == 0 && attack > 0) EndRound(Side.Attack, EndReason.Elimination);
        }

        private void Finish(Act act)
        {
            if (act.Kind == ActKind.Plant)
            {
                Bomb = Bomb.Planted(act.Site, act.At);
                _wallet.Earn(act.By, BombRules.PlantPrize);
                _events.Add(new BombPlanted { By = act.By, Site = act.Site, At = act.At });
                Enter(Phase.Planted, BombRules.FuseTime);
            }
            else
            {
                _wallet.Earn(act.By, BombRules.DefusePrize);
                _events.Add(new BombDefused { By = act.By });
                EndRound(Side.Defense, EndReason.Defuse);
            }
        }

        private void Timeout()
        {
            if (Phase == Phase.Buy) Enter(Phase.Live, Options.RoundTime);
            else if (Phase == Phase.Live && HasBomb) EndRound(Side.Defense, EndReason.Time);
            else if (Phase == Phase.Live)
            {
                int attack = Alive(Attacker), defense = Alive(Rival(Attacker));
                EndRound(attack > defense ? Side.Attack : Side.Defense, EndReason.Time, attack == defense);
            }
            else if (Phase == Phase.Planted)
            {
                if (Bomb.State == BombState.Planted) _events.Add(new BombExploded { Site = Bomb.Site, At = Bomb.At });
                EndRound(Side.Attack, EndReason.Explosion);
            }
            else if (Winner == null && !Spent) StartRound();
            else
            {
                Enter(Phase.Over, 0);
                _events.Add(new BombMatchEnd { Winner = Winner ?? -1, Score = (int[])Score.Clone() });
            }
        }

        /// <param name="draw">Empate: ninguém pontua, o vencedor vai como -1.</param>
        private void EndRound(Side side, EndReason reason, bool draw = false)
        {
            int winner = draw ? -1 : side == Side.Attack ? Attacker : Rival(Attacker);
            if (!draw) Score[winner]++;
            Prizes = draw ? _wallet.Draw() : _wallet.Round(winner);
            _events.Add(new BombRoundEnd { Round = Round, Winner = winner, Side = side, Reason = reason });
            Enter(Phase.Ended, BombRules.EndTime);
        }
    }
}
