using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Objetos soltos: caixas com gravidade, atrito e sono. Quatro subpassos com impulsos acumulados.</summary>
    public sealed partial class ManagedPhysics
    {
        private const float Gravity = -12f, LinearDrag = 0.15f, AngularDrag = 0.7f;
        private const int Substeps = 4;
        /// <summary>Distância em que o contato já é resolvido, antes de encostar.</summary>
        private const float Margin = 0.015f, Slop = 0.003f;
        private const float SleepAfter = 0.5f, SleepLinear = 0.08f, SleepAngular = 0.2f;
        private const int LooseMask = G.World | G.Clip | G.Door | G.Glass | G.Shell | G.Loose | G.Player | G.Rival;

        private struct Contact
        {
            public Body A, B;
            /// <summary>Normal de A para B; A é sempre solto.</summary>
            public Vec3 N, T1, T2, Ra, Rb;
            public float Gap, MassN, MassT1, MassT2, Jn, J1, J2, Friction, Bounce, Hit;
            public int Key; public Vec3 At;
        }
        private struct Memory { public int Key; public Vec3 At; public float Jn, J1, J2; }

        private readonly List<Body> _awake = new List<Body>();
        private Contact[] _contacts = new Contact[128];
        private int _contactCount;
        private Memory[] _last = new Memory[128];
        private int _lastCount;
        private readonly Vec3[] _points = new Vec3[16];
        private readonly float[] _gaps = new float[16];
        private int[] _near = new int[64];

        private void Wake(Body b)
        {
            b.Quiet = 0;
            if (!b.Asleep) return;
            b.Asleep = false; b.Slot = _awake.Count; _awake.Add(b);
        }
        /// <summary>Acorda os soltos encostados nesta peça, que se mexeu ou sumiu.</summary>
        private void Rouse(int shape)
        {
            if (_loose.Count == 0) return;
            _shapes[shape].Bounds(out Vec3 min, out Vec3 max);
            var e = new Vec3(0.03f, 0.03f, 0.03f);
            Gather(min - e, max + e, G.World | G.Loose);
            for (int i = 0; i < _foundCount; i++) { ref var s = ref _shapes[_found[i]]; if (s.Dynamic && _found[i] != shape) Wake(_bodies[s.Body]); }
        }

        public void Impulse(BodyId body, Vec3 impulse, Vec3 at)
        {
            var b = Get(body);
            if (b == null || b.Kind != BodyKind.Loose) return;
            Wake(b);
            b.V += impulse * b.InvM;
            b.W += Spin(b, Vec3.Cross(at - b.Pos, impulse));
        }
        public void SetVelocity(BodyId body, Vec3 vel, Vec3 angVel)
        {
            var b = Get(body);
            if (b == null || b.Kind != BodyKind.Loose) return;
            Wake(b);
            b.V = vel; b.W = angVel;
        }

        /// <summary>Inverso da inércia, no mundo, aplicado a um vetor.</summary>
        private Vec3 Spin(Body b, in Vec3 v)
        {
            ref var s = ref _shapes[b.Shape];
            Vec3 l = s.ToLocal(v);
            return s.ToWorld(new Vec3(l.X * b.InvI.X, l.Y * b.InvI.Y, l.Z * b.InvI.Z));
        }

        public void Step(float dt)
        {
            for (int i = _awake.Count - 1; i >= 0; i--) if (_awake[i].Removed || _awake[i].Asleep) _awake.RemoveAt(i);
            if (_awake.Count == 0 || dt <= 0) { _lastCount = 0; return; }
            Collide(dt);
            float h = dt / Substeps;
            for (int i = 0; i < _awake.Count; i++) { var b = _awake[i]; b.Move = b.Turn = Vec3.Zero; b.Start = b.Pos; }
            float line = 1 / (1 + h * LinearDrag), turn = 1 / (1 + h * AngularDrag);
            for (int s = 0; s < Substeps; s++)
            {
                for (int i = 0; i < _awake.Count; i++) { var b = _awake[i]; b.V.Y += Gravity * h; b.V *= line; b.W *= turn; }
                for (int i = 0; i < _contactCount; i++) { ref var c = ref _contacts[i]; Push(ref c, c.N * c.Jn + c.T1 * c.J1 + c.T2 * c.J2); }
                Solve(h, true);
                for (int i = 0; i < _awake.Count; i++) { var b = _awake[i]; b.Move += b.V * h; b.Turn += b.W * h; }
                Solve(h, false);
            }
            for (int i = 0; i < _contactCount; i++)
            {
                ref var c = ref _contacts[i];
                if (c.Hit > -1f || c.Jn <= 0) continue;
                float j = Math.Max(0, c.Jn - c.MassN * (Vec3.Dot(Relative(c), c.N) + c.Bounce * c.Hit)), d = j - c.Jn;
                c.Jn = j; Push(ref c, c.N * d);
            }
            for (int i = 0; i < _awake.Count; i++) Settle(_awake[i]);
            Remember();
            Rest(dt);
        }

        private static Vec3 Relative(in Contact c)
        {
            Vec3 v = -(c.A.V + Vec3.Cross(c.A.W, c.Ra));
            return c.B == null ? v : v + c.B.V + Vec3.Cross(c.B.W, c.Rb);
        }
        private void Push(ref Contact c, in Vec3 j)
        {
            c.A.V -= j * c.A.InvM; c.A.W -= Spin(c.A, Vec3.Cross(c.Ra, j));
            if (c.B == null) return;
            c.B.V += j * c.B.InvM; c.B.W += Spin(c.B, Vec3.Cross(c.Rb, j));
        }

        private void Solve(float h, bool bias)
        {
            const float zeta = 10f; float omega = 2 * Mathx.Pi * MathF.Min(30f, 0.25f / h), a1 = 2 * zeta + h * omega, a2 = h * omega * a1, a3 = 1 / (1 + a2);
            float rate = omega / a1, soft = a2 * a3, relax = a3;
            for (int i = 0; i < _contactCount; i++)
            {
                ref var c = ref _contacts[i];
                Vec3 slip = -(c.A.Move + Vec3.Cross(c.A.Turn, c.Ra));
                if (c.B != null) slip += c.B.Move + Vec3.Cross(c.B.Turn, c.Rb);
                float gap = c.Gap + Vec3.Dot(slip, c.N), b = 0, mass = 1, give = 0;
                if (gap > 0) b = gap / h; else if (bias) { b = MathF.Max(rate * MathF.Min(0, gap + Slop), -3f); mass = soft; give = relax; }
                float j = -c.MassN * mass * (Vec3.Dot(Relative(c), c.N) + b) - give * c.Jn, total = MathF.Max(0, c.Jn + j);
                j = total - c.Jn; c.Jn = total;
                Push(ref c, c.N * j);

                Vec3 v = Relative(c);
                float x = c.J1 - c.MassT1 * Vec3.Dot(v, c.T1), y = c.J2 - c.MassT2 * Vec3.Dot(v, c.T2), l = MathF.Sqrt(x * x + y * y), top = c.Friction * c.Jn;
                if (l > top) { float k = l > 1e-9f ? top / l : 0; x *= k; y *= k; }
                Vec3 f = c.T1 * (x - c.J1) + c.T2 * (y - c.J2);
                c.J1 = x; c.J2 = y;
                Push(ref c, f);
            }
        }

        private void Settle(Body b)
        {
            ref var s = ref _shapes[b.Shape];
            // Peça rápida não pula parede fina: para no que houver no caminho do centro.
            float go = b.Move.Length, thin = MathF.Min(s.H.X, MathF.Min(s.H.Y, s.H.Z));
            if (go > thin)
            {
                Vec3 dir = b.Move * (1 / go);
                if (Raycast(b.Start, dir, go + thin, LooseMask & ~(G.Player | G.Rival | G.Loose), out var hit, false, new BodyId(s.Body)) && Vec3.Dot(hit.Normal, dir) < 0) b.Move = dir * MathF.Max(0, MathF.Min(go, hit.Dist - thin));
            }
            b.Pos = b.Start + b.Move;
            Vec3 w = b.Turn * 0.5f;
            float x = b.Qx + w.X * b.Qw + w.Y * b.Qz - w.Z * b.Qy, y = b.Qy + w.Y * b.Qw + w.Z * b.Qx - w.X * b.Qz, z = b.Qz + w.Z * b.Qw + w.X * b.Qy - w.Y * b.Qx, q = b.Qw - w.X * b.Qx - w.Y * b.Qy - w.Z * b.Qz;
            float l = 1 / MathF.Sqrt(x * x + y * y + z * z + q * q);
            b.Qx = x * l; b.Qy = y * l; b.Qz = z * l; b.Qw = q * l;
            s.C = b.Pos; s.Turn(b.Qx, b.Qy, b.Qz, b.Qw);
            // Teto de velocidade: explosão em cima de caixa leve.
            if (b.V.LengthSq > 900) b.V *= 30 / b.V.Length;
            if (b.W.LengthSq > 900) b.W *= 30 / b.W.Length;
            Moved(b.Shape);
        }

        /// <summary>Grupo de peças encostadas dorme junto, quando todas pararam.</summary>
        private void Rest(float dt)
        {
            for (int i = 0; i < _awake.Count; i++)
            {
                var b = _awake[i];
                b.Slot = i; b.Island = i;
                bool still = b.V.LengthSq < SleepLinear * SleepLinear && b.W.LengthSq < SleepAngular * SleepAngular;
                b.Quiet = still ? b.Quiet + dt : 0;
            }
            for (int i = 0; i < _contactCount; i++)
            {
                ref var c = ref _contacts[i];
                if (c.B == null) continue;
                int a = Island(c.A.Slot), b = Island(c.B.Slot);
                if (a != b) _awake[Math.Max(a, b)].Island = Math.Min(a, b);
            }
            for (int i = 0; i < _awake.Count; i++) { int r = Island(i); if (r != i) _awake[r].Quiet = MathF.Min(_awake[r].Quiet, _awake[i].Quiet); }
            for (int i = 0; i < _awake.Count; i++)
            {
                var b = _awake[i];
                if (_awake[Island(i)].Quiet < SleepAfter) continue;
                b.Asleep = true; b.V = b.W = Vec3.Zero;
            }
        }
        private int Island(int i) { while (_awake[i].Island != i) i = _awake[i].Island; return i; }

        // ------------------------------------------------------------ contatos

        private void Collide(float dt)
        {
            _contactCount = 0;
            for (int i = 0; i < _awake.Count; i++)
            {
                var a = _awake[i];
                _shapes[a.Shape].Bounds(out Vec3 min, out Vec3 max);
                float m = Margin + a.V.Length * dt; var e = new Vec3(m, m, m);
                Gather(min - e, max + e, LooseMask);
                int n = _foundCount;
                if (_near.Length < n) _near = new int[_found.Length];
                Array.Copy(_found, _near, n);
                for (int k = 0; k < n; k++)
                {
                    int o = _near[k];
                    if (o == a.Shape) continue;
                    ref var s = ref _shapes[o];
                    Body b = null; Shape me = _shapes[a.Shape];
                    if (s.Dynamic)
                    {
                        b = _bodies[s.Body];
                        // Cada par entra uma vez, na volta do menor; quem dormia acorda e faz a sua.
                        if (!b.Asleep && a.Shape > o) continue;
                    }
                    Vec3 n1; int count; float reach = MathF.Min(0.1f, m);
                    if (s.Kind == ShapeKind.Capsule)
                    {
                        float d = _shapes[a.Shape].Distance(s.C, s.H.Y, out n1, out Vec3 seg) - s.H.X;
                        if (d > reach) continue;
                        count = 1; _points[0] = seg - n1 * (s.H.X + d); _gaps[0] = d;
                    }
                    else
                    {
                        var it = AsBox(s, 0.8f); if (me.Round) me = Rolling(me, it); if (it.Round) it = Rolling(it, me);
                        count = BoxBox(me, it, reach, _points);
                        if (count == 0) continue;
                        n1 = _normal;
                    }
                    if (b != null && b.Asleep)
                    {
                        // Quem só passa rente não acorda a pilha.
                        bool touch = false; for (int q = 0; q < count; q++) touch |= _gaps[q] < Margin;
                        if (!touch) continue;
                        Wake(b);
                        if (a.Shape > o) continue;
                    }
                    for (int q = 0; q < count; q++) Meet(a, b, s.Body, n1, _points[q], _gaps[q], b != null);
                }
            }
        }

        private void Meet(Body a, Body b, int other, in Vec3 n, in Vec3 at, float gap, bool both)
        {
            if (_contactCount == _contacts.Length) Array.Resize(ref _contacts, _contacts.Length * 2);
            ref var c = ref _contacts[_contactCount++];
            c = default;
            c.A = a; c.B = b; c.N = n; c.Gap = gap; c.At = at; c.Key = unchecked(_shapes[a.Shape].Body * 7919 + other);
            c.T1 = MathF.Abs(n.Y) < 0.7f ? Vec3.Cross(n, Vec3.Up).Normalized : Vec3.Cross(n, new Vec3(1, 0, 0)).Normalized; c.T2 = Vec3.Cross(n, c.T1);
            c.Ra = at - a.Pos; if (b != null) c.Rb = at - b.Pos;
            c.MassN = Weight(c, c.N); c.MassT1 = Weight(c, c.T1); c.MassT2 = Weight(c, c.T2);
            c.Friction = both ? 0.75f : 0.62f; c.Bounce = both ? 0.12f : 0.06f;
            c.Hit = Vec3.Dot(Relative(c), n);
            // Impulsos do passo anterior no mesmo lugar: pilha parada não treme.
            for (int i = 0; i < _lastCount; i++)
            {
                ref var l = ref _last[i];
                if (l.Key != c.Key || (l.At - at).LengthSq > 9e-4f) continue;
                c.Jn = l.Jn; c.J1 = l.J1; c.J2 = l.J2; l.Key = 0; break;
            }
        }
        private float Weight(in Contact c, in Vec3 d)
        {
            Vec3 a = Vec3.Cross(c.Ra, d); float k = c.A.InvM + Vec3.Dot(a, Spin(c.A, a));
            if (c.B != null) { Vec3 b = Vec3.Cross(c.Rb, d); k += c.B.InvM + Vec3.Dot(b, Spin(c.B, b)); }
            return 1 / k;
        }
        private void Remember()
        {
            if (_last.Length < _contactCount) _last = new Memory[_contacts.Length];
            _lastCount = 0;
            for (int i = 0; i < _contactCount; i++) { ref var c = ref _contacts[i]; if (c.Jn > 0) _last[_lastCount++] = new Memory { Key = c.Key, At = c.At, Jn = c.Jn, J1 = c.J1, J2 = c.J2 }; }
        }

        /// <summary>
        /// Roda em pé encostando em outra peça: como ela é redonda, vale girá-la em volta do próprio eixo até uma aresta fina apontar para o contato. Deitada, continua caixa.
        /// </summary>
        private static Shape Rolling(Shape s, in Shape other)
        {
            Vec3 l = other.ToLocal(s.C - other.C), to = other.C + other.ToWorld(new Vec3(Mathx.Clamp(l.X, -other.H.X, other.H.X), Mathx.Clamp(l.Y, -other.H.Y, other.H.Y), Mathx.Clamp(l.Z, -other.H.Z, other.H.Z))) - s.C;
            to -= s.Az * Vec3.Dot(to, s.Az);
            float n = to.Length;
            if (n < s.H.Y * 0.5f) return s;
            s.Ay = to * (-1 / n); s.Ax = Vec3.Cross(s.Ay, s.Az); s.H.X = MathF.Min(s.H.X, 0.03f); s.Upright = false;
            return s;
        }

        /// <summary>Cilindro fixo vira a caixa dele, encolhida nos lados para o meio-termo entre a inscrita e a circunscrita.</summary>
        private static Shape AsBox(Shape s, float side)
        {
            if (s.Kind == ShapeKind.Cylinder) { s.H.X *= side; s.H.Z *= side; s.Kind = ShapeKind.Box; }
            return s;
        }

        // ------------------------------------------------------------ caixa contra caixa

        private Vec3 _normal;
        private readonly Vec3[] _polyA = new Vec3[16], _polyB = new Vec3[16];

        /// <summary>Eixos separadores e recorte de faces. Sem points, só diz se há sobreposição. Normal em _normal, de a para b; folgas em _gaps.</summary>
        private int BoxBox(in Shape a, in Shape b, float margin, Vec3[] points)
        {
            Vec3 d = b.C - a.C, ta = a.ToLocal(d), tb = b.ToLocal(d);
            float xx = Vec3.Dot(a.Ax, b.Ax), xy = Vec3.Dot(a.Ax, b.Ay), xz = Vec3.Dot(a.Ax, b.Az), yx = Vec3.Dot(a.Ay, b.Ax), yy = Vec3.Dot(a.Ay, b.Ay), yz = Vec3.Dot(a.Ay, b.Az), zx = Vec3.Dot(a.Az, b.Ax), zy = Vec3.Dot(a.Az, b.Ay), zz = Vec3.Dot(a.Az, b.Az);
            float best = float.NegativeInfinity; int axis = -1;
            if (!Side(MathF.Abs(ta.X) - a.H.X - MathF.Abs(xx) * b.H.X - MathF.Abs(xy) * b.H.Y - MathF.Abs(xz) * b.H.Z, 0, margin, 0, ref best, ref axis)) return 0;
            if (!Side(MathF.Abs(ta.Y) - a.H.Y - MathF.Abs(yx) * b.H.X - MathF.Abs(yy) * b.H.Y - MathF.Abs(yz) * b.H.Z, 1, margin, 0, ref best, ref axis)) return 0;
            if (!Side(MathF.Abs(ta.Z) - a.H.Z - MathF.Abs(zx) * b.H.X - MathF.Abs(zy) * b.H.Y - MathF.Abs(zz) * b.H.Z, 2, margin, 0, ref best, ref axis)) return 0;
            const float prefer = 1e-3f;
            if (!Side(MathF.Abs(tb.X) - b.H.X - MathF.Abs(xx) * a.H.X - MathF.Abs(yx) * a.H.Y - MathF.Abs(zx) * a.H.Z, 3, margin, prefer, ref best, ref axis)) return 0;
            if (!Side(MathF.Abs(tb.Y) - b.H.Y - MathF.Abs(xy) * a.H.X - MathF.Abs(yy) * a.H.Y - MathF.Abs(zy) * a.H.Z, 4, margin, prefer, ref best, ref axis)) return 0;
            if (!Side(MathF.Abs(tb.Z) - b.H.Z - MathF.Abs(xz) * a.H.X - MathF.Abs(yz) * a.H.Y - MathF.Abs(zz) * a.H.Z, 5, margin, prefer, ref best, ref axis)) return 0;
            Vec3 en = default; int ea = 0, eb = 0; bool edge = false;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
            {
                Vec3 u = Axis(a, i), v = Axis(b, j), n = Vec3.Cross(u, v); float l = n.Length;
                if (l < 0.05f) continue;
                n *= 1 / l;
                float c = Vec3.Dot(d, n); if (c < 0) { n = -n; c = -c; }
                float gap = c - Reach(a, n) - Reach(b, n);
                if (gap > margin) return 0;
                if (gap > best + 2e-3f + 0.05f * MathF.Abs(best)) { best = gap; edge = true; en = n; ea = i; eb = j; }
            }
            if (points == null) return 1;
            if (edge)
            {
                _normal = en;
                Vec3 pa = a.C + Corner(a, en, ea), pb = b.C + Corner(b, -en, eb), u = Axis(a, ea), v = Axis(b, eb), r = pa - pb;
                float uv = Vec3.Dot(u, v), k = 1 - uv * uv, s = (uv * Vec3.Dot(v, r) - Vec3.Dot(u, r)) / k, t = uv * s + Vec3.Dot(v, r);
                points[0] = (pa + u * s + pb + v * t) * 0.5f; _gaps[0] = best;
                return 1;
            }
            return axis < 3 ? Clip(a, b, axis, d, margin, points, false) : Clip(b, a, axis - 3, -d, margin, points, true);
        }
        private static bool Side(float gap, int id, float margin, float bias, ref float best, ref int axis)
        {
            if (gap > margin) return false;
            if (gap > best + bias) { best = gap; axis = id; }
            return true;
        }
        private static Vec3 Axis(in Shape s, int i) => i == 0 ? s.Ax : i == 1 ? s.Ay : s.Az;
        private static float Half(in Shape s, int i) => i == 0 ? s.H.X : i == 1 ? s.H.Y : s.H.Z;
        private static float Reach(in Shape s, in Vec3 n) => MathF.Abs(Vec3.Dot(s.Ax, n)) * s.H.X + MathF.Abs(Vec3.Dot(s.Ay, n)) * s.H.Y + MathF.Abs(Vec3.Dot(s.Az, n)) * s.H.Z;
        /// <summary>Meio da aresta paralela ao eixo along mais avançada na direção n.</summary>
        private static Vec3 Corner(in Shape s, in Vec3 n, int along)
        {
            Vec3 p = default;
            for (int i = 0; i < 3; i++) if (i != along) { Vec3 u = Axis(s, i); p += u * (Vec3.Dot(u, n) >= 0 ? Half(s, i) : -Half(s, i)); }
            return p;
        }

        /// <summary>Recorta a face de o voltada para r contra os lados da face de referência de r.</summary>
        private int Clip(in Shape r, in Shape o, int axis, in Vec3 d, float margin, Vec3[] points, bool flip)
        {
            Vec3 n = Axis(r, axis); if (Vec3.Dot(n, d) < 0) n = -n;
            int face = 0; float low = float.MaxValue; bool neg = false;
            for (int i = 0; i < 3; i++) { float k = Vec3.Dot(Axis(o, i), n); if (-MathF.Abs(k) < low) { low = -MathF.Abs(k); face = i; neg = k > 0; } }
            int p = (face + 1) % 3, q = (face + 2) % 3;
            Vec3 c = o.C + Axis(o, face) * (neg ? -Half(o, face) : Half(o, face)), u = Axis(o, p) * Half(o, p), v = Axis(o, q) * Half(o, q);
            Vec3[] from = _polyA, to = _polyB; int count = 4;
            from[0] = c + u + v; from[1] = c - u + v; from[2] = c - u - v; from[3] = c + u - v;
            for (int s = 0; s < 4 && count > 0; s++)
            {
                int side = (axis + 1 + (s >> 1)) % 3; Vec3 m = Axis(r, side) * ((s & 1) == 0 ? 1 : -1);
                float edge = Vec3.Dot(m, r.C) + Half(r, side); int made = 0;
                Vec3 last = from[count - 1]; float dl = Vec3.Dot(m, last) - edge;
                for (int i = 0; i < count; i++)
                {
                    Vec3 now = from[i]; float dn = Vec3.Dot(m, now) - edge;
                    if ((dl <= 0) != (dn <= 0)) to[made++] = last + (now - last) * (dl / (dl - dn));
                    if (dn <= 0) to[made++] = now;
                    last = now; dl = dn;
                }
                var swap = from; from = to; to = swap; count = made;
            }
            float top = Vec3.Dot(n, r.C) + Half(r, axis); int found = 0;
            for (int i = 0; i < count; i++)
            {
                float gap = Vec3.Dot(n, from[i]) - top;
                if (gap > margin) continue;
                points[found] = from[i] - n * (gap * 0.5f); _gaps[found++] = gap;
            }
            _normal = flip ? -n : n;
            return found;
        }
    }
}
