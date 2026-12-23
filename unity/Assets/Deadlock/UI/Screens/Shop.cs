using System;
using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Loja da campanha: abas no alto, lista à esquerda, peça no meio, atributos comparados à direita.</summary>
    sealed class ShopScreen : Screen
    {
        struct Shelf { public string Key; public ShopKind Kind; public Func<WeaponVm, bool> Has; }
        static readonly Shelf[] Shelves =
        {
            new Shelf { Key = "shop.light", Has = w => w.Slot != WeaponSlot.Melee && w.Weight == WeaponWeight.Light }, new Shelf { Key = "shop.medium", Has = w => w.Slot != WeaponSlot.Melee && w.Weight == WeaponWeight.Medium },
            new Shelf { Key = "shop.heavy", Has = w => w.Slot != WeaponSlot.Melee && w.Weight == WeaponWeight.Heavy }, new Shelf { Key = "shop.melee", Has = w => w.Slot == WeaponSlot.Melee },
            new Shelf { Key = "shop.grenades", Kind = ShopKind.Grenade }, new Shelf { Key = "shop.gear", Kind = ShopKind.Gear }, new Shelf { Key = "shop.upgrades", Kind = ShopKind.Upgrade },
        };
        readonly Action _back; readonly ScrollView _list = Kit.Scroll("shop-list"); readonly VisualElement _view = Kit.Box("shop-view"), _stats = Kit.Box("shop-stats"), _deal = Kit.Box("shop-deal"), _purse = Kit.Box("shop-purse"); readonly List<Button> _tabs = new List<Button>(), _rows = new List<Button>(); readonly List<string> _ids = new List<string>();
        ShopVm _s; int _shelf; string _id; Button _act; bool _held;

        public ShopScreen(Action back)
        {
            _back = back; _s = Host.Shop; Look.Learn(_s); var tabs = Kit.Box("tabs-row");
            for (int i = 0; i < Shelves.Length; i++) { int k = i; var b = Kit.Press(() => Open(k, true), "tab", Kit.Txt(Text.Get(Shelves[i].Key), "tab-text"), Kit.Box("tab-lamp")); b.focusable = false; _tabs.Add(b); tabs.Add(b); }
            El = Kit.Box("shop", Kit.Header(Text.Get("shop.title"), Close, _purse), tabs, Kit.Box("shop-body", _list, Kit.Box("shop-mid", _view, _deal), _stats));
            _view.RegisterCallback<PointerDownEvent>(e => { _held = true; _view.CapturePointer(e.pointerId); }); _view.RegisterCallback<PointerMoveEvent>(e => { if (_held) Host.RotatePreview(e.deltaPosition.x); }); _view.RegisterCallback<PointerUpEvent>(e => { _held = false; _view.ReleasePointer(e.pointerId); });
            var on = _s.Weapons.FirstOrDefault(w => w.Equipped && w.Slot == WeaponSlot.Primary) ?? _s.Weapons.First(w => w.Slot == WeaponSlot.Primary); _id = Look.Id(on.Id); Open(Array.FindIndex(Shelves, s => s.Kind == ShopKind.Weapon && s.Has(on)), false);
        }

        public override void Tab(int d) { UiRoot.Play(UiCue.Click); Open((_shelf + d + Shelves.Length) % Shelves.Length, true); }
        void Open(int shelf, bool first)
        {
            _shelf = shelf; for (int i = 0; i < _tabs.Count; i++) _tabs[i].EnableInClassList("on", i == shelf); _rows.Clear(); _ids.Clear(); _list.Clear(); var sh = Shelves[shelf];
            if (sh.Kind == ShopKind.Weapon) foreach (var w in _s.Weapons.Where(sh.Has)) Add(Look.Id(w.Id), w.Name, Text.Or("weapon." + Look.Id(w.Id) + ".kind", w.Kind));
            else if (sh.Kind == ShopKind.Grenade) foreach (var g in _s.Grenades) Add(Look.Id(g.Id), g.Name, Text.Or("grenade." + Look.Id(g.Id) + ".kind", g.Kind));
            else if (sh.Kind == ShopKind.Gear) foreach (var g in _s.Gear) Add(Look.Id(g.Id), g.Name, Text.Or("gear." + Look.Id(g.Id) + ".kind", g.Kind));
            else foreach (var u in _s.Upgrades) Add(u.Id, Text.Or("upgrade." + u.Id + ".name", u.Name), Text.Get("shop.lv", u.Level, u.Costs.Length));
            if (first || !_ids.Contains(_id)) _id = _ids[0]; First = _rows[_ids.IndexOf(_id)]; Refresh(); if (first) Focusing.First(El, First);
        }
        void Add(string id, string name, string kind)
        {
            var art = Look.Shape(id); var b = Kit.Press(() => { Pick(id); if (_act != null && _act.enabledSelf) _act.Focus(); }, "goods", Kit.Box("goods-art", art != null ? Kit.Picture(art, "goods-img") : new Icon(Look.IconOf(id), "goods-icon")), Kit.Box("goods-words", Kit.Txt(name, "goods-name"), Kit.Txt(kind, "goods-kind")), Kit.Txt("", "goods-state"));
            b.RegisterCallback<FocusEvent>(e => Pick(id)); _ids.Add(id); _rows.Add(b); _list.Add(b);
        }
        void Pick(string id) { if (_id == id) return; _id = id; First = _rows[_ids.IndexOf(id)]; Refresh(); }

        void Refresh()
        {
            _purse.Clear(); _purse.Add(Kit.Money(_s.Credits, "big"));
            for (int i = 0; i < _ids.Count; i++)
            {
                var (state, cls) = StateOf(_ids[i]); var b = _rows[i]; var l = b.Q<Label>(null, "goods-state"); l.text = state; foreach (var c in new[] { "own", "locked", "poor", "worn" }) b.EnableInClassList(c, c == cls); b.EnableInClassList("sel", _ids[i] == _id);
                if (Shelves[_shelf].Kind == ShopKind.Upgrade) { var u = _s.Upgrades[i]; b.Q<Label>(null, "goods-kind").text = Text.Get("shop.lv", u.Level, u.Costs.Length); } else if (Shelves[_shelf].Kind == ShopKind.Grenade) b.Q<Label>(null, "goods-kind").text = Text.Get("shop.count", _s.Grenades[i].Count, _s.Grenades[i].Max);
            }
            var kind = Shelves[_shelf].Kind; var live = Host.ShopPreview(kind, _id); var big = live == null ? Look.BigShape(_id) : null; _view.Clear();
            _view.Add(live != null ? Kit.Picture(live, "shop-live") : big != null ? Kit.Picture(big, "shop-shape") : new Icon(Look.IconOf(_id), "shop-icon") { Weight = 1.2f });
            if (kind == ShopKind.Weapon) Weapon(_s.Weapons.First(w => Look.Id(w.Id) == _id)); else if (kind == ShopKind.Grenade) Grenade(_s.Grenades.First(g => Look.Id(g.Id) == _id)); else if (kind == ShopKind.Gear) Gear(_s.Gear.First(g => Look.Id(g.Id) == _id)); else Upgrade(_s.Upgrades.First(u => u.Id == _id));
        }
        (string, string) StateOf(string id)
        {
            (string, string) Price(int cost, int level) => _s.Completed < level ? (Text.Get("shop.level", level), "locked") : (Num.Fmt(cost), _s.Credits < cost ? "poor" : "");
            switch (Shelves[_shelf].Kind)
            {
                case ShopKind.Weapon: { var w = _s.Weapons.First(x => Look.Id(x.Id) == id); return w.Equipped ? (Text.Get("shop.equipped"), "worn") : w.Owned ? (Text.Get("shop.owned"), "own") : Price(w.Cost, w.RequiresLevel); }
                case ShopKind.Grenade: { var g = _s.Grenades.First(x => Look.Id(x.Id) == id); return g.Count >= g.Max ? (Text.Get("shop.beltFull"), "own") : Price(g.Cost, 0); }
                case ShopKind.Gear: { var g = _s.Gear.First(x => Look.Id(x.Id) == id); return g.Equipped ? (Text.Get("shop.worn"), "worn") : g.Owned ? (Text.Get("shop.have"), "own") : Price(g.Cost, g.RequiresLevel); }
                default: { var u = _s.Upgrades.First(x => x.Id == id); return u.Level >= u.Costs.Length ? (Text.Get("shop.max"), "worn") : u.Block == BlockReason.Upgrade ? (Num.Fmt(u.Costs[u.Level]), "locked") : Price(u.Costs[u.Level], 0); }
            }
        }
        string Why(BlockReason r, int cost, int level, UpgradeVm u = null) => r switch { BlockReason.Credits => Num.Missing(cost - _s.Credits), BlockReason.Level => Text.Get("shop.needLevel", level), BlockReason.Upgrade => Text.Get("shop.needUpgrade", Text.Or("upgrade." + u?.RequiresId + ".name", u?.RequiresName), u?.RequiresLevel), BlockReason.Full => Text.Get("shop.full"), _ => null };

        void Offer(string name, string kind, string text, string action, BlockReason block, string why, bool enabled, Action run)
        {
            _act = Kit.Btn(action, run, "primary"); _act.SetEnabled(enabled && block == BlockReason.None); _deal.Clear();
            _deal.With(Kit.Box("deal-words", Kit.Box("deal-top", Kit.Txt(name, "h1"), Kit.Txt(kind, "deal-kind")), Kit.Txt(text, "body")), Kit.Box("deal-act", _act, why == null ? null : Kit.Txt(why, "deal-why")));
        }
        void Meters(string title, List<StatRow> rows, List<StatRow> vs, string note)
        {
            _stats.Clear(); _stats.Add(Kit.Txt(title, "h3"));
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i]; int d = vs == null ? 0 : Math.Sign(Mathf.Round((r.Score - vs[i].Score) * 1000)); var rail = new Rail("stat-rail " + (d > 0 ? "better" : d < 0 ? "worse" : ""), r.Ratio) { Smooth = true, Ghost = vs == null || d == 0 ? -1 : vs[i].Ratio };
                _stats.Add(Kit.Box("stat " + (d > 0 ? "better" : d < 0 ? "worse" : ""), Kit.Box("stat-top", Kit.Txt(Text.Get(r.Key), "stat-name"), Kit.Box("grow"), d == 0 ? null : Kit.Txt(vs[i].Text, "stat-was"), d == 0 ? null : new Icon(d > 0 ? "up" : "down", "stat-dir"), Kit.Txt(r.Text, "stat-value")), rail));
            }
            if (note != null) { _stats.Add(Kit.Box("grow")); _stats.Add(Kit.Txt(note, "hint")); }
        }

        void Weapon(WeaponVm w)
        {
            var on = _s.Weapons.FirstOrDefault(x => x.Slot == w.Slot && x.Equipped && x.Id != w.Id); bool same = on != null && (on.Slash == null) == (w.Slash == null);
            Meters(same ? Text.Get("shop.vs", on.Name) : Text.Get("shop.stats"), Stats.Weapon(w, _s), same ? Stats.Weapon(on, _s) : null, w.Slot == WeaponSlot.Primary && _s.Gear.Any(g => g.Id == GearId.Shield && g.Equipped) ? Text.Get("shop.note.primary") : null); string id = Look.Id(w.Id);
            Offer(w.Name, Text.Or("weapon." + id + ".kind", w.Kind), Text.Or("weapon." + id + ".desc", w.Description), w.Equipped ? Text.Get("shop.equipped") : w.Owned ? Text.Get("shop.equip") : Text.Get("shop.buy", Num.Fmt(w.Cost)), w.Owned ? BlockReason.None : w.Block, w.Owned ? null : Why(w.Block, w.Cost, w.RequiresLevel), !w.Equipped,
                () => Trade(ShopKind.Weapon, id, w.Owned ? ShopAction.Equip : ShopAction.Buy, Text.Get(w.Owned ? "shop.done.equip" : "shop.done.buy", w.Name)));
        }
        void Grenade(GrenadeVm g)
        {
            string id = Look.Id(g.Id); Meters(Text.Get("shop.stats"), Stats.Grenade(g), null, Text.Get("shop.note.grenade"));
            Offer(g.Name, Text.Or("grenade." + id + ".kind", g.Kind), Text.Or("grenade." + id + ".desc", g.Description), g.Count >= g.Max ? Text.Get("shop.beltFull") : Text.Get("shop.buy", Num.Fmt(g.Cost)), g.Block, Why(g.Block, g.Cost, 0), g.Count < g.Max, () => Trade(ShopKind.Grenade, id, ShopAction.Buy, Text.Get("shop.done.belt", g.Name)));
        }
        void Gear(GearVm g)
        {
            string id = Look.Id(g.Id); bool vest = g.Id != GearId.Shield; var on = vest ? _s.Gear.FirstOrDefault(x => x.Equipped && x.Id != GearId.Shield && x.Id != g.Id) : null; bool vs = vest && !g.Equipped;
            Meters(!vs ? Text.Get("shop.stats") : on != null ? Text.Get("shop.vs", on.Name) : Text.Get("shop.vsBare"), Stats.Gear(g, _s), vs ? Stats.Gear(on, _s) : null, Text.Get(vest ? "shop.note.vest" : "shop.note.shield"));
            Offer(g.Name, Text.Or("gear." + id + ".kind", g.Kind), Text.Or("gear." + id + ".desc", g.Description), g.Equipped ? Text.Get("shop.leave") : g.Owned ? Text.Get("shop.use") : Text.Get("shop.buy", Num.Fmt(g.Cost)), g.Owned ? BlockReason.None : g.Block, g.Owned ? null : Why(g.Block, g.Cost, g.RequiresLevel), true,
                () => Trade(ShopKind.Gear, id, g.Equipped ? ShopAction.Unequip : g.Owned ? ShopAction.Equip : ShopAction.Buy, Text.Get(g.Equipped ? "shop.done.leave" : g.Owned ? "shop.done.equip" : "shop.done.buy", g.Name)));
        }
        void Upgrade(UpgradeVm u)
        {
            string Show(int lv) => u.Percent ? Num.Pct(u.Values[lv]) : Num.Fmt(u.Values[lv]); int max = u.Costs.Length; bool top = u.Level >= max; _stats.Clear();
            _stats.With(Kit.Txt(Text.Or("upgrade." + u.Id + ".stat", u.StatLabel), "h3"), Kit.Box("change", Kit.Txt(Show(u.Level), "change-now"), top ? null : new Icon("right", "change-arrow"), top ? null : Kit.Txt(Show(u.Level + 1), "change-next")), new Rail("level-rail", (float)u.Level / max));
            for (int i = 0; i < max; i++) _stats.Add(Kit.Box("level-row" + (i < u.Level ? " done" : i == u.Level ? " now" : ""), Kit.Box("node" + (i < u.Level ? " lit" : "")), Kit.Txt(Text.Get("shop.lv", i + 1, max), "level-name"), Kit.Box("grow"), Kit.Txt(Show(i + 1), "level-value"), i < u.Level ? Kit.Txt(Text.Get("shop.installed"), "level-cost") : Kit.Txt(Num.Fmt(u.Costs[i]), "level-cost money-n")));
            string name = Text.Or("upgrade." + u.Id + ".name", u.Name);
            Offer(name, Text.Get("shop.lv", u.Level, max), Text.Or("upgrade." + u.Id + ".desc", u.Description), top ? Text.Get("shop.maxed") : Text.Get("shop.install", u.Level + 1, Num.Fmt(u.Costs[u.Level])), top ? BlockReason.None : u.Block, top ? null : Why(u.Block, u.Costs[u.Level], 0, u), !top, () => Trade(ShopKind.Upgrade, u.Id, ShopAction.Buy, Text.Get("shop.done.install", name, u.Level + 1)));
        }

        void Trade(ShopKind kind, string id, ShopAction what, string done)
        {
            bool ok = Host.Trade(kind, id, what); _s = Host.Shop; if (!ok) { UiRoot.Play(UiCue.Deny); Ui.Toast(Text.Get("shop.denied"), true); Refresh(); return; }
            if (what == ShopAction.Buy) UiRoot.Play(UiCue.Buy); Ui.Toast(done); Refresh(); Focusing.First(El, _act.enabledSelf ? _act : First);
        }
        void Close() => _back();
        public override bool Back() { if (_act != null && El.focusController?.focusedElement == _act) { Focusing.First(El, First); return true; } Close(); return true; }
        public override void Leave() => Host.ShopClosed();
    }
}
