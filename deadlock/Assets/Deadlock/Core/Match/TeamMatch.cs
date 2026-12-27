using System;
using System.Collections.Generic;
using System.Linq;

namespace Deadlock.Core
{
    public static class TeamMatchRules
    {
        /// <summary>Segundos no chão antes de voltar e protegido depois.</summary>
        public const float Respawn = 4, Shielded = 2;
    }

    /// <summary>Quem derrubou alguém e com o quê.</summary>
    public sealed class Killer { public string Name; public int Team; public CauseId Weapon; }

    /// <summary>O que a interface lê de uma partida, local ou em rede.</summary>
    public interface IMatchState
    {
        Scoreboard Board { get; }
        MatchConfig Config { get; }
        /// <summary>Segundos até o jogador voltar, ou zero se está de pé.</summary>
        float Wait { get; }
        /// <summary>Quem derrubou o jogador por último, ou nulo.</summary>
        Killer Killer { get; }
        /// <summary>Segundos no chão antes de voltar.</summary>
        float RespawnTime { get; }
        /// <summary>Setores; nulo fora da Conquista.</summary>
        Conquest War { get; }
        Member MemberOf(int body);
    }

    /// <summary>Mata-mata, em times ou Cada um por si, e Conquista: nascer, cair, voltar, contar e mandar os bots atrás de combate.</summary>
    public sealed class TeamMatch : IMatchState
    {
        /// <summary>Com adversário para todo lado, achar um lugar escondido pede mais tentativas.</summary>
        private const int SoloTries = 400;

        private sealed class Seat { public Member Member; public ISafeTarget Body; public float DownFor, SafeFor; public Vec3? Last; public int Slot = -1; public readonly List<string> Items = new List<string> { Names.Of(RosterRules.Starter) }; }

        public Scoreboard Board { get; }
        /// <summary>Cópia da escolha do jogador; o fogo amigo pode mudar no meio da partida.</summary>
        public MatchConfig Config { get; }
        public Conquest War { get; }
        public float RespawnTime => War != null ? ConquestRules.Respawn : TeamMatchRules.Respawn;
        /// <summary>Quem derrubou cada pessoa por último.</summary>
        public readonly Killer[] Killers;
        /// <summary>Pessoas que saíram e não voltam ao campo.</summary>
        private readonly HashSet<int> _left = new HashSet<int>();
        private readonly List<Seat> _seats = new List<Seat>();
        private readonly Dictionary<int, Seat> _byBody = new Dictionary<int, Seat>();
        private readonly SquadPlay _squads;
        /// <summary>Dinheiro dos bots; o das pessoas fica na FreeShop de cada uma.</summary>
        private readonly Wallet _cash;
        private readonly MatchWorld _w;
        private bool _warned;
        // Listas reaproveitadas.
        private readonly List<Watcher> _eyes = new List<Watcher>();
        private readonly List<Vec3> _taken = new List<Vec3>();

        public TeamMatch(MatchConfig config, MatchWorld w, IReadOnlyList<Crew> crew = null)
        {
            _w = w;
            crew ??= ScoreboardRules.Solo;
            Config = config.Clone();
            _squads = new SquadPlay(w);
            var solo = Config as FreeForAllConfig;
            if (solo != null)
            {
                FreeForAllConfigRules.Bound(solo);
                Board = Scoreboard.FreeForAll(solo.Players, solo.Minutes * 60, solo.KillLimit, crew);
            }
            else
            {
                var war = Config as ConquestConfig;
                if (war != null) ConquestRules.Bound(war); else MatchConfigRules.Bound(Config);
                Board = new Scoreboard(Config.PerTeam, Config.Minutes * 60, SquadsRules.SidesOf(Config.Squad), crew, rivals: Config.Rivals, limit: war != null ? war.Points : Config.KillLimit);
                if (war != null) War = new Conquest(w, Board);
            }
            Killers = new Killer[crew.Count];
            foreach (Member m in Board.Members) _seats.Add(new Seat { Member = m });
            _cash = new Wallet(Board.Members.ConvertAll(m => m.Team));
            // Sem times não há base nem avanço em grupo: cada um nasce longe dos outros.
            if (solo != null) { foreach (Seat s in _seats) Enter(s, Pick(s)); return; }
            if (War != null) { foreach (Seat s in _seats) Enter(s, War.Spawn(s.Member.Team, 0)); return; }
            (Vec3 mine, Vec3 theirs) = SpawnsRules.PickBases(w.Nav, w.Phys, w.Rng);
            var foes = new List<Vec3> { theirs };
            for (int team = 0; team < 2; team++)
            {
                List<Vec3> spots = SpawnsRules.Around(w.Nav, w.Phys, w.Rng, team == 0 ? mine : theirs, foes, config.SizeOf(team));
                foes = spots;
                int i = 0;
                foreach (Seat s in _seats) if (s.Member.Team == team) Enter(s, spots[i++]);
            }
        }

        /// <summary>Tempo até o jogador voltar, ou zero se está de pé.</summary>
        public float Wait => WaitOf(0);
        public float WaitOf(int crew) { Seat s = SeatOf(crew); return s.Body != null ? 0 : MathF.Max(0, RespawnTime - s.DownFor); }
        public Killer Killer => Killers.Length > 0 ? Killers[0] : null;
        public Member MemberOf(int body) => _byBody.TryGetValue(body, out Seat s) ? s.Member : null;
        /// <summary>Dinheiro de um bot, pelo número no placar.</summary>
        public int MoneyOf(int member) => _cash.Of(member);
        private Seat SeatOf(int crew) { foreach (Seat s in _seats) if (s.Member.Crew == crew) return s; return null; }

