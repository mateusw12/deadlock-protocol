using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Deadlock.UI
{
    /// <summary>Uma linha da aba Teclas: principal, alternativa e controle. Índice -1: não há.</summary>
    public sealed class KeyRow { public string Label; public InputAction Action; public int Main, Alt, Pad; public int At(int slot) => slot == 0 ? Main : slot == 1 ? Alt : Pad; }

    /// <summary>
    /// Ações do Input System (UI/Input/Deadlock.inputactions), nome de tecla para os avisos e troca de tecla.
    /// A integração lê o jogador por Player.FindAction("Fire") etc. e liga e desliga o mapa Player.
    /// </summary>
    public sealed class UiKeys : IDisposable
    {
        public readonly InputActionAsset Asset; public readonly InputActionMap Player, Ui;
        internal readonly InputAction TabNext, TabPrevious;
        /// <summary>Esperando a tecla nova.</summary>
        public bool Listening { get; private set; }
        /// <summary>Último aparelho usado foi o controle: os avisos mostram os botões dele.</summary>
        public bool UsingPad { get; private set; }
        /// <summary>Tecla ou aparelho mudou.</summary>
        public event Action Changed;

        public readonly List<KeyRow> Move = new List<KeyRow>(), Combat = new List<KeyRow>(), Gear = new List<KeyRow>();
        readonly Dictionary<string, string> _names = new Dictionary<string, string>();
        InputActionRebindingExtensions.RebindingOperation _op;

        public UiKeys(InputActionAsset source)
        {
            Asset = UnityEngine.Object.Instantiate(source); Player = Asset.FindActionMap("Player", true); Ui = Asset.FindActionMap("UI", true);
            TabNext = Ui.FindAction("TabNext", true); TabPrevious = Ui.FindAction("TabPrevious", true); if (UnityEngine.Application.isPlaying) Ui.Enable();
            var move = Player.FindAction("Move", true);
            foreach (var part in new[] { "up", "down", "left", "right" })
            {
                int a = -1, b = -1; for (int i = 0; i < move.bindings.Count; i++) if (move.bindings[i].isPartOfComposite && move.bindings[i].name == part) { if (a < 0) a = i; else if (b < 0) b = i; }
                Move.Add(new KeyRow { Label = "act." + (part == "up" ? "forward" : part == "down" ? "back" : part), Action = move, Main = a, Alt = b, Pad = -1 });
            }
            void Add(List<KeyRow> to, params string[] ids) { foreach (var id in ids) to.Add(new KeyRow { Label = "act." + id, Action = Player.FindAction(id, true), Main = 0, Alt = 1, Pad = 2 }); }
            Add(Move, "Sprint", "Crouch", "CrouchToggle", "Jump"); Add(Combat, "Fire", "Aim", "Reload", "Butt", "Inspect", "Interact", "Call", "Quick", "Visor");
            Add(Gear, "Primary", "Secondary", "Knife", "Grenade", "Last", "NextWeapon", "PreviousWeapon", "Buy", "Scores", "Map");
        }
        public void Dispose() { Stop(); Player.Disable(); Ui.Disable(); UnityEngine.Object.Destroy(Asset); }

        public void Load(string json) { Asset.RemoveAllBindingOverrides(); if (!string.IsNullOrEmpty(json)) try { Asset.LoadBindingOverridesFromJson(json); } catch (Exception) { Asset.RemoveAllBindingOverrides(); } Touch(); }
        /// <summary>Para GameSettings.Bindings.</summary>
        public string Save() => Asset.SaveBindingOverridesAsJson();
        void Touch() { _names.Clear(); Changed?.Invoke(); }

        internal void Watch()
        {
            var p = Gamepad.current; bool pad = UsingPad;
            if (p != null && p.wasUpdatedThisFrame && (p.leftStick.ReadValue().sqrMagnitude > 0.1f || p.rightStick.ReadValue().sqrMagnitude > 0.1f || p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.buttonNorth.isPressed || p.dpad.ReadValue().sqrMagnitude > 0.1f || p.rightTrigger.isPressed || p.leftTrigger.isPressed || p.startButton.isPressed)) pad = true;
            else if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.delta.ReadValue().sqrMagnitude > 9))) pad = false;
            if (pad != UsingPad) { UsingPad = pad; Touch(); }
        }

        // ---- nomes
        static string NameOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return null; int s = path.IndexOf('/'); string key = s >= 0 ? path.Substring(s + 1) : path;
            if (path.StartsWith("<Gamepad>"))
                switch (key) { case "buttonSouth": return "A"; case "buttonEast": return "B"; case "buttonWest": return "X"; case "buttonNorth": return "Y"; case "leftShoulder": return "LB"; case "rightShoulder": return "RB"; case "leftTrigger": return "LT"; case "rightTrigger": return "RT"; }
            if (Text.Has("key." + key)) return Text.Get("key." + key);
            // Letra do teclado de verdade (ABNT, AZERTY).
            if (InputSystem.FindControl(path) is KeyControl k && !string.IsNullOrEmpty(k.displayName)) return k.displayName;
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
        public string Name(KeyRow r, int slot) { int i = r.At(slot); return i < 0 || i >= r.Action.bindings.Count ? null : NameOf(r.Action.bindings[i].effectivePath); }
        /// <summary>Tecla da ação para um aviso, conforme o aparelho em uso: "E", "Espaço", "Y". Guardado; não aloca depois da primeira vez.</summary>
        public string Name(string action)
        {
            if (_names.TryGetValue(action, out var n)) return n;
            var a = Player.FindAction(action, true); string Get(int i) => i < a.bindings.Count ? NameOf(a.bindings[i].effectivePath) : null;
            n = (UsingPad ? Get(2) : null) ?? Get(0) ?? Get(1) ?? Text.Get("keys.none"); return _names[action] = n;
        }
        /// <summary>"WASD", ou as quatro teclas separadas.</summary>
        public string MoveName() { if (UsingPad) return Text.Get("key.leftStickPress"); string s = "", sp = " "; foreach (int i in new[] { 0, 2, 1, 3 }) { var n = Name(Move[i], 0) ?? "?"; s += (s.Length > 0 && n.Length > 1 ? sp : "") + n; } return s; }

        // ---- troca
        /// <summary>Espera a tecla nova. done(tecla, linha que a perdeu); tecla nula é cancelado, vazia é limpa.</summary>
        internal void Listen(KeyRow row, int slot, Action<string, KeyRow> done)
        {
            Stop(); int i = row.At(slot); if (i < 0) return; var a = row.Action; string before = a.bindings[i].overridePath; bool on = a.enabled; a.Disable(); Listening = true;
            _op = a.PerformInteractiveRebinding(i).WithCancelingThrough("<Keyboard>/escape").OnMatchWaitForAnother(0.08f);
            if (slot == 2) _op.WithControlsHavingToMatchPath("<Gamepad>");
            else _op.WithControlsExcluding("<Gamepad>").WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Pointer>/position").WithControlsExcluding("<Pointer>/press").WithControlsExcluding("<Keyboard>/anyKey").WithControlsExcluding("<Keyboard>/leftMeta").WithControlsExcluding("<Keyboard>/rightMeta");
            void End(string name, KeyRow from) { _op.Dispose(); _op = null; if (on) a.Enable(); Touch(); UiRoot.I.Root.schedule.Execute(() => Listening = false).StartingIn(120); done(name, from); }
            void Restore() { if (before == null) a.RemoveBindingOverride(i); else a.ApplyBindingOverride(i, before); }
            _op.OnCancel(o => End(null, null)).OnComplete(o =>
            {
                string path = a.bindings[i].effectivePath;
                if (path == "<Keyboard>/delete" || path == "<Keyboard>/backspace") { a.ApplyBindingOverride(i, ""); End("", null); return; }
                // O clique só vale para disparar; nas outras ações é desistir.
                if (path == "<Mouse>/leftButton" && a.name != "Fire") { Restore(); End(null, null); return; }
                End(NameOf(path), Take(path, row, slot));
            });
            _op.Start();
        }
        internal void Stop() { if (_op != null) _op.Cancel(); }
        /// <summary>Cada tecla tem uma função só: tira da outra ação e diz de quem saiu.</summary>
        KeyRow Take(string path, KeyRow mine, int slot)
        {
            KeyRow lost = null;
            foreach (var list in new[] { Move, Combat, Gear }) foreach (var r in list) for (int s = 0; s < 3; s++)
            { int i = r.At(s); if (i < 0 || (r == mine && s == slot) || r.Action.bindings[i].effectivePath != path) continue; r.Action.ApplyBindingOverride(i, ""); if (r != mine) lost = r; }
            return lost;
        }
        internal void Reset() { Stop(); Asset.RemoveAllBindingOverrides(); Touch(); }
    }
}
