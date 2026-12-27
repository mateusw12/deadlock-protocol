using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>O que um mapa grande de Conquista tem de cumprir: o mesmo do Galpão 12, mais setores, bases e nascimentos.</summary>
    [TestFixtureSource(nameof(Plans))]
    public class ConquestLayoutTests
    {
        public static IEnumerable<string> Plans => new[] { ArenaVillage.Plan.Id, ArenaRuins.Plan.Id };
        private static ArenaPlan PlanOf(string id) => id == ArenaRuins.Plan.Id ? ArenaRuins.Plan : ArenaVillage.Plan;

        private readonly string _id;
        private ArenaSurvey _s;
        private List<List<Vec3>> _lanes;
        public ConquestLayoutTests(string id) { _id = id; }

        [OneTimeSetUp]
        public void Load()
        {
            var plan = PlanOf(_id);
            _s = new ArenaSurvey(Levels.All().First(l => l.Id == _id), plan, plan.Arena);
            _lanes = plan.Lanes.Select(_s.LanePath).ToList();
        }
        private List<SectorDef> Sectors => _s.Level.Sectors;
        private SectorDef[] Flags => Sectors.Where(s => !s.Id.StartsWith("base-")).ToArray();
        private SectorDef Attack => Sectors.First(s => s.Id == "base-attack");
        private SectorDef Defense => Sectors.First(s => s.Id == "base-defense");
        private bool Reach(Vec3 p) => _s.Nav.FindPath(Attack.P, p).Count > 0;

        [Test]
        public void TemDuasBasesECincoSetores()
        {
            Assert.That(Sectors.Select(s => s.Id), Is.Unique);
            Assert.That(Flags, Has.Length.EqualTo(5));
            Assert.That(Sectors[0], Is.SameAs(Attack)); Assert.That(Sectors[Sectors.Count - 1], Is.SameAs(Defense));
            for (int i = 0; i < Sectors.Count; i++) for (int k = i + 1; k < Sectors.Count; k++) Assert.That(Vec3.Flat(Sectors[i].P, Sectors[k].P), Is.GreaterThan(Sectors[i].Radius + Sectors[k].Radius + 8), $"{Sectors[i].Name} e {Sectors[k].Name}");
        }

        [Test]
        public void TudoSeAlcancaAndando()
        {
            var bad = _s.Plan.Callouts.Where(c => !Reach(c.P)).Select(c => c.Name)
                .Concat(_s.Level.Pickups.Where(k => !Reach(k.P) || !_s.Nav.Walkable(k.P)).Select(k => $"{k.Kind} {k.P}"))
                .Concat(Sectors.Where(s => !Reach(s.P) && _s.Nav.Nearest(s.P, s.Radius / 2) < 0).Select(s => s.Name))
                .Concat(Sectors.SelectMany(s => s.Spawns.Where(p => !_s.Nav.Walkable(p) || !Reach(p)).Select(p => $"{s.Name} {p}"))).ToList();
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void CadaSetorTemOndeNascer()
        {
            foreach (var s in Sectors)
            {
                Assert.That(s.Spawns, Has.Count.GreaterThanOrEqualTo(16), s.Name);
                Assert.That(s.Spawns.Max(p => Vec3.Flat(p, s.P)), Is.LessThan(s.Radius + 8), s.Name);
                for (int i = 0; i < s.Spawns.Count; i++) for (int k = i + 1; k < s.Spawns.Count; k++) Assert.That(Vec3.Flat(s.Spawns[i], s.Spawns[k]), Is.GreaterThan(1.3f), s.Name);
            }
        }

        [Test]
        public void NinguemNasceAVistaDoInimigo()
        {
            var seen = new List<string>();
            foreach (var p in Attack.Spawns) foreach (var q in Defense.Spawns) if (_s.Sees(p, q)) seen.Add($"bases: {p} vê {q}");
            // Da base inimiga não se atira em quem nasce num setor, nem de um setor se vê quem nasce noutro.
            foreach (var (mine, theirs) in new[] { (Attack, Defense), (Defense, Attack) })
                foreach (var s in Sectors.Where(s => s != theirs)) foreach (var p in mine.Spawns) foreach (var q in s == mine ? new List<Vec3>() : s.Spawns) if (s == theirs && _s.Sees(p, q)) seen.Add($"{mine.Name} vê {s.Name}");
            var flags = Flags;
            for (int i = 0; i < flags.Length; i++) for (int k = i + 1; k < flags.Length; k++)
                foreach (var p in flags[i].Spawns) foreach (var q in flags[k].Spawns) if (_s.Sees(p, q)) seen.Add($"{flags[i].Name} {p} vê {flags[k].Name} {q}");
            foreach (var home in new[] { Attack, Defense }) foreach (var s in flags) foreach (var p in home.Spawns) foreach (var q in s.Spawns) if (_s.Sees(p, q)) seen.Add($"{home.Name} {p} vê {s.Name} {q}");
            Assert.That(seen.Take(20), Is.Empty, $"{seen.Count} pares");
        }

        [Test]
        public void OsDoisTimesChegamEmTemposParecidos()
        {
            float Time(SectorDef a, SectorDef b) => _s.Route(a.P, b.P) / ArenaSurvey.Pace;
            var a = Flags.Select(f => Time(Attack, f)).OrderBy(t => t).ToArray(); var d = Flags.Select(f => Time(Defense, f)).OrderBy(t => t).ToArray();
            foreach (var f in Flags) TestContext.Out.WriteLine($"{_id} {f.Name}: ataque {Time(Attack, f):0.0} s, defesa {Time(Defense, f):0.0} s");
            TestContext.Out.WriteLine($"base a base {Time(Attack, Defense):0.0} s");
            for (int i = 0; i < a.Length; i++) Assert.That(MathF.Abs(a[i] - d[i]), Is.LessThan(5), $"{i + 1}º setor mais perto: {a[i]:0.0} e {d[i]:0.0}");
            Assert.That(a[0], Is.InRange(8f, 16f)); Assert.That(d[0], Is.InRange(8f, 16f)); Assert.That(a[^1], Is.LessThan(50)); Assert.That(d[^1], Is.LessThan(50));
        }

        [Test]
        public void TresRotasLigamAsBases()
        {
            Assert.That(_lanes.Select(p => p.Count), Is.All.GreaterThan(0));
            float shortest = _lanes.Min(ArenaSurvey.Length);
            for (int i = 0; i < 3; i++)
            {
                TestContext.Out.WriteLine($"{_id} {_s.Plan.Lanes[i].Name}: {ArenaSurvey.Length(_lanes[i]):0} m");
                Assert.That(ArenaSurvey.Length(_lanes[i]), Is.LessThan(shortest * 1.6f), _s.Plan.Lanes[i].Name);
                for (int k = i + 1; k < 3; k++) Assert.That(_s.Shared(_lanes[i], _lanes[k]), Is.LessThan(0.15f), $"{i} e {k}");
            }
        }

        /// <summary>Três caminhos separados entre setores vizinhos: cada um foge dos anteriores no miolo do trajeto.</summary>
        [Test]
        public void SetoresVizinhosTemTresCaminhos()
        {
            var bad = new List<string>();
            foreach (var a in Flags)
                foreach (var b in Flags.Where(o => o != a).OrderBy(o => Vec3.Flat(a.P, o.P)).Take(2))
                {
                    var used = new bool[_s.Nav.Size]; int from = _s.Nav.Nearest(a.P, 4), to = _s.Nav.Nearest(b.P, 4), found = 0; float direct = 0;
                    for (int round = 0; round < 6 && found < 3; round++)
                    {
                        var path = _s.Nav.Search(from, to, n => used[n]).ConvertAll(_s.Nav.Point);
                        var middle = path.Where(p => Vec3.Flat(p, a.P) > 9 && Vec3.Flat(p, b.P) > 9).ToList();
                        if (path.Count == 0) break;
                        if (round == 0) direct = ArenaSurvey.Length(path);
                        int taken = middle.Count(p => used[_s.Nav.Nearest(p)]);
                        if (taken < middle.Count * 0.2f && ArenaSurvey.Length(path) < direct * 2.6f) found++;
                        foreach (var p in middle) _s.Nav.Mark(p, 3f, 1, used);
                    }
                    if (found < 3) bad.Add($"{a.Name} a {b.Name}: {found}");
                }
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void HaCombateCurtoMedioELongoSemVisaoDePontaAPonta()
        {
            var views = _s.Views(); float Part(float from, float to) => views.Count(v => v.D >= from && v.D < to) / (float)views.Count;
            var far = _s.LongestSight(900);
            TestContext.Out.WriteLine($"{_id}: curto {Part(0, 14):P0}, médio {Part(14, 30):P0}, longo {Part(30, 999):P0}, acima de 60 m {Part(60, 999):P1}; maior linha {far.D:0} m ({far.A} a {far.B}); piso {_s.PlayableArea:0} m²");
            foreach (var (from, to) in new[] { (0f, 14f), (14f, 30f), (30f, 999f) }) Assert.That(Part(from, to), Is.GreaterThan(0.1f), $"de {from} a {to} m");
            Assert.That(Part(60, 999), Is.LessThan(0.05f), "linhas longas demais");
            Vec3 size = _s.Level.BoundsMax - _s.Level.BoundsMin;
            // Proporção um pouco acima da do Galpão 12 (0,65), sem o teto de 80 m, que é de um mapa menor. A cauda rara é entre andares de cima e pontas opostas.
            Assert.That(far.D, Is.LessThan(0.7f * MathF.Max(size.X, size.Z)), $"{far.A} a {far.B}");
        }

        [Test]
        public void HaAbrigoPorPerto()
        {
            int n = 0, ok = 0; var bare = new List<Vec3>();
            for (int i = 0; i < _s.Nav.Open.Length; i += 11)
            {
                Vec3 p = _s.Nav.Point(_s.Nav.Open[i]); n++; bool near = false;
                for (int k = 0; k < 16 && !near; k++) { float a = k * MathF.PI / 8; near = _s.Phys.Raycast(new Vec3(p.X, p.Y + 0.7f, p.Z), new Vec3(MathF.Sin(a), 0, MathF.Cos(a)), 5, G.Sight, out _); }
                if (near) ok++; else bare.Add(p);
            }
            TestContext.Out.WriteLine($"{_id}: abrigo a menos de 5 m em {ok / (float)n:P0} do piso; descampados: {string.Join(" ", bare.Where((_, i) => i % Math.Max(1, bare.Count / 25) == 0))}");
            Assert.That(ok / (float)n, Is.GreaterThan(0.85f));
            foreach (var s in Flags)
            {
                var near = _s.Nav.Open.Select(_s.Nav.Point).Where(p => Vec3.Flat(p, s.P) < s.Radius && MathF.Abs(p.Y - s.P.Y) < 1).Where((_, i) => i % 3 == 0).ToList();
                float covered = near.Count(p => Enumerable.Range(0, 16).Any(k => _s.Phys.Raycast(new Vec3(p.X, p.Y + 0.7f, p.Z), new Vec3(MathF.Sin(k * MathF.PI / 8), 0, MathF.Cos(k * MathF.PI / 8)), 3, G.Sight, out _))) / (float)near.Count;
                Assert.That(covered, Is.GreaterThan(0.75f), s.Name);
            }
        }

        [Test]
        public void CadaUmPorSiTemNascimentosEspalhadosQueNaoSeVeem()
        {
            Vec3[] spots = _s.Plan.Solo; Assert.That(spots, Has.Length.GreaterThanOrEqualTo(32));
            Assert.That(spots.Where(p => !_s.Nav.Walkable(p) || !Reach(p)), Is.Empty);
            for (int i = 0; i < spots.Length; i++) for (int k = i + 1; k < spots.Length; k++)
                if (Vec3.Flat(spots[i], spots[k]) < 32) Assert.That(_s.Sees(spots[i], spots[k]), Is.False, $"{spots[i]} vê {spots[k]}");
        }

        [Test] public void NadaFicaSobreposto() => Assert.That(_s.Overlaps(), Is.Empty);
        [Test] public void NadaFlutua() => Assert.That(_s.Floating(), Is.Empty);
        [Test] public void NenhumPisoPiscaComOutro() => Assert.That(_s.Flicker(), Is.Empty);

        [Test]
        public void NenhumPontoDeNavegacaoFicaDentroDePiso()
        {
            NavGrid n = _s.Nav; var bad = new List<Vec3>();
            for (int i = 0; i < n.Size; i++) if (!_s.Phys.Clear(new Vec3(n.Px[i], n.Py[i] + 0.02f, n.Pz[i]), new Vec3(n.Px[i], n.Py[i] + 1.6f, n.Pz[i]), G.Sight)) bad.Add(n.Point(i));
            Assert.That(bad.Take(10), Is.Empty, $"{bad.Count} nós");
        }

        [Test]
        public void MateriaisEObjetosExistem()
        {
            Assert.That(_s.Level.Solids.Select(x => x.Mat).Distinct().Where(m => !Materials.Has(m)), Is.Empty);
            Assert.That(_s.Level.Props.Select(x => x.Id).Distinct().Where(m => !Props.Has(m)), Is.Empty);
        }

        /// <summary>Custo das regras. ARENA_PERF=1 mede a montagem e três minutos de Conquista com 16 contra 16.</summary>
        [Test]
        public void MedeDesempenho()
        {
            if (Environment.GetEnvironmentVariable("ARENA_PERF") != "1") return;
            var sw = new System.Diagnostics.Stopwatch(); long Mem() => GC.GetTotalMemory(true);
            long m0 = Mem(); sw.Restart(); var level = MatchConfigRules.FreeLevel(Levels.All().First(l => l.Id == _id), BotSkill.Normal); double plan = sw.Elapsed.TotalMilliseconds; long m1 = Mem();
            sw.Restart(); var phys = new ManagedPhysics(level); double tp = sw.Elapsed.TotalMilliseconds; long m2 = Mem();
            sw.Restart(); var nav = new NavGrid(phys, level); double tn = sw.Elapsed.TotalMilliseconds; long m3 = Mem();
            TestContext.Out.WriteLine($"perf fase {plan:0} ms {(m1 - m0) / 1048576.0:0.0} MB; física {tp:0} ms {(m2 - m1) / 1048576.0:0.0} MB; malha {tn:0} ms {(m3 - m2) / 1048576.0:0.0} MB, {nav.Nx}x{nav.Nz}, {nav.Size} nós, {nav.Open.Length} livres");
            TestContext.Out.WriteLine($"perf sólidos {level.Solids.Count} (colidem {level.Solids.Count(x => x.Collider != SolidCollider.None)}), objetos {level.Props.Count}, vidros {level.Fixtures.Panes.Count}, portas {level.Fixtures.Doors.Count}, luzes {level.Lights.Count}");
            foreach (int seed in new[] { 3, 11 })
            {
                long s0 = Mem(); sw.Restart(); var sim = new Simulation(level, new Loadout(), seed, new ConquestConfig { PerTeam = 16, Points = 1000, Minutes = 0 }); double make = sw.Elapsed.TotalMilliseconds; long s1 = Mem();
                var times = new List<double>(); var input = new PlayerInput(); int gc = GC.CollectionCount(0);
                for (int i = 0; i < 60 * 180 && sim.Status == SimStatus.Running; i++) { sw.Restart(); sim.Step(input); times.Add(sw.Elapsed.TotalMilliseconds); sim.Drain(); }
                times.Sort();
                TestContext.Out.WriteLine($"perf semente {seed}: montar {make:0} ms {(s1 - s0) / 1048576.0:0.0} MB; {sim.Enemies.Count} bots; passo médio {times.Average():0.00} ms, p95 {times[(int)(times.Count * 0.95)]:0.00}, p99 {times[(int)(times.Count * 0.99)]:0.00}, pior {times[^1]:0.0}; coletas {GC.CollectionCount(0) - gc}; setores {sim.Match.War.Held(0)} a {sim.Match.War.Held(1)}");
            }
        }

        /// <summary>Lista de arte que o Editor monta para o mapa. ARENA_ART=1 reescreve Art/Manifest/arena_[id].json.</summary>
        [Test]
        public void ListaAArteDoMapa()
        {
            if (Environment.GetEnvironmentVariable("ARENA_ART") != "1") return;
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "unity"))) dir = dir.Parent;
            string Q(string v) => "\"" + v + "\"";
            var props = _s.Level.Props.Select(x => x.Id).Distinct().OrderBy(x => x, StringComparer.Ordinal).Select(x => "{\"id\": " + Q(x) + "}");
            // "glass" vem dos painéis de Fixtures.Panes.
            var mats = _s.Level.Solids.Where(x => x.Visible).Select(x => x.Mat).Append("glass").Distinct().OrderBy(x => x, StringComparer.Ordinal).Select(Q);
            File.WriteAllText(Path.Combine(dir.FullName, "deadlock", "Assets", "Deadlock", "Art", "Manifest", $"arena_{_id}.json"), $"{{\"level\": {Q(_id)},\n\"props\": [{string.Join(",\n", props)}],\n\"surfaces\": [{string.Join(", ", mats)}]}}\n");
        }

        /// <summary>Refaz docs/unity/fases/[id].svg: ARENA_SVG=1 tools/unity/check.sh test ConquestLayout</summary>
        [Test]
        public void DesenhaAPlanta()
        {
            string svg = _s.Svg();
            var lo = _s.Level.BoundsMin;
            string F(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            // Os setores por cima da planta comum.
            string rings = string.Concat(Flags.Select(s => $"<circle cx=\"{F((s.P.X - lo.X) * 9)}\" cy=\"{F(60 + (s.P.Z - lo.Z) * 9)}\" r=\"{F(s.Radius * 9)}\" fill=\"#e0b020\" fill-opacity=\".16\" stroke=\"#e0b020\" stroke-width=\"3\"/><text x=\"{F((s.P.X - lo.X) * 9)}\" y=\"{F(60 + (s.P.Z - lo.Z) * 9 - 14)}\" font-size=\"22\" font-weight=\"700\" text-anchor=\"middle\" fill=\"#ffd860\" stroke=\"#000\" stroke-width=\"4\" paint-order=\"stroke\">{s.Name}</text>"));
            svg = svg.Replace("</svg>", rings + "</svg>");
            Assert.That(svg, Does.EndWith("</svg>"));
            if (Environment.GetEnvironmentVariable("ARENA_SVG") != "1") return;
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "unity"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null); File.WriteAllText(Path.Combine(dir.FullName, "docs", "unity", "fases", _id + ".svg"), svg);
        }

        /// <summary>Lugares abertos para as fotos do mapa (ARENA_CAM=arquivo): grava posição e alvo, em coordenadas do jogo.</summary>
        [Test]
        public void SugereCameras()
        {
            string file = Environment.GetEnvironmentVariable("ARENA_CAM"); if (string.IsNullOrEmpty(file) || _id != "village") return;
            var aims = new (string Name, float X, float Y, float Z)[] { ("praca", -4, 7, -30), ("serraria", -38.5f, 2.5f, 30), ("celeiro", -44, 4, -31), ("estalagem", 46, 4, -31), ("ponte", 24, 1, 14), ("mata", 10, 3, 45), ("rua", -4, 3, 0), ("torre", -4, 11, -28) };
            var lines = new List<string>();
            foreach (var a in aims)
            {
                var target = new Vec3(a.X, a.Y, a.Z); (float Score, Vec3 P) best = (-1, default);
                for (int i = 0; i < _s.Nav.Open.Length; i += 7)
                {
                    var p = _s.Nav.Point(_s.Nav.Open[i]); float d = Vec3.Flat(p, target); if (d < 13 || d > 30) continue;
                    var eye = new Vec3(p.X, p.Y + 1.65f, p.Z); var to = target - eye; float yaw = MathF.Atan2(to.X, to.Z), sum = 0, near = 99;
                    for (int h = -4; h <= 4; h++) for (int v = -1; v <= 1; v++)
                    {
                        float an = yaw + h * 0.13f; var dir = new Vec3(MathF.Sin(an), v * 0.18f, MathF.Cos(an));
                        float len = 60; for (float r = 1; r <= 60; r += 2) if (!_s.Phys.Clear(eye, eye + dir * r, G.Sight)) { len = r; break; }
                        sum += Math.Min(len, 35); near = Math.Min(near, len);
                    }
                    if (near < 4) continue;
                    float score = sum / 27 + (_s.Phys.Clear(eye, target, G.Sight) ? 14 : 0) + Math.Min(near, 8);
                    if (score > best.Score) best = (score, p);
                }
                lines.Add(FormattableString.Invariant($"{a.Name} {best.P.X:0.00} {best.P.Y + 1.65f:0.00} {best.P.Z:0.00} {a.X} {a.Y} {a.Z} {best.Score:0.0}"));
            }
            File.WriteAllLines(file, lines);
        }

        /// <summary>Onde pôr anteparos: os que mais cortam linhas longas e olhares entre setores. ARENA_BLOCK=40 imprime a lista.</summary>
        [Test]
        public void SugereAnteparos()
        {
            if (!int.TryParse(Environment.GetEnvironmentVariable("ARENA_BLOCK"), out int want)) return;
            var pairs = new List<(Vec3 A, Vec3 B, float W)>();
            bool far = Environment.GetEnvironmentVariable("ARENA_FAR") == "1";
            var pts = _s.Nav.Open.Where((_, i) => i % Math.Max(1, _s.Nav.Open.Length / (far ? 3000 : 1100)) == 0).Select(_s.Nav.Point).ToList();
            for (int i = 0; i < pts.Count; i++) for (int k = i + 1; k < pts.Count; k++) { float d = Vec3.Flat(pts[i], pts[k]); if (d > (far ? 92 : 42) && _s.Sees(pts[i], pts[k])) pairs.Add((pts[i], pts[k], d > 70 ? 2.5f : 1)); }
            if (!far) for (int i = 0; i < Sectors.Count; i++) for (int k = i + 1; k < Sectors.Count; k++)
                foreach (var p in Sectors[i].Spawns) foreach (var q in Sectors[k].Spawns) if (_s.Sees(p, q)) pairs.Add((p, q, 4));
            TestContext.Out.WriteLine($"pares: {pairs.Count}");
            // Anteparo: segmento de 7 m, ao longo de X ou Z, em chão livre e fora da estrada, do riacho e das ladeiras.
            var cands = new List<(float X, float Y, float Z, bool Ax)>();
            for (float x = -75; x <= 75; x += 3) for (float z = -58; z <= 58; z += 2) foreach (bool ax in new[] { true, false })
            {
                if (_id == "village" && (x > 13 && x < 28 || z > 9 && z < 19) || Sectors.Any(s => Vec3.Flat(s.P, new Vec3(x, 0, z)) < 4.5f)) continue;
                int n = _s.Nav.Nearest(new Vec3(x, 0.7f, z), 0.6f, 2.2f); if (n < 0) continue; float y = _s.Nav.Py[n];
                bool free = true;
                for (float o = -4.1f; o <= 4.1f && free; o += 0.5f) for (float w = -1.05f; w <= 1.05f && free; w += 0.7f)
                {
                    var p = new Vec3(x + (ax ? o : w), y, z + (ax ? w : o));
                    free = _s.Nav.Walkable(p) && _s.Phys.Clear(new Vec3(p.X, y + 0.15f, p.Z), new Vec3(p.X, y + 6, p.Z), G.Nav);
                }
                if (free) cands.Add((x, y, z, ax));
            }
            bool Cuts((float X, float Y, float Z, bool Ax) c, Vec3 a, Vec3 b)
            {
                float da = c.Ax ? a.Z - c.Z : a.X - c.X, db = c.Ax ? b.Z - c.Z : b.X - c.X; if (da * db > 0 || da == db) return false;
                float t = da / (da - db), u = c.Ax ? a.X + (b.X - a.X) * t - c.X : a.Z + (b.Z - a.Z) * t - c.Z, h = a.Y + 1.6f + (b.Y - a.Y) * t;
                return MathF.Abs(u) < 3.5f && h > c.Y && h < c.Y + 3;
            }
            var chosen = new List<(float X, float Y, float Z, bool Ax)>(); var alive = pairs;
            while (chosen.Count < want)
            {
                float best = 0; (float X, float Y, float Z, bool Ax) pick = default;
                foreach (var c in cands)
                {
                    // Vãos de pelo menos 3 m entre anteparos, para ninguém ficar preso.
                    if (chosen.Any(o => MathF.Abs(o.X - c.X) < (o.Ax ? 3.5f : 0.4f) + (c.Ax ? 3.5f : 0.4f) + 3.2f && MathF.Abs(o.Z - c.Z) < (o.Ax ? 0.4f : 3.5f) + (c.Ax ? 0.4f : 3.5f) + 3.2f)) continue;
                    float n = 0; foreach (var p in alive) if (Cuts(c, p.A, p.B)) n += p.W;
                    if (n > best) { best = n; pick = c; }
                }
                if (best < (far ? 1 : 8)) break;
                chosen.Add(pick); alive = alive.Where(p => !Cuts(pick, p.A, p.B)).ToList();
            }
            TestContext.Out.WriteLine($"restam {alive.Count}");
            TestContext.Out.WriteLine(string.Join(", ", chosen.Select(c => FormattableString.Invariant($"({c.X}, {Math.Round(c.Y, 1)}, {c.Z}, {(c.Ax ? "true" : "false")})"))));
        }

        [Test]
        public void EscolheNascimentosDeCadaUmPorSi()
        {
            if (Environment.GetEnvironmentVariable("ARENA_SOLO") != "1") return;
            TestContext.Out.WriteLine(string.Join(", ", _s.Scatter(32).Select(p => FormattableString.Invariant($"V({p.X}, {Math.Round(p.Y, 2)}, {p.Z})"))));
        }
    }
}
