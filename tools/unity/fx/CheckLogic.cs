using System; using System.Collections.Generic; using System.Linq; using System.Text; using Deadlock.Core; using Deadlock.Render;
/// <summary>Contas do render sem abrir cena: governador com os casos de tests/governor.test.ts, sugestão de nível, ritmo de quadros e sorteio do clima.</summary>
public static class CheckLogic
{
    private struct Load { public double Px, Base, Ao, Bloom, Shadows; public Load(double px, double b, double ao, double bl, double sh) { Px = px; Base = b; Ao = ao; Bloom = bl; Shadows = sh; } }
    private sealed class Machine
    {
        public readonly Governor G = new Governor(); public readonly List<string> Log = new List<string>(); public readonly List<double> At = new List<double>(); public Load L; private readonly double cpu; private double t; private int n;
        public Machine(Load l, double cpu = 0, Cut[] steps = null, bool on = true) { L = l; this.cpu = cpu; G.Reset(on, steps ?? Governor.All); }
        private double On(Cut c, double v) => G.Has(c) ? 0 : v;
        public double Ms => Math.Max(1000.0 / 60, Math.Max(cpu, L.Base + L.Px * G.Scale * G.Scale + On(Cut.Ao, L.Ao) + On(Cut.Bloom, L.Bloom) + On(Cut.Shadows, L.Shadows)));
        public Machine Run(double s)
        {
            for (double end = t + s; t < end;)
            {
                double dt = Ms * (1 + 0.06 * Math.Sin(n++ * 1.7)) / 1000; var before = Governor.All.Where(G.Has).ToArray(); t += dt; var what = G.Update(dt); if (what == GovernorChange.None) continue; At.Add(t);
                Log.Add(what == GovernorChange.Scale ? "res " + G.Scale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : G.CutCount > before.Length ? "-" + G.CutAt(G.CutCount - 1) : "+" + before.First(c => !G.Has(c)));
            }
            return this;
        }
        public string[] Effects => Log.Where(l => !l.StartsWith("res")).ToArray();
    }

