using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>O que se vê além do muro: prédios simples do Yard, morros e chão. Sem colisão nem sombra.</summary>
    internal static class Backdrop
    {
        private const int Sectors = 8;

        public static void Build(Stage stage, List<Mesh> owned)
        {
            var yard = SurroundingsRules.SurroundingsOf(stage.Level.Id); if (yard == null) return;
            var root = new GameObject("Entorno").transform; root.SetParent(stage.transform, false); var c = stage.Bounds.center; var bags = new Dictionary<(int, string, int), MeshKit>();
            foreach (var p in yard.Pieces)
            {
                int sector = Mathf.Min(Sectors - 1, (int)((Mathf.Atan2(p.P.Z - c.z, p.P.X + c.x) / Mathf.PI + 1) / 2 * Sectors)); string mat = p.Look switch { "shed" => "corrugated", "box" => "container", "homes" => "plasterClean", "office" => "concrete", "leaf" => "grass", _ => "concrete" };
                int tint = Dim(p.Tint, (float)yard.Gain); bool mix = Core.Materials.Has(mat) && Paint.Shared(mat, out _); var key = (sector, mat, mix ? -1 : tint); if (!bags.TryGetValue(key, out var kit)) bags[key] = kit = new MeshKit(); if (mix) kit.Tint = tint;
                kit.Add(new Solid { Shape = p.Form == "cyl" || p.Form == "blob" ? SolidShape.Cyl : SolidShape.Box, P = p.P, S = p.S, Ry = (float)p.Ry, Rz = (float)p.Rz, Mat = mat }, 0, null);
            }
            foreach (var kv in bags) Put(root, owned, kv.Key.Item2, kv.Value.Bake("entorno"), kv.Key.Item3 < 0 && Paint.Shared(kv.Key.Item2, out var all) ? all : Core.Materials.Has(kv.Key.Item2) ? Paint.Of(kv.Key.Item2, kv.Key.Item3) : Paint.Neutral);

            var ground = new MeshKit(); float y = (float)yard.Y - 0.1f, r = (float)SurroundingsRules.REACH;
            ground.Add(new Solid { P = new Vec3(-c.x, y - 0.5f, c.z), S = new Vec3(r * 2, 1, r * 2) }, 0, null); Put(root, owned, "chão", ground.Bake("chão do entorno"), Paint.Of(yard.Soil, Dim(yard.Ground, 1.5f)));
            if (yard.Hills != null) Put(root, owned, "morros", Hills((float)yard.Hills.H, -c.x, c.z, owned), Paint.Of(yard.Slope, Dim(yard.Hills.Tint, 1), false));
        }

        private static int Dim(int c, float k) { int F(int s) => Mathf.Clamp(Mathf.RoundToInt(((c >> s) & 255) * Mathf.Pow(k, 1 / 2.2f)), 0, 255); return (F(16) << 16) | (F(8) << 8) | F(0); }

        private static void Put(Transform root, List<Mesh> owned, string name, Mesh mesh, Material mat) { owned.Add(mesh); MeshKit.Show(name, root, mesh, mat, false).motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }

        private static Mesh Hills(float h, float cx, float cz, List<Mesh> owned)
        {
            const int N = 96; var pos = new Vector3[(N + 1) * 3]; var uv = new Vector2[pos.Length]; var idx = new List<int>(); float r = (float)SurroundingsRules.RIDGE;
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2 / N, top = (float)SurroundingsRules.Ridge(a, h);
                for (int k = 0; k < 3; k++) { float d = r + (k - 1) * 42, y = k == 0 ? -4 : k == 1 ? top * 0.75f : top; pos[i * 3 + k] = Map.P(cx + Mathf.Cos(a) * d, y, cz + Mathf.Sin(a) * d); uv[i * 3 + k] = new Vector2(a * r, d * 1.5f); }
                if (i == N) continue; int p = i * 3; for (int k = 0; k < 2; k++) { idx.AddRange(new[] { p + k, p + k + 3, p + k + 1, p + k + 1, p + k + 3, p + k + 4 }); }
            }
            var m = new Mesh { name = "morros", hideFlags = HideFlags.DontSave, vertices = pos, uv = uv }; m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateTangents();
            // De frente para o centro, qualquer que seja o sentido do anel.
            if (m.normals[0].y < 0) { idx.Reverse(); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateTangents(); }
            return m;
        }
    }
}
