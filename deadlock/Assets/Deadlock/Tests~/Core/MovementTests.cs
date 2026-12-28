using System;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/movement.test.ts
    public class MovementTests
    {
        private const double Dt = 1.0 / 60;
        private static float Speed(Player p) => Mathx.Hypot(p.Vel.X, p.Vel.Z);
        private static int Jumps(TestArena a) => a.Of<Jump>().Count;

        /// <summary>TestArena sem inimigos, com o jogador assentado em `z` e olhando para -Z.</summary>
        private static TestArena Stage(float z = 15, Action<LevelBuilder> build = null, float y = 0)
        {
            var a = new TestArena(build: build);
            a.Sim.Player.Pos = new Vec3(a.Sim.Player.Pos.X, y + 0.02f, z);
            a.Run(0.2);
            a.Events.Clear();
            return a;
        }
        /// <summary>Segundos até a condição valer.</summary>
        private static double Time(TestArena a, Func<bool> until)
        {
            int n = 0;
            while (!until()) { if (n++ > 600) throw new Exception("nunca aconteceu"); a.Run(Dt); }
            return n * Dt;
        }
        private static void Tap(TestArena a) { a.Input.Jump = true; a.Run(Dt); a.Input.Jump = false; }
        /// <summary>Bloco de 2 m de altura que termina em z = 0.</summary>
        private static void Ledge(LevelBuilder b) => b.Block(-3, 0, 0, 3, 2, 18, "concrete");
        /// <summary>Anda até sair da borda e para no primeiro passo no ar.</summary>
        private static TestArena OffLedge() { var a = Stage(3, Ledge, 2); a.Input.Forward = 1; Time(a, () => !a.Sim.Player.Grounded); return a; }
        /// <summary>Maior altura dos pés até tocar o chão de novo.</summary>
        private static float Apex(TestArena a) { float top = a.Sim.Player.Pos.Y; Time(a, () => { top = MathF.Max(top, a.Sim.Player.Pos.Y); return a.Sim.Player.Grounded; }); return top; }
        /// <summary>Passos no ar de um pulo parado.</summary>
        private static int AirSteps() { var a = Stage(); Tap(a); return (int)Math.Round(Time(a, () => a.Sim.Player.Grounded) / Dt); }

        [Test]
        public void ApertadoUmInstanteAntesDoChaoSaiAoTocar()
        {
            int n = AirSteps();
            foreach (int early in new[] { 1, 3, 6 })
            {
                var a = Stage();
                Tap(a);
                a.Run((n - early) * Dt);
                Assert.That(a.Sim.Player.Grounded, Is.False);
                Tap(a);
                a.Run(0.15);
                Assert.That(Jumps(a), Is.EqualTo(2), $"early {early}");
                Assert.That(a.Sim.Player.Vel.Y, Is.GreaterThan(0));
            }
        }

        [Test]
        public void PedidoVelhoDemaisVence()
        {
            var a = Stage(); int n = AirSteps();
            Tap(a);
            a.Run((n - 10) * Dt);
            Tap(a);
            a.Run(0.6);
            Assert.That(Jumps(a), Is.EqualTo(1));
        }

        /// <summary>Cai parado de `y` metros e devolve a arena já no chão.</summary>
        private static TestArena Fallen(float y)
        {
            var a = Stage(); var p = a.Sim.Player; p.Armor = 50; p.Pos = new Vec3(p.Pos.X, y, p.Pos.Z); p.Grounded = false;
            a.Run(3, () => a.Of<Land>().Count > 0);
            Assert.That(a.Of<Land>().Count, Is.EqualTo(1));
            return a;
        }

        [Test]
        public void QuedaAltaFereSemContarOColete()
        {
            Assert.That(Fallen(2).Of<PlayerHit>(), Is.Empty);
            var mid = Fallen(3.6f); var high = Fallen(7); float full = mid.Sim.Player.Loadout.Stats.MaxHealth;
            Assert.That(mid.Sim.Player.Health, Is.InRange(full - 20, full - 5));
            Assert.That(high.Sim.Player.Health, Is.LessThan(mid.Sim.Player.Health - 20));
            Assert.That(high.Sim.Player.Armor, Is.EqualTo(50));
            Assert.That(Fallen(18).Sim.Player.Alive, Is.False);
        }

        [Test]
        public void PuloNoPlanoNaoFere()
        {
            var a = Stage(); Tap(a); a.Run(1);
            Assert.That(a.Of<PlayerHit>(), Is.Empty);
        }

        [Test]
        public void SegurarATeclaNaoRepete()
        {
            var a = Stage();
            a.Input.Jump = true;
            a.Run(2);
            Assert.That(Jumps(a), Is.EqualTo(1));
        }

        [Test]
        public void LogoDepoisDaBordaAindaPulaComAAlturaDeSempre()
        {
            var flat = Stage(); float y = flat.Sim.Player.Pos.Y;
            Tap(flat);
            float height = Apex(flat) - y;
            foreach (int late in new[] { 0, 3, 5 })
            {
                var a = OffLedge();
                a.Run(late * Dt);
                float from = a.Sim.Player.Pos.Y;
                Assert.That(a.Sim.Player.Grounded, Is.False);
                Tap(a);
                Assert.That(Jumps(a), Is.EqualTo(1), $"late {late}");
                TestArena.Near(Apex(a) - from, height, 2);
            }
        }

        [Test]
        public void PassadaAMargemDaBordaNaoPula()
        {
            var a = OffLedge();
            a.Run(0.12);
            Tap(a);
            a.Run(0.1);
            Assert.That(Jumps(a), Is.EqualTo(0));
        }

        [Test]
        public void NuncaPuloDuplo()
        {
            var a = Stage();
            for (int i = 0; i < 12; i++) { Tap(a); a.Run(Dt); }
            Assert.That(Jumps(a), Is.EqualTo(1));
            var b = OffLedge();
            for (int i = 0; i < 10; i++) { Tap(b); b.Run(Dt); }
            Assert.That(Jumps(b), Is.EqualTo(1));
        }

        [Test]
        public void LancadoPorExplosaoNaoGanhaAMargem()
        {
            var a = Stage();
            a.Sim.Player.Shove(0, 3, 0);
            a.Run(Dt);
            Tap(a);
            Assert.That(Jumps(a), Is.EqualTo(0));
        }

        [Test]
        public void AgachadoNaoPulaNemDepoisAoLevantar()
        {
            var a = Stage();
            a.Input.Crouch = true;
            a.Run(0.3);
            Tap(a);
            a.Input.Crouch = false;
            a.Run(0.5);
            Assert.That(Jumps(a), Is.EqualTo(0));
            // Pedido feito em pé, no ar, e perdido ao agachar antes do chão.
            var b = Stage(); int n = AirSteps();
            Tap(b);
            b.Run((n - 5) * Dt);
            Tap(b);
            b.Input.Crouch = true;
            b.Run(Dt);
            b.Input.Crouch = false;
            b.Run(0.4);
            Assert.That(Jumps(b), Is.EqualTo(1));
        }

        [Test]
        public void RenascerEResgateDeQuedaEsquecemOPedidoEAMargem()
        {
            var a = Stage(); int n = AirSteps();
            Tap(a);
            a.Run((n - 5) * Dt);
            Tap(a);
            a.Sim.Player.Respawn(new Vec3(0, 0, 10), 0);
            a.Run(0.3);
            Assert.That(Jumps(a), Is.EqualTo(1));

            // Sai pela beira do mapa e aperta pulo pouco antes de ser trazido de volta.
            var b = Stage(-18); var p = b.Sim.Player;
            b.Input.Forward = 1;
            Time(b, () => p.Pos.Y < -5.4f);
            b.Input.Forward = 0;
            b.Input.Jump = true;
            Assert.That(Time(b, () => p.Pos.Y > -1), Is.LessThan(0.1));
            b.Run(0.3);
            Assert.That(Jumps(b), Is.EqualTo(0));
        }

        /// <summary>Corre ou anda reto por tempo bastante para chegar à velocidade máxima.</summary>
        private static TestArena Moving(bool sprint) { var a = Stage(); a.Input.Forward = 1; a.Input.Sprint = sprint; a.Run(1.2); return a; }

        [Test]
        public void VelocidadeMaximaIgualRetoENaDiagonal()
        {
            foreach (var (sprint, want) in new[] { (false, 4.4f), (true, 6.5f) })
            {
                var a = Stage(); var stats = a.Sim.Player.Loadout.Stats; float top = want * stats.SpeedMul * a.Sim.Player.Weapon.Def.Mobility;
                a.Input.Forward = 1;
                a.Input.Sprint = sprint;
                a.Run(1.2);
                TestArena.Near(Speed(a.Sim.Player), top, 1);
                a.Input.Right = 1;
                for (int i = 0; i < 60; i++) { a.Run(Dt); Assert.That(Speed(a.Sim.Player), Is.LessThan(top + 0.01f)); }
                TestArena.Near(Speed(a.Sim.Player), top, 1);
            }
        }

        [Test]
        public void ArrancaEmAte016SemSaltoDeVelocidade()
        {
            float top = Speed(Moving(true).Sim.Player); var a = Stage();
            a.Input.Forward = 1;
            a.Input.Sprint = true;
            a.Run(Dt);
            Assert.That(Speed(a.Sim.Player), Is.LessThan(top * 0.3f));
            Assert.That(Time(a, () => Speed(a.Sim.Player) > top * 0.9f) + Dt, Is.LessThan(0.16));
        }

        [Test]
        public void ParaEmMenosDe02E035mSemTravarNumPasso()
        {
            var a = Moving(true); var p = a.Sim.Player; float z = p.Pos.Z, v = Speed(p);
            a.Input.Forward = 0;
            a.Run(Dt);
            Assert.That(Speed(p), Is.GreaterThan(v * 0.65f));
            Assert.That(Time(a, () => Speed(p) == 0), Is.LessThan(0.2));
            Assert.That(z - p.Pos.Z, Is.GreaterThan(0.15f));
            Assert.That(z - p.Pos.Z, Is.LessThan(0.35f));
        }

        [Test]
        public void InverteDeUmLadoParaOOutroEmAte02()
        {
            var a = Stage(0); var p = a.Sim.Player;
            a.Input.Right = 1;
            a.Run(1);
            float v = p.Vel.X;
            a.Input.Right = -1;
            a.Run(Dt);
            Assert.That(p.Vel.X, Is.GreaterThan(0));
            Assert.That(Time(a, () => p.Vel.X < -v * 0.9f), Is.LessThan(0.2));
        }

        [Test]
        public void DeCorrerParaAndarEAoMirarAVelocidadeMudaAosPoucos()
        {
            // O controlador perde um pouco da velocidade em passos isolados; a folga é para isso.
            foreach (var change in new Action<TestArena>[] { a => a.Input.Sprint = false, a => { a.Input.Sprint = false; a.Input.Aim = true; } })
            {
                var a = Moving(true); var p = a.Sim.Player;
                change(a);
                float last = Speed(p);
                for (int i = 0; i < 40; i++) { a.Run(Dt); Assert.That(Speed(p), Is.LessThan(last + 0.1f)); Assert.That(last - Speed(p), Is.LessThan(0.7f)); last = Speed(p); }
            }
        }

        [Test]
        public void NoArInverterNaoViraORumoComoNoChao()
        {
            var a = Moving(true); var p = a.Sim.Player; float z = p.Pos.Z;
            Tap(a);
            a.Input.Forward = -1;
            a.Run(0.25);
            Assert.That(p.Vel.Z, Is.LessThan(0));
            Time(a, () => p.Grounded);
            Assert.That(z - p.Pos.Z, Is.GreaterThan(0.8f));
        }

        [Test]
        public void AlturaEAlcanceDoPuloIguaisAosDeAntes()
        {
            foreach (var (sprint, reach) in new[] { (false, 2.97f), (true, 4.37f) })
            {
                var a = Moving(sprint); var p = a.Sim.Player; float y = p.Pos.Y, z = p.Pos.Z;
                Tap(a);
                TestArena.Near(Apex(a) - y, 0.867, 2);
                Assert.That(MathF.Abs(z - p.Pos.Z - reach), Is.LessThan(0.06f));
            }
        }

        [Test]
        public void DeslizaNaParedeSemAcumularVelocidadeContraEla()
        {
            var a = Stage(15, b => b.Block(1, 0, -19, 1.4, 3, 19, "concrete")); var p = a.Sim.Player;
            a.Input.Forward = a.Input.Right = 1;
            a.Run(1.5);
            Assert.That(p.Vel.X, Is.LessThan(0.1f));
            Assert.That(-p.Vel.Z, Is.GreaterThan(3));
            a.Input.Forward = 0;
            a.Input.Right = -1;
            a.Run(0.1);
            Assert.That(p.Vel.X, Is.LessThan(-3));
        }

        [Test]
        public void SobeEDesceEscadaCorrendoEAndando()
        {
            foreach (bool sprint in new[] { false, true })
            {
                var a = Stage(15, b => { b.Stairs(0, 5, "-z", 3, 0, 2, 4, "concrete"); b.Block(-3, 0, -6, 3, 2, 1, "concrete"); }); var p = a.Sim.Player;
                a.Input.Forward = 1;
                a.Input.Sprint = sprint;
                Time(a, () => p.Pos.Z < -1);
                TestArena.Near(p.Pos.Y, 2, 1);
                a.Input.Forward = -1;
                Time(a, () => p.Pos.Z > 8);
                TestArena.Near(p.Pos.Y, 0, 1);
            }
        }

        [Test]
        public void ObjetoSoltoNaoLevantaOBot()
        {
            var a = new TestArena(new[] { TestArena.Foe(3, -10) }, build: b => b.Prop("trash_can", 0, 0, -10));
            var e = a.Sim.Enemies[0];
            e.Pos = new Vec3(0, 0, -10);
            a.Run(0.5);
            Assert.That(e.Pos.Y, Is.LessThan(0.05f));
        }
    }
}
