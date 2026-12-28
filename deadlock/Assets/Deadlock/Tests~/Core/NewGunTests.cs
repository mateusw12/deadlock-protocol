using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Varn .45, Lodek 9, Bacamarte, Hadrek 45, Coral e Terçado.</summary>
    public class NewGunTests
    {
        [TestCase(WeaponId.Magnum, 40, 270, 9, 800, WeaponSlot.Sidearm)]
        [TestCase(WeaponId.Grease, 26, 560, 25, 1300, WeaponSlot.Primary)]
        [TestCase(WeaponId.Sawnoff, 12, 200, 2, 1100, WeaponSlot.Sidearm)]
        [TestCase(WeaponId.Support, 28, 620, 45, 3000, WeaponSlot.Primary)]
        [TestCase(WeaponId.Silent, 23, 650, 30, 1700, WeaponSlot.Primary)]
        public void FichaCombinada(WeaponId id, float damage, float rate, int capacity, int cost, WeaponSlot slot)
        {
            var w = Weapons.Get(id);
            Assert.That((w.Damage, w.FireRate, w.Capacity, w.Cost, w.Slot), Is.EqualTo((damage, rate, capacity, cost, slot)));
            Assert.That(ArsenalRules.Catalog.Any(p => p.Id == Names.Of(id) && p.Price == cost));
            Assert.That(Attachments.For(id), Has.None.EqualTo(AttachmentId.Scope2).And.None.EqualTo(AttachmentId.Scope4));
        }

        [Test]
        public void CoralNaoAceitaNadaNaBocaEBacamarteNaoAceitaNada()
        {
            Assert.That(Attachments.For(WeaponId.Silent).Select(a => Attachments.Get(a).Slot), Has.None.EqualTo(AttachmentSlot.Muzzle));
            Assert.That(Attachments.For(WeaponId.Sawnoff), Is.Empty);
        }

        [TestCase(20f, false)]
        [TestCase(8f, true)]
        public void CoralSoEOuvidaDePertoENaoApareceNoMapa(float far, bool heard)
        {
            // De costas para quem atira: só o som pode avisar.
            var a = new TestArena(new[] { TestArena.Foe(0, far - 1, System.MathF.PI) }, k => k.Primary = WeaponId.Silent); var e = a.Sim.Enemies[0];
            a.Run(0.5); Assert.That(e.State, Is.EqualTo(AIState.Patrol)); a.Input.FireTap = true; a.Run(0.1);
            Assert.That(a.Of<PlayerShot>().Single().Quiet); Assert.That(e.State != AIState.Patrol, Is.EqualTo(heard));
        }

        [Test]
        public void BotComCoralTambemESilencioso()
        {
            var d = AttachmentRules.Fit(RosterRules.Gunner(WeaponId.Silent, SquadId.Rust), null);
            Assert.That((d.Quiet, d.Flash, d.Kit), Is.EqualTo((12f, 0.05f, (AttachmentId[])null)));
            var loud = AttachmentRules.Fit(RosterRules.Gunner(WeaponId.Smg, SquadId.Rust), null); Assert.That((loud.Quiet, loud.Flash), Is.EqualTo((0f, 1f)));
        }

        [Test]
        public void FacaoAlcancaMaisQueAFacaEDemoraMais()
        {
            MeleeAttack m = Weapons.Get(WeaponId.Machete).Melee.Slash, k = Weapons.Get(WeaponId.Knife).Melee.Slash;
            Assert.That((m.Damage, m.Reach, Weapons.Get(WeaponId.Machete).Cost), Is.EqualTo((55f, 2.2f, 1100)));
            Assert.That(m.Interval > k.Interval && m.Reach > k.Reach && m.Damage / m.Interval < k.Damage / k.Interval);
            Assert.That(Weapons.All.Where(w => w.Melee != null).Select(w => w.Id.Blade()), Is.All.True);
            Assert.That(Weapons.All.Count(w => w.Id.Blade()), Is.EqualTo(3));
        }

        [Test]
        public void LaminaCompradaFicaGuardadaEValeNoGolpe()
        {
            var a = new TestArena(loadout: k => k.Primary = WeaponId.Smg); var p = a.Sim.Player; var shop = new FreeShop(p) { Money = 3000 };
            int At(string id) => FreeShopRules.Stock.ToList().FindIndex(i => i.Id == id) + 1;
            Assert.That(shop.Buy(At("machete"), _ => { }), Is.EqualTo(1100));
            Assert.That((p.Slots[2].Def.Id, p.Weapon.Def.Id, p.Melee.Def.Slash.Reach), Is.EqualTo((WeaponId.Machete, WeaponId.Smg, 2.2f)));
            Assert.That(shop.Buy(At("machete"), _ => { }), Is.Null); Assert.That(shop.Items.Take(3), Is.EqualTo(new[] { "smg", "pistol", "machete" }));
            shop.Buy(At("vest"), _ => { }); Assert.That(p.Slots[2].Def.Id, Is.EqualTo(WeaponId.Machete));
        }

        [Test]
        public void NaBombaALaminaVaiEmboraComOsItens()
        {
            var items = new[] { "machete", "smg" }; var o = ArsenalRules.Outfit(items);
            Assert.That((o.Primary, o.Sidearm, o.Melee), Is.EqualTo((WeaponId.Smg, WeaponId.Pistol, WeaponId.Machete)));
            Assert.That((ArsenalRules.Unfit("machete", items, Side.Attack), ArsenalRules.Unfit("karambit", items, Side.Attack)), Is.EqualTo((Refusal.Owned, Refusal.None)));
            Assert.That(ArsenalRules.Outfit(new string[0]).Melee, Is.EqualTo(WeaponId.Knife));
        }
    }
}