        /// <summary>Longe dos adversários de pé e fora da vista deles.</summary>
        private Vec3 Pick(Seat s)
        {
            _eyes.Clear(); _taken.Clear();
            foreach (ITargetView t in _w.Targets) { _taken.Add(t.Pos); if (t.Team != s.Member.Team) _eyes.Add(new Watcher(t)); }
            return SpawnsRules.PickSpawn(_w.Nav, _w.Phys, _w.Rng, _eyes, _taken, s.Last, Board.Solo ? SoloTries : 90);
        }

        private void Enter(Seat s, Vec3 at)
        {
            float yaw = SpawnsRules.OpenYaw(_w.Phys, at);
            Member m = s.Member;
            s.Last = at;
            s.DownFor = 0;
            s.SafeFor = TeamMatchRules.Shielded;
            if (m.Human)
            {
                ISafeTarget me = _w.People[m.Crew];
                _w.Revive(at, yaw, m.Crew);
                s.Body = me;
                me.Safe = true;
                if (!_w.Targets.Contains(me)) _w.Targets.Add(me);
            }
            else
            {
                SquadId squad = Board.SideOf(m).Id;
                EnemyDef own = RosterRules.ProfileOf(m.Seat, squad);
                // O que ele compra fica até o fim da partida, como na loja das pessoas.
                foreach (Purchase p in RosterRules.Shopping(own.Weapon, _cash.Of(m.Id), s.Items)) if (_cash.Spend(m.Id, p.Price)) s.Items.Add(p.Id);
                EnemyDef def = ArsenalRules.FighterDef(s.Items, squad);
                def.Temper = own.Temper;
                Enemy e = _w.Spawn(new EnemySpawn { Kind = def.Kind, P = at, Yaw = yaw }, m.Team, def, s.Slot);
                s.Slot = e.Id;
                e.Safe = true;
                s.Body = e;
            }
            _byBody[s.Body.Id] = s;
        }

        /// <summary>Tira uma pessoa da partida; o lugar dela fica vazio.</summary>
        public void Retire(int crew)
        {
            Seat s = SeatOf(crew);
            _left.Add(crew);
            if (s == null) return;
            if (s.Body != null) _w.Targets.Remove(s.Body);
            s.Body = null;
        }

        /// <summary>Alguém caiu.</summary>
        public void Fell(ITargetView victim, Author by, bool head)
        {
            if (!_byBody.TryGetValue(victim.Id, out Seat s) || s.Body == null) return;
            Member k = by.Who == victim ? null : MemberOf(by.Who.Id);
            s.Body = null;
            s.DownFor = 0;
            _w.Targets.Remove(victim);
            War?.Forget(victim.Id);
            Board.Kill(k?.Id, s.Member.Id);
            if (k != null) _cash.Kill(k.Id, s.Member.Id);
            if (s.Member.Human) Killers[s.Member.Crew] = k != null ? new Killer { Name = k.Name, Team = k.Team, Weapon = by.Weapon } : null;
            _w.Emit(new Kill { By = k?.Id, Victim = s.Member.Id, Weapon = by.Weapon, Head = head });
        }

        public void Update(float dt, IReadOnlyList<PlayerInput> inputs)
        {
            War?.Update(dt);
            // O limite de abates fecha o placar na hora da queda; o tempo, aqui.
            if (Board.Over || Board.Tick(dt))
            {
                _w.Emit(new MatchOver { Winner = Board.Winner });
                _w.Finish();
                return;
            }
            if (!_warned && Board.Timed && Board.Left <= 60) { _warned = true; _w.Emit(new LastMinute()); }
            foreach (Seat s in _seats)
            {
                if (s.Body != null) { if (s.SafeFor > 0 && (s.SafeFor -= dt) <= 0) s.Body.Safe = false; continue; }
                Member m = s.Member;
                if (_left.Contains(m.Crew)) continue;
                s.DownFor += dt;
                if (s.DownFor < RespawnTime) continue;
                Enter(s, War == null ? Pick(s) : War.Spawn(m.Team, m.Crew < 0 ? War.BotPick(m.Team) : m.Crew < inputs.Count ? inputs[m.Crew].Deploy : 0));
                if (m.Crew < 0 || m.Crew >= inputs.Count) continue;
                PlayerInput input = inputs[m.Crew];
                // A mira é da entrada: sem isto o jogador voltaria olhando para onde caiu.
                input.Yaw = SpawnsRules.OpenYaw(_w.Phys, s.Last.Value);
                input.Pitch = 0;
                input.Slot = SlotPick.None;
                input.Reload = input.Inspect = input.Quick = false;
                _w.Emit(new PlayerSpawn(), m.Crew);
            }
            if (!Board.Solo && War == null) _squads.Update(dt);
        }

        /// <summary>Lados diferentes do ataque combinado em andamento: 0 sem ataque, 2 com as duas alas.</summary>
        public int Wings(int team) => _squads.Wings(team);

        /// <summary>Para onde um bot sem alvo vai agora.</summary>
        public Vec3? Goal(Enemy e) => War != null ? War.Goal(e, _squads.Leader(e)) : _squads.Goal(e);
    }
}
