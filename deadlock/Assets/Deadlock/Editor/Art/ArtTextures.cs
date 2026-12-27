using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deadlock.Editor.Art
{
    /// <summary>
    /// Importação das texturas de arte: BC7 (cor e máscara) e BC5 (normal), mipmaps com streaming e teto por uso.
    /// Só mexe no que o mapa usa, por lista explícita; não há pós-processador que reimporte o acervo inteiro.
    /// </summary>
    public static class ArtTextures
    {
        public enum Kind { Color, Cutout, Normal, Mask }
        public struct Use { public string Path; public Kind Kind; public int Max; public float Cutoff; }

        public static List<Use> Plan()
        {
            var all = new Dictionary<string, Use>();
            void Add(string folder, string file, Kind kind, int max, float cutoff = 0.5f)
            {
                if (string.IsNullOrEmpty(file)) return;
                string path = $"{ArtManifest.Root}/Textures/{folder}/{file}";
                if (all.TryGetValue(path, out var u)) max = Mathf.Max(max, u.Max);
                all[path] = new Use { Path = path, Kind = kind, Max = max, Cutoff = cutoff };
            }
            var surfaces = ArtManifest.ReadSurfaces();
            foreach (var id in ArtManifest.UsedSurfaces())
                if (surfaces.TryGetValue(id, out var s)) { int k = id == "crate" ? 2 : 1; /* atlas de oito madeiras */ Add("Surfaces", s.c, Kind.Color, 2048 * k); Add("Surfaces", s.n, Kind.Normal, 2048 * k); Add("Surfaces", s.m, Kind.Mask, 1024 * k); }
            foreach (var a in ArtManifest.ReadArena().props)
            {
                var p = ArtManifest.ReadProp(a.id); int max = IsBig(p) ? 2048 : 1024;
                foreach (var m in p.materials)
                {
                    Add("Props", m.c, m.kind == "opaque" ? Kind.Color : Kind.Cutout, max, m.cutoff > 0 ? m.cutoff : 0.5f);
                    Add("Props", m.n, Kind.Normal, max); Add("Props", m.m, Kind.Mask, max / 2); Add("Props", m.e, Kind.Color, max / 2);
                }
            }
            // Modelo próprio com textura própria (a carga da partida).
            foreach (var m in ArtManifest.ReadBuilt().SelectMany(b => b.maps ?? new ArtManifest.Mat[0])) { Add("Props", m.c, Kind.Color, 2048); Add("Props", m.n, Kind.Normal, 2048); Add("Props", m.m, Kind.Mask, 1024); }
            foreach (var w in ArtManifest.ReadWeapons())
                foreach (var m in w.materials) { Add("Weapons", m.c, Kind.Color, w.side); Add("Weapons", m.n, Kind.Normal, w.side); Add("Weapons", m.m, Kind.Mask, w.side / 2); }
            return all.Values.OrderBy(u => u.Path).ToList();
        }

        public static bool IsBig(ArtManifest.Prop p) => p.big || p.size.Max() >= 2.5f;

        /// <summary>Aplica as regras; reimporta só o que mudou. Devolve falso se já estava certo.</summary>
        public static bool Apply(Use u)
        {
            var t = AssetImporter.GetAtPath(u.Path) as TextureImporter;
            if (t == null) { AssetDatabase.ImportAsset(u.Path); t = (TextureImporter)AssetImporter.GetAtPath(u.Path); }
            var format = u.Kind == Kind.Normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
            string stamp = $"art1 {u.Kind} {u.Max} {u.Cutoff}";
            if (t.userData == stamp) return false;
            t.textureType = u.Kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (u.Kind != Kind.Normal) t.sRGBTexture = u.Kind != Kind.Mask;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = u.Kind == Kind.Cutout;
            t.mipmapEnabled = true; t.streamingMipmaps = true; t.maxTextureSize = u.Max; t.isReadable = false;
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
            // Recorte: sem isto a folhagem some nos mipmaps.
            t.mipMapsPreserveCoverage = u.Kind == Kind.Cutout; t.alphaTestReferenceValue = u.Cutoff;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            var pc = t.GetPlatformTextureSettings("Standalone");
            pc.overridden = true; pc.maxTextureSize = u.Max; pc.format = format; pc.compressionQuality = 50;
            t.SetPlatformTextureSettings(pc);
            t.userData = stamp; t.SaveAndReimport();
            return true;
        }

        /// <summary>Um lote; o script de fora confere o disco entre um e outro.</summary>
        public static string Batch(int from, int count)
        {
            var plan = Plan(); int done = 0, i = from; var clock = System.Diagnostics.Stopwatch.StartNew();
            for (; i < plan.Count && done < count && clock.Elapsed.TotalSeconds < 150; i++) if (Apply(plan[i])) done++;
            return $"next={i} total={plan.Count} imported={done}";
        }
    }
}
