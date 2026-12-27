using System;
using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Acessórios: armas à esquerda, o que cabe na escolhida no meio e o efeito do que está em foco à direita. O acessório comprado vale para todas as armas em que cabe.</summary>
    sealed class ArsenalScreen : Screen
    {
        readonly Dictionary<WeaponId, (Button Row, Label Count)> _guns = new Dictionary<WeaponId, (Button, Label)>(); readonly Dictionary<AttachmentId, (Button Card, Label Tag)> _parts = new Dictionary<AttachmentId, (Button, Label)>();
        readonly ScrollView _page = Kit.Scroll("set-scroll"); readonly VisualElement _photo = Kit.Picture(null, "arsenal-photo"), _effects = Kit.Box("arsenal-effects"); readonly Label _gun = Kit.Txt("", "part"), _name = Kit.Txt("", "h2"), _note = Kit.Txt("", "body"), _how = Kit.Txt("", "body arsenal-how"), _coins = Kit.Txt("", "money-n");
        WeaponId _at;

        public ArsenalScreen()
        {
            var guns = Kit.Scroll("set-scroll");
            foreach (var g in Host.Arsenal)
            {
                var id = g.Id; var count = Kit.Txt("", "arsenal-count"); var row = Kit.Press(() => Open(id), "arsenal-gun", Kit.Picture(Look.Shape(Look.Id(id)), "arsenal-shape"), Kit.Txt(Look.WeaponName(id), "arsenal-name"), count);
                guns.Add(row); _guns[id] = (row, count);
            }
            var top = Kit.Top(Text.Get("menu.arsenal"), Ui.Pop, Kit.Box("grow").Ghost(), Kit.Box("money big", new Icon("money"), _coins).Ghost());
            El = Kit.Box("settings", Kit.Wall(Look.Art("yard")), Kit.Box("setup-frame", top, Kit.Box("set-body", Kit.Box("arsenal-guns", guns), Kit.Box("set-page", _page), Kit.Box("set-info", _photo, _gun, _name, _note, _effects, _how).Ghost()), new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "hint.back"))));
            Open(Host.Arsenal[0].Id); First = _guns[_at].Row;
        }

        GunVm Gun => Host.Arsenal.First(g => g.Id == _at);
        static string NameOf(PartVm p) => Text.Or("part." + p.Key + ".name", p.Name);

        void Open(WeaponId id)
        {
            _at = id; _page.Clear(); _parts.Clear(); var gun = Gun; _gun.text = Kit.Caps(Look.WeaponName(id)); Kit.SetPicture(_photo, Look.Shape(Look.Id(id)));
            foreach (var slot in gun.Parts.GroupBy(p => p.Slot))
            {
                _page.Add(Kit.Txt(Kit.Caps(Text.Get("slot." + slot.Key)), "part group")); VisualElement row = null; int n = 0;
                foreach (var p in slot)
                {
                    if (n++ % 4 == 0) _page.Add(row = Kit.Box("cards four"));
                    var part = p.Id; var tag = Kit.Txt("", "card-tag"); var card = Kit.Press(() => Choose(part), "card arsenal-card", Kit.Txt(NameOf(p), "card-name outfit-name"), tag);
                    card.RegisterCallback<FocusInEvent>(e => Tell(part)); card.RegisterCallback<PointerEnterEvent>(e => Tell(part)); row.Add(card); _parts[part] = (card, tag);
                }
                // Completa a fileira para os cartões terem todos a mesma largura.
                for (; n % 4 != 0; n++) row.Add(Kit.Box("card arsenal-blank").Ghost());
            }
            Refresh(); Tell(gun.Parts[0].Id);
        }

        void Refresh()
        {
            _coins.text = Num.Fmt(Host.Coins);
            foreach (var g in Host.Arsenal) { var (row, count) = _guns[g.Id]; row.EnableInClassList("on", g.Id == _at); int n = g.Parts.Count(p => p.On); count.text = n == 0 ? "" : Num.Int(n) + "/" + Num.Int(g.Max); }
            foreach (var p in Gun.Parts) { var (card, tag) = _parts[p.Id]; card.EnableInClassList("on", p.On); tag.text = p.On ? Text.Get("arsenal.on") : p.Owned ? Text.Get("arsenal.owned") : Text.Get("outfits.price", Num.Fmt(p.Price)); }
        }

        static bool Full(GunVm g, PartVm p) => !p.On && g.Parts.Count(o => o.On && o.Slot != p.Slot) >= g.Max;

        void Tell(AttachmentId id)
        {
            var g = Gun; var p = g.Parts.First(o => o.Id == id); _name.text = Kit.Caps(NameOf(p)); _note.text = Text.Or("part." + p.Key + ".note", p.Note); _effects.Clear();
            foreach (var e in p.Effects) _effects.Add(Kit.Box("fact", Kit.Txt(Text.Get("effect." + e.Key), "fact-name"), Kit.Txt(e.Value, "fact-value " + (e.Good ? "gain" : "loss"))).Ghost());
            _how.text = p.On ? Text.Get("arsenal.on.note") : !p.Owned && Host.Coins < p.Price ? Text.Get("outfits.short.note", Num.Fmt(p.Price - Host.Coins)) : !p.Owned ? Text.Get("arsenal.buy.note") : Full(g, p) ? Text.Get("arsenal.full.note", Num.Int(g.Max)) : Text.Get("arsenal.owned.note");
        }

        void Choose(AttachmentId id)
        {
            var g = Gun; var p = g.Parts.First(o => o.Id == id);
            if (p.Owned) { if (!Host.FitPart(_at, id, !p.On)) UiRoot.Play(UiCue.Deny); Done(id); return; }
            if (Host.Coins < p.Price) { UiRoot.Play(UiCue.Deny); Tell(id); return; }
            Ui.Confirm(NameOf(p), Text.Get("arsenal.buy", Num.Fmt(p.Price)), Text.Get("outfits.buy.yes"), () => { if (!Host.BuyPart(id)) { UiRoot.Play(UiCue.Deny); return; } UiRoot.Play(UiCue.Buy); if (!Full(g, p)) Host.FitPart(_at, id, true); Done(id); });
        }
        void Done(AttachmentId id) { Refresh(); Tell(id); }
        public override bool Back() { Ui.Pop(); return true; }
    }
}
