using System;

namespace Deadlock.Core
{
    public enum ReloadTick { None, End, Next }
    public enum TriggerResult { None, Fire, Dry, Spin }

    /// <summary>Estado de uma arma na mão do jogador. Lógica pura, sem render nem áudio.</summary>
    public sealed class WeaponState
    {
        /// <summary>Pausa para bombear depois do último cartucho da recarga.</summary>
        private const float Rack = 0.5f;
        /// <summary>Por quanto tempo vale um clique dado antes de a arma poder atirar.</summary>
        private const float Queue = 0.1f;

        public readonly WeaponDef Def;
        public int Ammo, Reserve;
        public readonly int MaxReserve, Capacity;
        public readonly float ReloadTime;
        public float Cooldown;
        /// <summary>Tempo restante da recarga; 0 = não está recarregando.</summary>
        public float Reloading;
        /// <summary>Dispersão acumulada, em graus, somada à base.</summary>
        public float Bloom;
        /// <summary>0–1: giro dos canos (só armas com SpinUp).</summary>
        public float Spin;
        /// <summary>Ritmo da coronhada; nulo nas facas.</summary>
        public readonly MeleeState Butt;
        public bool Butting => Butt != null && Butt.Busy;
        private readonly PlayerStats _stats;
        private bool _spinning, _triggerHeld;
        /// <summary>Tempo de vida do clique ainda não atendido; 0 = nenhum.</summary>
        private float _queued;

        public WeaponState(WeaponDef def, PlayerStats stats)
        {
            Def = def; _stats = stats;
            Capacity = def.Capacity;
            MaxReserve = (int)MathF.Floor(def.Reserve * stats.ReserveMul + 0.5f);
            ReloadTime = def.ReloadTime * stats.ReloadMul;
            Ammo = def.Capacity;
            Reserve = MaxReserve;
            var butt = MeleeRules.Butt(def); if (butt != null) Butt = new MeleeState(new MeleeDef { Slash = butt, Stab = butt });
        }

        public float Spread => Math.Min(Def.SpreadMax, Def.Spread + Bloom);

        /// <summary>Avança o tempo. Avisa o instante em que a recarga termina ou passa ao próximo cartucho.</summary>
        public ReloadTick Update(float dt)
        {
            // O resto do passo passa para o próximo disparo: a cadência real é a da ficha, sem arredondar para 1/60 s.
            Cooldown = Cooldown > 0 ? Cooldown - dt : 0;
            _queued = Math.Max(0, _queued - dt);
            if (Def.SpinUp > 0) Spin = Mathx.Clamp01(Spin + (_spinning && Reloading <= 0 && Ammo > 0 ? dt / Def.SpinUp : -dt));
            Bloom = Math.Max(0, Bloom - Def.SpreadRecovery * dt * (0.25f + Bloom * 0.35f));
            if (Reloading <= 0) return ReloadTick.None;
            Reloading -= dt;
            if (Reloading > 0) return ReloadTick.None;
            Reloading = 0;
            int take = Math.Min(Math.Min(Def.PerShell ? 1 : Capacity, Capacity - Ammo), Reserve);
            Ammo += take;
            Reserve -= take;
            // O próximo cartucho não é recarga nova: o clique que a interrompe continua valendo.
            float queued = _queued;
            if (Def.PerShell && StartReload()) { _queued = queued; return ReloadTick.Next; }
            if (Def.PerShell) Cooldown = Rack;
            return ReloadTick.End;
        }

        public bool StartReload()
        {
            if (Reloading > 0 || Ammo >= Capacity || Reserve <= 0) return false;
            Reloading = ReloadTime;
            Forget();
            return true;
        }

        public void CancelReload() { Reloading = 0; }
        /// <summary>Interrompe recarga e giro.</summary>
        public void Still() { CancelReload(); Forget(); Spin = 0; _spinning = false; }
        /// <summary>Guardar a arma: interrompe também a coronhada.</summary>
        public void Holster() { Still(); Butt?.Cancel(); }

        /// <summary>Aperto novo do gatilho, mesmo que o botão já tenha sido solto: sem isto, o clique entre dois passos some.</summary>
        public void Press() { _queued = Queue; _triggerHeld = false; }
        /// <summary>Descarta o clique guardado.</summary>
        public void Forget() { _queued = 0; }

        /// <summary>held é o estado atual do gatilho; o clique guardado sai na primeira vez em que a arma puder atirar.</summary>
        public TriggerResult Trigger(bool held)
        {
            if (held && !_triggerHeld) _queued = Queue;
            _triggerHeld = held;
            bool fresh = _queued > 0;
            _spinning = held || fresh;
            if (fresh && Def.PerShell && Ammo > 0) CancelReload();
            if (Cooldown > 0 || Reloading > 0) return TriggerResult.None;
            if (!fresh && !(held && Def.Automatic)) return TriggerResult.None;
            Forget();
            if (Ammo <= 0) return fresh ? TriggerResult.Dry : TriggerResult.None;
            if (Def.SpinUp > 0 && Spin < 1) return fresh ? TriggerResult.Spin : TriggerResult.None;
            Ammo--;
            Cooldown += 60f / Def.FireRate;
            Bloom = Math.Min(Def.SpreadMax, Bloom + Def.SpreadPerShot * _stats.RecoilMul);
            return TriggerResult.Fire;
        }

        public bool AddReserve(float fraction)
        {
            if (Reserve >= MaxReserve) return false;
            // Volta a fração ao decimal da web antes de arredondar para cima: 0,08 em float viraria 9 em 100.
            Reserve = Math.Min(MaxReserve, Reserve + (int)Math.Ceiling(MaxReserve * Math.Round((double)fraction, 6)));
            return true;
        }
    }
}
