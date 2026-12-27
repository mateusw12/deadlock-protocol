using System;

namespace Deadlock.Core
{
    /// <summary>Golpe em andamento. Side é o lado de onde o corte parte: 1 = direita, -1 = esquerda.</summary>
    public sealed class Swing
    {
        public readonly MeleeKind Kind; public readonly int Side; public readonly float Damage;
        public Swing(MeleeKind kind, int side, float damage) { Kind = kind; Side = side; Damage = damage; }
    }

    /// <summary>Start é o começo do movimento; Land vale em cada passo com a lâmina no alvo, até Spend. Nulos quando não há.</summary>
    public readonly struct MeleeTick { public readonly Swing Start, Land; public MeleeTick(Swing start, Swing land) { Start = start; Land = land; } }

    /// <summary>Ritmo dos golpes de faca. Lógica pura, sem física nem render.</summary>
    public sealed class MeleeState
    {
        /// <summary>Pausa depois da cadência que devolve a força do primeiro golpe.</summary>
        private const float Rest = 0.35f;
        /// <summary>Segundos em que a lâmina segue cortando depois de chegar; é o arco da animação.</summary>
        private const float Edge = 0.08f;
        /// <summary>Por quanto tempo vale um clique dado antes de a faca estar pronta.</summary>
        private const float QueueTime = 0.3f;

        public readonly MeleeDef Def;
        public float Cooldown;
        private float _idle = 9;
        private int _side = -1;
        private Swing _pending;
        private float _landsIn;
        private MeleeKind? _queued;
        private float _queuedFor;
        private bool _heldSlash, _heldStab;

        public MeleeState(MeleeDef def) { Def = def; }

        public bool Busy => Cooldown > 0;
        public MeleeAttack Attack(MeleeKind kind) => Def[kind];

        /// <summary>Avança um passo. Sem ready, o clique só fica guardado.</summary>
        public MeleeTick Update(float dt, bool slash, bool stab, bool ready = true)
        {
            Swing start = null, land = null;
            if (Cooldown > 0) Cooldown -= dt; else { Cooldown = 0; _idle += dt; }
            _queuedFor -= dt;
            // Só o aperto fica guardado: segurar já repete sozinho.
            if (slash && !_heldSlash) Queue(MeleeKind.Slash); else if (stab && !_heldStab) Queue(MeleeKind.Stab);
            _heldSlash = slash; _heldStab = stab;
            MeleeKind? kind = slash ? MeleeKind.Slash : stab ? MeleeKind.Stab : _queuedFor > 0 ? _queued : null;
            if (ready && Cooldown <= 0 && kind.HasValue)
            {
                var k = kind.Value;
                var a = Def[k];
                _queued = null;
                _side = k == MeleeKind.Slash && _idle < Rest ? -_side : 1;
                start = _pending = new Swing(k, _side, _idle < Rest ? a.Chained : a.Damage);
                Cooldown += a.Interval;
                _landsIn = a.Windup;
                _idle = 0;
            }
            if (_pending != null)
            {
                _landsIn -= dt;
                if (_landsIn <= 0) land = _pending;
                if (_landsIn <= -Edge) _pending = null;
            }
            return new MeleeTick(start, land);
        }

        private void Queue(MeleeKind kind) { _queued = kind; _queuedFor = QueueTime; }
        /// <summary>A lâmina encontrou algo: este golpe não fere mais ninguém.</summary>
        public void Spend() { _pending = null; }
        /// <summary>Guardar a faca desfaz o golpe em andamento e o que estava guardado.</summary>
        public void Cancel() { _pending = null; _queued = null; _heldSlash = _heldStab = false; Cooldown = 0; _idle = 9; }
    }

    public static class MeleeRules
    {
        private static MeleeAttack Blow(float damage, float interval, float windup) => new MeleeAttack { Damage = damage, Chained = damage, Interval = interval, Windup = windup, Reach = 1.5f, Arc = 16, Back = 1 };
        private static readonly MeleeAttack Light = Blow(30, 0.65f, 0.12f), Medium = Blow(45, 0.85f, 0.16f), Heavy = Blow(55, 1.15f, 0.24f);
        /// <summary>Coronhada da arma, pelo peso dela; faca não tem.</summary>
        public static MeleeAttack Butt(WeaponDef w)
        {
            var a = w.Melee != null ? null : w.Slot == WeaponSlot.Sidearm ? Light : w.Weight == WeaponWeight.Heavy ? Heavy : Medium;
            return a == null || w.ButtBonus == 0 ? a : Blow(a.Damage + w.ButtBonus, a.Interval, a.Windup);
        }

        /// <summary>Cosseno do meio-ângulo do cone às costas do alvo.</summary>
        private const float Behind = 0.45f;

        /// <summary>Verdadeiro quando (x, z) está atrás de quem olha para yaw em (tx, tz).</summary>
        public static bool IsBehind(float x, float z, float tx, float tz, float yaw)
        {
            float dx = x - tx, dz = z - tz, d = Mathx.Hypot(dx, dz);
            return d > 1e-4f && (dx * MathF.Sin(yaw) + dz * MathF.Cos(yaw)) / d > Behind;
        }
    }
}
