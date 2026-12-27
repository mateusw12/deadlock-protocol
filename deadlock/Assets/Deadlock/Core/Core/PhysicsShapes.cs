using System;

namespace Deadlock.Core
{
    internal enum ShapeKind : byte { Box, Cylinder, Capsule, Ball }

    /// <summary>Volume convexo no mundo. Cápsula é sempre vertical; caixa e cilindro giram livremente.</summary>
    internal struct Shape
    {
        public ShapeKind Kind;
        public bool Enabled;
        /// <summary>Eixo local Y igual ao do mundo: vale o caminho curto das contas.</summary>
        public bool Upright;
        public bool Dynamic;
        /// <summary>Roda: redonda em volta do eixo Z.</summary>
        public bool Round;
        public int Group, Body, Leaf;
        public Vec3 C;
        /// <summary>Eixos locais, no mundo.</summary>
        public Vec3 Ax, Ay, Az;
        /// <summary>Meias medidas. Cilindro: (raio, meia altura, raio). Cápsula: (raio, meio trecho reto, raio). Esfera: raio em X.</summary>
        public Vec3 H;
        public ColliderTag Tag;

        public void Turn(float x, float y, float z, float w)
        {
            float l = MathF.Sqrt(x * x + y * y + z * z + w * w);
            if (l < 1e-6f) { x = y = z = 0; w = 1; } else { l = 1 / l; x *= l; y *= l; z *= l; w *= l; }
            Ax = new Vec3(1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w));
            Ay = new Vec3(2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w));
            Az = new Vec3(2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y));
            Upright = Ay.Y > 0.9999999f;
            if (Upright) { Ay = Vec3.Up; Ax.Y = 0; Az.Y = 0; }
        }

        public readonly void Bounds(out Vec3 min, out Vec3 max)
        {
            Vec3 e;
            if (Kind == ShapeKind.Ball) e = new Vec3(H.X, H.X, H.X);
            else if (Kind == ShapeKind.Capsule) e = new Vec3(H.X, H.Y + H.X, H.X);
            else e = new Vec3(
                MathF.Abs(Ax.X) * H.X + MathF.Abs(Ay.X) * H.Y + MathF.Abs(Az.X) * H.Z,
                MathF.Abs(Ax.Y) * H.X + MathF.Abs(Ay.Y) * H.Y + MathF.Abs(Az.Y) * H.Z,
                MathF.Abs(Ax.Z) * H.X + MathF.Abs(Ay.Z) * H.Y + MathF.Abs(Az.Z) * H.Z);
            // Folga contra arredondamento longe da origem.
            e = new Vec3(e.X + 1e-3f, e.Y + 1e-3f, e.Z + 1e-3f);
            min = C - e; max = C + e;
        }

        public readonly Vec3 ToLocal(in Vec3 v) => new Vec3(Vec3.Dot(v, Ax), Vec3.Dot(v, Ay), Vec3.Dot(v, Az));
        public readonly Vec3 ToWorld(in Vec3 v) => new Vec3(Ax.X * v.X + Ay.X * v.Y + Az.X * v.Z, Ax.Y * v.X + Ay.Y * v.Y + Az.Y * v.Z, Ax.Z * v.X + Ay.Z * v.Y + Az.Z * v.Z);

        // ------------------------------------------------ raio

        /// <summary>
        /// Raio de direção unitária. De dentro: com solid, distância e normal zero; sem, a saída, com a normal contra o raio.
        /// </summary>
        public readonly bool Ray(in Vec3 origin, in Vec3 dir, float max, bool solid, out float t, out Vec3 n)
        {
            Vec3 rel = origin - C;
            switch (Kind)
            {
                case ShapeKind.Box: return RayBox(ToLocal(rel), ToLocal(dir), max, solid, out t, out n);
                case ShapeKind.Cylinder: return RayCylinder(ToLocal(rel), ToLocal(dir), max, solid, out t, out n);
                case ShapeKind.Ball: return RayBall(rel, dir, max, solid, out t, out n);
                default: return RayCapsule(rel, dir, max, solid, out t, out n);
            }
        }

        private readonly bool RayBox(in Vec3 o, in Vec3 d, float max, bool solid, out float t, out Vec3 n)
        {
            t = 0; n = default;
            float near = float.NegativeInfinity, far = float.PositiveInfinity; int na = 0, fa = 0;
            if (!Slab(o.X, d.X, H.X, 0, ref near, ref far, ref na, ref fa) || !Slab(o.Y, d.Y, H.Y, 1, ref near, ref far, ref na, ref fa) || !Slab(o.Z, d.Z, H.Z, 2, ref near, ref far, ref na, ref fa)) return false;
            if (far < 0) return false;
            int axis = na;
            if (near < 0)
            {
                if (solid) return max >= 0;
                near = far; axis = fa;
            }
            if (near > max) return false;
            t = near;
            float s = (axis == 0 ? d.X : axis == 1 ? d.Y : d.Z) > 0 ? -1f : 1f;
            n = (axis == 0 ? Ax : axis == 1 ? Ay : Az) * s;
            return true;
        }
        private static bool Slab(float o, float d, float h, int axis, ref float near, ref float far, ref int na, ref int fa)
        {
            if (MathF.Abs(d) < 1e-9f) return o >= -h && o <= h;
            float inv = 1 / d, a = (-h - o) * inv, b = (h - o) * inv;
            if (a > b) { float k = a; a = b; b = k; }
            if (a > near) { near = a; na = axis; }
            if (b < far) { far = b; fa = axis; }
            return near <= far;
        }

        private readonly bool RayCylinder(in Vec3 o, in Vec3 d, float max, bool solid, out float t, out Vec3 n)
        {
            t = 0; n = default;
            float near = float.NegativeInfinity, far = float.PositiveInfinity; int na = 1, fa = 1;
            if (!Slab(o.Y, d.Y, H.Y, 1, ref near, ref far, ref na, ref fa)) return false;
            float a = d.X * d.X + d.Z * d.Z, r2 = H.X * H.X;
            if (a < 1e-12f) { if (o.X * o.X + o.Z * o.Z > r2) return false; }
            else
            {
                float b = -(o.X * d.X + o.Z * d.Z) / a, px = o.X + b * d.X, pz = o.Z + b * d.Z, disc = (r2 - px * px - pz * pz) / a;
                if (disc < 0) return false;
                disc = MathF.Sqrt(disc);
                if (b - disc > near) { near = b - disc; na = 0; }
                if (b + disc < far) { far = b + disc; fa = 0; }
                if (near > far) return false;
            }
            if (far < 0) return false;
            bool exit = false;
            if (near < 0) { if (solid) return max >= 0; near = far; na = fa; exit = true; }
            if (near > max) return false;
            t = near;
            Vec3 l;
            if (na == 1) l = new Vec3(0, d.Y > 0 ? -1 : 1, 0);
            else { float x = o.X + d.X * t, z = o.Z + d.Z * t, k = 1 / MathF.Max(1e-9f, MathF.Sqrt(x * x + z * z)); l = new Vec3(x * k, 0, z * k); if (exit) l = -l; }
            n = ToWorld(l);
            return true;
        }

        private readonly bool RayBall(in Vec3 o, in Vec3 d, float max, bool solid, out float t, out Vec3 n) => RaySphere(o, d, H.X, max, solid, out t, out n);
        private static bool RaySphere(in Vec3 o, in Vec3 d, float r, float max, bool solid, out float t, out Vec3 n)
        {
            t = 0; n = default;
            float b = -Vec3.Dot(o, d); Vec3 p = o + d * b;
            float disc = r * r - p.LengthSq;
            if (disc < 0) return false;
            disc = MathF.Sqrt(disc);
            float near = b - disc, far = b + disc;
            if (far < 0) return false;
            bool exit = near < 0;
            if (exit) { if (solid) return max >= 0; near = far; }
            if (near > max) return false;
            t = near; n = (o + d * t) * (1 / r); if (exit) n = -n;
            return true;
        }

        private readonly bool RayCapsule(in Vec3 o, in Vec3 d, float max, bool solid, out float t, out Vec3 n)
        {
            t = 0; n = default;
            float r = H.X, h = H.Y, cy = Mathx.Clamp(o.Y, -h, h);
            bool inside = o.X * o.X + (o.Y - cy) * (o.Y - cy) + o.Z * o.Z < r * r;
            if (inside && solid) return max >= 0;
            float best = inside ? -1f : float.PositiveInfinity; Vec3 bn = default;
            // Corpo: só vale entre os dois centros.
            float a = d.X * d.X + d.Z * d.Z;
            if (a > 1e-12f)
            {
                float b = -(o.X * d.X + o.Z * d.Z) / a, px = o.X + b * d.X, pz = o.Z + b * d.Z, disc = (r * r - px * px - pz * pz) / a;
                if (disc >= 0)
                {
                    float at = inside ? b + MathF.Sqrt(disc) : b - MathF.Sqrt(disc), y = o.Y + d.Y * at;
                    if (at >= 0 && y >= -h && y <= h) { best = at; bn = new Vec3((o.X + d.X * at) / r, 0, (o.Z + d.Z * at) / r); }
                }
            }
            for (int k = -1; k <= 1; k += 2)
            {
                Vec3 q = new Vec3(o.X, o.Y - h * k, o.Z);
                if (!RaySphere(q, d, r, float.PositiveInfinity, true, out float s, out Vec3 m)) continue;
                if (inside)
                {
                    float b = -Vec3.Dot(q, d); s = b + MathF.Sqrt(MathF.Max(0, r * r - (q + d * b).LengthSq)); m = (q + d * s) * (1 / r);
                    if (s > best) { best = s; bn = m; }
                }
                else if (s < best && s > 0) { best = s; bn = m; }
            }
            if (best < 0 || best > max) return false;
            t = best; n = inside ? -bn : bn;
            return true;
        }

        // ------------------------------------------------ distância a um trecho vertical

        /// <summary>
        /// Distância do volume ao trecho vertical de centro c e meia altura hh. Negativa quando se cruzam.
        /// n aponta do volume para o trecho; seg é o ponto do trecho mais próximo.
        /// </summary>
        public readonly float Distance(in Vec3 c, float hh, out Vec3 n, out Vec3 seg)
        {
            Vec3 rel = c - C;
            switch (Kind)
            {
                case ShapeKind.Box: return DistBox(c, rel, hh, out n, out seg);
                case ShapeKind.Cylinder: return DistCylinder(c, rel, hh, out n, out seg);
                default:
                    {
                        float r = H.X, h = Kind == ShapeKind.Capsule ? H.Y : 0, y = Gap(rel.Y, h, hh, out float at);
                        seg = new Vec3(c.X, c.Y + at, c.Z);
                        var v = new Vec3(rel.X, y, rel.Z); float l = v.Length;
                        n = l > 1e-6f ? v * (1 / l) : Vec3.Up;
                        return l - r;
                    }
            }
        }

        /// <summary>Vão vertical entre [y-hh, y+hh] e [-h, h], com sinal; at é o ponto do trecho, a partir do centro dele.</summary>
        private static float Gap(float y, float h, float hh, out float at)
        {
            if (y - hh > h) { at = -hh; return y - hh - h; }
            if (y + hh < -h) { at = hh; return y + hh + h; }
            at = Mathx.Clamp(-y, -hh, hh);
            return 0;
        }
        private static float Out(float v, float h) => v > h ? v - h : v < -h ? v + h : 0;

        private readonly float DistBox(in Vec3 c, in Vec3 rel, float hh, out Vec3 n, out Vec3 seg)
        {
            Vec3 l = ToLocal(rel), e;
            float at;
            if (Upright) e = new Vec3(Out(l.X, H.X), Gap(l.Y, H.Y, hh, out at), Out(l.Z, H.Z));
            else
            {
                var u = new Vec3(Ax.Y, Ay.Y, Az.Y);
                at = hh > 0 ? Nearest(l, u, hh) : 0;
                Vec3 p = l + u * at;
                e = new Vec3(Out(p.X, H.X), Out(p.Y, H.Y), Out(p.Z, H.Z));
            }
            seg = new Vec3(c.X, c.Y + at, c.Z);
            float d2 = e.LengthSq;
            if (d2 > 1e-12f) { float d = MathF.Sqrt(d2); n = ToWorld(e * (1 / d)); return d; }
            return Sink(l, hh, out n);
        }

        /// <summary>Ponto do trecho mais perto da caixa. A derivada da distância é crescente e reta entre as faces: resolve exato.</summary>
        private readonly float Nearest(in Vec3 l, in Vec3 u, float hh)
        {
            float lo = -hh, hi = hh, gl = Slope(l, u, lo), gh = Slope(l, u, hi);
            if (gl >= 0 && gh > 0) return gl > 0 ? lo : Flat(l, u, lo, hi);
            if (gh <= 0 && gl < 0) return gh < 0 ? hi : Flat(l, u, lo, hi);
            for (int i = 0; i < 6; i++)
            {
                float ui = i < 2 ? u.X : i < 4 ? u.Y : u.Z, li = i < 2 ? l.X : i < 4 ? l.Y : l.Z, h = i < 2 ? H.X : i < 4 ? H.Y : H.Z;
                if (MathF.Abs(ui) < 1e-9f) continue;
                float t = ((i & 1) == 0 ? h - li : -h - li) / ui;
                if (t <= lo || t >= hi) continue;
                float g = Slope(l, u, t);
                if (g < 0) { lo = t; gl = g; } else if (g > 0) { hi = t; gh = g; } else return Flat(l, u, lo, hi);
            }
            float span = gh - gl;
            return span > 1e-12f ? lo + (hi - lo) * (-gl / span) : (lo + hi) * 0.5f;
        }
        /// <summary>Trecho em que a distância não muda: fica no ponto mais próximo do centro.</summary>
        private readonly float Flat(in Vec3 l, in Vec3 u, float lo, float hi)
        {
            for (int k = 0; k < 24; k++)
            {
                float m = (lo + hi) * 0.5f, g = Slope(l, u, m);
                if (g < 0) lo = m; else if (g > 0) hi = m; else return m;
            }
            return (lo + hi) * 0.5f;
        }
        private readonly float Slope(in Vec3 l, in Vec3 u, float t) => u.X * Out(l.X + u.X * t, H.X) + u.Y * Out(l.Y + u.Y * t, H.Y) + u.Z * Out(l.Z + u.Z * t, H.Z);

        /// <summary>Trecho dentro da caixa: menor saída, pelas faces ou de lado entre arestas.</summary>
        private readonly float Sink(in Vec3 l, float hh, out Vec3 n)
        {
            var u = new Vec3(Ax.Y, Ay.Y, Az.Y);
            float best = float.MaxValue; Vec3 bn = Vec3.Up;
            Try(new Vec3(1, 0, 0), l, u, hh, ref best, ref bn); Try(new Vec3(0, 1, 0), l, u, hh, ref best, ref bn); Try(new Vec3(0, 0, 1), l, u, hh, ref best, ref bn);
            if (!Upright)
            {
                Try(new Vec3(0, u.Z, -u.Y).Normalized, l, u, hh, ref best, ref bn); Try(new Vec3(-u.Z, 0, u.X).Normalized, l, u, hh, ref best, ref bn); Try(new Vec3(u.Y, -u.X, 0).Normalized, l, u, hh, ref best, ref bn);
            }
            n = ToWorld(bn);
            return -best;
        }
        private readonly void Try(in Vec3 a, in Vec3 l, in Vec3 u, float hh, ref float best, ref Vec3 bn)
        {
            if (a.LengthSq < 0.5f) return;
            float c = Vec3.Dot(a, l), reach = MathF.Abs(a.X) * H.X + MathF.Abs(a.Y) * H.Y + MathF.Abs(a.Z) * H.Z + MathF.Abs(Vec3.Dot(a, u)) * hh, d = reach - MathF.Abs(c);
            if (d < best) { best = d; bn = c >= 0 ? a : -a; }
        }

        private readonly float DistCylinder(in Vec3 c, in Vec3 rel, float hh, out Vec3 n, out Vec3 seg)
        {
            Vec3 l = ToLocal(rel), e; float at, r = H.X;
            if (Upright) { float hd = MathF.Sqrt(l.X * l.X + l.Z * l.Z), k = hd > r ? 1 - r / hd : 0; e = new Vec3(l.X * k, Gap(l.Y, H.Y, hh, out at), l.Z * k); }
            else
            {
                var u = new Vec3(Ax.Y, Ay.Y, Az.Y);
                float lo = -hh, hi = hh;
                if (Vec3.Dot(u, Beyond(l + u * lo)) >= 0) at = lo; else if (Vec3.Dot(u, Beyond(l + u * hi)) <= 0) at = hi;
                else { for (int i = 0; i < 24; i++) { float m = (lo + hi) * 0.5f; if (Vec3.Dot(u, Beyond(l + u * m)) < 0) lo = m; else hi = m; } at = (lo + hi) * 0.5f; }
                e = Beyond(l + u * at);
                l += u * at; hh = 0;
            }
            seg = new Vec3(c.X, c.Y + at, c.Z);
            float d2 = e.LengthSq;
            if (d2 > 1e-12f) { float d = MathF.Sqrt(d2); n = ToWorld(e * (1 / d)); return d; }
            float q = MathF.Sqrt(l.X * l.X + l.Z * l.Z), side = r - q, up = H.Y + hh - MathF.Abs(l.Y);
            if (up < side) { n = Ay * (l.Y >= 0 ? 1 : -1); return -up; }
            n = q > 1e-6f ? ToWorld(new Vec3(l.X / q, 0, l.Z / q)) : Ax;
            return -side;
        }
        private readonly Vec3 Beyond(in Vec3 p) { float hd = MathF.Sqrt(p.X * p.X + p.Z * p.Z), k = hd > H.X ? 1 - H.X / hd : 0; return new Vec3(p.X * k, Out(p.Y, H.Y), p.Z * k); }
    }
}
