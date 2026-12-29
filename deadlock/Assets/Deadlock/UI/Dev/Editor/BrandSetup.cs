using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Deadlock.UI
{
    /// <summary>Liga a marca ao programa: ícone do executável e a primeira tela, que aparece enquanto a Unity abre. As imagens vêm de tools/unity/ui/logo.py.</summary>
    public static class BrandSetup
    {
        const string Folder = "Assets/Deadlock/UI/Brand/";

        [MenuItem("Deadlock/Interface/Marca e ícone")]
        public static void Apply()
        {
            AssetDatabase.Refresh(); foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') })) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(id), ImportAssetOptions.ForceUpdate);
            var target = NamedBuildTarget.Standalone; int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
            PlayerSettings.SetIcons(target, sizes.Select(n => Load<Texture2D>("icon_" + n)).ToArray(), IconKind.Any);
            // Só a marca, no mesmo preto e no mesmo lugar da abertura do jogo, para uma emendar na outra.
            PlayerSettings.SplashScreen.show = true; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = new Color32(12, 14, 16, 255);
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static; PlayerSettings.SplashScreen.overlayOpacity = 0; PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2, Load<Sprite>("splash")) };
            AssetDatabase.SaveAssets();
        }

        static T Load<T>(string name) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(Folder + name + ".png"); if (a == null) Debug.LogError("Marca: falta " + name + ".png. Rode tools/unity/ui/logo.py."); return a; }
    }

    /// <summary>Ícones sem compressão; a imagem da primeira tela como sprite.</summary>
    sealed class BrandImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/UI/Brand/")) return; var t = (TextureImporter)assetImporter; bool splash = assetPath.EndsWith("/splash.png");
            t.textureType = splash ? TextureImporterType.Sprite : TextureImporterType.Default; if (splash) t.spriteImportMode = SpriteImportMode.Single;
            t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = false; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
