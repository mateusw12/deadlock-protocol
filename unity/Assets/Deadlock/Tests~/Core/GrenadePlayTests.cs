using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/grenadePlay.test.ts
    public class GrenadePlayTests
    {
        private static GrenadeCounts Counts(int frag = 0, int smoke = 0, int flash = 0) => new GrenadeCounts { Frag = frag, Smoke = smoke, Flash = flash };
        private static Action<Loadout> All(WeaponId primary = WeaponId.None) => k => { k.Primary = primary; k.Grenades = Counts(1, 1, 2); };
        private static float Fuse(GrenadeId id) => Grenades.Get(id).Fuse;

        /// <summary>Segura e solta: `shortThrow` é o botão direito.</summary>
        private static void Toss(TestArena a, bool shortThrow)
        {
            if (shortThrow) a.Input.Aim = true; else a.Input.Fire = true;
            a.Run(GrenadesRules.PinTime + 0.1);
            a.Input.Fire = a.Input.Aim = false; a.Run(GrenadesRules.ThrowTime + 0.05);
        }
        private static void Pull(TestArena a, double seconds = 0.5) { a.Input.Slot = SlotPick.Grenade; a.Run(seconds); }
        /// <summary>Estoura uma granada já solta num ponto, sem depender da mira.</summary>
        private static void Drop(TestArena a, GrenadeId id, float x, float z) => a.Sim.Grenades.Throw(id, new Vec3(x, 1, z), new Vec3(x, 0.1f, z), Vec3.Zero);

        [Test]
        public void ATecla4SacaTrocaOTipoEPulaOQueAcabou()
        {
            var a = new TestArena(loadout: k => k.Grenades = Counts(frag: 1, flash: 1));
            Pull(a);
            Assert.That(a.Sim.Player.Holding, Is.True);
            Assert.That(a.Sim.Player.Belt.Selected, Is.EqualTo(GrenadeId.Frag));
            Pull(a);
            Assert.That(a.Sim.Player.Belt.Selected, Is.EqualTo(GrenadeId.Flash));
            Pull(a);
            Assert.That(a.Of<GrenadeDraw>().Select(e => e.Id), Is.EqualTo(new[] { GrenadeId.Frag, GrenadeId.Flash, GrenadeId.Frag }));
        }

        [Test]
        public void SemGranadaATecla4OGEARodaNaoMudamNada()
        {
            var a = new TestArena();
            Pull(a);
            a.Input.Quick = true; a.Run(1);
            Assert.That(a.Sim.Player.Holding, Is.False);
            a.Input.Slot = SlotPick.Next; a.Run(0.5);
            a.Input.Slot = SlotPick.Next; a.Run(0.5);
            Assert.That(a.Sim.Player.Active, Is.EqualTo(1));
        }

        [Test]
        public void ARodaPassaPelaGranadaDepoisDaFaca()
        {
            var a = new TestArena(loadout: All(WeaponId.Smg));
            var seen = new List<string>();
            for (int i = 0; i < 4; i++) { a.Input.Slot = SlotPick.Next; a.Run(0.5); seen.Add(a.Sim.Player.Holding ? "granada" : Names.Of(a.Sim.Player.Weapon.Def.Id)); }
            Assert.That(seen, Is.EqualTo(new[] { "pistol", "knife", "granada", "smg" }));
            a.Input.Slot = SlotPick.Prev; a.Run(0.5);
            Assert.That(a.Sim.Player.Holding, Is.True);
        }

        [Test]
        public void SegurarNaoSoltaSoltarArremessaEDevolveAArma()
        {
            var a = new TestArena(loadout: All(WeaponId.Smg));
            var p = a.Sim.Player;
            int ammo = p.Weapon.Ammo;
            Pull(a);
            a.Input.Fire = true; a.Run(3);
            Assert.That(a.Of<GrenadePin>().Count, Is.EqualTo(1));
            Assert.That(a.Of<GrenadeThrow>().Count, Is.EqualTo(0));
            a.Input.Fire = false; a.Run(GrenadesRules.ThrowTime + 0.05);
            Assert.That(a.Of<GrenadeThrow>().Select(e => (e.Id, e.How)), Is.EqualTo(new[] { (GrenadeId.Frag, ThrowKind.Long) }));
            Assert.That((p.Holding, p.Weapon.Def.Id, p.Weapon.Ammo, p.Belt.Count.Frag, p.Belt.Used.Frag), Is.EqualTo((false, WeaponId.Smg, ammo, 0, 1)));
        }

        [Test]
        public void OBotaoDireitoJogaMaisPerto()
        {
            float Land(bool shortThrow) { var a = new TestArena(loadout: k => k.Grenades = Counts(smoke: 1)); Pull(a); Toss(a, shortThrow); a.Run(6); return MathF.Abs(a.Of<GrenadeBurst>()[0].P.Z); }
            float far = Land(false), near = Land(true);
            Assert.That(near, Is.GreaterThan(2));
            Assert.That(near, Is.LessThan(9));
            Assert.That(far, Is.GreaterThan(near + 4));
        }

        [Test]
        public void TrocarDeArmaComOPinoPuxadoGuardaAGranada()
        {
            var a = new TestArena(loadout: All());
            Pull(a);
            a.Input.Fire = true; a.Run(1);
            a.Input.Slot = SlotPick.Sidearm; a.Run(0.1);
            a.Input.Fire = false; a.Run(1);
            Assert.That(a.Sim.Player.Holding, Is.False);
            Assert.That(a.Sim.Player.Belt.Count.Frag, Is.EqualTo(1));
            Assert.That(a.Of<GrenadeThrow>().Count, Is.EqualTo(0));
        }

        [Test]
        public void GArremessaDiretoMesmoMirandoOuComAFaca()
        {
            var a = new TestArena(loadout: All(WeaponId.Smg));
            a.Input.Aim = true; a.Run(0.5);
            a.Input.Quick = true; a.Run(1.2);
            Assert.That(a.Of<GrenadeThrow>().Select(e => (e.Id, e.How)), Is.EqualTo(new[] { (GrenadeId.Frag, ThrowKind.Long) }));
            Assert.That(a.Sim.Player.Weapon.Def.Id, Is.EqualTo(WeaponId.Smg));
            a.Input.Aim = false; a.Input.Slot = SlotPick.Melee; a.Run(0.6);
            a.Input.Quick = true; a.Run(1.2);
            Assert.That(a.Of<GrenadeThrow>().Count, Is.EqualTo(2));
            Assert.That(a.Sim.Player.Weapon.Def.Id, Is.EqualTo(WeaponId.Knife));
        }

        [Test]
        public void ComAGranadaNaMaoNaoHaTiroRecargaNemMira()
        {
            var a = new TestArena(loadout: All(WeaponId.Smg));
            a.Sim.Player.Weapon.Ammo = 3;
            Pull(a);
            a.Input.Aim = a.Input.Reload = true; a.Run(0.5);
            Assert.That((a.Sim.Player.Aim, a.Sim.Player.Weapon.Reloading), Is.EqualTo((0f, 0f)));
            Assert.That(a.Of<PlayerShot>().Count, Is.EqualTo(0));
        }

        [Test]
        public void ExplosivaMataDePertoFereDeLongeEPoupaForaDoAlcance()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10), TestArena.Foe(4.6f, -10), TestArena.Foe(0, 5) });
            foreach (var e in a.Sim.Enemies) e.Stun(5);
            Drop(a, GrenadeId.Frag, 0.8f, -10); a.Run(Fuse(GrenadeId.Frag) + 0.1);
            var near = a.Sim.Enemies[0]; var mid = a.Sim.Enemies[1]; var far = a.Sim.Enemies[2];
            Assert.That(near.Alive, Is.False);
            Assert.That(mid.Alive, Is.True);
            Assert.That(mid.Health, Is.LessThan(80));
            Assert.That(far.Health, Is.EqualTo(80));
            Assert.That(a.Sim.Kills, Is.EqualTo(1));
        }

        [Test]
        public void ParedeSeguraAExplosao()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) }, build: b => b.Wall(-4, -9, 4, -9, 0, 3, "concrete"));
            a.Sim.Enemies[0].Stun(5);
            Drop(a, GrenadeId.Frag, 0, -8); a.Run(Fuse(GrenadeId.Frag) + 0.1);
            Assert.That(a.Sim.Enemies[0].Health, Is.EqualTo(80));
        }

        [Test]
        public void MachucaQuemJogouMasMenos()
        {
            var a = new TestArena();
            Drop(a, GrenadeId.Frag, 0, -3); a.Run(Fuse(GrenadeId.Frag) + 0.1);
            float lost = 100 - a.Sim.Player.Health;
            Assert.That(a.Of<PlayerHit>().Count, Is.EqualTo(1));
            Assert.That(a.Sim.Player.Alive, Is.True);
            Assert.That(lost, Is.GreaterThan(20));
            var b = new TestArena();
            Drop(b, GrenadeId.Frag, 0, -0.5f); b.Run(Fuse(GrenadeId.Frag) + 0.1);
            Assert.That(b.Sim.Player.Alive, Is.False);
        }

        [Test]
        public void QuemVeAGranadaCorreParaLonge()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10, MathF.PI) });
            var e = a.Sim.Enemies[0];
            Drop(a, GrenadeId.Frag, 0, -9);
            a.Run(1.4);
            Assert.That(e.Fleeing, Is.GreaterThan(0));
            Assert.That(Mathx.Hypot(e.Pos.X, e.Pos.Z + 9), Is.GreaterThan(3));
            Assert.That(a.Of<EnemyShot>().Count, Is.EqualTo(0));
        }

        [Test]
        public void AExplosaoAlertaQuemOuve()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -14) });
            Drop(a, GrenadeId.Frag, 10, 0); a.Run(Fuse(GrenadeId.Frag) + 0.2);
            var e = a.Sim.Enemies[0];
            Assert.That(e.State, Is.Not.EqualTo(AIState.Patrol));
            Assert.That(e.LastSeen.X, Is.GreaterThan(8));
        }

        [Test]
        public void LuzAtordoaQuemOlha()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10, MathF.PI) });
            var e = a.Sim.Enemies[0];
            Assert.That(a.Run(4, () => e.State == AIState.Attack), Is.True);
            a.Sim.Player.Yaw = a.Input.Yaw = MathF.PI;
            Drop(a, GrenadeId.Flash, 0, -4);
            Assert.That(a.Run(3, () => a.Of<EnemyStunned>().Count > 0), Is.True);
            float seconds = a.Of<EnemyStunned>()[0].Seconds;
            Assert.That(seconds, Is.GreaterThanOrEqualTo(2));
            Assert.That(seconds, Is.LessThanOrEqualTo(4));
            a.Events.Clear();
            var from = e.Pos;
            a.Run(seconds - 0.1);
            Assert.That(a.Of<EnemyShot>().Count, Is.EqualTo(0));
            Assert.That(Vec3.Flat(e.Pos, from), Is.LessThan(0.05f));
            Assert.That(a.Run(4, () => e.State == AIState.Attack), Is.True);
        }

        [Test]
        public void LuzNaoPegaDeCostasNemAtrasDaParede()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10), TestArena.Foe(8, -10, MathF.PI) }, build: b => b.Wall(6, -9, 10, -9, 0, 3, "concrete"));
            Drop(a, GrenadeId.Flash, 0, -4);
            // Pavio curto: com tempo, o quique chamaria a atenção dos dois.
            a.Sim.Grenades.Live[0].Fuse = 0.05f; a.Run(0.2);
            Assert.That(a.Of<GrenadeBurst>().Count, Is.EqualTo(1));
            Assert.That(a.Of<EnemyStunned>().Count, Is.EqualTo(0));
        }

        [Test]
        public void LuzCegaOJogadorPeloAngulo()
        {
            float Seen(float yaw) { var a = new TestArena(); a.Input.Yaw = yaw; Drop(a, GrenadeId.Flash, 0, -4); a.Run(Fuse(GrenadeId.Flash) + 0.1); var f = a.Of<Flashed>(); return f.Count > 0 ? f[0].Strength : 0; }
            Assert.That(Seen(0), Is.GreaterThan(0.9f));
            Assert.That(Seen(MathF.PI), Is.LessThan(0.2f));
        }

        [Test]
        public void FumacaFazOInimigoPerderOJogador()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -14, MathF.PI) });
            var e = a.Sim.Enemies[0];
            Assert.That(a.Run(4, () => e.State == AIState.Attack), Is.True);
            a.Sim.Player.Health = 1e6f;
            Drop(a, GrenadeId.Smoke, 0, -6);
            Assert.That(a.Run(5, () => !e.SeesTarget && e.State == AIState.Chase), Is.True);
            // Quem entra na nuvem pode achar o jogador do outro lado; até lá, nenhum tiro.
            a.Events.Clear();
            a.Run(1);
            Assert.That(a.Of<EnemyShot>().Count, Is.EqualTo(0));
        }

        [Test]
        public void TirosDoJogadorAtravessamAFumaca()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) }, k => k.Primary = WeaponId.Smg);
            var e = a.Sim.Enemies[0];
            e.Stun(20);
            Drop(a, GrenadeId.Smoke, 0, -5); a.Run(3);
            Assert.That(a.Sim.Grenades.Clouds.Count, Is.EqualTo(1));
            a.Input.Yaw = MathF.Atan2(-e.Pos.X, -e.Pos.Z); a.Input.Pitch = -0.05f;
            a.Input.Aim = true; a.Run(0.5);
            a.Input.Fire = true; a.Run(0.6);
            Assert.That(a.Of<EnemyHit>().Count, Is.GreaterThan(0));
        }
    }
}
