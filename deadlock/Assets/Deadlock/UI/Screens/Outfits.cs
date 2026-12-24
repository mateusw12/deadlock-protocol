using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Loja de fardas: uma lista por time à esquerda, a farda em foco à direita. Escolher veste a que já é sua ou compra com moedas.</summary>
    sealed class OutfitsScreen : Screen
    {
        readonly Dictionary<string, (Button Card, Label Tag)> _cards = new Dictionary<string, (Button, Label)>(); readonly Label _name, _how, _coins; readonly VisualElement _photo;

        public OutfitsScreen()
        {
            var page = Kit.Scroll("set-scroll");
            foreach (SquadId squad in new[] { SquadId.Police, SquadId.Rust })
            {
                page.Add(Kit.Txt(Kit.Caps(Text.Get(squad == SquadId.Police ? "outfits.police" : "outfits.rust")), "part group")); VisualElement row = null; int n = 0;
                foreach (var o in Host.Outfits.Where(x => x.Squad == squad))
                {
                    if (n++ % 4 == 0) page.Add(row = Kit.Box("cards four"));
                    string id = o.Id; var tag = Kit.Txt("", "card-tag"); var card = Kit.Press(() => Choose(id), "card tier", Kit.Txt(Kit.Caps(NameOf(o)), "card-name outfit-name"), tag);
                    card.RegisterCallback<FocusInEvent>(e => Tell(id)); card.RegisterCallback<PointerEnterEvent>(e => Tell(id)); row.Add(card); _cards[id] = (card, tag);
                }
            }
            _coins = Kit.Txt("", "money-n"); _photo = Kit.Picture(null, "outfit-photo"); _name = Kit.Txt("", "h2"); _how = Kit.Txt("", "body");
            var top = Kit.Top(Text.Get("menu.outfits"), Ui.Pop, Kit.Box("grow").Ghost(), Kit.Box("money big", new Icon("money"), _coins).Ghost());
            El = Kit.Box("settings", Kit.Wall(Look.Art("yard")), Kit.Box("setup-frame", top, Kit.Box("set-body", Kit.Box("set-page", page), Kit.Box("set-info", _photo, _name, _how).Ghost()), new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "hint.back"))));
            First = _cards[Host.Outfits[0].Id].Card; Refresh(); Tell(Host.Outfits[0].Id);
        }

        static string NameOf(OutfitVm o) => Text.Get("outfit." + o.Id);
        OutfitVm Of(string id) => Host.Outfits.First(o => o.Id == id);

        void Refresh()
        {
            _coins.text = Num.Fmt(Host.Coins);
            foreach (var o in Host.Outfits)
            {
                var (card, tag) = _cards[o.Id]; card.EnableInClassList("on", o.Worn); card.EnableInClassList("later", !o.Owned && o.Lock == OutfitLock.Money);
                tag.text = o.Worn ? Text.Get("outfits.worn") : o.Owned ? Text.Get("outfits.owned") : o.Lock switch { OutfitLock.Coins => Text.Get("outfits.price", Num.Fmt(o.Price)), OutfitLock.Goal => Num.Int(o.Have) + " / " + Num.Int(o.Need), _ => Text.Get("outfits.soon") };
            }
        }

        void Tell(string id)
        {
            var o = Of(id); _name.text = Kit.Caps(NameOf(o)); Kit.SetPicture(_photo, Host.OutfitPhoto(id) ?? Look.Team(Host, o.Squad));
            _how.text = o.Worn ? Text.Get("outfits.worn.note") : o.Owned ? Text.Get("outfits.owned.note") : o.Lock switch { OutfitLock.Coins => Text.Get(Host.Coins >= o.Price ? "outfits.coins.note" : "outfits.short.note", Num.Fmt(o.Price - Host.Coins)), OutfitLock.Goal => Text.Get("outfits.goal." + o.Goal, Num.Int(o.Need), Num.Int(o.Have)), _ => Text.Get("outfits.soon.note") };
        }

        void Choose(string id)
        {
            var o = Of(id); if (o.Worn) return;
            if (o.Owned) { if (Host.WearOutfit(id)) Done(id); return; }
            if (o.Lock != OutfitLock.Coins || Host.Coins < o.Price) { UiRoot.Play(UiCue.Deny); Tell(id); return; }
            Ui.Confirm(NameOf(o), Text.Get("outfits.buy", Num.Fmt(o.Price)), Text.Get("outfits.buy.yes"), () => { if (!Host.BuyOutfit(id)) { UiRoot.Play(UiCue.Deny); return; } UiRoot.Play(UiCue.Buy); Host.WearOutfit(id); Done(id); });
        }
        void Done(string id) { Refresh(); Tell(id); }
        public override bool Back() { Ui.Pop(); return true; }
    }
}
