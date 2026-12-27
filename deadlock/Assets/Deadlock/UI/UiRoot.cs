using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Direction = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace Deadlock.UI
{
    /// <summary>
    /// Toda a interface. UiRoot.Create(host) monta o documento por código; depois, a integração só chama Show*, Hud.Set e os acontecimentos.
    /// Não conhece a simulação: fala com o jogo por IUiHost.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiRoot : MonoBehaviour
    {
        public static UiRoot I { get; private set; }
        /// <summary>Sons da interface: UiRoot.Cue = cue => audio.PlayUi(cue).</summary>
        public static Action<UiCue> Cue;
        internal static void Play(UiCue c) => Cue?.Invoke(c);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clean() { I = null; Cue = null; Look.Forget(); Look.Silhouette = null; Look.ArtSource = null; }

        public IUiHost Host { get; private set; }
        public HudView Hud { get; private set; }
        public UiKeys Keys { get; private set; }
        public VisualElement Root { get; private set; }
        public PanelSettings Panel { get; private set; }
        /// <summary>Alguma tela aberta (menu, pausa...). O jogo não deve ler controles do jogador.</summary>
        public bool Blocking => _stack.Count > 0;
        /// <summary>O cursor deve aparecer: há tela aberta, a loja da partida ou a escolha de onde voltar.</summary>
        public bool WantsCursor => _stack.Count > 0 || Hud.Buying || Hud.Deploying;

        readonly List<Screen> _stack = new List<Screen>();
        VisualElement _screens, _toasts; UIDocument _doc; float _toastLeft, _opened; LoadingScreen _loading;

        public static UiRoot Create(IUiHost host)
        {
            if (I != null) { if (Application.isPlaying) Destroy(I.gameObject); else DestroyImmediate(I.gameObject); }
            var assets = Resources.Load<UiAssets>("DeadlockUi/Assets"); if (assets == null) throw new InvalidOperationException("Falta Resources/DeadlockUi/Assets.asset. Rode Deadlock > Interface > Montar recursos.");
            var go = new GameObject("Deadlock UI"); go.SetActive(false); if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;
            var ui = go.AddComponent<UiRoot>(); I = ui; ui.Host = host; ui._doc = go.AddComponent<UIDocument>(); ui.Panel = ui._doc.panelSettings = assets.Panel;
            Text.Language = host.Settings.Language; Look.Learn(host.Items); ui.Keys = new UiKeys(assets.Input); ui.Keys.Load(host.Settings.Bindings);
            go.SetActive(true); if (Application.isPlaying) DontDestroyOnLoad(go);
            ui.Build(assets); return ui;
        }

        void Build(UiAssets a)
        {
            Root = _doc.rootVisualElement; Root.Clear(); Root.pickingMode = PickingMode.Ignore; Root.style.flexGrow = 1; foreach (var s in a.Styles) Root.styleSheets.Add(s); Root.AddToClassList("deadlock");
            Hud = new HudView(this); _screens = Kit.Box("layer").Ghost(); _toasts = Kit.Box("toasts").Ghost(); Root.With(Hud.El, _screens, _toasts); Hud.Show(false); Hud.Options(Host.Settings);
            Root.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown); Root.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            Root.RegisterCallback<FocusInEvent>(e => { if (_opened > 0.1f && _stack.Count > 0) Play(UiCue.Hover); });
        }
        void OnDestroy() { Keys?.Dispose(); if (I == this) I = null; }

        // ---- laço
        void Update() => Tick(Time.unscaledDeltaTime);
        internal void Tick(float dt)
        {
            _opened += dt; Hud.Tick(dt);
            if (_stack.Count > 0) { var top = _stack[_stack.Count - 1]; top.Tick(dt); if (Application.isPlaying && !Keys.Listening) { if (Keys.TabNext.WasPressedThisFrame()) top.Tab(1); else if (Keys.TabPrevious.WasPressedThisFrame()) top.Tab(-1); } }
            if (_toastLeft > 0 && (_toastLeft -= dt) <= 0) _toasts.Clear();
        }

        void OnMove(NavigationMoveEvent e)
        {
            e.StopPropagation(); Root.focusController?.IgnoreEvent(e); if (_stack.Count == 0) { Hud.BuyMove(e.direction); Hud.DeployMove(e.direction); return; }
            if (Keys.Listening) return;
            var top = _stack[_stack.Count - 1]; if (Root.focusController?.focusedElement is INavTarget t && t.Nav(e.direction)) return;
            switch (e.direction)
            {
                case Direction.Next: Focusing.Step(top.El, false); break; case Direction.Previous: Focusing.Step(top.El, true); break;
                case Direction.Left: Focusing.Move(top.El, -1, 0); break; case Direction.Right: Focusing.Move(top.El, 1, 0); break;
                case Direction.Up: Focusing.Move(top.El, 0, -1); break; case Direction.Down: Focusing.Move(top.El, 0, 1); break;
            }
        }
        void OnCancel(NavigationCancelEvent e)
        {
            e.StopPropagation(); Root.focusController?.IgnoreEvent(e); if (Keys.Listening || _opened < 0.15f) return;
            if (_stack.Count == 0) { if (Hud.Buying) Hud.CloseBuy(); return; }
            if (_stack[_stack.Count - 1].Back()) Play(UiCue.Back);
        }

        /// <summary>Devolve o foco à tela de cima, se ele não pegou antes do primeiro layout.</summary>
        internal void Refocus() { if (_stack.Count == 0) return; var s = _stack[_stack.Count - 1]; if (!(Root.focusController?.focusedElement is VisualElement f && s.El.Contains(f))) Focusing.First(s.El, s.First); }

        // ---- pilha
        internal void Open(Screen s) { while (_stack.Count > 0) Drop(); Push(s); }
        internal void Push(Screen s)
        {
            if (_stack.Count > 0) { var b = _stack[_stack.Count - 1].El; b.SetEnabled(false); b.AddToClassList("under"); if (!s.Overlay) b.Show(false); }
            _stack.Add(s); s.El.AddToClassList("screen"); _screens.Add(s.El); _opened = 0; Hud.Covered(!s.Overlay || _stack.Count > 1); Focusing.First(s.El, s.First);
            // Antes do primeiro cálculo de layout o foco pode não pegar.
            s.El.schedule.Execute(() => { if (_stack.Count > 0 && _stack[_stack.Count - 1] == s && !(Root.focusController?.focusedElement is VisualElement f && s.El.Contains(f))) Focusing.First(s.El, s.First); }).StartingIn(30);
        }
        internal void Pop()
        {
            Drop(); if (_stack.Count == 0) { Hud.Covered(false); return; }
            var t = _stack[_stack.Count - 1]; t.El.SetEnabled(true); t.El.RemoveFromClassList("under"); t.El.Show(true); _opened = 0; t.Return(); Focusing.First(t.El, t.First); Hud.Covered(!t.Overlay && !_stack.Exists(x => x.Overlay));
        }
        void Drop() { var s = _stack[_stack.Count - 1]; _stack.RemoveAt(_stack.Count - 1); s.Leave(); s.El.RemoveFromHierarchy(); if (s == _loading) _loading = null; }

        // ---- telas que o jogo abre
        /// <summary>Fecha tudo e mostra só o HUD.</summary>
        public void ShowGame() { while (_stack.Count > 0) Drop(); Hud.Covered(false); Hud.Show(true); Root.focusController?.focusedElement?.Blur(); }
        /// <summary>Abertura. Com `loading`, só libera a entrada depois de BootReady; até lá, BootProgress.</summary>
        public void ShowSplash(bool loading = false) { _splash = new SplashScreen(loading); Open(_splash); }
        public void BootProgress(float k, string what) => _splash?.Progress(k, what);
        public void BootReady() { _splash?.Ready(); _splash = null; }
        SplashScreen _splash;
        public void ShowMenu() { Hud.Show(false); Open(new MenuScreen()); }
        /// <summary>Montar a partida. Sem modo, abre o da última jogada.</summary>
        public void ShowSetup(PlayMode? mode = null) { Hud.Show(false); Open(new SetupScreen((mode.HasValue ? Host.LastOf(mode.Value) : Host.LastMatch).Clone(), false)); }
        /// <summary>Carregamento. Depois: LoadProgress e, no fim, LoadReady; a pessoa começa e vem Host.Resume.</summary>
        public void ShowLoading(LoadingVm vm) { Hud.Show(false); Hud.Reset(); var s = new LoadingScreen(vm); Open(s); _loading = s; }
        public void LoadProgress(float k, string what = null) => _loading?.Progress(k, what);
        public void LoadReady() => _loading?.Ready();
        public void ShowPause(PauseVm vm) => Open(new PauseScreen(vm));
        public void ShowEnd(MatchEndVm vm) { Hud.Show(false); Open(new MatchEndScreen(vm)); }
        public void ShowEnd(RoundsEndVm vm) { Hud.Show(false); Open(new RoundsEndScreen(vm)); }
        public void ShowRoom(RoomVm vm) { Hud.Show(false); Open(new RoomScreen(vm)); }
        public void RoomLost() { Hud.Show(false); Open(new LanScreen()); Problem(Text.Get("lan.lost"), Text.Get("lan.lost.text"), null, null); }
        public void LoadFailed(Action retry) => Problem(Text.Get("problem.level"), Text.Get("problem.level.text"), Text.Get("problem.retry"), retry);
        internal void OpenLan() => Open(new LanScreen());
        internal void OpenSettings(string tab = null) => Push(new SettingsScreen(tab));
        internal void OpenOutfits() => Push(new OutfitsScreen());
        internal void OpenArsenal() => Push(new ArsenalScreen());
        internal void OpenCredits() => Push(new CreditsScreen());

        public void Problem(string title, string text, string yes, Action retry) => Push(new DialogScreen(title, text, yes, retry, false));
        public void Confirm(string title, string text, string yes, Action run) => Push(new DialogScreen(title, text, yes, run, true));
        public void Toast(string text, bool bad = false) { _toasts.Clear(); _toasts.Add(Kit.Box("toast" + (bad ? " bad" : ""), Kit.Txt(text)).Ghost()); _toastLeft = 2.6f; }

        /// <summary>Grava uma mudança de configuração, aplica e atualiza a própria interface.</summary>
        internal void Change(Action<GameSettings> edit)
        {
            var s = Host.Settings.Clone(); edit(s); bool lang = s.Language != Text.Language; Host.ApplySettings(s); Hud.Options(s);
            if (lang) { Text.Language = s.Language; Num.Clear(); Hud.Relabel(); }
        }
    }
}