    public static string Run()
    {
        var sb = new StringBuilder(); int ok = 0, bad = 0; void Is(string name, bool v, string got = "") { if (v) ok++; else { bad++; sb.AppendLine("FALHOU " + name + " " + got); } } string J(IEnumerable<string> l) => string.Join(" ", l);
        var gpu = new Load(20, 6, 5, 3, 4); Load With(double b) { var l = gpu; l.Base = b; return l; } var easy = new Load(6, 4, 1, 1, 1);
        Is("folga: nada muda", new Machine(easy).Run(300).Log.Count == 0);
        var m = new Machine(With(14)).Run(25); int first = m.Log.FindIndex(l => !l.StartsWith("res")); Is("piso antes de cortar", first > 0 && m.Log[first - 1] == "res 0.60", J(m.Log)); Is("ordem dos cortes", J(m.Log.Skip(first)) == "-Ao -Bloom -Shadows", J(m.Log)); for (int i = first + 1; i < m.At.Count; i++) Is("intervalo", m.At[i] - m.At[i - 1] > 2.4);
        var p = new Machine(new Load(20, 4, 6, 3, 3)).Run(28); Is("para quando cabe", J(p.Effects) == "-Ao" && p.Ms < 19.5, J(p.Log));
        m.Log.Clear(); m.L = easy; m.Run(20); Is("espera antes de devolver", m.Log.Count == 0, J(m.Log)); m.Run(400); Is("devolve ao contrário", J(m.Log.Take(3)) == "+Shadows +Bloom +Ao" && m.Log.Skip(3).All(l => l.StartsWith("res")) && m.G.Scale > 0.97, J(m.Log));
        var o = new Machine(new Load(10, 9, 5, 2, 2)).Run(1800); var back = o.At.Where((_, i) => o.Log[i] == "+Ao").ToArray(); Is("não oscila", back.Length > 1 && back.Length < 11 && back[back.Length - 1] - back[back.Length - 2] > 230 && o.Effects.Distinct().Count() == 2, back.Length + "");
        Is("faixa neutra", new Machine(new Load(), 18.3).Run(300).Log.Count == 0);
        var c = new Machine(gpu, 30).Run(60); Is("gargalo na CPU", J(c.Effects) == "-Ao +Ao -Bloom +Bloom -Shadows +Shadows" && c.G.CutCount == 0, J(c.Effects)); Is("não insiste", c.Run(90).Effects.Length == 6); Is("tenta de novo", c.Run(120).Effects.Length > 6);
        var u = new Machine(new Load(5, 17, 0, 0, 4)).Run(28); Is("inútil não trava o próximo", u.G.CutCount == 1 && u.G.Has(Cut.Shadows)); Is("só o oferecido", J(new Machine(With(30), 0, new[] { Cut.Shadows }).Run(60).Effects) == "-Shadows"); Is("desligado", new Machine(With(30), 0, null, false).Run(60).Log.Count == 0);
        var r = new Machine(With(30)).Run(30); Is("tudo cortado", r.G.CutCount == 3); r.G.Reset(true, Governor.All, true); Is("reinício guarda a escala", r.G.Scale == Governor.Floor && r.G.CutCount == 0); r.G.Reset(true, Governor.All); Is("reinício total", r.G.Scale == 1); r.G.Reset(false, Governor.All, true); Is("desligar devolve", r.G.Scale == 1);
        var g = new Governor(); g.Reset(true, Governor.All); for (int i = 0; i < 100; i++) foreach (var dt in new[] { 0, 0.25, 0.4 }) Is("pausa", g.Update(dt) == GovernorChange.None);
        g.Reset(true, Governor.All, false, 30); var ch = GovernorChange.None; for (int i = 0; i < 400; i++) if (g.Update(1 / 30.0) != GovernorChange.None) ch = GovernorChange.Scale; Is("meta de 30", ch == GovernorChange.None);

        foreach (var (name, mb, t) in new[] { ("NVIDIA GeForce RTX 4050 Laptop GPU", 5921, QualityTier.Ultra), ("AMD Radeon(TM) Graphics", 512, QualityTier.Low), ("AMD Radeon(TM) Graphics", 8000, QualityTier.Low), ("AMD Radeon 780M Graphics", 4000, QualityTier.Low), ("AMD Radeon RX Vega 8 Graphics", 2000, QualityTier.Low), ("Intel(R) UHD Graphics 630", 8000, QualityTier.Low), ("Intel(R) Iris(R) Xe Graphics", 8000, QualityTier.Low), ("Intel(R) Arc(TM) A750 Graphics", 8000, QualityTier.Ultra),
            ("AMD Radeon RX 580 Series", 4096, QualityTier.High), ("AMD Radeon RX 6600", 8176, QualityTier.Ultra), ("NVIDIA GeForce GTX 750 Ti", 2002, QualityTier.Medium), ("NVIDIA GeForce GT 1030", 1024, QualityTier.Low), ("NVIDIA GeForce GTX 1060 3GB", 3072, QualityTier.High), ("AMD Custom GPU 0405", 1024, QualityTier.Low) }) Is("nível " + name, GraphicsDirector.SuggestFor(name, mb) == t, GraphicsDirector.SuggestFor(name, mb).ToString());

        void Pace(bool v, int cap, double hz, int every, int target) { GraphicsDirector.Pacing(v, cap, hz, out int e, out int f); Is($"ritmo v{v} teto {cap} em {hz} Hz", e == every && f == target, e + " " + f); }
        Pace(false, 60, 144, 0, 60); Pace(true, 60, 60, 1, 60); Pace(true, 60, 59.94, 1, 60); Pace(true, 60, 120, 2, 60); Pace(true, 60, 144, 0, 60); Pace(true, 72, 144, 2, 72); Pace(true, 72, 143.98, 2, 72); Pace(true, 60, 240, 4, 60); Pace(true, 0, 144, 1, -1); Pace(false, 0, 144, 0, -1); Pace(true, 144, 60, 1, 144); Pace(true, 30, 60, 2, 30);
        Is("Quality usa o limite", GraphicsDirector.CapOf(new GameSettings { Mode = PerfMode.Quality, FpsLimit = 144 }, 60) == 144); Is("Quality sem escolha", GraphicsDirector.CapOf(new GameSettings { Mode = PerfMode.Quality, VSync = false }, 60) == 60); Is("Performance sem escolha", GraphicsDirector.CapOf(new GameSettings { Mode = PerfMode.Performance }, 60) == 0); Is("Quality não persegue 144", GraphicsDirector.GoalOf(new GameSettings { Mode = PerfMode.Quality, VSync = false, FpsLimit = 144 }, 144) == 60); Is("Quality persegue 30", GraphicsDirector.GoalOf(new GameSettings { Mode = PerfMode.Quality, VSync = false, FpsLimit = 30 }, 144) == 30); Is("Quality em 144 Hz com sincronia", GraphicsDirector.CapOf(new GameSettings { Mode = PerfMode.Quality, VSync = true }, 143.98) == 72); Is("Quality em 144 Hz sem sincronia", GraphicsDirector.CapOf(new GameSettings { Mode = PerfMode.Quality, VSync = false }, 144) == 60); Is("Performance usa o limite", GraphicsDirector.CapOf(new GameSettings { Mode = PerfMode.Performance, FpsLimit = 144 }, 60) == 144);
        var all = (WeatherKind[])Enum.GetValues(typeof(WeatherKind)); var hist = new int[all.Length]; for (int i = 0; i < 5000; i++) { var k = Weather.Pick(i, all); hist[(int)k]++; if (Weather.Pick(i, all) != k) Is("clima repetível", false); } Is("clima equilibrado", hist.All(h => h > 850 && h < 1150), string.Join(",", hist));
        return $"{ok} certos, {bad} falhas\n{sb}";
    }
}
