using Deadlock.Core;
using UnityEngine;

namespace Deadlock.UI
{
    public enum PromptKind { None, /// <summary>Um toque: Label é o texto pronto.</summary>
        Tap, /// <summary>Segurar no terminal: Label é o nome dele.</summary>
        Hold, Plant, Defuse }
    public enum BombWhere { Gone, Carried, Dropped, Planted }

    /// <summary>Ponto no minimapa. Só mande inimigo que se revelou.</summary>
    public struct MapBlip { public Vector3 Pos; public bool Enemy; }
    /// <summary>Marca sobre a cabeça do aliado. O nome aparece perto da mira, ou sempre com Always.</summary>
    public struct AllyMark { public Vector3 Head; public string Name; public bool Always; }
    /// <summary>Quanto um inimigo à vista já percebeu do jogador, de 0 a 1.</summary>
    public struct EyeMark { public Vector3 Head; public float Awareness; }

    /// <summary>
    /// O que o HUD lê a cada quadro. Tudo em coordenadas do Unity; Yaw em graus, como transform.eulerAngles.y.
    /// As listas são do chamador: reaproveite os mesmos vetores e diga quantos valem.
    /// </summary>
    public struct HudState
    {
        public float Dt; public Camera Camera; public PlayMode Mode; public bool ShowScores;

        // corpo
        public bool Alive; public Vector3 Pos; public float Yaw; public float Health, MaxHealth, Armor, MaxArmor;
        // arma
        public WeaponId Weapon, Primary, Sidearm, Melee; public int Ammo, Reserve, Capacity; /// <summary>0 a 1 durante a recarga; 0 fora dela.</summary>
        public float Reload;
        /// <summary>0 principal, 1 secundária, 2 faca.</summary>
        public int Slot; public bool Shield, Guarding, HoldingGrenade; public GrenadeId Grenade; public int Frags, Smokes, Flashes;
        // mira
        /// <summary>Dispersão real, em graus.</summary>
        public float Spread; /// <summary>0 a 1, quanto a mira já subiu.</summary>
        public float Aim; public bool Scope, Sprinting;
        // interação
        public PromptKind Prompt; public string PromptLabel; public float PromptProgress;
        // campanha
        public string Objective; public int ObjectiveDone, ObjectiveTotal; /// <summary>Defesa: segundos que faltam; menor que 0 é nenhum.</summary>
        public float ObjectiveSeconds; public bool HasGoal; public Vector3 Goal;
        /// <summary>Campanha: tempo de fase. Partida Livre: o que falta.</summary>
        public float Time;
        // times
        public SquadId Squad; public int Ours, Theirs, PerTeam, AliveOurs, AliveTheirs; public bool FriendlyFire;
        // modo bomba
        public Phase Phase; public int Round; public float Left; public bool Attacking, MeCarry, Kit; public int Money;
        public BombWhere Bomb; public Site BombSite; public Vector3 BombPos, SiteA, SiteB;
        /// <summary>Plantando ou desarmando eu mesmo. ActLeft é quanto falta, em segundos.</summary>
        public PromptKind Act; public float ActProgress, ActLeft;
        // quem caiu
        public string WatchName; public float WatchHealth, WatchArmor; public WeaponId WatchWeapon; public bool WatchCarries;
        /// <summary>Partida Livre: segundos para voltar, e quem derrubou (nulo é queda própria).</summary>
        public float RespawnIn; public string KillerName; public CauseId KillerCause; public bool KillerMate;

        public MapBlip[] Blips; public int BlipCount; public AllyMark[] Allies; public int AllyCount; public EyeMark[] Eyes; public int EyeCount;
    }

    public struct KillNote { /// <summary>Nulo: caiu sem autor.</summary>
        public string By, Victim; public bool ByOurs, VictimOurs, ByMe, VictimMe, Head; public CauseId Cause; }
}
