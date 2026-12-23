using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/doctrine.test.ts, a parte que não precisa da simulação; o resto está em DoctrinePlayTests.cs
    public class DoctrineTests
    {
        private static Vec3 At(float x, float z, float y = 0) => new Vec3(x, y, z);
        private static bool IsNade(Purchase p) => Names.TryParse<GrenadeId>(p.Id, out _);

        // ---- quem usa estratégia

        [Test] public void SoOsBotsDoDificilEDoMuitoDificil()
        {
            var plans = new[] { BotSkill.Easy, BotSkill.Normal, BotSkill.Hard, BotSkill.Extreme }.Select(s => MatchConfigRules.FreeLevel(Levels.Get(0), s).Difficulty.Doctrine != null);
            Assert.That(plans, Is.EqualTo(new[] { false, false, true, true }));
            for (int i = 0; i < 5; i++) Assert.That(Levels.Get(i).Difficulty.Doctrine, Is.Null);
        }

        [Test] public void NoModoComBombaCompramGranadasSoComOQueSobra([Values] Side side)
        {
            var none = new string[0];
            for (int seat = 0; seat < 5; seat++) foreach (int money in new[] { BombRules.StartMoney, 2500, BombRules.MaxMoney })
            {
                List<Purchase> plain = ArsenalRules.Shopping(seat, money, none, side), smart = ArsenalRules.Shopping(seat, money, none, side, true);
                Assert.That(smart.Take(plain.Count).Select(p => (p.Id, p.Price)), Is.EqualTo(plain.Select(p => (p.Id, p.Price))));
                Assert.That(smart.Sum(p => p.Price), Is.LessThanOrEqualTo(money));
                Assert.That(plain.Any(IsNade), Is.False);
            }
            Assert.That(ArsenalRules.Shopping(0, BombRules.MaxMoney, none, Side.Attack, true).Count(IsNade), Is.EqualTo(2));
        }

        // ---- posições

        /// <summary>Mureta de 1,2 m em z = -4 e parede alta em x = 6.</summary>
        private static (IPhysicsWorld, NavGrid) Field()
        {
            var b = new LevelBuilder();
            b.Floor(-20, -20, 20, 20, "concrete");
            b.Box(new Vec3(0, 0.6f, -4), new Vec3(6, 1.2f, 0.5f), "concrete");
            b.Box(new Vec3(6, 1.5f, -10), new Vec3(0.5f, 3, 8), "concrete");
            var level = new LevelDef { Id = "campo", Solids = b.Solids, Props = b.Props, Fixtures = b.Fixtures, BoundsMin = new Vec3(-20, -2, -20), BoundsMax = new Vec3(20, 6, 20) };
            var phys = new ManagedPhysics(level);
            return (phys, new NavGrid(phys, level));
        }

        [Test] public void APosicaoDeTiroVeOAlvoEPrefereFicarAtrasDaMureta()
        {
            (IPhysicsWorld phys, NavGrid nav) = Field();
            int covered = 0;
            for (int i = 0; i < 20; i++)
            {
                Vec3? p = DoctrineRules.FightingSpot(nav, phys, new Rng(i + 1), new Stand { Me = At(0, -1), Target = new Foe(At(0, -14), 1.6f), Others = new List<Foe>(), Mates = new List<Vec3>(), Near = 4, Far = 20, Reach = 6 });
                Assert.That(p, Is.Not.Null);
                if (p.Value.Z > -4 && MathF.Abs(p.Value.X) < 3.2f) covered++;
            }
            Assert.That(covered, Is.GreaterThan(12));
        }

        [Test] public void AVoltaTerminaDeLadoOuPorTrasDoAlvo()
        {
            (IPhysicsWorld phys, NavGrid nav) = Field(); Vec3 target = At(0, -8);
            for (int i = 0; i < 10; i++)
            {
                Vec3? p = DoctrineRules.FlankSpot(nav, phys, new Rng(i + 1), At(0, 2), new Foe(target, 1.6f), At(0, 3), 7);
                Assert.That(p, Is.Not.Null);
                Assert.That(DoctrineRules.Angle(p.Value, At(0, 3), target), Is.GreaterThan(0.9f));
            }
        }

        [Test] public void OArcoCaiOndeSePediuEParedeAteOTetoOImpede()
        {
            (IPhysicsWorld phys, _) = Field(); Vec3 from = At(0, 0, 1.6f), v = DoctrineRules.Arc(phys, from, At(0, -12, 0.1f), 1.45f).Value;
            float t = 12 / -v.Z;
            Assert.That(from.Y + v.Y * t - 5.5f * t * t, Is.EqualTo(0.1f).Within(0.05f));
            Assert.That(DoctrineRules.Arc(phys, from, At(0, -60, 0.1f), 1.45f), Is.Null);
        }
    }
}
