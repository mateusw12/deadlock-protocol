using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// Ícone de traço em grade de 24, na cor do texto (color do USS). Entende M L H V C Q Z, relativos e absolutos, e "O cx cy r" para círculo.
    /// Um "!" no começo preenche em vez de traçar.
    /// </summary>
    public sealed class Icon : VisualElement
    {
        static readonly Dictionary<string, string> Paths = new Dictionary<string, string>
        {
            ["bomb"] = "M4 9H20V19H4Z M8 9V5H16V9 M8 14H11 M14 14H16", ["elimination"] = "O 12 12 6 M12 2V8 M12 16V22 M2 12H8 M16 12H22", ["explosion"] = "M12 3L14.2 8.2L20 6L17.4 11L22 14L16.6 14.6L17 20L12 16.6L7 20L7.4 14.6L2 14L6.6 11L4 6L9.8 8.2Z",
            ["nvg"] = "O 7 14 4.2 O 17 14 4.2 M11 13H13 M7 9.8V7H17V9.8 M12 7V3.5", ["defuse"] = "M7 3V8L12 13L17 8V3 M12 13V21 M4 6H7 M17 6H20", ["time"] = "O 12 13 8 M12 8V13L15.5 15.5 M9.5 2.5H14.5", ["health"] = "M9 3H15V9H21V15H15V21H9V15H3V9H9Z", ["armor"] = "M12 3L20 6V12C20 17 16.5 20 12 21.5C7.5 20 4 17 4 12V6Z",
            ["left"] = "M15 4L7 12L15 20", ["right"] = "M9 4L17 12L9 20", ["check"] = "M4 12.5L9.5 18L20 6.5", ["lock"] = "M5 11H19V21H5Z M8 11V7C8 4.5 9.5 3 12 3C14.5 3 16 4.5 16 7V11", ["play"] = "!M7 4L20 12L7 20Z", ["up"] = "!M12 6L20 18H4Z", ["down"] = "!M12 18L4 6H20Z",
            ["money"] = "M3 7H21V18H3Z O 12 12.5 2.6 M6 10V15 M18 10V15", ["head"] = "O 12 9 6 M9 14.5V20H15V14.5 M9.5 9H9.6 M14.4 9H14.5", ["user"] = "O 12 8 4 M4 21C4 16 7.5 14 12 14C16.5 14 20 16 20 21",
            ["video"] = "M3 4H21V16H3Z M8 20H16 M12 16V20", ["sound"] = "M3 9H7L12 5V19L7 15H3Z M16 9C17.5 10.5 17.5 13.5 16 15 M18.5 6.5C21.5 9.5 21.5 14.5 18.5 17.5", ["mouse"] = "M12 3C8.5 3 6.5 5.5 6.5 9V15C6.5 18.5 8.5 21 12 21C15.5 21 17.5 18.5 17.5 15V9C17.5 5.5 15.5 3 12 3Z M12 3V10 M6.5 10H17.5",
            ["keys"] = "M2.5 6H21.5V18H2.5Z M6 10H7 M10 10H11 M14 10H15 M18 10H18.5 M7 14H17", ["game"] = "M4 7H20 M4 17H20 M9 4.5V9.5 M15 14.5V19.5", ["pad"] = "M7 7H17C20 7 22 11 22 15C22 18.5 19.5 19 18 17L16 15H8L6 17C4.5 19 2 18.5 2 15C2 11 4 7 7 7Z M8 9.5V12.5 M6.5 11H9.5 M15.5 11H16.5",
            ["vest"] = "M8 3H10C10 5.5 14 5.5 14 3H16V8L19 11V21H5V11L8 8Z M5 15H19 M12 15V21", ["helmet"] = "M3 15C3 8 7 4.5 12 4.5C17 4.5 21 8 21 15H16L15 19H11V15Z M3 15H11", ["riot"] = "M6 2.5H18V19L15 21.5H9L6 19Z M8.5 6H15.5V10.5H8.5Z M10 15H14",
            ["belt"] = "M2 9H22V15H2Z M6 9V5H9V9 M10.5 9V5H13.5V9 M15 9V5H18V9", ["plates"] = "M5 3H19V9H5Z M5 12H19V21H5Z M9 12V21", ["speed"] = "M4 5L11 12L4 19 M12 5L19 12L12 19", ["cycle"] = "M20 12C20 16.5 16.5 20 12 20C7.5 20 4 16.5 4 12C4 7.5 7.5 4 12 4C15 4 17.5 5.5 19 8 M19 3.5V8H14.5",
            ["pulse"] = "M2 12H7L10 5L14 19L17 12H22", ["level"] = "M2 9H22V15H2Z O 12 12 1.6 M8 9V15 M16 9V15", ["light"] = "M4 12H17L20 9 M7 12V17H10V12", ["wifi"] = "M3 9C8.5 4 15.5 4 21 9 M6.5 13C10 10 14 10 17.5 13 M10 17C11.5 16 12.5 16 14 17", ["exit"] = "M10 4H4V20H10 M9 12H21 M16 7L21 12L16 17", ["swap"] = "M4 8H20L15.5 3.5 M20 16H4L8.5 20.5", ["record"] = "M8 3H16V9L12 13L8 9Z O 12 17 4", ["w-Dynamic"] = "M20 12C20 16.5 16.5 20 12 20C7.5 20 4 16.5 4 12C4 7.5 7.5 4 12 4C15 4 17.5 5.5 19 8 M19 3.5V8H14.5", ["w-Clear"] = "O 12 12 4 M12 2V5 M12 19V22 M2 12H5 M19 12H22 M5 5L7 7 M17 17L19 19 M19 5L17 7 M7 17L5 19",
            ["w-Cloudy"] = "M7 18.5C4 18.5 2.5 16.6 2.5 14.6C2.5 12.4 4.2 10.8 6.5 10.8C7 7.8 9.2 6 12 6C15 6 17 7.8 17.5 10.6C19.8 10.7 21.5 12.4 21.5 14.6C21.5 16.8 19.8 18.5 17.5 18.5Z", ["w-LightRain"] = "M7 13.5C4.5 13.5 3 12 3 10.2C3 8.4 4.5 7 6.6 7C7.1 4.5 9.2 3 12 3C14.8 3 16.8 4.5 17.3 7C19.5 7 21 8.4 21 10.3C21 12.1 19.5 13.5 17.3 13.5Z M9.5 16.5L8.3 20 M15.5 16.5L14.3 20",
            ["w-HeavyRain"] = "M7 12.5C4.5 12.5 3 11 3 9.4C3 7.6 4.5 6.2 6.6 6.2C7.1 3.9 9.2 2.4 12 2.4C14.8 2.4 16.8 3.9 17.3 6.2C19.5 6.2 21 7.6 21 9.5C21 11.2 19.5 12.5 17.3 12.5Z M7 15.5L5 21.5 M11 15.5L9 21.5 M15 15.5L13 21.5 M19 15.5L17 21.5", ["w-Fog"] = "M3 6.5H17 M7 11H21 M3 15.5H17 M9 20H19", ["w-Snow"] = "M12 2V22 M3.3 7L20.7 17 M20.7 7L3.3 17 M9 3.5L12 6.5L15 3.5 M9 20.5L12 17.5L15 20.5",
            ["flag"] = "M6 21V4M6 4H19L15.5 8.5L19 13H6", ["eye"] = "M2 12C6 5.5 18 5.5 22 12C18 18.5 6 18.5 2 12Z O 12 12 2.8",
        };
        static readonly Dictionary<string, float[]> Parsed = new Dictionary<string, float[]>();
        const float Close = 0, Move = 1, LineTo = 2, Cubic = 3, Quad = 4, Circle = 5;
        float[] _ops; bool _fill;
        /// <summary>Espessura na grade de 24.</summary>
        public float Weight = 2;

        public Icon(string id, string cls = null) { pickingMode = PickingMode.Ignore; AddToClassList("icon"); if (cls != null) AddToClassList(cls); generateVisualContent += Draw; Id = id; }
        string _id;
        public string Id
        {
            get => _id;
            set { if (_id == value) return; _id = value; if (value != null && Paths.TryGetValue(value, out var d)) { _fill = d[0] == '!'; if (!Parsed.TryGetValue(value, out _ops)) Parsed[value] = _ops = Parse(_fill ? d.Substring(1) : d); } else _ops = null; MarkDirtyRepaint(); }
        }
        public static bool Has(string id) => id != null && Paths.ContainsKey(id);

        static float[] Parse(string d)
        {
            var o = new List<float>(); int i = 0; char cmd = ' '; float x = 0, y = 0;
            float N() { while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++; int s = i; while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' || (d[i] == '-' && i == s))) i++; return float.Parse(d.Substring(s, i - s), CultureInfo.InvariantCulture); }
            while (i < d.Length)
            {
                if (d[i] == ' ') { i++; continue; }
                if (char.IsLetter(d[i])) cmd = d[i++];
                switch (cmd)
                {
                    case 'M': x = N(); y = N(); o.AddRange(new[] { Move, x, y }); cmd = 'L'; break;
                    case 'L': x = N(); y = N(); o.AddRange(new[] { LineTo, x, y }); break;
                    case 'H': x = N(); o.AddRange(new[] { LineTo, x, y }); break;
                    case 'V': y = N(); o.AddRange(new[] { LineTo, x, y }); break;
                    case 'C': { float a = N(), b = N(), c = N(), e = N(); x = N(); y = N(); o.AddRange(new[] { Cubic, a, b, c, e, x, y }); break; }
                    case 'Q': { float a = N(), b = N(); x = N(); y = N(); o.AddRange(new[] { Quad, a, b, x, y }); break; }
                    case 'O': o.AddRange(new[] { Circle, N(), N(), N() }); break;
                    case 'Z': o.Add(Close); break;
                    default: i++; break;
                }
            }
            return o.ToArray();
        }

        void Draw(MeshGenerationContext c)
        {
            var r = contentRect; if (_ops == null || r.width < 1 || r.height < 1) return;
            float k = Mathf.Min(r.width, r.height) / 24f; Vector2 o = new Vector2(r.x + (r.width - 24 * k) / 2, r.y + (r.height - 24 * k) / 2);
            var p = c.painter2D; Vector2 P(int i) => new Vector2(o.x + _ops[i] * k, o.y + _ops[i + 1] * k);
            p.strokeColor = p.fillColor = resolvedStyle.color; p.lineWidth = Weight * k; p.lineCap = LineCap.Butt; p.lineJoin = LineJoin.Miter;
            p.BeginPath();
            for (int i = 0; i < _ops.Length;)
            {
                float op = _ops[i];
                if (op == Close) { p.ClosePath(); i++; }
                else if (op == Move) { p.MoveTo(P(i + 1)); i += 3; }
                else if (op == LineTo) { p.LineTo(P(i + 1)); i += 3; }
                else if (op == Cubic) { p.BezierCurveTo(P(i + 1), P(i + 3), P(i + 5)); i += 7; }
                else if (op == Quad) { p.QuadraticCurveTo(P(i + 1), P(i + 3)); i += 5; }
                else { float rad = _ops[i + 3] * k; var m = P(i + 1); p.MoveTo(m + new Vector2(rad, 0)); p.Arc(m, rad, 0, 360); p.ClosePath(); i += 4; }
            }
            if (_fill) p.Fill(); else p.Stroke();
        }
    }
}
