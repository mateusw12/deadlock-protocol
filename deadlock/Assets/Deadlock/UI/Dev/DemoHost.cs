// Só no Editor: nada daqui nem de Dev/DeadlockUiDemo entra no jogo pronto.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// Jogo de mentira: mostra todas as telas com dados falsos, no Play (um objeto com este componente) ou nas capturas.
    /// As listas de opções aqui são cópias de exemplo; no jogo, o host as tira das regras do Core.
    /// </summary>
    public sealed class DemoHost : MonoBehaviour, IUiHost
    {
        [Serializable] class Lv { public string id = "", name = "", place = ""; public bool bomb = false; public Vector2 min = default, size = default; public Vector3 siteA = default, siteB = default; }
        [Serializable] class Item { public string id = "", name = ""; }
        [Serializable] class Offer { public string id = ""; public int price = 0; }
        [Serializable] class Data { public Lv[] levels = null; public Item[] weapons = null, grenades = null, gear = null; public Offer[] catalog = null; }

        public static readonly string[] Scenes =
        {
            "splash", "menu", "setup-teams", "setup-bomb", "setup-elim", "setup-ffa", "setup-large", "setup-snow", "lan", "room", "credits", "outfits", "arsenal", "en-arsenal", "dialog", "settings-video", "settings-video-screen", "settings-game",
            "loading", "pause-teams", "pause-ffa", "hud-teams", "hud-bomb", "hud-elim", "hud-ffa", "scores-teams", "scores-ffa", "buy", "round-end", "round-draw", "swap",
            "end-teams", "end-ffa", "end-ffa-draw", "end-bomb", "end-elim-draw", "en-menu", "en-setup-bomb", "en-settings-video",
            "setup-conquest", "settings-keys", "settings-sound", "hud-down", "hud-low", "hud-conquest", "map-conquest", "deploy", "scores-conquest", "end-lose", "en-setup-teams", "en-deploy", "en-buy", "en-end-bomb",
        };

        Data _data; SetupVm _setup; MatchSetup _last; readonly Dictionary<PlayMode, MatchSetup> _drafts = new Dictionary<PlayMode, MatchSetup>(); Camera _cam; BuyVm _buy; UiRoot _ui; VisualElement _world;
        HudState _hud; bool _playing;

        public GameSettings Settings { get; private set; } = new GameSettings();
        public VideoVm Video { get; private set; }
        public SetupVm Setup => _setup;
        public IReadOnlyList<ItemVm> Items { get; private set; }
        public MatchSetup LastMatch => _last;
        public MatchSetup LastOf(PlayMode mode) => _drafts[mode];
        public string PlayerName => "Jogador";
        public IReadOnlyList<CreditGroup> Credits => new[]
        {
            new CreditGroup { Title = "Arte", Items = new[] { new CreditItem { Name = "Texturas de cenário", Note = "Autor de exemplo", Licence = "CC0" }, new CreditItem { Name = "Modelos de soldado", Note = "Feitos para o projeto", Licence = "Próprio" } } },
            new CreditGroup { Title = "Som", Items = new[] { new CreditItem { Name = "Passos e tiros", Note = "Autor de exemplo", Licence = "CC0" } } },
            new CreditGroup { Title = "Letras", Items = new[] { new CreditItem { Name = "Big Shoulders Display", Note = "The Big Shoulders Project Authors", Licence = "OFL 1.1" }, new CreditItem { Name = "Barlow Semi Condensed", Note = "The Barlow Project Authors", Licence = "OFL 1.1" } } },
        };

        static T Sample<T>(string file) where T : UnityEngine.Object => UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/Deadlock/UI/Dev/DeadlockUiDemo/" + file);

        void Load()
        {
            if (_data != null) return;
            _data = JsonUtility.FromJson<Data>(Sample<TextAsset>("demo.json").text);
            Items = _data.weapons.Concat(_data.grenades).Concat(_data.gear).Select(i => new ItemVm { Id = i.id, Name = i.name }).ToList();
            int[] per = Enumerable.Range(1, 16).ToArray(), wins = { 4, 7, 10, 13 }, round = { 75, 105, 150 }, money = { 800, 2400, 9000 };
            _setup = new SetupVm
            {
                Levels = _data.levels.Select((l, i) => new LevelVm { Index = i, Id = l.id, Name = l.name, Place = l.place, Bomb = l.bomb,
                    Description = l.id == "warehouse" ? "Terminal de carga entre a linha férrea e a administração. O galpão corta o mapa ao meio: quem manda nas estantes escolhe por onde entrar." : "" }).ToList(),
                Modes = new[]
                {
                    new ModeVm { Mode = PlayMode.Teams, PerTeam = per, Minutes = new[] { 3, 5, 10, 15, 0 }, KillLimits = new[] { 0, 25, 50, 75, 100 } },
                    new ModeVm { Mode = PlayMode.Bomb, PerTeam = per, WinRounds = wins, RoundTimes = round, StartMoney = money },
                    new ModeVm { Mode = PlayMode.Elimination, PerTeam = per, WinRounds = wins, RoundTimes = round, StartMoney = money },
                    new ModeVm { Mode = PlayMode.FreeForAll, Players = Enumerable.Range(2, 15).ToArray(), Minutes = new[] { 5, 10, 15, 0 }, KillLimits = new[] { 10, 20, 30, 50, 0 } },
                    new ModeVm { Mode = PlayMode.Conquest, Available = false, PerTeam = Enumerable.Range(4, 29).ToArray(), Minutes = new[] { 15, 20, 30, 0 }, Points = new[] { 250, 500, 1000 } },
                },
            };
            foreach (var m in _setup.Modes) _drafts[m.Mode] = new MatchSetup { Mode = m.Mode };
            _drafts[PlayMode.FreeForAll].Minutes = 10; _drafts[PlayMode.FreeForAll].KillLimit = 30;
            _last = _drafts[PlayMode.Bomb];
            Video = new VideoVm { Gpu = "GeForce RTX 4050", VramMb = 6144, Suggested = QualityTier.High, Modes = new[] { new ScreenMode { Width = 1280, Height = 720 }, new ScreenMode { Width = 1920, Height = 1080 }, new ScreenMode { Width = 2560, Height = 1440 } } };
        }

        /// <summary>O Galpão 12 e os times vêm nulos, como pode acontecer no jogo: aparece a arte do pacote.</summary>
        public Texture Photo(string levelId) => Sample<Texture2D>(levelId + ".jpg");
        public IReadOnlyList<Texture> Photos(string levelId) => null;
        public Texture TeamPhoto(SquadId squad) => null;
        public Texture OutfitPhoto(string id) => null;
        public int Coins { get; private set; } = 2140;
        public IReadOnlyList<OutfitVm> Outfits { get; } = new[]
        {
            new OutfitVm { Id = "police_standard", Owned = true, Worn = true }, new OutfitVm { Id = "police_night", Lock = OutfitLock.Coins, Price = 1500 }, new OutfitVm { Id = "police_winter", Lock = OutfitLock.Coins, Price = 5000 }, new OutfitVm { Id = "police_veteran", Lock = OutfitLock.Goal, Goal = "wins", Have = 9, Need = 25 }, new OutfitVm { Id = "police_blackgold", Lock = OutfitLock.Money },
            new OutfitVm { Id = "rust_standard", Squad = SquadId.Rust, Owned = true, Worn = true }, new OutfitVm { Id = "rust_mechanic", Squad = SquadId.Rust, Owned = true }, new OutfitVm { Id = "rust_warlord", Squad = SquadId.Rust, Lock = OutfitLock.Money },
        };
        public bool BuyOutfit(string id) { var o = Outfits.First(x => x.Id == id); if (o.Price > Coins) return false; Coins -= o.Price; return o.Owned = true; }
        public bool WearOutfit(string id) { var o = Outfits.First(x => x.Id == id); foreach (var x in Outfits) if (x.Squad == o.Squad) x.Worn = x == o; return true; }
        static PartVm Part(AttachmentId id, AttachmentSlot slot, string key, string name, int price, bool owned, bool on, params PartEffect[] effects) => new PartVm { Id = id, Slot = slot, Key = key, Name = name, Note = "O que muda na arma e o que custa em troca.", Price = price, Owned = owned, On = on, Effects = effects };
        public IReadOnlyList<GunVm> Arsenal { get; } = new[] { WeaponId.Carbine, WeaponId.Smg, WeaponId.Battle, WeaponId.Pump, WeaponId.Lmg, WeaponId.Dmr, WeaponId.Marksman, WeaponId.Pistol, WeaponId.Revolver }.Select(w => new GunVm
        {
            Id = w, Parts = new[]
            {
                Part(AttachmentId.Silencer, AttachmentSlot.Muzzle, "silencer", "Silenciador", 1200, true, w == WeaponId.Carbine, new PartEffect { Key = "heard", Value = "12 m", Good = true }, new PartEffect { Key = "flash", Value = "−95%", Good = true }, new PartEffect { Key = "reach", Value = "−15%" }),
                Part(AttachmentId.Compensator, AttachmentSlot.Muzzle, "compensator", "Compensador", 700, false, false), Part(AttachmentId.FlashHider, AttachmentSlot.Muzzle, "flashHider", "Quebra-chamas", 400, true, false), Part(AttachmentId.LongBarrel, AttachmentSlot.Muzzle, "longBarrel", "Cano longo", 900, false, false),
                Part(AttachmentId.Holographic, AttachmentSlot.Sight, "holographic", "Holográfica", 500, true, w == WeaponId.Carbine), Part(AttachmentId.Scope2, AttachmentSlot.Sight, "scope2", "Luneta 2×", 800, false, false), Part(AttachmentId.Scope4, AttachmentSlot.Sight, "scope4", "Luneta 4×", 2400, false, false),
                Part(AttachmentId.VerticalGrip, AttachmentSlot.Under, "verticalGrip", "Empunhadura vertical", 600, false, false), Part(AttachmentId.Bipod, AttachmentSlot.Under, "bipod", "Bipé", 900, false, false), Part(AttachmentId.BigMag, AttachmentSlot.Magazine, "bigMag", "Carregador estendido", 1000, false, false),
            },
        }).ToList();
        public bool BuyPart(AttachmentId id) { int price = Arsenal[0].Parts.First(p => p.Id == id).Price; if (price > Coins) return false; Coins -= price; foreach (var g in Arsenal) foreach (var p in g.Parts) if (p.Id == id) p.Owned = true; return true; }
        public bool FitPart(WeaponId gun, AttachmentId id, bool on) { var g = Arsenal.First(x => x.Id == gun); var part = g.Parts.First(p => p.Id == id); foreach (var p in g.Parts) if (on && p.Slot == part.Slot) p.On = false; part.On = on; return true; }
        public PlanVm Plan(string levelId)
        {
            var l = _data.levels.First(x => x.id == levelId);
            return new PlanVm { Image = Sample<Texture2D>("plan_" + l.id + ".png"), Min = l.min, Size = l.size, SiteA = l.siteA, SiteB = l.siteB };
        }

        // ---- ações
        public void ApplySettings(GameSettings s) => Settings = s;
        public void StartMatch(MatchSetup s)
        {
            _last = s.Clone(); _drafts[s.Mode] = _last; _ui.ShowLoading(new LoadingVm { Level = _setup.Levels[s.Level], Match = _last, SwapAfter = s.WinRounds - 1 }); _ui.LoadProgress(1); _ui.LoadReady();
        }
        public void Resume() { _ui.ShowGame(); Play(_last.Mode); }
        public void Restart() => Resume();
        public void LeaveGame() { _playing = false; _world?.Show(false); }
        public void QuitGame() => _ui.Toast("QuitGame");
        public bool Buy(string id) => true;
        public void HostRoom(string name) => ShowRoom(true);
        public void JoinRoom(string name, string address) => ShowRoom(false);
        public void LeaveRoom() { }
        public void SetRoomSide(bool rival) { }
        public void SetRoomMatch(MatchSetup s) { if (s != null) _drafts[s.Mode] = _last = s.Clone(); ShowRoom(true); }
        public void StartRoom() => StartMatch(_last);
        void ShowRoom(bool host) => _ui.ShowRoom(new RoomVm { Match = _last, Address = "192.168.0.24", YouHost = host, CanStart = true, Guests = new[] { new RoomGuest { Name = "Jogador", Host = true, You = host }, new RoomGuest { Name = "Convidado", You = !host, Rival = true } } });

        // ---- modo Play
        void Start() { Load(); Create(); _ui.ShowSplash(); }
        void Update()
        {
            if (_ui == null || !_playing || _ui.Blocking) return;
            if (_ui.Keys.Player.FindAction("Pause") is var pause && pause != null && pause.WasPressedThisFrame()) { ShowPause(_last.Mode); return; }
            _hud.Dt = Time.deltaTime; _hud.ShowScores = _ui.Keys.Player.FindAction("Scores")?.IsPressed() ?? false; _ui.Hud.Set(in _hud);
        }

        void Create()
        {
            _ui = UiRoot.Create(this);
            _world = Kit.Picture(null, "fill").Ghost(); _world.Show(false); _ui.Root.Insert(0, _world);
            if (_cam == null) { var go = new GameObject("Demo camera") { hideFlags = HideFlags.HideAndDontSave }; _cam = go.AddComponent<Camera>(); _cam.enabled = false; go.transform.position = new Vector3(0, 1.6f, 0); _cam.fieldOfView = 60; }
        }
        public void Dispose() { if (_ui != null) DestroyImmediate(_ui.gameObject); if (_cam != null) DestroyImmediate(_cam.gameObject); _ui = null; _cam = null; }

        /// <summary>Recria a interface e abre uma das Scenes, já parada no estado final.</summary>
        public void Show(string scene, float aspect = 16f / 9f)
        {
            _data = null; Load(); Settings = new GameSettings { ShowFps = false, Language = scene.StartsWith("en-") ? Language.En : Language.Pt }; _last = _drafts[PlayMode.Bomb]; _playing = false;
            Create(); Num.Clear(); _ui.Root.AddToClassList("still"); _cam.aspect = aspect;
            var level = _setup.Levels[0];
            switch (scene.StartsWith("en-") ? scene.Substring(3) : scene)
            {
                case "splash": _ui.ShowSplash(); _ui.Tick(5); break;
                case "menu": _ui.ShowMenu(); break;
                case "setup-teams": _ui.ShowSetup(PlayMode.Teams); break;
                case "setup-bomb": _ui.ShowSetup(PlayMode.Bomb); break;
                case "setup-large": _setup.Levels[4].MaxPerTeam = 16; _drafts[PlayMode.Teams].Level = 4; _drafts[PlayMode.Teams].PerTeam = _drafts[PlayMode.Teams].Rivals = 16; _ui.ShowSetup(PlayMode.Teams); break;
                case "setup-snow": _setup.Levels[0].Weathers = new[] { MatchWeather.Clear, MatchWeather.Cloudy, MatchWeather.Fog, MatchWeather.Snow }; _drafts[PlayMode.Bomb].Weather = MatchWeather.Snow; _ui.ShowSetup(PlayMode.Bomb); break;
                case "setup-conquest": _setup.Modes[4].Available = true; _setup.Levels[4].Conquest = true; _setup.Levels[4].MaxPerTeam = 32; _drafts[PlayMode.Conquest].Level = 4; _drafts[PlayMode.Conquest].PerTeam = _drafts[PlayMode.Conquest].Rivals = 32; _drafts[PlayMode.Conquest].Minutes = 20; _ui.ShowSetup(PlayMode.Conquest); break;
                case "settings-keys": _ui.ShowMenu(); _ui.OpenSettings("keys"); break;
                case "settings-sound": _ui.ShowMenu(); _ui.OpenSettings("sound"); break;
                case "hud-down": Play(PlayMode.Teams); _hud.Health = 0; _hud.Alive = false; _hud.RespawnIn = 3; _hud.KillerName = "Otto"; _hud.KillerCause = WeaponId.Battle; _ui.Hud.Set(in _hud); break;
                case "hud-low": Play(PlayMode.Bomb); _hud.Health = 14; _ui.Hud.Set(in _hud); break;
                case "hud-conquest": Play(PlayMode.Conquest); break;
                case "map-conquest": Play(PlayMode.Conquest); _hud.ShowMap = true; _ui.Hud.Set(in _hud); break;
                case "deploy": Play(PlayMode.Conquest); _hud.Alive = false; _hud.RespawnIn = 6; _ui.Hud.Set(in _hud); break;
                case "scores-conquest": Play(PlayMode.Conquest); _ui.Hud.SetScores(Scores(PlayMode.Conquest, true)); _hud.ShowScores = true; _ui.Hud.Set(in _hud); break;
                case "end-lose": _ui.ShowEnd(new RoundsEndVm { Level = level, Scores = Scores(PlayMode.Bomb, false), Outcome = -1, Time = 1260, Plants = 3, Defuses = 1, Heads = 6, Survived = 5 }); break;
                case "setup-elim": _ui.ShowSetup(PlayMode.Elimination); break;
                case "setup-ffa": _ui.ShowSetup(PlayMode.FreeForAll); break;
                case "lan": _ui.OpenLan(); break;
                case "room": ShowRoom(true); break;
                case "outfits": _ui.ShowMenu(); _ui.OpenOutfits(); break;
                case "arsenal": _ui.ShowMenu(); _ui.OpenArsenal(); break;
                case "credits": _ui.ShowMenu(); _ui.OpenCredits(); break;
                case "dialog": _ui.ShowMenu(); _ui.Confirm(Text.Get("menu.quit.title"), Text.Get("menu.quit.text"), Text.Get("menu.quit.yes"), null); break;
                case "settings-video": case "settings-video-screen": _ui.ShowMenu(); _ui.OpenSettings("video"); break;
                case "settings-game": _ui.ShowMenu(); _ui.OpenSettings("game"); break;
                case "loading": _ui.ShowLoading(new LoadingVm { Level = level, Match = _last, SwapAfter = 6 }); _ui.LoadProgress(1); _ui.LoadReady(); break;
                case "pause-teams": Play(PlayMode.Teams); ShowPause(PlayMode.Teams); break;
                case "pause-ffa": Play(PlayMode.FreeForAll); ShowPause(PlayMode.FreeForAll); break;
                case "hud-teams": Play(PlayMode.Teams); break;
                case "hud-bomb": Play(PlayMode.Bomb); break;
                case "hud-elim": Play(PlayMode.Elimination); break;
                case "hud-ffa": Play(PlayMode.FreeForAll); break;
                case "scores-teams": Play(PlayMode.Bomb); _ui.Hud.SetScores(Scores(PlayMode.Bomb, true)); _hud.ShowScores = true; _ui.Hud.Set(in _hud); break;
                case "scores-ffa": Play(PlayMode.FreeForAll); _ui.Hud.SetScores(Scores(PlayMode.FreeForAll, true, 16)); _hud.ShowScores = true; _ui.Hud.Set(in _hud); break;
                case "buy": Play(PlayMode.Bomb); _ui.Hud.OpenBuy(); break;
                case "round-end": Play(PlayMode.Bomb); _hud.Phase = Phase.Ended; _hud.Left = 5; _ui.Hud.RoundEnd(new RoundEndVm { Mode = PlayMode.Bomb, Won = true, Reason = EndReason.Defuse, Hero = "Lia", Site = Site.B, Scores = Scores(PlayMode.Bomb, true), Money = 5200, Gains = new[] { new GainRow { Key = "win", Times = 1, Total = 3250 }, new GainRow { Key = "kill", Times = 2, Total = 600 } } }); break;
                case "round-draw": Play(PlayMode.Elimination); _hud.Phase = Phase.Ended; _hud.Left = 5; _ui.Hud.RoundEnd(new RoundEndVm { Mode = PlayMode.Elimination, Draw = true, Reason = EndReason.Time, Scores = Scores(PlayMode.Elimination, true), Money = 2700, Gains = new[] { new GainRow { Key = "lose", Times = 1, Total = 1400 } } }); break;
                case "swap": Play(PlayMode.Elimination); _ui.Hud.SideSwap(new SideSwapVm { Mode = PlayMode.Elimination, Attacking = true, Scores = Scores(PlayMode.Elimination, true) }); break;
                case "end-teams": _ui.ShowEnd(new MatchEndVm { Level = level, Scores = Scores(PlayMode.Teams, false), Outcome = 1, Place = 2, People = 10, Accuracy = 0.31f }); break;
                case "end-ffa": _ui.ShowEnd(new MatchEndVm { Level = level, Scores = Scores(PlayMode.FreeForAll, false, 16), Outcome = -1, Place = 3, People = 16, Accuracy = 0.27f }); break;
                case "end-ffa-draw": var tied = Scores(PlayMode.FreeForAll, false, 8); var list = tied.OursRows.ToList(); var two = list[1]; two.Kills = list[0].Kills; list[1] = two; tied.OursRows = list; _ui.ShowEnd(new MatchEndVm { Level = level, Scores = tied, Outcome = 0, Place = 3, People = 8, Accuracy = 0.4f }); break;
                case "end-bomb": _ui.ShowEnd(new RoundsEndVm { Level = level, Scores = Scores(PlayMode.Bomb, false), Outcome = 1, Time = 1260, Plants = 3, Defuses = 1, Heads = 6, Survived = 5 }); break;
                case "end-elim-draw": _ui.ShowEnd(new RoundsEndVm { Level = level, Scores = Scores(PlayMode.Elimination, false), Outcome = 0, Time = 1100, Heads = 4, Survived = 6 }); break;
            }
        }

        void ShowPause(PlayMode mode) => _ui.ShowPause(new PauseVm { Mode = mode, Level = _setup.Levels[0], Round = 5, Ours = 14, Theirs = 17, Squad = SquadId.Police, SecondsLeft = 187, Place = 3, People = 8 });

        ScoresVm Scores(PlayMode mode, bool live, int people = 10)
        {
            string[] names = { "Jogador", "Lia", "Bruno", "Caio", "Nina", "Otto", "Sara", "Davi", "Iris", "Theo", "Vera", "Raul", "Gil", "Ana", "Enzo", "Mel" };
            ScoreRow Row(int i, int k) => new ScoreRow { Name = names[i], Kills = k, Deaths = (i * 5 + 3) % 11, Money = 800 + i * 650, Alive = i % 4 != 2, Bomb = i == 3, Me = i == 0, Squad = i % 2 == 0 ? SquadId.Police : SquadId.Rust };
            var s = new ScoresVm { Mode = mode, Squad = SquadId.Police, Live = live };
            if (mode == PlayMode.FreeForAll) { s.OursRows = Enumerable.Range(0, people).Select(i => Row(i, Math.Max(0, 24 - i * 2 + (i == 0 ? -5 : 0)))).OrderByDescending(r => r.Kills).ToList(); return s; }
            if (mode == PlayMode.Conquest)
            {
                ScoreRow Big(int i, bool ours) { var r = Row(i, 21 - i); r.Me = ours && i == 0; if (!ours) r.Name += " " + (i + 2); return r; }
                s.Ours = 312; s.Theirs = 274; s.OursRows = Enumerable.Range(0, 16).Select(i => Big(i, true)).ToList(); s.TheirsRows = Enumerable.Range(0, 16).Select(i => Big(i, false)).ToList(); return s;
            }
            s.OursRows = Enumerable.Range(0, 5).Select(i => Row(i, 14 - i * 2)).ToList(); s.TheirsRows = Enumerable.Range(5, 5).Select(i => Row(i, 17 - i)).ToList();
            if (mode == PlayMode.Teams) { s.Ours = 40; s.Theirs = 34; return s; }
            bool bomb = mode == PlayMode.Bomb; var marks = new List<RoundMark>();
            for (int i = 0; i < 11; i++) marks.Add(new RoundMark { Won = i % 3 != 1, Draw = !bomb && (i == 4 || i == 8), Winner = i % 3 != 1 ? (i < 6 ? SquadId.Police : SquadId.Rust) : (i < 6 ? SquadId.Rust : SquadId.Police), Reason = bomb ? (EndReason)(i % 4) : i % 2 == 0 ? EndReason.Elimination : EndReason.Time });
            s.Rounds = marks; s.Now = 12; s.Ours = marks.Count(m => m.Won && !m.Draw); s.Theirs = marks.Count(m => !m.Won && !m.Draw); return s;
        }

        /// <summary>HUD em andamento, com a foto do cenário no lugar do mundo.</summary>
        void Play(PlayMode mode)
        {
            _playing = true; bool war = mode == PlayMode.Conquest; var level = _setup.Levels[war ? 4 : 0]; var plan = Plan(level.Id); bool rounds = mode == PlayMode.Bomb || mode == PlayMode.Elimination, solo = mode == PlayMode.FreeForAll, bomb = mode == PlayMode.Bomb;
            _ui.ShowGame(); Kit.SetPicture(_world, Photo("hud")); _world.Show(true); _ui.Hud.Reset(); _ui.Hud.SetPlan(plan);
            _buy = new BuyVm
            {
                Open = true, Money = 5200, Round = 5, Bomb = bomb, Attacking = false, Primary = WeaponId.Carbine, Sidearm = WeaponId.Pistol, Vest = GearId.Vest, VestArmor = 40, Frags = 1, Flashes = 2, KillPrize = 300, AllyFine = 300,
                Offers = _data.catalog.Where(o => bomb || o.id != "kit").Select((o, i) => new BuyOffer { Id = o.id, Price = o.price, Block = o.price > 5200 ? BuyBlock.None : o.id == "vest" || o.id == "carbine" ? BuyBlock.Owned : BuyBlock.None }).Select(o => { if (o.Price > 5200) o.Block = BuyBlock.Money; return o; }).ToList(),
                Mates = rounds ? new[] { new BuyMate { Name = "Lia", Items = new[] { "battle", "vest", "frag" } }, new BuyMate { Name = "Bruno", Items = new string[0] } } : null,
            };
            _ui.Hud.SetBuy(_buy);
            var allies = solo ? Array.Empty<AllyMark>() : new[] { new AllyMark { Head = new Vector3(-4, 1.8f, 12), Name = "Lia", Always = true }, new AllyMark { Head = new Vector3(6, 1.8f, 18), Name = "Bruno", Always = true } };
            var at = new Vector3(plan.Min.x + plan.Size.x * 0.5f, 0, plan.Min.y + plan.Size.y * 0.5f);
            var blips = new[] { new MapBlip { Pos = at + new Vector3(6, 0, 9), Squad = SquadId.Police }, new MapBlip { Pos = at + new Vector3(-9, 0, 4), Squad = SquadId.Rust }, new MapBlip { Pos = at + new Vector3(3, 0, 16), Enemy = true, Squad = SquadId.Rust } };
            _hud = new HudState
            {
                Camera = _cam, Mode = mode, Alive = true, Pos = at, Health = 68, MaxHealth = 100, Armor = 35, MaxArmor = 100,
                Weapon = WeaponId.Carbine, Primary = WeaponId.Carbine, Sidearm = WeaponId.Pistol, Melee = WeaponId.Knife, Ammo = 22, Reserve = 90, Capacity = 30, Frags = 1, Flashes = 2, Spread = 0.8f,
                Squad = SquadId.Police, Ours = solo ? 12 : rounds ? 4 : 27, Theirs = solo ? 15 : rounds ? 3 : 24, PerTeam = 5, AliveOurs = 3, AliveTheirs = 4, FriendlyFire = !solo,
                Time = 187, Timed = true, KillLimit = mode == PlayMode.Teams ? 50 : solo ? 30 : 0, Place = 3, People = 8, LeaderName = "Lia", LeaderSquad = SquadId.Rust,
                Phase = Phase.Live, Round = 8, Left = 64, Money = 5200, Kit = bomb, SiteA = at + new Vector3(-12, 0, 24), SiteB = at + new Vector3(15, 0, 30),
                Blips = blips, BlipCount = solo ? 2 : blips.Length, Allies = allies, AllyCount = allies.Length,
            };
            if (war)
            {
                Vector3 At(float x, float z) => new Vector3(plan.Min.x + plan.Size.x * x, 0, plan.Min.y + plan.Size.y * z);
                _hud.Ours = 312; _hud.Theirs = 274; _hud.GoalPoints = 500; _hud.KillLimit = 0; _hud.PerTeam = 16; _hud.Pos = at + new Vector3(5, 0, -9); _hud.InSector = 3; _hud.SectorCount = 5;
                _hud.Sectors = new[]
                {
                    new SectorMark { Name = "A", Pos = At(0.24f, 0.14f), Owner = 1, Mine = 2 }, new SectorMark { Name = "B", Pos = At(0.72f, 0.3f), Owner = 1, Contested = true, Mine = 2, Rivals = 1 }, new SectorMark { Name = "C", Pos = at, Owner = 0, Taking = 1, Progress = 0.6f, Mine = 3, Rivals = 0 },
                    new SectorMark { Name = "D", Pos = At(0.28f, 0.72f), Owner = -1, Taking = 1, Progress = 0.35f, Mine = 1 }, new SectorMark { Name = "E", Pos = At(0.7f, 0.9f), Owner = -1, Rivals = 2 },
                };
                _hud.Blips = Enumerable.Range(0, 14).Select(i => new MapBlip { Pos = At(0.15f + i * 0.37f % 0.7f, 0.1f + i * 0.23f % 0.8f), Enemy = i % 4 == 3, Squad = SquadId.Police }).ToArray(); _hud.BlipCount = 14;
            }
            if (bomb) { _hud.SiteA = new Vector3(-9, 0, 25); _hud.SiteB = new Vector3(11, 0, 28); }
            _ui.Hud.Set(in _hud);
            _ui.Hud.Kill(new KillNote { By = "Jogador", Victim = "Otto", ByOurs = true, ByMe = true, Head = true, Cause = WeaponId.Carbine, BySquad = SquadId.Police, VictimSquad = SquadId.Rust });
            _ui.Hud.Kill(new KillNote { By = "Sara", Victim = "Bruno", ByOurs = false, VictimOurs = true, Cause = GrenadeId.Frag, BySquad = SquadId.Rust, VictimSquad = SquadId.Police });
        }

        /// <summary>Repõe o HUD depois do layout: mira e marcas dependem do tamanho da tela.</summary>
        public void Refresh()
        {
            if (_playing && !_ui.Blocking) { _ui.Hud.Set(in _hud); _ui.Tick(0.01f); }
            _ui.Refocus();
        }

        // ---- conferência
        /// <summary>
        /// Depois do layout: texto cortado ou fora da tela, foco que as setas não alcançam e controle que o mouse não acerta.
        /// Devolve uma linha por defeito.
        /// </summary>
        public string Audit()
        {
            var root = _ui.Root; var screens = root.Q(null, "layer"); var top = screens.childCount > 0 ? screens[screens.childCount - 1] : _ui.Hud.Buying ? root.Q(null, "buy") : _ui.Hud.Deploying ? root.Q(null, "war") : null;
            var bad = new StringBuilder(); var view = root.worldBound;
            bool Visible(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden || e.resolvedStyle.opacity < 0.05f) return false; return true; }
            bool Scrolled(VisualElement e) => e.GetFirstAncestorOfType<ScrollView>() != null;
            foreach (var l in (top ?? root).Query<Label>().ToList())
            {
                if (string.IsNullOrEmpty(l.text) || !Visible(l) || l.ClassListContains("mate-name")) continue; var b = l.worldBound;
                if (l.resolvedStyle.whiteSpace == WhiteSpace.NoWrap) { var need = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x; if (need > l.contentRect.width + 1.5f) bad.Append($"cortado: \"{l.text}\" {need:0} em {l.contentRect.width:0}\n"); }
                if (!Scrolled(l) && (b.xMin < view.xMin - 1 || b.xMax > view.xMax + 1 || b.yMin < view.yMin - 1 || b.yMax > view.yMax + 1)) bad.Append($"fora da tela: \"{l.text}\" {b}\n");
                var box = l.parent; while (box != null && box.ClassListContains("btn-words")) box = box.parent;
                if (box != null && !Scrolled(l) && !l.ClassListContains("title") && (b.xMax > box.worldBound.xMax + 2 || b.yMax > box.worldBound.yMax + 6)) bad.Append($"passa da caixa: \"{l.text}\" em {string.Join(".", box.GetClasses())}\n");
            }
            if (top == null) return bad.ToString();
            var all = new List<VisualElement>();
            void Gather(VisualElement e) { if (e.resolvedStyle.display == DisplayStyle.None || !e.enabledSelf) return; if (e.focusable && !(e is ScrollView) && !(e is Scroller)) all.Add(e); if (e is TextField) return; foreach (var c in e.Children()) Gather(c); }
            Gather(top);
            string Name(VisualElement e) => e.Q<Label>()?.text is string t && t.Length > 0 ? t : string.Join(".", e.GetClasses());
            foreach (var e in all)
            {
                e.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(e); var c = e.worldBound.center; var hit = root.panel.Pick(c);
                while (hit != null && hit != e) hit = hit.parent;
                if (hit == null && !(Scrolled(e) && !e.GetFirstAncestorOfType<ScrollView>().worldBound.Contains(c))) bad.Append($"mouse não acerta: {Name(e)}\n");
            }
            if (all.Count == 0) return bad.ToString();
            var seen = new HashSet<VisualElement>(); var queue = new Queue<VisualElement>();
            var first = root.focusController.focusedElement as VisualElement; if (first == null || !all.Contains(first)) { if (!top.ClassListContains("buy")) bad.Append("abre sem foco\n"); first = all[0]; }
            seen.Add(first); queue.Enqueue(first);
            while (queue.Count > 0)
            {
                var e = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    // Andar de lado na fileira de abas refaz a página (o foco abre a aba): as abas não entram na conta.
                    if (d < 2 && e.ClassListContains("side-tab") && !(d == 0 && e.parent.IndexOf(e) == 0)) continue;
                    if (d < 2 && (e is Segment || e is Stepper || e is Range)) continue;
                    e.Focus(); Focusing.Move(top, d == 0 ? -1 : d == 1 ? 1 : 0, d == 2 ? -1 : d == 3 ? 1 : 0);
                    var f = root.focusController.focusedElement as VisualElement; while (f != null && !all.Contains(f)) f = f.parent;
                    if (f != null && seen.Add(f)) queue.Enqueue(f);
                }
            }
            if (top.ClassListContains("buy")) return bad.ToString();
            // Nas configurações, chega-se a Voltar andando pelas abas, que não entram na conta.
            bool tabs = all.Exists(x => x.ClassListContains("side-tab")); foreach (var e in all) if (!seen.Contains(e) && !e.ClassListContains("side-tab") && !(tabs && e.ClassListContains("back"))) bad.Append($"setas não alcançam: {Name(e)}\n");
            return bad.ToString();
        }
    }
}
#endif
