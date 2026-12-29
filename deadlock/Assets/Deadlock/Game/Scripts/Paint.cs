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
        // Relevo por superfície: fundura em metros da altura guardada na máscara (tools/unity/art/height.py), sujeira pela altura e força da normal de detalhe, só em chapa: em reboco, concreto e tijolo a foto já traz o grão. O shader liga cada parte pelo nível.
        private static readonly Dictionary<string, Vector4> Reliefs = new Dictionary<string, Vector4>
        {
            { "brick", new Vector4(0.02f, 1, 0) }, { "brickPale", new Vector4(0.017f, 1, 0) }, { "brickPainted", new Vector4(0.012f, 1, 0) }, { "plasterWhitewash", new Vector4(0.012f, 1, 0) },
            { "cobble", new Vector4(0.04f, 1, 0) }, { "cobbleLarge", new Vector4(0.05f, 1, 0) }, { "stone", new Vector4(0.025f, 1, 0) }, { "stoneBlocks", new Vector4(0.035f, 1, 0) }, { "stoneFloor", new Vector4(0.02f, 1, 0) },
            { "stoneRustic", new Vector4(0.045f, 1, 0) }, { "stoneStacked", new Vector4(0.05f, 1, 0) }, { "rubbleFine", new Vector4(0.045f, 1, 0) }, { "pavers", new Vector4(0.02f, 1, 0) },
            { "gravel", new Vector4(0, 1, 0) }, { "asphalt", new Vector4(0, 1, 0) }, // fundura rasa demais para aparecer
            { "paintedSteel", new Vector4(0, 0, 0.5f) }, { "metalFlat", new Vector4(0, 0, 0.4f) }, { "container", new Vector4(0, 0, 0.5f) }, { "rustSteel", new Vector4(0, 0, 0.5f) }, { "sheet", new Vector4(0, 0, 0.45f) }, { "factory", new Vector4(0, 0, 0.45f) }, { "corrugated", new Vector4(0, 0, 0.4f) }, { "corrugatedTint", new Vector4(0, 0, 0.4f) },
        };
        private static readonly Dictionary<(string, int, bool), Material> Made = new Dictionary<(string, int, bool), Material>();
        private static readonly Dictionary<string, Material> Source = new Dictionary<string, Material>();
        private static Material _neutral;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), WearMode = Shader.PropertyToID("_WearMode"), Relief = Shader.PropertyToID("_Relief"), VertexTint = Shader.PropertyToID("_VertexTint");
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
            if (m.HasProperty(Relief) && Reliefs.TryGetValue(Real(id), out var deep)) m.SetVector(Relief, deep);
            return Made[(id, tint, faces)] = m;
        }

        private static string Real(string id) => Stand.TryGetValue(id, out string other) ? other : id;
        private static Material Load(string id)
        {
            if (Source.TryGetValue(id, out var m) && m != null) return m;
            m = ArtLibrary.Surface(Real(id));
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
