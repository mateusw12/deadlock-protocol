using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// Luneta no olho. Vidro, borda e corpo desfocado vêm de uma textura feita uma vez por tipo; o retículo é riscado por cima, nítido.
    /// O centro da tela é o ponto de mira. Potência 0 é a de precisão, que tapa tudo em volta.
    /// </summary>
    sealed class ScopeView : VisualElement
    {
        /// <summary>Lado da textura e quanto ela alcança, do centro à beira, em raios da imagem.</summary>
        const int Side = 768; const float Reach = 1.6f;
        static Texture2D _full, _combat;
        static readonly Color Ink = new Color(0.015f, 0.02f, 0.025f, 0.96f), Lit = new Color(1, 0.16f, 0.08f, 0.95f), Night = new Color(0, 0, 0, 1);
        readonly VisualElement _body = new VisualElement().Ghost(), _mark = new VisualElement().Ghost();
        int _power = -1; float _r;

        public ScopeView()
        {
            this.Cls("scope").Ghost(); _body.style.position = _mark.style.position = Position.Absolute; Add(_body); Add(_mark);
            RegisterCallback<GeometryChangedEvent>(_ => Lay());
            generateVisualContent += Around; _mark.generateVisualContent += Reticle;
        }

        public void Set(int power)
        {
            if (power == _power) return; _power = power;
            var t = power == 0 ? _full != null ? _full : _full = Paint(false) : _combat != null ? _combat : _combat = Paint(true);
            _body.style.backgroundImage = new StyleBackground(Background.FromTexture2D(t)); Lay();
        }

        void Lay()
        {
            var q = contentRect; if (_power < 0 || !(q.width > 0)) return;
            _r = Mathf.Min(q.width, q.height) * (_power == 0 ? 0.46f : _power == 2 ? 0.37f : 0.40f);
            foreach (var e in new[] { _body, _mark }) { e.style.left = q.center.x - _r * Reach; e.style.top = q.center.y - _r * Reach; e.style.width = e.style.height = _r * Reach * 2; }
            MarkDirtyRepaint(); _mark.MarkDirtyRepaint();
        }

        /// <summary>Preto do que fica fora do quadrado da textura, só na de precisão.</summary>
        void Around(MeshGenerationContext m)
        {
            if (_power != 0 || !(_r > 0)) return; var p = m.painter2D; var q = contentRect; float h = _r * Reach - 1; var c = q.center;
            void Block(float x0, float y0, float x1, float y1) { if (x1 <= x0 || y1 <= y0) return; p.BeginPath(); p.MoveTo(new Vector2(x0, y0)); p.LineTo(new Vector2(x1, y0)); p.LineTo(new Vector2(x1, y1)); p.LineTo(new Vector2(x0, y1)); p.ClosePath(); p.Fill(); }
            p.fillColor = Night; Block(q.xMin, q.yMin, c.x - h, q.yMax); Block(c.x + h, q.yMin, q.xMax, q.yMax); Block(c.x - h, q.yMin, c.x + h, c.y - h); Block(c.x - h, c.y + h, c.x + h, q.yMax);
        }

        void Reticle(MeshGenerationContext m)
        {
            if (!(_r > 0)) return; var p = m.painter2D; var o = Vector2.one * (_r * Reach); float r = _r, u = r / 400;
            void Line(float x0, float y0, float x1, float y1, float w) { p.lineWidth = w * u; p.BeginPath(); p.MoveTo(o + new Vector2(x0, y0) * r); p.LineTo(o + new Vector2(x1, y1) * r); p.Stroke(); }
            void Dot(float size, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(o, size * u, 0, 360); p.ClosePath(); p.Fill(); }
            p.strokeColor = Ink; p.lineCap = LineCap.Butt;
            // Hastes grossas vindas da borda, iguais nas três.
            float inner = _power == 0 ? 0.42f : 0.46f;
            Line(-0.98f, 0, -inner, 0, 5); Line(inner, 0, 0.98f, 0, 5); Line(0, inner, 0, 0.98f, 5);
            if (_power == 0)
            {
                Line(0, -0.98f, 0, -inner, 1.6f); Line(-inner, 0, inner, 0, 1.3f); Line(0, -inner, 0, inner, 1.3f);
                for (int i = 1; i < 6; i++) { float t = 0.42f * i / 6, s = i % 2 == 0 ? 0.022f : 0.013f; Line(-s, t, s, t, 1.3f); Line(t, -s, t, s, 1.3f); Line(-t, -s, -t, s, 1.3f); }
            }
            else if (_power == 2)
            {
                Line(-inner, 0, -0.05f, 0, 1.5f); Line(0.05f, 0, inner, 0, 1.5f); Line(0, 0.05f, 0, inner, 1.5f);
                Dot(3.2f, Lit);
            }
            else
            {
                for (int i = 1; i <= 3; i++) { float t = 0.11f * i, s = 0.06f - 0.012f * i; Line(-s, t, s, t, 1.5f); }
                Line(0, 0.05f, 0, inner, 1.3f); Line(-inner, 0, -0.16f, 0, 1.5f); Line(0.16f, 0, inner, 0, 1.5f);
                // A ponta da seta é o ponto de mira.
                p.strokeColor = Lit; p.lineWidth = 2.6f * u; p.lineJoin = LineJoin.Miter; p.BeginPath(); p.MoveTo(o + new Vector2(-0.032f, 0.04f) * r); p.LineTo(o); p.LineTo(o + new Vector2(0.032f, 0.04f) * r); p.Stroke();
            }
        }

        // ---- textura, em raios da imagem, com Y para baixo

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static void Over(ref Color under, float r, float g, float b, float a) { if (a <= 0) return; float k = under.a * (1 - a), sum = a + k; under = new Color((r * a + under.r * k) / sum, (g * a + under.g * k) / sum, (b * a + under.b * k) / sum, sum); }
        /// <summary>Caixa de cantos redondos com a beira desfocada: 1 dentro, 0 fora.</summary>
        static float Slab(float x, float y, float hx, float hy, float round, float blur) { float dx = Mathf.Abs(x) - hx + round, dy = Mathf.Abs(y) - hy + round; float d = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - round; return 1 - Smooth(-blur, blur, d); }

        static Color Pixel(float x, float y, bool combat)
        {
            float d = Mathf.Sqrt(x * x + y * y), nx = d > 0 ? x / d : 0, ny = d > 0 ? y / d : 0; var c = new Color(0, 0, 0, 0);
            if (d < 1.03f)
            {
                // Vidro: tom do revestimento, escurecimento na beira e dois reflexos fracos.
                Over(ref c, 0.34f, 0.62f, 0.66f, 0.035f);
                Over(ref c, 0, 0, 0, Smooth(0.72f, 0.99f, d) * 0.78f);
                float high = Mathf.Max(0, -0.71f * nx - 0.71f * ny), low = Mathf.Max(0, 0.6f * nx + 0.8f * ny), arc = (d - 0.80f) / 0.09f, ghost = (d - 0.87f) / 0.05f;
                Over(ref c, 0.80f, 0.90f, 1, Mathf.Exp(-arc * arc) * high * high * high * 0.085f);
                Over(ref c, 0.55f, 0.36f, 0.82f, Mathf.Exp(-ghost * ghost) * low * low * low * low * 0.12f);
            }
            float edge = Smooth(0.955f, 1.012f, d);
            if (!combat)
            {
                Over(ref c, 0, 0, 0, edge);
                // Aro interno da ocular, só um fio de luz.
                float rim = (d - 1.09f) / 0.018f; Over(ref c, 0.34f, 0.37f, 0.4f, Mathf.Exp(-rim * rim) * (0.14f + 0.2f * Mathf.Max(0, -ny)));
                return c;
            }
            // Sombra em volta, que solta o corpo da luneta do cenário.
            float tube = 1 - Smooth(1.155f, 1.215f, d);
            Over(ref c, 0, 0, 0, (1 - tube) * Mathf.Exp(-Mathf.Max(0, d - 1.18f) / 0.11f) * 0.34f * Smooth(1, 1.1f, d));
            // Suporte, abaixo do tubo.
            if (y > 0.9f)
            {
                float wide = Mathf.Lerp(0.36f, 0.5f, Mathf.Clamp01((y - 1.15f) / 0.45f)), a = (1 - Smooth(wide - 0.03f, wide + 0.03f, Mathf.Abs(x))) * Smooth(1.05f, 1.16f, d);
                float g = 0.045f + 0.05f * Mathf.Exp(-Mathf.Abs(Mathf.Abs(x) - wide + 0.05f) / 0.02f); Over(ref c, g, g, g * 1.06f, a);
            }
            // Torres de ajuste, em cima e à direita, com serrilha.
            float top = Slab(x, y + 1.235f, 0.17f, 0.085f, 0.03f, 0.014f), side = Slab(x - 1.235f, y, 0.085f, 0.15f, 0.03f, 0.014f);
            if (top > 0) { float g = 0.055f + 0.05f * Mathf.Pow(Mathf.Abs(Mathf.Sin(x * 95)), 3) + (y < -1.29f ? 0.07f : 0); Over(ref c, g, g, g * 1.05f, top); }
            if (side > 0) { float g = 0.04f + 0.035f * Mathf.Pow(Mathf.Abs(Mathf.Sin(y * 95)), 3); Over(ref c, g, g, g * 1.05f, side); }
            if (tube > 0 && edge > 0)
            {
                // Anodizado fosco: luz de cima, chanfro na boca da ocular e grão.
                float lit = Mathf.Max(0, -ny), bevel = (d - 1.075f) / 0.012f, ring = (d - 1.148f) / 0.01f, grain = Mathf.PerlinNoise(x * 90 + 7, y * 90 + 3) - 0.5f;
                float g = 0.012f + Smooth(1.05f, 1.07f, d) * (0.05f + 0.055f * lit * lit + 0.02f * Mathf.Max(0, -nx) + grain * 0.022f) + Mathf.Exp(-bevel * bevel) * (0.06f + 0.22f * lit * lit) + Mathf.Exp(-ring * ring) * 0.07f * lit;
                Over(ref c, g, g * 1.02f, g * 1.08f, edge * tube);
            }
            return c;
        }

        static Texture2D Paint(bool combat)
        {
            var px = new Color32[Side * Side];
            for (int j = 0; j < Side; j++) for (int i = 0; i < Side; i++) px[(Side - 1 - j) * Side + i] = Pixel(((i + 0.5f) / Side * 2 - 1) * Reach, ((j + 0.5f) / Side * 2 - 1) * Reach, combat);
            var t = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { name = combat ? "Luneta de combate" : "Luneta de precisão", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px); t.Apply(false, true); return t;
        }
    }
}
