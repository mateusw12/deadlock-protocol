using System.Collections.Generic;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Extintores que o acervo não tem: o de gás carbônico, alto e com difusor preto, e o velho, pequeno e enferrujado. Origem na base, frente em +Z.</summary>
    public static class CanisterKit
    {
        private static readonly Dictionary<string, List<Piece>> Made = new Dictionary<string, List<Piece>>();
        internal enum Node { Body, Lever, Pin, Nozzle, Hose, Needle }
        private struct Piece { public Mesh Shape; public string Mat; public int Tint; public Node Of; }

        /// <summary>Nulo: não é um deles.</summary>
        public static GameObject Of(string id, Transform parent)
        {
            if (id != "extinguisher_co2" && id != "extinguisher_old") return null;
            // As malhas valem para todas as partidas.
            if (!Made.TryGetValue(id, out var parts) || parts[0].Shape == null) Made[id] = parts = id == "extinguisher_co2" ? Gas(false) : Old(false);
            var go = new GameObject(id); go.transform.SetParent(parent, false); foreach (var p in parts) MeshKit.Show("peça", go.transform, p.Shape, Paint.Of(p.Mat, p.Tint, false)); return go;
        }

        /// <summary>
        /// O mesmo extintor aberto em peças que se mexem, para quem o segura. Origem no meio da alça e saída para -Z, com a alça voltada para quem segura.
        /// A mangueira fica de fora: ela é desenhada a cada quadro.
        /// </summary>
        internal sealed class Hand
        {
            public Transform Root, Lever, Pin, Nozzle, Needle; /// <summary>Eixo da alavanca, argola do pino, saída da válvula e o bico no descanso.</summary>
            public Vector3 Hinge, Ring, Valve, Clip; public float Hose, Length;
        }

        internal static Hand Held(string id, Transform parent, GameObject world)
        {
            var h = new Hand { Root = new GameObject("Extintor na mão").transform }; h.Root.SetParent(parent, false);
            Transform Part(Node n) { var t = new GameObject(n.ToString()).transform; t.SetParent(h.Root, false); return t; }
            var node = new Transform[6]; foreach (Node n in System.Enum.GetValues(typeof(Node))) if (n != Node.Hose) node[(int)n] = Part(n);
            if (id == "fire_extinguisher") Split(world, node, h);
            else
            {
                bool gas = id == "extinguisher_co2"; if (!Made.TryGetValue(id + "*", out var parts) || parts[0].Shape == null) Made[id + "*"] = parts = gas ? Gas(true) : Old(true);
                var grip = gas ? new Vector3(0, 0.795f, -0.055f) : new Vector3(0, 0.378f, -0.045f); var turn = Quaternion.Euler(0, 180, 0);
                foreach (var p in parts) if (p.Of != Node.Hose) { var t = MeshKit.Show("peça", node[(int)p.Of], p.Shape, Paint.Of(p.Mat, p.Tint, false), false).transform; if (p.Of != Node.Nozzle) { t.localRotation = turn; t.localPosition = turn * -grip; } }
                h.Hinge = turn * ((gas ? new Vector3(0, 0.802f, 0.02f) : new Vector3(0, 0.388f, 0.014f)) - grip); h.Ring = turn * ((gas ? new Vector3(-0.036f, 0.796f, 0) : new Vector3(-0.03f, 0.38f, 0)) - grip);
                h.Valve = turn * ((gas ? new Vector3(0, 0.742f, 0.018f) : new Vector3(0, 0.354f, 0.066f)) - grip); h.Clip = turn * (new Vector3(0, 0.6f, 0.115f) - grip); h.Hose = gas ? 0.011f : 0; h.Length = gas ? 0.3f : 0;
            }
            if (h.Hose > 0) h.Nozzle = node[(int)Node.Nozzle];
            h.Lever = node[(int)Node.Lever]; h.Pin = node[(int)Node.Pin]; h.Needle = node[(int)Node.Needle]; return h;
        }

        private static readonly Mesh[] Cut = new Mesh[6];
        /// <summary>Extintor vermelho do acervo: as peças soltas da malha viram nós, reconhecidas pelo lugar e pelo tamanho. O pé de plástico fica na parede.</summary>
        private static void Split(GameObject world, Transform[] node, Hand h)
        {
            var from = world.GetComponentInChildren<MeshFilter>(true); var m = from.sharedMesh; var mats = from.GetComponent<Renderer>().sharedMaterials;
            // Mangueira para +X no modelo; o pino troca de lado, para a mão esquerda o alcançar.
            var grip = new Vector3(-0.058f, 0.606f, -0.031f); var turn = Quaternion.Euler(0, 90, 0); var tail = new Vector3(0.104f, 0.238f, -0.026f); var aim = Quaternion.FromToRotation(Vector3.down, Vector3.back); var needle = new Vector3(0, 0.576f, 0);
            Vector3 Place(Vector3 p) => turn * (p - grip); Vector3 Flip(Vector3 p) => new Vector3(0.002f - (p.x - 0.002f), p.y, 2 * grip.z - p.z);
            h.Hinge = Place(new Vector3(0.028f, 0.6f, grip.z)); h.Ring = Place(Flip(new Vector3(0, 0.612f, -0.07f))); h.Valve = Place(new Vector3(0.062f, 0.576f, grip.z)); h.Clip = Place(tail); h.Hose = 0.0085f; h.Length = 0.42f;
            if (Cut[0] == null)
            {
                Vector3[] pos = m.vertices, nor = m.normals; Vector4[] tan = m.tangents; Vector2[] uv = m.uv; var up = new int[pos.Length]; var seen = new Dictionary<Vector3Int, int>();
                for (int i = 0; i < pos.Length; i++) { var k = Vector3Int.RoundToInt(pos[i] * 50000); if (seen.TryGetValue(k, out int o)) up[i] = o; else { seen[k] = i; up[i] = i; } }
                int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
                for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { up[Top(t[i])] = Top(t[i + 1]); up[Top(t[i + 2])] = Top(t[i + 1]); } }
                var box = new Dictionary<int, Bounds>(); for (int i = 0; i < pos.Length; i++) { int t = Top(i); if (box.TryGetValue(t, out var b)) { b.Encapsulate(pos[i]); box[t] = b; } else box[t] = new Bounds(pos[i], Vector3.zero); }
                int Kind(Bounds b, bool tag) => b.max.y < 0.14f ? -1 : tag ? (int)Node.Pin : b.max.y < 0.245f && b.size.x < 0.05f ? (int)Node.Nozzle : b.size.y > 0.3f && b.size.x < 0.1f ? (int)Node.Hose : b.min.y > 0.58f && b.max.y > 0.65f ? (int)Node.Lever : b.min.y > 0.6f || b.max.z < -0.055f && b.max.y < 0.57f ? (int)Node.Pin : b.min.y > 0.58f && b.max.y < 0.592f && b.size.x < 0.006f && b.min.z > 0 ? (int)Node.Needle : 0;
                for (int n = 0; n < 6; n++)
                {
                    if (n == (int)Node.Hose) continue; var map = new Dictionary<int, int>(); var p2 = new List<Vector3>(); var n2 = new List<Vector3>(); var t2 = new List<Vector4>(); var u2 = new List<Vector2>(); var sub = new List<int>[m.subMeshCount];
                    for (int s = 0; s < sub.Length; s++)
                    {
                        sub[s] = new List<int>(); var t = m.GetTriangles(s);
                        for (int i = 0; i < t.Length; i++)
                        {
                            if (Kind(box[Top(t[i])], s == 2) != n) continue;
                            if (!map.TryGetValue(t[i], out int at))
                            {
                                Vector3 p = pos[t[i]], d = nor[t[i]], g = tan[t[i]]; var q = turn; if (n == (int)Node.Pin) { p = Flip(p); q = turn * Quaternion.Euler(0, 180, 0); }
                                if (n == (int)Node.Nozzle) { p = aim * (p - tail); q = aim; } else if (n == (int)Node.Needle) p = turn * (p - needle); else p = Place(p);
                                map[t[i]] = at = p2.Count; p2.Add(p); n2.Add(q * d); g = q * g; t2.Add(new Vector4(g.x, g.y, g.z, tan[t[i]].w)); u2.Add(uv[t[i]]);
                            }
                            sub[s].Add(at);
                        }
                    }
                    var o = Cut[n] = new Mesh { name = "extintor " + (Node)n, hideFlags = HideFlags.DontSave, subMeshCount = sub.Length }; o.SetVertices(p2); o.SetNormals(n2); o.SetTangents(t2); o.SetUVs(0, u2); for (int s = 0; s < sub.Length; s++) o.SetTriangles(sub[s], s); o.RecalculateBounds(); o.UploadMeshData(true);
                }
            }
            for (int n = 0; n < 6; n++) if (n != (int)Node.Hose && Cut[n].vertexCount > 0) MeshKit.Show("peça", node[n], Cut[n], null, false).sharedMaterials = mats;
            node[(int)Node.Needle].localPosition = Place(needle);
        }

        private static Vector2 V(float r, float y) => new Vector2(r, y);
        private static readonly Quaternion Up = Quaternion.identity;

        private sealed class Set
        {
            private readonly string _name; public readonly List<Piece> Parts = new List<Piece>(); /// <summary>De que nó são as próximas peças.</summary>
            public Node Of; public Set(string name) => _name = name;
            public void Add(MeshKit kit, string mat, int tint) => Parts.Add(new Piece { Shape = kit.Bake(_name), Mat = mat, Tint = tint, Of = Of });
            public void Turned(string mat, int tint, Vector3 at, Quaternion turn, int sides, params Vector2[] cut) { var k = new MeshKit(); k.Lathe(at, turn, cut, sides, 0xffffff); Add(k, mat, tint); }
            /// <summary>Mangueira: gomos retos com as pontas sobrepostas.</summary>
            public void Hose(float r, int tint, params Vector3[] path)
            {
                var k = new MeshKit(); for (int i = 0; i + 1 < path.Length; i++) { var d = path[i + 1] - path[i]; k.Lathe(path[i], Quaternion.FromToRotation(Vector3.up, d), new[] { V(0.001f, -r * 0.6f), V(r, -r * 0.2f), V(r, d.magnitude + r * 0.2f), V(0.001f, d.magnitude + r * 0.6f) }, 10, 0xffffff); }
                Add(k, "rubber", tint);
            }
        }

        /// <param name="hand">Na mão, a alça fica do lado oposto ao difusor, o pino vira para a esquerda e o difusor sai à parte, com a boca para -Z.</param>
        private static List<Piece> Gas(bool hand)
        {
            float k = hand ? -1 : 1;             var s = new Set("extintor de gás"); const float R = 0.068f;
            s.Turned("paintedSteel", 0xa81c14, Vector3.zero, Up, 28, V(0.001f, 0), V(R - 0.012f, 0.002f), V(R - 0.003f, 0.01f), V(R, 0.024f), V(R, 0.6f), V(R - 0.005f, 0.635f), V(R - 0.018f, 0.665f), V(0.034f, 0.688f), V(0.024f, 0.7f), V(0.024f, 0.722f));
            // Rótulo e cinta de baixo.
            s.Turned("flat", 0xd8d4c8, new Vector3(0, 0.34f, 0), Up, 28, V(R + 0.0008f, 0), V(R + 0.0008f, 0.16f)); s.Turned("flat", 0x1a1c1e, new Vector3(0, 0.47f, 0), Up, 28, V(R + 0.0014f, 0), V(R + 0.0014f, 0.022f)); s.Turned("rubber", 0x1c1d1e, Vector3.zero, Up, 28, V(R + 0.002f, 0), V(R + 0.002f, 0.03f), V(R - 0.001f, 0.032f));
            s.Turned("metalFlat", 0xb08a45, new Vector3(0, 0.72f, 0), Up, 16, V(0.02f, 0), V(0.021f, 0.004f), V(0.021f, 0.044f), V(0.014f, 0.05f), V(0.001f, 0.051f));
            s.Add(new MeshKit().Box(0.02f, 0.012f, 0.13f, 0, 0.782f, 0.035f * k).Box(0.016f, 0.03f, 0.014f, 0, 0.794f, -0.022f * k), "metalFlat", 0x1a1b1c); s.Of = Node.Lever; s.Add(new MeshKit().Box(0.018f, 0.01f, 0.12f, 0, 0.808f, 0.03f * k), "metalFlat", 0x1a1b1c); s.Of = Node.Pin;
            s.Turned("metalFlat", 0xc9b23a, new Vector3(0.012f * k, 0.796f, 0), Quaternion.Euler(0, 0, -90 * k), 10, V(0.001f, 0), V(0.004f, 0.001f), V(0.004f, 0.02f), V(0.013f, 0.021f), V(0.013f, 0.024f), V(0.001f, 0.025f));
            s.Of = Node.Hose;
            // Difusor em corneta, preso ao lado do cilindro e apontado para baixo.
            var from = new Vector3(0, 0.742f, 0.018f); var neck = new Vector3(0, 0.6f, 0.115f); s.Hose(0.011f, 0x161718, from, new Vector3(0, 0.75f, 0.07f), new Vector3(0, 0.71f, 0.112f), neck);
            s.Of = Node.Nozzle; s.Turned("rubber", 0x121314, hand ? Vector3.zero : neck, hand ? Quaternion.Euler(-90, 0, 0) : Quaternion.Euler(176, 0, 0), 22, V(0.012f, 0), V(0.017f, 0.012f), V(0.017f, 0.09f), V(0.03f, 0.14f), V(0.044f, 0.27f), V(0.047f, 0.3f), V(0.043f, 0.3f), V(0.02f, 0.13f), V(0.001f, 0.1f)); s.Of = Node.Body;
            s.Add(new MeshKit().Box(0.03f, 0.018f, 0.075f, 0, 0.5f, 0.09f), "metalFlat", 0x2a2c2e); return s.Parts;
        }

        private static List<Piece> Old(bool hand)
        {
            float k = hand ? -1 : 1;             var s = new Set("extintor velho"); const float R = 0.055f;
            s.Turned("rustSteel", 0xc05a48, Vector3.zero, Up, 22, V(0.001f, 0.008f), V(R - 0.012f, 0.006f), V(R - 0.006f, 0), V(R, 0.008f), V(R, 0.255f), V(R - 0.006f, 0.28f), V(R - 0.022f, 0.3f), V(0.02f, 0.308f), V(0.02f, 0.322f));
            s.Turned("paintedSteel", 0x8a2018, new Vector3(0, 0.06f, 0), Up, 22, V(R + 0.001f, 0), V(R + 0.001f, 0.05f)); s.Turned("flat", 0x9c937c, new Vector3(0, 0.13f, 0), Up, 22, V(R + 0.001f, 0), V(R + 0.001f, 0.085f));
            s.Turned("rustSteel", 0x9a8a78, new Vector3(0, 0.32f, 0), Up, 14, V(0.017f, 0), V(0.018f, 0.003f), V(0.018f, 0.036f), V(0.001f, 0.042f));
            s.Add(new MeshKit().Box(0.018f, 0.01f, 0.1f, 0, 0.366f, 0.028f * k).Box(0.013f, 0.03f, 0.012f, 0, 0.38f, -0.016f * k), "rustSteel", 0x6a6058); s.Of = Node.Lever; s.Add(new MeshKit().Box(0.015f, 0.008f, 0.09f, 0.002f, 0.392f, 0.026f * k), "rustSteel", 0x6a6058); s.Of = Node.Pin;
            s.Turned("metalFlat", 0x8a7a4a, new Vector3(0.01f * k, 0.38f, 0), Quaternion.Euler(0, 0, -90 * k), 10, V(0.001f, 0), V(0.003f, 0.001f), V(0.003f, 0.016f), V(0.011f, 0.017f), V(0.011f, 0.02f), V(0.001f, 0.021f)); s.Of = Node.Body;
            s.Turned("metalFlat", 0x3a3c3c, new Vector3(0, 0.345f, 0.016f), Quaternion.Euler(80, 0, 0), 12, V(0.007f, 0), V(0.007f, 0.05f), V(0.011f, 0.056f), V(0.011f, 0.066f), V(0.001f, 0.066f)); return s.Parts;
        }
    }
}
