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
        public int Index; public string Id, Name, Place, Description;
        /// <summary>Tem pontos A e B: aceita o modo Bomba.</summary>
        public bool Bomb;
        /// <summary>Tem setores: aceita a Conquista.</summary>
        public bool Conquest;
        /// <summary>Climas fixos que o mapa aceita; Dinâmico sempre aparece. Neve só nos mapas feitos para ela.</summary>
        public IReadOnlyList<MatchWeather> Weathers = MatchWeathers.NoSnow;
        /// <summary>Máximo por time: 8 nos mapas pequenos, 16 nos grandes. A tela corta por ele as listas do ModeVm.</summary>
        public int MaxPerTeam = 8;
    }

    /// <summary>Planta vista de cima: branca com alfa, topo é +Z e direita é +X do Unity. Min e Size em metros, no plano XZ.</summary>
    public sealed class PlanVm { public Texture Image; public Vector2 Min, Size; public Vector3 SiteA, SiteB; }

    // ---- montar partida
    /// <summary>Clima escolhido na montagem. Dynamic muda durante a partida; os outros ficam fixos.</summary>
    public enum MatchWeather { Dynamic, Clear, Cloudy, LightRain, HeavyRain, Fog, Snow }
    public static class MatchWeathers
    {
        public static readonly MatchWeather[] NoSnow = { MatchWeather.Clear, MatchWeather.Cloudy, MatchWeather.LightRain, MatchWeather.HeavyRain, MatchWeather.Fog };
    }
    public enum PlayMode { Teams, Bomb, Elimination, FreeForAll, Conquest }
    /// <summary>
    /// Um modo e as listas de opções que o Core aceita para ele; o host copia das regras. Lista nula ou vazia: o modo não tem a opção.
    /// Em Minutes e KillLimits, 0 é sem limite.
    /// </summary>
    public sealed class ModeVm
    {
        public PlayMode Mode; /// <summary>Falso aparece como "em breve".</summary>
        public bool Available = true;
        public int[] PerTeam, Players, Minutes, KillLimits, WinRounds, RoundTimes, StartMoney, /// <summary>Conquista: pontos para vencer.</summary>
            Points;
    }
    public sealed class SetupVm
    {
        public IReadOnlyList<ModeVm> Modes = Array.Empty<ModeVm>(); public IReadOnlyList<LevelVm> Levels = Array.Empty<LevelVm>();
        /// <summary>Partida em rede pronta para uso. Falso: "Rede local" aparece no menu desativada, com "em breve".</summary>
        public bool Lan;
        public ModeVm Of(PlayMode m) { foreach (var v in Modes) if (v.Mode == m) return v; return null; }
    }
    /// <summary>Uma partida montada. Cada modo usa só os campos das listas do seu ModeVm; Squad vale em Equipes e Side na Bomba e na Eliminação.</summary>
    public sealed class MatchSetup
    {
        public PlayMode Mode; public int Level; public BotSkill Skill = BotSkill.Normal; public SquadId Squad; public Side Side; public bool FriendlyFire;
        public int PerTeam = 5, Rivals = 5, Players = 8, Minutes = 5, KillLimit, WinRounds = 7, RoundTime = 105, StartMoney = 800;
        /// <summary>Um dos LevelVm.Weathers do mapa, ou Dynamic.</summary>
        public MatchWeather Weather;
        /// <summary>Conquista: pontos para vencer.</summary>
        public int Points = 500;
        public MatchSetup Clone() => (MatchSetup)MemberwiseClone();
    }

    /// <summary>Nome de arma, granada ou proteção pelo id da web.</summary>
    public struct ItemVm { public string Id, Name; }

    // ---- compra no meio da partida (tecla B)
    public enum BuyBlock { None, Closed, Shield, Side, Owned, Money }
    public struct BuyOffer { /// <summary>Id da web: arma, colete, granada ou "kit".</summary>
        public string Id; public int Price; public BuyBlock Block; }
    public sealed class BuyMate { public string Name; public IReadOnlyList<string> Items; }
    /// <summary>Loja da partida. Some 1 em Version quando algo mudar; a interface só redesenha nesse caso.</summary>
    public sealed class BuyVm
    {
        public int Version; public bool Open; public int Money, Round; /// <summary>Falso fora da Bomba e da Eliminação.</summary>
        public bool Bomb, Attacking; public IReadOnlyList<BuyOffer> Offers = Array.Empty<BuyOffer>(); public IReadOnlyList<string> Items = Array.Empty<string>();
        public WeaponId Primary, Sidearm; public GearId Vest; public int VestArmor, Frags, Smokes, Flashes; public bool Kit;
        /// <summary>Compras dos aliados; nulo fora dos modos por rodadas.</summary>
        public IReadOnlyList<BuyMate> Mates; public int KillPrize, AllyFine;
    }

    // ---- placar
    public struct RoundMark { public bool Won, Draw; public SquadId Winner; public EndReason Reason; }
    public struct ScoreRow { public string Name; public int Kills, Deaths, Money; public bool Alive, Bomb, Me; /// <summary>Só no Cada um por si: a farda de quem é.</summary>
        public SquadId Squad; }
    public sealed class ScoresVm
    {
        public PlayMode Mode;
        /// <summary>Nos modos por time. No Cada um por si, OursRows é a classificação inteira, já em ordem.</summary>
        public SquadId Squad; public int Ours, Theirs; public IReadOnlyList<ScoreRow> OursRows = Array.Empty<ScoreRow>(), TheirsRows = Array.Empty<ScoreRow>();
        /// <summary>Rodadas já decididas; nulo nos modos sem rodada.</summary>
        public IReadOnlyList<RoundMark> Rounds; public int RoundsMax = 13, SwapAfter = 6; /// <summary>Rodada em jogo, a partir de 1; 0 é nenhuma.</summary>
        public int Now; /// <summary>Mostra dinheiro e quem caiu.</summary>
        public bool Live;
    }

    public struct GainRow { public string Key; public int Times, Total; }
    /// <summary>Resultado de uma rodada. Hero é quem desarmou. Draw é o Winner -1 do Core: ninguém pontua.</summary>
    public sealed class RoundEndVm { public PlayMode Mode; public bool Won, Draw, Over; public EndReason Reason; public Site Site; public string Hero; public ScoresVm Scores; /// <summary>Chaves: win, lose, kill, ally, plant, defuse.</summary>
        public IReadOnlyList<GainRow> Gains = Array.Empty<GainRow>(); public int Money; public bool MoneyMax; }
    public sealed class SideSwapVm { public PlayMode Mode; public bool Attacking, Decisive; public ScoresVm Scores; public int WinRounds = 7, StartMoney = 800, FuseTime = 40, DefuseTime = 15, KitTime = 7; }

    // ---- telas de partida
    public sealed class LoadingVm { public LevelVm Level; public MatchSetup Match; public int SwapAfter = 6, DefuseTime = 15, KitTime = 7; /// <summary>Entra jogando ao terminar, sem esperar a tecla.</summary>
        public bool AutoStart; }
    public sealed class PauseVm { public PlayMode Mode; public LevelVm Level; public int Round, WinRounds = 7, Ours, Theirs; public SquadId Squad; public float SecondsLeft; public bool Timed = true; /// <summary>Só no Cada um por si.</summary>
        public int Place, People; /// <summary>Partida em rede: o jogo não para.</summary>
        public bool Net; }
    /// <summary>Por que a farda ainda não é da pessoa. Money é dinheiro de verdade, sem venda por enquanto.</summary>
    public enum OutfitLock { None, Coins, Goal, Money }
    public sealed class OutfitVm { public string Id; public SquadId Squad; public bool Owned, Worn; public OutfitLock Lock; public int Price; /// <summary>Objetivo: matches, wins, kills ou heads.</summary>
        public string Goal; public int Have, Need; }

    /// <summary>Arma e os acessórios que cabem nela, na ordem da tela. Max é quantos ela leva ao mesmo tempo.</summary>
    public sealed class GunVm { public WeaponId Id; public int Max = 3; public IReadOnlyList<PartVm> Parts = Array.Empty<PartVm>(); }
    /// <summary>Key é o id da tradução; On é estar nesta arma.</summary>
    public sealed class PartVm { public AttachmentId Id; public AttachmentSlot Slot; public string Key, Name, Note; public int Price; public bool Owned, On; public IReadOnlyList<PartEffect> Effects = Array.Empty<PartEffect>(); }
    /// <summary>Uma mudança na arma, já escrita ("+20%"). Good é a favor de quem usa.</summary>
    public struct PartEffect { public string Key, Value; public bool Good; }

    /// <summary>Fim de Equipes e de Cada um por si. Outcome: 1 vitória, 0 empate (Winner -1), -1 derrota.</summary>
    public sealed class MatchEndVm { public LevelVm Level; public ScoresVm Scores; public int Outcome; public int Place, People; public float Accuracy; /// <summary>Moedas ganhas na partida.</summary>
        public int Coins; }
    /// <summary>Fim de Bomba e de Eliminação.</summary>
    public sealed class RoundsEndVm { public LevelVm Level; public ScoresVm Scores; public int Outcome; public float Time; public int Plants, Defuses, Heads, Survived, Coins; }

    // ---- rede local
    public sealed class RoomGuest { public string Name; public bool Host, You, Rival; }
    public sealed class RoomVm { public IReadOnlyList<RoomGuest> Guests = Array.Empty<RoomGuest>(); public MatchSetup Match; public string Address; public int Max = 4; public bool YouHost, CanStart; }

    // ---- vídeo
    public struct ScreenMode { public int Width, Height; }
    public sealed class VideoVm { public string Gpu = ""; public int VramMb; public QualityTier Suggested = QualityTier.Medium; public IReadOnlyList<ScreenMode> Modes = Array.Empty<ScreenMode>(); }

    public sealed class CreditItem { public string Name, Note, Licence; }
    public sealed class CreditGroup { public string Title; public IReadOnlyList<CreditItem> Items = Array.Empty<CreditItem>(); }
}
