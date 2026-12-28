using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// Extintor em primeira pessoa: a direita leva pela alça e aperta a alavanca; a esquerda arranca o pino, busca a mangueira e aponta o bico.
    /// Medidas nos eixos da web, no espaço do olho: X para a direita e frente em -Z.
    /// </summary>
    internal sealed class CanisterHold
    {
        /// <summary>Meio da alça e inclinação do cilindro, parado e com o jato aberto.</summary>
        internal static Vector3 Rest = new Vector3(0.15f, -0.2f, -0.44f), Lean = new Vector3(-0.42f, 0.3f, 0.12f), Work = new Vector3(0.17f, -0.215f, -0.42f), Braced = new Vector3(-0.3f, 0.16f, 0.06f);
        /// <summary>Bico: apontado para a mira, e baixo entre um jato e outro.</summary>
        internal static Vector3 Aim = new Vector3(-0.07f, -0.135f, -0.5f), AimTurn = new Vector3(0.1f, -0.1f, 0), Low = new Vector3(-0.1f, -0.21f, -0.45f), LowTurn = new Vector3(-0.35f, -0.25f, 0), Gone = new Vector3(-0.2f, -0.55f, -0.25f);
        /// <summary>Giro de cada punho em volta do que segura, e quanto a mão recua ao longo dele.</summary>
        internal static float RollR = -0.9f, RollL = 0.5f, BackR = 0, BackL = 0.03f, Squeeze = 0.16f; internal static Vector3 PinTurn = new Vector3(0.2f, -0.9f, 0.9f), PinGrip = new Vector3(-0.02f, -0.01f, 0.03f);
        private const int Rings = 22, Sides = 9;

        private readonly Canister _c; private readonly CanisterKit.Hand _kit; private readonly HandRig _hands; private readonly Transform _grip, _hoseT; private readonly Mesh _tube; private readonly Vector3[] _pos, _nor;
        private float _spray, _ready, _press, _kick; private Vector3 _sag, _was; private Rigid _nozzle;

        public CanisterHold(Canister c, string id, Transform eye, GameObject world, HandRig hands, Transform grip)
        {
            _c = c; _hands = hands; _grip = grip; _kit = CanisterKit.Held(id, eye, world); _hands.Straddle(0, WeaponId.Knife); _ready = c.Open >= 1 ? 1 : 0;
            if (_kit.Nozzle == null) return;
            _pos = new Vector3[Rings * (Sides + 1)]; _nor = new Vector3[_pos.Length]; var uv = new Vector2[_pos.Length]; var wear = new Vector4[_pos.Length]; var idx = new int[(Rings - 1) * Sides * 6]; int n = 0;
            for (int i = 0; i < Rings; i++) for (int j = 0; j <= Sides; j++) { int a = i * (Sides + 1) + j, b = a + Sides + 1; uv[a] = new Vector2((float)j / Sides * 0.06f, (float)i / Rings * 0.45f); wear[a] = new Vector4(0, 0, 99, -99); if (i + 1 < Rings && j < Sides) { idx[n++] = a; idx[n++] = b; idx[n++] = b + 1; idx[n++] = a; idx[n++] = b + 1; idx[n++] = a + 1; } }
            _tube = new Mesh { name = "mangueira", hideFlags = HideFlags.DontSave, vertices = _pos, normals = _pos, uv = uv }; _tube.SetUVs(3, wear); _tube.triangles = idx; _tube.MarkDynamic(); _tube.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
            _hoseT = MeshKit.Show("mangueira", eye, _tube, Paint.Of("rubber", 0x1d1e20, false), false).transform;
        }

        public void Close() { if (_kit.Root != null) Object.Destroy(_kit.Root.gameObject); if (_kit.Nozzle != null) Object.Destroy(_kit.Nozzle.gameObject); if (_hoseT != null) Object.Destroy(_hoseT.gameObject); if (_tube != null) Object.Destroy(_tube); }

        private static Vector3 Web(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        private static Rigid Mix(in Rigid a, in Rigid b, float k) => new Rigid(Vector3.Lerp(a.P, b.P, k), Quaternion.Slerp(a.Q, b.Q, k));
        /// <summary>Mão fechada num cabo que passa pela origem ao longo de Z: o punho vem da pegada da faca, que segura a 45 graus.</summary>
        private static Rigid Fist(float roll, float back) => new Rigid(new Vector3(0, 0, back), Quaternion.AngleAxis(roll * Mathf.Rad2Deg, Vector3.forward) * Quaternion.Euler(-45, 0, 0));

        /// <param name="back">Quanto o cilindro recuou, para bater ou arremessar.</param>
        /// <param name="hit">Quanto a batida avançou.</param>
        /// <param name="down">Subindo do chão: 1 ainda fora da tela.</param>
        public void Tick(float dt, float back, float hit, float down, bool reduce)
        {
            float open = _c.Open, busy = Mathf.Clamp01(back * 2 + hit * 2); bool vent = _c.Venting && open >= 1, use = open >= 1 && _c.Charge > 0;
            _spray = GunMotionRules.Damp(_spray, vent ? 1 : 0, 14, dt); _press = GunMotionRules.Damp(_press, vent ? 1 : 0, 26, dt); _kick = Mathf.Max(0, _kick - dt * 5); if (vent && _spray < 0.05f) _kick = 1;
            // A mangueira chega à mão nos últimos momentos do destravar; numa batida, a esquerda some e volta depois.
            _ready = GunMotionRules.Damp(_ready, (use || open > 0.72f) && busy < 0.05f ? 1 : 0, open < 1 ? 9 : 11, dt);

            float near = Rigid.Smooth(open, 0, 0.26f), tug = Rigid.Smooth(open, 0.32f, 0.5f), toss = Rigid.Smooth(open, 0.48f, 0.66f), work = Mathf.Max(_spray, near * (1 - toss) * 0.55f), t = Time.time;
            float shake = reduce ? 0 : _spray * 0.0016f, bob = reduce ? 0 : Mathf.Sin(t * 1.7f) * 0.003f; var buzz = new Vector3(Mathf.PerlinNoise(t * 31, 0) - 0.5f, Mathf.PerlinNoise(0, t * 29) - 0.5f, Mathf.PerlinNoise(t * 27, 5) - 0.5f) * 2 * shake;
            var at = Vector3.Lerp(Rest, Work, work) + new Vector3(0, bob - down * 0.5f, 0) + buzz + new Vector3(-0.02f, 0.13f, 0.08f) * back + new Vector3(-0.13f, 0.09f, -0.24f) * hit + new Vector3(0.012f, -0.006f, 0.02f) * _kick;
            // O puxão do pino traz o cilindro junto por um instante.
            float yank = Mathf.Sin(tug * Mathf.PI); at.x -= yank * 0.012f; var lean = Vector3.Lerp(Lean, Braced, work); lean.z += yank * 0.1f; lean.x += (back * 0.5f - hit * 0.85f) * (reduce ? 0.4f : 1);
            var can = new Rigid(at, Rigid.Turn(lean)); Rigid.Put(_kit.Root, can.P, can.Q);

            var press = Quaternion.Euler(Mathf.Rad2Deg * Squeeze * _press, 0, 0); _kit.Lever.localRotation = press; _kit.Lever.localPosition = _kit.Hinge - press * _kit.Hinge;
            _kit.Needle.localRotation = Quaternion.Euler((1 - _c.Charge / _c.Def.Seconds) * 95 * (_c.Def.Cold ? 0 : 1), 0, 0);

            // Direita: punho na alça.
            var right = can * Fist(RollR, BackR); Rigid.Put(_grip, right.P, right.Q);

            // Pino: sai para a esquerda, meio torcido, e vai embora com a mão.
            var ring = Web(_kit.Ring); var away = new Vector3(-0.13f * tug - 0.1f * toss, 0.012f * tug - 0.5f * toss, 0.02f * tug + 0.12f * toss); bool held = open < 0.66f && _kit.Pin != null;
            if (_kit.Pin.gameObject.activeSelf != held) _kit.Pin.gameObject.SetActive(held);
            if (held) { var q = Quaternion.Euler(tug * 35, 0, 0); _kit.Pin.localRotation = q; _kit.Pin.localPosition = Web(Quaternion.Inverse(can.Q) * away) + _kit.Ring - q * _kit.Ring; }
            var pull = new Rigid(can.P + can.Q * ring + can.Q * PinGrip + away, Rigid.Turn(PinTurn + new Vector3(tug * 0.3f, 0, tug * 0.25f))); var gone = new Rigid(Gone, Rigid.Turn(new Vector3(0.2f, -0.4f, 0.4f)));

            // Bico: do descanso no cilindro para a mão, e dali para a mira enquanto o jato sai.
            var left = Mix(gone, pull, near); if (toss >= 1) left = gone;
            if (_kit.Nozzle != null)
            {
                var low = new Rigid(Low, Rigid.Turn(LowTurn)); var aim = new Rigid(Aim, Rigid.Turn(AimTurn)); var go = Mix(low, aim, Mathf.Max(_spray, open < 1 ? Rigid.Smooth(open, 0.8f, 1) : 0)); go.P += new Vector3(0, bob * 1.3f - down * 0.5f, _kick * 0.02f) - buzz * 1.6f;
                var clip = can * new Rigid(Web(_kit.Clip), Quaternion.Euler(-88, 0, 0)); _nozzle = Mix(clip, go, _ready); Rigid.Put(_kit.Nozzle, _nozzle.P, _nozzle.Q);
                if (_kit.Nozzle.parent != _kit.Root.parent) _kit.Nozzle.SetParent(_kit.Root.parent, false);
                if (open > 0.62f) left = Mix(gone, _nozzle * Fist(RollL, BackL), Rigid.Smooth(_ready, 0.02f, 0.5f)); Bend(can, dt);
            }
            var f = new HandFrame { Dt = dt, Lever = (1 - _press) * 0.3f, Body = left, Rig = right }; _hands.Update(in f);
        }

        /// <summary>Mangueira: curva da válvula ao bico, que pende com o peso e balança com atraso.</summary>
        private void Bend(in Rigid can, float dt)
        {
            Vector3 a = can.P + can.Q * Web(_kit.Valve), d = _nozzle.P, u = can.Q * Vector3.back, v = _nozzle.Q * Vector3.forward; float slack = Mathf.Max(0, _kit.Length - (d - a).magnitude);
            var move = dt > 0 ? (_nozzle.P - _was) / Mathf.Max(dt, 0.008f) : Vector3.zero; _was = _nozzle.P; _sag = Vector3.Lerp(_sag, Vector3.ClampMagnitude(move * -0.05f, 0.06f), 1 - Mathf.Exp(-7 * dt));
            var hang = Vector3.down * (0.05f + slack * 0.75f) + _sag; float reach = 0.1f + slack * 0.3f; Vector3 b = a + u * reach + hang, c = d + v * reach + hang; var side = Vector3.Cross(u, Vector3.up).normalized;
            for (int i = 0; i < Rings; i++)
            {
                float t = i / (Rings - 1f), s = 1 - t; var p = a * (s * s * s) + b * (3 * s * s * t) + c * (3 * s * t * t) + d * (t * t * t); var along = ((b - a) * (s * s) + (c - b) * (2 * s * t) + (d - c) * (t * t)).normalized;
                side = (side - along * Vector3.Dot(side, along)).normalized; var up = Vector3.Cross(along, side);
                for (int j = 0; j <= Sides; j++) { float w = j * Mathf.PI * 2 / Sides; var n = side * Mathf.Cos(w) + up * Mathf.Sin(w); int k = i * (Sides + 1) + j; _nor[k] = Web(n); _pos[k] = Web(p + n * _kit.Hose); }
            }
            _tube.vertices = _pos; _tube.normals = _nor;
        }

        /// <summary>Boca do bico no mundo, sem o encolhimento das mãos: na tela é o mesmo ponto, e o pó nasce à distância certa do olho.</summary>
        public (Vector3 At, Vector3 Way) Jet(Transform cam)
        {
            var tip = _kit.Nozzle != null ? _nozzle.P + _nozzle.Q * new Vector3(0, 0, _c.Def.Cold ? -0.3f : -0.075f) : new Vector3(Work.x, Work.y, Work.z - 0.08f);
            var at = cam.position + cam.rotation * new Vector3(tip.x, tip.y, -tip.z); return (at, (cam.position + cam.forward * 4 - at).normalized);
        }
    }
}
