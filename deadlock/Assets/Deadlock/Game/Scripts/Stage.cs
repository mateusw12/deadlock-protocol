using System;
using System.Collections;
using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// Monta um LevelDef: sólidos em malhas por região, material e tinta; objetos, luzes e colisores que só servem a efeito, som e pé de personagem.
    /// Quem decide tiro e passo é a física do Core.
    /// </summary>
    public sealed class Stage : MonoBehaviour
    {
        private const float Region = 24;
        /// <summary>Camadas do cenário. Só ele tem colisor.</summary>
        public static readonly LayerMask Solid = 1;

        public LevelDef Level { get; private set; }
        /// <summary>Objeto de cena de cada item de Level.Props; nulo se não existe.</summary>
        public Transform[] Props { get; private set; }
        /// <summary>Desenho de um item de Level.Models; nulo se não há modelo.</summary>
        public Transform Model(int i) => _models[i];
        public Bounds Bounds { get; private set; }
        /// <summary>Luzes de cada item de Level.Lights.</summary>
        public Light[] Lamps { get; private set; }
        public int Missing { get; private set; }
        /// <summary>Apaga a sombra de contato do objeto; só dos que andam ou quebram.</summary>
        internal readonly Dictionary<int, Action> Shades = new Dictionary<int, Action>();
        public void Unstick(int prop) { if (Shades.TryGetValue(prop, out var wipe)) { Shades.Remove(prop); wipe(); } }

        private readonly List<Mesh> _meshes = new List<Mesh>(); private List<Solid> _drawn; private Bounce _bounce; private Transform[] _models; private GameObject[] _pickups; private Mirrors _mirrors; private readonly HashSet<string> _warned = new HashSet<string>();

        public static Stage Create(Transform parent, LevelDef level)
        {
            var go = new GameObject("Cenário " + level.Id); go.transform.SetParent(parent, false); var s = go.AddComponent<Stage>(); s.Level = level;
            Vector3 a = Map.P(level.BoundsMin), b = Map.P(level.BoundsMax); s.Bounds = new Bounds((a + b) / 2, new Vector3(Mathf.Abs(a.x - b.x), b.y - a.y, Mathf.Abs(b.z - a.z))); return s;
        }

        /// <summary>Uma etapa por quadro, para a tela de carregamento andar. Devolve o progresso, 0 a 1.</summary>
        public IEnumerator<float> Build()
        {
            bool snowy = Level.Solids.Exists(s => s.Visible && s.Mat == "snow" && s.S.X * s.S.Z > 60); Shader.SetGlobalFloat("_DL_Frost", snowy ? 1 : 0); // fase nevada: a neve assenta nas pedras das paredes
            _bounce = new Bounce(Level, Bounds); _models = new Transform[Level.Models.Count];
            for (int i = 0; i < _models.Length; i++) { var m = Level.Models[i]; _models[i] = Place(m, "Modelo"); }
            yield return 0.1f;
            Solids(); yield return 0.3f;
            Colliders(); yield return 0.35f;
            Props = new Transform[Level.Props.Count];
            for (int i = 0; i < Props.Length; i++) { Props[i] = Place(Level.Props[i], "Objeto", true); if (i % 24 == 23) yield return 0.35f + 0.45f * i / Props.Length; }
            if (snowy) Frost(); Lights(); Pickups(); yield return 0.85f;
            Backdrop.Build(this, _meshes); yield return 0.87f;
            Physics.SyncTransforms(); var dirt = Grime.Build(this, _meshes); while (dirt.MoveNext()) yield return 0.9f;
            while (!_bounce.Ready) yield return 0.93f; _bounce.Finish(); yield return 0.95f;
            Physics.SyncTransforms();
        }

        private void OnDestroy() { _bounce?.Free(); foreach (var m in _meshes) if (m != null) Destroy(m); }

        // ---------------------------------------------------------------- sólidos

        private void Solids()
        {
            _drawn = Planes.Apart(Level.Solids); var floors = MeshKit.Floors(Level); var bags = new Dictionary<(int, int, string, int, bool), MeshKit>(); var root = new GameObject("Sólidos").transform; root.SetParent(transform, false);
            int crate = 0, left = 0; var boxes = _drawn.FindAll(o => o.Mat == "container" && o.S.Y > 2 && o.Collider != SolidCollider.None);
            for (int i = 0; i < _drawn.Count; i++)
            {
                var s = _drawn[i]; if (!s.Visible || (s.Model >= 0 && _models[s.Model] != null)) continue;
                bool paint = Painted(s, out float y); if (paint) { s = s.Clone(); s.P = new Vec3(s.P.X, y, s.P.Z); s.S = new Vec3(s.S.X, 0, s.S.Z); s.CastShadow = false; }
                // Caixote: corpo e as doze ripas logo depois dele, na mesma ordem de LevelBuilder.Crate.
                bool body = s.Mat == "crateWood" && s.Shape == SolidShape.Box && Mathf.Min(s.S.X, s.S.Y, s.S.Z) > 0.4f; if (body) { crate = Mathf.RoundToInt(s.P.X * 37 + s.P.Y * 101 + s.P.Z * 53); left = 12; } bool board = !body && left > 0 && s.Mat == "crateFrame"; if (board) left--; else if (!body) left = 0;
                bool pole = s.Mat == "metalFlat" && s.Shape == SolidShape.Cyl && s.S.Y > 5 && s.S.X > 0.15f && s.S.X < 0.35f && s.Rx == 0 && s.Rz == 0; string surface = body || board ? "crate" : pole ? "rustSteel" : s.Mat;
                bool mix = Paint.Shared(surface, out _); var key = (Mathf.FloorToInt(s.P.X / Region), Mathf.FloorToInt(s.P.Z / Region), surface, mix ? -1 : s.Tint, s.CastShadow);
                if (!bags.TryGetValue(key, out var kit)) bags[key] = kit = new MeshKit(); if (mix) kit.Tint = s.Tint;
                if (body || board) { kit.Crate(s, crate, body ? -1 : 11 - left, floors); continue; }
                if (pole) { kit.Pole(s, i); continue; }
                kit.Add(s, i, floors, paint, !paint && s.Mat == "flat" && Mathf.Min(s.S.X, s.S.Z) < 0.013f && s.Ry == 0 && boxes.Exists(o => Mathf.Abs(s.P.Y - o.P.Y) < o.S.Y / 2 && (s.S.X < s.S.Z ? Mathf.Abs(Mathf.Abs(s.P.X - o.P.X) - o.S.X / 2) < 0.01f && Mathf.Abs(s.P.Z - o.P.Z) < o.S.Z / 2 : Mathf.Abs(Mathf.Abs(s.P.Z - o.P.Z) - o.S.Z / 2) < 0.01f && Mathf.Abs(s.P.X - o.P.X) < o.S.X / 2)));
            }
            foreach (var kv in bags)
            {
                var (x, z, mat, tint, shadow) = kv.Key; var mesh = kv.Value.Bake(mat); _meshes.Add(mesh); bool glow = (Materials.Get(mat).Emissive ?? 0) > 0;
                MeshKit.Show($"{mat} {tint:x6} {x} {z}", root, mesh, tint < 0 && Paint.Shared(mat, out var all) ? all : Paint.Of(mat, tint), shadow && !glow).motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            }
        }

        /// <summary>
        /// Faixa, vaga e letra de piso: chapa lisa, fina e sem colisão sobre uma laje. Na web ela tem espessura; aqui vira tinta, só a face de cima rente ao apoio.
        /// Um quinto da altura original fica, para a tinta de cima não brigar com a de baixo.
        /// </summary>
        private bool Painted(Solid s, out float y)
        {
            y = 0; if (s.Mat != "flat" || s.Unlit || s.Shape != SolidShape.Box || s.Collider != SolidCollider.None || s.Rx != 0 || s.Rz != 0 || s.S.Y > 0.021f) return false;
            float top = s.P.Y + s.S.Y / 2, under = float.NegativeInfinity; bool wide = s.S.X >= s.S.Z; var along = Quaternion.Euler(0, s.Ry * Mathf.Rad2Deg, 0) * (wide ? new Vector3(s.S.X * 0.49f, 0, 0) : new Vector3(0, 0, s.S.Z * 0.49f));
            foreach (var o in _drawn)
            {
                float roof = o.P.Y + o.S.Y / 2; if (o == s || !o.Visible || o.Shape != SolidShape.Box || o.Rx != 0 || o.Rz != 0 || o.Mat == "flat" || roof <= under || roof > top + 1e-4f || roof < top - 0.07f) continue;
                for (int k = -1; k <= 1; k++) { var d = Quaternion.Euler(0, -o.Ry * Mathf.Rad2Deg, 0) * new Vector3(s.P.X + along.x * k - o.P.X, 0, s.P.Z + along.z * k - o.P.Z); if (Mathf.Abs(d.x) <= o.S.X / 2 && Mathf.Abs(d.z) <= o.S.Z / 2) { under = roof; break; } }
            }
            if (float.IsNegativeInfinity(under)) return false; y = under + 0.002f + (top - under) * 0.2f; return true;
        }

        private void Colliders()
        {
            var root = new GameObject("Colisores"); root.transform.SetParent(transform, false); var plain = new GameObject("Retos"); plain.transform.SetParent(root.transform, false);
            void Add(Vector3 at, Vector3 size, Quaternion turn)
            {
                if (turn == Quaternion.identity) { var b = plain.AddComponent<BoxCollider>(); b.center = at; b.size = size; return; }
                var go = new GameObject("c"); go.transform.SetParent(root.transform, false); go.transform.SetPositionAndRotation(at, turn); go.AddComponent<BoxCollider>().size = size;
            }
            foreach (var s in Level.Solids)
            {
                if (s.Collider != SolidCollider.World) continue; var size = new Vector3(s.S.X, s.S.Y, s.S.Z); if (s.Shape == SolidShape.Cyl) size = new Vector3(s.S.X * 0.88f, s.S.Y, s.S.X * 0.88f);
                Add(Map.P(s.P), size, Map.Euler(s.Rx, s.Ry, s.Rz));
            }
            foreach (var p in Level.Props)
            {
                var info = Core.Props.Get(p.Id); if (info.Collider == SolidCollider.None || info.Mass > 0) continue; float k = info.Shrink * p.Scale; var size = new Vector3(info.Size.X * k, info.Size.Y * p.Scale, info.Size.Z * k);
                Add(Map.P(p.P) + Vector3.up * size.y / 2, size, Map.Turn(p.Ry));
            }
            // Piso de enfeite fica acima da laje e não tem colisão nas regras: só os pedaços de objeto quebrado o sentem, para não pararem afundados nele.
            foreach (var s in Level.Solids)
            {
                if (s.Collider != SolidCollider.None || !s.Visible || s.Shape != SolidShape.Box || s.Rx != 0 || s.Rz != 0 || s.S.Y > 0.2f || s.S.X < 1 || s.S.Z < 1 || Painted(s, out _)) continue;
                var go = new GameObject("piso") { layer = Debris.Floor }; go.transform.SetParent(root.transform, false); go.transform.SetPositionAndRotation(Map.P(s.P), Map.Euler(0, s.Ry, 0)); go.AddComponent<BoxCollider>().size = new Vector3(s.S.X, s.S.Y, s.S.Z);
            }
        }

        // ---------------------------------------------------------------- objetos

        /// <summary>Instancia um objeto; sem arte, uma caixa neutra do tamanho dele (`box`) ou nada.</summary>
        internal Transform Place(PropInstance p, string kind, bool box = false)
        {
            var prefab = ArtLibrary.Prop(p.Id); GameObject go;
            if (prefab != null) go = Instantiate(prefab, transform);
            else if ((go = CanisterKit.Of(p.Id, transform)) == null)
            {
                if (_warned.Add(p.Id)) { Missing++; Debug.LogWarning($"{kind} sem modelo: {p.Id}"); }
                if (!box || !Core.Props.Has(p.Id)) return null;
                var size = Core.Props.Get(p.Id).Size; var mesh = new MeshKit().Box(size.X, size.Y, size.Z, 0, size.Y / 2, 0).Bake(p.Id); _meshes.Add(mesh); go = MeshKit.Show(p.Id, transform, mesh, Paint.Neutral).gameObject;
            }
            go.name = p.Id; go.transform.SetPositionAndRotation(Map.P(p.P), Map.Turn(p.Ry)); go.transform.localScale = Vector3.one * p.Scale;
            if (Core.Props.Has(p.Id) ? !Core.Props.Get(p.Id).CastShadow : p.Id.StartsWith("rubble_bits") || p.Id.StartsWith("rubble_foot") || p.Id == "rubble_crater") foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            // Objeto pequeno no último nível de detalhe já é um ponto na tela: a sombra dele, uma vez por cascata, custa mais que o objeto.
            else if (go.TryGetComponent<LODGroup>(out var lod) && lod.lodCount > 2 && lod.size * p.Scale < 2.6f) foreach (var r in lod.GetLODs()[lod.lodCount - 1].renderers) if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
            // Peça fixa só se mexe na tela pela câmera; sem isto o passe de vetores desenha o cenário inteiro outra vez. Planta balança com o vento e continua nele.
            if (!Core.Props.Has(p.Id) || Core.Props.Get(p.Id).Mass <= 0) foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial == null || r.sharedMaterial.shader.name != "Deadlock/Foliage") r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            if (p.Id == "covered_car") Cover(go);
            return go.transform;
        }

        // Só o que fica parado. Segundo valor: quanto da cor vai para o cinza frio; boulder_b é pedra de deserto.
        private static readonly Dictionary<string, Vector4> Snowed = new Dictionary<string, Vector4> { { "boulder_b", new Vector4(1, 0.9f, 0, 0) }, { "boulder_c", new Vector4(1, 0, 0, 0) }, { "rock_a", new Vector4(1, 0, 0, 0) }, { "rock_b", new Vector4(1, 0, 0, 0) }, { "rock_c", new Vector4(1, 0, 0, 0) }, { "fallen_trunk", new Vector4(1, 0, 0, 0) }, { "tree_stump", new Vector4(1, 0, 0, 0) } };
        private static readonly Dictionary<(Material, Vector4), Material> _frosts = new Dictionary<(Material, Vector4), Material>();
        /// <summary>Fase nevada: pedras e troncos soltos trocam para a cópia do material com neve pousada, uma por material, para o lote continuar junto. Debaixo de teto fica só a cor fria.</summary>
        private void Frost()
        {
            Physics.SyncTransforms();
            for (int i = 0; i < Props.Length; i++)
            {
                var p = Level.Props[i]; if (Props[i] == null || !Snowed.TryGetValue(p.Id, out var look)) continue; if (Physics.Raycast(Map.P(p.P) + Vector3.up * (Core.Props.Get(p.Id).Size.Y * p.Scale + 0.2f), Vector3.up, 60, Solid)) look.x = 0;
                foreach (var r in Props[i].GetComponentsInChildren<Renderer>(true))
                {
                    var all = r.sharedMaterials;
                    for (int k = 0; k < all.Length; k++) if (all[k] != null && all[k].HasProperty("_Frost")) { if (!_frosts.TryGetValue((all[k], look), out var m) || m == null) { m = new Material(all[k]) { name = all[k].name + "#neve", hideFlags = HideFlags.DontSave }; m.SetVector("_Frost", look); _frosts[(all[k], look)] = m; } all[k] = m; }
                    r.sharedMaterials = all;
                }
            }
        }

        // A lona do modelo é quase preta; o ganho traz cada cor para o tom de uma lona de verdade.
        private static readonly Color[] Covers = { new Color(5, 5, 4.8f), new Color(1.8f, 3, 6), new Color(2.5f, 4.2f, 2), new Color(8, 6, 3.6f), new Color(6, 1.8f, 1.4f) };
        private static readonly Dictionary<(Material, int), Material> _covers = new Dictionary<(Material, int), Material>();
        private static void Cover(GameObject car)
        {
            var at = car.transform.position; int c = (Mathf.RoundToInt(at.x * 3) * 7 + Mathf.RoundToInt(at.z * 3) * 13 & 0x7fffffff) % Covers.Length;
            foreach (var r in car.GetComponentsInChildren<Renderer>())
            {
                var all = r.sharedMaterials;
                for (int i = 0; i < all.Length; i++) if (all[i] != null) { if (!_covers.TryGetValue((all[i], c), out var m) || m == null) { m = new Material(all[i]); m.SetColor("_BaseColor", Covers[c].gamma); _covers[(all[i], c)] = m; } all[i] = m; }
                r.sharedMaterials = all;
            }
        }

        private void Pickups()
        {
            // Sem modelo próprio: caixas do acervo, até a arte de cada um.
            _pickups = new GameObject[Level.Pickups.Count];
            for (int i = 0; i < _pickups.Length; i++)
            {
                var d = Level.Pickups[i]; var prefab = d.Kind == PickupKind.Armor ? ArtLibrary.Item("gear/shield") : ArtLibrary.Prop(d.Kind == PickupKind.Health ? "medical_box" : "ammo_crate"); if (prefab == null) continue;
                var go = Instantiate(prefab, transform); go.name = "Item " + d.Kind; go.transform.position = Map.P(d.P) + (d.Kind == PickupKind.Armor ? new Vector3(0, 0.06f, 0) : Vector3.zero); go.transform.rotation = d.Kind == PickupKind.Armor ? Quaternion.Euler(-90, i * 37, 0) : Quaternion.Euler(0, i * 37, 0);
                go.transform.localScale = Vector3.one * (d.Kind == PickupKind.Ammo ? 0.62f : d.Kind == PickupKind.Armor ? 0.6f : 0.8f); _pickups[i] = go;
            }
        }
        /// <summary>Lista vazia, nos modos em que tudo se compra: nenhum item no chão.</summary>
        public void ShowPickups(bool[] taken) { for (int i = 0; i < _pickups.Length; i++) { bool on = i < taken.Length && !taken[i]; if (_pickups[i] != null && _pickups[i].activeSelf != on) _pickups[i].SetActive(on); } }

        // ---------------------------------------------------------------- luzes

        private void Lights()
        {
            var root = new GameObject("Luzes").transform; root.SetParent(transform, false); Lamps = new Light[Level.Lights.Count];
            for (int i = 0; i < Lamps.Length; i++)
            {
                var d = Level.Lights[i]; var go = new GameObject("Luz"); go.transform.SetParent(root, false); go.transform.position = Map.P(d.P); var l = go.AddComponent<Light>();
                l.type = d.Spot ? LightType.Spot : LightType.Point; if (d.Spot) { var dir = Map.P(d.Dir); go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.normalized.y) > 0.99f ? Vector3.forward : Vector3.up); l.spotAngle = Mathf.Min(170, d.Angle * 2); l.innerSpotAngle = l.spotAngle * 0.45f; }
                // Candela da web dividida por pi: o URP não divide a reflexão difusa.
                l.color = Map.Rgb(d.Color); l.intensity = d.Intensity / Mathf.PI; l.range = d.Range;
                // A lâmpada para onde soma menos de 0,05 de luz: menos lâmpadas por ponto na tela. Os 5% devolvem o que o corte tira de perto; com 0,08 o Ícaro escurecia 10%. O rebote (Bounce) usa o alcance da fase.
                float far = Mathf.Sqrt(l.intensity / 0.05f); if (far < d.Range) { l.range = far; l.intensity *= 1.05f; }
                l.shadows = LightShadows.None; Lamps[i] = l;
            }
            LampShadows.Create(root.gameObject, Lamps);
        }

        /// <summary>Acende ou apaga as luzes de uma luminária.</summary>
        public void Light(Lamp lamp, bool on) { foreach (int i in lamp.Lights) Lamps[i].enabled = on; _mirrors?.Dim(); }

        /// <summary>Reflexo por sala: uma foto por quadro, com sol, céu e lâmpadas já no lugar e antes dos soldados.</summary>
        internal IEnumerable<bool> Reflect() { _mirrors = Mirrors.Create(this); yield return true; for (int i = 0; i < 90 && !_mirrors.Done; i++) yield return true; }
    }
}
