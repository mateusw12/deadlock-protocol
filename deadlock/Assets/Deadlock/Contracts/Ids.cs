namespace Deadlock.Core
{
    // Ids em enum; o nome em minúsculas é o id da versão web, do save e do arquivo de arte.
    public enum WeaponId { None = 0, Pistol, Smg, Carbine, Shotgun, Marksman, Revolver, Bullpup, Drum, Dmr, Lmg, Autopistol, Pdw, Battle, Scout, Lever, Rotary, Minigun, Pump, Antimat, Precision, Knife, Karambit, Magnum, Grease, Sawnoff, Support, Silent, Machete }
    public static class WeaponIds { public static bool Blade(this WeaponId w) => w == WeaponId.Knife || w == WeaponId.Karambit || w == WeaponId.Machete; }
    public enum WeaponSlot { Primary, Sidearm, Melee }
    public enum WeaponWeight { Light, Medium, Heavy }
    public enum AttachmentId { None = 0, Silencer, Compensator, FlashHider, LongBarrel, RedDot, Holographic, Scope2, Scope4, VerticalGrip, AngledGrip, Bipod, Laser, BigMag, FastMag, PiercingMag, LightStock, HeavyStock }
    public enum AttachmentSlot { Muzzle, Sight, Under, Side, Magazine, Stock }
    public enum GrenadeId { None = 0, Frag, Smoke, Flash }
    public enum GearId { None = 0, Vest, Military, Shield }
    public enum EnemyKind { Scout, Heavy, Marksman }
    public enum Sky { Clear, Cloudy, LightRain, HeavyRain, Fog, Snow }
    public enum SurfaceKind { Concrete, Metal, Wood, Dirt, Glass, Snow }
    public enum MeleeKind { Slash, Stab, Butt }
    public enum ThrowKind { Long, Short }
    public enum PickupKind { Ammo, Armor, Health }
    public enum DoorKind { Swing, Lift }
    public enum DoorStyle { Steel, Office, Lab, Wood }
    public enum SquadId { Police, Rust }
    public enum BotSkill { Easy, Normal, Hard, Extreme }
    public enum Side { Attack, Defense }
    public enum Site { None = 0, A, B }
    public enum Phase { Buy, Live, Planted, Ended, Over }
    public enum EndReason { Elimination, Explosion, Defuse, Time }
    /// <summary>'Over' é o fim da partida.</summary>
    public enum SimStatus { Running, Over }

    /// <summary>Com o que alguém foi ferido: arma, granada ou a bomba do ponto.</summary>
    public readonly struct CauseId
    {
        public readonly WeaponId Weapon; public readonly GrenadeId Grenade; public readonly bool Bomb, Object;
        private CauseId(WeaponId w, GrenadeId g, bool b, bool o = false) { Weapon = w; Grenade = g; Bomb = b; Object = o; }
        public static implicit operator CauseId(WeaponId w) => new CauseId(w, GrenadeId.None, false);
        public static implicit operator CauseId(GrenadeId g) => new CauseId(WeaponId.None, g, false);
        public static readonly CauseId BombSite = new CauseId(WeaponId.None, GrenadeId.None, true);
        /// <summary>Cadeira, caixote e o mais que se bate ou arremessa.</summary>
        public static readonly CauseId Thing = new CauseId(WeaponId.None, GrenadeId.None, false, true);
        /// <summary>Id da versão web: "carbine", "frag", "bomb".</summary>
        public override string ToString() => Bomb ? "bomb" : Object ? "object" : Grenade != GrenadeId.None ? Grenade.ToString().ToLowerInvariant() : Weapon.ToString().ToLowerInvariant();
    }

    public static class Teams { public const int Player = 0, Rival = 1; public const int PlayerId = -1; }

    /// <summary>O que a IA precisa saber sobre um adversário. Jogador tem id negativo; bot, o índice em Simulation.Enemies.</summary>
    public interface ITargetView
    {
        int Id { get; } int Team { get; } Vec3 Pos { get; } float EyeY { get; } Vec3 Vel { get; }
        bool Crouched { get; } bool Alive { get; }
        /// <summary>Acabou de nascer e ainda não leva dano.</summary>
        bool Safe { get; }
    }

    /// <summary>Autor de um dano e com o quê.</summary>
    public readonly struct Author { public readonly ITargetView Who; public readonly CauseId Weapon; public Author(ITargetView who, CauseId weapon) { Who = who; Weapon = weapon; } }
}
