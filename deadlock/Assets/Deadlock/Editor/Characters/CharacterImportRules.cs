using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadlock.Characters;
using UnityEditor;
using UnityEngine;

namespace Deadlock.EditorTools
{
    /// <summary>Regras de importação de Characters/Models e montagem dos prefabs em Characters/Resources/Characters.</summary>
    public sealed class CharacterImportRules : AssetPostprocessor
    {
        private const string Models = "Assets/Deadlock/Characters/Models/", Mats = "Assets/Deadlock/Characters/Materials/", Prefabs = "Assets/Deadlock/Characters/Resources/Characters/", Outfits = Prefabs + "Outfits/";
        public override uint GetVersion() => 1;
        private bool Mine => assetPath.StartsWith(Models);

        private void OnPreprocessModel()
        {
            if (!Mine) return;
            var m = (ModelImporter)assetImporter; m.animationType = ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.optimizeGameObjects = false; m.importAnimation = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None; m.bakeAxisConversion = true; m.useFileScale = true; m.globalScale = 1; m.importBlendShapes = false; m.importCameras = m.importLights = m.importVisibility = false;
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.isReadable = false; m.meshCompression = ModelImporterMeshCompression.Off; m.optimizeMeshPolygons = m.optimizeMeshVertices = true; m.weldVertices = true; m.skinWeights = ModelImporterSkinWeights.Standard; m.addCollider = false;
        }

        private void OnPreprocessTexture()
        {
            if (!Mine && !assetPath.StartsWith(Outfits)) return;
            var t = (TextureImporter)assetImporter; bool normal = assetPath.EndsWith("_normal.png"), mask = assetPath.EndsWith("_mask.png");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !normal && !mask; t.mipmapEnabled = true; t.streamingMipmaps = true; t.anisoLevel = 4; t.wrapMode = TextureWrapMode.Clamp; t.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = mask ? 1024 : 2048, format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7, compressionQuality = 50 });
        }

        [MenuItem("Deadlock/Personagens/Montar prefabs")]
        public static void Build() => Debug.Log(BuildAll());

        /// <summary>Um material e um prefab por FBX. Pode rodar de novo a qualquer hora.</summary>
        public static string BuildAll()
        {
            var log = new List<string>(); Directory.CreateDirectory(Mats); Directory.CreateDirectory(Prefabs);
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Models.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), id = Path.GetFileNameWithoutExtension(path); var mat = Material(id); var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                    foreach (var a in o.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a);
                    var r = o.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(x => x.name).ToArray(); var g = o.GetComponent<LODGroup>(); if (g == null) g = o.AddComponent<LODGroup>();
                    foreach (var s in r) { s.sharedMaterial = mat; s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone4; s.skinnedMotionVectors = true; }
                    float[] cut = { 0.42f, 0.17f, 0.065f, 0.008f }; g.SetLODs(r.Select((s, i) => new LOD(cut[i], new Renderer[] { s })).ToArray()); g.fadeMode = LODFadeMode.None; g.RecalculateBounds();
                    if (o.GetComponent<CharacterRig>() == null) o.AddComponent<CharacterRig>();
                    PrefabUtility.SaveAsPrefabAsset(o, Prefabs + id + ".prefab"); log.Add($"{id}: {string.Join("/", r.Select(s => s.sharedMesh.triangles.Length / 3))} tri, altura {r[0].bounds.size.y:0.00}, {r[0].bones.Length} ossos");
                }
                finally { Object.DestroyImmediate(o); }
            }
            return log.Count == 0 ? "nenhum modelo em " + Models : string.Join("\n", log);
        }

        private static Material Material(string id)
        {
            string p = Mats + id + ".mat"; var sh = Shader.Find("Deadlock/Surface"); if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit"); var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh; Texture T(string k) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Models}{id}_{k}.png");
            m.SetTexture("_BaseMap", T("color")); m.SetColor("_BaseColor", Color.white); m.SetTexture("_BumpMap", T("normal")); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap", T("mask")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetTexture("_OcclusionMap", T("mask"));
            void F(string n, float v) { if (m.HasProperty(n)) m.SetFloat(n, v); }
            F("_Smoothness", 1); F("_Metallic", 1); F("_OcclusionStrength", 1); F("_Tile", 1); F("_WetResponse", 0.4f); if (m.HasProperty("_Wear")) m.SetVector("_Wear", Vector4.zero);
            m.enableInstancing = true; EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m;
        }
    }
}
