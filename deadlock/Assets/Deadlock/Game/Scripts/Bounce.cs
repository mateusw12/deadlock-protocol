using System.Threading.Tasks;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>
    /// Luz indireta da fase, calculada no carregamento: quanto do céu chega a cada ponto e o que lâmpadas e sol rebatem nas superfícies.
    /// Grade de células sólidas ou abertas; a claridade varre a grade em 32 direções, uma volta por rebatida. Os shaders leem em DLAmbient (DeadlockCommon.hlsl).
    /// </summary>
    internal sealed class Bounce
    {
        private const int Rays = 32, Turns = 3, Groups = 8, MaxCells = 600000;
        /// <summary>Canais que viajam: lâmpadas RGB, céu, sol RGB.</summary>
        private const int C = 7;
        private readonly float _cell; private readonly int _nx, _ny, _nz; private readonly Vector3 _min;
        private readonly bool[] _solid; private readonly Color[] _skin; private readonly float[] _mean, _flow; private readonly float[] _lamp, _lampTo, _sun;
        private readonly LevelDef _level; private readonly Vector3 _toSun; private Task _work; private Texture3D[] _maps;
        private static readonly int[] Ids = { Shader.PropertyToID("_DL_GiLamp"), Shader.PropertyToID("_DL_GiSky"), Shader.PropertyToID("_DL_GiSun"), Shader.PropertyToID("_DL_GiFlow") };
        private static readonly int MinId = Shader.PropertyToID("_DL_GiMin"), ScaleId = Shader.PropertyToID("_DL_GiScale"), FloorId = Shader.PropertyToID("_DL_GiFloor");

        /// <summary>Começa a conta em segundo plano; Finish espera e entrega aos shaders.</summary>
        public Bounce(LevelDef level, Bounds area)
        {
            _level = level; float top = area.min.y; foreach (var s in level.Solids) if (s.Visible) top = Mathf.Max(top, s.P.Y + s.S.Y / 2); top = Mathf.Min(top + 1, area.min.y + 40);
            var size = new Vector3(area.size.x + 2, top - area.min.y + 1, area.size.z + 2); _cell = Mathf.Max(0.5f, Mathf.Pow(size.x * size.y * size.z / MaxCells, 1 / 3f)); _min = new Vector3(area.min.x - 1, area.min.y - 0.5f, area.min.z - 1);
            _nx = Mathf.CeilToInt(size.x / _cell); _ny = Mathf.CeilToInt(size.y / _cell); _nz = Mathf.CeilToInt(size.z / _cell); int n = _nx * _ny * _nz;
            _solid = new bool[n]; _skin = new Color[n]; _mean = new float[n * C]; _flow = new float[n * 6]; _lamp = new float[n * 3]; _lampTo = new float[n * 3]; _sun = new float[n];
            _toSun = level.Env.HasSun ? -Map.P(level.Env.SunDir).normalized : Vector3.zero; _work = Task.Run(Solve);
        }

        private int At(int x, int y, int z) => x + _nx * (y + _ny * z);
        private Vector3 Center(int x, int y, int z) => _min + new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * _cell;

        private void Solve()
        {
            Fill(); Parallel.For(0, _nz, Direct); if (_toSun.y > 0.02f) Sweep(-_toSun, 0, true);
            // Uma tarefa por grupo de direções, com a soma própria. Dividir cada fatia entre os núcleos dava milhares de esperas, e com a máquina ocupada cada uma parava a conta.
            var nexts = new float[Groups][]; var flows = new float[Groups][]; for (int g = 0; g < Groups; g++) { nexts[g] = new float[_mean.Length]; flows[g] = new float[_flow.Length]; }
            for (int t = 0; t < Turns; t++)
            {
                Parallel.For(0, Groups, g =>
                {
                    System.Array.Clear(nexts[g], 0, nexts[g].Length); System.Array.Clear(flows[g], 0, flows[g].Length);
                    for (int i = g; i < Rays; i += Groups) { float y = 1 - (i + 0.5f) * 2 / Rays, r = Mathf.Sqrt(1 - y * y), a = i * 2.3999632f + 0.3f; Sweep(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 1f / Rays, false, nexts[g], flows[g]); }
                });
                Sum(nexts, _mean); Sum(flows, _flow);
            }
        }

        private static void Sum(float[][] parts, float[] into) => Parallel.For(0, Groups, k =>
        {
            for (int i = (int)((long)into.Length * k / Groups), end = (int)((long)into.Length * (k + 1) / Groups); i < end; i++) { float v = 0; for (int g = 0; g < Groups; g++) v += parts[g][i]; into[i] = v; }
        });

        // ---------------------------------------------------------------- cena

        /// <summary>Marca as células de cada peça opaca que colide. Peça mais fina que a célula ocupa uma só.</summary>
        private void Fill()
        {
            foreach (var s in _level.Solids)
            {
                if (!s.Visible || s.Collider != SolidCollider.World) continue; var def = Core.Materials.Get(s.Mat); if ((def.Transparent ?? 0) > 0 || (def.Emissive ?? 0) > 0 || Mathf.Max(s.S.X, s.S.Y, s.S.Z) < _cell * 1.2f) continue;
                var skin = Skin(s, def); Vector3 at = (Map.P(s.P) - _min) / _cell, half = new Vector3(s.S.X, s.S.Y, s.S.Z) / 2 / _cell; bool plain = s.Rx == 0 && s.Ry == 0 && s.Rz == 0; var turn = Map.Euler(s.Rx, s.Ry, s.Rz); var back = Quaternion.Inverse(turn);
                var reach = half; if (!plain) { Vector3 X = turn * Vector3.right * half.x, Y = turn * Vector3.up * half.y, Z = turn * Vector3.forward * half.z; for (int k = 0; k < 3; k++) reach[k] = Mathf.Abs(X[k]) + Mathf.Abs(Y[k]) + Mathf.Abs(Z[k]); }
                Span(at.x, reach.x, _nx, out int x0, out int x1); Span(at.y, reach.y, _ny, out int y0, out int y1); Span(at.z, reach.z, _nz, out int z0, out int z1);
                for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    if (!plain) { var d = back * (new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) - at); if (Mathf.Abs(d.x) > Mathf.Max(half.x, 0.5f) || Mathf.Abs(d.y) > Mathf.Max(half.y, 0.5f) || Mathf.Abs(d.z) > Mathf.Max(half.z, 0.5f)) continue; }
                    int i = At(x, y, z); _solid[i] = true; _skin[i] = skin;
                }
            }
        }

        private static void Span(float at, float half, int n, out int a, out int b)
        {
            if (half < 0.5f) { a = b = Mathf.FloorToInt(at); if (a < 0 || a >= n) { a = 0; b = -1; } return; }
            a = Mathf.Max(0, Mathf.CeilToInt(at - half - 0.75f)); b = Mathf.Min(n - 1, Mathf.FloorToInt(at + half - 0.25f));
        }

        /// <summary>Cor média que a superfície devolve, em linear.</summary>
        private static Color Skin(Solid s, MaterialDef def)
        {
            string m = s.Mat; Color c = m.Contains("brick") ? new Color(0.36f, 0.22f, 0.16f) : m.Contains("wood") || m.Contains("crate") ? new Color(0.3f, 0.21f, 0.14f) : m.Contains("snow") || m == "ice" ? new Color(0.75f, 0.78f, 0.84f) : m.Contains("asphalt") ? new Color(0.13f, 0.13f, 0.13f)
                : m.Contains("grass") || m.Contains("dirt") ? new Color(0.18f, 0.17f, 0.1f) : m.Contains("plaster") || m.Contains("tiles") || m.Contains("eil") ? new Color(0.58f, 0.56f, 0.52f) : new Color(0.34f, 0.33f, 0.31f);
            Color dye = Rgb(def.Tint) * Rgb(s.Tint); return new Color(Mathf.Min(0.8f, c.r * dye.r), Mathf.Min(0.8f, c.g * dye.g), Mathf.Min(0.8f, c.b * dye.b));
        }
        private static Color Rgb(int c) { float F(int k) => Mathf.Pow(((c >> k) & 255) / 255f, 2.2f); return new Color(F(16), F(8), F(0)); }

        // ---------------------------------------------------------------- lâmpadas

        /// <summary>Luz direta das lâmpadas nas células de uma fatia: é ela que rebate. A direta mesma quem desenha é o URP.</summary>
        private void Direct(int z)
        {
            foreach (var l in _level.Lights)
            {
                var from = Map.P(l.P); float cz = _min.z + (z + 0.5f) * _cell; if (Mathf.Abs(cz - from.z) >= l.Range) continue; var color = Rgb(l.Color); var aim = l.Spot ? Map.P(l.Dir).normalized : Vector3.zero; float edge = Mathf.Cos(Mathf.Min(85, l.Angle) * Mathf.Deg2Rad), core = Mathf.Cos(Mathf.Min(85, l.Angle) * 0.45f * Mathf.Deg2Rad);
                int x0 = Mathf.Max(0, (int)((from.x - l.Range - _min.x) / _cell)), x1 = Mathf.Min(_nx - 1, (int)((from.x + l.Range - _min.x) / _cell)), y0 = Mathf.Max(0, (int)((from.y - l.Range - _min.y) / _cell)), y1 = Mathf.Min(_ny - 1, (int)((from.y + l.Range - _min.y) / _cell));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    int i = At(x, y, z); if (_solid[i]) continue; var to = from - Center(x, y, z); float d2 = to.sqrMagnitude, r2 = l.Range * l.Range; if (d2 >= r2) continue; float d = Mathf.Sqrt(d2); var dir = to / Mathf.Max(d, 1e-3f);
                    float k = 1 - d2 * d2 / (r2 * r2); k = k * k / Mathf.Max(d2, 0.25f) * l.Intensity / Mathf.PI; if (l.Spot) k *= Mathf.Pow(Mathf.Clamp01((Vector3.Dot(-dir, aim) - edge) / Mathf.Max(core - edge, 1e-3f)), 2);
                    if (k < 0.002f || !Clear(x, y, z, dir, d)) continue; float g = k * (color.r + color.g + color.b) / 3; int a = i * 3;
                    _lamp[a] += k * color.r; _lamp[a + 1] += k * color.g; _lamp[a + 2] += k * color.b; _lampTo[a] += dir.x * g; _lampTo[a + 1] += dir.y * g; _lampTo[a + 2] += dir.z * g;
                }
            }
        }

        /// <summary>Nada sólido até a lâmpada. A última célula não conta: ela costuma estar no forro.</summary>
        private bool Clear(int x, int y, int z, Vector3 dir, float far)
        {
            float fx = x + 0.5f, fy = y + 0.5f, fz = z + 0.5f; int steps = Mathf.FloorToInt((far / _cell - 1) / 0.75f); dir *= 0.75f;
            for (int k = 0; k < steps; k++) { fx += dir.x; fy += dir.y; fz += dir.z; int a = (int)fx, b = (int)fy, c = (int)fz; if (fx < 0 || fy < 0 || fz < 0 || a >= _nx || b >= _ny || c >= _nz) return true; if (_solid[At(a, b, c)]) return false; }
            return true;
        }

        // ---------------------------------------------------------------- varredura

        /// <summary>
        /// Leva a claridade pela grade no sentido `d`, fatia por fatia. Cada célula lê as quatro de trás; se uma é sólida, recebe o que aquela superfície rebate.
        /// `sun`: só mede quanto do sol chega.
        /// </summary>
        private void Sweep(Vector3 d, float weight, bool sun, float[] next = null, float[] flow = null)
        {
            var ad = new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z)); int m = ad.x >= ad.y && ad.x >= ad.z ? 0 : ad.y >= ad.z ? 1 : 2, u = m == 0 ? 1 : 0, v = m == 2 ? 1 : 2; int[] n = { _nx, _ny, _nz }, st = { 1, _nx, _nx * _ny };
            int nu = n[u], nv = n[v], nm = n[m], su = st[u], sv = st[v], sm = st[m], wide = nu + 2, back = d[m] > 0 ? -sm : sm; float ou = Mathf.Clamp(-d[u] / ad[m], -0.999f, 0.999f), ov = Mathf.Clamp(-d[v] / ad[m], -0.999f, 0.999f); int iu = Mathf.FloorToInt(ou), iv = Mathf.FloorToInt(ov); float fu = ou - iu, fv = ov - iv;
            float[] w = { (1 - fu) * (1 - fv), fu * (1 - fv), (1 - fu) * fv, fu * fv }; int[] eu = { iu, iu + 1, iu, iu + 1 }, ev = { iv, iv, iv + 1, iv + 1 };
            // De fora da fase vem o céu, ou o chão distante quando se olha para baixo.
            float sky = sun ? 1 : d.y < 0 ? 1 : 0.25f; float[] prev = new float[wide * (nv + 2) * C], cur = new float[prev.Length]; for (int i = 3; i < prev.Length; i += C) prev[i] = cur[i] = sky; var face = new Vector3(0, 0, 0); face[m] = Mathf.Sign(d[m]); float sunFace = Mathf.Max(0.15f, Vector3.Dot(face, _toSun));
            for (int s = 0; s < nm; s++)
            {
                int at = d[m] > 0 ? s : nm - 1 - s; bool edge = s == 0; var from = prev; var into = cur;
                for (int q = 0; q < nv; q++)
                {
                    for (int p = 0; p < nu; p++)
                    {
                        int cell = at * sm + p * su + q * sv, o = ((q + 1) * wide + p + 1) * C; if (_solid[cell]) { for (int k = 0; k < C; k++) into[o + k] = 0; continue; }
                        float r = 0, g = 0, b = 0, y = 0, sr = 0, sg = 0, sb = 0; bool known = false; float jr = 0, jg = 0, jb = 0, jy = 0, jsr = 0, jsg = 0, jsb = 0;
                        for (int t = 0; t < 4; t++)
                        {
                            int a = p + eu[t], c = q + ev[t]; float k = w[t];
                            if (!edge && a >= 0 && c >= 0 && a < nu && c < nv)
                            {
                                int behind = cell + back + eu[t] * su + ev[t] * sv;
                                if (_solid[behind])
                                {
                                    if (sun) continue;
                                    if (!known)
                                    {
                                        known = true; int i3 = cell * 3, ic = cell * C; float lum = (_lamp[i3] + _lamp[i3 + 1] + _lamp[i3 + 2]) / 3, cos = lum > 1e-5f ? Mathf.Clamp01((_lampTo[i3] * face.x + _lampTo[i3 + 1] * face.y + _lampTo[i3 + 2] * face.z) / lum * 0.8f + 0.2f) : 0, hit = _sun[cell] * sunFace;
                                        jr = _mean[ic] + _lamp[i3] * cos; jg = _mean[ic + 1] + _lamp[i3 + 1] * cos; jb = _mean[ic + 2] + _lamp[i3 + 2] * cos; jy = _mean[ic + 3]; jsr = _mean[ic + 4] + hit; jsg = _mean[ic + 5] + hit; jsb = _mean[ic + 6] + hit;
                                    }
                                    var skin = _skin[behind]; r += k * skin.r * jr; g += k * skin.g * jg; b += k * skin.b * jb; y += k * (skin.r + skin.g + skin.b) / 3 * jy; sr += k * skin.r * jsr; sg += k * skin.g * jsg; sb += k * skin.b * jsb; continue;
                                }
                            }
                            int f = ((c + 1) * wide + a + 1) * C; r += k * from[f]; g += k * from[f + 1]; b += k * from[f + 2]; y += k * from[f + 3]; sr += k * from[f + 4]; sg += k * from[f + 5]; sb += k * from[f + 6];
                        }
                        into[o] = r; into[o + 1] = g; into[o + 2] = b; into[o + 3] = y; into[o + 4] = sr; into[o + 5] = sg; into[o + 6] = sb;
                        if (sun) { _sun[cell] = y; continue; }
                        int j = cell * C; next[j] += r * weight; next[j + 1] += g * weight; next[j + 2] += b * weight; next[j + 3] += y * weight; next[j + 4] += sr * weight; next[j + 5] += sg * weight; next[j + 6] += sb * weight;
                        float glow = (r + g + b) / 3 * weight; int h = cell * 6; y *= weight; flow[h] -= d.x * glow; flow[h + 1] -= d.y * glow; flow[h + 2] -= d.z * glow; flow[h + 3] -= d.x * y; flow[h + 4] -= d.y * y; flow[h + 5] -= d.z * y;
                    }
                }
                (prev, cur) = (cur, prev); if (edge) for (int i = 0; i < cur.Length; i++) cur[i] = i % C == 3 ? sky : 0;
            }
        }

        // ---------------------------------------------------------------- entrega

        public bool Ready => _work.IsCompleted;

        /// <summary>Sobe a grade para a placa. Célula sólida entra com peso quase zero e a média das vizinhas, para a parede não puxar escuro nem vazar.</summary>
        public void Finish()
        {
            _work.Wait(); int n = _solid.Length; var data = new ushort[4][]; for (int k = 0; k < 4; k++) data[k] = new ushort[n * 4];
            Parallel.For(0, _nz, z =>
            {
                var sum = new float[C + 6];
                for (int y = 0; y < _ny; y++) for (int x = 0; x < _nx; x++)
                {
                    int i = At(x, y, z); float w = 1; System.Array.Clear(sum, 0, sum.Length); int seen = 0;
                    void Take(int j) { seen++; for (int k = 0; k < C; k++) sum[k] += _mean[j * C + k]; for (int k = 0; k < 6; k++) sum[C + k] += _flow[j * 6 + k]; }
                    if (!_solid[i]) Take(i);
                    else { w = 0.01f; for (int c = Mathf.Max(0, z - 1); c <= Mathf.Min(_nz - 1, z + 1); c++) for (int b = Mathf.Max(0, y - 1); b <= Mathf.Min(_ny - 1, y + 1); b++) for (int a = Mathf.Max(0, x - 1); a <= Mathf.Min(_nx - 1, x + 1); a++) { int j = At(a, b, c); if (!_solid[j]) Take(j); } }
                    float f = seen > 0 ? w / seen : 0; int o = i * 4; ushort H(float v) => Mathf.FloatToHalf(v * f);
                    data[0][o] = H(sum[0]); data[0][o + 1] = H(sum[1]); data[0][o + 2] = H(sum[2]); data[0][o + 3] = Mathf.FloatToHalf(w);
                    data[1][o] = H(sum[C + 3]); data[1][o + 1] = H(sum[C + 4]); data[1][o + 2] = H(sum[C + 5]); data[1][o + 3] = H(sum[3]);
                    data[2][o] = H(sum[4]); data[2][o + 1] = H(sum[5]); data[2][o + 2] = H(sum[6]); data[3][o] = H(sum[C]); data[3][o + 1] = H(sum[C + 1]); data[3][o + 2] = H(sum[C + 2]);
                }
            });
            _maps = new Texture3D[4];
            for (int k = 0; k < 4; k++)
            {
                var t = _maps[k] = new Texture3D(_nx, _ny, _nz, TextureFormat.RGBAHalf, false) { name = "Luz rebatida " + k, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                t.SetPixelData(data[k], 0); t.Apply(false, true); Shader.SetGlobalTexture(Ids[k], t);
            }
            Shader.SetGlobalVector(MinId, new Vector4(_min.x, _min.y, _min.z, 1)); Shader.SetGlobalVector(ScaleId, new Vector4(1 / (_nx * _cell), 1 / (_ny * _cell), 1 / (_nz * _cell), _cell)); Shader.SetGlobalFloat(FloorId, _level.Env.Indoor);
        }

        public void Free() { Shader.SetGlobalVector(MinId, Vector4.zero); if (_maps == null) return; foreach (var t in _maps) if (t != null) Object.Destroy(t); _maps = null; }
    }
}
