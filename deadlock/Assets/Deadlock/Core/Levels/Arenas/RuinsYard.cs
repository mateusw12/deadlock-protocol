using System;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>Entorno da Cidade destruída: quadras de prédios partidos, uma torre tombada, guindaste, viaduto quebrado e colunas de fumaça parada.</summary>
    public static class RuinsYard
    {
        private static readonly int[] Walls = { 0x9a8e7c, 0x8a8076, 0xa09484, 0x7c746a, 0x94786a, 0x8c8a82, 0xa89a82 };

        public static Yard Around()
        {
            var y = new Yard(7107, 0x7e7466, -0.06, 0, 215, new Hills { Tint = 0x8c7e6a, H = 44 }, new[] { new Rect { X0 = -98, Z0 = -78, X1 = 98, Z1 = 78 } });
            y.Grid(new GridOpts { X = 0, Z = 0, W = 40, D = 34, Road = 10, Reach = 285 }, (r, dist) =>
            {
                double k = y.Rnd(), w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                if (k < 0.14) { Heap(y, (r.X0 + r.X1) / 2, (r.Z0 + r.Z1) / 2, Math.Min(w, 14), Math.Min(d, 11)); return; }
                double floors = dist > 170 ? 4 + Math.Floor(y.Rnd(0, 7)) : 2 + Math.Floor(y.Rnd(0, 4)); Broken(y, r, floors, y.Rnd() < 0.3 ? "office" : "homes");
            }, 14);
            // Mata seca e carros queimados: nada verde nem pintado de novo.
            foreach (var c in y.Clusters) { c.Tint = c.Kind == "car" ? 0x4a3c32 : 0x5c523e; for (int i = 0; i < c.Count; i++) if (y.Pieces[c.At + i].Look == "leaf" || c.Kind == "car" && y.Pieces[c.At + i].Tint != 0x22292d) y.Pieces[c.At + i].Tint = c.Tint; }
            // Marcos que se reconhecem de longe: torre tombada sobre outra, prédio alto rasgado, guindaste e chaminé.
            y.Add("box", "office", -150, 0, -96, 18, 46, 16, 0x8c8a82); y.Add("box", "office", -122, 6, -92, 13, 44, 13, 0x9a8e7c, 0.2, 0.42); Heap(y, -112, -92, 26, 18);
            Tower(y, 142, -110, 62); Tower(y, 128, 118, 48); y.Crane(-120, 128, 1.05, 0x7a6038); y.Chimney(168, 24, 40, 0x7a5a4c); y.Tank(-128, 26, 18);
            // Viaduto partido ao sul: dois lances e um tombado.
            for (int i = 0; i < 9; i++) { double x = -130 + i * 32.0; y.Add("box", "plain", x, 0, 96, 2.4, 11, 3, 0x8a8276); if (i == 4) y.Add("box", "plain", x + 15, 2.6, 96, 30, 1.6, 11, 0x948a7c, 0, -0.32); else { y.Add("box", "plain", x + 16, 11, 96, 32.2, 1.5, 11, 0x948a7c); y.Add("box", "plain", x + 16, 12.5, 90.8, 32, 0.9, 0.4, 0xa0968a); } }
            foreach (var (x, z, h, s) in new[] { (-176.0, -60.0, 120.0, 1.0), (96.0, -168.0, 150.0, 1.25), (190.0, 70.0, 110.0, 0.9), (-60.0, 172.0, 135.0, 1.1), (20.0, -128.0, 70.0, 0.55), (-128.0, 84.0, 62.0, 0.5) }) Smoke(y, x, z, h, s);
            y.Gain = 0.74; return y;
        }

        /// <summary>Quadra bombardeada: base inteira e o que sobrou de cada canto, com lajes penduradas e pilares.</summary>
        private static void Broken(Yard y, Rect r, double floors, string look)
        {
            int tint = y.Pick(Walls); double w = r.X1 - r.X0, d = r.Z1 - r.Z0, cz = (r.Z0 + r.Z1) / 2, H = floors * 3.1, part = y.Rnd(0.4, 0.7), low = Math.Max(1, Math.Floor(floors * y.Rnd(0.2, 0.5))) * 3.1; int side = y.Rnd() < 0.5 ? -1 : 1;
            double full = side > 0 ? r.X0 + w * part / 2 : r.X1 - w * part / 2, open = side > 0 ? r.X1 - w * (1 - part) / 2 : r.X0 + w * (1 - part) / 2;
            y.Add("box", look, full, 0, cz, w * part, H, d, tint); y.Add("box", look, open, 0, cz, w * (1 - part), low, d, tint);
            for (double q = low + 3.1; q <= H + 0.1; q += 3.1) { double reach = w * (1 - part) * y.Rnd(0.35, 0.95); double x = open - side * (w * (1 - part) - reach) / 2; y.Add("box", "plain", x, q - 0.3, cz, reach, 0.34, d - 0.8, 0x9c9284); y.Add("box", "plain", x + side * reach * 0.3, q - 3.1, cz + (y.Rnd() < 0.5 ? -1 : 1) * (d / 2 - 0.9), 0.4, 3.1, 0.4, 0x8a8276); }
            // Cumes desiguais.
            for (int i = 0; i < 3; i++) { double p = w * part / 3; y.Add("box", "plain", full + (i - 1) * p, H, cz + (y.Rnd() < 0.5 ? -1 : 1) * (d / 2 - 0.2), p, y.Rnd(0.4, 3.4), 0.4, tint); }
            y.Add("box", "plain", full - side * (w * part / 2 - 0.2), H, cz, 0.4, y.Rnd(0.8, 3), d * 0.6, tint);
            if (y.Rnd() < 0.6) Heap(y, open + side * w * (1 - part) * 0.5, cz + d * 0.2, 5, 4);
        }

        /// <summary>Prédio alto com o topo rasgado.</summary>
        private static void Tower(Yard y, double x, double z, double h)
        {
            y.Add("box", "office", x, 0, z, 17, h * 0.62, 17, 0x8a867c); y.Add("box", "office", x - 4, h * 0.62, z, 9, h * 0.38, 17, 0x8a867c);
            for (double q = h * 0.62 + 3.1; q < h * 0.95; q += 3.1) { double reach = y.Rnd(2.5, 7.5); y.Add("box", "plain", x + 0.5 + reach / 2, q, z, reach, 0.36, 15.5, 0x9c9284); foreach (int s in new[] { -1, 1 }) y.Add("box", "plain", x + 2.5, q - 2.8, z + s * 6.8, 0.5, 2.8, 0.5, 0x8a8276); }
            y.Add("box", "plain", x - 6, h, z - 3, 4, 3.4, 9, 0x8a867c);
        }

        /// <summary>Monte de escombro: blocos girados, do maior ao menor.</summary>
        private static void Heap(Yard y, double x, double z, double w, double d)
        {
            for (int i = 0; i < 5; i++) { double s = 1 - i * 0.16; y.Add("box", "plain", x + y.Rnd(-0.2, 0.2) * w, -0.6, z + y.Rnd(-0.2, 0.2) * d, w * s * 0.6, 1.2 + i * 0.7, d * s * 0.6, y.Pick(Walls), y.Rnd(0, 3), y.Rnd(-0.3, 0.3)); }
        }

        /// <summary>Coluna de fumaça parada: tufos que engordam, clareiam e são levados pelo vento conforme sobem.</summary>
        private static void Smoke(Yard y, double x, double z, double h, double s)
        {
            int n = (int)(h / (4.2 * s)); int[] ink = { 0x3a352f, 0x4c4640, 0x605950, 0x746c61, 0x887f72, 0x9a9082 };
            for (int i = 0; i < n; i++) { double t = i / (double)n, d = (7 + t * 28) * s * y.Rnd(0.7, 1.15); y.Add("blob", "plain", x + t * t * h * 0.42 + y.Rnd(-1, 1) * d * 0.34, t * h, z + t * t * h * 0.12 + y.Rnd(-1, 1) * d * 0.34, d, d * 0.86, d, ink[(int)(t * ink.Length)], y.Rnd(0, 6)); }
        }
    }
}
