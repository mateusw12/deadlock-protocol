using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Conquista: dominar setores rende pontos, e quem cai volta em um setor do time. Minutes 0 é sem limite de tempo; KillLimit não conta.</summary>
    public sealed class ConquestConfig : MatchConfig
    {
        /// <summary>Pontos que encerram a partida.</summary>
        public int Points = 500;
        public ConquestConfig() { PerTeam = 8; Minutes = 20; }
    }

    public static class ConquestRules
    {
        public static readonly IReadOnlyList<int> Minutes = new[] { 15, 20, 30, 0 };
        public static readonly IReadOnlyList<int> Points = new[] { 250, 500, 1000 };
        public const int MinTeam = 4, MaxTeam = 16;
        /// <summary>Segundos no chão: dá tempo de escolher onde voltar.</summary>
        public const float Respawn = 7;
        /// <summary>Segundos de cada etapa (neutralizar, tomar) com uma pessoa; cada uma a mais, até Crowd, soma Help da velocidade.</summary>
        public const float Stage = 8, Help = 0.5f;
        public const int Crowd = 3;
        /// <summary>De quantos em quantos segundos cada setor dominado rende um ponto.</summary>
        public const float Income = 5;
        private const string Key = "conquest";

        /// <summary>O mapa tem as duas bases e ao menos um setor entre elas.</summary>
        public static bool Fits(LevelDef l) => l.Sectors.Count >= 3;

        public static void Bound(ConquestConfig c)
        {
            c.PerTeam = Math.Min(MaxTeam, Math.Max(MinTeam, c.PerTeam));
            if (c.Rivals != 0) c.Rivals = Math.Min(MaxTeam, Math.Max(MinTeam, c.Rivals));
            if (c.Points <= 0) c.Points = new ConquestConfig().Points;
            c.KillLimit = 0;
        }

        /// <summary>Aceita qualquer coisa guardada e troca o que não serve pelo padrão.</summary>
        public static ConquestConfig Parse(string raw, int levels)
        {
            var o = new ConquestConfig(); var d = Json.ParseObject(raw);
            if (d == null) return o;
            if (MatchConfigRules.Whole(d, "level", 0, levels - 1, out int level)) o.Level = level;
            MatchConfigRules.ReadSizes(d, o, MaxTeam);
            o.Minutes = MatchConfigRules.Listed(d, "minutes", Minutes, o.Minutes);
            o.Points = MatchConfigRules.Listed(d, "points", Points, o.Points);
            if (Names.TryParse(d.Text("skill"), out BotSkill skill)) o.Skill = skill;
            if (Names.TryParse(d.Text("squad"), out SquadId squad)) o.Squad = squad;
            o.FriendlyFire = d.Is("friendlyFire");
            Bound(o);
            return o;
        }
        public static ConquestConfig Load(ISaveStore store, int levels) => Parse(Storage.Read(store, Key), levels);
        public static bool Store(ISaveStore store, ConquestConfig c) => Storage.Write(store, Key, Write(c));
        public static string Write(ConquestConfig c) => Json.Write(new JsonObject
        {
            ["level"] = c.Level, ["perTeam"] = c.PerTeam, ["rivals"] = c.Rivals, ["minutes"] = c.Minutes, ["points"] = c.Points, ["skill"] = Names.Of(c.Skill), ["squad"] = Names.Of(c.Squad), ["friendlyFire"] = c.FriendlyFire,
        });
    }

    /// <summary>Situação de um setor. Time -1 é ninguém.</summary>
    public sealed class Sector
    {
        public readonly SectorDef Def; public readonly int Index;
        public int Owner = -1, Taking = -1;
        /// <summary>0 a 1 da etapa em curso: neutralizar o do outro ou tomar o neutro.</summary>
        public float Progress;
        /// <summary>Gente de pé de cada time dentro dele.</summary>
        public readonly int[] Inside = new int[2];
        public bool Contested => Inside[0] > 0 && Inside[1] > 0;
        public Sector(SectorDef def, int index) { Def = def; Index = index; }
        public bool Holds(Vec3 p) => Vec3.Flat(p, Def.P) <= Def.Radius && p.Y > Def.P.Y - 3 && p.Y < Def.P.Y + 9;
        /// <summary>O time pode voltar por aqui.</summary>
        public bool Open(int team) => Owner == team && Inside[1 - team] == 0;
    }

    /// <summary>Setores de uma partida: captura, renda, lugar de volta e para onde cada bot vai. O resto (cair, voltar, placar) é da TeamMatch.</summary>
    public sealed class Conquest
    {
        /// <summary>Só os que se capturam, a partir da base do time 0.</summary>
        public readonly Sector[] Sectors;
        private readonly SectorDef[] _bases;
        private readonly MatchWorld _w;
        private readonly Scoreboard _board;
        /// <summary>Setor de cada bot, pelo id.</summary>
        private readonly Dictionary<int, int> _task = new Dictionary<int, int>();
        private readonly List<Watcher> _eyes = new List<Watcher>();
        private float _income = ConquestRules.Income;

        public Conquest(MatchWorld w, Scoreboard board)
        {
            if (!ConquestRules.Fits(w.Level)) throw new ArgumentException($"O cenário {w.Level.Id} não tem setores.");
            _w = w; _board = board;
            var all = w.Level.Sectors; int n = all.Count;
            _bases = new[] { all[0], all[n - 1] };
            Sectors = new Sector[n - 2];
            for (int i = 0; i < Sectors.Length; i++) Sectors[i] = new Sector(all[i + 1], i);
        }

        public int Held(int team) { int n = 0; foreach (Sector s in Sectors) if (s.Owner == team) n++; return n; }
        /// <summary>Setor onde está o ponto, contando de 1; 0 é fora.</summary>
        public int At(Vec3 p) { foreach (Sector s in Sectors) if (s.Holds(p)) return s.Index + 1; return 0; }

        public void Update(float dt)
        {
            foreach (Sector s in Sectors) s.Inside[0] = s.Inside[1] = 0;
            for (int i = 0; i < _w.Targets.Count; i++)
            {
                ITargetView t = _w.Targets[i];
                if (t.Alive && (t.Team == 0 || t.Team == 1)) { int at = At(t.Pos); if (at > 0) Sectors[at - 1].Inside[t.Team]++; }
            }
            foreach (Sector s in Sectors) Take(s, dt);
            _income -= dt;
            if (_income > 0) return;
            _income += ConquestRules.Income;
            for (int team = 0; team < 2; team++) _board.Gain(team, Held(team));
        }

        private void Take(Sector s, float dt)
        {
            if (s.Contested) return;
            int team = s.Inside[0] > 0 ? 0 : s.Inside[1] > 0 ? 1 : -1;
            float step = dt / ConquestRules.Stage;
            if (team >= 0) step *= 1 + ConquestRules.Help * (Math.Min(ConquestRules.Crowd, s.Inside[team]) - 1);
            // Vazio, do dono ou começado pelo outro time: o que foi feito se desfaz primeiro.
            if (team < 0 || team == s.Owner || (s.Taking >= 0 && s.Taking != team))
            {
                s.Progress = MathF.Max(0, s.Progress - step);
                if (s.Progress == 0) s.Taking = -1;
                return;
            }
            s.Taking = team;
            s.Progress += step;
            if (s.Progress < 1) return;
            int was = s.Owner;
            s.Owner = was < 0 ? team : -1;
            s.Progress = 0;
            if (s.Owner == team) s.Taking = -1;
            _w.Emit(new SectorChange { Sector = s.Index, Owner = s.Owner, By = team });
        }

        // ------------------------------------------------ volta

        /// <param name="pick">0 é a base; os setores contam de 1. Setor perdido ou em disputa vale a base.</param>
        public Vec3 Spawn(int team, int pick)
        {
            SectorDef d = pick > 0 && pick <= Sectors.Length && Sectors[pick - 1].Open(team) ? Sectors[pick - 1].Def : _bases[team];
            _eyes.Clear();
            foreach (ITargetView t in _w.Targets) if (t.Team != team && t.Alive) _eyes.Add(new Watcher(t));
            Vec3? hidden = null, free = null; int from = d.Spawns.Count > 0 ? _w.Rng.Int(0, d.Spawns.Count - 1) : 0;
            for (int i = 0; i < d.Spawns.Count && hidden == null; i++)
            {
                Vec3 p = d.Spawns[(from + i) % d.Spawns.Count];
                if (Busy(p)) continue;
                free ??= p;
                if (!SpawnsRules.Exposed(_w.Phys, p, _eyes)) hidden = p;
            }
            for (int i = 0; i < 12 && hidden == null && free == null; i++) { Vec3? p = SpawnsRules.Near(_w.Nav, _w.Rng, d.P, d.Radius); if (p != null && !Busy(p.Value)) free = p; }
            return hidden ?? free ?? (d.Spawns.Count > 0 ? d.Spawns[from] : d.P);
        }
        private bool Busy(Vec3 p) { foreach (ITargetView t in _w.Targets) if (t.Alive && Vec3.Flat(t.Pos, p) < 1.4f && MathF.Abs(t.Pos.Y - p.Y) < 2) return true; return false; }

        /// <summary>Bot volta pelo setor do time mais perto de um que ainda não é dele; às vezes, pela base.</summary>
        public int BotPick(int team)
        {
            int best = 0; float top = float.PositiveInfinity;
            foreach (Sector s in Sectors)
            {
                if (!s.Open(team)) continue;
                foreach (Sector o in Sectors) if (o.Owner != team) { float d = Vec3.Flat(o.Def.P, s.Def.P) * _w.Rng.Range(0.7f, 1.4f); if (d < top) { top = d; best = s.Index + 1; } }
            }
            return best > 0 && _w.Rng.Next() < 0.15 ? 0 : best;
        }

        // ------------------------------------------------ bots

        /// <summary>Quem avança escolhe setor alheio; quem espera, por jeito, cuida dos que o time tem. Quem está tomando um não sai antes.</summary>
        /// <param name="lead">Quem guia o grupo, com tática de equipe: vão para o mesmo setor.</param>
        public Vec3? Goal(Enemy e, Enemy lead = null)
        {
            if (lead != null && _task.TryGetValue(lead.Id, out int with))
            {
                _task[e.Id] = with; Sector to = Sectors[with];
                return SpawnsRules.Near(_w.Nav, _w.Rng, to.Def.P, to.Def.Radius * 0.75f);
            }
            int team = e.Team; Sector best = null; float top = float.NegativeInfinity;
            foreach (Sector s in Sectors)
            {
                bool mine = s.Owner == team, here = s.Holds(e.Pos); int mates = 0;
                foreach (ITargetView t in _w.Targets) if (t is Enemy o && o != e && o.Team == team && o.Alive && _task.TryGetValue(o.Id, out int at) && at == s.Index) mates++;
                float v = mine ? s.Inside[1 - team] > 0 || s.Taking == 1 - team ? 1.25f : 0.55f * (1 - e.Def.Aggression) : 1 + 0.25f * e.Def.Aggression;
                if (here && !mine) v += 1;
                // Longe só vale a pena se ninguém está indo.
                v += -Vec3.Flat(s.Def.P, e.Pos) / 140 - mates * (mine ? 0.3f : 0.2f) + _w.Rng.Range(0, 0.25f);
                if (v > top) { top = v; best = s; }
            }
            _task[e.Id] = best.Index;
            return SpawnsRules.Near(_w.Nav, _w.Rng, best.Def.P, best.Def.Radius * 0.75f);
        }
        /// <summary>Setor para onde este bot vai, ou -1.</summary>
        public int TaskOf(int bot) => _task.TryGetValue(bot, out int s) ? s : -1;
        public void Forget(int bot) => _task.Remove(bot);
    }
}
