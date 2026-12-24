using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>
    /// Peça do entorno, só vista de longe. Form: "box", "gable" (cumeeira ao longo do lado X), "cyl" ou "blob" (copa).
    /// Look: "plain" liso, "homes" janelas soltas, "office" janelas em fita, "shed" chapa com nervuras, "leaf" copa, "box" contêiner.
    /// </summary>
    public sealed class Piece { public string Form, Look; public Vec3 P, S; public double Ry, Rz, Seed; public int Tint; }
    public class Rect { public double X0, Z0, X1, Z1; public Rect Clone() => (Rect)MemberwiseClone(); }
    /// <summary>Mancha pintada no chão. Dash: tracejado ao longo do lado maior; 0 é cheia.</summary>
    public sealed class Paint : Rect { public int Color; public double Dash; }
    /// <summary>Árvore ou carro feito de várias peças seguidas, a partir de At: de perto o jogo troca o conjunto por um modelo.</summary>
    public sealed class Cluster { public string Kind; public double X, Z, H; public bool AlongX; public int At, Count, Tint; }
    public sealed class GridOpts { public double X, Z, W, D, Road, Reach; }
    public sealed class Hills { public int Tint; public double H; }

    /// <summary>Entorno das fases abertas: o que se vê além do muro. Não tem colisão nem entra no pré-cálculo de luz.</summary>
    public sealed class Yard
    {
        private const int ROAD = 0x4b4d50, WALK = 0x8a8780, LINE = 0xd6d1c0;
        public static readonly int[] WALLS = { 0xb8a688, 0xc9c1ae, 0xa3aeb0, 0xb09a8c, 0x86594e, 0xbdb7a8, 0x8c9a88, 0xa99a7e, 0x7f8a92, 0x94705e };
        private static readonly int[] TILES = { 0x84493a, 0x764030, 0x8c5440, 0x684236 };
        public static readonly int[] SHEDS = { 0x8fa0a6, 0xa6a08f, 0x6f8790, 0xb0aca0, 0x7d8c74, 0x9a8468 };
        private static readonly int[] LEAVES = { 0x3c4a2a, 0x46522e, 0x344428, 0x4e5632 };

        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly List<Paint> Paint = new List<Paint>();
        public readonly List<Cluster> Clusters = new List<Cluster>();
        /// <summary>Cor do terreno sem pintura e altura dele.</summary>
        public readonly int Ground; public readonly double Y;
        /// <summary>Fração das janelas acesas e distância em que a névoa toma conta.</summary>
        public readonly double Lit, Haze; public readonly Hills Hills;
        /// <summary>X a partir do qual o chão existe; antes dele é água. Nulo: tudo é terra.</summary>
        public double? Shore;
        /// <summary>Superfícies do terreno e dos morros do fundo.</summary>
        public string Soil = "asphalt", Slope = "grass";
        /// <summary>Brilho do conjunto, para casar com o contraste da fase.</summary>
        public double Gain = 0.8;
        private readonly Rng _rng; private readonly Rect[] _keep; private int _n;
        public Yard(int seed, int ground, double y, double lit, double haze, Hills hills, Rect[] keep) { _rng = new Rng(seed); Ground = ground; Y = y; Lit = lit; Haze = haze; Hills = hills; _keep = keep; }

        public double Rnd(double a = 0, double b = 1) => a + (b - a) * _rng.Next();
        public T Pick<T>(T[] list)
        {
            return list[(int)(Math.Floor(this.Rnd() * list.Length))];
        }
        public void Add(string form, string look, double x, double y, double z, double sx, double sy, double sz, int tint, double ry = 0d, double rz = 0d)
        {
            this.Pieces.Add(new Piece { Form = form, Look = look, P = V(x, this.Y + y + sy / 2d, z), S = V(sx, sy, sz), Ry = ry, Rz = rz, Tint = tint, Seed = _n++ * 0.6180339 % 1 });
        }
        /// <summary>Ponto livre: fora da área jogável e do mar.</summary>
        public bool Free(double x, double z, double m = 0d)
        {
            return ((this.Shore == null || x > this.Shore + m) && !(_keep.Any((k) => (x > k.X0 - m && x < k.X1 + m && z > k.Z0 - m && z < k.Z1 + m))));
        }
        /// <summary>Encolhe o lote até ele não tocar a área jogável.</summary>
        public Rect Fit(Rect r, double min)
        {
            var o = r.Clone();
            if (this.Shore != null) o.X0 = JsMath.Max(o.X0, this.Shore.Value + 8d);
            foreach (var k in _keep)
            {
                if (o.X0 >= k.X1 || o.X1 <= k.X0 || o.Z0 >= k.Z1 || o.Z1 <= k.Z0) continue;
                var cut = new[] { k.X0 - o.X0, o.X1 - k.X1, k.Z0 - o.Z0, o.Z1 - k.Z1 };
                int best = Array.IndexOf(cut, JsMath.Max(cut));
                if (best == 0d) o.X1 = k.X0;
                else
                    if (best == 1d) o.X0 = k.X1;
                    else
                        if (best == 2d) o.Z1 = k.Z0;
                        else o.Z0 = k.Z1;
            }
            return o.X1 - o.X0 >= min && o.Z1 - o.Z0 >= min ? o : null;
        }
        public void Street(double x0, double z0, double x1, double z1, double walk = 2d)
        {
            var alongX = x1 - x0 > z1 - z0;
            double cx = (x0 + x1) / 2d;
            double cz = (z0 + z1) / 2d;
            if ((walk) != 0) this.Paint.Add(new Paint { X0 = x0 - walk, Z0 = z0 - walk, X1 = x1 + walk, Z1 = z1 + walk, Color = WALK });
            this.Paint.Add(new Paint { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Color = ROAD });
            this.Paint.Add(alongX ? new Paint { X0 = x0, Z0 = cz - 0.12, X1 = x1, Z1 = cz + 0.12, Color = LINE, Dash = 3d } : new Paint { X0 = cx - 0.12, Z0 = z0, X1 = cx + 0.12, Z1 = z1, Color = LINE, Dash = 3d });
        }
        public void Tree(double x, double z, double? hOr = null)
        {
            double h = hOr ?? this.Rnd(5.5, 9d);
            double w = h * this.Rnd(0.55, 0.75);
            int t = this.Pick(LEAVES);
            this.Clusters.Add(new Cluster { Kind = "tree", X = x, Z = z, H = h, At = Pieces.Count, Count = 4, Tint = t });
            this.Add("cyl", "plain", x, 0d, z, 0.32, h * 0.5, 0.32, 0x5a4a3a);
            this.Add("blob", "leaf", x, h * 0.32, z, w, h * 0.62, w, t, this.Rnd(0d, 6d));
            this.Add("blob", "leaf", x + w * 0.26, h * 0.28, z + this.Rnd(-0.2, 0.2) * w, w * 0.62, h * 0.42, w * 0.62, t, this.Rnd(0d, 6d));
            this.Add("blob", "leaf", x - w * 0.24, h * 0.36, z - this.Rnd(-0.2, 0.2) * w, w * 0.58, h * 0.4, w * 0.58, t, this.Rnd(0d, 6d));
        }
        public void Lamp(double x, double z, double dx, double dz)
        {
            this.Add("box", "plain", x, 0d, z, 0.16, 8d, 0.16, 0x5f6466);
            this.Add("box", "plain", x + dx * 0.9, 7.9, z + dz * 0.9, (dx) != 0 ? 2d : 0.12, 0.1, (dz) != 0 ? 2d : 0.12, 0x5f6466);
            this.Add("box", "plain", x + dx * 1.7, 7.75, z + dz * 1.7, (dx) != 0 ? 0.7 : 0.28, 0.14, (dz) != 0 ? 0.7 : 0.28, 0xc8c8bc);
        }
        public void Car(double x, double z, bool alongX)
        {
            int t = this.Pick(new[] { 0x9aa0a4, 0x7a2f28, 0x2f4a60, 0xd8d6cc, 0x3a3d3f, 0x5c6b58 });
            this.Clusters.Add(new Cluster { Kind = "car", X = x, Z = z, AlongX = alongX, At = Pieces.Count, Count = 4, Tint = t });
            var (l, w) = alongX ? (4.2, 1.75) : (1.75, 4.2);
            var (cl, cw) = alongX ? (2.2, 1.55) : (1.55, 2.2);
            this.Add("box", "plain", x, 0.3, z, l, 0.62, w, t);
            this.Add("box", "plain", x, 0.9, z, cl, 0.55, cw, 0x22292d);
            this.Add("box", "plain", x, 1.42, z, cl * 0.94, 0.06, cw * 0.94, t);
            this.Add("box", "plain", x, 0.04, z, l * 0.86, 0.3, w * 0.94, 0x17191a);
        }
        /// <summary>Prédio de laje: platibanda, casa de máquinas, caixa-d'água e antena.</summary>
        public void Block(Rect r, double floors, string look = "homes", int? tintOr = null)
        {
            int tint = tintOr ?? this.Pick(WALLS);
            double w = r.X1 - r.X0;
            double d = r.Z1 - r.Z0;
            double cx = (r.X0 + r.X1) / 2d;
            double cz = (r.Z0 + r.Z1) / 2d;
            double h = floors * 3.1 + 0.5;
            this.Add("box", look, cx, 0d, cz, w, h, d, tint);
            foreach (var k in new[] { -1d, 1d }) { this.Add("box", "plain", cx, h, cz + k * (d / 2d - 0.1), w + 0.24, 0.7, 0.32, tint); this.Add("box", "plain", cx + k * (w / 2d - 0.1), h, cz, 0.32, 0.7, d, tint); }
            if (JsMath.Min(w, d) > 7d)
            {
                double ox = this.Rnd(-0.22, 0.22) * w;
                double oz = this.Rnd(-0.22, 0.22) * d;
                this.Add("box", "plain", cx + ox, h, cz + oz, 3.4, 2.5, 3d, tint);
                if (this.Rnd() < 0.7) this.Add("cyl", "plain", cx - ox + 0.6, h, cz - oz, 1.9, 1.5, 1.9, this.Rnd() < 0.6 ? 0x3f6f9a : 0xa8aaa6);
                if (this.Rnd() < 0.5) { this.Add("box", "plain", cx + ox, h + 2.5, cz + oz, 0.08, 3.6, 0.08, 0x6a6e70); this.Add("box", "plain", cx + ox, h + 5.2, cz + oz, 1.3, 0.06, 0.06, 0x6a6e70); }
            }
        }
        /// <summary>Sobrado de telhado de barro.</summary>
        public void House(Rect r, double floors)
        {
            double w = r.X1 - r.X0;
            double d = r.Z1 - r.Z0;
            double cx = (r.X0 + r.X1) / 2d;
            double cz = (r.Z0 + r.Z1) / 2d;
            double h = floors * 2.9 + 0.3;
            var along = w >= d;
            this.Add("box", "homes", cx, 0d, cz, w, h, d, this.Pick(WALLS));
            this.Add("gable", "plain", cx, h, cz, (along ? w : d) + 0.9, JsMath.Min(w, d) * 0.27, (along ? d : w) + 0.9, this.Pick(TILES), along ? 0d : Math.PI / 2d);
        }
        /// <summary>Galpão industrial com lanternim, portões e janelas altas.</summary>
        public void Shed(Rect r, double h, int? tintOr = null)
        {
            int tint = tintOr ?? this.Pick(SHEDS);
            double w = r.X1 - r.X0;
            double d = r.Z1 - r.Z0;
            double cx = (r.X0 + r.X1) / 2d;
            double cz = (r.Z0 + r.Z1) / 2d;
            var along = w >= d;
            double L = along ? w : d;
            double S = along ? d : w;
            double ry = along ? 0d : Math.PI / 2d;
            this.Add("box", "shed", cx, 0d, cz, w, h, d, tint);
            this.Add("gable", "shed", cx, h, cz, L + 0.8, S * 0.16, S + 0.8, 0x8b8f8e, ry);
            this.Add("gable", "shed", cx, h + S * 0.13, cz, L * 0.8, S * 0.05, S * 0.16, 0x7a7f80, ry);
            double n = JsMath.Max(1d, Math.Floor(L / 9d));
            for (double i = 0d; i < n; i++)
                foreach (var k in new[] { -1d, 1d })
                {
                    double o = ((i + 0.5) / n - 0.5) * L;
                    double q = k * (S / 2d + 0.03);
                    if (((i + (k > 0d ? 1d : 0d)) % 2d) != 0) this.Add("box", "box", cx + (along ? o : q), 0d, cz + (along ? q : o), along ? 4d : 0.14, 4.2, along ? 0.14 : 4d, 0x565d60);
                }
        }
        public void Silo(double x, double z, double d, double h, int tint = 0xb8bab4)
        {
            this.Add("cyl", "shed", x, 0d, z, d, h, d, tint);
            this.Add("cyl", "plain", x, h, z, d * 0.7, d * 0.12, d * 0.7, 0x8d9090);
            this.Add("box", "plain", x + d / 2d + 0.2, 0d, z, 0.5, h + 1d, 0.6, 0x6f7476);
        }
        public void Chimney(double x, double z, double h, int tint = 0x9a6a58)
        {
            this.Add("cyl", "plain", x, 0d, z, h * 0.11, h * 0.5, h * 0.11, tint);
            this.Add("cyl", "plain", x, h * 0.5, z, h * 0.085, h * 0.5, h * 0.085, tint);
            this.Add("cyl", "plain", x, h * 0.93, z, h * 0.1, h * 0.04, h * 0.1, 0xd8d4c8);
        }
        /// <summary>Caixa-d'água elevada.</summary>
        public void Tank(double x, double z, double h)
        {
            foreach (var (a, b) in new[] { (-1d, -1d), (1d, -1d), (-1d, 1d), (1d, 1d) }) this.Add("box", "plain", x + a * 1.8, 0d, z + b * 1.8, 0.35, h, 0.35, 0x70767a);
            this.Add("cyl", "shed", x, h, z, 5.6, 4.6, 5.6, 0xa9b4b8);
            this.Add("cyl", "plain", x, h + 4.6, z, 3.4, 0.7, 3.4, 0x8f999c);
        }
        public void Crane(double x, double z, double s, int tint)
        {
            foreach (var a in new[] { -7d, 7d }) foreach (var c in new[] { -4d, 4d }) this.Add("box", "plain", x + a * s, 0d, z + c * s, 1.1 * s, 28d * s, 1.1 * s, tint);
            this.Add("box", "plain", x, 27.2 * s, z, 16d * s, 1.6 * s, 9.4 * s, tint);
            this.Add("box", "plain", x + 10d * s, 29.4 * s, z, 58d * s, 1.3 * s, 2.4 * s, tint);
            this.Add("box", "plain", x, 29d * s, z, 1.2 * s, 14d * s, 3d * s, tint);
            this.Add("box", "plain", x + 14d * s, 35.8 * s, z, 30d * s, 0.4 * s, 0.4 * s, tint, 0d, -0.42);
            this.Add("box", "plain", x - 6d * s, 35.8 * s, z, 16d * s, 0.4 * s, 0.4 * s, tint, 0d, 0.75);
        }
        public void Stack(double x, double z, double n, bool alongZ, double len = 6d)
        {
            for (double k = 0d; k < n; k++) this.Add("box", "box", x, k * 2.6, z, alongZ ? 2.44 : len, 2.56, alongZ ? len : 2.44, this.Pick(new[] { 0x9c3f2c, 0x2f5676, 0x47684a, 0xb08032, 0x868b88, 0x2f6b6b }));
        }
        /// <summary>Quarteirões em grade: ruas, calçadas, postes, carros e lotes preenchidos por `fill`.</summary>
        public void Grid(GridOpts o, Action<Rect, double> fill, double lot)
        {
            double px = o.W + o.Road;
            double pz = o.D + o.Road;
            double nx = Math.Ceiling(o.Reach / px);
            double nz = Math.Ceiling(o.Reach / pz);
            void line(double x0, double z0, double x1, double z1) => this.Street(x0, z0, x1, z1, 2d);
            for (double i = -nx; i <= nx; i++) line(o.X + i * px - o.Road / 2d, o.Z - o.Reach, o.X + i * px + o.Road / 2d, o.Z + o.Reach);
            for (double j = -nz; j <= nz; j++) line(o.X - o.Reach, o.Z + j * pz - o.Road / 2d, o.X + o.Reach, o.Z + j * pz + o.Road / 2d);
            for (double i = -nx; i < nx; i++)
                for (double j = -nz; j < nz; j++)
                {
                    double x0 = o.X + i * px + o.Road / 2d + 2d;
                    double z0 = o.Z + j * pz + o.Road / 2d + 2d;
                    double x1 = x0 + o.W - 4d;
                    double z1 = z0 + o.D - 4d;
                    double dist = JsMath.Hypot((x0 + x1) / 2d - o.X, (z0 + z1) / 2d - o.Z);
                    if (dist > o.Reach) continue;
                    this.Paint.Add(new Paint { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Color = 0x7d796e });
                    double n = JsMath.Max(1d, JsMath.Round((x1 - x0) / lot));
                    for (double k = 0d; k < n; k++)
                        foreach (var half in new[] { 0d, 1d })
                        {
                            double a = x0 + (k / n) * (x1 - x0);
                            double mid = (z0 + z1) / 2d;
                            var r = this.Fit(new Rect { X0 = a + 0.05, Z0 = (half) != 0 ? mid + 1.5 : z0, X1 = a + (x1 - x0) / n - 0.05, Z1 = (half) != 0 ? z1 : mid - 1.5 }, 5d);
                            if (r != null) fill(r, dist);
                        }
                    if (dist > 190d) continue;
                    for (double q = 6d; q < o.W - 6d; q += 17d) if (this.Free(x0 + q, z0 - 1.2, 2d)) { this.Lamp(x0 + q, z0 - 1.2, 0d, -1d); if (this.Rnd() < 0.6) this.Car(x0 + q + 6d, z0 - 3.4, true); }
                    for (double q = 6d; q < o.D - 6d; q += 9d) if (this.Free(x0 - 1.2, z0 + q, 2d)) { if (this.Rnd() < 0.55) this.Tree(x0 - 1.1, z0 + q, this.Rnd(4.5, 7d)); else if (this.Rnd() < 0.5) this.Car(x0 - 3.4, z0 + q, false); }
                }
        }
    }
}
