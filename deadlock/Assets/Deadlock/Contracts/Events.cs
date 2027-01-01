namespace Deadlock.Core
{
    /// <summary>Tudo que a simulação comunica para render, áudio e interface. Espelha SimEvent de src/core/events.ts.</summary>
    public abstract class SimEvent { }

    public sealed class GrenadePin : SimEvent { public GrenadeId Id; }
    public sealed class GrenadeThrow : SimEvent { public GrenadeId Id; public int Uid; public ThrowKind How; public Vec3? From; }
    public sealed class GrenadeBounce : SimEvent { public GrenadeId Id; public int Uid; public Vec3 P; public float Speed; public SurfaceKind Surface; }
    /// <summary>N é a superfície de apoio, ou zero se estourou no ar. Barril que explode chega com Uid -1.</summary>
    public sealed class GrenadeBurst : SimEvent { public GrenadeId Id; public int Uid; public Vec3 P, N; }
    public sealed class GrenadeDraw : SimEvent { public GrenadeId Id; }
    public sealed class Flashed : SimEvent { public float Strength; }
    public sealed class EnemyStunned : SimEvent { public int Id; public float Seconds; }
    public sealed class Shocked : SimEvent { public float Strength; public Vec3 From; }
    public sealed class PlayerShot : SimEvent { public WeaponId Weapon; public Vec3[] Dirs, Ends; /// <summary>Com silenciador.</summary>
        public bool Quiet; }
    public sealed class SwingStart : SimEvent { public MeleeKind Kind; public int SwingSide; public float Seconds, Windup; }
    public sealed class Inspect : SimEvent { }
    /// <summary>Visor noturno: as mãos começam a baixar (On) ou levantar; Done é o fim do movimento.</summary>
    public sealed class VisorMove : SimEvent { public bool On, Done; }
    public sealed class Impact : SimEvent { public Vec3 P, N; public SurfaceKind Surface; /// <summary>Objeto solto atingido, em LevelDef.Props; -1 é nenhum.</summary>
        public int Prop = -1; public bool ByPlayer, Blade; /// <summary>Com Blade: coronhada, e não lâmina.</summary>
        public bool Blunt; }
    public sealed class DryFire : SimEvent { }
    public sealed class SpinUp : SimEvent { }
    public sealed class ReloadStart : SimEvent { public float Seconds; public bool Next; }
    public sealed class ReloadEnd : SimEvent { public bool Cut; }
    public sealed class WeaponSwitch : SimEvent { public WeaponId Weapon; }
    public sealed class EnemyHit : SimEvent { public int Id; public Vec3 P; public bool Head, Killed, Armored, Blade; /// <summary>Com Blade: coronhada, e não lâmina.</summary>
        public bool Blunt; public Vec3 Dir; public float Dealt; public int By; }
    public sealed class EnemyDeath : SimEvent { public int Id; public Vec3 P, Dir; public bool Head; public float Power; public bool Blast; public int By; }
    public sealed class EnemyShot : SimEvent { public int Id; public Vec3 From, To; public bool Hit; /// <summary>Com silenciador.</summary>
        public bool Quiet; }
    /// <summary>Bot começa uma coronhada.</summary>
    public sealed class EnemySwing : SimEvent { public int Id; public float Seconds; }
    public sealed class EnemySpotted : SimEvent { public int Id; public Vec3 P; }
    public sealed class EnemySpawned : SimEvent { public int Id; }
    public sealed class PlayerHit : SimEvent { public float Amount; public Vec3 From; }
    public sealed class ShieldStruck : SimEvent { public Vec3 P, To, From; public float U, V; public bool Raised; }
    public sealed class GuardChange : SimEvent { public bool Up; }
    public sealed class PlayerDeath : SimEvent { }
    /// <summary>By nulo é queda sem autor.</summary>
    public sealed class Kill : SimEvent { public int? By; public int Victim; public CauseId Weapon; public bool Head; }
    public sealed class PlayerSpawn : SimEvent { }
    public sealed class LastMinute : SimEvent { }
    public sealed class MatchOver : SimEvent { public int? Winner; }
    /// <summary>Setor mudou de mãos. Owner -1 é neutralizado; By é o time que o fez.</summary>
    public sealed class SectorChange : SimEvent { public int Sector, Owner, By; }
    /// <summary>O tempo começa a mudar; a passagem leva Seconds.</summary>
    public sealed class SkyChange : SimEvent { public Sky To; public float Seconds; }
    /// <summary>Raio: direção no céu em radianos e força de 0 a 1.</summary>
    public sealed class Thunder : SimEvent { public float Angle, Power; }
    public sealed class Footstep : SimEvent { public bool Player; public Vec3 P; public SurfaceKind Surface; public float Loud; }
    /// <summary>Pé que marcou a neve, com o sentido do passo.</summary>
    public sealed class SnowPrint : SimEvent { public Vec3 P, Dir; public bool Left; }
    public sealed class DoorMove : SimEvent { public DoorKind Kind; public bool Open, Wood; public Vec3 P; }
    public sealed class DoorStop : SimEvent { public DoorKind Kind; public bool Open; public Vec3 P; }
    public sealed class GlassBreak : SimEvent { public int Pane; public Vec3 P, Dir; }
    public sealed class TyreBurst : SimEvent { public int Vehicle, Tyre; public Vec3 P, Out; }
    /// <summary>Luminária atingida, pela posição em Fixtures.Lamps: Broke apaga; sem ele, só balança.</summary>
    public sealed class LampHit : SimEvent { public int Lamp; public Vec3 P, Dir; public bool Broke; }
    /// <summary>Móvel fixo, pela posição em Fixtures.Gadgets: começa a falhar, quebra, solta uma lata, fura ou seca.</summary>
    public enum GadgetTurn { Worn, Broke, Can, Leak, Dry }
    /// <summary>Can é o lugar da lata entre as soltas na fase: o mesmo lugar de novo troca a antiga.</summary>
    public sealed class GadgetHit : SimEvent { public int Gadget, Can; public GadgetTurn Turn; public Vec3 P, Dir; }
    public sealed class PropLand : SimEvent { public Vec3 P; public float Speed; public bool Metal; }
    public sealed class PropGone : SimEvent { public int Prop; }
    /// <summary>Objeto solto desfeito: P é o meio dele e Dir, o sentido do golpe.</summary>
    public sealed class PropBreak : SimEvent { public int Prop; public Vec3 P, Dir; }
    /// <summary>Objeto solto gasto pela metade: aparece estragado e ainda segura.</summary>
    public sealed class PropCrack : SimEvent { public int Prop; public Vec3 P, Dir; }
    /// <summary>Alguém pegou um objeto, por Id do corpo.</summary>
    public sealed class PropTaken : SimEvent { public int Prop, By; public Vec3 P; }
    /// <summary>Extintor furado, soltando a carga, e estourado. Left é a fração da carga que resta.</summary>
    public sealed class CanisterLeak : SimEvent { public int Prop; public Vec3 P; public bool Cold; }
    public sealed class CanisterHiss : SimEvent { public int Prop; public Vec3 P; public float Left; public bool Cold; }
    /// <summary>Pino do extintor puxado: a partir daqui ele solta o jato.</summary>
    public sealed class CanisterPin : SimEvent { public int Prop; }
    public sealed class CanisterBurst : SimEvent { public int Prop; public Vec3 P; public bool Cold; }
    public sealed class PropThrown : SimEvent { public int Prop, By; public Vec3 P; public bool Heavy; }
    /// <summary>Quem leva um objeto começou a bater com ele.</summary>
    public sealed class CarryBlow : SimEvent { public int Prop; public float Seconds, Windup; }
    public sealed class BeltToggle : SimEvent { public bool On; public Vec3 P; }
    public sealed class Jump : SimEvent { }
    /// <summary>Alguém começou a vencer um obstáculo com as mãos.</summary>
    public sealed class Vault : SimEvent { public int Id; public Vec3 P; public float Seconds; }
    /// <summary>Alguém marcou para o time: um inimigo (Foe é o número dele) ou um lugar (Foe é -1). Crew é quantos atenderam.</summary>
    public sealed class Called : SimEvent { public int By, Foe, Crew; public Vec3 P; }
    public sealed class Land : SimEvent { public float Speed; }
    public sealed class Pickup : SimEvent { public PickupKind Kind; public int Index; }
    public sealed class PurchaseDenied : SimEvent { public WeaponId Primary, Sidearm; public GearId Vest; }
    public sealed class PickupTaken : SimEvent { public int Index; }
    /// <summary>Uma arma caiu no chão. FromHand: era a que estava na mão de Body.</summary>
    public sealed class GunDropped : SimEvent { public int Body; public bool FromHand; public Vec3 P; }
    /// <summary>Alguém recolheu uma arma do chão.</summary>
    public sealed class GunTaken : SimEvent { public WeaponId Weapon; public int By; public Vec3 P; }
    public sealed class Restock : SimEvent { public int Index; }

    // Modo com bomba (BombEvent de src/match/bomb/BombMatch.ts): aqui já são SimEvent, sem invólucro.
    public sealed class BombPhase : SimEvent { public Phase Phase; public int Round; }
    public sealed class BombRound : SimEvent { public int Round, Attacker, Carrier; }
    public sealed class BombSides : SimEvent { public int Attacker; public bool Decisive; }
    public sealed class BombDropped : SimEvent { public int By; public Vec3 At; }
    public sealed class BombPicked : SimEvent { public int By; }
    public sealed class BombPlanted : SimEvent { public int By; public Site Site; public Vec3 At; }
    public sealed class BombDefused : SimEvent { public int By; }
    public sealed class BombExploded : SimEvent { public Site Site; public Vec3 At; }
    public sealed class BombRoundEnd : SimEvent { public int Round, Winner; public Side Side; public EndReason Reason; }
    public sealed class BombMatchEnd : SimEvent { public int Winner; public int[] Score; }

    public enum SlotPick { None = 0, Primary = 1, Sidearm = 2, Melee = 3, Grenade = 4, Next, Prev, Last }

    /// <summary>Entrada de uma pessoa em um passo. Yaw e Pitch são absolutos, em radianos, sem recuo.</summary>
    public sealed class PlayerInput
    {
        public float Right, Forward, Yaw, Pitch;
        public bool Jump, Sprint, Crouch, Fire, Aim, Interact;
        /// <summary>Tecla de recarregar segurada: solta o jato do extintor.</summary>
        public bool Spray;
        /// <summary>Aperto novo desde o último passo; a simulação consome.</summary>
        public bool FireTap, AimTap;
        /// <summary>Ações de um toque; a simulação consome.</summary>
        public bool Reload, Inspect, Quick, Butt;
        /// <summary>Baixar ou levantar o visor noturno; um toque.</summary>
        public bool Visor;
        /// <summary>Marcar o que está na mira para os bots aliados; um toque.</summary>
        public bool Call;
        public SlotPick Slot;
        /// <summary>Compra pedida, pela posição na loja a partir de 1; 0 é nenhuma.</summary>
        public int Buy;
        /// <summary>Conquista: por onde voltar. 0 é a base; os setores contam de 1.</summary>
        public int Deploy;
        public PlayerInput Clone() => (PlayerInput)MemberwiseClone();
    }
}
