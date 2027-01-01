using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Deadlock.Audio;
using Deadlock.Core;
using Deadlock.Render;
using Deadlock.UI;
using UnityEngine;
using PlayMode = Deadlock.UI.PlayMode;
using Text = Deadlock.UI.Text;

namespace Deadlock.Game
{
    /// <summary>Único objeto da cena Main: cria os serviços, atende a interface e monta e desmonta as partidas.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameHost : MonoBehaviour, IUiHost
    {
        [Tooltip("Céu com tempo limpo")] public Texture Sky;
        [Tooltip("Mantém no build as variantes de shader que só materiais criados em jogo usam")] public Material[] Keep;

        public static GameHost I { get; private set; }
        /// <summary>Outro jogador no lugar da pessoa (robô de teste); vale da próxima partida em diante.</summary>
        public static Func<IDriver> Player;
        /// <summary>Semente e clima fixos, para teste repetível.</summary>
        public static int? Seed; public static WeatherKind? Climate;
        /// <summary>Ritmo da partida; acima de 1 só em teste.</summary>
        public static float Speed = 1;

        public Services S { get; private set; }
        public MatchRun Run { get; private set; }
        /// <summary>Partida montada, esperando a pessoa ou em andamento.</summary>
        public bool Ready { get; private set; }

        private ISaveStore _store; private Stage _stage; private Light _sun; private Controls _controls; private Coroutine _loading; private readonly Dictionary<PlayMode, MatchSetup> _last = new Dictionary<PlayMode, MatchSetup>(); private PlayMode _lastMode; private bool _shopped;

        // ---------------------------------------------------------------- abrir e fechar

        private void Awake()
        {
            if (I != null) { Destroy(gameObject); return; }
            I = this; _store = new DiskStore(Application.persistentDataPath); Settings = SettingsStore.Load(_store, out bool first); Profile = ProfileRules.Load(_store); if (first) Settings.Quality = GraphicsDirector.Suggest();
            Setup = Setups.Options(); Credits = Setups.Credits(); Items = Weapons.All.Select(w => new ItemVm { Id = Names.Of(w.Id), Name = w.Name }).Concat(Grenades.All.Select(g => new ItemVm { Id = Names.Of(g.Id), Name = g.Name })).Concat(Gears.All.Select(g => new ItemVm { Id = Names.Of(g.Id), Name = g.Name })).ToList();
            foreach (var m in Setup.Modes) if (m.Available) _last[m.Mode] = Setups.Load(_store, m.Mode); _lastMode = Setups.LastMode(_store);
            Video = new VideoVm { Gpu = SystemInfo.graphicsDeviceName, VramMb = SystemInfo.graphicsMemorySize, Suggested = GraphicsDirector.Suggest(), Modes = UnityEngine.Screen.resolutions.Select(r => (r.width, r.height)).Distinct().Select(r => new ScreenMode { Width = r.width, Height = r.height }).ToList() };

            var eye = new GameObject("Câmera") { tag = "MainCamera" }; eye.transform.SetParent(transform, false); var cam = eye.AddComponent<Camera>(); cam.nearClipPlane = 0.012f; cam.farClipPlane = 700; cam.allowHDR = true; cam.fieldOfView = Settings.Fov; eye.AddComponent<AudioListener>();
            var sun = new GameObject("Sol"); sun.transform.SetParent(transform, false); _sun = sun.AddComponent<Light>(); _sun.type = LightType.Directional; _sun.shadows = LightShadows.Soft; _sun.enabled = false;
            S = new Services { Camera = cam, Settings = () => Settings, Outfit = q => ProfileRules.Worn(Profile, q).Id, Graphics = GraphicsDirector.Create(transform), Fx = Fx.Create(transform), Weather = Weather.Create(transform), Audio = AudioDirector.Create(transform), Common = Common.Create(transform) };
            S.Fx.World = Stage.Solid; S.Fx.SetView(cam); S.Weather.SetView(cam); S.Weather.Thunder += (at, delay) => S.Audio.Thunder(delay, 1 - at.magnitude / 2100); S.Graphics.Attach(cam); S.Audio.OcclusionMask = Stage.Solid; S.Audio.SetListener(eye.transform);
            S.Graphics.Apply(Settings); S.Audio.Apply(Settings); UiRoot.Cue = Cue; S.Ui = UiRoot.Create(this); _controls = new Controls(S.Ui, () => Settings); S.Ui.ShowSplash(true); StartCoroutine(Boot());
        }

        /// <summary>Lê o que é comum a todas as partidas enquanto a abertura passa.</summary>
        private IEnumerator Boot() { yield return null; S.Fx.WarmUp(); foreach (var (k, what) in S.Common.Load()) { S.Ui.BootProgress(k, UI.Text.Get(what)); yield return null; } S.Ui.BootReady(); }

        private void OnDestroy() { if (I != this) return; I = null; if (UiRoot.Cue == Cue) UiRoot.Cue = null; Paint.Clear(); PlanPainter.Clear(); Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        private void Cue(UiCue c)
        {
            switch (c)
            {
                case UiCue.Hover: case UiCue.Tick: S.Audio.PlayUi(UiSound.Hover); break; case UiCue.Click: case UiCue.Back: case UiCue.Open: case UiCue.Close: S.Audio.PlayUi(UiSound.Click); break;
                case UiCue.Buy: S.Audio.PlayUi(UiSound.Buy); break; case UiCue.Deny: S.Audio.PlayUi(UiSound.Deny); break;
            }
        }

        // ---------------------------------------------------------------- dados da interface

        public GameSettings Settings { get; private set; }
        public VideoVm Video { get; private set; }
        public SetupVm Setup { get; private set; }
        public IReadOnlyList<ItemVm> Items { get; private set; }
        public MatchSetup LastMatch => _last[_lastMode];
        public MatchSetup LastOf(PlayMode mode) => _last.TryGetValue(mode, out var s) ? s : LastMatch;
        public IReadOnlyList<UI.CreditGroup> Credits { get; private set; }
        public string PlayerName => "Jogador";
        public Texture Photo(string levelId) => Resources.Load<Texture2D>("Game/Photos/" + levelId + "_1");
        public IReadOnlyList<Texture> Photos(string levelId) => Enumerable.Range(1, 6).Select(i => (Texture)Resources.Load<Texture2D>("Game/Photos/" + levelId + "_" + i)).Where(t => t != null).ToList();
        public Texture TeamPhoto(SquadId squad) => null;
        public Texture OutfitPhoto(string id) => Resources.Load<Texture2D>("Game/Outfits/" + id);
        public Profile Profile { get; private set; }
        public int Coins => Profile.Coins;
        public IReadOnlyList<OutfitVm> Outfits => Core.Outfits.All.Select(o => new OutfitVm
        {
            Id = o.Id, Squad = o.Squad, Owned = ProfileRules.Has(Profile, o), Worn = ProfileRules.Worn(Profile, o.Squad) == o, Price = o.Price, Goal = Names.Of(o.Goal), Have = ProfileRules.Progress(Profile, o.Goal), Need = o.Amount,
            Lock = o.Source switch { OutfitSource.Coins => OutfitLock.Coins, OutfitSource.Goal => OutfitLock.Goal, OutfitSource.Money => OutfitLock.Money, _ => OutfitLock.None },
        }).ToList();
        public bool BuyOutfit(string id) { bool ok = ProfileRules.Buy(Profile, id); if (ok) ProfileRules.Store(_store, Profile); return ok; }
        public bool WearOutfit(string id) { bool ok = ProfileRules.Wear(Profile, id); if (ok) ProfileRules.Store(_store, Profile); return ok; }

        public IReadOnlyList<GunVm> Arsenal => Weapons.All.Where(w => Attachments.For(w.Id).Count > 0).Select(w => new GunVm
        {
            Id = w.Id, Max = AttachmentRules.Max, Parts = Attachments.For(w.Id).Select(Attachments.Get).Select(a => new PartVm { Id = a.Id, Slot = a.Slot, Key = Names.Of(a.Id), Name = a.Name, Note = a.Description, Price = a.Price, Owned = Profile.Parts.Contains(a.Id), On = Profile.Kits.TryGetValue(w.Id, out var kit) && kit.Contains(a.Id), Effects = Effects(a) }).ToList(),
        }).ToList();
        public bool BuyPart(AttachmentId id) { bool ok = ProfileRules.Buy(Profile, id); if (ok) ProfileRules.Store(_store, Profile); return ok; }
        public bool FitPart(WeaponId gun, AttachmentId id, bool on) { bool ok = ProfileRules.Fit(Profile, gun, id, on); if (ok) ProfileRules.Store(_store, Profile); return ok; }

        /// <summary>O que o acessório muda, primeiro o que ajuda.</summary>
        private static List<PartEffect> Effects(AttachmentDef a)
        {
            var list = new List<PartEffect>(); void Add(string key, string value, bool good) => list.Add(new PartEffect { Key = key, Value = value, Good = good });
            void Rate(string key, float k, bool more) { int p = Mathf.RoundToInt((k - 1) * 100); if (p != 0) Add(key, (p > 0 ? "+" : "−") + Mathf.Abs(p) + "%", p > 0 == more); }
            if (a.Quiet > 0) Add("heard", a.Quiet.ToString("0") + " m", true); if (a.Butt > 0) Add("butt", "+" + a.Butt.ToString("0"), true);
            Rate("damage", a.Damage, true); Rate("reach", a.Reach, true); Rate("capacity", a.Capacity, true); Rate("pierce", a.Pierce, true); Rate("speed", a.Mobility, true); Rate("recoil", a.Recoil, false); Rate("side", a.RecoilSide, false); Rate("brace", a.Brace, false);
            Rate("spread", a.Spread, false); Rate("hip", a.HipSpread, false); Rate("aimed", a.AimSpread, false); Rate("aim", a.AimTime, false); Rate("reload", a.Reload, false); Rate("flash", a.Flash, false); return list.OrderBy(e => !e.Good).ToList();
        }

        /// <summary>Soma a partida ao perfil. Só partida jogada por gente paga; robô de teste não.</summary>
        private int Earn(int outcome)
        {
            if (Player != null) return 0; int n = ProfileRules.Finish(Profile, new MatchDone { Outcome = outcome, Kills = Run.Feed.Kills, Heads = Run.Feed.Heads, Skill = Run.Setup.Skill, Seconds = Run.Sim.Time }); if (n > 0) ProfileRules.Store(_store, Profile); return n;
        }
        public PlanVm Plan(string levelId) => PlanPainter.Of(Setups.Level(levelId));

        public void ApplySettings(GameSettings s) { Settings = SettingsStore.Validate(s); SettingsStore.Store(_store, Settings); S.Graphics.Apply(Settings); S.Audio.Apply(Settings); if (Run != null) Run.Sim.Climate.Held = !Settings.DynamicWeather; }

        // ---------------------------------------------------------------- partida

        public void StartMatch(MatchSetup s)
        {
            s = s.Clone(); if (s.Weather == MatchWeather.Dynamic && !Settings.DynamicWeather) s.Weather = Setup.Levels[s.Level].Weathers[0]; _last[s.Mode] = s; _lastMode = s.Mode; Setups.Save(_store, s); LeaveGame(); var level = Setup.Levels[s.Level];
            S.Ui.ShowLoading(new LoadingVm { Level = level, Match = s, SwapAfter = s.WinRounds - 1, DefuseTime = (int)BombRules.DefuseTime, KitTime = (int)BombRules.KitTime, AutoStart = Player != null }); _loading = StartCoroutine(Load(s));
        }

        /// <summary>Quanto a tela de carregamento espera, no máximo, pelo preparo de shaders depois de a fase estar pronta.</summary>
        private const float WarmWait = 4;

        private IEnumerator Load(MatchSetup s)
        {
            S.Graphics.StartCoroutine(S.Graphics.States.Run(S.Graphics.Tier.Id)); while (!S.Common.Done) yield return null; yield return Resources.UnloadUnusedAssets();
            int seed = Seed ?? Environment.TickCount & 0x7fffffff; var level = Setups.Level(s.Level); var kits = new Dictionary<WeaponId, AttachmentId[]>(Profile.Kits); var rules = Task.Run(() => Setups.Begin(s, level, seed, kits)); _stage = Stage.Create(transform, level); var steps = _stage.Build();
            while (true) { bool more; try { more = steps.MoveNext(); } catch (Exception e) { Fail(e, s); yield break; } if (!more) break; S.Ui.LoadProgress(steps.Current * 0.7f); yield return null; }
            while (!rules.IsCompleted) yield return null; if (rules.IsFaulted) { Fail(rules.Exception, s); yield break; }
            try
            {
                Begin(level.Env, rules.Result.Climate.Now, seed); Run = MatchRun.Create(transform, S, s, _stage, rules.Result); Run.Driver = Player?.Invoke() ?? _controls; Run.Finished += End; Run.Paused = true; Run.Input.Yaw = Run.Sim.Player.Yaw;
            }
            catch (Exception e) { Fail(e, s); yield break; }
            S.Ui.LoadProgress(0.85f); yield return null; S.Fx.WarmUp(); S.Graphics.Restart(); yield return null; foreach (var _ in _stage.Reflect()) yield return null;
            foreach (float k in Run.Prepare()) { S.Ui.LoadProgress(0.85f + 0.14f * k); yield return null; }
            for (float end = Time.realtimeSinceStartup + WarmWait; S.Graphics.States.Busy && Time.realtimeSinceStartup < end;) yield return null; S.Graphics.States.Hold();
            S.Ui.LoadProgress(1); yield return null; Ready = true; _loading = null; S.Ui.LoadReady();
        }

        private void Fail(Exception e, MatchSetup s) { Debug.LogException(e); _loading = null; LeaveGame(); S.Ui.ShowMenu(); S.Ui.LoadFailed(() => StartMatch(s)); }

        /// <summary>Rumo do sol na foto do céu (sky_day.hdr), em graus. O céu gira até esse sol ficar onde está a luz da fase: sombra, clarão e sol visível têm de concordar.</summary>
        private const float SkySun = 218;
        private static float SkyTurn(LevelEnv env) { if (!env.HasSun) return 6; var to = -Map.P(env.SunDir); return Mathf.Repeat(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - SkySun, 360); }

        /// <summary>Cor de cada fase para GraphicsDirector.Mood. Pouca: laranja e azul são cores de time e têm de continuar longe uma da outra.</summary>
        private static readonly Dictionary<string, Vector4> Moods = new Dictionary<string, Vector4>
        {
            { "village", new Vector4(-9, 0, 2, 0) }, { "snowbase", new Vector4(-7, 0, 2, 0) }, { "city", new Vector4(-4, 0, 2, -2) }, { "lab", new Vector4(-4, -3, 0, 0) }, { "station", new Vector4(-2, -5, 0, 0) },
            { "port", new Vector4(6, 0, 0, 2) }, { "market", new Vector4(5, 0, 0, 2) }, { "ruins", new Vector4(6, 0, 0, -5) }, { "warehouse", new Vector4(3, -2, 0, -2) },
        };

        /// <summary>Luz, ar e som da fase.</summary>
        private void Begin(LevelEnv env, Sky now, int seed)
        {
            S.Graphics.Mood = Moods.TryGetValue(_stage.Level.Id, out var mood) ? mood : Vector4.zero; _sun.enabled = env.HasSun; if (env.HasSun) _sun.transform.rotation = Quaternion.LookRotation(Map.P(env.SunDir)); _sun.color = Map.Rgb(env.SunColor);
            S.Weather.Begin(new Air
            {
                // Intensidade da web dividida por pi, como nas lâmpadas: o URP não divide a reflexão difusa.
                Sun = _sun, SunColor = Map.Rgb(env.SunColor), SunIntensity = env.SunIntensity / Mathf.PI, Sky = Sky, SkyExposure = 1, SkyRotation = SkyTurn(env), Up = new Color(0.62f, 0.74f, 0.95f) * (0.62f * env.Shade), Side = new Color(0.72f, 0.72f, 0.7f) * (0.46f * env.Shade), Down = new Color(0.4f, 0.36f, 0.32f) * (0.3f * env.Shade),
                Fog = Map.Rgb(env.FogColor), FogNear = env.FogNear, FogFar = env.FogFar, Dust = 0.0012f,
            }, Climate ?? (WeatherKind)now, seed); S.Weather.Scripted = true;
            LightShafts.Create(_stage.transform, _stage.Level.Shafts, Map.P, Map.Rgb, env.HasSun ? _sun : null, env.SunIntensity / Mathf.PI); S.Weather.BuildShelter(_stage.Bounds, Stage.Solid); S.Fx.Clear(); S.Fx.Hearths(_stage.Level.Id == "village" ? AlpineRooms.Chimneys(_stage.Level).Select(Map.P).ToArray() : new Vector3[0]); S.Audio.StartLevel(env);
        }

        public void Resume()
        {
            if (Run == null) return; if (!Run.Started) Run.Begin(); Run.Paused = false; _controls.Clear(); Time.timeScale = Speed; S.Audio.Hold(false);
        }

        public void Restart() => StartMatch(LastMatch);

        public void LeaveGame()
        {
            if (_loading != null) { StopCoroutine(_loading); _loading = null; }
            Ready = false; Time.timeScale = 1; S.Audio.Hold(false); S.Audio.StopAll(); S.Fx.Clear(); _sun.enabled = false;
            // Fora da hierarquia já: a próxima partida monta no mesmo quadro.
            if (Run != null) { Run.Actors.Release(); Run.gameObject.SetActive(false); Destroy(Run.gameObject); Run = null; }
            if (_stage != null) { _stage.gameObject.SetActive(false); Destroy(_stage.gameObject); _stage = null; }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public bool Buy(string id) { if (Run == null) return false; var sim = Run.Sim; return sim.Bomb != null ? sim.Bomb.Purchase(id) : sim.Humans[0].Shop?.Purchase(id) ?? false; }

        // Rede local ainda não existe.
        public void HostRoom(string name) => S.Ui.Toast(Text.Get("mode.soon"));
        public void JoinRoom(string name, string address) => S.Ui.Toast(Text.Get("mode.soon"));
        public void LeaveRoom() { } public void SetRoomSide(bool rival) { } public void SetRoomMatch(MatchSetup s) { } public void StartRoom() { }

        private void End()
        {
            var sim = Run.Sim; var level = Setup.Levels[Run.Setup.Level]; var scores = Run.Feed.Scores(false); S.Audio.Hold(false);
            if (sim.Bomb != null) { int w = sim.Bomb.Rules.Winner ?? -1; var m = sim.Bomb.Tally.Marks[BombPlayRules.Human]; S.Ui.ShowEnd(new RoundsEndVm { Level = level, Scores = scores, Outcome = w < 0 ? 0 : w == 0 ? 1 : -1, Time = sim.Time, Plants = m.Plants, Defuses = m.Defuses, Heads = m.Heads, Survived = m.Survived, Coins = Earn(w < 0 ? 0 : w == 0 ? 1 : -1) }); return; }
            int win = sim.Match.Board.Winner ?? -1; var (place, people) = Run.Feed.Standing(); bool mine = sim.Match.Board.Solo ? place == 1 : win == 0; S.Ui.ShowEnd(new MatchEndVm { Level = level, Scores = scores, Outcome = win < 0 ? 0 : mine ? 1 : -1, Place = place, People = people, Accuracy = sim.Accuracy, Coins = Earn(win < 0 ? 0 : mine ? 1 : -1) });
        }

        /// <summary>Só a pessoa pausa; a tela de pausa volta por Resume.</summary>
        public void Pause()
        {
            if (Run == null || Run.Paused || Run.Over) return; Run.Paused = true; Time.timeScale = 0; S.Audio.Hold(true); var sim = Run.Sim; var vm = new PauseVm { Mode = Run.Setup.Mode, Level = Setup.Levels[Run.Setup.Level], Squad = Run.Feed.MySquad };
            if (sim.Bomb != null) { var r = sim.Bomb.Rules; vm.Round = r.Round; vm.WinRounds = r.Options.WinRounds; vm.Ours = r.Score[0]; vm.Theirs = r.Score[1]; vm.SecondsLeft = r.Left; }
            else { var b = sim.Match.Board; vm.Timed = b.Timed; vm.SecondsLeft = b.Left; if (b.Solo) (vm.Place, vm.People) = Run.Feed.Standing(); else { vm.Ours = b.Score[0]; vm.Theirs = b.Score[1]; } }
            S.Ui.ShowPause(vm);
        }

        // ---------------------------------------------------------------- quadro

        private void Update()
        {
            var ui = S.Ui; bool playing = Run != null && Run.Started && !Run.Paused && !ui.Blocking; if (playing != ui.Keys.Player.enabled) { if (playing) ui.Keys.Player.Enable(); else ui.Keys.Player.Disable(); }
            bool cursor = !playing || ui.WantsCursor || Player != null; var want = cursor ? CursorLockMode.None : CursorLockMode.Locked; if (Cursor.lockState != want) Cursor.lockState = want; if (Cursor.visible != cursor) Cursor.visible = cursor;
            // Esc fecha a loja antes de pausar.
            if (playing) { if (ui.Keys.Player.FindAction("Buy").WasPressedThisFrame()) ui.Hud.ToggleBuy(); if (ui.Keys.Player.FindAction("Pause").WasPressedThisFrame() && !_shopped) Pause(); } _shopped = ui.Hud.Buying;
        }

        private void OnApplicationFocus(bool on) { if (!on && !Application.isEditor && Player == null) Pause(); }
    }
}
