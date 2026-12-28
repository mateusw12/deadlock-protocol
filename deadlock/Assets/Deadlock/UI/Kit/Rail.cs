using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// Trilho de lâmpadas: a peça de assinatura da interface. Acende até Value (0 a 1), na horizontal ou, com Vertical, de cima para baixo.
    /// Cores por USS: --rail-on, --rail-off; tamanho da lâmpada e vão: --rail-dash, --rail-gap.
    /// </summary>
    public sealed class Rail : VisualElement
    {
        static readonly CustomStyleProperty<Color> OnProp = new CustomStyleProperty<Color>("--rail-on"), OffProp = new CustomStyleProperty<Color>("--rail-off");
        static readonly CustomStyleProperty<float> DashProp = new CustomStyleProperty<float>("--rail-dash"), GapProp = new CustomStyleProperty<float>("--rail-gap");
        Color _on = Look.Lamp, _off = Look.Line; float _dash = 18, _gap = 4, _value = 1, _ghost = -1; int _lit = -1; bool _vertical, _smooth;

        public Rail(string cls = null, float value = 0, bool vertical = false)
        {
            _value = value; _vertical = vertical; pickingMode = PickingMode.Ignore; AddToClassList("rail"); this.Cls(cls);
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                if (e.customStyle.TryGetValue(OnProp, out var a)) _on = a; if (e.customStyle.TryGetValue(OffProp, out var b)) _off = b;
                if (e.customStyle.TryGetValue(DashProp, out var d)) _dash = d; if (e.customStyle.TryGetValue(GapProp, out var g)) _gap = g; MarkDirtyRepaint();
            });
        }

        public float Value
        {
            get => _value;
            set
            {
                value = Mathf.Clamp01(value); if (value == _value) return; _value = value;
                // Só redesenha quando um quarto de lâmpada muda; a barra contínua, a cada ponto.
                int lit = Mathf.CeilToInt(value * Steps()); if (lit != _lit) { _lit = lit; MarkDirtyRepaint(); }
            }
        }
        /// <summary>Marca de comparação; negativo esconde.</summary>
        public float Ghost { get => _ghost; set { if (_ghost == value) return; _ghost = value; MarkDirtyRepaint(); } }
        /// <summary>A lâmpada da ponta acende aos poucos, em vez de inteira.</summary>
        public bool Smooth { get => _smooth; set { _smooth = value; MarkDirtyRepaint(); } }
        public Color On { get => _on; set { if (_on == value) return; _on = value; MarkDirtyRepaint(); } }

        float Steps() { int n = Count(); return n > 1 ? n * 4 : Mathf.Max(_vertical ? contentRect.height : contentRect.width, 4); }
        int Count() { float len = _vertical ? contentRect.height : contentRect.width; return len > 1 ? Mathf.Max(1, Mathf.RoundToInt((len + _gap) / (_dash + _gap))) : 1; }

        void Draw(MeshGenerationContext c)
        {
            var r = contentRect; if (r.width < 1 || r.height < 1) return;
            int n = Count(); float len = _vertical ? r.height : r.width, dash = (len - _gap * (n - 1)) / n, edge = _value * n;
            int extra = _ghost >= 0 ? 1 : 0, quads = n * 2 + extra; var m = c.Allocate(quads * 4, quads * 6); int v = 0;
            void Quad(float a, float b, Color col, float grow = 0)
            {
                Rect q = _vertical ? new Rect(r.x, r.y + a, r.width, b - a) : new Rect(r.x + a, r.y - grow, b - a, r.height + grow * 2); Color32 t = col;
                m.SetNextVertex(new Vertex { position = new Vector3(q.xMin, q.yMax, Vertex.nearZ), tint = t }); m.SetNextVertex(new Vertex { position = new Vector3(q.xMin, q.yMin, Vertex.nearZ), tint = t });
                m.SetNextVertex(new Vertex { position = new Vector3(q.xMax, q.yMin, Vertex.nearZ), tint = t }); m.SetNextVertex(new Vertex { position = new Vector3(q.xMax, q.yMax, Vertex.nearZ), tint = t });
                m.SetNextIndex((ushort)v); m.SetNextIndex((ushort)(v + 1)); m.SetNextIndex((ushort)(v + 2)); m.SetNextIndex((ushort)(v + 2)); m.SetNextIndex((ushort)(v + 3)); m.SetNextIndex((ushort)v); v += 4;
            }
            for (int i = 0; i < n; i++)
            {
                float a = i * (dash + _gap), k = Mathf.Clamp01(edge - i); if (!_smooth) k = k > 0.02f ? 1 : 0;
                Quad(a, a + dash * k, _on); Quad(a + dash * k, a + dash, _off);
            }
            if (extra > 0) { float x = Mathf.Clamp01(_ghost) * len; Quad(x - 1.5f, x + 1.5f, Look.White, 4); }
        }
    }
}
