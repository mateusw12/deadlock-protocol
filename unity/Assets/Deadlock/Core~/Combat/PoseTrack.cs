using System;

namespace Deadlock.Core
{
    /// <summary>Instante, em segundos desde o começo da trilha, e os valores da pose nele.</summary>
    public readonly struct PoseKey { public readonly float T; public readonly float[] Pose; public PoseKey(float t, params float[] pose) { T = t; Pose = pose; } }

    /// <summary>Pose que percorre quadros-chave em curva suave; cada trilha nova começa de onde a pose está.</summary>
    public sealed class PoseTrack
    {
        public readonly float[] At;
        private readonly float[] _rest, _from;
        private PoseKey[] _keys = Array.Empty<PoseKey>();
        private float _t;

        public PoseTrack(float[] rest) { _rest = rest; At = (float[])rest.Clone(); _from = (float[])rest.Clone(); }

        public void Reset() { _keys = Array.Empty<PoseKey>(); Array.Copy(_rest, At, At.Length); }

        /// <summary>Repetir a trilha em curso não a reinicia. t entra com ela já andada.</summary>
        public void Play(PoseKey[] keys, float t = 0)
        {
            if (ReferenceEquals(keys, _keys)) return;
            Array.Copy(At, _from, At.Length);
            _keys = keys;
            _t = t;
        }

        public void Update(float dt)
        {
            int n = _keys.Length;
            if (n == 0) return;
            _t += dt;
            int k = 0;
            while (k < n && _keys[k].T <= _t) k++;
            if (k == n) { Array.Copy(_keys[n - 1].Pose, At, At.Length); return; }
            // Hermite: a velocidade em cada quadro-chave vem dos vizinhos; nas pontas é zero.
            float t0 = Time(k - 1), span = Time(k) - t0, u = (_t - t0) / span, u2 = u * u, u3 = u2 * u;
            for (int c = 0; c < At.Length; c++)
                At[c] = (2 * u3 - 3 * u2 + 1) * Value(k - 1, c) + (u3 - 2 * u2 + u) * span * Slope(k - 1, c) + (3 * u2 - 2 * u3) * Value(k, c) + (u3 - u2) * span * Slope(k, c);
        }

        private float Time(int i) => i < 0 ? 0 : _keys[i].T;
        private float Value(int i, int c) => i < 0 ? _from[c] : _keys[i].Pose[c];
        private float Slope(int i, int c) => i < 0 || i == _keys.Length - 1 ? 0 : (Value(i + 1, c) - Value(i - 1, c)) / (Time(i + 1) - Time(i - 1));
    }
}
