using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Editor.Art
{
    /// <summary>Materiais e prefabs em Art/Resources/Art, a partir dos manifestos. Pode rodar de novo: atualiza no mesmo lugar.</summary>
    public static class ArtBuilder
    {
        private const string Res = ArtManifest.Root + "/Resources/Art", Mats = ArtManifest.Root + "/Materials";

        [MenuItem("Deadlock/Arte/Montar o Galpão 12")]
        public static void BuildAll()
        {
            var plan = ArtTextures.Plan(); foreach (var u in plan) ArtTextures.Apply(u);
            Debug.Log($"{Surfaces()}\n{Props()}\n{Built()}\n{Weapons()}");
        }

        // ---------------------------------------------------------------- materiais
        private static Texture2D Tex(string folder, string file) => string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtManifest.Root}/Textures/{folder}/{file}");

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Cria ou atualiza, mantendo o GUID.</summary>
        private static Material Material(string path, string shader, System.Action<Material> set)
        {
            var s = Shader.Find(shader); if (s == null) throw new System.InvalidOperationException("shader ausente: " + shader);
            var m = new Material(s) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = true };
            set(m);
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old == null) { Folder(Path.GetDirectoryName(path).Replace('\\', '/')); AssetDatabase.CreateAsset(m, path); old = m; }
            else { old.shader = s; old.CopyPropertiesFromMaterial(m); old.enableInstancing = true; EditorUtility.SetDirty(old); Object.DestroyImmediate(m); }
            AssetDatabase.SaveAssetIfDirty(old); return old;
        }

        private static void Maps(Material m, Texture2D c, Texture2D n, Texture2D mask, float bump)
        {
            if (c) m.SetTexture("_BaseMap", c);
            if (n) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
            if (mask) { m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        }

        private static void Emit(Material m, Color linear, Texture2D map = null)
        {
            m.SetColor("_EmissionColor", linear.gamma); m.EnableKeyword("_EMISSION");
            if (map) m.SetTexture("_EmissionMap", map);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        private static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        private static readonly HashSet<string> Large = new HashSet<string> { "concreteFloor", "concreteWorn", "asphalt", "pavers", "gravel", "grass", "soil", "concrete", "concreteDark", "plaster", "plasterClean", "plasterBlue", "plasterOchre", "brick", "brickPale", "brickPainted", "stone" }; // chapa com relevo de verdade fica fora: o recorte deslocado desencontra as ondas
        private static readonly Dictionary<string, float> Rusty = new Dictionary<string, float> { { "container", 1 }, { "rustSteel", 0.8f }, { "sheet", 0.5f }, { "factory", 0.5f } };

        public static Material Surface(ArtManifest.Surface d)
        {
            string path = $"{Res}/Surfaces/{d.id}.mat";
            if (d.alpha > 0)
                return Material(path, "Deadlock/Glass", m => { var c = Rgb(d.tint); c.a = d.alpha; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 1 - d.rough); });
            return Material(path, "Deadlock/Surface", m =>
            {
                m.SetColor("_BaseColor", Rgb(d.tint)); m.SetFloat("_Tile", d.tile);
                bool textured = !string.IsNullOrEmpty(d.c);
                if (textured) Maps(m, Tex("Surfaces", d.c), Tex("Surfaces", d.n), Tex("Surfaces", d.m), d.bump);
                else { m.SetFloat("_Metallic", d.metal); m.SetFloat("_Smoothness", 1 - d.rough); }
                if (d.emissive > 0) Emit(m, Rgb(d.tint).linear * d.emissive);
                // wearOf() de src/data/materials.ts.
                bool bare = textured ? d.metal != 1 && d.metal > 0 : d.metal > 0;
                var w = d.hasWear && d.wear.Length == 3 ? new Vector3(d.wear[0], d.wear[1], d.wear[2])
                    : !textured ? new Vector3(0.35f, 0.45f, 0.5f) : bare ? new Vector3(0.6f, 0.7f, 0.9f) : new Vector3(0.6f, 0.7f, 0);
                if (d.emissive > 0) w = Vector3.zero;
                m.SetVector("_Wear", new Vector4(w.x, w.y, w.z, bare ? 1 : 0));
                m.SetFloat("_WetResponse", bare ? 0.5f : 1);
                // Neve: o molde da foto escurece demais a sombra, e mancha marrom de desgaste não combina.
                if (d.id.StartsWith("snow")) { m.SetFloat("_Snow", 1); m.EnableKeyword("_SNOW"); m.SetFloat("_OcclusionStrength", 0.4f); if (d.c.StartsWith("snow")) m.SetVector("_Wear", new Vector4(0.12f, 0.1f, 0, 0)); }
                if (Rusty.TryGetValue(d.id, out float rust)) { m.SetFloat("_Rust", rust); m.SetFloat("_MetalScale", 0.2f); } // tinta não reflete como metal: na sombra ficava preta
                if (Large.Contains(d.id)) { m.SetFloat("_Breakup", 1); m.EnableKeyword("_BREAKUP"); }
            });
        }

        public static string Surfaces()
        {
            var all = ArtManifest.ReadSurfaces(); var ids = ArtManifest.UsedSurfaces(); var missing = new List<string>();
            foreach (var id in ids) if (all.TryGetValue(id, out var d)) Surface(d); else missing.Add(id);
            return $"superfícies {ids.Length - missing.Count}, sem manifesto: [{string.Join(" ", missing)}]";
        }

        private static Material PropMaterial(string folder, string path, ArtManifest.Mat d, bool leafSway)
        {
            var color = d.color != null && d.color.Length == 4 ? new Color(d.color[0], d.color[1], d.color[2], d.color[3]) : Color.white;
            if (d.kind == "glass")
                return Material(path, "Deadlock/Glass", m => { var c = color; if (c.a > 0.9f) c.a = 0.22f; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", Mathf.Clamp(1 - d.rough * 0.5f, 0.6f, 0.95f)); if (Tex(folder, d.c)) m.SetTexture("_BaseMap", Tex(folder, d.c)); });
            bool clip = d.kind == "clip", leaf = clip && d.leaf;
            return Material(path, leaf || d.wood ? "Deadlock/Foliage" : "Deadlock/Surface", m =>
            {
                m.SetColor("_BaseColor", color); m.SetFloat("_Tile", 1);
                var mask = Tex(folder, d.m);
                Maps(m, Tex(folder, d.c), Tex(folder, d.n), mask, d.bump);
                if (d.kind == "darkglass") { m.SetColor("_BaseColor", new Color(0.09f, 0.11f, 0.13f)); m.SetFloat("_Metallic", 0.3f); m.SetFloat("_Smoothness", 0.9f); }
                else if (!mask) { m.SetFloat("_Metallic", d.metal); m.SetFloat("_Smoothness", 1 - d.rough); }
                if (clip)
                {
                    m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", d.cutoff); m.SetFloat("_Cull", d.twoSided ? 0 : 2);
                    m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest;
                }
                if (leaf || d.wood) m.SetFloat("_WindAmount", leafSway ? 0.6f : 0.25f);
                // Folha com neve pintada: a luz atravessando soma verde-amarelo e deixaria a neve verde-menta.
                if (leaf && d.trans >= 0) m.SetFloat("_Translucency", d.trans);
                // Tronco de árvore: balança junto com a copa, sem luz atravessando.
                if (d.wood) { m.SetFloat("_Translucency", 0); m.SetFloat("_LeafCard", 0); m.SetFloat("_AlphaClip", 0); m.DisableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 2); m.SetOverrideTag("RenderType", "Opaque"); m.renderQueue = (int)RenderQueue.Geometry; }
                if (d.emit != null && d.emit.Length >= 3) Emit(m, new Color(d.emit[0], d.emit[1], d.emit[2]).linear * d.glow);
                else if (!string.IsNullOrEmpty(d.e)) Emit(m, Color.white * d.glow, Tex(folder, d.e));
                m.SetFloat("_WetResponse", d.metal > 0.5f && !mask ? 0.5f : 1);
            });
        }

        // ---------------------------------------------------------------- prefabs
        private static readonly Regex Lod = new Regex(@"(?:^|_)[Ll][Oo][Dd](\d)");

        private static GameObject Model(string path)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { AssetDatabase.ImportAsset(path); src = AssetDatabase.LoadAssetAtPath<GameObject>(path); }
            if (src == null) throw new System.InvalidOperationException("modelo não importado: " + path);
            return src;
        }

        private static int Level(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent) { var m = Lod.Match(t.name); if (m.Success) return m.Groups[1].Value[0] - '0'; }
            return 0;
        }

        /// <summary>Instancia o modelo sob uma raiz com o nome do id, troca os materiais pelo nome e grava.</summary>
        private static void Prefab(string path, string model, System.Func<string, Material> material, bool group, bool flatten)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var copy = Object.Instantiate(Model(model), root.transform); copy.name = "model";
                // Armas: as peças ficam filhas diretas do prefab, sem o embrulho do importador.
                // Modelo de um nó só vem sem embrulho: a própria raiz é a peça.
                if (flatten && copy.GetComponent<MeshFilter>() != null) copy.name = root.name;
                else if (flatten) { while (copy.transform.childCount > 0) copy.transform.GetChild(0).SetParent(root.transform, false); Object.DestroyImmediate(copy); }
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var r in renderers) r.sharedMaterials = r.sharedMaterials.Select(m => material(m ? m.name : "")).ToArray();
                if (group)
                {
                    var levels = renderers.GroupBy(r => Level(r.transform, root.transform)).OrderBy(g => g.Key).Select(g => g.ToArray()).ToList();
                    if (levels.Count > 1)
                    {
                        var lod = root.AddComponent<LODGroup>();
                        // Quatro níveis só nas árvores: o último é a imagem plana, com passagem esmaecida.
                        float[] at = levels.Count == 4 ? new[] { 0.32f, 0.16f, 0.07f, 0.006f } : levels.Count == 2 ? new[] { 0.12f, 0.006f } : new[] { 0.25f, 0.08f, root.name.StartsWith("rubble_bits") || root.name.StartsWith("rubble_foot") ? 0.025f : 0.006f }; // resto miúdo some de longe
                        // O GPU Resident Drawer ignora animateCrossFading: a passagem é pela faixa de cada nível.
                        lod.SetLODs(levels.Select((l, i) => new LOD(at[Mathf.Min(i, at.Length - 1)], l.Cast<Renderer>().ToArray()) { fadeTransitionWidth = levels.Count == 4 ? 0.15f : 0f }).ToArray());
                        if (levels.Count == 4) { lod.fadeMode = LODFadeMode.CrossFade; lod.animateCrossFading = false; }
                        lod.RecalculateBounds();
                    }
                }
                Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static System.Func<string, Material> ByName(string owner, Dictionary<string, Material> map) => n =>
            map.TryGetValue(n, out var m) ? m : throw new System.InvalidOperationException($"{owner}: material sem manifesto: {n}");

        public static string Props() => Props(ArtManifest.ReadArena().props.Select(p => p.id).ToArray());

        /// <summary>Só os objetos pedidos, para um mapa novo não regravar os dos outros.</summary>
        public static string Props(string[] ids)
        {
            var made = new Dictionary<string, Material>();
            foreach (var id in ids)
            {
                var p = ArtManifest.ReadProp(id); bool sway = id.StartsWith("tree") || id.StartsWith("bush") || id.StartsWith("shrub") || id.StartsWith("palm") || id == "bamboo" || id == "banana";
                var map = new Dictionary<string, Material>();
                foreach (var d in p.materials)
                {
                    if (!made.TryGetValue(d.name, out var m)) made[d.name] = m = PropMaterial("Props", $"{Mats}/Props/{d.name}.mat", d, sway);
                    map[d.name] = m;
                }
                Prefab($"{Res}/Props/{id}.prefab", $"{ArtManifest.Root}/Models/Props/{id}.glb", ByName(id, map), p.tris0 > 500, false);
            }
            return $"objetos {ids.Length}, materiais {made.Count}";
        }

        /// <summary>"superfície#rrggbb": a tinta do sólido multiplica a da superfície, como na web.</summary>
        private static Material Tinted(string slot, Dictionary<string, ArtManifest.Surface> surfaces)
        {
            var parts = slot.Split('#'); var d = surfaces[parts[0]]; var basic = AssetDatabase.LoadAssetAtPath<Material>($"{Res}/Surfaces/{d.id}.mat");
            if (basic == null) basic = Surface(d);
            if (parts[1] == "ffffff") return basic;
            var tint = (Rgb(d.tint).linear * Rgb(System.Convert.ToInt32(parts[1], 16)).linear).gamma; tint.a = 1;
            return Material($"{Mats}/Built/{d.id}_{parts[1]}.mat", "Deadlock/Surface", m => { m.CopyPropertiesFromMaterial(basic); m.SetColor("_BaseColor", tint); });
        }

        public static string Built() => Built((string)null);

        /// <summary>Só o construído pedido, ou a pasta terminada em barra (nulo: todos), para refazer um sem regravar os outros.</summary>
        public static string Built(string only)
        {
            var surfaces = ArtManifest.ReadSurfaces(); var cache = new Dictionary<string, Material>(); int n = 0;
            foreach (var b in ArtManifest.ReadBuilt())
            {
                if (only != null && b.id != only && !(only.EndsWith("/") && b.id.StartsWith(only))) continue;
                var map = new Dictionary<string, Material>();
                foreach (var slot in b.materials) { if (!cache.TryGetValue(slot, out var m)) cache[slot] = m = Tinted(slot, surfaces); map[slot] = m; }
                if (b.maps != null) foreach (var d in b.maps) map[d.name] = PropMaterial("Props", $"{Mats}/Built/{d.name}.mat", d, false);
                bool item = b.id == "bomb" || b.id == "kit" || b.id.StartsWith("attachments");
                Prefab($"{Res}/{(item ? "Items" : "Props")}/{b.id}.prefab", $"{ArtManifest.Root}/{b.model}", ByName(b.id, map), b.levels > 1 && b.tris[0] > 500, item); n++;
            }
            return $"construídos {n}, materiais {cache.Count}";
        }

        public static string Weapons() => Weapons((string[])null);

        /// <summary>Só as armas pedidas, nas duas versões (nulo: todas e os itens).</summary>
        public static string Weapons(string[] only)
        {
            var cache = new Dictionary<string, Material>(); int n = 0;
            foreach (var w in ArtManifest.ReadWeapons())
            {
                if (only != null && !(w.folder.StartsWith("Weapons") && only.Contains(w.id))) continue;
                string name = w.id.Split('/').Last(); var map = new Dictionary<string, Material>();
                foreach (var d in w.materials)
                {
                    string key = $"{name}_{d.name}";
                    if (!cache.TryGetValue(key, out var m)) cache[key] = m = PropMaterial("Weapons", $"{Mats}/Weapons/{key}.mat", d, false);
                    map[d.name] = m;
                }
                // Primeira pessoa e braços sempre de perto: sem LOD.
                Prefab($"{Res}/{w.folder}/{w.id}.prefab", $"{ArtManifest.Root}/{w.model}", ByName(w.id, map), w.folder == "WeaponsWorld" || (w.folder == "Items" && w.id != "arms"), true); n++;
            }
            return $"armas e itens {n}, materiais {cache.Count}";
        }
    }
}
