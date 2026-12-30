using System;
using System.Collections.Generic;
using System.Linq;

namespace Deadlock.Core
{
    /// <summary>
    /// Para onde vai o bot sem alvo, no mata-mata e na Eliminação. Cada um segue o próprio jeito (Temper). Com tática de equipe
    /// (Doctrine.Team), um em cada quatro acompanha outro de longe e, de tempos em tempos, parte do time ataca em alas. No Difícil e no Muito difícil procuram onde não há aliado.
    /// </summary>
    public sealed class SquadPlay
    {
        /// <summary>De quantos em quantos se forma uma dupla com tática de equipe; os outros andam sozinhos.</summary>
        private const int Fireteam = 4;
        /// <summary>Distância que a dupla mantém.</summary>
        private const float Apart = 14;
        /// <summary>Quantos, no máximo, entram num ataque combinado.</summary>
        private const int Strike = 4;
        /// <summary>Destinos sorteados para ficar com o mais longe dos aliados, e a distância a partir da qual tanto faz.</summary>
        private const int Tries = 4;
        private const float Room = 25;

        /// <summary>Wings: onde cada um se posiciona antes de entrar; Go: quando o ataque começa, prontos ou não.</summary>
        private sealed class Push { public Vec3 At; public float Until, Go; public Dictionary<int, Vec3> Wings; }

        /// <summary>Chance de acompanhar alguém do time e, senão, de ir atrás da briga; Loose: quão vaga é a ideia de onde ela está.</summary>
        private struct Habit { public float Join, Hunt, Loose; public Habit(float join, float hunt, float loose) { Join = join; Hunt = hunt; Loose = loose; } }
        /// <summary>Na ordem de Temper.</summary>
        private static readonly Habit[] Habits = { new Habit(0.2f, 0.75f, 13), new Habit(0.05f, 0.95f, 8), new Habit(0.05f, 0.85f, 0), new Habit(0.05f, 0.45f, 26), new Habit(0.65f, 0.8f, 13) };

        private readonly MatchWorld _w;
        private readonly Push[] _push = new Push[2];
        private readonly float[] _nextPush = new float[2];
        private float _time;
        private readonly List<ITargetView> _pool = new List<ITargetView>();
        private readonly List<Enemy> _bots = new List<Enemy>();
        /// <summary>Último destino de cada um.</summary>
        private readonly Dictionary<int, Vec3> _going = new Dictionary<int, Vec3>();

        public SquadPlay(MatchWorld w) { _w = w; Reset(8, 16); }

        private Doctrine Plan => _w.Level.Difficulty.Doctrine;
        public bool Team => Plan != null && Plan.Team;

        /// <summary>Esquece o ataque em curso; o próximo sai entre `min` e `max` segundos.</summary>
        public void Reset(float min, float max)
        {
            for (int i = 0; i < 2; i++) { _push[i] = null; _nextPush[i] = _time + _w.Rng.Range(min, max); }
        }

