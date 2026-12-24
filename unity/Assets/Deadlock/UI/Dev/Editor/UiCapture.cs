using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Desenha as telas do DemoHost em uma textura, sem entrar no Play, e grava em docs/unity/telas.</summary>
    public static class UiCapture
    {
        static readonly (int w, int h)[] Sizes = { (1280, 720), (1920, 1080), (3440, 1440) };

        [MenuItem("Deadlock/Interface/Capturar telas")]
        public static void All() { foreach (var (w, h) in Sizes) Debug.Log(Run(w, h, null)); }

        /// <summary>Uma resolução por vez. only: nomes separados por vírgula. Devolve os defeitos que a auditoria achou.</summary>
        public static string Run(int w, int h, string only)
        {
            UiBuilder.Build();
            var assets = Resources.Load<UiAssets>("DeadlockUi/Assets"); var panel = assets.Panel;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var util = typeof(PanelSettings).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
            const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var update = util.GetMethod("UpdatePanels", Any); var repaint = util.GetMethod("RepaintPanel", Any); var render = util.GetMethod("RenderPanel", Any);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/unity/telas/" + w + "x" + h)); Directory.CreateDirectory(dir);
            var log = new StringBuilder(); var go = new GameObject("Capture") { hideFlags = HideFlags.HideAndDontSave }; var host = go.AddComponent<DemoHost>();
            // Sobras de uma captura interrompida desenhariam por cima.
            foreach (var old in Resources.FindObjectsOfTypeAll<UiRoot>()) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var was = panel.targetTexture; var clear = panel.clearColor;
            try
            {
                panel.targetTexture = rt; panel.clearColor = true;
                foreach (var scene in DemoHost.Scenes.Where(s => only == null || only.Split(',').Contains(s)))
                {
                    host.Show(scene, (float)w / h);
                    var p = UiRoot.I.Root.panel;
                    for (int i = 0; i < 3; i++) update.Invoke(null, null);
                    host.Refresh();
                    if (scene == "settings-video-screen") { var s = UiRoot.I.Root.Q<ScrollView>(null, "set-scroll"); s.scrollOffset = new Vector2(0, 10000); }
                    for (int i = 0; i < 3; i++) update.Invoke(null, null);
                    repaint.Invoke(null, new object[] { p }); render.Invoke(null, new object[] { p, true });
                    var active = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = active;
                    File.WriteAllBytes(Path.Combine(dir, scene + ".jpg"), tex.EncodeToJPG(82));
                    var bad = host.Audit(); if (bad.Length > 0) log.Append("## ").Append(scene).Append('\n').Append(bad);
                }
            }
            finally
            {
                panel.targetTexture = was; panel.clearColor = clear; host.Dispose(); UnityEngine.Object.DestroyImmediate(go);
                rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            }
            return w + "x" + h + "\n" + log;
        }
    }
}
