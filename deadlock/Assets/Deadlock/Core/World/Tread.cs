using System;

namespace Deadlock.Core
{
    /// <summary>Pisadas de um soldado na neve: um pé de cada vez, a cada meia passada. Separado do som de passo, que é mais espaçado.</summary>
    public struct Tread
    {
        private const float Aside = 0.1f;
        private float _gone;
        private bool _left;

        /// <summary>`step` metros andados neste quadro, `speed` em m/s; `dx` e `dz` são o sentido, com tamanho 1.</summary>
        public void Walk(IPhysicsWorld phys, Vec3 feet, float dx, float dz, float step, float speed, Action<SimEvent> emit)
        {
            _gone += step;
            if (_gone < Math.Clamp(0.45f + speed * 0.12f, 0.6f, 1.2f)) return;
            _gone = 0;
            _left = !_left;
            float side = _left ? Aside : -Aside;
            var at = new Vec3(feet.X + dz * side, feet.Y, feet.Z - dx * side);
            if (PhysicsRules.Under(phys, at) == SurfaceKind.Snow) emit(new SnowPrint { P = at, Dir = new Vec3(dx, 0, dz), Left = _left });
        }
    }
}