        public void Update(float dt)
        {
            _time += dt;
            if (Team) for (int team = 0; team < 2; team++) Command(team);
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

        /// <summary>De tempos em tempos, o time avança junto.</summary>
        private void Command(int team)
        {
            Push p = _push[team];
            if (p != null && _time > p.Until) _push[team] = null;
            if (_time < _nextPush[team]) return;
            _nextPush[team] = _time + _w.Rng.Range(Plan.PushMin, Plan.PushMax);
            List<Enemy> bots = Bots(team);
            ITargetView foe = FoeOf(team);
            if (bots.Count < 2 || foe == null) return;
            // Só os mais próximos, e nunca mais que metade: o resto continua espalhado.
            Pincer(team, bots.Where(e => !e.SeesTarget).OrderBy(e => Vec3.Flat(e.Pos, foe.Pos)).Take(Math.Max(2, Math.Min(Strike, bots.Count / 2))).ToList(), foe);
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
            _push[team] = new Push { At = at, Until = _time + 28, Wings = wings, Go = _time + 12 };
            foreach (Enemy e in bots) e.Reroute();
        }
        /// <summary>Lados diferentes do ataque combinado em andamento: 0 sem ataque, 2 com as duas alas.</summary>
        public int Wings(int team) => _push[team]?.Wings.Values.Distinct().Count() ?? 0;

        /// <summary>Todos os que restam já estão na posição combinada, ou o tempo de espera acabou.</summary>
        private bool Ready(Push p, int team)
        {
            if (_time < p.Go) foreach (Enemy e in Bots(team)) if (p.Wings.TryGetValue(e.Id, out Vec3 w) && !e.SeesTarget && Vec3.Flat(e.Pos, w) > 5) return false;
            p.Go = 0;
            return true;
        }

        /// <summary>Com tática, o segundo de cada quatro acompanha o primeiro. Nulo para todos os outros.</summary>
        public Enemy Leader(Enemy e)
        {
            if (!Team) return null;
            List<Enemy> bots = Bots(e.Team);
            bots.Sort((a, b) => a.Id - b.Id);
            int i = bots.IndexOf(e);
            if (i < 0) return null;
            return i % Fireteam == 1 ? bots[i - 1] : null;
        }

        public Vec3? Goal(Enemy e)
        {
            Push push = Team ? _push[e.Team] : null;
            if (push != null && push.Wings.TryGetValue(e.Id, out Vec3 wing))
            {
                if (!Ready(push, e.Team)) return Vec3.Flat(e.Pos, wing) > 3 ? wing : (Vec3?)null;
                if (Vec3.Flat(e.Pos, push.At) > 5) return Near(push.At, 4);
            }
            Enemy lead = Leader(e);
            if (lead != null) return Vec3.Flat(e.Pos, lead.Pos) > Apart ? Near(lead.Pos, Apart * 0.7f) : null;
            Habit h = Habits[(int)e.Def.Temper];
            return Plan != null ? Clear(e, h) : Wander(e, h);
        }

        /// <summary>O destino mais longe de onde os outros do time estão ou vão.</summary>
        private Vec3? Clear(Enemy e, Habit h)
        {
            Vec3? best = null; float top = -1;
            for (int i = 0; i < Tries && top < Room; i++)
            {
                Vec3? p = Wander(e, h);
                if (p == null) continue;
                float room = Room;
                foreach (Enemy o in Bots(e.Team)) if (o != e) { room = MathF.Min(room, Vec3.Flat(p.Value, o.Pos)); if (_going.TryGetValue(o.Id, out Vec3 to)) room = MathF.Min(room, Vec3.Flat(p.Value, to)); }
                if (room > top) { top = room; best = p; }
            }
            if (best != null) _going[e.Id] = best.Value;
            return best;
        }

        private Vec3? Wander(Enemy e, Habit h)
        {
            Rng rng = _w.Rng;
            NavGrid nav = _w.Nav;
            if (rng.Next() < h.Join)
            {
                ITargetView pal = Pal(e);
                if (pal != null) return Near(pal.Pos, 7);
            }
            ITargetView foe = FoeOf(e.Team);
            // Uma ideia vaga de onde está a briga, nunca a posição exata.
            if (foe != null && rng.Next() < h.Hunt) return h.Loose > 0 ? Near(foe.Pos, h.Loose) : Behind(e, foe);
            for (int i = 0; i < 8; i++)
            {
                Vec3 p = nav.Point(nav.Open[rng.Int(0, nav.Open.Length - 1)]);
                float d = Vec3.Flat(p, e.Pos);
                if (d > 12 && d < 60) return p;
            }
            return null;
        }

        /// <summary>De preferência uma pessoa; senão, o aliado mais perto.</summary>
        private ITargetView Pal(Enemy e)
        {
            ITargetView best = null; float top = float.PositiveInfinity;
            foreach (ITargetView t in _w.Targets)
            {
                if (t.Team != e.Team || t.Id == e.Id || !t.Alive) continue;
                float d = Vec3.Flat(t.Pos, e.Pos) - (t is Enemy ? 0 : 30);
                if (d < top) { top = d; best = t; }
            }
            return best;
        }

        /// <summary>Chega pelo lado ou por trás, por onde o adversário não está vendo.</summary>
        private Vec3? Behind(Enemy e, ITargetView foe) =>
            DoctrineRules.FlankSpot(_w.Nav, _w.Phys, _w.Rng, e.Pos, new Foe(foe.Pos, foe.EyeY), e.Pos, _w.Rng.Range(9, 16)) ?? Near(foe.Pos, 13);

        private Vec3? Near(Vec3 p, float r) => SpawnsRules.Near(_w.Nav, _w.Rng, p, r);
    }
}
