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
        public void Add(Solid s, int index, List<float> floors, bool top = false)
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
            if (s.Shape == SolidShape.Box)
            {
                Vec3 o = world ? s.P : new Vec3(index * 0.37f % 64, 0, index * 0.61f % 64);
                for (int f = 0; f < 6; f++)
                {
                    if (top && f != 2) continue;
                    Vec3 n = N[f], fu = U[f], fv = V[f]; int b = _pos.Count; float wu = Math.Abs(fu.X) * sx + Math.Abs(fu.Z) * sz, wv = n.Y != 0 ? sz : sy;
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
            float r = sx / 2, h = sy / 2; int N2 = sx < 0.25f ? 8 : sx > 2 ? 32 : 18, start = _pos.Count;
            for (int i = 0; i <= N2; i++)
            {
                float a = i * Mathf.PI * 2 / N2, x = Mathf.Sin(a), z = Mathf.Cos(a), u = (float)i / N2 * Mathf.PI * sx;
                Put(x * r, -h, z * r, x, 0, z, u, -h, 0, -h, 99, h, true); Put(x * r, h, z * r, x, 0, z, u, h, 0, h, 99, h, true);
                if (i < N2) { int p = start + i * 2; Tri(p, p + 2, p + 3); Tri(p, p + 3, p + 1); }
            }
            for (int cap = 0; cap < 2; cap++)
            {
                float up = cap == 0 ? 1 : -1; start = _pos.Count; Put(0, up * h, 0, 0, up, 0, 0, 0, 0, 0, 99, 99, false);
                for (int i = 0; i <= N2; i++)
                {
                    float a = i * Mathf.PI * 2 / N2, x = Mathf.Sin(a), z = Mathf.Cos(a) * up; Put(x * r, up * h, z * r, 0, up, 0, x * r, z * r, 0, 0, 99, 99, false);
                    if (i < N2) Tri(start, start + 1 + i, start + 2 + i);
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
