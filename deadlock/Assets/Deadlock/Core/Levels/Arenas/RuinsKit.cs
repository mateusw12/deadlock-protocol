using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>Peças da Cidade destruída: entulho com forma, crateras, prédios partidos com andares à mostra, carcaças queimadas, postes tortos e fiação caída.</summary>
    public static class RuinsKit
    {
        private static readonly int[] Sides = { -1, 1 };
        public const int DUST = 0xa89c8a, SOOT = 0x2a2622, REBAR = 0x5a3a2a, DARK = 0x14120f, WOOD = 0x7a6248, TRIM = 0x948b7e;
        /// <summary>Restos de papel de parede e tinta dos cômodos abertos.</summary>
        private static readonly int[] Papers = { 0x7f9aa0, 0xb89a62, 0x9a6f62, 0x88987a, 0xb0a48c, 0x8a7f98 };

        public static double Hash(double x, double z = 0, double k = 0) { double v = Math.Sin(x * 12.9898 + z * 78.233 + k * 37.719) * 43758.5453; return v - Math.Floor(v); }
        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };

        // ------------------------------------------------------------ alvenaria quebrada

        /// <summary>Topo quebrado de uma parede entre `a` e `z`: fiadas de tijolo ou lascas de reboco, em peças curtas, que ligam as alturas dos panos vizinhos. Só desenho.</summary>
        /// <param name="tops">Altura de cada pano, todos com a mesma largura.</param>
        public static void Jag(LevelBuilder b, bool alongX, double line, double a, double z, double[] tops, double depth, string mat, int tint, double step = 0.5, double rise = 0.4)
        {
            bool brick = mat.StartsWith("brick"); int n = tops.Length; double w = (z - a) / n, o = a;
            for (int i = 0; o < z - 0.1; i++)
            {
                double l = Math.Min(z - o, step * (0.55 + Hash(i, line, a) * 0.95)), c = o + l / 2; o += l; int p = Math.Min(n - 1, (int)((c - a) / w)); double f = (c - a) / w - p, up = 0;
                // O pano baixo sobe em direção ao vizinho alto, e o degrau reto some.
                if (p > 0 && tops[p - 1] > tops[p] && f < 0.5) up = (tops[p - 1] - tops[p]) * 0.85 * Math.Pow(1 - f * 2, 1.3); if (p < n - 1 && tops[p + 1] > tops[p] && f > 0.5) up = Math.Max(up, (tops[p + 1] - tops[p]) * 0.85 * Math.Pow(f * 2 - 1, 1.3));
                double h = up + (Hash(c, line, i) - 0.3) * rise; if (brick) h = Math.Round(h / 0.075) * 0.075; if (h < 0.07) continue;
                bool bare = brick || Hash(line, i, c) < 0.35; double d = depth - 0.012 - i % 3 * 0.004, y = tops[p], tilt = brick || h < 0.2 ? 0 : (Hash(i, c, line) - 0.5) * 0.7, sunk = tilt == 0 ? 0 : 0.2;
                b.Deco(alongX ? V(c, y + (h - sunk) / 2, line) : V(line, y + (h - sunk) / 2, c), alongX ? V(l * (tilt == 0 ? 1 : 1.12), h + sunk, d) : V(d, h + sunk, l * (tilt == 0 ? 1 : 1.12)), bare && !brick ? "brick" : mat, new SolidOpts { Tint = bare && !brick ? 0xa89888 : tint, Rz = alongX ? tilt : 0, Rx = alongX ? 0 : tilt });
            }
        }

        /// <summary>Mancha irregular em fiadas: tijolo à mostra onde o reboco caiu, ou o reboco que sobrou. `lip` desenha a borda grossa do reboco em volta.</summary>
        public static void Flake(Action<double, double, double, double, double, double, string, int> put, double o, double y, double w, double h, double d, string mat, int tint, double seed, string lip = null, int lipTint = 0xffffff, double thick = 0.012)
        {
            int n = Math.Max(3, Math.Min(5, (int)Math.Round(h / 0.15))); double row = h / n, last = 0, at = 0;
            for (int j = 0; j < n; j++)
            {
                double t = (j + 0.5) / n * 2 - 1, l = w * Math.Sqrt(1 - t * t * 0.8) * (0.72 + Hash(seed, j, w) * 0.5), c = o + (Hash(j, seed, y) - 0.5) * w * 0.3, up = y - h / 2 + (j + 0.5) * row; put(c, up, d, l, row, thick, mat, tint);
                if (lip != null) { if (j == 0) put(c, up - row / 2, d + 0.01, l + 0.05, 0.03, 0.034, lip, lipTint); int s = Hash(j, seed) < 0.5 ? -1 : 1; put(c + s * (l / 2 + 0.012), up, d + 0.008, 0.035, row + 0.02, 0.03, lip, lipTint); }
                last = l; at = c;
            }
            if (lip != null) put(at, y + h / 2, d + 0.012, last + 0.06, 0.035, 0.038, lip, lipTint);
        }

        // ------------------------------------------------------------ entulho e chão

        /// <summary>Punhado de tijolos e cacos no chão, com `r` metros de raio. Só desenho.</summary>
        public static void Bits(LevelBuilder b, double x, double z, double r = 0.9, double y = 0) => b.Model("rubble_bits_" + "abc"[(int)(Hash(x, z, 7) * 3)], V(x, y - 0.01, z), null, Hash(z, x, 7) * Math.PI * 2, r / 1.1);

        /// <summary>Entulho caído ao pé da parede que passa em (x, z), do lado `face`. Só desenho.</summary>
        public static void Slope(LevelBuilder b, double x, double z, double len, char face)
        {
            double turn = face == 's' || face == 'n' ? 0 : Math.PI / 2, k = Math.Max(0.7, Math.Min(1.35, len / 3.2)), o = 0.12 * k; if (Hash(x, z, 9) < 0.5) turn += Math.PI;
            b.Model(Hash(z, x, 9) < 0.5 ? "rubble_foot_a" : "rubble_foot_b", V(x + (face == 'e' ? o : face == 'w' ? -o : 0), -0.01, z + (face == 's' ? o : face == 'n' ? -o : 0)), null, turn, k);
        }

        /// <summary>Vergalhões tortos que saem de (x, y, z) para a direção `yaw`.</summary>
        public static void Rebars(LevelBuilder b, double x, double y, double z, double width, double yaw, int n, double len = 0.6)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            for (int i = 0; i < n; i++)
            {
                double o = ((i + 0.5) / n - 0.5) * width, l = len * (0.6 + Hash(x + i, z, y) * 0.8), droop = 0.15 + Hash(z + i, x, y) * 0.9;
                b.Deco(V(x + c * o + s * l * 0.42 * Math.Cos(droop), y - Math.Sin(droop) * l * 0.42, z - s * o + c * l * 0.42 * Math.Cos(droop)), V(0.026, 0.026, l), "metalFlat", new SolidOpts { Ry = yaw, Rx = droop, Tint = REBAR, CastShadow = false });
            }
        }

        /// <summary>Monte alto que tapa a vista: tijolo, laje partida, madeira e ferro.</summary>
        public static void Mound(LevelBuilder b, double x, double z, bool alongX)
        {
            Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l); Vec3 At(double o, double h) => alongX ? V(x + o, h, z) : V(x, h, z - o);
            b.Model(Hash(x, z, 4) < 0.5 ? "rubble_mound_a" : "rubble_mound_b", V(x, 0, z), () => { b.Box(At(0, 0.55), Size(6.6, 1.1, 1.8), "gravel", Tint(0xb8ac98)); b.Box(At(-0.1, 1.6), Size(6.0, 1.0, 1.3), "gravel", Tint(0xa89c88)); b.Box(At(0.3, 2.42), Size(2.6, 0.7, 0.8), "gravel", Tint(0x9c907e)); }, alongX ? 0 : Math.PI / 2);
        }

        /// <summary>Resto de parede de fachada: panos quebrados em degraus, janelas tapadas, tocos de laje com ferro, contraforte e entulho no pé.</summary>
        public static void Facade(LevelBuilder b, double x, double z, bool alongX, string mat, int tint)
        {
            double[] heights = { 3.4, 2.7, 4.2, 2.5 }; double seed = Hash(x, z); int first = (int)Math.Abs(x + z);
            Vec3 At(double o, double h, double d = 0) => alongX ? V(x + o, h, z + d) : V(x + d, h, z + o); Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            for (int i = 0; i < 4; i++)
            {
                double o = -2.625 + i * 1.75, h = heights[(i + first) % 4]; int k = Hash(z, o, x) < 0.5 ? -1 : 1;
                b.Box(At(o, h / 2), Size(1.75, h, 0.45), mat, Tint(tint));
                if (h > 3)
                {
                    bool boards = Hash(o, z, 3) < 0.5;
                    foreach (int s in Sides)
                    {
                        b.Deco(At(o, 2.2, s * 0.226), Size(1.0, 1.2, 0.02), boards ? "windowDark" : "brick", Flat(boards ? 0xffffff : 0x8c7a6c)); b.Deco(At(o, 1.55, s * 0.28), Size(1.24, 0.1, 0.14), "concrete", Tint(TRIM)); b.Deco(At(o, 2.87, s * 0.25), Size(1.24, 0.16, 0.08), "concrete", Tint(TRIM));
                        if (boards) for (int q = 0; q < 2; q++) b.Deco(At(o, 1.95 + q * 0.5, s * (0.25 + q * 0.004)), Size(1.16, 0.26, 0.03), "wood", new SolidOpts { Tint = WOOD, Rz = alongX ? (Hash(o, q, s) - 0.5) * 0.3 : 0, Rx = alongX ? 0 : (Hash(o, q, s) - 0.5) * 0.3 });
                        ;
                    }
                }
                else if (!mat.StartsWith("brick")) Flake((q, y, d, l, hh, t, m, c) => b.Deco(At(q, y, k * d), Size(l, hh, t), m, Flat(c)), o - k * 0.2, h - 0.7, 1.0, 0.75, 0.228, "brick", 0xb0a090, seed + i, mat, tint);
            }
            { var tops = new double[4]; for (int i = 0; i < 4; i++) tops[i] = heights[(i + first) % 4]; double c = alongX ? x : z; Jag(b, alongX, alongX ? z : x, c - 3.5, c + 3.5, tops, 0.45, mat, tint, 0.5, 0.5); }
            b.Deco(At(0, 0.2), Size(7.04, 0.4, 0.55), "concreteDark", Tint(0xaaa498));
            // Toco de laje do andar de cima, com ferro, e contraforte do outro lado.
            int out1 = seed < 0.5 ? -1 : 1; b.Deco(At(-0.6, 2.42, out1 * 0.42), Size(2.3, 0.18, 0.5), "concreteWorn", Tint(DUST)); var tip = At(-0.6, 2.42, out1 * 0.66); Rebars(b, tip.X, tip.Y, tip.Z, 2.0, alongX ? (out1 > 0 ? 0 : Math.PI) : out1 * Math.PI / 2, 4, 0.5);
            foreach (int s in Sides) { var p = At(s * 1.9, 0, s * 0.22); Slope(b, p.X, p.Z, 2.6, alongX ? (s > 0 ? 's' : 'n') : (s > 0 ? 'e' : 'w')); }
        }

        /// <summary>Cratera de bomba: asfalto levantado em volta e terra revirada. Só desenho.</summary>
        public static void Crater(LevelBuilder b, double x, double z, double r) { b.Model("rubble_crater", V(x, 0, z), null, Hash(x, z) * 6.28, r); Bits(b, x + r * 0.7, z - r * 0.5, r * 0.7); }

        // ------------------------------------------------------------ carcaças

        /// <summary>Ônibus (`kind` 0), caminhão de coleta (1) ou ambulância (2) queimados: 6,4 m, tapam a vista e a bala.</summary>
        public static void Wreck(LevelBuilder b, double x, double z, bool alongX, int kind)
        {
            double yaw = (alongX ? 0 : Math.PI / 2) + (Hash(x, z) < 0.5 ? Math.PI : 0), e = Hash(z, x) < 0.5 ? -1 : 1; string id = kind == 0 ? "wreck_bus" : kind == 2 ? "wreck_ambulance" : Hash(z, x, 2) < 0.5 ? "wreck_truck_a" : "wreck_truck_b";
            b.Model(id, V(x, 0, z), () => b.Box(V(x, 1.3, z), alongX ? V(6.4, 2.6, 2.4) : V(2.4, 2.6, 6.4), "rustSteel"), yaw); Bits(b, x + (alongX ? 2 : e * 1.8), z + (alongX ? e * 1.8 : 2), 0.8);
        }

        /// <summary>Monte de escombro do tamanho de dois caixotes: abrigo de agachado ou, com `tall`, de pé.</summary>
        public static void Pile(LevelBuilder b, double x, double z, bool alongX, bool tall)
        {
            Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l); Vec3 At(double o, double h) => alongX ? V(x + o, h, z) : V(x, h, z - o);
            b.Model((tall ? "rubble_tall_" : "rubble_low_") + (Hash(x, z, 4) < 0.5 ? "a" : "b"), V(x, 0, z), () => { b.Box(At(0, 0.6), Size(2.5, 1.2, 1.15), "gravel", Tint(0xb0a490)); if (tall) b.Box(At(-0.2, 1.7), Size(1.3, 1.0, 0.75), "brick", Tint(0xa89888)); }, alongX ? 0 : Math.PI / 2);
        }

        /// <summary>Carro queimado, às vezes capotado: abrigo de agachado de 4 m.</summary>
        public static void Car(LevelBuilder b, double x, double z, bool alongX)
        {
            double yaw = (alongX ? 0 : Math.PI / 2) + (Hash(x, z, 5) < 0.5 ? Math.PI : 0);
            b.Model("wreck_car_" + "abcd"[(int)(Hash(z, x, 5) * 4)], V(x, 0, z), () => b.Box(V(x, 0.675, z), alongX ? V(4, 1.35, 1.7) : V(1.7, 1.35, 4), "rustSteel"), yaw);
        }

        // ------------------------------------------------------------ rua

        /// <summary>Fio com barriga entre dois pontos quaisquer.</summary>
        public static void Cable(LevelBuilder b, Vec3 p, Vec3 q, double sag, int n = 5)
        {
            double dx = q.X - p.X, dz = q.Z - p.Z, flat = JsMath.Hypot(dx, dz), yaw = Math.Atan2(dx, dz); Vec3 at(double t) => V(p.X + dx * t, p.Y + (q.Y - p.Y) * t - sag * 4 * t * (1 - t), p.Z + dz * t);
            for (int i = 0; i < n; i++) { Vec3 u = at(i / (double)n), v = at((i + 1) / (double)n); double run = flat / n, up = v.Y - u.Y; b.Deco((u + v) * 0.5f, V(0.035, 0.035, JsMath.Hypot(run, up) + 0.03), "metalFlat", new SolidOpts { Ry = yaw, Rx = -Math.Atan2(up, run), Tint = 0x1c1a18, CastShadow = false }); }
        }

        /// <summary>Poste de madeira torto, com cruzetas e isoladores; devolve a ponta, para prender os fios.</summary>
        public static Vec3 Pole(LevelBuilder b, double x, double z, double lean, double yaw, double h = 7.4)
        {
            // Inclina em torno do pé: o meio e a ponta seguem o mesmo ângulo.
            double s = Math.Sin(lean), c = Math.Cos(lean), ux = Math.Sin(yaw), uz = Math.Cos(yaw); Vec3 up(double t, double side = 0) => V(x + ux * s * t + uz * side, c * t, z + uz * s * t - ux * side);
            b.Cyl(up(h / 2 - 0.1), 0.26, h, "wood", new SolidOpts { Collider = SolidCollider.None, Ry = yaw, Rx = lean, Tint = 0x6a5844 }); b.Clip(x - 0.15, 0, z - 0.15, x + 0.15, 2.6, z + 0.15, SolidCollider.World);
            foreach (double t in new[] { h - 0.35, h - 1.05 }) { b.Deco(up(t), V(1.7, 0.1, 0.1), "wood", new SolidOpts { Ry = yaw, Rx = lean, Tint = 0x5a4a3a }); foreach (double q in new[] { -0.7, 0.7 }) b.Cyl(up(t + 0.12, q), 0.09, 0.14, "plasterClean", new SolidOpts { Collider = SolidCollider.None, Tint = 0x8a9a94 }); }
            b.Cyl(up(h - 1.7, 0.3), 0.42, 0.7, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Ry = yaw, Rx = lean, Tint = 0x6a6e6a }); Bits(b, x, z, 0.6); return up(h - 0.3);
        }

        /// <summary>Calçada partida com meio-fio em volta de um prédio. Só desenho.</summary>
        public static void Walk(LevelBuilder b, double x0, double z0, double x1, double z1, double w = 1.5)
        {
            void Strip(double a0, double c0, double a1, double c1)
            {
                bool ax = a1 - a0 > c1 - c0; double len = ax ? a1 - a0 : c1 - c0; int n = (int)Math.Max(1, len / 2.6); double s = len / n;
                for (int i = 0; i < n; i++)
                {
                    double q = Hash(a0 + i, c0, len); if (q < 0.1) continue; double o = (i + 0.5) * s, lift = q > 0.8 ? 0.012 : 0;
                    b.Deco(ax ? V(a0 + o, 0.028 + lift, (c0 + c1) / 2) : V((a0 + a1) / 2, 0.028 + lift, c0 + o), ax ? V(s - 0.03, 0.03, c1 - c0) : V(a1 - a0, 0.03, s - 0.03), "pavers", new SolidOpts { Tint = q < 0.4 ? 0xa89e90 : q < 0.7 ? 0x9c9284 : 0xb4aa9c, CastShadow = false, Rx = !ax && q > 0.8 ? 0.012 : 0, Rz = ax && q > 0.8 ? 0.012 : 0 });
                }
            }
            Strip(x0 - w, z0 - w, x1 + w, z0); Strip(x0 - w, z1, x1 + w, z1 + w); Strip(x0 - w, z0, x0, z1); Strip(x1, z0, x1 + w, z1);
            foreach (int k in Sides)
            {
                double kz = k < 0 ? z0 - w - 0.08 : z1 + w + 0.08, kx = k < 0 ? x0 - w - 0.08 : x1 + w + 0.08, cut = 0.25 + Hash(kx, kz) * 0.4;
                void Kerb(double a, double c, bool ax, double line) { double len = c - a; b.Deco(ax ? V(a + len * cut / 2 - 0.15, 0.05, line) : V(line, 0.05, a + len * cut / 2 - 0.15), ax ? V(len * cut - 0.3, 0.1, 0.16) : V(0.16, 0.1, len * cut - 0.3), "concrete", Flat(0xb0a89a)); b.Deco(ax ? V(c - len * (1 - cut) / 2 + 0.1, 0.045, line) : V(line, 0.045, c - len * (1 - cut) / 2 + 0.1), ax ? V(len * (1 - cut) - 0.4, 0.09, 0.16) : V(0.16, 0.09, len * (1 - cut) - 0.4), "concrete", Flat(0xa49c8e)); }
                Kerb(x0 - w, x1 + w, true, kz); Kerb(z0 - w, z1 + w, false, kx);
            }
        }

        // ------------------------------------------------------------ prédios maciços

        /// <summary>
        /// Prédio que não se entra: uma parte inteira, com fachada marcada de bala e fogo, e outra que desabou e deixa ver lajes, pilares, papel de parede e móveis.
        /// `faces` são os lados que alguém enxerga; `from` corta o detalhe abaixo dessa altura (fachada atrás de muro).
        /// </summary>
        public static void Hulk(LevelBuilder b, double x0, double z0, double x1, double z1, int floors, string mat, int tint, string faces = "nsew", bool shops = false, double from = 0)
        {
            const double F = 3.2; double seed = Hash(x0, z1), W = x1 - x0, D = z1 - z0, H = floors * F + 0.4, G = F + 0.2, cz = (z0 + z1) / 2; bool left = seed < 0.5; double part = 0.58 + Hash(z0, x1) * 0.12;
            double cut = left ? x1 - W * part : x0 + W * part, a0 = left ? cut : x0, a1 = left ? x1 : cut, d0 = left ? x0 : cut, d1 = left ? cut : x1, dir = left ? -1 : 1, dw = d1 - d0, cd = (d0 + d1) / 2;
            b.Block(a0, 0, z0, a1, H, z1, mat, Tint(tint)); b.Block(d0, 0, z0, d1, G, z1, mat, Tint(tint));
            // Parte aberta: cada laje recua um pouco mais que a de baixo.
            for (int k = 1; k < floors; k++)
            {
                double y = k * F + 0.2, reach = dw * (1 - 0.24 * (k - 1) - Hash(k, x0, z0) * 0.16), edge = cut + dir * reach, mid = (cut + edge) / 2, back = z0 + D * 0.5; int paper = Papers[(int)(Hash(x0, k, z0) * Papers.Length)];
                b.Deco(V(mid, y - 0.1, cz), V(reach, 0.22, D - 0.1 - k * 0.5), "concreteWorn", Tint(DUST)); foreach (int s in Sides) b.Deco(V(mid, y - 0.32, cz + s * (D * 0.5 - 0.5 - k * 0.25)), V(reach - 0.1, 0.24, 0.24), "concrete", Tint(0x9a9284));
                Rebars(b, edge, y - 0.1, cz, D * 0.8, dir * Math.PI / 2, from > 0 ? 4 : 7, 0.7);
                b.Deco(V(cut + dir * reach * 0.36, y + 1.32, back), V(reach * 0.72, 2.64, 0.16), "plaster", Tint(paper)); b.Deco(V(cut + dir * reach * 0.62, y + 0.7, back), V(reach * 0.4, 1.4, 0.15), "brick", Tint(0xa89888)); b.Deco(V(cut + dir * 0.03, y + 1.4, cz), V(0.05, 2.6, D - 0.5), "plaster", Tint(paper));
                if (k < floors - 1) foreach (int s in Sides) b.Deco(V(edge - dir * (0.5 + Hash(k, s) * 0.8), y + F / 2 - 0.1, cz + s * (D * 0.5 - 0.6)), V(0.34, F - 0.2, 0.34), "concrete", Tint(0xa0988a));
                // Mobília esquecida no andar.
                if (from <= 0) foreach (int s in Sides) { double q = Hash(k, s, x1), mx = cut + dir * (0.9 + q * 1.2), mz = back + s * 1.3; if (Math.Abs(mz - cz) > D / 2 - 0.8) continue; if (q < 0.4) { b.Deco(V(mx, y + 0.3, mz), V(1.0, 0.4, 1.9), "canvas", Tint(0x8a7a68)); b.Deco(V(mx, y + 0.55, mz - 0.9), V(1.0, 0.9, 0.08), "wood", Tint(WOOD)); } else if (q < 0.7) b.Deco(V(mx, y + 0.95, back + s * 0.4), V(1.2, 1.9, 0.5), "wood", Tint(WOOD)); else b.Deco(V(mx, y + 0.42, mz), V(1.3, 0.8, 0.7), "paintedSteel", Tint(0x8a8c84)); }
                if (Hash(k, z1) < 0.6) b.Deco(V(edge - dir * 0.25, y - 1.0, cz - D * 0.2), V(0.16, 1.7, 1.6), "concreteWorn", new SolidOpts { Rz = dir * 0.35, Tint = DUST }); else b.Deco(V(edge - dir * 0.4, y + F * 0.62, cz + D * 0.12), V(0.04, 1.5, 1.4), "canvas", new SolidOpts { Tint = 0x8a4a3a, Rx = 0.08 });
            }
            b.Deco(V(cd, G + 0.06, cz), V(dw, 0.12, D), "gravel", Tint(0xa89c88)); if (from <= 0) foreach (int s in Sides) { b.Deco(V(d1 - dw * 0.5 + dir * dw * 0.3, G + 0.3, cz + s * D * 0.3), V(1.6, 0.24, 1.3), "concrete", new SolidOpts { Ry = s, Rz = 0.4, Tint = DUST }); Bits(b, cd, cz + s * D * 0.3, 1.4, G + 0.1); }
            // Coroa quebrada da parte inteira e telhado sujo.
            b.Deco(V((a0 + a1) / 2, H + 0.05, cz), V(a1 - a0 - 0.5, 0.1, D - 0.5), "gravel", Tint(0x8c8274));
            void Crown(bool ax, double line, double c0, double c1) { int n = (int)Math.Max(2, (c1 - c0) / 1.9); double s = (c1 - c0) / n; var tops = new double[n]; for (int i = 0; i < n; i++) { double h = Hash(c0 + i, line, x0) * 1.9 - 0.25, o = c0 + (i + 0.5) * s; tops[i] = H + Math.Max(0, h - 0.15); if (h < 0.3) continue; h -= 0.15; b.Deco(ax ? V(o, H + h / 2, line) : V(line, H + h / 2, o), ax ? V(s, h, 0.3) : V(0.3, h, s), mat, Tint(tint)); } Jag(b, ax, line, c0, c1, tops, 0.3, mat, tint, from > 0 ? 1.3 : 0.8, 0.55); }
            if (faces.IndexOf('n') >= 0) Crown(true, z0 + 0.15, a0, a1); if (faces.IndexOf('s') >= 0) Crown(true, z1 - 0.15, a0, a1); if (from <= 0) Crown(false, left ? x1 - 0.15 : x0 + 0.15, z0, z1); Crown(false, cut + (left ? 0.15 : -0.15), z0, z1);
            foreach (char f in faces)
            {
                bool ax = f == 'n' || f == 's'; double L = ax ? W : D; var l = new LocalBuilder(b, ax ? (x0 + x1) / 2 : f == 'w' ? x0 : x1, 0, ax ? (f == 'n' ? z0 : z1) : cz, f.ToString());
                // Lado de l em que ficou a parte aberta.
                double sign = l.At(1, 0, 0).X - l.At(0, 0, 0).X, wc = ax ? (cut - (x0 + x1) / 2) * sign : 0; bool openHigh = ax && (left ? sign < 0 : sign > 0), low = !ax && (f == 'w') == left;
                Front(l, L, floors, x => low ? 1 : ax && (openHigh ? x > wc : x < wc) ? 1 : floors, mat, shops, from, Hash(x0, z0, f));
            }
        }

        /// <summary>Fachada: embasamento, faixas entre andares, janelas quebradas, tapadas ou queimadas, rombos e reboco caído.</summary>
        private static void Front(LocalBuilder l, double L, int floors, Func<double, int> tall, string mat, bool shops, double from, double seed)
        {
            const double F = 3.2; int n = (int)Math.Max(1, Math.Floor(L / 2.9)); double s = L / n;
            if (from <= 0) { l.Box(0, 0.28, 0.03, L + 0.1, 0.56, 0.12, "concreteDark", 0xa09a8e); l.Box(0, 0.6, 0.06, L + 0.1, 0.09, 0.18, "concrete", TRIM); }
            // Uma faixa por andar, só no trecho que ficou de pé.
            for (int k = 1; k < floors; k++)
            {
                double a = double.NaN, c = 0; for (int i = 0; i < n; i++) { double o = -L / 2 + (i + 0.5) * s; if (tall(o) <= k) continue; if (double.IsNaN(a)) a = o - s / 2; c = o + s / 2; }
                if (!double.IsNaN(a) && k * F + 0.4 > from) l.Box((a + c) / 2, k * F + 0.3, 0.04, c - a, 0.16, 0.12, "concrete", TRIM);
            }
            for (int i = 0; i < n; i++)
            {
                double o = -L / 2 + (i + 0.5) * s; int up = tall(o);
                for (int k = 0; k < up; k++)
                {
                    double y = k * F + 1.95, h = Hash(i, k, seed * 9); if (y + 1 < from) continue;
                    if (k == 0 && shops)
                    {
                        // Loja saqueada: porta de enrolar torta, vão escuro com tábuas ou vitrine arrombada, letreiro caído.
                        if (h < 0.45) l.Prop(h < 0.2 ? "shutter_window_graffiti" : "shutter_window", o, 0.62, 0.18); else { l.Box(o, 1.55, 0.02, 2.1, 1.9, 0.05, "flat", DARK); for (int q = 0; q < 3; q++) l.Box(o, 0.95 + q * 0.55, 0.07 + q * 0.004, 2.3, 0.24, 0.04, "wood", WOOD, Roll(l, (Hash(q, i, seed) - 0.5) * 0.3)); }
                        l.Box(o, 2.82, 0.12, s - 0.4, 0.42, 0.1, "paintedSteel", new[] { 0x4a5a54, 0x7a4034, 0x3a4a5a, 0x6a5a3a }[(int)(h * 40) % 4], Roll(l, h > 0.6 ? 0.12 : 0)); continue;
                    }
                    if (h > 0.9)
                    {
                        // Rombo de obus.
                        void Put(double q, double u, double d, double w, double hh, double t, string m, int c) => l.Box(q, u, d, w, hh, t, m, c);
                        Flake(Put, o, y, 2.5, 2.3, 0.008, mat.StartsWith("brick") ? "concreteWorn" : "brick", 0xa08c7c, seed + i + k, from <= 0 && k < 2 ? mat : null, 0xb8ae9e); Flake(Put, o + 0.1, y + 0.05, 1.7, 1.5, 0.016, "flat", DARK, seed + i + k + 5, null, 0, 0.02);
                        if (from <= 0) for (int q = 0; q < 3; q++) l.Box(o - 0.5 + q * 0.5, y + 0.5 - h * q * 0.3, 0.12, 0.03, 0.9, 0.03, "metalFlat", REBAR, Roll(l, (q - 1) * 0.5 + h));
                        continue;
                    }
                    l.Box(o, y, 0.004, 1.2, 1.5, 0.02, "windowDark", 0xffffff); l.Box(o, y - 0.8, 0.09, 1.5, 0.11, 0.24, "concrete", TRIM); if (from <= 0) l.Box(o, y + 0.82, 0.05, 1.42, 0.16, 0.14, "concrete", TRIM);
                    if (h < 0.3) { l.Box(o + 0.05, y + 1.05, 0.011, 1.25, 0.4, 0.012, "flat", SOOT, Roll(l, 0.05)); l.Box(o + 0.12, y + 1.4, 0.0105, 0.8, 0.5, 0.012, "flat", 0x453e36, Roll(l, 0.12)); }
                    else if (h < 0.5) for (int q = 0; q < 2; q++) l.Box(o, y - 0.3 + q * 0.6, 0.04 + q * 0.004, 1.4, 0.24, 0.04, "wood", WOOD, Roll(l, (Hash(q, k, i) - 0.5) * 0.4));
                    else if (h < 0.68) { l.Box(o, y, 0.03, 0.06, 1.5, 0.05, "wood", 0x8a7c68); l.Box(o, y + 0.2, 0.03, 1.2, 0.06, 0.05, "wood", 0x8a7c68); l.Box(o - 0.3, y - 0.3, 0.02, 0.5, 0.8, 0.012, "flat", 0x54626a, Roll(l, 0.5)); }
                    else if (h < 0.8) l.Box(o + 0.2, y + 0.1, 0.05, 0.7, 1.4, 0.03, "canvas", 0x8a8070, Roll(l, 0.06));
                    if (k > 0 && h > 0.7) { l.Box(o, y - 0.95, 0.5, 1.9, 0.14, 1.0, "concrete", TRIM, Roll(l, h > 0.8 ? 0.16 : 0)); for (int q = 0; q < 6; q++) if (Hash(q, i, k + seed) > 0.25) l.Box(o - 0.85 + q * 0.34, y - 0.45, 0.96, 0.03, 0.9, 0.03, "metalFlat", 0x2c2824); }
                }
                // Reboco caído com o tijolo à mostra e furos de bala.
                double g = Hash(i, seed * 7); int fl = (int)(g * 97) % Math.Max(1, up); if (g > 0.35 && fl * F + 1 > from - 1 && !mat.StartsWith("brick")) Flake((q, u, d, w, hh, t, m, c) => l.Box(q, u, d, w, hh, t, m, c), o + s * 0.5, fl * F + 1.3 + g, 0.75 + g * 0.6, 0.8 + g * 0.6, 0.006, "brick", 0xa89484, g * 9, from <= 0 && fl < 2 ? mat : null, 0xb8ae9e);
            }
        }
        /// <summary>Giro no plano da fachada, para qualquer lado.</summary>
        private static SolidOpts Roll(LocalBuilder l, double a) { Vec3 d = l.At(0, 0, 1) - l.At(0, 0, 0); return Math.Abs(d.Z) > 0.5 ? new SolidOpts { Rz = a } : new SolidOpts { Rx = a }; }
    }
}
