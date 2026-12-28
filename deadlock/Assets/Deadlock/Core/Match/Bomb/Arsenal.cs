using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Item da loja: arma, colete, granada ou "kit", pelo id em texto.</summary>
    public readonly struct Purchase
    {
        public readonly string Id; public readonly int Price;
        public Purchase(string id, int price) { Id = id; Price = price; }
        public override string ToString() => Id + ":" + Price;
    }

    /// <summary>O que o jogador leva para a rodada.</summary>
    public sealed class Outfit { public WeaponId Primary, Sidearm = WeaponId.Pistol, Melee = WeaponId.Knife; public GearId Vest; public bool Nvg; public GrenadeCounts Grenades = new GrenadeCounts(); }

    /// <summary>Por que um item não está à venda: fora da compra, é do outro lado, já tem, falta dinheiro ou o escudo ocupa a mão. None pode comprar.</summary>
    public enum Refusal { None = 0, Closed, Side, Owned, Money, Shield }

    public static class ArsenalRules
    {
        /// <summary>O que cada lugar do time quer comprar, da preferida à de aperto.</summary>
        private static readonly WeaponId[][] Wish =
        {
            new[] { WeaponId.Carbine, WeaponId.Smg },
            new[] { WeaponId.Bullpup, WeaponId.Shotgun, WeaponId.Smg },
            new[] { WeaponId.Marksman, WeaponId.Carbine, WeaponId.Smg },
            new[] { WeaponId.Pdw, WeaponId.Shotgun, WeaponId.Smg },
            new[] { WeaponId.Minigun, WeaponId.Lmg, WeaponId.Carbine, WeaponId.Smg },
        };
        /// <summary>Defendendo, este lugar segura o ponto de perto.</summary>
        private const int GuardSeat = 3;
        private static readonly WeaponId[] GuardWish = { WeaponId.Pump, WeaponId.Pdw, WeaponId.Shotgun, WeaponId.Smg };
        /// <summary>Granadas de cada lugar do time, na ordem de compra.</summary>
        private static readonly GrenadeId[][] Pouch =
        {
            new[] { GrenadeId.Smoke, GrenadeId.Flash }, new[] { GrenadeId.Flash, GrenadeId.Frag }, new[] { GrenadeId.Smoke, GrenadeId.Flash },
            new[] { GrenadeId.Frag, GrenadeId.Flash }, new[] { GrenadeId.Flash, GrenadeId.Frag },
        };

        /// <summary>Toda arma que um bot pode ter na mão neste modo.</summary>
        public static readonly IReadOnlyList<WeaponId> Armory = AllWished();
        private static List<WeaponId> AllWished()
        {
            var list = new List<WeaponId> { WeaponId.Pistol };
            foreach (var w in Wish) foreach (var id in w) if (!list.Contains(id)) list.Add(id);
            foreach (var id in GuardWish) if (!list.Contains(id)) list.Add(id);
            return list;
        }

        private static bool Has(IReadOnlyList<string> items, string id) { for (int i = 0; i < items.Count; i++) if (items[i] == id) return true; return false; }
        private static bool IsGun(string id, out WeaponId gun) => Names.TryParse(id, out gun) && Weapons.Get(gun).Slot != WeaponSlot.Melee;
        /// <summary>A última arma comprada é a que se usa; sem nenhuma, a pistola.</summary>
        private static WeaponId GunOf(IReadOnlyList<string> items) { for (int i = items.Count - 1; i >= 0; i--) if (IsGun(items[i], out var g)) return g; return WeaponId.Pistol; }

        /// <summary>
        /// Compras de um bot no começo da rodada: a melhor arma que o dinheiro alcança e, com o que sobrar, kit e colete;
        /// quem segue estratégia (tactical) leva também granadas.
        /// </summary>
        public static List<Purchase> Shopping(int seat, int money, IReadOnlyList<string> items, Side side, bool tactical = false)
        {
            var o = new List<Purchase>();
            var wish = side == Side.Defense && seat % BombRules.PerTeam == GuardSeat ? GuardWish : Wish[seat % BombRules.PerTeam];
            int owned = Array.IndexOf(wish, GunOf(items));
            void Take(string id, int price) { o.Add(new Purchase(id, price)); money -= price; }
            for (int i = 0; i < wish.Length && (owned < 0 || i < owned); i++)
            {
                int cost = Weapons.Get(wish[i]).Cost;
                if (cost > money) continue;
                Take(Names.Of(wish[i]), cost);
                break;
            }
            void Kit()
            {
                if (side != Side.Defense || Has(items, BombRules.Kit) || o.Exists(p => p.Id == BombRules.Kit) || BombRules.KitPrice > money) return;
                Take(BombRules.Kit, BombRules.KitPrice);
            }
            // Na defesa, estes lugares garantem o kit de desarme antes do colete; os outros só com o que sobrar.
            if (seat == 0 || seat == 3) Kit();
            GearDef military = Gears.Get(GearId.Military), vest = Gears.Get(GearId.Vest);
            if (!Has(items, "military") && military.Cost <= money) Take("military", military.Cost);
            else if (!Has(items, "military") && !Has(items, "vest") && vest.Cost <= money) Take("vest", vest.Cost);
            Kit();
            if (tactical) foreach (var id in Pouch[seat % BombRules.PerTeam])
            {
                string name = Names.Of(id); int cost = Grenades.Get(id).Cost;
                if (!Has(items, name) && cost <= money) Take(name, cost);
            }
            return o;
        }

        /// <summary>Tudo o que o jogador pode comprar na rodada, na ordem da loja. O escudo fica de fora deste modo.</summary>
        public static readonly IReadOnlyList<Purchase> Catalog = AllForSale();
        private static List<Purchase> AllForSale()
        {
            var list = new List<Purchase>();
            foreach (var w in Weapons.List) if (w.Cost > 0) list.Add(new Purchase(Names.Of(w.Id), w.Cost));
            foreach (var id in new[] { GearId.Vest, GearId.Military }) list.Add(new Purchase(Names.Of(id), Gears.Get(id).Cost));
            list.Add(new Purchase(GearRules.Visor, GearRules.VisorPrice));
            foreach (var g in Grenades.All) list.Add(new Purchase(Names.Of(g.Id), g.Cost));
            list.Add(new Purchase(BombRules.Kit, BombRules.KitPrice));
            return list;
        }

        /// <summary>Equipamento de quem carrega estes itens: de cada tipo, vale o comprado por último.</summary>
        public static Outfit Outfit(IReadOnlyList<string> items)
        {
            var o = new Outfit { Vest = Has(items, "military") ? GearId.Military : Has(items, "vest") ? GearId.Vest : GearId.None, Nvg = Has(items, GearRules.Visor) };
            for (int i = 0; i < items.Count; i++)
            {
                if (IsGun(items[i], out var gun)) { if (Weapons.Get(gun).Slot == WeaponSlot.Primary) o.Primary = gun; else o.Sidearm = gun; }
                else if (Names.TryParse(items[i], out GrenadeId g)) o.Grenades[g]++;
                else if (Names.TryParse(items[i], out WeaponId blade)) o.Melee = blade;
            }
            return o;
        }

        /// <summary>Só olha o que a pessoa carrega e o lado dela; fase e dinheiro são da partida.</summary>
        public static Refusal Unfit(string id, IReadOnlyList<string> items, Side side)
        {
            if (id == BombRules.Kit) return side != Side.Defense ? Refusal.Side : Has(items, BombRules.Kit) ? Refusal.Owned : Refusal.None;
            if (id == GearRules.Visor) return Has(items, GearRules.Visor) ? Refusal.Owned : Refusal.None;
            var now = Outfit(items);
            if (Names.TryParse(id, out GrenadeId g)) return now.Grenades[g] >= Grenades.Get(g).Max ? Refusal.Owned : Refusal.None;
            if (Names.TryParse(id, out GearId gear)) return gear == now.Vest || (gear == GearId.Vest && now.Vest == GearId.Military) ? Refusal.Owned : Refusal.None;
            return Names.TryParse(id, out WeaponId w) && (w == now.Primary || w == now.Sidearm || w == now.Melee) ? Refusal.Owned : Refusal.None;
        }

        /// <summary>Como luta quem carrega estes itens. A vida é igual para todos: o que muda é a arma e o colete.</summary>
        public static EnemyDef FighterDef(IReadOnlyList<string> items, SquadId squad)
        {
            var d = RosterRules.Gunner(GunOf(items), squad);
            d.Health = 100;
            d.Armor = Has(items, "military") ? Gears.Get(GearId.Military).Armor : Has(items, "vest") ? Gears.Get(GearId.Vest).Armor : 0;
            return d;
        }
    }
}
