using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Desenho da linha da campanha em 1000 × 620: trechos fechados acesos, o resto apagado, e os trilhos de outras linhas ao fundo.</summary>
    sealed class LineMap : VisualElement
    {
        public static readonly Vector2[] Stops = { new Vector2(105, 165), new Vector2(345, 330), new Vector2(560, 165), new Vector2(760, 330), new Vector2(900, 520) };
        static readonly Vector2[][] Segments =
        {
            new[] { new Vector2(105, 165), new Vector2(180, 165), new Vector2(345, 330) }, new[] { new Vector2(345, 330), new Vector2(395, 330), new Vector2(560, 165) },
            new[] { new Vector2(560, 165), new Vector2(595, 165), new Vector2(760, 330) }, new[] { new Vector2(760, 330), new Vector2(760, 380), new Vector2(900, 520) },
        };
        static readonly Vector2[][] Ghosts =
        {
            new[] { new Vector2(0, 470), new Vector2(250, 470), new Vector2(480, 240), new Vector2(480, 0) }, new[] { new Vector2(180, 620), new Vector2(180, 420), new Vector2(560, 40), new Vector2(1000, 40) },
            new[] { new Vector2(420, 620), new Vector2(420, 560), new Vector2(600, 380), new Vector2(1000, 380) }, new[] { new Vector2(0, 60), new Vector2(60, 60), new Vector2(105, 105), new Vector2(105, 165) },
        };
        static readonly Vector2[] Water = { new Vector2(1000, 470), new Vector2(945, 500), new Vector2(930, 560), new Vector2(860, 590), new Vector2(840, 620), new Vector2(1000, 620) };
        readonly int _done;
        public LineMap(int done) { _done = done; this.Cls("linemap").Ghost(); generateVisualContent += Draw; }

        void Draw(MeshGenerationContext c)
        {
            var r = contentRect; if (r.width < 2) return; var p = c.painter2D; Vector2 P(Vector2 v) => new Vector2(v.x / 1000 * r.width, v.y / 620 * r.height);
            p.fillColor = Look.Alpha(Look.Police, 0.12f); p.BeginPath(); p.MoveTo(P(Water[0])); for (int i = 1; i < Water.Length; i++) p.LineTo(P(Water[i])); p.ClosePath(); p.Fill();
            p.lineCap = LineCap.Butt; p.lineJoin = LineJoin.Miter; p.lineWidth = 3; p.strokeColor = Look.Alpha(Look.Line, 0.3f);
            foreach (var g in Ghosts) { p.BeginPath(); p.MoveTo(P(g[0])); for (int i = 1; i < g.Length; i++) p.LineTo(P(g[i])); p.Stroke(); }
            p.lineWidth = 10;
            for (int s = 0; s < Segments.Length; s++)
            {
                p.strokeColor = s < _done ? Look.Lamp : Look.Line; var seg = Segments[s]; float carry = 0; const float dash = 22, gap = 6;
                p.BeginPath();
                for (int i = 1; i < seg.Length; i++)
                {
                    Vector2 a = P(seg[i - 1]), b = P(seg[i]); float len = Vector2.Distance(a, b); Vector2 d = (b - a) / len; float t = -carry;
                    while (t < len) { float t0 = Mathf.Max(0, t), t1 = Mathf.Min(len, t + dash); if (t1 > t0) { p.MoveTo(a + d * t0); p.LineTo(a + d * t1); } t += dash + gap; }
                    carry = len - (t - dash - gap);
                }
                p.Stroke();
            }
        }
    }

    /// <summary>Planta da fase ajustada ao espaço, com as letras dos pontos.</summary>
    sealed class PlanView : VisualElement
    {
        readonly VisualElement _img = Kit.Box("plan-img").Ghost(), _a = Kit.Box("site", Kit.Txt("A")).Ghost(), _b = Kit.Box("site", Kit.Txt("B")).Ghost(); PlanVm _p; bool _sites;
        public PlanView(string cls = null) { this.Cls("plan " + cls).Ghost().With(_img, _a, _b); RegisterCallback<GeometryChangedEvent>(e => Fit()); }
        public PlanView Set(PlanVm p, bool sites) { _p = p; _sites = sites && p != null; Kit.SetPicture(_img, p?.Image); Fit(); return this; }
        void Fit()
        {
            _a.Show(_sites); _b.Show(_sites); var r = contentRect; if (_p == null || _p.Size.x <= 0 || !(r.width > 1)) return;
            float k = Mathf.Min(r.width / _p.Size.x, r.height / _p.Size.y), w = _p.Size.x * k, h = _p.Size.y * k, x = r.x + (r.width - w) / 2, y = r.y + (r.height - h) / 2;
            _img.style.left = x; _img.style.top = y; _img.style.width = w; _img.style.height = h;
            void Put(VisualElement e, Vector3 at) { e.style.left = x + (at.x - _p.Min.x) * k; e.style.top = y + h - (at.z - _p.Min.y) * k; }
            Put(_a, _p.SiteA); Put(_b, _p.SiteB);
        }
    }
}
