using UnityEditor;
using UnityEngine;

namespace Deadlock.Editor
{
    /// <summary>Regras de importação de Render/Textures.</summary>
    public sealed class RenderImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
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
            else if (name == "noise") { t.sRGBTexture = false; t.wrapMode = TextureWrapMode.Repeat; }
        }
    }
}
