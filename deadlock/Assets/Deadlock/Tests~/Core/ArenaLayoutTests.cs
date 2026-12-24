using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>O que toda fase nova tem de cumprir. Vale para cada uma registrada em ArenaPlans.</summary>
    [TestFixtureSource(nameof(Ids))]
    public class ArenaLayoutTests
    {
        public static IEnumerable<string> Ids => ArenaPlans.All.Select(p => p.Id);
        private static readonly Side[] Sides = { Side.Attack, Side.Defense };
        private static readonly Site[] Sites = { Site.A, Site.B };
        private const int Crowd = 8;

        private readonly string _id;
        private ArenaSurvey _s;
        private List<List<Vec3>> _lanes;
        public ArenaLayoutTests(string id) { _id = id; }

        [OneTimeSetUp]
        public void Load()
        {
            var plan = ArenaPlans.Get(_id);
            _s = new ArenaSurvey(Levels.All().First(l => l.Id == _id), plan, plan.Arena);
            _lanes = plan.Lanes.Select(_s.LanePath).ToList();
        }
        private Vec3 Home => ArenaRules.Middle(_s.Nav, _s.Arena.Bases.Attack);
        private bool Reach(Vec3 p) => _s.Nav.FindPath(Home, p).Count > 0;

        [Test] public void OModoBombaUsaODesenhoRegistrado() => Assert.That(ArenaRules.Get(_id), Is.SameAs(_s.Plan.Arena));

        [Test]
        public void TodoLugarItemEBaseSeAlcancaAndando()
        {
            var bad = _s.Plan.Callouts.Where(c => !Reach(c.P)).Select(c => c.Name).Concat(_s.Level.Pickups.Where(k => !Reach(k.P)).Select(k => $"{k.Kind} {k.P}")).ToList();
            foreach (Site s in Sites) if (!Reach(ArenaRules.Middle(_s.Nav, _s.Arena.Sites[s]))) bad.Add($"ponto {s}");
            if (!Reach(ArenaRules.Middle(_s.Nav, _s.Arena.Bases.Defense))) bad.Add("base da defesa");
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void TresRotasSeparadasLigamAsBases()
        {
            Assert.That(_lanes, Has.Count.EqualTo(3));
            Assert.That(_lanes.All(p => p.Count > 0), Is.True);
            float shortest = _lanes.Min(ArenaSurvey.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(ArenaSurvey.Length(_lanes[i]), Is.LessThan(shortest * 1.6f), _s.Plan.Lanes[i].Name);
                for (int k = i + 1; k < 3; k++) Assert.That(_s.Shared(_lanes[i], _lanes[k]), Is.LessThan(0.1f), $"{i} e {k}");
            }
        }

        [Test]
        public void DaParaTrocarDeRotaNoMeioDoCaminho()
        {
            // A ordem é lado, meio, lado: cada lado se liga ao meio em pelo menos dois trechos.
            foreach (int side in new[] { 0, 2 }) Assert.That(_s.Crossings(_lanes[1], _lanes[side]).Count(d => d < 45), Is.GreaterThanOrEqualTo(2), _s.Plan.Lanes[side].Name);
        }

        [Test] public void CadaPontoTemPeloMenosDuasEntradas() { foreach (Site s in Sites) Assert.That(_s.Entrances(s), Is.GreaterThanOrEqualTo(2), s.ToString()); }

        [Test]
        public void ADefesaChegaDeUmAQuatroSegundosAntes()
        {
            var lead = new float[2];
            for (int i = 0; i < 2; i++)
            {
                float attack = _s.Arrival(Side.Attack, Sites[i]), defense = _s.Arrival(Side.Defense, Sites[i]); lead[i] = attack - defense;
                TestContext.Out.WriteLine($"{_id} {Sites[i]}: ataque {attack:0.0} s, defesa {defense:0.0} s");
                Assert.That(attack, Is.LessThan(20)); Assert.That(lead[i], Is.InRange(1f, 4f), Sites[i].ToString());
            }
            Assert.That(MathF.Abs(lead[0] - lead[1]), Is.LessThan(1));
        }

        [Test]
        public void NinguemVeAOutraBaseNemOPontoDaBaseDoAtaque()
        {
            var a = _s.Arena;
            Assert.That(_s.Peek(a.Bases.Attack, a.Bases.Defense), Is.Null, "base a base");
            Assert.That(_s.Peek(a.Sites.A, a.Sites.B), Is.Null, "A a B");
            foreach (Site s in Sites) { Assert.That(_s.Peek(a.Bases.Attack, a.Sites[s]), Is.Null, $"ataque a {s}"); Assert.That(_s.Peek(a.Bases.Defense, a.Sites[s]), Is.Null, $"defesa a {s}"); }
        }

        [Test]
        public void HaCombateCurtoMedioELongoSemVisaoDePontaAPonta()
        {
            var views = _s.Views(); float Part(float from, float to) => views.Count(v => v.D >= from && v.D < to) / (float)views.Count;
            TestContext.Out.WriteLine($"{_id}: curto {Part(0, 14):P0}, médio {Part(14, 30):P0}, longo {Part(30, 999):P0}");
            foreach (var (from, to) in new[] { (0f, 14f), (14f, 30f), (30f, 999f) }) Assert.That(Part(from, to), Is.GreaterThan(0.1f), $"de {from} a {to} m");
            var far = _s.LongestSight(); Vec3 size = _s.Level.BoundsMax - _s.Level.BoundsMin;
            Assert.That(far.D, Is.LessThan(MathF.Min(80, 0.65f * MathF.Max(size.X, size.Z))), $"{far.A} a {far.B}");
        }

        [Test] public void OsPontosTemAbrigo() { foreach (Site s in Sites) Assert.That(_s.Cover(s), Is.GreaterThan(0.8f), s.ToString()); }

        [Test]
        public void OitoContraOitoCabemNasBasesENasEquipes()
        {
            foreach (Side side in Sides) for (int seed = 1; seed <= 20; seed++) Assert.That(ArenaRules.BaseSpots(_s.Nav, new Rng(seed), _s.Arena.Bases[side], Crowd), Has.Count.EqualTo(Crowd));
            for (int seed = 1; seed <= 10; seed++)
            {
                var rng = new Rng(seed); (Vec3 mine, Vec3 theirs) = SpawnsRules.PickBases(_s.Nav, _s.Phys, rng);
                var one = SpawnsRules.Around(_s.Nav, _s.Phys, rng, mine, Array.Empty<Vec3>(), Crowd); var two = SpawnsRules.Around(_s.Nav, _s.Phys, rng, theirs, one, Crowd);
                Assert.That(one.Count + two.Count, Is.EqualTo(Crowd * 2)); Assert.That(one.SelectMany(p => two.Select(q => Vec3.Flat(p, q))).Min(), Is.GreaterThan(12), $"semente {seed}");
            }
        }

        [Test]
        public void CadaUmPorSiTemNascimentosEspalhadosQueNaoSeVeem()
        {
            Vec3[] spots = _s.Plan.Solo; Assert.That(spots, Has.Length.GreaterThanOrEqualTo(24));
            Assert.That(spots.Where(p => !_s.Nav.Walkable(p) || !Reach(p)), Is.Empty);
            for (int i = 0; i < spots.Length; i++) for (int k = i + 1; k < spots.Length; k++)
            {
                float d = Vec3.Flat(spots[i], spots[k]);
                Assert.That(d + MathF.Abs(spots[i].Y - spots[k].Y) * 2, Is.GreaterThan(8), $"{spots[i]} {spots[k]}");
                if (d < 32) Assert.That(_s.Sees(spots[i], spots[k]), Is.False, $"{spots[i]} vê {spots[k]}");
            }
            // Espalhados pela área toda: de qualquer lugar há um por perto.
            Assert.That(_s.Nav.Open.Where((_, i) => i % 9 == 0).Select(_s.Nav.Point).Where(p => spots.Min(q => Vec3.Flat(p, q)) > 28), Is.Empty);
        }

        [Test] public void NadaFicaSobreposto() => Assert.That(_s.Overlaps(), Is.Empty);
        [Test] public void NadaFlutua() => Assert.That(_s.Floating(), Is.Empty);
        [Test] public void NenhumPisoPiscaComOutro() => Assert.That(_s.Flicker(), Is.Empty);

        [Test]
        public void NenhumPontoDeNavegacaoFicaDentroDePiso()
        {
            NavGrid n = _s.Nav; int bad = 0;
            for (int i = 0; i < n.Size; i++) if (!_s.Phys.Clear(new Vec3(n.Px[i], n.Py[i] + 0.02f, n.Pz[i]), new Vec3(n.Px[i], n.Py[i] + 1.6f, n.Pz[i]), G.Sight)) bad++;
            Assert.That(bad, Is.EqualTo(0));
        }

        /// <summary>Lista nascimentos para o campo Solo de uma fase: ARENA_SPOTS=id</summary>
        [Test]
        public void SugereNascimentos()
        {
            if (Environment.GetEnvironmentVariable("ARENA_SPOTS") != _id) return;
            TestContext.Out.WriteLine(string.Join(", ", _s.Scatter(32).Select(p => FormattableString.Invariant($"V({p.X:0.##}, {p.Y:0.##}, {p.Z:0.##})"))));
        }

        /// <summary>Refaz docs/unity/fases/[id].svg: ARENA_SVG=1 tools/unity/check.sh test ArenaLayout</summary>
        [Test]
        public void DesenhaAPlanta()
        {
            string svg = _s.Svg(); Assert.That(svg, Does.EndWith("</svg>"));
            if (Environment.GetEnvironmentVariable("ARENA_SVG") != "1") return;
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "unity"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null); File.WriteAllText(Path.Combine(dir.FullName, "docs", "unity", "fases", _id + ".svg"), svg);
        }
    }
}
