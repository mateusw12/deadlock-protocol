using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.UI
{
    // Modelos de visão: o que a interface mostra. Quem implementa IUiHost preenche; a interface não calcula regra.
    // Texto do jogo (nome, descrição, missão) chega em português; em inglês, Text troca pelo id quando houver tradução.

    /// <summary>Sons da interface. UiRoot.Cue recebe.</summary>
    public enum UiCue { Hover, Click, Back, Buy, Deny, Open, Close, Tick, RoundWon, RoundLost }

    public sealed class LevelVm
    {
        public int Index; public string Id, Name, Place, Briefing; public string[] Objectives = Array.Empty<string>();
        /// <summary>Total da fase com os objetivos, já pela metade se for repetição.</summary>
        public int Reward;
        /// <summary>Tem pontos A e B.</summary>
        public bool Bomb;
        /// <summary>Recordes; 0 é nenhum.</summary>
        public float BestTime, BestAccuracy;
    }

    /// <summary>Planta vista de cima: branca com alfa, topo é +Z e direita é +X do Unity. Min e Size em metros, no plano XZ.</summary>
    public sealed class PlanVm { public Texture Image; public Vector2 Min, Size; public Vector3 SiteA, SiteB; }

    public sealed class CampaignVm { public IReadOnlyList<LevelVm> Levels = Array.Empty<LevelVm>(); /// <summary>Fases concluídas.</summary>
        public int Completed; public int Credits; }

    // ---- montar partida
    public sealed class BombSetup { public int Level; public BotSkill Skill = BotSkill.Normal; public Side Side; public bool FriendlyFire; public BombSetup Clone() => (BombSetup)MemberwiseClone(); }
    public sealed class MatchSetup { public int Level, PerTeam = 5, Minutes = 5; public BotSkill Skill = BotSkill.Normal; public SquadId Squad; public bool FriendlyFire; public MatchSetup Clone() => (MatchSetup)MemberwiseClone(); }

    // ---- loja da campanha
    public enum ShopKind { Weapon, Grenade, Gear, Upgrade }
    public enum BlockReason { None, Credits, Level, Upgrade, Full }
    public sealed class MeleeVm { public float Damage, Chained, Reach, Back; }
    public sealed class WeaponVm
    {
        public WeaponId Id; public string Name, Kind, Description; public WeaponSlot Slot; public WeaponWeight Weight;
        public float Damage, FireRate, ReloadTime, Spread, AimSpread, Range, Mobility; public int Pellets, Capacity, Reserve, Cost, RequiresLevel; public bool PerShell;
        /// <summary>Só facas.</summary>
        public MeleeVm Slash, Stab;
        public bool Owned, Equipped; public BlockReason Block;
    }
    public sealed class GrenadeVm { public GrenadeId Id; public string Name, Kind, Description; public int Cost, Max, Count; public float Fuse, Radius, Duration; /// <summary>Só a explosiva: dano no centro e a 4 m.</summary>
        public float DamageNear, DamageFar; /// <summary>Só a de luz: segundos de atordoamento.</summary>
        public float Stun; public BlockReason Block; }
    public sealed class GearVm { public GearId Id; public string Name, Kind, Description; public int Cost, RequiresLevel; public float Armor, Absorb, Mobility; public bool Helmet; public bool Owned, Equipped; public BlockReason Block; }
    public sealed class UpgradeVm { /// <summary>reserve, armor, mobility, reload, vitality ou stability.</summary>
        public string Id; public string Name, Description, StatLabel; public int Level; public int[] Costs = Array.Empty<int>(); /// <summary>Valor do atributo em cada nível, do 0 ao último.</summary>
        public float[] Values = Array.Empty<float>(); public bool Percent; public string RequiresId, RequiresName; public int RequiresLevel; public BlockReason Block; }
    public sealed class ShopVm
    {
        public int Credits, Completed; public float ReloadMul = 1, ReserveMul = 1, StartArmor = 50;
        /// <summary>Regras do escudo, para os medidores: parte da explosão que passa, velocidade levantado, segundos para levantar, bônus de tiro na cabeça.</summary>
        public float GuardBlast = 0.3f, GuardSpeed = 0.66f, GuardTime = 0.22f, HeadBonus = 1.5f, BareAbsorb = 0.6f;
        public IReadOnlyList<WeaponVm> Weapons = Array.Empty<WeaponVm>(); public IReadOnlyList<GrenadeVm> Grenades = Array.Empty<GrenadeVm>();
        public IReadOnlyList<GearVm> Gear = Array.Empty<GearVm>(); public IReadOnlyList<UpgradeVm> Upgrades = Array.Empty<UpgradeVm>();
    }
    public enum ShopAction { Buy, Equip, Unequip }

    // ---- compra no meio da partida (tecla B)
    public enum BuyBlock { None, Closed, Shield, Side, Owned, Money }
    public struct BuyOffer { /// <summary>Id da web: arma, colete, granada ou "kit".</summary>
        public string Id; public int Price; public BuyBlock Block; }
    public sealed class BuyMate { public string Name; public IReadOnlyList<string> Items; }
    /// <summary>Loja da partida. Some 1 em Version quando algo mudar; a interface só redesenha nesse caso.</summary>
    public sealed class BuyVm
    {
        public int Version; public bool Open; public int Money, Round; /// <summary>Falso na Partida Livre.</summary>
        public bool Bomb, Attacking; public IReadOnlyList<BuyOffer> Offers = Array.Empty<BuyOffer>(); public IReadOnlyList<string> Items = Array.Empty<string>();
        public WeaponId Primary, Sidearm; public GearId Vest; public int VestArmor, Frags, Smokes, Flashes; public bool Kit;
        /// <summary>Compras dos aliados; nulo na Partida Livre.</summary>
        public IReadOnlyList<BuyMate> Mates; public int KillPrize, AllyFine;
    }

    // ---- placar
    public struct RoundMark { public bool Won; public SquadId Winner; public EndReason Reason; }
    public struct ScoreRow { public string Name; public int Kills, Deaths, Money; public bool Alive, Bomb, Me; }
    public sealed class ScoresVm
    {
        public SquadId Squad; public int Ours, Theirs; public IReadOnlyList<ScoreRow> OursRows = Array.Empty<ScoreRow>(), TheirsRows = Array.Empty<ScoreRow>();
        /// <summary>Rodadas já decididas; nulo na Partida Livre.</summary>
        public IReadOnlyList<RoundMark> Rounds; public int RoundsMax = 13, SwapAfter = 6; /// <summary>Rodada em jogo, a partir de 1; 0 é nenhuma.</summary>
        public int Now; /// <summary>Mostra dinheiro e quem caiu.</summary>
        public bool Live;
    }

    public struct GainRow { public string Key; public int Times, Total; }
    /// <summary>Resultado de uma rodada. Hero é quem desarmou.</summary>
    public sealed class RoundEndVm { public bool Won, Over; public EndReason Reason; public Site Site; public string Hero; public ScoresVm Scores; /// <summary>Chaves: win, lose, kill, ally, plant, defuse.</summary>
        public IReadOnlyList<GainRow> Gains = Array.Empty<GainRow>(); public int Money; public bool MoneyMax; }
    public sealed class SideSwapVm { public bool Attacking, Decisive; public ScoresVm Scores; public int WinRounds = 7, StartMoney = 800, FuseTime = 40, DefuseTime = 15, KitTime = 7; }

    // ---- telas de partida
    public enum PlayMode { Campaign, Free, Bomb }
    public sealed class LoadingVm { public PlayMode Mode; public LevelVm Level; public BombSetup Bomb; public MatchSetup Match; public int WinRounds = 7, SwapAfter = 6, DefuseTime = 15, KitTime = 7; /// <summary>Entra jogando ao terminar, sem esperar a tecla.</summary>
        public bool AutoStart; }
    public sealed class PauseVm { public PlayMode Mode; public LevelVm Level; public string Objective; public int Round, WinRounds = 7, Ours, Theirs; public SquadId Squad; public float SecondsLeft; /// <summary>Partida em rede: o jogo não para.</summary>
        public bool Net; }
    public sealed class CampaignEndVm
    {
        public bool Won, Last, FirstTime; public LevelVm Level, Next; public int Objectives, Bounty, Completion, Balance, Kills; public float Time, Accuracy; public bool TimeRecord, AccuracyRecord;
        /// <summary>Nomes liberados na loja.</summary>
        public IReadOnlyList<string> Unlocked = Array.Empty<string>();
        /// <summary>Derrota: objetivo em que parou e chave da dica (aim, primary, cover).</summary>
        public string StoppedAt, Tip = "cover";
    }
    public sealed class MatchEndVm { public LevelVm Level; public ScoresVm Scores; /// <summary>1 vitória, 0 empate, -1 derrota.</summary>
        public int Outcome; public int Place, People; public float Accuracy; }
    public sealed class BombEndVm { public LevelVm Level; public ScoresVm Scores; public bool Won; public float Time; public int Plants, Defuses, Heads, Survived; }

    // ---- rede local
    public sealed class RoomGuest { public string Name; public bool Host, You, Rival; }
    public sealed class RoomVm { public IReadOnlyList<RoomGuest> Guests = Array.Empty<RoomGuest>(); public MatchSetup Match; public string Address; public int Max = 4; public bool YouHost, CanStart; }

    // ---- vídeo
    public struct ScreenMode { public int Width, Height; }
    public sealed class VideoVm { public string Gpu = ""; public int VramMb; public QualityTier Suggested = QualityTier.Medium; public IReadOnlyList<ScreenMode> Modes = Array.Empty<ScreenMode>(); }

    public sealed class CreditItem { public string Name, Note, Licence; }
    public sealed class CreditGroup { public string Title; public IReadOnlyList<CreditItem> Items = Array.Empty<CreditItem>(); }
}
