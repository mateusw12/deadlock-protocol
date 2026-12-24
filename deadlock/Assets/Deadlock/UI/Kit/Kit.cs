using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Direction = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace Deadlock.UI
{
    /// <summary>Controle que usa as setas para si (faixa, escolha em fileira).</summary>
    interface INavTarget { bool Nav(Direction d); }

    /// <summary>Peças que as telas montam. Estilo todo em USS.</summary>
    static class Kit
    {
        public static T With<T>(this T p, params VisualElement[] kids) where T : VisualElement { foreach (var k in kids) if (k != null) p.Add(k); return p; }
        public static T Cls<T>(this T e, string cls) where T : VisualElement { if (cls != null) foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c); return e; }
        public static T Ghost<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static VisualElement Box(string cls, params VisualElement[] kids) => new VisualElement().Cls(cls).With(kids);
        public static Label Txt(string text, string cls = null) => new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false }.Cls(cls);
        public static void Show(this VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }
        /// <summary>Título, item de menu e nome de mapa vão em maiúsculas; o USS não faz isso.</summary>
        public static string Caps(string s) => s == null ? null : s.ToUpper(System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        /// <summary>Só troca o texto se mudou (comparação por referência: Num devolve sempre a mesma).</summary>
        public static void Set(this Label l, string s) { if (!ReferenceEquals(l.text, s) && l.text != s) l.text = s; }

        public static Button Press(Action run, string cls, params VisualElement[] kids)
        {
            var b = new Button { text = "", focusable = true }; b.ClearClassList(); b.Cls("press " + cls).With(kids);
            foreach (var k in kids) if (k != null) k.pickingMode = PickingMode.Ignore;
            b.clicked += () => { UiRoot.Play(UiCue.Click); run?.Invoke(); };
            b.RegisterCallback<PointerEnterEvent>(e => { if (b.enabledInHierarchy) UiRoot.Play(UiCue.Hover); });
            return b;
        }
        public static Button Btn(string text, Action run, string cls = null, string sub = null, string icon = null) =>
            Press(run, "btn " + cls, icon == null ? null : new Icon(icon), Box("btn-words", Txt(text, "btn-text"), sub == null ? null : Txt(sub, "btn-sub")).Ghost());
        public static Button Back(Action run) { var b = Btn(Text.Get("ui.back"), run, "quiet back", null, "left"); return b; }

        public static VisualElement Picture(Texture t, string cls) { var e = Box("photo " + cls).Ghost(); SetPicture(e, t); return e; }
        public static void SetPicture(VisualElement e, Texture t) => e.style.backgroundImage = t switch { Texture2D a => new StyleBackground(Background.FromTexture2D(a)), RenderTexture r => new StyleBackground(Background.FromRenderTexture(r)), _ => new StyleBackground(StyleKeyword.None) };
        /// <summary>Foto de fundo de tela, escurecida para o conteúdo por cima. thin: menos escuro, para telas de pouco texto.</summary>
        public static VisualElement Wall(Texture t, bool thin = false) => Box("wall" + (thin ? " thin" : ""), Picture(t, "wall-photo"), Box("wall-shade"), new Veil("wall-left", false, 0.8f, 0.4f), new Veil("wall-bottom", true, 0.9f, 0.5f)).Ghost();
        /// <summary>Barra do alto das telas: voltar, título e, depois, o que a tela tiver (abas).</summary>
        public static VisualElement Top(string title, Action back, params VisualElement[] more) => Box("setup-top", Back(back), Txt(Caps(title), "setup-title")).With(more);
        /// <summary>Item da lista de menu; vira placa clara ao receber foco.</summary>
        public static Button Item(string text, Action run) => Press(run, "item", Txt(Caps(text), "item-name"));
        /// <summary>Marca do jogo.</summary>
        public static VisualElement Wordmark()
        {
            // Letra a letra: o espaçamento da fonte aplica o kerning por cima e sai desigual.
            var second = Box("wordmark-line"); foreach (char c in "PROTOCOL") second.Add(Txt(c.ToString(), "wordmark-b")); second.Add(Box("wordmark-bar"));
            return Box("wordmark", Txt("DEADLOCK", "wordmark-a"), second).Ghost();
        }

        /// <summary>Placa do cenário: nome e lugar.</summary>
        public static VisualElement Sign(LevelVm l, string cls = null) => Box("sign " + cls, Txt(Text.LevelName(l), "sign-name"), Txt(Text.LevelPlace(l), "sign-place")).Ghost();
        public static VisualElement Money(int n, string cls = null) => Box("money " + cls, new Icon("money"), Txt(Num.Fmt(n), "money-n")).Ghost();
        public static VisualElement KeyCap(string key, string what) => Box("keyhint", Txt(key, "keycap"), what == null ? null : Txt(what, "keyhint-text")).Ghost();
        public static VisualElement Row(string label, string note, VisualElement control) => Box("opt", Box("opt-words", Txt(label, "opt-name"), note == null ? null : Txt(note, "opt-note")).Ghost(), control);
        public static VisualElement Header(string title, Action back, params VisualElement[] right) => Box("head", Back(back), Txt(title, "h1"), Box("grow").Ghost()).With(right);
        public static VisualElement Fact(string name, string value, string tag = null) => Box("fact", Txt(name, "fact-name"), Box("fact-side", tag == null ? null : Txt(tag, "tag"), Txt(value, "fact-value"))).Ghost();
        public static ScrollView Scroll(string cls) { var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, focusable = false }; s.verticalScroller.focusable = false; s.verticalScroller.slider.focusable = false; s.verticalScroller.lowButton.Show(false); s.verticalScroller.highButton.Show(false); s.mouseWheelScrollSize = 60; return s.Cls(cls); }
    }

    /// <summary>Véu em degradê (o USS não tem): opaco na borda de origem, transparente na outra. up: sobe da base; flip: parte da borda contrária.</summary>
    sealed class Veil : VisualElement
    {
        public Veil(string cls, bool up, float full = 0.94f, float half = 0.8f, bool flip = false)
        {
            this.Cls(cls).Ghost(); generateVisualContent += c =>
            {
                var r = contentRect; if (r.width < 1 || r.height < 1) return; var m = c.Allocate(6, 12);
                var solid = Look.Alpha(Look.Night, full); var mid = Look.Alpha(Look.Night, half); var clear = Look.Alpha(Look.Night, 0);
                // Três faixas de vértices: cheia, meio e apagada.
                for (int i = 0; i < 3; i++)
                {
                    float k = i * 0.5f; Color32 t = i == 1 ? mid : (i == 0) != flip ? solid : clear;
                    var a = up ? new Vector2(r.xMin, r.yMax - r.height * k) : new Vector2(r.xMin + r.width * k, r.yMin);
                    var b = up ? new Vector2(r.xMax, r.yMax - r.height * k) : new Vector2(r.xMin + r.width * k, r.yMax);
                    m.SetNextVertex(new Vertex { position = new Vector3(a.x, a.y, Vertex.nearZ), tint = t }); m.SetNextVertex(new Vertex { position = new Vector3(b.x, b.y, Vertex.nearZ), tint = t });
                }
                for (int q = 0; q < 2; q++)
                {
                    ushort v = (ushort)(q * 2); ushort[] order = { 0, 2, 1, 1, 2, 3 };
                    foreach (var o in order) m.SetNextIndex((ushort)(v + o));
                }
            };
        }
    }

    /// <summary>Escuro sem borda visível atrás de texto: cheio em (cx, cy), de 0 a 1 na própria caixa, e nada nas bordas opostas.</summary>
    sealed class Shade : VisualElement
    {
        const int N = 12;
        public Shade(string cls, float cx, float cy, float full)
        {
            this.Cls("shade " + cls).Ghost(); generateVisualContent += c =>
            {
                var r = contentRect; if (r.width < 1 || r.height < 1) return; var m = c.Allocate((N + 1) * (N + 1), N * N * 6);
                static float Fall(float at, float from) { float reach = Mathf.Max(from, 1 - from), k = Mathf.Clamp01(1 - Mathf.Abs(at - from) / reach); return k * k * (3 - 2 * k); }
                for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++) { float u = (float)x / N, v = (float)y / N; m.SetNextVertex(new Vertex { position = new Vector3(r.xMin + r.width * u, r.yMin + r.height * v, Vertex.nearZ), tint = Look.Alpha(Look.Night, full * Fall(u, cx) * Fall(v, cy)) }); }
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int a = y * (N + 1) + x, b = a + N + 1; foreach (int i in new[] { a, a + 1, b, b, a + 1, b + 1 }) m.SetNextIndex((ushort)i); }
            };
        }
    }

    /// <summary>Vinheta de cor: transparente no centro, cheia só nos cantos, sem linha visível.</summary>
    sealed class Vignette : VisualElement
    {
        const int NX = 20, NY = 12;
        public Vignette(string cls, Color color)
        {
            this.Cls("vignette " + cls).Ghost(); generateVisualContent += c =>
            {
                var r = contentRect; if (r.width < 1 || r.height < 1) return; var m = c.Allocate((NX + 1) * (NY + 1), NX * NY * 6);
                for (int y = 0; y <= NY; y++) for (int x = 0; x <= NX; x++)
                {
                    float u = Mathf.Abs(2f * x / NX - 1), v = Mathf.Abs(2f * y / NY - 1), k = Mathf.Clamp01((Mathf.Sqrt(u * u + v * v) - 0.72f) / 0.72f);
                    m.SetNextVertex(new Vertex { position = new Vector3(r.xMin + r.width * x / NX, r.yMin + r.height * y / NY, Vertex.nearZ), tint = Look.Alpha(color, color.a * k * k * (3 - 2 * k)) });
                }
                for (int y = 0; y < NY; y++) for (int x = 0; x < NX; x++) { int a = y * (NX + 1) + x, b = a + NX + 1; m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)(a + 1)); m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)(a + 1)); m.SetNextIndex((ushort)(b + 1)); }
            };
        }
    }

    /// <summary>Teclas da tela no rodapé, conforme o aparelho em uso.</summary>
    sealed class Hints : VisualElement
    {
        readonly (string key, string pad, string text)[] _rows;
        public Hints(params (string key, string pad, string text)[] rows)
        {
            _rows = rows; this.Cls("hints").Ghost();
            RegisterCallback<AttachToPanelEvent>(e => { UiRoot.I.Keys.Changed += Fill; Fill(); }); RegisterCallback<DetachFromPanelEvent>(e => { if (UiRoot.I != null && UiRoot.I.Keys != null) UiRoot.I.Keys.Changed -= Fill; });
        }
        void Fill() { Clear(); bool pad = UiRoot.I.Keys.UsingPad; foreach (var r in _rows) Add(Kit.KeyCap(pad ? r.pad : r.key, Text.Get(r.text))); }
    }

    /// <summary>Escolha única em fileira. Uma parada de foco só; as setas laterais trocam.</summary>
    sealed class Segment : VisualElement, INavTarget
    {
        readonly List<VisualElement> _cells = new List<VisualElement>(); readonly Action<int> _pick; int _at;
        /// <summary>Na ponta, a seta segue para o controle vizinho em vez de parar.</summary>
        public bool Leaves;
        public Segment(IReadOnlyList<string> options, int at, Action<int> pick, string cls = null, IReadOnlyList<string> icons = null)
        {
            _pick = pick; focusable = true; this.Cls("seg " + cls);
            for (int i = 0; i < options.Count; i++)
            {
                int k = i; var c = Kit.Box("seg-cell", icons == null ? null : new Icon(icons[i]) { Weight = 1.6f }, Kit.Txt(options[i], "seg-text")); c.RegisterCallback<ClickEvent>(e => Pick(k)); _cells.Add(c); Add(c);
            }
            Paint(at);
        }
        void Paint(int i) { _at = i; for (int k = 0; k < _cells.Count; k++) _cells[k].EnableInClassList("on", k == i); }
        public int At { get => _at; set => Paint(value); }
        /// <summary>Casa desligada não pode ser escolhida (combinação que as regras recusam).</summary>
        public void Allow(int i, bool on) { if (i >= 0 && i < _cells.Count) _cells[i].EnableInClassList("off", !on); }
        bool Off(int i) => _cells[i].ClassListContains("off");
        void Pick(int i) { if (i < 0 || i >= _cells.Count || i == _at) return; if (Off(i)) { UiRoot.Play(UiCue.Deny); return; } Paint(i); UiRoot.Play(UiCue.Tick); _pick(i); }
        public bool Nav(Direction d) { int step = d == Direction.Left ? -1 : d == Direction.Right ? 1 : 0; if (step == 0) return false; for (int i = _at + step; i >= 0 && i < _cells.Count; i += step) if (!Off(i)) { Pick(i); return true; } return !Leaves; }
    }

    /// <summary>Lista longa em pouco espaço: anterior, valor, próximo.</summary>
    sealed class Stepper : VisualElement, INavTarget
    {
        readonly IReadOnlyList<string> _options; readonly Action<int> _pick; readonly Label _text; readonly VisualElement _l, _r; int _at;
        public Stepper(IReadOnlyList<string> options, int at, Action<int> pick)
        {
            _options = options; _pick = pick; focusable = true; this.Cls("stepper"); _text = Kit.Txt("", "stepper-text");
            _l = Kit.Box("stepper-btn", new Icon("left")); _r = Kit.Box("stepper-btn", new Icon("right")); _l.RegisterCallback<ClickEvent>(e => Go(-1)); _r.RegisterCallback<ClickEvent>(e => Go(1));
            this.With(_l, _text, _r); _at = Mathf.Clamp(at, 0, options.Count - 1); Paint();
        }
        void Paint() { _text.text = _options[_at]; _l.EnableInClassList("off", _at == 0); _r.EnableInClassList("off", _at == _options.Count - 1); }
        void Go(int d) { int n = Mathf.Clamp(_at + d, 0, _options.Count - 1); if (n == _at) return; _at = n; Paint(); UiRoot.Play(UiCue.Tick); _pick(n); }
        public bool Nav(Direction d) { if (d == Direction.Left) { Go(-1); return true; } if (d == Direction.Right) { Go(1); return true; } return false; }
    }

    /// <summary>Liga e desliga.</summary>
    sealed class Switch : VisualElement
    {
        readonly Label _word; bool _on; readonly Action<bool> _pick;
        public Switch(bool on, Action<bool> pick)
        {
            _pick = pick; focusable = true; this.Cls("switch").With(_word = Kit.Txt("", "switch-word"), Kit.Box("switch-track", Kit.Box("switch-lamp").Ghost()).Ghost());
            RegisterCallback<ClickEvent>(e => Flip()); RegisterCallback<NavigationSubmitEvent>(e => { Flip(); e.StopPropagation(); }); Paint(on);
        }
        void Paint(bool on) { _on = on; _word.text = Text.Get(on ? "ui.on" : "ui.off"); EnableInClassList("on", on); }
        void Flip() { Paint(!_on); UiRoot.Play(UiCue.Tick); _pick(_on); }
    }

    /// <summary>Faixa de valor sobre o trilho de lâmpadas. pick recebe o valor e se a mudança terminou.</summary>
    sealed class Range : VisualElement, INavTarget
    {
        readonly float _min, _max, _step; readonly Func<float, string> _show; readonly Action<float, bool> _pick; readonly Rail _rail; readonly Label _out; readonly VisualElement _hit; float _v; bool _drag;
        public Range(float min, float max, float step, float value, Func<float, string> show, Action<float, bool> pick)
        {
            _min = min; _max = max; _step = step; _show = show; _pick = pick; focusable = true; this.Cls("range");
            _rail = new Rail("range-rail") { Smooth = true }; _hit = Kit.Box("range-hit", _rail); _out = Kit.Txt("", "range-out"); this.With(_hit, _out); Paint(value);
            _hit.RegisterCallback<PointerDownEvent>(e => { _drag = true; _hit.CapturePointer(e.pointerId); At(e.localPosition.x); Focus(); });
            _hit.RegisterCallback<PointerMoveEvent>(e => { if (_drag) At(e.localPosition.x); });
            _hit.RegisterCallback<PointerUpEvent>(e => { if (!_drag) return; _drag = false; _hit.ReleasePointer(e.pointerId); _pick(_v, true); });
            _hit.RegisterCallback<PointerCaptureOutEvent>(e => _drag = false);
        }
        void Paint(float v) { _v = v; _rail.Value = (v - _min) / (_max - _min); _out.text = _show(v); }
        void At(float x) { float k = Mathf.Clamp01((x - _hit.resolvedStyle.paddingLeft) / Mathf.Max(1, _hit.contentRect.width)); Set(_min + k * (_max - _min), false); }
        void Set(float v, bool done) { v = Mathf.Clamp(Mathf.Round(v / _step) * _step, _min, _max); if (Mathf.Approximately(v, _v)) return; Paint(v); if (done) UiRoot.Play(UiCue.Tick); _pick(v, done); }
        public bool Nav(Direction d) { float s = Mathf.Max(_step, (_max - _min) / 40); s = Mathf.Round(s / _step) * _step; if (d == Direction.Left) { Set(_v - s, true); return true; } if (d == Direction.Right) { Set(_v + s, true); return true; } return false; }
    }

    /// <summary>Setas e direcional movem o foco para o vizinho mais próximo naquela direção (src/ui/nav.ts).</summary>
    static class Focusing
    {
        static readonly List<VisualElement> All = new List<VisualElement>();
        static void Gather(VisualElement e) { if (e.resolvedStyle.display == DisplayStyle.None || !e.enabledSelf || e.resolvedStyle.visibility == Visibility.Hidden) return; if (e.focusable && !(e is ScrollView)) All.Add(e); if (e is TextField) return; for (int i = 0; i < e.childCount; i++) Gather(e[i]); }
        static List<VisualElement> Of(VisualElement root) { All.Clear(); Gather(root); return All; }
        static VisualElement Current(VisualElement root) { var f = root.panel?.focusController.focusedElement as VisualElement; while (f != null && !All.Contains(f)) f = f.parent; return f; }

        public static bool Move(VisualElement root, int dx, int dy)
        {
            Of(root); var cur = Current(root); if (cur == null) { if (All.Count > 0) All[0].Focus(); return All.Count > 0; }
            Rect a = cur.worldBound; VisualElement best = null; float score = float.MaxValue;
            foreach (var e in All)
            {
                if (e == cur) continue; Rect b = e.worldBound;
                float gap = dx != 0 ? (dx > 0 ? b.xMin - a.xMax : a.xMin - b.xMax) : dy > 0 ? b.yMin - a.yMax : a.yMin - b.yMax; if (gap < -4) continue;
                float off = dx != 0 ? Mathf.Max(0, b.yMin - a.yMax, a.yMin - b.yMax) : Mathf.Max(0, b.xMin - a.xMax, a.xMin - b.xMax), mid = dx != 0 ? Mathf.Abs(b.center.y - a.center.y) : Mathf.Abs(b.center.x - a.center.x), s = Mathf.Max(0, gap) + off * 3 + mid * 0.2f;
                if (s < score) { score = s; best = e; }
            }
            if (best == null) return false;
            // Voltar à fileira de abas cai na aba aberta: focar outra trocaria de página.
            if (best.ClassListContains("side-tab") && !cur.ClassListContains("side-tab")) best = All.Find(e => e.ClassListContains("side-tab") && e.ClassListContains("on")) ?? best;
            Go(best); return true;
        }
        public static void Step(VisualElement root, bool back) { Of(root); if (All.Count == 0) return; int i = All.IndexOf(Current(root)); Go(All[(i + (back ? -1 : 1) + All.Count) % All.Count]); }
        public static void First(VisualElement root, VisualElement wanted) { if (wanted != null && wanted.enabledSelf) { Go(wanted); return; } Of(root); if (All.Count > 0) Go(All[0]); }
        static void Go(VisualElement e) { e.Focus(); var s = e.GetFirstAncestorOfType<ScrollView>(); if (s != null) s.ScrollTo(e); }
    }
}
