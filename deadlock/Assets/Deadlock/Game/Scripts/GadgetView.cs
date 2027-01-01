using System;
using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Core;
using Deadlock.Render;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Móveis fixos que reagem: troca pelo modelo quebrado, luz que falha, latas, porta da geladeira e galão que vaza. O estado mora em Fixtures.Gadgets; tudo o que aparece aqui é feito ao montar a fase.</summary>
    public sealed class GadgetView : MonoBehaviour
    {
        /// <summary>Camada só das latas: nenhum raio do jogo a procura, e elas batem umas nas outras, ao contrário dos pedaços.</summary>
        private const int Layer = 3;
        /// <summary>Camada só das cascas: a malha desenhada do móvel sem colisor justo, para o furo do tiro cair nela.</summary>
        private const int Skin = 6;
        private const float CanR = 0.033f, CanH = 0.12f, JugR = 0.135f, PoolR = 0.62f;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        private sealed class Item
        {
            public Gadget Of; public Transform Whole, Broken, Leaf; public float At = -1;
            public readonly List<(Renderer Draw, Material[] On, Material[] Off)> Lit = new List<(Renderer, Material[], Material[])>(); public bool Dark; public float Next, Arc;
            public GameObject Jug; public Transform Water, Pool, Jet; public Vector3 Hole, Out; public float Spilt;
        }

        private sealed class Shell { public Transform Host; public Vector3 Half; public SurfaceKind Of; }

        private readonly Dictionary<Transform, Shell> _shells = new Dictionary<Transform, Shell>();
        private Stage _stage; private Fixtures _fix; private Fx _fx; private readonly List<Item> _items = new List<Item>(); private Rigidbody[] _cans;
        private readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>(); private readonly Dictionary<Material, Material> _dark = new Dictionary<Material, Material>();

        public static GadgetView Create(Transform parent, Stage stage, Fixtures fix, Fx fx)
        {
            var go = new GameObject("Móveis"); go.transform.SetParent(parent, false); var v = go.AddComponent<GadgetView>(); v._stage = stage; v._fix = fix; v._fx = fx; v.Build(); return v;
        }

        private void OnDestroy() { foreach (var o in _own) if (o != null) Destroy(o); }

        // ---------------------------------------------------------------- montagem

        private void Build()
        {
            bool cans = false;
            foreach (var g in _fix.Gadgets)
            {
                var it = new Item { Of = g, Whole = _stage.Model(g.Model) }; _items.Add(it); cans |= g.Cans > 0; if (it.Whole == null) continue;
                if (g.Of.Broken != null)
                {
                    var m = _stage.Level.Models[g.Model]; it.Broken = _stage.Place(new PropInstance { Id = g.Of.Broken, P = m.P, Ry = m.Ry, Scale = m.Scale }, "Quebrado"); if (it.Broken != null) it.Broken.gameObject.SetActive(false);
                }
                if (g.Of.Power) Lights(it); if (g.Door != null) Hinge(it); if (g.Of.Water) Fill(it);
            }
            if (cans) Tins();
            var models = _stage.Level.Models; for (int i = 0; i < models.Count; i++) Cover(_stage.Model(i), models[i].Id, models[i].Scale); foreach (var it in _items) if (it.Broken != null) Cover(it.Broken, it.Of.Of.Broken, _stage.Level.Models[it.Of.Model].Scale);
            if (_shells.Count > 0) for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(Skin, i, true);
        }

        /// <summary>Casca do banco, do monitor e do gabinete, com a malha do segundo nível de detalhe; nenhuma regra a enxerga.</summary>
        private void Cover(Transform t, string id, float scale)
        {
            if (t == null || !id.StartsWith("waiting_seats") && !id.StartsWith("pc_")) return;
            var draws = t.TryGetComponent<LODGroup>(out var lod) && lod.lodCount > 1 ? lod.GetLODs()[1].renderers : t.GetComponentsInChildren<Renderer>(true);
            foreach (var r in draws)
            {
                // Assada já aqui: o modelo quebrado está desligado, e deixaria a conta para a hora do dano.
                if (r == null || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue; Physics.BakeMesh(f.sharedMesh.GetEntityId(), false);
                var go = new GameObject("casca") { layer = Skin }; go.transform.SetParent(r.transform, false); go.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                _shells[go.transform] = new Shell { Host = t, Half = Map.E(Core.Props.Get(id).Size) * (scale / 2), Of = id.StartsWith("pc_monitor") ? SurfaceKind.Glass : SurfaceKind.Metal };
            }
        }

        /// <summary>O mesmo material sem brilho próprio; um só por material.</summary>
        private Material Dark(Material m)
        {
            if (_dark.TryGetValue(m, out var d)) return d; d = _dark[m] = new Material(m) { name = m.name + "#apagado", hideFlags = HideFlags.DontSave }; d.SetColor(Emission, Color.black); _own.Add(d); return d;
        }

        private void Lights(Item it)
        {
            foreach (var r in it.Whole.GetComponentsInChildren<Renderer>(true))
            {
                var on = r.sharedMaterials; Material[] off = null;
                for (int i = 0; i < on.Length; i++)
                {
                    var m = on[i]; if (m == null || !m.HasProperty(Emission) || m.GetColor(Emission).maxColorComponent < 0.01f) continue;
                    (off ??= (Material[])on.Clone())[i] = Dark(m);
                }
                if (off != null) it.Lit.Add((r, on, off));
            }
        }

        /// <summary>As folhas dos três níveis de detalhe vão para um eixo só, na dobradiça; o colisor nele só serve a marca de tiro e lata.</summary>
        private void Hinge(Item it)
        {
            var d = it.Of.Door.Leaves[0].Def; var go = new GameObject("folha"); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(Map.P(d.P), it.Whole.rotation); it.Leaf = go.transform;
            var all = new List<Transform>(); foreach (var r in it.Whole.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.Contains("_door_")) { all.Add(r.transform); r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }
            foreach (var t in all) t.SetParent(it.Leaf, true); var c = go.AddComponent<BoxCollider>(); c.size = new Vector3(d.W, d.H, 0.075f); c.center = new Vector3(-d.W / 2, d.H / 2, 0);
        }

        private Material Clear(int tint, float alpha) { var m = new Material(Paint.Of("glass", tint, false)) { hideFlags = HideFlags.DontSave }; var c = m.GetColor("_BaseColor"); c.a = alpha; m.SetColor("_BaseColor", c); _own.Add(m); return m; }
        private static Vector2[] Cut(params float[] v) { var c = new Vector2[v.Length / 2]; for (int i = 0; i < c.Length; i++) c[i] = new Vector2(v[i * 2], v[i * 2 + 1]); return c; }
        private Mesh Turned(string name, Vector2[] cut, int sides, params int[] dye) { var kit = new MeshKit(); kit.Lathe(Vector3.zero, Quaternion.identity, cut, sides, dye); var m = kit.Bake(name); _own.Add(m); return m; }

        /// <summary>Galão de boca para baixo, a água dentro dele e a poça, que só aparece quando vaza.</summary>
        private void Fill(Item it)
        {
            float a = it.Of.Of.WaterLow, b = it.Of.Of.WaterHigh;
            var jug = Turned("galão", Cut(0.05f, 1.02f, 0.055f, a - 0.012f, 0.118f, a + 0.004f, JugR, a + 0.026f, JugR, 1.14f, 0.13f, 1.148f, JugR, 1.156f, JugR, 1.23f, 0.13f, 1.238f, JugR, 1.246f, JugR, 1.32f, 0.13f, 1.328f, JugR, 1.336f, JugR, b, 0.122f, b + 0.024f, 0, b + 0.028f), 24, 0xffffff);
            var water = Turned("água", Cut(0, 0, 0.11f, 0, 0.127f, 0.05f, 0.127f, 1, 0, 1), 20, 0xffffff); var shell = MeshKit.Show("galão", it.Whole, jug, Clear(0x8fc4e6, 0.3f)); it.Jug = shell.gameObject;
            // Duas peças transparentes no mesmo lugar: a água é desenhada antes.
            var inside = MeshKit.Show("água", it.Whole, water, Clear(0x4f9ccc, 0.5f), false); inside.sortingOrder = -1; it.Water = inside.transform; it.Water.localPosition = Vector3.up * a; it.Water.localScale = new Vector3(1, b - a, 1);
            if (it.Whole.TryGetComponent<LODGroup>(out var lod)) { var l = lod.GetLODs(); for (int i = 0; i < l.Length; i++) { var r = new List<Renderer>(l[i].renderers) { shell, inside }; l[i].renderers = r.ToArray(); } lod.SetLODs(l); }
            var kit = new Mesh { name = "poça" }; _own.Add(kit); const int n = 40; var pos = new Vector3[n + 1]; var nor = new Vector3[n + 1]; var uv = new Vector2[n + 1]; var idx = new int[n * 3]; nor[0] = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2 / n, r = 0.84f + 0.09f * Mathf.Sin(t * 2 + 0.7f) + 0.05f * Mathf.Sin(t * 3 + 2) + 0.03f * Mathf.Sin(t * 5 + 1); pos[i + 1] = uv[i + 1] = default; pos[i + 1] = new Vector3(Mathf.Sin(t) * r, 0, Mathf.Cos(t) * r);
                uv[i + 1] = new Vector2(pos[i + 1].x, pos[i + 1].z); nor[i + 1] = Vector3.up; idx[i * 3] = 0; idx[i * 3 + 1] = i + 1; idx[i * 3 + 2] = (i + 1) % n + 1;
            }
            kit.vertices = pos; kit.normals = nor; kit.uv = uv; kit.triangles = idx; kit.RecalculateTangents(); it.Pool = MeshKit.Show("poça", transform, kit, Clear(0x2c3438, 0.4f), false).transform; it.Pool.gameObject.SetActive(false);
            it.Jet = MeshKit.Show("jato", transform, Stream(), Clear(0xbfd6e2, 0.55f), false).transform; it.Jet.gameObject.SetActive(false);
        }

        /// <summary>Fio de água em parábola, de (0, 0, 0) a (0, -1, 1): a escala dá o alcance e a queda.</summary>
        private Mesh Stream()
        {
            const int rows = 12, sides = 6; var pos = new List<Vector3>(); var nor = new List<Vector3>(); var idx = new List<int>();
            for (int i = 0; i <= rows; i++) for (int k = 0; k < sides; k++)
            {
                float u = i / (float)rows, a = k * Mathf.PI * 2 / sides, r = 0.006f + 0.005f * u; var along = new Vector3(0, -2 * u, 1).normalized; var o = Vector3.right * Mathf.Cos(a) + Vector3.Cross(along, Vector3.right) * Mathf.Sin(a);
                pos.Add(new Vector3(0, -u * u, u) + o * r); nor.Add(o); if (i == rows) continue; int p = i * sides + k, q = i * sides + (k + 1) % sides; idx.AddRange(new[] { p, q, p + sides, q, q + sides, p + sides });
            }
            var m = new Mesh { name = "jato" }; _own.Add(m); m.SetVertices(pos); m.SetNormals(nor); m.SetTriangles(idx, 0); return m;
        }

        /// <summary>Latas de reserva, uma por lugar que o Core numera.</summary>
        private void Tins()
        {
            // A folha é a de uma máquina da fase, que já está na memória: as duas guardam os rótulos no mesmo lugar. Apagada: fora da vitrine a lata não brilha.
            Material mat = null; foreach (var it in _items) if (it.Whole != null && it.Whole.name.StartsWith("vending")) { mat = Dark(it.Whole.GetComponentInChildren<Renderer>().sharedMaterial); break; }
            var looks = Array.ConvertAll(new[] { "can_cola", "can_limao", "can_guarana", "can_uva" }, ArtLibrary.Prop); if (Array.Exists(looks, x => x == null)) return; _cans = new Rigidbody[Reaction.MaxCans];
            for (int i = 0; i < _cans.Length; i++)
            {
                var go = Instantiate(looks[i % looks.Length], transform); go.name = "lata"; go.layer = Layer; go.SetActive(false); var c = go.AddComponent<CapsuleCollider>(); c.radius = CanR; c.height = CanH;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat != null ? mat : Dark(r.sharedMaterial);
                var b = _cans[i] = go.AddComponent<Rigidbody>(); b.mass = 0.35f; b.interpolation = RigidbodyInterpolation.Interpolate; b.maxDepenetrationVelocity = 2; b.angularDamping = 0.8f; b.linearDamping = 0.08f;
            }
        }

        // ---------------------------------------------------------------- eventos

        private static float R(float a, float b) => UnityEngine.Random.Range(a, b);

        /// <summary>Evento já em coordenadas do Unity.</summary>
        public void On(GadgetHit e)
        {
            var it = _items[e.Gadget]; if (it.Whole == null) return; Vector3 at = Map.E(e.P), dir = Map.E(e.Dir); var g = it.Of;
            switch (e.Turn)
            {
                case GadgetTurn.Worn: it.Next = 0; if (g.Of.Power) _fx.Spark(at); break;
                case GadgetTurn.Broke: Break(it, at, dir); break;
                case GadgetTurn.Can: if (_cans != null) Drop(_cans[e.Can % _cans.Length], it.Whole, at, dir); break;
                case GadgetTurn.Leak:
                {
                    // A caixa do móvel é mais larga que o galão: o furo volta para a parede dele, do lado de onde veio o tiro.
                    var o = new Vector3(-dir.x, 0, -dir.z); it.Out = o.sqrMagnitude > 0.01f ? o.normalized : it.Whole.forward; var foot = it.Whole.position; it.Hole = new Vector3(foot.x, at.y, foot.z) + it.Out * JugR; if (!it.Pool.gameObject.activeSelf) Wet(it, it.Out * 0.4f); _fx.Water(it.Hole, it.Out * 1.6f, 0.7f, 12); break;
                }
            }
        }

        private void Break(Item it, Vector3 at, Vector3 dir)
        {
            var g = it.Of; var t = it.Whole; Vector3 size = Map.E(g.Half) * 2; size.x = Mathf.Abs(size.x); var mid = t.position + Vector3.up * size.y / 2;
            if (g.Of.Power) { _fx.Spark(at); it.Arc = 1.6f; }
            if (g.Of.Of == SurfaceKind.Glass) _fx.GlassBreak(mid + t.forward * size.z * 0.4f, t.right * size.x * 0.9f, Vector3.up * size.y * 0.7f, dir); else if (!g.Of.Water) _fx.Break(at, t.rotation, size * 0.3f, dir, g.Of.Of, new Color(0.55f, 0.56f, 0.56f), 0.35f);
            if (g.Of.Water)
            {
                it.Jug.SetActive(false); it.Water.gameObject.SetActive(false); if (!it.Pool.gameObject.activeSelf) Wet(it, t.forward * 0.3f); var o = t.position + Vector3.up * 1.2f; _fx.Water(o, dir * 1.2f, 1.7f, 70); _fx.Break(o, t.rotation, Vector3.one * 0.26f, dir, SurfaceKind.Glass, new Color(0.45f, 0.62f, 0.72f), 0.6f);
            }
            if (it.Broken == null) return; if (it.Leaf != null) foreach (Transform c in it.Leaf) c.gameObject.SetActive(false);
            it.Whole.gameObject.SetActive(false); it.Broken.gameObject.SetActive(true);
        }

        private void Wet(Item it, Vector3 away)
        {
            var p = it.Whole.position + away; float y = Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 0.6f, Stage.Solid | 1 << Debris.Floor, QueryTriggerInteraction.Ignore) ? hit.point.y : p.y;
            it.Pool.position = new Vector3(p.x, y + 0.005f, p.z); it.Pool.localScale = Vector3.one * 0.05f; it.Pool.gameObject.SetActive(true);
        }

        private static void Drop(Rigidbody b, Transform from, Vector3 at, Vector3 dir)
        {
            at += from.right * R(-0.2f, 0.2f) + Vector3.up * R(0, 0.16f); var turn = from.rotation * Quaternion.Euler(R(-20, 20), R(-25, 25), 90); b.gameObject.SetActive(true); b.transform.SetPositionAndRotation(at, turn); b.position = at; b.rotation = turn;
            b.linearVelocity = from.forward * R(0.9f, 2) + from.right * R(-0.7f, 0.7f) + Vector3.up * R(0, 0.7f) + new Vector3(dir.x, 0, dir.z) * 0.2f; b.angularVelocity = UnityEngine.Random.insideUnitSphere * 9; b.WakeUp();
        }

        /// <summary>Explosão empurra as latas que já estão no chão.</summary>
        public void Blast(Vector3 at)
        {
            if (_cans == null) return; foreach (var b in _cans) { if (!b.gameObject.activeSelf) continue; var d = b.position - at; float r = d.magnitude; if (r < 6) b.AddForce((d / Mathf.Max(r, 0.2f) + Vector3.up * 0.7f) * (7 * (1 - r / 6)), ForceMode.VelocityChange); }
        }

        /// <summary>Furo na malha desenhada, no caminho de um tiro que acabou em `end`. A bala para na caixa do banco, um pouco antes dele: aí a faísca já saiu, e só falta a marca.</summary>
        public void Pierce(Vector3 end, Vector3 dir, float far, bool player)
        {
            if (_shells.Count == 0 || !Physics.Raycast(end - dir * far, dir, out var h, far + 0.6f, 1 << Skin) || !_shells.TryGetValue(h.collider.transform, out var s)) return;
            var l = Quaternion.Inverse(s.Host.rotation) * (end - s.Host.position); bool held = Mathf.Abs(l.x) < s.Half.x + 0.05f && Mathf.Abs(l.z) < s.Half.z + 0.05f && l.y > -0.05f && l.y < s.Half.y * 2 + 0.05f, past = h.distance > far; if (past && !held) return;
            if (past || held && far - h.distance < 0.05f) _fx.Dent(h.point, h.normal, s.Of, s.Host); else _fx.Impact(h.point, h.normal, s.Of, player ? dir : default, host: s.Host);
        }

        /// <summary>A folha que leva a marca do tiro; nulo se o colisor não é de uma.</summary>
        public Transform Host(Collider c) { foreach (var it in _items) if (it.Leaf != null && c.transform == it.Leaf) return it.Leaf; return null; }

        // ---------------------------------------------------------------- quadro

        public void Tick(float dt)
        {
            foreach (var it in _items)
            {
                var g = it.Of; if (it.Whole == null) continue;
                if (it.Leaf != null && it.At != g.Door.At) { it.At = g.Door.At; it.Leaf.rotation = Map.Turn(Fixtures.Angle(g.Door.Leaves[0].Def, g.Door)); }
                if (it.Arc > 0) { it.Arc -= dt; if (UnityEngine.Random.value < dt * 6) _fx.Spark(it.Whole.TransformPoint(new Vector3(R(-0.5f, 0.5f) * g.Half.X, g.Half.Y * R(0.7f, 1.3f), g.Half.Z))); }
                if (g.Worn && !g.Broken && it.Lit.Count > 0 && (it.Next -= dt) <= 0)
                {
                    bool dark = !it.Dark && !RenderQuality.Reduce; it.Next = dark ? R(0.04f, 0.18f) : UnityEngine.Random.value < 0.5f ? R(0.03f, 0.12f) : R(0.5f, 2.4f);
                    if (dark != it.Dark) { it.Dark = dark; foreach (var (draw, on, off) in it.Lit) draw.sharedMaterials = dark ? off : on; }
                }
                if (it.Pool == null || !it.Pool.gameObject.activeSelf) continue;
                if (it.Jet.gameObject.activeSelf != g.Leaking) it.Jet.gameObject.SetActive(g.Leaking);
                if (g.Leaking)
                {
                    float push = Mathf.Sqrt(g.Level - g.Hole), speed = 0.4f + 0.65f * push, fall = Mathf.Max(0.1f, it.Hole.y - it.Pool.position.y); var run = it.Out * (speed * Mathf.Sqrt(2 * fall / 9.81f));
                    it.Jet.SetPositionAndRotation(it.Hole, Quaternion.LookRotation(it.Out)); it.Jet.localScale = new Vector3(R(0.8f, 1.2f), fall, run.magnitude);
                    _fx.Water(it.Hole, it.Out * speed, 0.08f, dt * (20 + 30 * push)); _fx.Water(it.Hole + run + Vector3.down * (fall - 0.03f), Vector3.up * 0.9f, 0.5f, dt * 40);
                }
                float y = Mathf.Max(0.001f, g.Level); if (!g.Broken) it.Water.localScale = new Vector3(1, (g.Of.WaterHigh - g.Of.WaterLow) * y, 1);
                it.Spilt = Mathf.Lerp(it.Spilt, Mathf.Sqrt(Mathf.Clamp01(1 - g.Level)), 1 - Mathf.Exp(-1.4f * dt)); it.Pool.localScale = Vector3.one * Mathf.Max(0.05f, PoolR * it.Spilt);
            }
            if (_cans != null) foreach (var b in _cans) if (b.gameObject.activeSelf && b.position.y < transform.position.y - 60) b.gameObject.SetActive(false);
        }
    }
}
