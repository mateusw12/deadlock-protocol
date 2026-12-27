using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// Malha a partir de sólidos do Core, já virada para o Unity. UV0 em metros, contínua entre peças sem rotação;
    /// UV3 é a posição na face e as meias medidas, que o shader Surface usa no desgaste.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> _pos = new List<Vector3>(), _nor = new List<Vector3>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<Vector4> _wear = new List<Vector4>(); private readonly List<int> _idx = new List<int>(); private readonly List<Color32> _dye = new List<Color32>();
        /// <summary>Tinta das próximas peças, na cor do vértice: peças de tintas diferentes cabem na mesma malha. Pede Paint.Shared.</summary>
        public int? Tint;
        public bool Empty => _idx.Count == 0;

        // Por face: normal, eixo U e eixo V locais, no Core.
        private static readonly Vec3[] N = { new Vec3(1, 0, 0), new Vec3(-1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, -1, 0), new Vec3(0, 0, 1), new Vec3(0, 0, -1) },
            U = { new Vec3(0, 0, -1), new Vec3(0, 0, 1), new Vec3(1, 0, 0), new Vec3(1, 0, 0), new Vec3(1, 0, 0), new Vec3(-1, 0, 0) },
            V = { new Vec3(0, 1, 0), new Vec3(0, 1, 0), new Vec3(0, 0, -1), new Vec3(0, 0, 1), new Vec3(0, 1, 0), new Vec3(0, 1, 0) };
        private static readonly float[] Ka = { 0, 1, 1, 0 }, Kb = { 0, 0, 1, 1 };

        /// <summary>Alturas de piso da fase: topo das lajes grandes.</summary>
        public static List<float> Floors(LevelDef level)
        {
            var set = new HashSet<float>();
            foreach (var s in level.Solids) if (s.Shape == SolidShape.Box && s.S.X * s.S.Z > 60 && s.Rx == 0 && s.Rz == 0) set.Add(Mathf.Round((s.P.Y + s.S.Y / 2) * 100) / 100);
            return new List<float>(set);
        }

        public MeshKit Box(float sx, float sy, float sz, float x, float y, float z) { Add(new Solid { P = new Vec3(x, y, z), S = new Vec3(sx, sy, sz) }, 0, null); return this; }

        /// <summary>`top`: só a face de cima, para pintura de piso.</summary>
        /// `pressed`: marca pintada na lateral de um contêiner, que acompanha as costelas dele.
        public void Add(Solid s, int index, List<float> floors, bool top = false, bool pressed = false)
        {
            var turn = Map.Euler(s.Rx, s.Ry, s.Rz); var at = Map.P(s.P); bool plain = s.Rx == 0 && s.Rz == 0, world = plain && s.Ry == 0, grounded = false; float bottom = s.P.Y - s.S.Y / 2;
            if (plain && floors != null) foreach (float f in floors) if (Mathf.Abs(f - bottom) < 0.08f) { grounded = true; break; }
            void Put(float x, float y, float z, float nx, float ny, float nz, float u, float v, float lu, float lv, float hu, float hv, bool side)
            {
                _pos.Add(at + turn * new Vector3(-x, y, z)); _nor.Add(turn * new Vector3(-nx, ny, nz)); _uv.Add(new Vector2(u, v)); if (Tint is int c) _dye.Add(new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255)); _wear.Add(new Vector4(lu, lv, hu, side && grounded ? hv : -hv));
            }
            // O espelho inverte o sentido dos triângulos.
            void Tri(int a, int b, int c) { _idx.Add(a); _idx.Add(c); _idx.Add(b); }

            float sx = s.S.X, sy = s.S.Y, sz = s.S.Z;
            if (s.Shape == SolidShape.Bag)
            {
                // Saco de areia: almofada de quinas gordas, com as pontas costuradas mais finas e um amassado próprio.
                const int Around = 12, Along = 8; int first = _pos.Count; bool alongX = sx >= sz; float half = Mathf.Max(sx, sz) * 0.53f, wide = Mathf.Min(sx, sz) * 0.54f, tall = sy * 0.57f, seed = s.P.X * 7.3f + s.P.Y * 31 + s.P.Z * 5.1f;
                Vector3 At(float t, float a)
                {
                    float c = Mathf.Cos(a), q = Mathf.Sin(a), k = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(t), 5)), 0.4f), dent = 1 + 0.07f * Mathf.Sin(seed + t * 3.1f + a * 2) + 0.03f * Mathf.Sin(seed * 1.7f + t * 9 + a * 3);
                    float w = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.62f) * wide * k * dent, h = Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.62f) * tall * k * dent; return alongX ? new Vector3(t * half, h, -w) : new Vector3(w, h, t * half);
                }
                for (int j = 0; j <= Along; j++) for (int i = 0; i <= Around; i++)
                {
                    float q = -1 + 2f * j / Along, t = q * (1.35f - 0.35f * q * q), a = i % Around * Mathf.PI * 2 / Around, e = Mathf.Clamp(t, -0.97f, 0.97f); var p = At(t, a); var n = Vector3.Cross(At(e, a + 0.12f) - At(e, a - 0.12f), At(e + 0.02f, a) - At(e - 0.02f, a)).normalized;
                    Put(p.x, p.y, p.z, n.x, n.y, n.z, seed + t * half, (float)i / Around * 1.1f, 0, 0, 99, 99, false); if (j < Along && i < Around) { int b = first + j * (Around + 1) + i, d = b + Around + 1; Tri(b, b + 1, d + 1); Tri(b, d + 1, d); }
                }
                return;
            }
            if (s.Shape == SolidShape.Heap)
            {
                // Monte de neve: crista redonda na parede, pé que some no chão, altura e largura que variam ao longo dela e pontas que baixam.
                int nx = Mathf.Clamp(Mathf.CeilToInt(sx / 0.3f), 8, 48), first = _pos.Count; const int Deep = 7; float taper = Mathf.Min(0.9f, sx * 0.35f); var foot = at + turn * new Vector3(0, 0, -sz / 2); var run = turn * Vector3.left;
                Vector3 At(float x, float t)
                {
                    var w = foot + run * x; float wave = Mathf.Sin(w.x * 1.7f + w.z * 1.3f) * 0.6f + Mathf.Sin(w.x * 3.9f - w.z * 4.3f) * 0.4f, end = Mathf.SmoothStep(0, 1, (sx / 2 - Mathf.Abs(x)) / taper), wide = sz * (0.86f + 0.14f * wave) * (0.35f + 0.65f * end);
                    return new Vector3(x, -sy / 2 - 0.02f + (sy + 0.02f) * end * (0.84f + 0.16f * wave) * (0.5f + 0.5f * Mathf.Cos(t * Mathf.PI)), -sz / 2 + t * wide);
                }
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= Deep; j++)
                {
                    float q = 2f * i / nx - 1, x = sx / 2 * q * (1.4f - 0.4f * q * q), t = (float)j / Deep; var p = At(x, t); var n = Vector3.Cross(At(x, t + 0.02f) - At(x, t - 0.02f), At(x + 0.02f, t) - At(x - 0.02f, t)).normalized; var w = at + turn * new Vector3(-p.x, p.y, p.z);
                    Put(p.x, p.y, p.z, n.x, n.y, n.z, -w.x, -w.z + p.y, 0, 0, 99, 99, false); if (i == nx || j == Deep) continue; int a = first + i * (Deep + 1) + j, c = a + Deep + 1; Tri(a, a + 1, c + 1); Tri(a, c + 1, c);
                }
                return;
            }
            if (s.Shape == SolidShape.Box && s.Collider == SolidCollider.None && !top && sy > 0.03f && sy < 0.6f && Mathf.Max(sx, sz) < 45 && s.Mat.StartsWith("snow", StringComparison.Ordinal))
            {
                // Neve assentada: beirada arredondada, com barriga e recorte irregulares, no lugar da placa reta.
                float hx = sx / 2, hz = sz / 2, r0 = Mathf.Min(sy * 0.9f, 0.13f, Mathf.Min(hx, hz) * 0.8f); int nx = Mathf.Clamp(Mathf.CeilToInt(sx / 0.6f), 1, 24), nz = Mathf.Clamp(Mathf.CeilToInt(sz / 0.6f), 1, 24), round = 2 * (nx + nz), first = _pos.Count;
                for (int i = 0; i <= round; i++)
                {
                    int k = i % round; float x, z, ox = 0, oz = 0;
                    if (k < nx) { x = -hx + sx * k / nx; z = hz; } else if (k < nx + nz) { x = hx; z = hz - sz * (k - nx) / nz; } else if (k < 2 * nx + nz) { x = hx - sx * (k - nx - nz) / nx; z = -hz; } else { x = -hx; z = -hz + sz * (k - 2 * nx - nz) / nz; }
                    if (hx - Mathf.Abs(x) < 1e-3f) ox = Mathf.Sign(x); if (hz - Mathf.Abs(z) < 1e-3f) oz = Mathf.Sign(z); if (ox != 0 && oz != 0) { ox *= 0.7f; oz *= 0.7f; }
                    float wx = x + s.P.X, wz = z + s.P.Z, wave = Mathf.Sin(wx * 2.3f + wz * 1.9f) * 0.6f + Mathf.Sin(wx * 5.7f - wz * 4.9f) * 0.4f, belly = wave * r0 * 0.22f, sag = Mathf.Max(0, wave) * Mathf.Min(sy * 0.45f, 0.06f);
                    void Ring(float inset, float y, float up) { float px = x - ox * inset, pz = z - oz * inset, side = Mathf.Sqrt(1 - up * up), len = Mathf.Max(1e-3f, Mathf.Sqrt(ox * ox + oz * oz)); Put(px, y, pz, ox / len * side, up, oz / len * side, wx, -wz + y, 0, 0, 99, 99, false); }
                    Ring(r0 * 0.3f - belly, -sy / 2 - sag, -0.45f); Ring(-belly, -sy / 2 + sy * 0.3f - sag, 0.1f); Ring(r0 * 0.3f - belly * 0.5f, sy / 2 - r0 * 0.28f, 0.72f); Ring(r0, sy / 2, 0.985f);
                    if (i < round) for (int j = 0; j < 3; j++) { int p = first + i * 4 + j; Tri(p, p + 4, p + 5); Tri(p, p + 5, p + 1); }
                }
                int mid = _pos.Count; Put(0, sy / 2, 0, 0, 1, 0, s.P.X, -s.P.Z, 0, 0, 99, 99, false); for (int i = 0; i < round; i++) Tri(mid, first + i * 4 + 3, first + i * 4 + 7);
                return;
            }
            if (s.Shape == SolidShape.Cyl && s.Collider == SolidCollider.None && (s.Rx != 0 || s.Rz != 0) && s.Mat.StartsWith("snow", StringComparison.Ordinal))
            {
                // Lombada de neve: oval e com as pontas caindo, no lugar do rolo de tampa reta.
                const int Around = 10, Along = 8; int first = _pos.Count;
                for (int j = 0; j <= Along; j++) for (int i = 0; i <= Around; i++)
                {
                    float t = -1 + 2f * j / Along, a = i % Around * Mathf.PI * 2 / Around, wave = 1 + 0.12f * Mathf.Sin((s.P.X + s.P.Z) * 3.1f + t * 4 + a * 2), k = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(t), 2.6f))) * wave, x = Mathf.Sin(a) * sx / 2 * k, z = Mathf.Cos(a) * sz / 2 * k, y = t * sy / 2;
                    var n = new Vector3(Mathf.Sin(a) / Mathf.Max(sx, 0.02f), Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), 3) / Mathf.Max(sx, 0.02f), Mathf.Cos(a) / Mathf.Max(sz, 0.02f)).normalized; Put(x, y, z, n.x, n.y, n.z, a / 6.28f * (sx + sz), y, 0, 0, 99, 99, false);
                    if (i < Around && j < Along) { int p = first + j * (Around + 1) + i, q = p + Around + 1; Tri(p, p + 1, q + 1); Tri(p, q + 1, q); }
                }
                return;
            }
            if (s.Shape == SolidShape.Box)
            {
                Vec3 o = world ? s.P : new Vec3(index * 0.37f % 64, 0, index * 0.61f % 64);
                for (int f = 0; f < 6; f++)
                {
                    if (top && f != 2) continue;
                    Vec3 n = N[f], fu = U[f], fv = V[f]; int b = _pos.Count; float wu = Math.Abs(fu.X) * sx + Math.Abs(fu.Z) * sz, wv = n.Y != 0 ? sz : sy;
                    if (n.Y == 0 && wu > 0.05f && (pressed || ((s.Mat == "container" || s.Mat == "factory") && wu > 0.5f)))
                    {
                        // Costela de verdade, no passo da textura: a luz continua vindo do normal dela; aqui entram a paralaxe e o recorte.
                        bool clad = s.Mat == "factory"; float step = clad ? CladStep : RibStep; var edges = clad ? CladAt : RibAt; float mid = Vec3.Dot(o, fu), low = Vec3.Dot(o, fv), half = (Math.Abs(n.X) * sx + Math.Abs(n.Z) * sz) / 2 - (pressed ? 0.009f : 0); var cuts = new List<float> { -wu / 2 };
                        for (int k = Mathf.FloorToInt((mid - wu / 2) / step) * edges.Length; ; k++) { float x = (Mathf.Floor((float)k / edges.Length) + edges[(k % edges.Length + edges.Length) % edges.Length]) * step - mid; if (x > wu / 2 - 0.002f) break; if (x > -wu / 2 + 0.002f) cuts.Add(x); }
                        cuts.Add(wu / 2);
                        for (int k = 0; k < cuts.Count; k++)
                        {
                            float x = cuts[k]; if (clad && (k == 0 || k == cuts.Count - 1)) x += k == 0 ? -0.003f : 0.003f; /* sobrepõe o trecho vizinho: a emenda deixava passar luz */ float back = half - (clad ? Clad(mid + x) * CladDeep : Rib(mid + x) * RibDeep);
                            for (int e = -1; e <= 1; e += 2) Put(n.X * back + fu.X * x, e * wv / 2, n.Z * back + fu.Z * x, n.X, n.Y, n.Z, mid + x, low + e * wv / 2, x, e * wv / 2, wu / 2, wv / 2, true);
                            if (k > 0) { int q = b + k * 2; Tri(q - 2, q, q + 1); Tri(q - 2, q + 1, q - 1); }
                        }
                        continue;
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float ku = Ka[k] - 0.5f, kv = Kb[k] - 0.5f, x = (n.X * 0.5f + fu.X * ku + fv.X * kv) * sx, y = (n.Y * 0.5f + fu.Y * ku + fv.Y * kv) * sy, z = (n.Z * 0.5f + fu.Z * ku + fv.Z * kv) * sz;
                        var p = new Vec3(x + o.X, y + o.Y, z + o.Z);
                        Put(x, y, z, n.X, n.Y, n.Z, Vec3.Dot(p, fu), Vec3.Dot(p, fv), ku * wu, kv * wv, wu / 2, wv / 2, n.Y == 0);
                    }
                    Tri(b, b + 1, b + 2); Tri(b, b + 2, b + 3);
                }
                return;
            }
            float r = sx / 2, h = sy / 2, tip = s.Mat == "ice" && sx < 0.12f && sy > sx && s.Collider == SolidCollider.None ? 0.12f : 1; /* pingente de gelo: afina para baixo */ int N2 = sx < 0.25f ? 8 : sx > 2 ? 32 : 18, start = _pos.Count;
            for (int i = 0; i <= N2; i++)
            {
                float a = i * Mathf.PI * 2 / N2, x = Mathf.Sin(a), z = Mathf.Cos(a), u = (float)i / N2 * Mathf.PI * sx;
                Put(x * r * tip, -h, z * r * tip, x, 0, z, u, -h, 0, -h, 99, h, true); Put(x * r, h, z * r, x, 0, z, u, h, 0, h, 99, h, true);
                if (i < N2) { int p = start + i * 2; Tri(p, p + 2, p + 3); Tri(p, p + 3, p + 1); }
            }
            for (int cap = 0; cap < 2; cap++)
            {
                float up = cap == 0 ? 1 : -1; start = _pos.Count; Put(0, up * h, 0, 0, up, 0, 0, 0, 0, 0, 99, 99, false);
                for (int i = 0; i <= N2; i++)
                {
                    float a = i * Mathf.PI * 2 / N2, x = Mathf.Sin(a), z = Mathf.Cos(a) * up; float w = up < 0 ? r * tip : r; Put(x * w, up * h, z * w, 0, up, 0, x * w, z * w, 0, 0, 99, 99, false);
                    if (i < N2) Tri(start, start + 1 + i, start + 2 + i);
                }
            }
        }

        // Perfil da lateral do contêiner, medido no normal da textura `container_side` (7 costelas em 2,4 m): cortes do passo e quanto a chapa recua.
        private const float RibStep = 2.4f / 7, RibDeep = 0.034f; private static readonly float[] RibAt = { 0.195f, 0.47f, 0.72f, 0.955f };
        // O mesmo para a chapa de fachada `factory_wall`: 7 canaletas estreitas em 4 m.
        private const float CladStep = 4f / 7, CladDeep = 0.03f; private static readonly float[] CladAt = { 0.09f, 0.26f, 0.4f, 0.94f };
        private static float Clad(float u) { float q = Mathf.Repeat(u / CladStep, 1); return q < 0.09f ? (q + 0.06f) / 0.15f : q < 0.26f ? 1 : q < 0.4f ? (0.4f - q) / 0.14f : q < 0.94f ? 0 : (q - 0.94f) / 0.15f; }
        private static float Rib(float u) { float q = Mathf.Repeat(u / RibStep, 1); return q < 0.195f ? 1 - (q + 0.045f) / 0.24f : q < 0.47f ? 0 : q < 0.72f ? (q - 0.47f) / 0.25f : q < 0.955f ? 1 : 1 - (q - 0.955f) / 0.24f; }

        private static float Chance(int seed, int k) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f + k * 78.233f) * 43758.547f, 1);

        /// <summary>
        /// Corpo (`board` negativo) ou ripa de caixote de madeira, no atlas de tools/unity/art/crates.py. `seed` é do caixote: escolhe a madeira e o tom, iguais nas peças dele;
        /// cada face e cada ripa muda de lado, de tom e um pouco de encaixe.
        /// </summary>
        public void Crate(Solid s, int seed, int board, List<float> floors)
        {
            seed &= 1023; int wood = (int)(Chance(seed, 0) * 6.99f), row = Chance(seed, 1) < 0.2f ? 7 : wood; var turn = Map.Euler(s.Rx, s.Ry, s.Rz); var at = Map.P(s.P); bool grounded = false; if (floors != null) foreach (float f in floors) if (Mathf.Abs(f - s.P.Y + s.S.Y / 2) < 0.08f) grounded = true;
            float tone = 0.78f + 0.3f * Chance(seed, 2), warm = 0.05f * (Chance(seed, 3) - 0.5f); float sx = s.S.X, sy = s.S.Y, sz = s.S.Z; int along = sy >= sx && sy >= sz ? 1 : sx >= sz ? 0 : 2;
            if (board >= 0) { tone *= 0.86f + 0.24f * Chance(seed, 20 + board); float out_ = 0.004f * Chance(seed, 40 + board); if (along != 0) sx += out_; if (along != 1) sy += out_ * 0.5f; if (along != 2) sz += out_; }
            Color32 dye = new Color(Mathf.Min(1, tone * (1 + warm)), Mathf.Min(1, tone), Mathf.Min(1, tone * (1 - warm)));
            for (int f = 0; f < 6; f++)
            {
                Vec3 n = N[f], fu = U[f], fv = V[f]; int b = _pos.Count, dice = 60 + (board + 1) * 6 + f; float wu = Math.Abs(fu.X) * sx + Math.Abs(fu.Z) * sz, wv = n.Y != 0 ? sz : sy; bool flipU = Chance(seed, dice) < 0.5f, flipV = Chance(seed, dice + 200) < 0.5f, swap = n.Y != 0 && Chance(seed, 5) < 0.5f;
                for (int k = 0; k < 4; k++)
                {
                    float ku = Ka[k] - 0.5f, kv = Kb[k] - 0.5f, x = (n.X * 0.5f + fu.X * ku + fv.X * kv) * sx, y = (n.Y * 0.5f + fu.Y * ku + fv.Y * kv) * sy, z = (n.Z * 0.5f + fu.Z * ku + fv.Z * kv) * sz, u, v;
                    if (board < 0) { float big = Mathf.Max(wu, wv); u = ku * wu / big; v = kv * wv / big; if (swap) (u, v) = (v, u); u = (wood % 4 + 0.5f + u * (flipU ? -0.98f : 0.98f)) / 4; v = (wood < 4 ? 0.75f : 0.25f) + v * (flipV ? -0.49f : 0.49f); }
                    else
                    {
                        bool lengthU = along == 1 ? false : along == 0 ? fu.X != 0 : fu.Z != 0, end = along == 1 ? n.Y != 0 : along == 0 ? n.X != 0 : n.Z != 0; u = lengthU || end ? ku : kv; v = lengthU || end ? kv : ku; if (end) u *= 0.1f;
                        u = 0.875f + u * (flipU ? -0.245f : 0.245f); v = 0.5f - (row + 0.5f) / 16 + v * (flipV ? -0.056f : 0.056f);
                    }
                    _pos.Add(at + turn * new Vector3(-x, y, z)); _nor.Add(turn * new Vector3(-n.X, n.Y, n.Z)); _uv.Add(new Vector2(u, v)); _dye.Add(dye); _wear.Add(new Vector4(ku * wu, kv * wv, wu / 2, n.Y == 0 && grounded ? wv / 2 : -wv / 2));
                }
                _idx.Add(b); _idx.Add(b + 2); _idx.Add(b + 1); _idx.Add(b); _idx.Add(b + 3); _idx.Add(b + 2);
            }
        }

        /// <summary>Poste de luz: chapa de base com parafusos, luva com tampa de inspeção, cinta de solda e fuste que afina.</summary>
        public void Pole(Solid s, int seed)
        {
            var at = Map.P(new Vec3(s.P.X, s.P.Y - s.S.Y / 2, s.P.Z)); float r = s.S.X / 2, h = s.S.Y; var turn = Quaternion.Euler(0, (int)(Chance(seed & 1023, 0) * 4) * 90, 0); int t = Tint ?? 0xffffff, first = _pos.Count;
            var cut = new[] { new Vector2(r * 1.3f, 0), new Vector2(r * 1.3f, 1.15f), new Vector2(r * 1.02f, 1.22f), new Vector2(r * 0.9f, h * 0.55f), new Vector2(r * 0.98f, h * 0.55f + 0.01f), new Vector2(r * 0.98f, h * 0.55f + 0.09f), new Vector2(r * 0.84f, h * 0.55f + 0.1f), new Vector2(r * 0.66f, h) };
            Lathe(at, turn, cut, 16, t); for (int i = first; i < _pos.Count; i++) { float y = _pos[i].y - at.y; _uv[i] = new Vector2(_uv[i].x / 0.3f * Mathf.PI * s.S.X, y); _wear[i] = new Vector4(0, y - h / 2, 99, h / 2); }
            for (int i = 0; i < 4; i++) { var q = turn * Quaternion.Euler(0, i * 90 + 45, 0); Lathe(at + q * new Vector3(0, 0.02f, 0.205f), Quaternion.identity, new[] { new Vector2(0.021f, 0), new Vector2(0.021f, 0.018f), new Vector2(0.011f, 0.018f), new Vector2(0.011f, 0.045f), new Vector2(0, 0.045f) }, 6, 0x6a625a); }
            var spin = turn.eulerAngles.y * Mathf.Deg2Rad; void Plate(float x, float y, float z, float sx, float sy, float sz) { var p = turn * new Vector3(x, y, z) + at; Add(new Solid { P = new Vec3(-p.x, p.y, p.z), S = new Vec3(sx, sy, sz), Ry = -spin, Mat = s.Mat }, seed, null); }
            Plate(0, 0.012f, 0, 0.38f, 0.024f, 0.38f); Plate(0, 0.62f, r * 1.3f - 0.012f, 0.1f, 0.26f, 0.036f); Plate(0.03f, 0.62f, r * 1.3f + 0.008f, 0.014f, 0.03f, 0.008f);
        }

        /// <summary>Peça torneada em volta do Y: pares raio e altura, de baixo para cima. Quina de mais de uns 50 graus fica viva. `at` e `turn` na Unity; `dye` pinta cada trecho.</summary>
        public void Lathe(Vector3 at, Quaternion turn, Vector2[] cut, int sides, params int[] dye)
        {
            Vector2 Out(int k) { var d = (cut[k + 1] - cut[k]).normalized; return new Vector2(d.y, -d.x); }
            for (int k = 0; k + 1 < cut.Length; k++)
            {
                var n = Out(k); var below = k > 0 && Vector2.Dot(n, Out(k - 1)) > 0.64f ? (n + Out(k - 1)).normalized : n; var above = k + 2 < cut.Length && Vector2.Dot(n, Out(k + 1)) > 0.64f ? (n + Out(k + 1)).normalized : n;
                int c = dye[Mathf.Min(k, dye.Length - 1)], start = _pos.Count; var color = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, x = Mathf.Sin(a), z = Mathf.Cos(a);
                    for (int e = 0; e < 2; e++) { var p = cut[k + e]; var m = e == 0 ? below : above; _pos.Add(at + turn * new Vector3(x * p.x, p.y, z * p.x)); _nor.Add(turn * new Vector3(x * m.x, m.y, z * m.x)); _uv.Add(new Vector2((float)i / sides * 0.3f, p.y + p.x)); _dye.Add(color); _wear.Add(new Vector4(0, 0, 99, -99)); }
                    if (i < sides) { int q = start + i * 2; _idx.Add(q); _idx.Add(q + 2); _idx.Add(q + 3); _idx.Add(q); _idx.Add(q + 3); _idx.Add(q + 1); }
                }
            }
        }

        public Mesh Bake(string name, bool keep = false)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = _pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(_pos); m.SetNormals(_nor); m.SetUVs(0, _uv); m.SetUVs(3, _wear); if (_dye.Count == _pos.Count) m.SetColors(_dye); m.SetTriangles(_idx, 0); m.RecalculateTangents(); m.RecalculateBounds(); m.UploadMeshData(!keep); return m;
        }

        public static MeshRenderer Show(string name, Transform parent, Mesh mesh, Material mat, bool shadow = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
        }
    }
}
