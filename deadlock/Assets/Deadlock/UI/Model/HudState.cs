using Deadlock.Core;
using UnityEngine;

namespace Deadlock.UI
{
    public enum PromptKind { None, /// <summary>Um toque: Label é o texto pronto.</summary>
        Tap, Plant, Defuse }
    public enum BombWhere { Gone, Carried, Dropped, Planted }

    /// <summary>Ponto no minimapa. Só mande inimigo que se revelou.</summary>
    public struct MapBlip { public Vector3 Pos; public bool Enemy; /// <summary>Só no Cada um por si: a farda de quem é.</summary>
        public SquadId Squad; }
    /// <summary>Marca sobre a cabeça do aliado. O nome aparece perto da mira, ou sempre com Always.</summary>
    public struct AllyMark { public Vector3 Head; public string Name; public bool Always; }
    /// <summary>Setor da Conquista. Os lados são sempre do ponto de vista de quem joga: 1 é o meu time, -1 o rival, 0 ninguém.</summary>
    public struct SectorMark { /// <summary>Uma letra.</summary>
        public string Name; public Vector3 Pos; public int Owner; /// <summary>Quem está tomando agora; 0 é ninguém.</summary>
        public int Taking; /// <summary>0 a 1 da etapa em curso: neutralizar o do outro, ou tomar o neutro.</summary>
        public float Progress; /// <summary>Gente dos dois times dentro: a captura para.</summary>
        public bool Contested; public int Mine, Rivals; }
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
        /// <summary>Tem o visor noturno, e está nos olhos (ou indo).</summary>
        public bool Visor, VisorOn;
        // arma
        public WeaponId Weapon, Primary, Sidearm, Melee; public int Ammo, Reserve, Capacity; /// <summary>0 a 1 durante a recarga; 0 fora dela.</summary>
        public float Reload;
        /// <summary>0 principal, 1 secundária, 2 faca.</summary>
        public int Slot; public bool Shield, Guarding, HoldingGrenade; public GrenadeId Grenade; public int Frags, Smokes, Flashes;
        // mira
        /// <summary>Dispersão real, em graus.</summary>
        public float Spread; /// <summary>0 a 1, quanto a mira já subiu.</summary>
        public float Aim; public bool Scope, Sprinting;
        /// <summary>Com `Scope`: 0 é a luneta de precisão, que tapa tudo em volta; 2 ou 4, a de combate.</summary>
        public int Power;
        // interação
        public PromptKind Prompt; public string PromptLabel; public float PromptProgress;
        // relógio
        /// <summary>Equipes e Cada um por si: o que falta, em segundos.</summary>
        public float Time;
        /// <summary>Scoreboard.Timed. Falso esconde o relógio.</summary>
        public bool Timed;
        /// <summary>Limite de abates; 0 é sem limite.</summary>
        public int KillLimit;
        // Cada um por si: Ours são os meus abates e Theirs os do melhor dos outros.
        public int Place, People; public string LeaderName; public SquadId LeaderSquad;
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

        // Conquista: Ours e Theirs são os pontos.
        public SectorMark[] Sectors; public int SectorCount; /// <summary>Setor em que a pessoa está, contando de 1; 0 é fora de todos.</summary>
        public int InSector; public int GoalPoints; /// <summary>Tecla do mapa apertada. Caído na Conquista, o mapa abre sozinho para escolher onde voltar.</summary>
        public bool ShowMap;

        /// <summary>Marca feita por quem joga; vale enquanto CallLeft, em segundos, for maior que zero.</summary>
        public Vector3 CallAt; public bool CallFoe; public float CallLeft;

        public MapBlip[] Blips; public int BlipCount; public AllyMark[] Allies; public int AllyCount; public EyeMark[] Eyes; public int EyeCount;
    }

    public struct KillNote { /// <summary>Nulo: caiu sem autor.</summary>
        public string By, Victim; public bool ByOurs, VictimOurs, ByMe, VictimMe, Head; /// <summary>Só no Cada um por si: a farda de cada um.</summary>
        public SquadId BySquad, VictimSquad; public CauseId Cause; }
}
