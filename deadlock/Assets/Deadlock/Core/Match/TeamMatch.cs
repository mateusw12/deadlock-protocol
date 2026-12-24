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
        /// <summary>Quantos andam juntos nas dificuldades com estratégia.</summary>
        private const int Fireteam = 3;
        /// <summary>Com adversário para todo lado, achar um lugar escondido pede mais tentativas.</summary>
        private const int SoloTries = 400;

        private sealed class Seat { public Member Member; public ISafeTarget Body; public float DownFor, SafeFor; public Vec3? Last; public int Slot = -1; }
        /// <summary>Wings: onde cada um se posiciona antes de entrar; Go: quando o ataque começa, prontos ou não.</summary>
        private sealed class Push { public Vec3 At; public float Until, Go; public HashSet<int> Who; public Dictionary<int, Vec3> Wings; }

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
        private readonly Push[] _push = new Push[2];
        private readonly float[] _nextPush;
        private readonly MatchWorld _w;
        private float _time;
        private bool _warned;
        // Listas reaproveitadas.
        private readonly List<ITargetView> _pool = new List<ITargetView>();
        private readonly List<Enemy> _bots = new List<Enemy>();
        private readonly List<ISafeTarget> _people = new List<ISafeTarget>();
        private readonly List<Watcher> _eyes = new List<Watcher>();
        private readonly List<Vec3> _taken = new List<Vec3>();

        public TeamMatch(MatchConfig config, MatchWorld w, IReadOnlyList<Crew> crew = null)
        {
            _w = w;
            crew ??= ScoreboardRules.Solo;
            Config = config.Clone();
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
            // Sem times não há base nem avanço em grupo: cada um nasce longe dos outros.
            if (solo != null) { foreach (Seat s in _seats) Enter(s, Pick(s)); return; }
            if (War != null) { foreach (Seat s in _seats) Enter(s, War.Spawn(s.Member.Team, 0)); return; }
            _nextPush = new[] { w.Rng.Range(8, 16), w.Rng.Range(8, 16) };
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
                EnemyDef def = RosterRules.ProfileOf(m.Seat, Board.SideOf(m).Id);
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
            if (s.Member.Human) Killers[s.Member.Crew] = k != null ? new Killer { Name = k.Name, Team = k.Team, Weapon = by.Weapon } : null;
            _w.Emit(new Kill { By = k?.Id, Victim = s.Member.Id, Weapon = by.Weapon, Head = head });
        }

        public void Update(float dt, IReadOnlyList<PlayerInput> inputs)
        {
            _time += dt;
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
            if (!Board.Solo && War == null) for (int team = 0; team < 2; team++) Command(team);
        }

        /// <summary>Bots de pé, na ordem dos ids. A lista é reaproveitada na chamada seguinte.</summary>
        private List<Enemy> Bots(int team)
        {
            _bots.Clear();
            foreach (ITargetView t in _w.Targets) if (t.Team == team && t is Enemy e) _bots.Add(e);
            return _bots;
        }
        private ITargetView FoeOf(int team)
        {
            _pool.Clear();
            foreach (ITargetView t in _w.Targets) if (t.Team != team) _pool.Add(t);
            return _pool.Count > 0 ? _w.Rng.Pick(_pool) : null;
        }
        private static void Send(IEnumerable<Enemy> bots) { foreach (Enemy e in bots) e.Reroute(); }

        /// <summary>De tempos em tempos, parte do time avança junto.</summary>
        private void Command(int team)
        {
            Push p = _push[team];
            if (p != null && _time > p.Until) _push[team] = null;
            if (_time < _nextPush[team]) return;
            Doctrine plan = _w.Level.Difficulty.Doctrine;
            _nextPush[team] = _time + (plan != null ? _w.Rng.Range(plan.PushMin, plan.PushMax) : _w.Rng.Range(18, 36));
            List<Enemy> bots = Bots(team);
            ITargetView foe = FoeOf(team);
            if (bots.Count < 2 || foe == null) return;
            if (plan != null) { Pincer(team, bots.Where(e => !e.SeesTarget).ToList(), foe); return; }
            Enemy lead = _w.Rng.Pick(bots);
            Vec3? at = Near(foe.Pos, 8);
            if (at == null) return;
            // A ordem da web é estável no empate, como OrderBy.
            List<Enemy> who = bots.OrderBy(e => Vec3.Flat(e.Pos, lead.Pos)).Take(_w.Rng.Int(2, 4)).ToList();
            _push[team] = new Push { At = at.Value, Until = _time + 18, Who = new HashSet<int>(who.Select(e => e.Id)) };
            Send(who);
        }

        /// <summary>Ataque combinado: duas alas se posicionam em lados diferentes, fora da vista, e entram juntas.</summary>
        private void Pincer(int team, List<Enemy> bots, ITargetView foe)
        {
            Rng rng = _w.Rng;
            Vec3? mid = Near(foe.Pos, 5);
            if (bots.Count < 2 || mid == null) return;
            Vec3 at = mid.Value, eye = new Vec3(foe.Pos.X, foe.EyeY, foe.Pos.Z);
            Vec3? one = null, two = null;
            for (int i = 0; i < 24 && two == null; i++)
            {
                float a = rng.Range(0, Mathx.Pi * 2), r = rng.Range(13, 20);
                Vec3? q = Near(new Vec3(at.X + MathF.Cos(a) * r, at.Y, at.Z + MathF.Sin(a) * r), 2);
                if (q == null) continue;
                Vec3 p = q.Value;
                if (i <= 15 && _w.Phys.Clear(new Vec3(p.X, p.Y + 1.5f, p.Z), eye, G.Sight)) continue;
                if (one == null) one = p; else if (DoctrineRules.Angle(p, one.Value, at) > 1.2f) two = p;
            }
            if (one == null || two == null) return;
            // Cada um vai pela ala mais próxima, sem deixar nenhuma vazia.
            List<Enemy> order = bots.OrderBy(e => Vec3.Flat(e.Pos, one.Value) - Vec3.Flat(e.Pos, two.Value)).ToList();
            var wings = new Dictionary<int, Vec3>();
            for (int i = 0; i < order.Count; i++) wings[order[i].Id] = i < (order.Count + 1) / 2 ? one.Value : two.Value;
            _push[team] = new Push { At = at, Until = _time + 28, Who = new HashSet<int>(wings.Keys), Wings = wings, Go = _time + 12 };
            Send(bots);
        }
        /// <summary>Lados diferentes do ataque combinado em andamento: 0 sem ataque, 2 com as duas alas.</summary>
        public int Wings(int team) => _push[team]?.Wings?.Values.Distinct().Count() ?? 0;

        /// <summary>Todos os que restam já estão na posição combinada, ou o tempo de espera acabou.</summary>
        private bool Ready(Push p, int team)
        {
            if (_time < p.Go) foreach (Enemy e in Bots(team)) if (p.Wings.TryGetValue(e.Id, out Vec3 w) && !e.SeesTarget && Vec3.Flat(e.Pos, w) > 5) return false;
            p.Go = 0;
            return true;
        }

        /// <summary>Com estratégia, ninguém anda sozinho: cada trio segue o primeiro dele, ou nulo se este é quem guia.</summary>
        private Enemy Leader(Enemy e)
        {
            List<Enemy> bots = Bots(e.Team);
            bots.Sort((a, b) => a.Id - b.Id);
            int i = bots.IndexOf(e);
            if (i < 0) return null;
            Enemy lead = bots[i - i % Fireteam];
            return lead != e ? lead : null;
        }

        /// <summary>Para onde um bot sem alvo vai agora.</summary>
        public Vec3? Goal(Enemy e)
        {
            if (War != null) return War.Goal(e);
            Rng rng = _w.Rng;
            NavGrid nav = _w.Nav;
            Push push = Board.Solo ? null : _push[e.Team];
            if (push?.Wings != null && push.Wings.TryGetValue(e.Id, out Vec3 wing) && !Ready(push, e.Team)) return Vec3.Flat(e.Pos, wing) > 3 ? wing : (Vec3?)null;
            if (push != null && push.Who.Contains(e.Id) && Vec3.Flat(e.Pos, push.At) > 5) return Near(push.At, 4);
            Enemy lead = _w.Level.Difficulty.Doctrine != null ? Leader(e) : null;
            if (lead != null) return Vec3.Flat(e.Pos, lead.Pos) > 6 ? Near(lead.Pos, 5) : null;
            _people.Clear();
            foreach (ISafeTarget p in _w.People) if (p.Team == e.Team && p.Alive) _people.Add(p);
            double luck = rng.Next();
            if (_people.Count > 0 && luck < 0.2) return Near(_people[e.Id % _people.Count].Pos, 7);
            ITargetView foe = FoeOf(e.Team);
            // Uma ideia vaga de onde está a briga, nunca a posição exata.
            if (foe != null && luck < 0.8) return Near(foe.Pos, 13);
            for (int i = 0; i < 8; i++)
            {
                Vec3 p = nav.Point(nav.Open[rng.Int(0, nav.Open.Length - 1)]);
                float d = Vec3.Flat(p, e.Pos);
                if (d > 12 && d < 60) return p;
            }
            return null;
        }

        private Vec3? Near(Vec3 p, float r) => SpawnsRules.Near(_w.Nav, _w.Rng, p, r);
    }
}
