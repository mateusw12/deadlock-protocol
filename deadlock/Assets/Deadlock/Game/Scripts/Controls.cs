using Deadlock.Core;
using Deadlock.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerInput = Deadlock.Core.PlayerInput;

namespace Deadlock.Game
{
    /// <summary>Quem joga: pessoa ou robô. Preenche a entrada da simulação antes dos passos do quadro.</summary>
    public interface IDriver { void Drive(MatchRun run, PlayerInput input, float dt); }

    /// <summary>
    /// Lê o Input System e monta a PlayerInput. O giro acumula por quadro, em pixels do mouse: não depende da taxa de quadros nem do passo da simulação.
    /// Toques ficam marcados até a simulação os consumir.
    /// </summary>
    public sealed class Controls : IDriver
    {
        /// <summary>Radianos por pixel com sensibilidade 1, igual à web, e por segundo no analógico.</summary>
        private const float PerPixel = 0.0021f, PerSecond = 3.2f; public const float Limit = Mathf.PI / 2 - 0.02f;

        private readonly InputAction _move, _look, _sprint, _crouch, _crouchToggle, _jump, _fire, _aim, _reload, _inspect, _butt, _call, _interact, _quick, _visor, _primary, _secondary, _knife, _grenade, _last, _next, _previous; private bool _crouched;
        private readonly UiRoot _ui; private readonly System.Func<GameSettings> _settings;

        public Controls(UiRoot ui, System.Func<GameSettings> settings)
        {
            _ui = ui; _settings = settings; InputAction A(string n) => ui.Keys.Player.FindAction(n, true);
            _move = A("Move"); _look = A("Look"); _sprint = A("Sprint"); _crouch = A("Crouch"); _crouchToggle = A("CrouchToggle"); _jump = A("Jump"); _fire = A("Fire"); _aim = A("Aim"); _reload = A("Reload"); _inspect = A("Inspect"); _butt = A("Butt"); _call = A("Call"); _interact = A("Interact"); _quick = A("Quick"); _visor = A("Visor");
            _primary = A("Primary"); _secondary = A("Secondary"); _knife = A("Knife"); _grenade = A("Grenade"); _last = A("Last"); _next = A("NextWeapon"); _previous = A("PreviousWeapon");
        }

        public void Clear() => _crouched = false;

        public void Drive(MatchRun run, PlayerInput s, float dt)
        {
            var set = _settings(); bool shop = _ui.Hud.Buying;
            if (!shop)
            {
                var d = _look.ReadValue<Vector2>(); float k = set.Sensitivity * run.LookScale * (_look.activeControl?.device is Gamepad ? PerSecond * dt : PerPixel);
                s.Yaw -= d.x * k; s.Pitch = Mathf.Clamp(s.Pitch + d.y * k * (set.InvertY ? -1 : 1), -Limit, Limit);
            }
            var m = _move.ReadValue<Vector2>(); s.Right = m.x; s.Forward = m.y; s.Sprint = _sprint.IsPressed(); if (_crouchToggle.WasPressedThisFrame()) _crouched = !_crouched; s.Crouch = _crouched || _crouch.IsPressed(); s.Jump = _jump.IsPressed(); s.Interact = _interact.IsPressed(); s.Spray = !shop && _reload.IsPressed();
            s.Fire = !shop && _fire.IsPressed(); s.Aim = !shop && _aim.IsPressed(); if (shop) { Digits(); return; }
            if (_fire.WasPressedThisFrame()) s.FireTap = true; if (_aim.WasPressedThisFrame()) s.AimTap = true; if (_reload.WasPressedThisFrame()) s.Reload = true; if (_inspect.WasPressedThisFrame()) s.Inspect = true; if (_butt.WasPressedThisFrame()) s.Butt = true; if (_call.WasPressedThisFrame()) s.Call = true; if (_quick.WasPressedThisFrame()) s.Quick = true; if (_visor.WasPressedThisFrame()) s.Visor = true;
            if (_primary.WasPressedThisFrame()) s.Slot = SlotPick.Primary; else if (_secondary.WasPressedThisFrame()) s.Slot = SlotPick.Sidearm; else if (_knife.WasPressedThisFrame()) s.Slot = SlotPick.Melee; else if (_grenade.WasPressedThisFrame()) s.Slot = SlotPick.Grenade;
            else if (_last.WasPressedThisFrame()) s.Slot = SlotPick.Last; else if (_next.WasPressedThisFrame()) s.Slot = SlotPick.Next; else if (_previous.WasPressedThisFrame()) s.Slot = SlotPick.Prev;
        }

        private void Digits() { var k = Keyboard.current; if (k == null) return; for (int i = 0; i < 10; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) _ui.Hud.BuyDigit(i == 9 ? 0 : i + 1); }
    }
}
