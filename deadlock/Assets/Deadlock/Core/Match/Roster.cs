using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Jeitos de jogar dos bots: arma, distância preferida, pressa e paciência.</summary>
    public static class RosterRules
    {
        private enum Style { Rifle, Rush, Sniper, Flank, Tank, Breach, Gatling, Pumper, Compact, Spotter, Sidearm }

        private static EnemyDef Make(EnemyKind kind, string name, WeaponId weapon, float walk, float run, float damage, int burstMin, int burstMax, float pauseMin, float pauseMax, float aimError,
            float near, float far, float aggression, float? interval = null, float? sight = null, float reaction = 0.45f, float health = 100, float armor = 0, float[] linger = null)
        {
            var d = Enemies.Get(kind).Clone();
            d.Name = name; d.Weapon = weapon; d.WalkSpeed = walk; d.RunSpeed = run; d.Damage = damage; d.Burst = new[] { burstMin, burstMax }; d.BurstPause = new[] { pauseMin, pauseMax };
            d.AimError = aimError; d.Preferred = new[] { near, far }; d.Aggression = aggression; d.ShotInterval = interval ?? d.ShotInterval; d.SightRange = sight ?? d.SightRange;
            d.Reaction = reaction; d.Health = health; d.Armor = armor; d.Linger = linger;
            d.HoldsPosition = false; d.Roams = true; d.SightHalfAngle = 70;
            return d;
        }

        /// <summary>Na ordem de Style.</summary>
        private static readonly EnemyDef[] Profiles =
        {
            Make(EnemyKind.Scout, "Fuzileiro", WeaponId.Carbine, 3.3f, 4.7f, 14, 3, 5, 0.45f, 0.95f, 1.9f, 9, 22, 0.5f, 0.1f, 55),
            Make(EnemyKind.Scout, "Invasor", WeaponId.Smg, 3.5f, 5.1f, 10, 5, 8, 0.35f, 0.75f, 2.6f, 4, 12, 0.95f, 0.07f, 45),
            // Tiro único, como na ficha do Vigia.
            Make(EnemyKind.Marksman, "Vigia", WeaponId.Marksman, 3.1f, 4.4f, 62, 1, 1, 1.7f, 2.6f, 0.8f, 16, 48, 0.1f, reaction: 0.8f, linger: new float[] { 4, 9 }),
            Make(EnemyKind.Scout, "Rondante", WeaponId.Pdw, 3.4f, 4.9f, 10, 4, 9, 0.4f, 0.9f, 2.3f, 6, 16, 0.7f, 0.075f, 45, linger: new[] { 0.8f, 2.5f }),
            Make(EnemyKind.Heavy, "Couraça", WeaponId.Lmg, 2.9f, 3.5f, 12, 8, 14, 0.8f, 1.4f, 2.7f, 6, 18, 0.7f, 0.09f, 45, 0.6f, 120, 60, new float[] { 1, 3 }),
            Make(EnemyKind.Scout, "Arrombador", WeaponId.Shotgun, 3.5f, 5.1f, 46, 1, 2, 0.8f, 1.2f, 3.2f, 2, 7, 1, 0.7f, 40),
            Make(EnemyKind.Heavy, "Devastador", WeaponId.Minigun, 2.6f, 3.2f, 11, 16, 28, 1.1f, 1.8f, 3, 6, 20, 0.55f, 0.067f, 45, 0.8f, 120, 60, new[] { 1.5f, 4 }),
            Make(EnemyKind.Scout, "Arrombador", WeaponId.Pump, 3.4f, 5, 70, 1, 2, 1, 1.5f, 2.2f, 2, 10, 0.95f, 0.9f, 40, 0.4f),
            Make(EnemyKind.Scout, "Fuzileiro", WeaponId.Bullpup, 3.4f, 4.8f, 12, 3, 6, 0.4f, 0.9f, 2.1f, 7, 18, 0.6f, 0.077f, 50),
            Make(EnemyKind.Marksman, "Vigia", WeaponId.Dmr, 3.2f, 4.6f, 27, 1, 3, 0.8f, 1.4f, 1.2f, 12, 34, 0.3f, 0.25f, 65, 0.6f, linger: new float[] { 2, 5 }),
            Make(EnemyKind.Scout, "Atirador", WeaponId.Pistol, 3.5f, 5, 16, 2, 3, 0.4f, 0.9f, 2.2f, 5, 14, 0.6f, 0.22f, 40),
        };
        private const int Tempered = 5;
        private static readonly Style[] Order = { Style.Rifle, Style.Rush, Style.Sniper, Style.Flank, Style.Tank, Style.Breach, Style.Compact, Style.Spotter };

        /// <summary>Na ordem de Style.</summary>
        private static readonly Temper[] Tempers =
        {
            Temper.Drifter, Temper.Hunter, Temper.Guard, Temper.Sneak, Temper.Buddy, Temper.Hunter, Temper.Buddy, Temper.Hunter, Temper.Sneak, Temper.Guard, Temper.Drifter,
        };

        private static EnemyDef Dressed(EnemyDef def, SquadId squad) { var d = def.Clone(); d.Body = SquadsRules.BodyOf(squad, def.Kind); return d; }

        /// <summary>Mesma mistura nos dois times, fora a arma própria de cada um; o resto da diferença é a roupa.</summary>
        public static EnemyDef ProfileOf(int seat, SquadId squad)
        {
            int at = seat % Order.Length;
            var style = squad == SquadId.Police && at == 4 ? Style.Gatling : squad == SquadId.Rust && at == 1 ? Style.Pumper : Order[at];
            var d = Dressed(Profiles[(int)style], squad);
            // Nos times grandes a arma se repete, mas o jeito muda.
            d.Temper = (Temper)(((int)Tempers[(int)style] + seat / Order.Length) % Tempered);
            return d;
        }
        /// <summary>Quem luta com esta arma; sem jeito próprio, vale o do fuzileiro.</summary>
        public static EnemyDef Gunner(WeaponId weapon, SquadId squad)
        {
            var own = Array.Find(Profiles, p => p.Weapon == weapon);
            var d = Dressed(own ?? Profiles[(int)Style.Rifle], squad);
            d.Weapon = weapon;
            d.Temper = own != null ? Tempers[Array.IndexOf(Profiles, own)] : Temper.Drifter;
            return d;
        }

        /// <summary>Arma com que os bots começam a partida livre, a mesma do jogador.</summary>
        public const WeaponId Starter = WeaponId.Smg;
        /// <summary>Quem quer arma bem mais cara que esta passa por ela antes.</summary>
        private const WeaponId Step = WeaponId.Carbine;

        /// <summary>
        /// Compras de um bot ao entrar em campo na partida livre: junta para a arma do jeito dele e só depois gasta com colete;
        /// o militar, só já com a arma que queria.
        /// </summary>
        public static List<Purchase> Shopping(WeaponId wish, int money, IReadOnlyList<string> items)
        {
            var o = new List<Purchase>(); var has = new HashSet<string>(items);
            bool Take(string id, int price)
            {
                if (has.Contains(id) || price > money) return false;
                has.Add(id); o.Add(new Purchase(id, price)); money -= price;
                return true;
            }
            int cost = Weapons.Get(wish).Cost, step = Weapons.Get(Step).Cost;
            string gun = Names.Of(wish), military = Names.Of(GearId.Military);
            if (!has.Contains(gun) && !Take(gun, cost) && cost >= step * 2) Take(Names.Of(Step), step);
            if (has.Contains(gun)) Take(military, Gears.Get(GearId.Military).Cost);
            if (!has.Contains(military) && (has.Contains(gun) || has.Contains(Names.Of(Step)))) Take(Names.Of(GearId.Vest), Gears.Get(GearId.Vest).Cost);
            return o;
        }
    }
}
