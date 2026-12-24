using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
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
