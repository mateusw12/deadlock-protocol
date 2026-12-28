using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Core;
using Deadlock.Render;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// O que se vê além do muro: fachadas, telhados, ruas, copas, carros e morros do Yard. Um material só (Deadlock/Backdrop), malhas por setor.
    /// Árvore perto do muro vira o modelo do acervo. Sem colisão nem sombra.
    /// </summary>
    internal static class Backdrop
    {
        private const int Sectors = 8, Models = 70;
        /// <summary>Distâncias do limite da fase: modelo de verdade, sacada e copa fina, copa média.</summary>
        private const float Close = 45, Near = 70, Middle = 160;
        /// <summary>Altura do mar: na faixa vermelha do casco do navio, com a lancha boiando.</summary>
        private const float Sea = -2.6f;
        // Mesma ordem dos K_ do BackdropLook.hlsl.
        private enum Kind { Plain, Homes, Office, Shed, Tiles, Leaf, Crate, Ground, Hill, Dash, ShedRoof, FlatRoof, Glass }

        public static void Build(Stage stage, List<Mesh> owned)
        {
            var yard = SurroundingsRules.SurroundingsOf(stage.Level.Id); if (yard == null) return;
            var root = new GameObject("Entorno").transform; root.SetParent(stage.transform, false); var c = stage.Bounds.center; var half = stage.Bounds.extents; float cx = -c.x, cz = c.z;
            var mat = Resources.Load<Material>("Render/Backdrop"); if (mat == null) mat = Paint.Neutral;
            float Away(double x, double z) => new Vector2(Mathf.Max(0, Mathf.Abs((float)x - cx) - half.x), Mathf.Max(0, Mathf.Abs((float)z - cz) - half.z)).magnitude;
            var sectors = new Shell[Sectors]; for (int i = 0; i < Sectors; i++) sectors[i] = new Shell { Lit = (float)yard.Lit, Gain = (float)yard.Gain };
            Shell Sector(double x, double z) => sectors[Mathf.Min(Sectors - 1, (int)((Mathf.Atan2((float)z - cz, (float)x - cx) / Mathf.PI + 1) / 2 * Sectors))];

            var skip = new HashSet<int>(); var trees = new List<Cluster>();
            foreach (var k in yard.Clusters)
            {
                if (k.Kind == "car") { Car(Sector(k.X, k.Z), k, (float)yard.Y); for (int i = 0; i < k.Count; i++) skip.Add(k.At + i); }
                else if (Away(k.X, k.Z) < Close) trees.Add(k);
            }
            trees.Sort((a, b) => Away(a.X, a.Z).CompareTo(Away(b.X, b.Z)));
            for (int i = 0; i < trees.Count && i < Models; i++) if (Plant(root, trees[i], i, (float)yard.Y)) for (int k = 0; k < trees[i].Count; k++) skip.Add(trees[i].At + k);
            foreach (var k in yard.Clusters)
            {
                if (k.Kind != "fir" || skip.Contains(k.At)) continue; for (int i = 0; i < k.Count; i++) skip.Add(k.At + i);
                Fir(Sector(k.X, k.Z), k, (float)yard.Y, Away(k.X, k.Z) < Near ? 14 : 9);
            }

            Piece wall = null;
            for (int i = 0; i < yard.Pieces.Count; i++)
            {
                var p = yard.Pieces[i]; if (skip.Contains(i)) continue; var s = Sector(p.P.X, p.P.Z); float far = Away(p.P.X, p.P.Z);
                s.At = Map.P(p.P); s.Turn = Map.Euler(0, (float)p.Ry, (float)p.Rz); s.Tint = p.Tint; s.Seed = (float)p.Seed; var size = new Vector3(p.S.X, p.S.Y, p.S.Z); bool lifted = p.P.Y - p.S.Y / 2 > yard.Y + 0.5;
                switch (p.Form)
                {
                    case "blob" when p.Look == "smoke": Plumes.Add(root, new Vector3(s.At.x, s.At.y - size.y / 2, s.At.z), size.y, size.x, (float)p.Rz, Map.Rgb(p.Tint), (float)p.Seed, owned); break;
                    case "blob": s.Blob(size, far < Near ? 2 : far < Middle ? 1 : 0); break;
                    case "cyl": s.Cylinder(size, p.Look == "shed" ? Kind.Shed : Kind.Plain); break;
                    case "gable": Gable(s, p, size, wall); break;
                    default:
                        var look = p.Look switch { "homes" => Kind.Homes, "office" => Kind.Office, "shed" => Kind.Shed, "box" => Kind.Crate, "leaf" => Kind.Leaf, _ => Kind.Plain };
                        s.Box(size, look, look == Kind.Homes || look == Kind.Office ? Kind.FlatRoof : look == Kind.Shed ? Kind.ShedRoof : look, lifted);
                        if (look == Kind.Homes || look == Kind.Shed) wall = p; if (look == Kind.Homes && far < Near) Balconies(s, p, size, new Vector3(cx, 0, cz));
                        break;
                }
            }
            foreach (var s in sectors) Put(root, owned, "Prédios", s, mat);

            float y = (float)yard.Y - 0.1f, r = (float)SurroundingsRules.REACH, west = yard.Shore.HasValue ? Mathf.Max((float)yard.Shore.Value, cx - r) : cx - r;
            float deep = yard.Shore.HasValue ? 4 : 1; // Na beira do mar o chão desce até o fundo, como o cais.
            var ground = new MeshKit(); ground.Add(new Solid { P = new Vec3((west + cx + r) / 2, y - deep / 2, cz), S = new Vec3(cx + r - west, deep, r * 2) }, 0, null, true);
            var mesh = ground.Bake("chão do entorno"); owned.Add(mesh); MeshKit.Show("Chão", root, mesh, Paint.Of(yard.Soil, Dim(yard.Ground, 1.5f)), false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            if (yard.Shore.HasValue) Water(root, owned, cx - r, west + 0.5f, cz - r, cz + r);
            var paint = new Shell { Gain = 1 }; foreach (var p in yard.Paint) Mark(paint, p, y, west); Put(root, owned, "Ruas", paint, mat);
            if (yard.Hills != null) { var hills = new Shell { Tint = yard.Hills.Tint, Gain = 1 }; Range(hills, (float)yard.Hills.H, cx, cz, (float)SurroundingsRules.RIDGE, 1, 200); Range(hills, (float)yard.Hills.H, cx, cz, 520, 1.75f, 140); Put(root, owned, "Morros", hills, mat); }
        }

        /// <summary>Mar em uma malha só, nos eixos do Core; entra meio metro sob o cais para não abrir fresta. As ondas são do shader.</summary>
        private static void Water(Transform root, List<Mesh> owned, float x0, float x1, float z0, float z1)
        {
            var mat = Resources.Load<Material>("Render/Water"); if (mat == null) return;
            var m = new Mesh { name = "mar", hideFlags = HideFlags.DontSave }; m.SetVertices(new[] { Map.P(x1, Sea, z0), Map.P(x1, Sea, z1), Map.P(x0, Sea, z1), Map.P(x0, Sea, z0) }); m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); m.RecalculateBounds(); m.UploadMeshData(true); owned.Add(m); MeshKit.Show("Mar", root, m, mat, false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }

        private static int Dim(int c, float k) { int F(int s) => Mathf.Clamp(Mathf.RoundToInt(((c >> s) & 255) * Mathf.Pow(k, 1 / 2.2f)), 0, 255); return (F(16) << 16) | (F(8) << 8) | F(0); }
        private static float Frac(float x) => x - Mathf.Floor(x);
        private static bool Snowy(int c) => ((c >> 16) & 255) > 0xc0 && (c & 255) > 0xd0;

        private static void Put(Transform root, List<Mesh> owned, string name, Shell s, Material mat)
        {
            if (s.Empty) return; var mesh = s.Bake(name); owned.Add(mesh); MeshKit.Show(name, root, mesh, mat, false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }

        /// <summary>Modelo do acervo no lugar das peças; falso se ele não existe.</summary>
        private static bool Plant(Transform root, Cluster k, int n, float y)
        {
            string id = k.Kind == "fir" ? "pine_snow" : (n % 3) switch { 0 => "tree_a", 1 => "tree_b", _ => "tree_c" }; var prefab = ArtLibrary.Prop(id); if (prefab == null || !Core.Props.Has(id)) return false;
            var go = Object.Instantiate(prefab, root); go.name = id; go.transform.SetPositionAndRotation(Map.P((float)k.X, y, (float)k.Z), Quaternion.Euler(0, n * 137.5f, 0)); go.transform.localScale = Vector3.one * ((float)k.H / Core.Props.Get(id).Size.Y);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; return true;
        }

        /// <summary>Tinta do chão em camadas: lote, calçada, rua e faixa, todas abaixo do piso da fase.</summary>
        private static void Mark(Shell s, Core.Paint p, float y, float west)
        {
            float x0 = Mathf.Max((float)p.X0, west), x1 = (float)p.X1, z0 = (float)p.Z0, z1 = (float)p.Z1; if (x1 <= x0) return; bool line = p.Dash > 0 || Mathf.Min(x1 - x0, z1 - z0) < 1;
            float up = line ? 0.07f : p.Color == 0x4b4d50 ? 0.05f : p.Color == 0x8a8780 ? 0.03f : 0.012f; s.At = Vector3.zero; s.Turn = Quaternion.identity; s.Tint = p.Color;
            s.Quad(new Vector3(x0, y + up, z1), new Vector3(x1, y + up, z1), new Vector3(x1, y + up, z0), new Vector3(x0, y + up, z0), Vector3.up, p.Dash > 0 ? Kind.Dash : Kind.Ground);
        }

        /// <summary>Telhado de duas águas, com beiral e empena recuada até a parede de baixo.</summary>
        private static void Gable(Shell s, Piece p, Vector3 size, Piece wall)
        {
            bool shed = p.Look == "shed", snow = Snowy(p.Tint), over = wall != null && !snow && Mathf.Abs(wall.P.X - p.P.X) + Mathf.Abs(wall.P.Z - p.P.Z) < 0.1f; float x = size.x / 2, z = size.z / 2, h = size.y / 2, inset = over ? 0.4f : 0; var roof = shed ? Kind.ShedRoof : snow ? Kind.Plain : Kind.Tiles;
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 a = new Vector3(-x * k, -h, z * k), b = new Vector3(x * k, -h, z * k), t = new Vector3(x * k, h, 0), u = new Vector3(-x * k, h, 0), n = new Vector3(0, z, size.y * k);
                s.Tint = p.Tint; s.Quad(a, b, t, u, n, roof); s.Quad(a, b, t, u, -n, Kind.Plain);
                if (over) s.Tint = wall.Tint; float e = (x - inset) * k, rise = size.y * (1 - inset / z);
                s.Tri(new Vector3(e, -h, (z - inset) * k), new Vector3(e, -h, -(z - inset) * k), new Vector3(e, -h + rise, 0), new Vector3(k, 0, 0), over && shed ? Kind.ShedRoof : Kind.Plain);
            }
        }

        /// <summary>Sacadas em algumas colunas das faces que dão para a fase, no passo das janelas do shader.</summary>
        private static void Balconies(Shell s, Piece p, Vector3 size, Vector3 toward)
        {
            float seed = (float)p.Seed; int floors = Mathf.Max(1, Mathf.FloorToInt(size.y / 3.05f + 0.5f)); if (floors < 2 || Frac(seed * 11.7f) > 0.6f) return; float pitch = 2.7f + Frac(seed * 7.3f) * 1.1f, up = size.y / floors, base0 = p.P.Y - size.y / 2; var turn = s.Turn;
            for (int f = 0; f < 4; f++)
            {
                bool alongX = f < 2; float side = f % 2 == 0 ? 1 : -1, wide = alongX ? size.x : size.z; var outward = alongX ? new Vector3(0, 0, side) : new Vector3(side, 0, 0); var face = new Vector3(p.P.X, 0, p.P.Z) + outward * (alongX ? size.z : size.x) / 2;
                if (Vector3.Dot(outward, toward - face) <= 0) continue; int many = Mathf.Max(1, Mathf.FloorToInt(wide / pitch + 0.5f)); float cell = wide / many;
                for (int c = 0; c < many; c++)
                {
                    if (Frac(seed * 41.3f + c * 0.381f + f * 0.27f) > 0.45f) continue; float at = (c + 0.5f) * cell - wide / 2, w = cell * 0.88f;
                    for (int n = 1; n < floors; n++)
                    {
                        void Slab(float along, float y, float off, float l, float h, float d, int tint)
                        {
                            var o = face + outward * off + (alongX ? new Vector3(along, 0, 0) : new Vector3(0, 0, along)); s.At = Map.P(o.x, base0 + y + h / 2, o.z); s.Turn = Quaternion.identity; s.Tint = tint; s.Box(alongX ? new Vector3(l, h, d) : new Vector3(d, h, l), Kind.Plain, Kind.Plain, true);
                        }
                        float y0 = n * up; bool solid = Frac(seed * 19.1f) < 0.5f; Slab(at, y0 - 0.06f, 0.5f, w, 0.14f, 1f, 0xb4b0a4);
                        if (solid) { Slab(at, y0 + 0.08f, 0.96f, w, 0.85f, 0.08f, p.Tint); Slab(at - w / 2 + 0.04f, y0 + 0.08f, 0.5f, 0.08f, 0.85f, 0.94f, p.Tint); Slab(at + w / 2 - 0.04f, y0 + 0.08f, 0.5f, 0.08f, 0.85f, 0.94f, p.Tint); }
                        else for (int b = 0; b <= 7; b++) Slab(at + (b / 7f - 0.5f) * (w - 0.04f), y0 + 0.08f, 0.96f, 0.03f, 0.9f, 0.03f, 0x26282a);
                        Slab(at, y0 + 0.95f, 0.96f, w, 0.05f, solid ? 0.12f : 0.05f, solid ? 0xb4b0a4 : 0x26282a);
                    }
                }
            }
            s.Turn = turn;
        }

        // Perfil do carro, metros a partir do meio: comprimento, altura e meia largura; de trás para a frente.
        private static readonly Vector3[] Body = { new Vector3(-2.1f, 0.78f, 0.74f), new Vector3(-1.95f, 0.95f, 0.8f), new Vector3(-1.2f, 0.98f, 0.84f), new Vector3(0.75f, 0.94f, 0.84f), new Vector3(1.75f, 0.8f, 0.8f), new Vector3(2.1f, 0.6f, 0.7f) };
        private static readonly Vector3[] Cabin = { new Vector3(-1.55f, 0.95f, 0.76f), new Vector3(-0.95f, 1.42f, 0.6f), new Vector3(0.2f, 1.45f, 0.6f), new Vector3(1.0f, 0.92f, 0.76f) };
        private static void Car(Shell s, Cluster k, float y)
        {
            s.At = Map.P((float)k.X, y, (float)k.Z); s.Turn = Map.Turn(k.AlongX ? 0 : Mathf.PI / 2) * Quaternion.Euler(0, k.At % 2 * 180, 0); s.Seed = k.At * 0.618f % 1; const float Floor = 0.24f;
            for (int i = 0; i + 1 < Body.Length; i++)
            {
                var a = Body[i]; var b = Body[i + 1]; s.Tint = k.Tint;
                s.Quad(new Vector3(a.x, a.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, -b.z), new Vector3(a.x, a.y, -a.z), new Vector3(a.y - b.y, b.x - a.x, 0), Kind.Plain);
                for (int q = -1; q <= 1; q += 2) s.Quad(new Vector3(a.x, Floor, a.z * q), new Vector3(b.x, Floor, b.z * q), new Vector3(b.x, b.y, b.z * q), new Vector3(a.x, a.y, a.z * q), new Vector3(0, 0, q), Kind.Plain);
            }
            for (int q = 0; q < 2; q++) { var e = Body[q * (Body.Length - 1)]; s.Quad(new Vector3(e.x, Floor, -e.z), new Vector3(e.x, Floor, e.z), new Vector3(e.x, e.y, e.z), new Vector3(e.x, e.y, -e.z), new Vector3(q * 2 - 1, 0, 0), Kind.Plain); }
            for (int i = 0; i + 1 < Cabin.Length; i++)
            {
                var a = Cabin[i]; var b = Cabin[i + 1]; bool roof = i == 1; s.Tint = roof ? k.Tint : 0x101416;
                s.Quad(new Vector3(a.x, a.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, -b.z), new Vector3(a.x, a.y, -a.z), new Vector3(a.y - b.y, b.x - a.x, 0), roof ? Kind.Plain : Kind.Glass); s.Tint = 0x101416;
                for (int q = -1; q <= 1; q += 2) s.Quad(new Vector3(a.x, 0.9f, 0.76f * q), new Vector3(b.x, 0.9f, 0.76f * q), new Vector3(b.x, b.y, b.z * q), new Vector3(a.x, a.y, a.z * q), new Vector3(0, 0.2f, q), Kind.Glass);
            }
            var at = s.At; var turn = s.Turn; s.Tint = 0x141516;
            for (int i = 0; i < 4; i++) { s.At = at + turn * new Vector3(i < 2 ? 1.32f : -1.32f, 0.32f, i % 2 == 0 ? 0.72f : -0.72f); s.Turn = turn * Quaternion.Euler(90, 0, 0); s.Cylinder(new Vector3(0.64f, 0.24f, 0.64f), Kind.Plain); }
        }

        /// <summary>Pinheiro nevado de longe: saias de galho com a borda recortada.</summary>
        private static void Fir(Shell s, Cluster k, float y, int sides)
        {
            float h = (float)k.H; s.At = Map.P((float)k.X, y, (float)k.Z); s.Turn = Quaternion.Euler(0, k.At * 47 % 360, 0); s.Seed = 0; s.Tint = 0x4a3a2c; s.At += Vector3.up * h * 0.1f; s.Cylinder(new Vector3(0.36f, h * 0.2f, 0.36f), Kind.Plain); s.At -= Vector3.up * h * 0.1f; s.Tint = k.Tint;
            for (int i = 0; i < 5; i++) s.Skirt(h * (0.23f - i * 0.04f), h * (0.12f + i * 0.165f), h * (0.42f + i * 0.145f), sides, k.At + i * 7);
        }

        /// <summary>Serra em volta da fase: sobe do chão até a crista de Ridge, com esporões, e desce atrás.</summary>
        private static void Range(Shell s, float h, float cx, float cz, float r, float tall, int n)
        {
            const int Rings = 11; var p = new Vector3[(n + 1) * Rings]; var uv = new Vector2[p.Length]; s.At = Vector3.zero; s.Turn = Quaternion.identity; float width = r * 0.27f, turn = tall > 1 ? 1.9f : 0;
            for (int i = 0; i <= n; i++)
            {
                float a = i % n * Mathf.PI * 2 / n, top = (float)SurroundingsRules.Ridge(a + turn, h) * tall;
                for (int k = 0; k < Rings; k++)
                {
                    float t = k / (Rings - 2f), d = r + (t - 0.85f) * width, x = cx + Mathf.Cos(a) * d, z = cz + Mathf.Sin(a) * d, rise = t >= 1 ? 1 - (t - 1) * 3 : Mathf.Pow(t, 1.35f);
                    float spur = Mathf.PerlinNoise(x * 0.021f + 50, z * 0.021f + 50) - 0.5f, fine = Mathf.PerlinNoise(x * 0.075f + 90, z * 0.075f + 20) - 0.5f;
                    p[i * Rings + k] = new Vector3(x, k == 0 ? -6 : top * rise + (spur * 0.55f + fine * 0.2f) * top * Mathf.Min(1, t * 1.6f), z); uv[i * Rings + k] = new Vector2(i * r * Mathf.PI * 2 / n, t);
                }
            }
            s.Sheet(p, uv, n + 1, Rings, Kind.Hill, tall > 1 ? 1 : 0);
        }

        /// <summary>Malha do entorno nos eixos do Core, já virada para o Unity. O sentido de cada triângulo sai da normal pedida.</summary>
        private sealed class Shell
        {
            public Vector3 At; public Quaternion Turn = Quaternion.identity; public int Tint; public float Seed, Lit, Gain = 1;
            private readonly List<Vector3> _pos = new List<Vector3>(), _nor = new List<Vector3>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<Vector4> _face = new List<Vector4>(); private readonly List<Color32> _dye = new List<Color32>(); private readonly List<int> _idx = new List<int>();
            private static readonly Dictionary<int, (Vector3[] P, int[] I)> Balls = new Dictionary<int, (Vector3[], int[])>();
            public bool Empty => _idx.Count == 0;

            private int Put(Vector3 p, Vector3 n, Vector2 uv, Vector2 size, Kind kind, float shade = 1)
            {
                int c = Dim(Tint, Gain * shade); _pos.Add(At + Turn * new Vector3(-p.x, p.y, p.z)); _nor.Add((Turn * new Vector3(-n.x, n.y, n.z)).normalized); _uv.Add(uv); _face.Add(new Vector4(size.x, size.y, (int)kind, Seed));
                _dye.Add(new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(Lit * 255))); return _pos.Count - 1;
            }
            private void Wind(int a, int b, int c) { bool ok = Vector3.Dot(Vector3.Cross(_pos[b] - _pos[a], _pos[c] - _pos[a]), _nor[a] + _nor[b] + _nor[c]) >= 0; _idx.Add(a); _idx.Add(ok ? b : c); _idx.Add(ok ? c : b); }

            /// <summary>a e b na base, c e d em cima: a, b, c, d em volta.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Kind kind)
            {
                var size = new Vector2((b - a).magnitude, (d - a).magnitude); int i = Put(a, n, Vector2.zero, size, kind); Put(b, n, new Vector2(size.x, 0), size, kind); Put(c, n, size, size, kind); Put(d, n, new Vector2(0, size.y), size, kind); Wind(i, i + 1, i + 2); Wind(i, i + 2, i + 3);
            }
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Kind kind)
            {
                var size = new Vector2((b - a).magnitude, c.y - a.y); int i = Put(a, n, Vector2.zero, size, kind); Put(b, n, new Vector2(size.x, 0), size, kind); Put(c, n, new Vector2(size.x / 2, size.y), size, kind); Wind(i, i + 1, i + 2);
            }
            public void Box(Vector3 size, Kind side, Kind top, bool under)
            {
                float x = size.x / 2, y = size.y / 2, z = size.z / 2;
                for (int k = -1; k <= 1; k += 2)
                {
                    Quad(new Vector3(-x * k, -y, z * k), new Vector3(x * k, -y, z * k), new Vector3(x * k, y, z * k), new Vector3(-x * k, y, z * k), new Vector3(0, 0, k), side);
                    Quad(new Vector3(x * k, -y, z * k), new Vector3(x * k, -y, -z * k), new Vector3(x * k, y, -z * k), new Vector3(x * k, y, z * k), new Vector3(k, 0, 0), side);
                    if (k > 0 || under) Quad(new Vector3(-x, y * k, z), new Vector3(x, y * k, z), new Vector3(x, y * k, -z), new Vector3(-x, y * k, -z), new Vector3(0, k, 0), top);
                }
            }
            public void Cylinder(Vector3 size, Kind kind)
            {
                int n = size.x < 0.7f ? 8 : size.x < 3 ? 14 : 24, start = _pos.Count; float r = size.x / 2, h = size.y / 2, round = Mathf.PI * size.x; var whole = new Vector2(kind == Kind.Shed ? 6.9f : round, size.y);
                for (int i = 0; i <= n; i++)
                {
                    float a = i * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); Put(o * r + Vector3.down * h, o, new Vector2(round * i / n, 0), whole, kind); Put(o * r + Vector3.up * h, o, new Vector2(round * i / n, size.y), whole, kind);
                    if (i > 0) { int p = start + i * 2 - 2; Wind(p, p + 2, p + 3); Wind(p, p + 3, p + 1); }
                }
                for (int cap = -1; cap <= 1; cap += 2)
                {
                    int mid = Put(Vector3.up * h * cap, Vector3.up * cap, Vector2.zero, size, Kind.Plain);
                    for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); Put(o + Vector3.up * h * cap, Vector3.up * cap, new Vector2(o.x, o.z), size, Kind.Plain); if (i > 0) Wind(mid, mid + i, mid + i + 1); }
                }
            }

            /// <summary>Copa: esfera amassada por ruído, mais escura embaixo.</summary>
            public void Blob(Vector3 size, int level)
            {
                var (ball, tris) = Ball(level); int start = _pos.Count; var at = new Vector3[ball.Length]; var nor = new Vector3[ball.Length]; float s = Seed * 31;
                for (int i = 0; i < ball.Length; i++)
                {
                    var o = ball[i]; float lump = Mathf.PerlinNoise(o.x * 1.7f + s + 9, o.y * 1.7f + o.z * 1.1f + 9) + Mathf.PerlinNoise(o.z * 1.9f + s + 5, o.y * 1.3f - o.x * 0.9f + 7) - 1, fine = Mathf.PerlinNoise(o.x * 4.3f + s + 20, o.z * 4.3f + o.y * 3.1f + 20) - 0.5f;
                    at[i] = Vector3.Scale(o * (0.5f + lump * 0.2f + fine * (level > 1 ? 0.22f : 0.12f)), size);
                }
                for (int i = 0; i < tris.Length; i += 3) { int a = tris[i], b = tris[i + 1], c = tris[i + 2]; var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]); if (Vector3.Dot(n, ball[a]) < 0) n = -n; nor[a] += n; nor[b] += n; nor[c] += n; }
                for (int i = 0; i < ball.Length; i++) Put(at[i], nor[i], new Vector2(at[i].x + at[i].z, at[i].y), Vector2.zero, Kind.Leaf, 0.75f + 0.45f * ball[i].y);
                for (int i = 0; i < tris.Length; i += 3) Wind(start + tris[i], start + tris[i + 1], start + tris[i + 2]);
            }

            /// <summary>Saia de galhos: cone de borda em dentes, com neve em cima.</summary>
            public void Skirt(float r, float y0, float y1, int sides, int salt)
            {
                int start = _pos.Count, n = sides * 2; var snow = new Vector2(1, y1 - y0); float slope = r / Mathf.Max(y1 - y0, 0.1f);
                for (int i = 0; i <= n; i++)
                {
                    float a = i * Mathf.PI * 2 / n, hash = Frac(Mathf.Sin((i % n + salt) * 12.9898f) * 43758.5f), k = i % 2 == 0 ? 0.92f + 0.2f * hash : 0.66f + 0.12f * hash; var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var out2 = o + Vector3.up * slope;
                    Put(o * r * k + Vector3.up * (y0 + (i % 2 == 0 ? -0.05f : 0.05f) * r), out2, new Vector2(a * r, 0), snow, Kind.Leaf, 0.8f); Put(o * r * 0.06f + Vector3.up * y1, out2, new Vector2(a * r, y1 - y0), snow, Kind.Leaf);
                    if (i > 0) { int p = start + i * 2 - 2; Wind(p, p + 2, p + 3); Wind(p, p + 3, p + 1); }
                }
                int mid = Put(Vector3.up * (y0 + 0.1f * r), Vector3.down, Vector2.zero, Vector2.zero, Kind.Leaf, 0.3f);
                for (int i = 0; i <= n; i++) { var edge = _pos[start + i * 2]; _pos.Add(edge); _nor.Add(Vector3.down); _uv.Add(Vector2.one * i); _face.Add(_face[mid]); _dye.Add(_dye[mid]); if (i > 0) Wind(mid, mid + i, mid + i + 1); }
            }

            /// <summary>Grade de pontos com normal média, sempre virada para cima.</summary>
            public void Sheet(Vector3[] p, Vector2[] uv, int cols, int rows, Kind kind, float seed)
            {
                Seed = seed; int start = _pos.Count; var nor = new Vector3[p.Length];
                for (int c = 0; c < cols; c++) for (int r = 0; r < rows; r++)
                {
                    Vector3 l = p[(c > 0 ? c - 1 : cols - 2) * rows + r], q = p[(c < cols - 1 ? c + 1 : 1) * rows + r], d = p[c * rows + Mathf.Max(0, r - 1)], u = p[c * rows + Mathf.Min(rows - 1, r + 1)]; var n = Vector3.Cross(q - l, u - d); nor[c * rows + r] = n.y < 0 ? -n : n;
                }
                for (int i = 0; i < p.Length; i++) Put(p[i], nor[i], uv[i], Vector2.one, kind);
                for (int c = 0; c + 1 < cols; c++) for (int r = 0; r + 1 < rows; r++) { int a = start + c * rows + r, b = a + rows; Wind(a, b, b + 1); Wind(a, b + 1, a + 1); }
            }

            private static (Vector3[] P, int[] I) Ball(int level)
            {
                if (Balls.TryGetValue(level, out var known)) return known; float t = (1 + Mathf.Sqrt(5)) / 2;
                var p = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
                for (int i = 0; i < 12; i++) p[i] = p[i].normalized;
                var idx = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
                for (int k = 0; k < level; k++)
                {
                    var mids = new Dictionary<(int, int), int>(); var next = new List<int>(); int Mid(int a, int b) { var key = a < b ? (a, b) : (b, a); if (!mids.TryGetValue(key, out int m)) { m = p.Count; p.Add((p[a] + p[b]).normalized); mids[key] = m; } return m; }
                    for (int i = 0; i < idx.Count; i += 3) { int a = idx[i], b = idx[i + 1], c = idx[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); next.AddRange(new[] { a, x, z, b, y, x, c, z, y, x, y, z }); }
                    idx = next;
                }
                return Balls[level] = (p.ToArray(), idx.ToArray());
            }

            public Mesh Bake(string name)
            {
                var m = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = _pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(_pos); m.SetNormals(_nor); m.SetUVs(0, _uv); m.SetUVs(3, _face); m.SetColors(_dye); m.SetTriangles(_idx, 0); m.RecalculateTangents(); m.RecalculateBounds(); m.UploadMeshData(true); return m;
            }
        }
    }
}
