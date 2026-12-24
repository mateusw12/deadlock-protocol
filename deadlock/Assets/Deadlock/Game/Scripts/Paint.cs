using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Material de cada superfície e tinta. Uma variante por par, para o lote do SRP juntar os desenhos.</summary>
    public static class Paint
    {
        // Superfície sem material próprio no acervo: a vizinha mais parecida.
        private static readonly Dictionary<string, string> Stand = new Dictionary<string, string>
        {
            { "asphaltWet", "asphalt" }, { "corrugatedTint", "corrugated" }, { "labFloor", "tilesFloor" }, { "labSteel", "paintedSteel" }, { "plasterRose", "plasterOchre" }, { "plasterWhite", "plasterClean" }, { "plasterTerracotta", "plasterOchre" },
            { "tilesGreen", "tilesWhite" }, { "tilesOld", "tilesWhite" }, { "cladding", "sheet" }, { "shutter", "sheet" }, { "puddle", "asphalt" }, { "stoneRubble", "stone" }, { "water", "flat" },
        };
        private static readonly Dictionary<(string, int, bool), Material> Made = new Dictionary<(string, int, bool), Material>();
        private static readonly Dictionary<string, Material> Source = new Dictionary<string, Material>();
        private static Material _neutral;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), WearMode = Shader.PropertyToID("_WearMode"), VertexTint = Shader.PropertyToID("_VertexTint");
        private const int ByVertex = -1;

        /// <summary>Um material para todas as tintas da superfície, com a tinta na cor do vértice (MeshKit.Tint); falso se o shader dela não sabe ler.</summary>
        public static bool Shared(string id, out Material m)
        {
            m = null; if (!Load(id).HasProperty(VertexTint)) return false; bool made = Made.TryGetValue((id, ByVertex, true), out m) && m != null; if (made) return true;
            var white = Of(id); m = new Material(white) { name = id + "#vértice", hideFlags = HideFlags.DontSave }; m.SetFloat(VertexTint, 1); Made[(id, ByVertex, true)] = m; return true;
        }

        /// <summary>`faces`: malha com desgaste por face no UV3.</summary>
        public static Material Of(string id, int tint = 0xffffff, bool faces = true)
        {
            if (Made.TryGetValue((id, tint, faces), out var m) && m != null) return m;
            var from = Load(id); m = new Material(from) { name = id + "#" + tint.ToString("x6"), hideFlags = HideFlags.DontSave };
            if (m.HasProperty(BaseColor)) { var c = (from.GetColor(BaseColor).linear * Map.Rgb(tint).linear).gamma; c.a = from.GetColor(BaseColor).a; m.SetColor(BaseColor, c); }
            if (faces && m.HasProperty(WearMode)) { m.SetFloat(WearMode, 1); m.EnableKeyword("_WEAR_FACE"); }
            return Made[(id, tint, faces)] = m;
        }

        private static Material Load(string id)
        {
            if (Source.TryGetValue(id, out var m) && m != null) return m;
            m = ArtLibrary.Surface(Stand.TryGetValue(id, out string other) ? other : id);
            if (m == null) m = Neutral;
            return Source[id] = m;
        }

        public static Material Neutral
        {
            get
            {
                if (_neutral != null) return _neutral;
                var flat = Resources.Load<Material>("Art/Surfaces/flat"); _neutral = flat != null ? new Material(flat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _neutral.name = "neutro"; _neutral.hideFlags = HideFlags.DontSave; return _neutral;
            }
        }

        public static void Clear() { foreach (var m in Made.Values) if (m != null) Object.Destroy(m); Made.Clear(); Source.Clear(); }
    }
}
