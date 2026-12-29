using UnityEditor;
using UnityEngine;

namespace Deadlock.Editor
{
    /// <summary>Regras de importação de Render/Textures.</summary>
    public sealed class RenderImporter : AssetPostprocessor
    {
        // Mude quando uma regra mudar: GraphicsSetup reimporta o que tiver o carimbo velho.
        private const string Stamp = "render 2";

        /// <summary>Reimporta as texturas da pasta que entraram com regra antiga. Devolve quantas.</summary>
        public static int Refresh(string folder)
        {
            int n = 0;
            foreach (var id in AssetDatabase.FindAssets("t:Texture", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(id); if (!(AssetImporter.GetAtPath(path) is TextureImporter t) || t.userData == Stamp) continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); n++;
            }
            return n;
        }

        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Deadlock/Render/")) assetImporter.userData = Stamp;
            if (assetPath.StartsWith("Assets/Deadlock/Render/Dev/Textures/")) { Demo(); return; }
            if (assetPath.Contains("/dl_plume_")) { Plume(); return; }
            if (!assetPath.StartsWith("Assets/Deadlock/Render/Textures/")) return;
            var t = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (name == "cloud3d")
            {
                // 64 fatias de 64 × 64, em 8 × 8.
                t.textureShape = TextureImporterShape.Texture3D;
                t.textureType = TextureImporterType.SingleChannel; t.textureCompression = TextureImporterCompression.Uncompressed;
                t.sRGBTexture = false; t.wrapMode = TextureWrapMode.Repeat; t.mipmapEnabled = false;
                var s = new TextureImporterSettings(); t.ReadTextureSettings(s);
                s.singleChannelComponent = TextureImporterSingleChannelComponent.Red; s.flipbookColumns = 8; s.flipbookRows = 8; t.SetTextureSettings(s);
            }
            else
            {
                // Folhas de luz, normal e forma são dados, não cor. Sempre inteiras na memória: aparecem de surpresa.
                t.sRGBTexture = name == "marks_a" || name == "grime" || name == "cracks"; t.alphaIsTransparency = false; t.streamingMipmaps = false; t.mipmapEnabled = true; t.anisoLevel = name == "grime" || name == "cracks" || name == "detail" ? 8 : 1; t.maxTextureSize = 2048;
                t.wrapMode = name == "noise" || name == "detail" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                var p = t.GetPlatformTextureSettings("Standalone"); p.overridden = true; p.maxTextureSize = 2048; p.format = TextureImporterFormat.BC7; p.compressionQuality = 50; t.SetPlatformTextureSettings(p);
            }
        }

        // Animação da fumaça: luz por lado e opacidade, sem cor.
        private void Plume()
        {
            var t = (TextureImporter)assetImporter; t.sRGBTexture = false; t.alphaIsTransparency = false; t.streamingMipmaps = false; t.mipmapEnabled = true; t.anisoLevel = 1; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 4096;
            var p = t.GetPlatformTextureSettings("Standalone"); p.overridden = true; p.maxTextureSize = 4096; p.format = TextureImporterFormat.BC7; p.compressionQuality = 50; t.SetPlatformTextureSettings(p);
        }

        // Superfícies da cena de demonstração: _c cor, _n normal, _m máscara.
        private void Demo()
        {
            var t = (TextureImporter)assetImporter; string name = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool normal = name.EndsWith("_n"), sky = name.StartsWith("sky"); t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = name.EndsWith("_c"); t.streamingMipmaps = !sky; t.maxTextureSize = 2048; if (sky) { t.wrapModeU = TextureWrapMode.Repeat; t.wrapModeV = TextureWrapMode.Clamp; }
            var p = t.GetPlatformTextureSettings("Standalone"); p.overridden = true; p.maxTextureSize = 2048; p.format = sky ? TextureImporterFormat.BC6H : normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; t.SetPlatformTextureSettings(p);
        }
    }
}
