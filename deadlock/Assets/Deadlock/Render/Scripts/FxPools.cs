using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Render
{
    /// <summary>Lote instanciado com matriz e dois vetores por item. Nada aloca depois de criado.</summary>
    internal sealed class Batch
    {
        public const int Max = 480;
        private readonly Mesh mesh; private readonly Matrix4x4[] m = new Matrix4x4[Max]; private readonly Vector4[] a = new Vector4[Max], b = new Vector4[Max], c, d;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly int idA, idB, idC, idD; private RenderParams rp;
        public int Count { get; private set; }

        public Batch(Mesh mesh, Material mat, string propA, string propB, string propC = null, string propD = null)
        {
            this.mesh = mesh; idA = Shader.PropertyToID(propA); idB = propB == null ? 0 : Shader.PropertyToID(propB); idC = propC == null ? 0 : Shader.PropertyToID(propC); c = propC == null ? null : new Vector4[Max]; idD = propD == null ? 0 : Shader.PropertyToID(propD); d = propD == null ? null : new Vector4[Max];
            rp = new RenderParams(mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 4000), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, matProps = block, lightProbeUsage = LightProbeUsage.Off };
        }

        public int Layer { set => rp.layer = value; }
        public ShadowCastingMode Shadows { set => rp.shadowCastingMode = value; }
        public void Begin() => Count = 0;
        public void Add(in Matrix4x4 at, in Vector4 va, in Vector4 vb = default, in Vector4 vc = default, in Vector4 vd = default)
        {
            if (Count >= Max) return;
            m[Count] = at; a[Count] = va; b[Count] = vb; if (c != null) c[Count] = vc; if (d != null) d[Count] = vd; Count++;
        }
        public void Draw()
        {
            if (Count == 0) return;
            block.SetVectorArray(idA, a); if (idB != 0) block.SetVectorArray(idB, b); if (c != null) block.SetVectorArray(idC, c); if (d != null) block.SetVectorArray(idD, d);
            Graphics.RenderMeshInstanced(rp, mesh, 0, m, Count);
        }
    }

    /// <summary>Faíscas e brasas: riscos de luz com gravidade, arrasto e um quique no piso.</summary>
    internal sealed class SparkPool
    {
        private struct S { public Vector3 P, V; public float T, Life, W, Heat, G, Drag, Floor; }
        private readonly S[] s = new S[Batch.Max]; private int next, live;
        private static readonly Vector4 Whole = new Vector4(1, 1, 0, 0);

        public void Emit(Vector3 p, Vector3 v, float life, float width, float heat, float gravity = 11, float drag = 1.6f, float floor = float.NegativeInfinity)
        {
            s[next] = new S { P = p, V = v, T = life, Life = life, W = width, Heat = heat, G = gravity, Drag = drag, Floor = floor };
            next = (next + 1) % s.Length; live = Mathf.Min(live + 1, s.Length);
        }
        public void Clear() { for (int i = 0; i < s.Length; i++) s[i].T = 0; live = 0; }

        public void Tick(float dt, Vector3 eye, Batch to)
        {
            if (live == 0) return; int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                ref var a = ref s[i]; if (a.T <= 0) continue;
                a.T -= dt; if (a.T <= 0) continue; n++;
                a.V *= Mathf.Exp(-a.Drag * dt); a.V.y -= a.G * dt; a.P += a.V * dt;
                if (a.P.y < a.Floor && a.V.y < 0) { a.P.y = a.Floor; a.V.y *= -0.35f; a.V.x *= 0.6f; a.V.z *= 0.6f; }
                float k = a.T / a.Life, len = a.W * 2 + a.V.magnitude * 0.022f;
                float d = Vector3.Distance(eye, a.P), w = Mathf.Max(a.W * 1.5f, d * 0.0014f); // nunca mais fina que um pixel
                to.Add(Streak(a.P - a.V.normalized * len * 0.5f, a.V, len, w, eye), Whole, new Vector4(1, 1, 1, a.Heat * 1.6f * Mathf.Pow(k, 0.7f) * Mathf.Min(1, a.W / w * 1.5f)));
            }
            live = n;
        }

        /// <summary>Quadro ao longo de `dir`, virado para a câmera. U corre da cauda para a cabeça.</summary>
        public static Matrix4x4 Streak(Vector3 mid, Vector3 dir, float len, float wide, Vector3 eye)
        {
            var x = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.up; var z = eye - mid; var y = Vector3.Cross(z, x);
            y = y.sqrMagnitude > 1e-8f ? y.normalized : Vector3.up; z = Vector3.Cross(x, y);
            return new Matrix4x4(x * len, y * wide, z, new Vector4(mid.x, mid.y, mid.z, 1));
        }
    }

    /// <summary>Cacos, cápsulas e estilhaços: voam, giram, quicam no piso e encolhem no fim.</summary>
    internal sealed class SolidPool
    {
        private struct S { public Vector3 P, V, Spin, Size; public Quaternion Q; public float T, Floor, Heat, Rest; public Color Dye; }
        private readonly S[] s; private int next, live; private readonly float bounce;
        public SolidPool(int size, float bounce) { s = new S[size]; this.bounce = bounce; }

        public void Emit(Vector3 p, Vector3 v, Vector3 size, Color linear, float life, float floor, float heat = 0)
        {
            s[next] = new S { P = p, V = v, Size = size, Dye = linear, T = life, Floor = floor, Heat = heat, Q = Random.rotationUniform, Spin = Random.insideUnitSphere * 900, Rest = Mathf.Min(size.x, size.y, size.z) * 0.5f };
            next = (next + 1) % s.Length; live = Mathf.Min(live + 1, s.Length);
        }
        public void Clear() { for (int i = 0; i < s.Length; i++) s[i].T = 0; live = 0; }

        /// <param name="ground">Altura do piso sob um ponto. Conferida a cada toque: o que passa da beira ou do peitoril segue caindo.</param>
        public void Tick(float dt, Batch to, System.Func<Vector3, float> ground)
        {
            if (live == 0) return; int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                ref var a = ref s[i]; if (a.T <= 0) continue;
                a.T -= dt; if (a.T <= 0) continue; n++;
                bool still = a.V.sqrMagnitude < 0.02f && a.P.y <= a.Floor + a.Rest + 0.004f;
                if (!still)
                {
                    a.V.y -= 9.8f * dt; a.P += a.V * dt; float sp = a.Spin.magnitude; if (sp > 1) a.Q = Quaternion.AngleAxis(sp * dt, a.Spin / sp) * a.Q;
                    if (a.P.y < a.Floor + a.Rest) { float y = ground(new Vector3(a.P.x, a.Floor, a.P.z)); if (y < a.Floor - 0.02f) a.Floor = y; }
                    if (a.P.y < a.Floor + a.Rest)
                    {
                        a.P.y = a.Floor + a.Rest; a.V = new Vector3(a.V.x * 0.55f, Mathf.Abs(a.V.y) > 0.5f ? Mathf.Abs(a.V.y) * bounce : 0, a.V.z * 0.55f); a.Spin *= 0.45f;
                        if (a.V.y == 0) { a.V = Vector3.zero; a.Q = Lay(a.Q); }
                    }
                }
                a.Heat = Mathf.Max(0, a.Heat - dt * 0.9f);
                to.Add(Matrix4x4.TRS(a.P, a.Q, a.Size * Mathf.Min(1, a.T * 2.5f)), new Vector4(a.Dye.r, a.Dye.g, a.Dye.b, a.Heat));
            }
            live = n;
        }

        // Deita com o eixo mais comprido (Z da cápsula, plano do estilhaço) no piso.
        private static Quaternion Lay(Quaternion q) { var f = q * Vector3.forward; f.y = 0; return f.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, q.eulerAngles.z) : q; }
    }

    /// <summary>Marcas projetadas: furos, riscos, queimados e sangue, com limite por nível.</summary>
    internal sealed class MarkPool
    {
        public struct M { public Matrix4x4 At; public Vector3 P, N; public Vector4 Cell, Edge; public float Slant; public Color Dye; public float Size, Opacity, Heat, Cool, Grow, Born, Dying; public bool On, Large, Blood; public int Seq; public Quaternion Q; public float Depth; /// <summary>Objeto que carrega a marca, e o lugar dela nele.</summary>
            public Transform Host; public Vector3 HostP; public Quaternion HostQ; public bool Hosted; }
        private readonly M[] s = new M[Batch.Max]; private int seq;
        public int Count { get; private set; }
        public int Limit = 128;

        public void Clear() { for (int i = 0; i < s.Length; i++) s[i].On = false; Count = 0; }

        /// <summary>`eye` e `look` dizem o que está à vista: no limite sai a mais antiga fora da visão e, se todas estiverem à vista, a mais antiga some aos poucos.</summary>
        public void Add(in M mark, Vector3 eye, Vector3 look, float cosHalf)
        {
            if (Count >= Limit) Evict(eye, look, cosHalf);
            int slot = -1; for (int i = 0; i < s.Length; i++) if (!s[i].On) { slot = i; break; }
            if (slot < 0) { slot = Oldest(false, eye, look, cosHalf); Count--; }
            s[slot] = mark; ref var m = ref s[slot]; m.On = true; m.Dying = 0; m.Seq = ++seq; m.Born = Time.time; Count++;
        }

        private void Evict(Vector3 eye, Vector3 look, float cosHalf)
        {
            int i = Oldest(true, eye, look, cosHalf);
            if (i >= 0) { s[i].On = false; Count--; return; }
            i = Oldest(false, eye, look, cosHalf); if (i >= 0) { s[i].Dying = 0.5f; Count--; }
        }

        private int Oldest(bool hidden, Vector3 eye, Vector3 look, float cosHalf)
        {
            int best = -1;
            for (int i = 0; i < s.Length; i++)
            {
                if (!s[i].On || s[i].Dying > 0 || (best >= 0 && s[i].Seq > s[best].Seq)) continue;
                if (hidden) { var d = s[i].P - eye; float l = d.magnitude; if (l < 1 || Vector3.Dot(d, look) > l * cosHalf) continue; }
                best = i;
            }
            return best;
        }

        public void Trim(Vector3 eye, Vector3 look, float cosHalf) { while (Count > Limit) { int i = Oldest(false, eye, look, cosHalf); if (i < 0) break; s[i].On = false; Count--; } }

        public void Tick(float dt, Batch marks, Batch blood)
        {
            if (Count == 0) return;
            for (int i = 0; i < s.Length; i++)
            {
                ref var m = ref s[i]; if (!m.On) continue; float o = m.Opacity;
                if (m.Dying > 0) { m.Dying -= dt; if (m.Dying <= 0) { m.On = false; continue; } o *= m.Dying * 2; }
                if (m.Hosted)
                {
                    // Some junto com o objeto quebrado; quem já estava saindo não conta mais no total.
                    if (m.Host == null || !m.Host.gameObject.activeInHierarchy) { m.On = false; if (m.Dying <= 0) Count--; continue; }
                    m.P = m.Host.TransformPoint(m.HostP); m.Q = m.Host.rotation * m.HostQ; m.At = Matrix4x4.TRS(m.P, m.Q, new Vector3(m.Size, m.Size, m.Depth));
                }
                if (m.Heat > 0) m.Heat = Mathf.Max(0, m.Heat - dt / Mathf.Max(m.Cool, 0.01f));
                if (m.Grow > 0)
                {
                    float k = Mathf.Clamp01((Time.time - m.Born) / m.Grow); k = 1 - (1 - k) * (1 - k); float z = m.Size * (0.15f + 0.85f * k);
                    m.At = Matrix4x4.TRS(m.P, m.Q, new Vector3(z, z, m.Depth)); if (k >= 1) m.Grow = 0;
                }
                (m.Blood ? blood : marks).Add(m.At, m.Cell, new Vector4(o, m.Heat * m.Heat, m.Large ? 1 : 0, m.Slant), new Vector4(m.Dye.r, m.Dye.g, m.Dye.b, 1), m.Edge);
            }
        }
    }
}
