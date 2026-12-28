using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class AttachmentTests
    {
        private static WeaponDef Fit(WeaponId w, params AttachmentId[] kit) => AttachmentRules.Fit(Weapons.Get(w), kit);
        private static Action<Loadout> With(WeaponId w, params AttachmentId[] kit) => k => { k.Primary = w; k.Kits = new Dictionary<WeaponId, AttachmentId[]> { [w] = kit }; };

        [Test]
        public void TabelaSegueOEnumETodosTemPrecoECabemEmAlgumaArma()
        {
            foreach (AttachmentId id in Enum.GetValues(typeof(AttachmentId)))
            {
                var a = Attachments.Get(id); if (id == AttachmentId.None) { Assert.That(a, Is.Null); continue; }
                Assert.That((a.Id, a.Price > 0, Weapons.All.Any(w => Attachments.For(w.Id).Contains(id))), Is.EqualTo((id, true, true)));
            }
        }

        [Test]
        public void TodoAcessorioAjudaECobra()
        {
            // Sinal de cada fator: 1 é melhor maior, -1 é melhor menor.
            foreach (var a in Attachments.All)
            {
                var good = new List<bool>(); void See(float v, int sign) { if (v != 1) good.Add(v > 1 == sign > 0); }
                See(a.Damage, 1); See(a.Reach, 1); See(a.Capacity, 1); See(a.Mobility, 1); See(a.Pierce, 1); See(a.ZoomKeep, 1);
                foreach (float v in new[] { a.Recoil, a.RecoilSide, a.Spread, a.HipSpread, a.AimSpread, a.AimTime, a.Reload, a.Flash, a.Brace }) See(v, -1);
                if (a.Quiet > 0 || a.Zoom > 0 || a.Butt > 0) good.Add(true);
                Assert.That((good.Contains(true), good.Contains(false)), Is.EqualTo((true, true)), a.Name);
            }
        }

        [Test]
        public void SemAcessorioAFichaEAMesma() => Assert.That((Fit(WeaponId.Carbine), Fit(WeaponId.Knife, AttachmentId.Silencer), AttachmentRules.Fit(Weapons.Get(WeaponId.Smg), null)), Is.EqualTo((Weapons.Get(WeaponId.Carbine), Weapons.Get(WeaponId.Knife), Weapons.Get(WeaponId.Smg))));

        [Test]
        public void FichaOriginalNaoMuda()
        {
            var g = Weapons.Get(WeaponId.Battle); var before = (g.Capacity, g.Recoil, g.Range, g.AimZoom, g.Quiet);
            var w = Fit(WeaponId.Battle, AttachmentId.Silencer, AttachmentId.BigMag, AttachmentId.Scope2);
            Assert.That((g.Capacity, g.Recoil, g.Range, g.AimZoom, g.Quiet), Is.EqualTo(before));
            Assert.That((w.Capacity, w.AimZoom, w.Quiet, w.Kit.Length), Is.EqualTo((40, 0.5f, 12f, 3))); Assert.That(w.Range, Is.LessThan(g.Range));
        }

        [Test]
        public void UmPorEncaixeEAteTres()
        {
            Assert.That(AttachmentRules.Clean(WeaponId.Battle, new[] { AttachmentId.Holographic, AttachmentId.Scope4, AttachmentId.Silencer, AttachmentId.Silencer, AttachmentId.Laser, AttachmentId.BigMag }), Is.EqualTo(new[] { AttachmentId.Holographic, AttachmentId.Silencer, AttachmentId.Laser }));
            Assert.That(AttachmentRules.Clean(WeaponId.Shotgun, new[] { AttachmentId.Silencer, AttachmentId.None, AttachmentId.Laser }), Is.EqualTo(new[] { AttachmentId.Laser }));
        }

        [Test]
        public void LunetaSoEmFuzilSemMiraPropria()
        {
            WeaponId[] With(params AttachmentId[] any) => Weapons.All.Where(w => Attachments.For(w.Id).Any(any.Contains)).Select(w => w.Id).ToArray();
            Assert.That(With(AttachmentId.Scope2, AttachmentId.Scope4), Is.EquivalentTo(new[] { WeaponId.Battle, WeaponId.Lever }));
            Assert.That(With(AttachmentId.RedDot, AttachmentId.Holographic).Intersect(new[] { WeaponId.Shotgun, WeaponId.Pump, WeaponId.Drum, WeaponId.Lmg }), Is.Empty);
        }

        [Test]
        public void JogadorCarregaERecarregaComOAcessorio()
        {
            var a = new TestArena(loadout: With(WeaponId.Carbine, AttachmentId.BigMag)); var w = a.Sim.Player.Slots[0];
            Assert.That((w.Ammo, w.Capacity, w.Def.Kit[0]), Is.EqualTo((40, 40, AttachmentId.BigMag))); Assert.That(w.ReloadTime, Is.EqualTo(2.2f * 1.15f).Within(1e-4));
            w.Ammo = 0; a.Run(0.5); a.Input.Reload = true; a.Run(3); Assert.That(w.Ammo, Is.EqualTo(40));
        }

        [TestCase(20f, false)]
        [TestCase(8f, true)]
        public void SilenciadorSoEOuvidoDePerto(float far, bool heard)
        {
            var a = new TestArena(new[] { TestArena.Foe(0, far - 1, MathF.PI) }, With(WeaponId.Smg, AttachmentId.Silencer)); var e = a.Sim.Enemies[0];
            Assert.That(Hears(a, e), Is.EqualTo(heard));
        }
        [Test]
        public void SemSilenciadorOuveDeLonge() { var a = new TestArena(new[] { TestArena.Foe(0, 18, MathF.PI) }, With(WeaponId.Smg)); Assert.That(Hears(a, a.Sim.Enemies[0]), Is.True); }
        // De costas para quem atira: só o som pode avisar.
        private static bool Hears(TestArena a, Enemy e) { a.Run(0.5); Assert.That(e.State, Is.EqualTo(AIState.Patrol)); a.Input.FireTap = true; a.Run(0.1); Assert.That(a.Of<PlayerShot>().Count, Is.EqualTo(1)); return e.State != AIState.Patrol; }

        [Test]
        public void MirarFicaMaisRapidoOuMaisLento()
        {
            float Aim(params AttachmentId[] kit) { var a = new TestArena(loadout: With(WeaponId.Battle, kit)); a.Run(0.5); a.Input.Aim = true; a.Run(0.1); return a.Sim.Player.Aim; }
            Assert.That(Aim(AttachmentId.AngledGrip), Is.GreaterThan(Aim())); Assert.That(Aim(AttachmentId.Scope4), Is.LessThan(Aim()));
        }

        [Test]
        public void LaserSoAjudaSemMirar()
        {
            float Spread(bool aim, params AttachmentId[] kit) { var a = new TestArena(loadout: With(WeaponId.Carbine, kit)); a.Run(0.5); a.Input.Aim = aim; a.Run(2); return a.Sim.Player.Spread; }
            Assert.That(Spread(false, AttachmentId.Laser), Is.EqualTo(Spread(false) * 0.75f).Within(1e-4)); Assert.That(Spread(true, AttachmentId.Laser), Is.EqualTo(Spread(true)).Within(1e-3));
        }

        [Test]
        public void BipeSoValeAgachadoEParado()
        {
            float Kick(bool crouch, params AttachmentId[] kit) { var a = new TestArena(loadout: With(WeaponId.Lmg, kit)); a.Input.Crouch = crouch; a.Run(0.6); a.Sim.Player.AddKick(1, 0); return a.Sim.Player.KickPitch; }
            Assert.That(Kick(false, AttachmentId.Bipod), Is.EqualTo(Kick(false)).Within(1e-6)); Assert.That(Kick(true, AttachmentId.Bipod), Is.EqualTo(Kick(true) * 0.55f).Within(1e-6));
        }

        [Test]
        public void PerfuranteVenceTabuaQueAComumNaoVence()
        {
            bool Through(params AttachmentId[] kit)
            {
                var a = new TestArena(new[] { TestArena.Foe(0, -8) }, With(WeaponId.Carbine, kit), b => b.Box(new Vec3(0, 1.5f, -4), new Vec3(6, 3, 0.3f), "wood")); a.Sim.Enemies[0].Pos = new Vec3(0, 0, -8);
                a.Run(0.4); a.Input.Aim = true; a.Run(0.5); a.Input.FireTap = true; a.Run(0.2); return a.Of<EnemyHit>().Count > 0;
            }
            Assert.That((Through(), Through(AttachmentId.PiercingMag)), Is.EqualTo((false, true)));
        }

        [Test]
        public void CoronhaPesadaMachucaMais() => Assert.That(MeleeRules.Butt(Fit(WeaponId.Carbine, AttachmentId.HeavyStock)).Damage, Is.EqualTo(MeleeRules.Butt(Weapons.Get(WeaponId.Carbine)).Damage + 10));

        [Test]
        public void BotLevaMaisAcessoriosNosNiveisDificeis()
        {
            foreach (var weapon in Weapons.All) foreach (BotSkill skill in Enum.GetValues(typeof(BotSkill))) for (int seat = 0; seat < 16; seat++)
            {
                var kit = AttachmentRules.BotKit(weapon.Id, skill, seat); Assert.That(AttachmentRules.Clean(weapon.Id, kit), Is.EqualTo(kit)); Assert.That(kit.Length, Is.LessThanOrEqualTo((int)skill));
                if (weapon.Id == WeaponId.Carbine) Assert.That(kit.Length, Is.EqualTo((int)skill));
            }
        }

        [Test]
        public void ListaComumNaoMudaAoEquiparBot()
        {
            var plain = RosterRules.Gunner(WeaponId.Carbine, SquadId.Rust); float error = plain.AimError; var d = AttachmentRules.Fit(plain, new[] { AttachmentId.Compensator, AttachmentId.VerticalGrip });
            Assert.That(plain.AimError, Is.EqualTo(error)); Assert.That(d.AimError, Is.LessThan(error)); Assert.That(plain.Kit, Is.Null);
        }

        // ---- perfil

        [Test]
        public void CompraUmaVezEUsaEmTodaArmaEmQueCabe()
        {
            var p = new Profile { Coins = 1500 }; Assert.That(ProfileRules.Fit(p, WeaponId.Smg, AttachmentId.Silencer, true), Is.False);
            Assert.That((ProfileRules.Buy(p, AttachmentId.Silencer), p.Coins, ProfileRules.Buy(p, AttachmentId.Silencer), ProfileRules.Buy(p, AttachmentId.Laser)), Is.EqualTo((true, 300, false, false)));
            Assert.That((ProfileRules.Fit(p, WeaponId.Smg, AttachmentId.Silencer, true), ProfileRules.Fit(p, WeaponId.Pistol, AttachmentId.Silencer, true), ProfileRules.Fit(p, WeaponId.Pump, AttachmentId.Silencer, true)), Is.EqualTo((true, true, false)));
        }

        [Test]
        public void EncaixeOcupadoTrocaEQuartoNaoEntra()
        {
            var p = new Profile { Coins = 99999 }; foreach (var a in Attachments.All) ProfileRules.Buy(p, a.Id); bool On(AttachmentId id) => ProfileRules.Fit(p, WeaponId.Battle, id, true);
            Assert.That(On(AttachmentId.Holographic) && On(AttachmentId.Laser) && On(AttachmentId.BigMag), Is.True); Assert.That(On(AttachmentId.Bipod), Is.False);
            Assert.That(On(AttachmentId.Scope4), Is.True); Assert.That(p.Kits[WeaponId.Battle], Is.EquivalentTo(new[] { AttachmentId.Scope4, AttachmentId.Laser, AttachmentId.BigMag }));
            Assert.That(ProfileRules.Fit(p, WeaponId.Battle, AttachmentId.Laser, false), Is.True); Assert.That(On(AttachmentId.Bipod), Is.True);
        }

        [Test]
        public void GravaELeSoOQueFoiComprado()
        {
            var p = new Profile { Coins = 5000 }; ProfileRules.Buy(p, AttachmentId.Silencer); ProfileRules.Buy(p, AttachmentId.Holographic); ProfileRules.Fit(p, WeaponId.Smg, AttachmentId.Silencer, true); ProfileRules.Fit(p, WeaponId.Smg, AttachmentId.Holographic, true);
            string raw = ProfileRules.Write(p); var b = ProfileRules.Parse(raw); Assert.That(b.Parts, Is.EquivalentTo(p.Parts)); Assert.That(b.Kits[WeaponId.Smg], Is.EqualTo(p.Kits[WeaponId.Smg])); Assert.That(ProfileRules.Write(b), Is.EqualTo(raw));
            var c = ProfileRules.Parse("{\"version\":1,\"parts\":[\"laser\",\"x\",7],\"kits\":{\"smg\":[\"silencer\",\"laser\",3],\"pump\":\"laser\",\"y\":[\"laser\"]}}");
            Assert.That(c.Parts, Is.EquivalentTo(new[] { AttachmentId.Laser })); Assert.That(c.Kits.Keys, Is.EquivalentTo(new[] { WeaponId.Smg })); Assert.That(c.Kits[WeaponId.Smg], Is.EqualTo(new[] { AttachmentId.Laser }));
        }
    }
}
