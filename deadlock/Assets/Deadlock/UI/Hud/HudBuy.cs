using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;
using Direction = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace Deadlock.UI
{
    /// <summary>
    /// Loja da partida, na tecla B. Dois números compram (coluna, item); mouse, setas e controle também servem.
    /// A integração manda os números por BuyDigit e o estado por SetBuy; a compra sai por IUiHost.Buy.
    /// </summary>
    public sealed partial class HudView
    {
        static readonly (string key, string[] ids)[] Racks =
        {
            ("buy.pistols", new[] { "magnum", "autopistol", "sawnoff", "revolver", "machete", "karambit" }), ("buy.close", new[] { "smg", "grease", "shotgun", "pdw", "pump", "drum" }), ("buy.rifles", new[] { "lever", "silent", "carbine", "bullpup", "battle", "dmr" }),
            ("buy.precision", new[] { "marksman", "scout", "precision", "antimat" }), ("buy.heavy", new[] { "support", "lmg", "rotary", "minigun" }), ("buy.gear", new[] { "vest", "military", "nvg", "kit", "frag", "smoke", "flash" }),
        };
        sealed class Goods { public string Id; public Button El; public Label Price; public Label Why; public Label Parts; public VisualElement Money; }
        readonly VisualElement _buy = Kit.Box("buy"); readonly List<List<Goods>> _rack = new List<List<Goods>>(); readonly List<VisualElement> _cols = new List<VisualElement>(); BuyVm _bvm; int _bver = -1, _col = -1; Label _buyRound, _buyMoney; VisualElement _yours, _mateBox; readonly Label _buyExit = Kit.Txt("", "keycap"); readonly Dictionary<string, List<string>> _parts = new Dictionary<string, List<string>>();

        public bool Buying { get; private set; }

        void BuildBuy()
        {
            _buy.Clear(); _rack.Clear(); _cols.Clear(); var grid = Kit.Box("buy-grid");
            for (int c = 0; c < Racks.Length; c++)
            {
                var col = Kit.Box("buy-col", Kit.Box("buy-head", Kit.Txt(Num.Int(c + 1), "keycap"), Kit.Txt(Kit.Caps(Text.Get(Racks[c].key)), "buy-shelf"))); var list = new List<Goods>();
                foreach (var id in Racks[c].ids)
                {
                    string q = id; var g = new Goods { Id = id, Price = Kit.Txt("", "money-n"), Why = Kit.Txt("", "buy-why"), Parts = Kit.Txt("", "buy-parts") }; g.Money = Kit.Box("money", g.Price); var art = Look.Shape(id);
                    g.El = Kit.Press(() => Purchase(q), "buy-item", Kit.Txt(Num.Int(list.Count + 1), "buy-n"), Kit.Box("buy-art", art != null ? Kit.Picture(art, "buy-img") : new Icon(Look.IconOf(id), "buy-icon")), Kit.Box("buy-foot", Kit.Txt(Look.NameOf(id), "buy-name"), g.Parts, g.Money, g.Why)); g.El.focusable = true; list.Add(g); col.Add(g.El);
                }
                _rack.Add(list); _cols.Add(col); grid.Add(col);
            }
            _yours = Kit.Box("buy-list"); _mateBox = Kit.Box("buy-list wide"); _buyRound = Kit.Txt("", "body"); _buyMoney = Kit.Txt("", "money-n");
            _buy.With(Kit.Box("buy-box", Kit.Box("buy-top", Kit.Txt(Kit.Caps(Text.Get("buy.title")), "setup-title"), _buyRound, Kit.Box("grow"), Kit.Txt(Text.Get("buy.money"), "opt-note"), Kit.Box("money big", new Icon("money"), _buyMoney)), grid,
                Kit.Box("buy-bottom", _yours, _mateBox, Kit.Box("grow"), Kit.Box("buy-keys", Kit.Box("keyhint", Kit.Txt("1", "keycap"), Kit.Txt("1", "keycap"), Kit.Txt(Text.Get("buy.pick"), "keyhint-text")), Kit.Box("keyhint", _buyExit, Kit.Txt(Text.Get("buy.exit"), "keyhint-text")))))); _buy.Show(false); BuyLabels(); _bver = -1;
        }
        void RebuildBuy() { bool open = Buying; BuildBuy(); if (open) { _buy.Show(true); PaintParts(); } }
        void BuyLabels() => _buyExit.text = _ui.Keys.Name("Buy");

        /// <summary>Estado da loja. Guarde a referência e some 1 em Version a cada mudança; Open falso fecha.</summary>
        public void SetBuy(BuyVm vm) { _bvm = vm; _bver = -1; }
        /// <summary>Tecla B. Só abre quando BuyVm.Open.</summary>
        public void ToggleBuy() { if (Buying) CloseBuy(); else OpenBuy(); }
        public void OpenBuy() { if (Buying || _bvm == null || !_bvm.Open) return; Buying = true; _bver = -1; _buy.Show(true); Column(-1); El.AddToClassList("shopping"); PaintParts(); PaintBuy(); UiRoot.Play(UiCue.Open); if (_ui.Keys.UsingPad) Focusing.First(_buy, null); }
        public void CloseBuy() { if (!Buying) return; Buying = false; _buy.Show(false); El.RemoveFromClassList("shopping"); (_ui.Root?.focusController?.focusedElement)?.Blur(); UiRoot.Play(UiCue.Close); }
        /// <summary>1 a 9 com a loja aberta: primeiro a coluna, depois o item. 0 ou Backspace volta à escolha da coluna.</summary>
        public void BuyDigit(int n)
        {
            if (!Buying) return; if (n <= 0) { Column(-1); return; } if (_col < 0) { if (n <= _rack.Count) { Column(n - 1); UiRoot.Play(UiCue.Tick); } return; }
            if (n <= _rack[_col].Count) Purchase(_rack[_col][n - 1].Id); else UiRoot.Play(UiCue.Deny);
        }
        void Column(int c) { _col = c; for (int i = 0; i < _cols.Count; i++) _cols[i].EnableInClassList("on", i == c); _buy.EnableInClassList("picking", c >= 0); }
        /// <summary>Acessórios escolhidos no Arsenal, por arma: vão junto com a compra, sem custo.</summary>
        void PaintParts()
        {
            _parts.Clear(); foreach (var gun in _ui.Host.Arsenal) { var on = gun.Parts.Where(p => p.On).Select(p => Text.Or("part." + p.Key + ".name", p.Name)).ToList(); if (on.Count > 0) _parts[Look.Id(gun.Id)] = on; }
            foreach (var list in _rack) foreach (var g in list) { int n = _parts.TryGetValue(g.Id, out var on) ? on.Count : 0; g.Parts.text = n == 0 ? "" : n == 1 ? Text.Get("buy.part") : Text.Get("buy.parts", Num.Int(n)); }
        }
        void Purchase(string id) { bool ok = _ui.Host.Buy(id); UiRoot.Play(ok ? UiCue.Buy : UiCue.Deny); if (ok) Column(-1); _bver = -1; }
        internal void BuyMove(Direction d) { if (Buying) Focusing.Move(_buy, d == Direction.Left ? -1 : d == Direction.Right ? 1 : 0, d == Direction.Up ? -1 : d == Direction.Down ? 1 : 0); }

        void BuyFrame() { if (!Buying) return; if (_bvm == null || !_bvm.Open) { CloseBuy(); return; } if (_bver != _bvm.Version) PaintBuy(); }
        VisualElement PartsOf(WeaponId id) => _parts.TryGetValue(Look.Id(id), out var on) ? Kit.Txt(string.Join(", ", on), "buy-line none") : null;
        void PaintBuy()
        {
            var v = _bvm; _bver = v.Version; _buyRound.text = v.Bomb ? Text.Get(v.Attacking ? "buy.attack" : "buy.defend", v.Round) : Text.Get("menu.play"); _buyMoney.text = Num.Fmt(v.Money);
            foreach (var list in _rack) foreach (var g in list)
            {
                int at = -1; for (int i = 0; i < v.Offers.Count; i++) if (v.Offers[i].Id == g.Id) at = i; g.El.Show(at >= 0); if (at < 0) continue; var o = v.Offers[at]; bool sold = o.Block == BuyBlock.Owned;
                g.Price.text = Num.Fmt(o.Price); g.Money.Show(o.Block == BuyBlock.None || o.Block == BuyBlock.Money || o.Block == BuyBlock.Closed); g.Why.Show(o.Block != BuyBlock.None && o.Block != BuyBlock.Money);
                g.Why.text = o.Block switch { BuyBlock.Closed => Text.Get("buy.closed"), BuyBlock.Shield => Text.Get("buy.shield"), BuyBlock.Side => Text.Get("buy.side"), BuyBlock.Owned => Text.Get(g.Id == "flash" ? "buy.limit" : "buy.owned"), _ => "" };
                g.El.EnableInClassList("sold", sold); g.El.EnableInClassList("no", o.Block != BuyBlock.None && !sold);
            }
            _yours.Clear(); var arms = v.Primary == WeaponId.None ? Look.WeaponName(v.Sidearm) : Look.WeaponName(v.Primary) + ", " + Look.WeaponName(v.Sidearm); var bits = new List<string>(); if (v.Items != null) foreach (var id in v.Items) if (id == "machete" || id == "karambit") bits.Add(Look.NameOf(id)); void Nade(GrenadeId id, int n) { if (n > 0) bits.Add(Look.GrenadeName(id) + (n > 1 ? " (" + n + ")" : "")); }
            Nade(GrenadeId.Frag, v.Frags); Nade(GrenadeId.Smoke, v.Smokes); Nade(GrenadeId.Flash, v.Flashes); if (v.Kit) bits.Add(Text.Get("buy.kit")); if (v.Items != null && System.Linq.Enumerable.Contains(v.Items, "nvg")) bits.Add(Text.Get("buy.nvg"));
            _yours.With(Kit.Txt(Text.Get("buy.yours"), "part"), Kit.Box("buy-arms", v.Primary == WeaponId.None ? null : Kit.Picture(Look.Shape(Look.Id(v.Primary)), "buy-arm"), Kit.Picture(Look.Shape(Look.Id(v.Sidearm)), "buy-arm small")), Kit.Txt(arms, "buy-line"), PartsOf(v.Primary != WeaponId.None ? v.Primary : v.Sidearm), Kit.Txt(v.Vest == GearId.None ? Text.Get("buy.novest") : Text.Get("buy.vest", Look.NameOf(Look.Id(v.Vest)), v.VestArmor), "buy-line" + (v.Vest == GearId.None ? " none" : "")), Kit.Txt(bits.Count == 0 ? Text.Get("buy.nonades") : string.Join(", ", bits), "buy-line" + (bits.Count == 0 ? " none" : "")));
            _mateBox.Clear(); if (v.Mates == null) { _mateBox.With(Kit.Txt(Text.Get("buy.how"), "part"), Kit.Txt(Text.Get("buy.how.text", v.KillPrize, v.AllyFine), "buy-line wrap")); return; }
            _mateBox.Add(Kit.Txt(Text.Get("buy.team"), "part")); foreach (var m in v.Mates) _mateBox.Add(Kit.Box("buy-mate", Kit.Txt(m.Name, "buy-who"), Kit.Txt(m.Items.Count == 0 ? Look.WeaponName(WeaponId.Pistol) : string.Join(", ", m.Items.Distinct().Select(Look.NameOf)), "buy-line")));
        }
    }
}
