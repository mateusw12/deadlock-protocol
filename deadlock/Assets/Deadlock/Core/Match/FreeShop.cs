using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Item à venda e por que esta pessoa não pode levá-lo.</summary>
    public readonly struct Offer { public readonly string Id; public readonly int Price; public readonly Refusal Refused; public Offer(string id, int price, Refusal refused) { Id = id; Price = price; Refused = refused; } }

    public static class FreeShopRules
    {
        /// <summary>O que se vende na partida livre; a posição na lista é o que viaja pela rede.</summary>
        public static readonly IReadOnlyList<Purchase> Stock = Build();
        private static List<Purchase> Build() { var list = new List<Purchase>(ArsenalRules.Catalog); list.RemoveAll(p => p.Id == BombRules.Kit); return list; }
    }

    /// <summary>Loja e dinheiro de uma pessoa na partida livre. O que ela compra fica até o fim da partida.</summary>
    public sealed class FreeShop
    {
        public int Money = BombRules.StartMoney;
        private int _wanted;
        private readonly Player _player;

        public FreeShop(Player player) { _player = player; }

        /// <summary>Itens que a pessoa leva agora.</summary>
        public List<string> Items
        {
            get
            {
                var list = new List<string>();
                foreach (var s in _player.Slots) if (s != null && s.Def.Id != WeaponId.Knife) list.Add(Names.Of(s.Def.Id));
                if (_player.Loadout.Vest != GearId.None) list.Add(Names.Of(_player.Loadout.Vest));
                if (_player.Loadout.Nvg) list.Add(GearRules.Visor);
                foreach (var g in Grenades.All) for (int i = 0; i < _player.Belt.Count[g.Id]; i++) list.Add(Names.Of(g.Id));
                return list;
            }
        }
        public List<Offer> Offers
        {
            get { var list = new List<Offer>(); foreach (var p in FreeShopRules.Stock) list.Add(new Offer(p.Id, p.Price, Refuse(p))); return list; }
        }

        private Refusal Refuse(Purchase item)
        {
            var p = _player; var vest = p.Loadout.Vest;
            if (item.Id == GearRules.Visor) { if (p.Loadout.Nvg) return Refusal.Owned; }
            else if (Names.TryParse(item.Id, out GrenadeId g)) { if (p.Belt.Count[g] >= Grenades.Get(g).Max) return Refusal.Owned; }
            // O mesmo colete volta à venda quando está gasto.
            else if (Names.TryParse(item.Id, out GearId gear)) { if ((gear == vest && p.Armor >= p.FullArmor) || (gear == GearId.Vest && vest == GearId.Military)) return Refusal.Owned; }
            else if (Names.TryParse(item.Id, out WeaponId w))
            {
                if (Weapons.Get(w).Slot == WeaponSlot.Primary && p.Shield) return Refusal.Shield;
                foreach (var s in p.Slots) if (s != null && s.Def.Id == w) return Refusal.Owned;
            }
            return item.Price > Money ? Refusal.Money : Refusal.None;
        }

        /// <summary>Pede um item pela tela; a compra acontece no próximo passo da simulação.</summary>
        public bool Purchase(string id)
        {
            var stock = FreeShopRules.Stock;
            for (int i = 0; i < stock.Count; i++)
            {
                if (stock[i].Id != id) continue;
                if (Refuse(stock[i]) != Refusal.None) return false;
                _wanted = i + 1;
                return true;
            }
            return false;
        }
        /// <summary>Entrega o pedido, contado a partir de 1, e o esquece.</summary>
        public int Take() { int n = _wanted; _wanted = 0; return n; }

        /// <summary>Compra o item n, contado a partir de 1, e devolve o que custou; nulo se não pode.</summary>
        public int? Buy(int n, Action<SimEvent> emit)
        {
            if (n < 1 || n > FreeShopRules.Stock.Count) return null;
            var p = FreeShopRules.Stock[n - 1];
            if (Refuse(p) != Refusal.None) return null;
            Money -= p.Price;
            _player.Gain(p.Id, emit);
            return p.Price;
        }

        /// <summary>Adversário rende, aliado custa.</summary>
        public void Kill(bool ally) { Money = Math.Min(BombRules.MaxMoney, Math.Max(0, Money + (ally ? -BombRules.AllyFine : BombRules.KillPrize))); }
    }
}
