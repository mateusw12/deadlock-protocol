using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>
    /// Acabamento de fase pronta: rodapés, pilares protegidos, instalações, juntas e remendos. Tudo sem colisão:
    /// não muda linha de visão, largura nem cobertura.
    /// </summary>
    public static class ArenaFinish
    {
        private const int PIPE = 0x6b6f6d, PANEL = 0x8c938f, YELLOW = 0xc79a22, INK = 0x23261f;

        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };

        /// <summary>Sorteio fixo por posição, sem mexer na sequência de Noise usada pela fase.</summary>
        private static double Hash(double x, double z) { double v = Math.Sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.Floor(v); }

        private static bool Masonry(string m) => m == "brick" || m == "brickPale" || m == "brickPainted" || m == "concrete" || m == "concreteDark" || m == "stone" || m.StartsWith("plaster", StringComparison.Ordinal);

        /// <summary>Peças retas e visíveis que a fase já tem, para enfeitar.</summary>
        private static List<Solid> Standing(LevelBuilder b)
        {
            var list = new List<Solid>();
            foreach (var s in b.Solids)
                if (s.Visible && s.Model < 0 && s.Collider != SolidCollider.None && s.Shape == SolidShape.Box && s.Rx == 0 && s.Rz == 0 && s.Ry == 0) list.Add(s);
            return list;
        }

        /// <summary>Base de concreto nas paredes, capa nos muros altos de fora e eletrodutos com quadros nas paredes longas.</summary>
        public static void Walls(LevelBuilder b)
        {
            foreach (var s in Standing(b))
            {
                double thin = Math.Min(s.S.X, s.S.Z), len = Math.Max(s.S.X, s.S.Z), foot = s.P.Y - s.S.Y / 2;
                if (thin > 0.5 || len < 1.2 || s.S.Y < 2.4 || !Masonry(s.Mat)) continue;
                bool alongX = s.S.X > s.S.Z;
                Vec3 Size(double l, double h, double t) => alongX ? V(l, h, t) : V(t, h, l);
                Vec3 At(double o, double y, double side) => alongX ? V(s.P.X + o, y, s.P.Z + side) : V(s.P.X + side, y, s.P.Z + o);
                b.Deco(At(0, foot + 0.17, 0), Size(len + 0.03, 0.34, thin + 0.08), "concreteDark", Flat(0xc4c0b6));
                if (s.S.Y >= 3.8 && s.S.Y <= 6 && foot < 0.05) b.Deco(At(0, foot + s.S.Y + 0.05, 0), Size(len + 0.05, 0.1, thin + 0.14), "concrete");
                if (len < 4.5 || s.S.Y < 2.9 || s.S.Y > 6) continue;
                foreach (double face in new[] { -1.0, 1.0 })
                {
                    double side = face * (thin / 2 + 0.035), h = foot + 2.75 + (Hash(s.P.X + face, s.P.Z) - 0.5) * 0.2;
                    if (Hash(s.P.Z + face, s.P.X) < 0.35) continue;
                    b.Deco(At(0, h, side), Size(len - 0.5, 0.05, 0.05), "metalFlat", Flat(PIPE));
                    for (double o = -len / 2 + 1.2; o < len / 2 - 0.8; o += 5.5)
                    {
                        double drop = h - foot - 1.5;
                        b.Deco(At(o, h - drop / 2, side), Size(0.045, drop, 0.045), "metalFlat", Flat(PIPE));
                        if (Hash(o, s.P.X + s.P.Z + face) < 0.5) continue;
                        b.Deco(At(o, foot + 1.3, side + face * 0.04), Size(0.46, 0.62, 0.12), "paintedSteel", Flat(PANEL));
                        b.Deco(At(o - 0.12, foot + 1.42, side + face * 0.105), Size(0.1, 0.1, 0.02), "flat", Flat(YELLOW));
                        b.Deco(At(o + 0.1, foot + 1.16, side + face * 0.105), Size(0.14, 0.03, 0.02), "flat", Flat(INK));
                    }
                }
            }
        }

        /// <summary>Faixa amarela e preta no pé de pilares e colunas.</summary>
        public static void Columns(LevelBuilder b)
        {
            foreach (var s in Standing(b))
            {
                if (s.S.X > 0.65 || s.S.Z > 0.65 || s.S.X < 0.15 || s.S.Z < 0.15 || s.S.Y < 2.6) continue;
                double foot = s.P.Y - s.S.Y / 2;
                b.Deco(V(s.P.X, foot + 0.55, s.P.Z), V(s.S.X + 0.05, 1.1, s.S.Z + 0.05), "paintedSteel", Flat(YELLOW));
                foreach (double y in new[] { 0.3, 0.75 }) b.Deco(V(s.P.X, foot + y, s.P.Z), V(s.S.X + 0.065, 0.16, s.S.Z + 0.065), "flat", Flat(INK));
                b.Deco(V(s.P.X, foot + 0.03, s.P.Z), V(s.S.X + 0.22, 0.06, s.S.Z + 0.22), "metalFlat", Flat(PIPE));
            }
        }

        /// <summary>Batente e verga de um vão; `x`, `z` é o meio dele no eixo da parede.</summary>
        public static void Frame(LevelBuilder b, double x, double z, double width, double height, bool alongX, double y = 0, double thick = 0.4)
        {
            Vec3 At(double o, double h) => alongX ? V(x + o, y + h, z) : V(x, y + h, z + o);
            Vec3 Size(double l, double h, double t) => alongX ? V(l, h, t) : V(t, h, l);
            foreach (double k in new[] { -1.0, 1.0 }) b.Deco(At(k * (width / 2 + 0.04), height / 2), Size(0.1, height, thick + 0.08), "paintedSteel", Flat(0x4d5450));
            b.Deco(At(0, height + 0.07), Size(width + 0.3, 0.14, thick + 0.11), "paintedSteel", Flat(0x4d5450));
            b.Deco(At(0, 0.006), Size(width - 0.02, 0.01, thick + 0.2), "metalFlat", Flat(PIPE));
        }

        /// <summary>Duto de chapa no alto, ao longo de Z, com flanges e tirantes até `roof`.</summary>
        public static void Duct(LevelBuilder b, double x, double y, double z0, double z1, double roof)
        {
            b.Deco(V(x, y, (z0 + z1) / 2), V(0.62, 0.46, z1 - z0), "sheet", Flat(0xaeb4b2));
            for (double z = z0 + 0.6; z < z1; z += 3)
            {
                b.Deco(V(x, y, z), V(0.68, 0.52, 0.06), "metalFlat", Flat(PIPE));
                b.Deco(V(x, (y + 0.23 + roof) / 2, z), V(0.03, roof - y - 0.23, 0.03), "metalFlat", Flat(PIPE));
                b.Deco(V(x, y - 0.245, z + 1.5 < z1 ? z + 1.5 : z), V(0.36, 0.03, 0.5), "metalFlat", Flat(0x3a3a38));
            }
        }

        /// <summary>Barrado pintado nas paredes de reboco de dentro, dos dois lados.</summary>
        public static void Dado(LevelBuilder b, double x0, double z0, double x1, double z1, int tint)
        {
            foreach (var s in Standing(b))
            {
                double thin = Math.Min(s.S.X, s.S.Z), len = Math.Max(s.S.X, s.S.Z), foot = s.P.Y - s.S.Y / 2;
                if (thin > 0.35 || len < 0.6 || s.S.Y < 2.2 || !s.Mat.StartsWith("plaster", StringComparison.Ordinal) || s.P.X < x0 || s.P.X > x1 || s.P.Z < z0 || s.P.Z > z1) continue;
                bool alongX = s.S.X > s.S.Z;
                b.Deco(V(s.P.X, foot + 0.72, s.P.Z), alongX ? V(len + 0.01, 0.76, thin + 0.02) : V(thin + 0.02, 0.76, len + 0.01), "paintedSteel", Flat(tint));
                b.Deco(V(s.P.X, foot + 1.13, s.P.Z), alongX ? V(len + 0.015, 0.06, thin + 0.05) : V(thin + 0.05, 0.06, len + 0.015), "wood", Flat(0x9a8468));
            }
        }

        /// <summary>Juntas de dilatação e remendos no piso de uma área, `y` é a cota dele.</summary>
        public static void Joints(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double step)
        {
            for (double x = x0 + step; x < x1 - 0.5; x += step) b.Deco(V(x, y + 0.003, (z0 + z1) / 2), V(0.035, 0.004, z1 - z0 - 0.1), "flat", Flat(0x35332e));
            for (double z = z0 + step; z < z1 - 0.5; z += step) b.Deco(V((x0 + x1) / 2, y + 0.005, z), V(x1 - x0 - 0.1, 0.004, 0.035), "flat", Flat(0x35332e));
        }

        /// <summary>Remendos espalhados, sempre nos mesmos lugares.</summary>
        public static void Patches(LevelBuilder b, double x0, double z0, double x1, double z1, double y, string mat, int tint, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double w = 0.9 + Hash(i, x0) * 2.2, d = 0.7 + Hash(z0, i) * 1.8;
                double x = x0 + w / 2 + Hash(i * 3.1, z1) * (x1 - x0 - w), z = z0 + d / 2 + Hash(x1, i * 7.7) * (z1 - z0 - d);
                b.Deco(V(x, y + 0.006 + (i % 5) * 0.0004, z), V(w, 0.004, d), mat, Flat(tint));
            }
        }

        /// <summary>Bueiro redondo ou grelha.</summary>
        public static void Drain(LevelBuilder b, double x, double z, double y = 0, bool grate = false, bool alongX = true)
        {
            if (!grate)
            {
                b.Deco(V(x, y + 0.008, z), V(0.86, 0.008, 0.86), "metalFlat", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0x4a4744, CastShadow = false });
                b.Deco(V(x, y + 0.014, z), V(0.66, 0.006, 0.66), "metalFlat", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0x6a655e, CastShadow = false });
                return;
            }
            b.Deco(V(x, y + 0.008, z), alongX ? V(1.1, 0.008, 0.34) : V(0.34, 0.008, 1.1), "metalFlat", Flat(0x3a3a38));
            for (int i = -3; i <= 3; i++) b.Deco(V(x + (alongX ? i * 0.14 : 0), y + 0.015, z + (alongX ? 0 : i * 0.14)), alongX ? V(0.05, 0.006, 0.3) : V(0.3, 0.006, 0.05), "metalFlat", Flat(0x7a766e));
        }

        /// <summary>Meio-fio com sarjeta ao pé de um muro reto.</summary>
        public static void Kerb(LevelBuilder b, double x0, double z0, double x1, double z1, double y = 0)
        {
            bool alongX = z0 == z1; double len = alongX ? x1 - x0 : z1 - z0;
            var mid = V((x0 + x1) / 2, y, (z0 + z1) / 2);
            b.Deco(V(mid.X, y + 0.05, mid.Z), alongX ? V(len, 0.1, 0.18) : V(0.18, 0.1, len), "concrete", Flat(0xb8b2a6));
            for (double o = -len / 2 + 2; o < len / 2 - 1; o += 9) Drain(b, mid.X + (alongX ? o : 0.3), mid.Z + (alongX ? 0.3 : o), y, true, alongX);
        }

        /// <summary>Mato ao longo de uma cerca ou muro, do lado dado por `side`.</summary>
        public static void Weeds(LevelBuilder b, double x0, double z0, double x1, double z1, double side, double y = 0)
        {
            bool alongX = z0 == z1; double len = alongX ? x1 - x0 : z1 - z0;
            for (double o = 0.4; o < len; o += 0.9)
            {
                double x = alongX ? x0 + o : x0 + side, z = alongX ? z0 + side : z0 + o, h = Hash(x, z);
                if (h < 0.45) continue;
                b.Prop("grass_tuft", x, y, z, h * 360, 0.45 + h * 0.6);
            }
        }

        /// <summary>Entulho miúdo encostado.</summary>
        public static void Rubble(LevelBuilder b, double x, double z, double y = 0)
        {
            for (int i = 0; i < 9; i++)
            {
                double a = Hash(x + i, z) * Math.PI * 2, r = Hash(z + i, x) * 0.7, w = 0.08 + Hash(i, x + z) * 0.22;
                b.Deco(V(x + Math.Cos(a) * r, y + w * 0.22, z + Math.Sin(a) * r), V(w * 1.4, w * 0.45, w), i % 3 == 0 ? "brick" : "concrete", new SolidOpts { Ry = a * 2, Tint = 0xb0aaa0 });
            }
        }
    }
}
