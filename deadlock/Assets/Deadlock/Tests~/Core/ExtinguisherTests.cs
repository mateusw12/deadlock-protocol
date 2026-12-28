using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Extintores: na parede, furados, estourando e nas mãos.</summary>
    public class ExtinguisherTests
    {
        private const float Dt = SimulationRules.FixedDt;

        private static TestArena With(string id, float y = 0, EnemySpawn[] foes = null)
        {
            var a = new TestArena(foes, null, b => b.Prop(id, 0, y, -1.6, 0)); foreach (var e in a.Sim.Enemies) e.Frozen = true;
            a.Input.Pitch = MathF.Atan2(y + Props.Get(id).Size.Y / 2 - 1.6f, 1.6f); a.Run(0.3); a.Events.Clear(); return a;
        }
        private static Canister Can(TestArena a) => a.Sim.Fixtures.Canisters[0];
        private static Vec3 At(TestArena a) => a.Sim.Phys.GetPose(a.Sim.Fixtures.LooseOf(Can(a).Prop).Body).Pos;
        /// <summary>Tiro direto na regra, com o dano pedido.</summary>
        private static void Shoot(TestArena a, float power, Vec3? off = null)
        {
            Vec3 eye = a.Sim.Player.Eye, d = At(a) + (off ?? Vec3.Zero) - eye; float l = d.Length; d *= 1 / l;
            Assert.That(a.Sim.Fixtures.Shot(eye, d, l + 1, G.Sight | G.Loose, out _, power, new Author(a.Sim.Humans[0].Me, WeaponId.Carbine)), Is.True);
        }

        [Test]
        public void TodoExtintorSePegaETemCorpoSolto()
        {
            foreach (string id in CanisterDef.Ids) { Assert.That(CarryDef.Get(id), Is.Not.Null, id); Assert.That(Props.Get(id).Mass, Is.GreaterThan(0), id); }
        }

        [Test]
        public void FicaNaParedeAteSerAtingido()
        {
            var a = With("fire_extinguisher", 0.9f); float y = At(a).Y; a.Run(2); Assert.That(At(a).Y, Is.EqualTo(y).Within(1e-4f));
            Shoot(a, 20); a.Run(1.5); Assert.That(At(a).Y, Is.LessThan(y - 0.4f));
        }

        [Test]
        public void FuradoSoltaNuvemQueTapaAVisaoEAcaba()
        {
            var a = With("fire_extinguisher"); Shoot(a, 20); a.Run(2);
            Assert.That(a.Events.OfType<CanisterLeak>().Count(), Is.EqualTo(1)); Assert.That(Can(a).Venting, Is.True); Assert.That(a.Sim.Grenades.Clouds.Count, Is.InRange(1, GrenadeSystem.PowderMax));
            var c = a.Sim.Grenades.Clouds[0]; Assert.That(a.Sim.Grenades.BlocksSight(c.At + new Vec3(-4, 0.8f, 0), c.At + new Vec3(4, 0.8f, 0)), Is.True);
            a.Run(18); Assert.That(Can(a).Venting, Is.False); Assert.That(Can(a).Charge, Is.EqualTo(0)); Assert.That(a.Sim.Grenades.Clouds, Is.Empty);
        }

        [Test]
        public void GasCarbonicoCorrePeloChao()
        {
            float Ran(string id) { var a = With(id); Shoot(a, 20, new Vec3(0, -0.1f, 0)); var from = At(a); float far = 0; a.Sim.Player.Pos = new Vec3(9, 0, 9); for (int i = 0; i < 300; i++) { a.Run(Dt); far = MathF.Max(far, Vec3.Flat(At(a), from)); } return far; }
            float gas = Ran("extinguisher_co2"), dust = Ran("fire_extinguisher");
            Assert.That(gas, Is.GreaterThan(2)); Assert.That(gas, Is.GreaterThan(dust));
        }

        [Test]
        public void DanoDemaisEstouraFereEDerruba()
        {
            var a = With("fire_extinguisher", 0, new[] { new EnemySpawn { Kind = EnemyKind.Scout, P = new Vec3(0, 0, -2.6f), Yaw = 0 } }); var e = a.Sim.Enemies[0]; float was = e.Health, mine = a.Sim.Player.Health;
            Shoot(a, 40); a.Run(0.1); Assert.That(a.Events.OfType<CanisterBurst>(), Is.Empty);
            Shoot(a, 40); a.Run(0.2); Assert.That(a.Events.OfType<CanisterBurst>().Count(), Is.EqualTo(1)); Assert.That(a.Sim.Fixtures.Canisters, Is.Empty);
            Assert.That(was - e.Health, Is.InRange(25, 65)); Assert.That(mine - a.Sim.Player.Health, Is.InRange(1, 65));
            Assert.That(a.Events.OfType<GrenadeBurst>(), Is.Empty, "é pressão, sem fogo");
        }

        [Test]
        public void VazioNaoEstoura()
        {
            var a = With("extinguisher_old"); Shoot(a, 10); a.Run(12); Assert.That(Can(a).Charge, Is.EqualTo(0));
            Shoot(a, 90); a.Run(0.5); Assert.That(a.Events.OfType<CanisterBurst>(), Is.Empty);
        }

        [Test]
        public void ExplosaoPorPertoEstoura()
        {
            var a = With("fire_extinguisher"); a.Sim.Player.Pos = new Vec3(0, 0, 8); a.Sim.Fixtures.Blast(At(a) + new Vec3(1, 0.3f, 0), new Author(a.Sim.Humans[0].Me, GrenadeId.Frag)); a.Run(0.5);
            Assert.That(a.Events.OfType<CanisterBurst>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void MangueiraCegaDePertoEGastaACarga()
        {
            var a = With("fire_extinguisher", 0, new[] { new EnemySpawn { Kind = EnemyKind.Scout, P = new Vec3(0, 0, -3), Yaw = 0 } }); a.Sim.Enemies[0].Pos = new Vec3(0, 0, -9);
            a.Input.Interact = true; a.Run(Dt); a.Input.Interact = false; a.Run(Dt); Assert.That(a.Sim.Humans[0].Carry, Is.Not.Null);
            a.Input.Pitch = 0; a.Sim.Enemies[0].Pos = new Vec3(0, 0, a.Sim.Player.Pos.Z - 2.5f); a.Input.Spray = true; a.Run(Simulation.PinTime + 0.5);
            Assert.That(a.Sim.Enemies[0].Stunned, Is.GreaterThan(0)); Assert.That(Can(a).Charge, Is.EqualTo(5.5f).Within(0.1f)); Assert.That(a.Sim.Grenades.Clouds.Count, Is.GreaterThan(0));
            a.Input.Spray = false; a.Run(0.1); Assert.That(Can(a).Venting, Is.False);
            a.Input.Spray = true; a.Run(7); Assert.That(Can(a).Charge, Is.EqualTo(0)); Assert.That(Can(a).Venting, Is.False);
        }

        [Test]
        public void PinoSaiAntesDoJatoESoUmaVez()
        {
            var a = With("fire_extinguisher"); a.Input.Interact = true; a.Run(Dt); a.Input.Interact = false; a.Run(Dt); a.Input.Pitch = 0;
            // Largar antes de o pino sair recomeça.
            a.Input.Spray = true; a.Run(Simulation.PinTime * Simulation.PinOut * 0.8f); Assert.That(Can(a).Open, Is.GreaterThan(0)); a.Input.Spray = false; a.Run(Dt); Assert.That(Can(a).Open, Is.EqualTo(0));
            a.Input.Spray = true; a.Run(Simulation.PinTime * 0.8f); Assert.That(a.Events.OfType<CanisterPin>().Count(), Is.EqualTo(1)); Assert.That(Can(a).Venting, Is.False); Assert.That(Can(a).Charge, Is.EqualTo(6));
            a.Run(Simulation.PinTime * 0.3f); Assert.That(Can(a).Venting, Is.True);
            a.Input.Spray = false; a.Run(0.2); a.Input.Spray = true; a.Run(Dt * 2); Assert.That(Can(a).Venting, Is.True); Assert.That(a.Events.OfType<CanisterPin>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void VelhoEstouraNoArremesso()
        {
            foreach (var (id, bursts) in new[] { ("extinguisher_old", true), ("extinguisher_co2", false) })
            {
                var a = With(id); a.Input.Interact = true; a.Run(Dt); a.Input.Interact = false; a.Run(Dt); Assert.That(a.Sim.Humans[0].Carry, Is.Not.Null, id);
                a.Input.Pitch = -0.2f; a.Input.Aim = true; a.Run(0.8); a.Input.Aim = false; a.Run(2.5);
                Assert.That(a.Events.OfType<CanisterBurst>().Any(), Is.EqualTo(bursts), id);
            }
        }

        [Test]
        public void NuvensDeExtintorTemLimite()
        {
            var a = With("fire_extinguisher"); for (int i = 0; i < 12; i++) { a.Sim.Grenades.Powder(new Vec3(i * 2 - 12, 0.2f, 6), 0.6f, 6); a.Run(0.2); }
            Assert.That(a.Sim.Grenades.Clouds.Count(c => c.Age < c.Life * 0.55f), Is.LessThanOrEqualTo(GrenadeSystem.PowderMax));
        }
    }
}
