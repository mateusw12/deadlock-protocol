using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>
    /// Pedaços de um objeto que quebra, cortados da própria malha e com o material dela: um caixote se solta em tábuas de verdade; o que é uma casca só se parte em retalhos.
    /// Também monta a versão estragada, sem uma ou duas peças e com as outras fora do lugar. Uma vez por tipo de objeto.
    /// </summary>
    public sealed class Shreds
    {
        private const int Most = 16;

        /// <summary>Malha centrada na origem; At é o centro dela no espaço do objeto.</summary>
        public sealed class Piece { public Mesh Mesh; public Vector3 At, Size; internal List<int> Tris; internal bool Lost; }

        public readonly List<Piece> Pieces = new List<Piece>();
        public Mesh Worn { get; private set; }
        public Material Mat { get; private set; }

        private readonly List<Vector3> _pos = new List<Vector3>(), _nor = new List<Vector3>(); private readonly List<Vector4> _tan = new List<Vector4>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<int> _tri = new List<int>();

        /// <summary>Nulo se o modelo não deixa ler a malha.</summary>
        public static Shreds Of(Transform prop, Breakable of)
        {
            var s = new Shreds(); if (!s.Read(prop)) return null;
            bool sheet = s.Cut(); foreach (var p in s.Pieces) s.Bake(p);
            if (of.Cracks) s.Wear(sheet);
            return s;
        }

        public void Free() { foreach (var p in Pieces) if (p.Mesh != null) Object.Destroy(p.Mesh); if (Worn != null) Object.Destroy(Worn); }

        // Segundo nível de detalhe: ainda redondo de perto e com um quarto dos triângulos.
        private bool Read(Transform prop)
        {
            Renderer best = null; int most = 0; IEnumerable<Renderer> from = prop.GetComponentsInChildren<Renderer>();
            if (prop.TryGetComponent<LODGroup>(out var lod)) from = lod.GetLODs()[Mathf.Min(1, lod.lodCount - 1)].renderers;
            foreach (var r in from) if (r != null && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null && f.sharedMesh.vertexCount > most) { best = r; most = f.sharedMesh.vertexCount; }
            if (best == null) return false; var mesh = best.GetComponent<MeshFilter>().sharedMesh; if (!mesh.isReadable) { Debug.LogWarning("Malha fechada para leitura: " + mesh.name); return false; }
            Mat = best.sharedMaterial; mesh.GetVertices(_pos); mesh.GetNormals(_nor); mesh.GetTangents(_tan); mesh.GetUVs(0, _uv); mesh.GetTriangles(_tri, 0);
            if (best.transform != prop) { var m = prop.worldToLocalMatrix * best.transform.localToWorldMatrix; for (int i = 0; i < _pos.Count; i++) { _pos[i] = m.MultiplyPoint3x4(_pos[i]); if (i < _nor.Count) _nor[i] = m.MultiplyVector(_nor[i]).normalized; } }
            return _tri.Count > 0 && _nor.Count == _pos.Count && _uv.Count == _pos.Count;
        }

        // ---------------------------------------------------------------- corte

        /// <summary>Separa as partes soltas da malha; verdadeiro se era uma casca só e virou retalhos.</summary>
        private bool Cut()
        {
            // Vértices no mesmo lugar são um só, senão a costura da textura separaria a peça.
            var spot = new Dictionary<Vector3Int, int>(); var root = new int[_pos.Count]; var up = new List<int>();
            for (int i = 0; i < _pos.Count; i++) { var k = Vector3Int.RoundToInt(_pos[i] * 5000); if (!spot.TryGetValue(k, out int id)) { spot[k] = id = up.Count; up.Add(id); } root[i] = id; }
            int Find(int a) { while (up[a] != a) a = up[a] = up[up[a]]; return a; }
            for (int t = 0; t < _tri.Count; t += 3) { int a = Find(root[_tri[t]]); up[Find(root[_tri[t + 1]])] = a; up[Find(root[_tri[t + 2]])] = a; }
            var parts = new Dictionary<int, Piece>();
            for (int t = 0; t < _tri.Count; t += 3) { int k = Find(root[_tri[t]]); if (!parts.TryGetValue(k, out var p)) parts[k] = p = new Piece { Tris = new List<int>() }; p.Tris.Add(t); }

            var all = new List<Piece>(parts.Values); foreach (var p in all) Measure(p);
            var big = all.FindAll(p => Mathf.Max(p.Size.x, p.Size.y, p.Size.z) > 0.1f); bool sheet = big.Count < 4;
            if (sheet) Patches(); else
            {
                big.Sort((a, b) => b.Size.sqrMagnitude.CompareTo(a.Size.sqrMagnitude)); int n = Mathf.Min(big.Count, Most - 4); Pieces.AddRange(big.GetRange(0, n));
                // Prego, dobradiça e lasca vão com a peça mais perto.
                foreach (var p in all) if (!Pieces.Contains(p)) Near(p.At).Tris.AddRange(p.Tris);
                for (int i = 0; i < n && Pieces.Count < Most; i++) Snap(Pieces[i], i);
            }
            Pieces.RemoveAll(p => p.Tris.Count == 0); foreach (var p in Pieces) Measure(p);
            return sheet;
        }

        private Piece Near(Vector3 at) { Piece best = null; float d = float.MaxValue; foreach (var p in Pieces) { float k = new Bounds(p.At, p.Size).SqrDistance(at); if (k < d) { d = k; best = p; } } return best; }

        /// <summary>Tábua comprida quebra no meio, seguindo os triângulos: a ponta fica lascada.</summary>
        private void Snap(Piece p, int seed)
        {
            int axis = p.Size.x > p.Size.y && p.Size.x > p.Size.z ? 0 : p.Size.y > p.Size.z ? 1 : 2; if (p.Size[axis] < 0.5f || p.Tris.Count < 24) return;
            float at = p.At[axis] + p.Size[axis] * (Mathf.Repeat(seed * 0.618f, 1) - 0.5f) * 0.4f; var other = new Piece { Tris = new List<int>() };
            for (int i = p.Tris.Count - 1; i >= 0; i--) if (Mid(p.Tris[i])[axis] > at) { other.Tris.Add(p.Tris[i]); p.Tris.RemoveAt(i); }
            if (other.Tris.Count > 0) Pieces.Add(other);
        }

        /// <summary>Casca inteira: cada triângulo vai para a semente mais perto que olha para o mesmo lado.</summary>
        private void Patches()
        {
            const int Count = 9; var whole = new Bounds(_pos[_tri[0]], Vector3.zero); foreach (int i in _tri) whole.Encapsulate(_pos[i]); float turn = whole.size.sqrMagnitude * 0.12f;
            int n = _tri.Count / 3; var mid = new Vector3[n]; var face = new Vector3[n]; var far = new float[n]; var own = new int[n]; for (int i = 0; i < n; i++) { mid[i] = Mid(i * 3); face[i] = _nor[_tri[i * 3]]; far[i] = float.MaxValue; }
            int seed = 0;
            for (int k = 0; k < Count; k++)
            {
                for (int i = 0; i < n; i++) { float d = (mid[i] - mid[seed]).sqrMagnitude + turn * (1 - Vector3.Dot(face[i], face[seed])); if (d < far[i]) { far[i] = d; own[i] = k; } }
                for (int i = 0; i < n; i++) if (far[i] > far[seed]) seed = i;
                Pieces.Add(new Piece { Tris = new List<int>() });
            }
            for (int i = 0; i < n; i++) Pieces[own[i]].Tris.Add(i * 3);
        }

        private Vector3 Mid(int t) => (_pos[_tri[t]] + _pos[_tri[t + 1]] + _pos[_tri[t + 2]]) / 3;
        private void Measure(Piece p)
        {
            var b = new Bounds(_pos[_tri[p.Tris[0]]], Vector3.zero); foreach (int t in p.Tris) for (int k = 0; k < 3; k++) b.Encapsulate(_pos[_tri[t + k]]);
            p.At = b.center; p.Size = b.size;
        }

        // ---------------------------------------------------------------- malhas

        private sealed class Sheet { public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector4> T = new List<Vector4>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> I = new List<int>(); }

        /// <summary>As duas faces: o corte mostra o avesso.</summary>
        private void Copy(Piece p, Sheet to, System.Func<Vector3, Vector3> move, Quaternion turn)
        {
            for (int side = 0; side < 2; side++)
            {
                var map = new Dictionary<int, int>();
                foreach (int t in p.Tris) for (int k = 0; k < 3; k++)
                {
                    int v = _tri[t + (side == 0 ? k : 2 - k)];
                    if (!map.TryGetValue(v, out int at)) { map[v] = at = to.P.Count; to.P.Add(move(_pos[v])); to.N.Add(turn * (side == 0 ? _nor[v] : -_nor[v])); to.U.Add(_uv[v]); if (_tan.Count == _pos.Count) { Vector3 g = turn * (Vector3)_tan[v]; to.T.Add(new Vector4(g.x, g.y, g.z, side == 0 ? _tan[v].w : -_tan[v].w)); } }
                    to.I.Add(at);
                }
            }
        }

        private static Mesh Make(string name, Sheet s, bool smooth)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertices(s.P); m.SetNormals(s.N); m.SetUVs(0, s.U); if (s.T.Count == s.P.Count) m.SetTangents(s.T); m.SetTriangles(s.I, 0);
            if (smooth) m.RecalculateNormals(); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }

        private void Bake(Piece p) { var s = new Sheet(); Copy(p, s, v => v - p.At, Quaternion.identity); p.Mesh = Make("pedaço", s, false); }

        private void Wear(bool sheet)
        {
            var whole = new Bounds(Pieces[0].At, Vector3.zero); foreach (var p in Pieces) whole.Encapsulate(new Bounds(p.At, p.Size)); var s = new Sheet();
            // Sai a peça alta menor que as grandes: a base continua segurando o resto.
            var order = new List<Piece>(Pieces); order.Sort((a, b) => (b.At.y - 0.4f * b.Size.magnitude).CompareTo(a.At.y - 0.4f * a.Size.magnitude)); order[Mathf.Min(1, order.Count - 1)].Lost = true; if (!sheet && order.Count > 8) order[3].Lost = true;
            if (sheet)
            {
                // Papelão, plástico e saco: amassa para dentro e cede por cima.
                float h = Mathf.Max(0.05f, whole.size.y), deep = whole.size.magnitude * 0.05f;
                Vector3 Crush(Vector3 v)
                {
                    float y = (v.y - whole.min.y) / h, wave = Mathf.Sin(v.x * 17 + v.z * 9) * Mathf.Sin(v.y * 13 + v.z * 21); var c = whole.center - v; c.y = 0;
                    v += c.normalized * (deep * (0.5f + 0.5f * wave) * (0.3f + y)); v.y -= h * 0.2f * y * y * (0.6f + 0.4f * Mathf.Sin(v.x * 11 + 1)); return v;
                }
                foreach (var p in Pieces) if (!p.Lost) Copy(p, s, Crush, Quaternion.identity);
            }
            else for (int i = 0; i < Pieces.Count; i++)
            {
                var p = Pieces[i]; if (p.Lost) continue; float a = Mathf.Repeat(i * 0.618f, 1) - 0.5f, b = Mathf.Repeat(i * 0.382f + 0.3f, 1) - 0.5f; bool high = p.At.y > whole.center.y;
                var q = Quaternion.Euler(a * (high ? 9 : 3), b * (high ? 8 : 3), a * b * 14); var off = new Vector3(b, 0, a) * 0.018f; Copy(p, s, v => p.At + off + q * (v - p.At), q);
            }
            Worn = Make("estragado", s, sheet);
        }
    }
}
