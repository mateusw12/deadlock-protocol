using System;
using Deadlock.Core;
using UnityEngine;
using static Deadlock.Characters.PoseMath;

namespace Deadlock.Characters
{
    /// <summary>Estado de quem anda, a cada quadro. Coordenadas e ângulos do Unity.</summary>
    public struct MoveState
    {
        /// <summary>m/s no mundo.</summary>
        public Vector3 Velocity;
        /// <summary>Graus: yaw gira à direita; pitch positivo olha para baixo.</summary>
        public float Yaw, Pitch;
        public bool Crouched, Grounded;
        /// <summary>Arma apontada; falso carrega a arma baixa.</summary>
        public bool Aiming;
        /// <summary>0 a 1: escudo erguido.</summary>
        public float Guard;
        /// <summary>0 a 1: atordoado.</summary>
        public float Daze;
        /// <summary>Armando ou desarmando a bomba.</summary>
        public bool Working;
    }

    public enum DeathKind { Back, Forward, Side, Headshot, Blast }
    public enum HoldKind { Rifle, Pistol, Hip, Knife, Grenade }

    /// <summary>
    /// A pose do soldado, sem nenhum objeto do Unity: pernas pela velocidade, tronco pela mira, mãos presas na arma.
    /// CharacterRig copia o resultado para os ossos; tools/unity/characters/sim roda isto fora do Editor.
    /// </summary>
    public sealed class SoldierPose
    {
        private static readonly string[] Front = { "f", "fr", "r", "l", "fl" }, Back = { "b", "br", "bl" };
        private sealed class Gait { public Clip[] F, B; public float Speed; }
        /// <summary>Quanto o pé fica no chão ao virar parado antes de dar um passo, e quanto a perna cede em cada direção que o clipe não cobre.</summary>
        private const float TurnHold = 48;

        public readonly Skeleton Bones;
        private readonly ClipSet _set; private readonly GripSet _grips; private readonly Blend _low, _up, _act;
        private readonly Gait _walk, _run, _sprint, _crouch;

        /// <summary>Arma no espaço do personagem: origem na empunhadura, x direita, y cima, z cano.</summary>
        public Vector3 WeaponAt; public Quaternion WeaponTurn = One;
        /// <summary>Escudo no espaço do personagem, com a origem na barra.</summary>
        public Vector3 ShieldAt; public Quaternion ShieldTurn = One;
        /// <summary>Correção de altura do chão sob cada pé, em metros, e o quanto o corpo desce junto. Quem mede é o CharacterRig.</summary>
        public readonly float[] Ground = new float[2];
        /// <summary>Um pé bateu no chão: 0 esquerdo, 1 direito; e a força, de 0 a 1.</summary>
        public Action<int, float> Stepped;
        /// <summary>A granada saiu da mão.</summary>
        public Action Released;
        public WeaponId Weapon { get; private set; }
        public HoldKind Hold { get; private set; }
        public bool Shield; public bool Dead { get; private set; }
        /// <summary>Verdadeiro quando a queda terminou.</summary>
        public bool Settled => Dead && _deadT >= _death.Length;
        public float Phase => _phase;

        private string _id = ""; private Grip _r, _l, _m; private bool _two;
        private float _phase, _move, _crouchK, _air, _back, _angle, _speed, _lag, _legYaw, _turnT, _ready, _lower, _pitch, _dip, _dipV, _time, _sprintK, _work, _workT, _daze, _lean, _side;
        private Vector3 _vel; private bool _first = true, _wasGrounded = true;
        private float _reload = -1, _reloadLen, _kick, _kickV, _flinchP, _flinchY, _flinchPV, _flinchYV, _deadT; private Clip _death; private Clip _action; private float _actionT, _actionRate, _actionK, _releaseAt = -1;
        private float _guard;

        public SoldierPose(ClipSet set, GripSet grips, Vector3[] heads = null)
        {
            _set = set; _grips = grips; Bones = new Skeleton(set, heads); _low = new Blend(Bones.Count); _up = new Blend(Bones.Count); _act = new Blend(Bones.Count);
            _walk = Load("walk_", true); _run = Load("run_", true); _crouch = Load("crouch_", true); _sprint = Load("sprint_", false); Equip(WeaponId.None);
            _ballRest = (heads ?? set.Heads)[Bones.Ball[0]].y;
        }
        private Gait Load(string n, bool all)
        {
            var g = new Gait { F = new Clip[5], B = new Clip[3] };
            for (int i = 0; i < 5; i++) g.F[i] = _set[n + Front[i]];
            for (int i = 0; i < 3; i++) g.B[i] = _set[(all ? n : "run_") + Back[i]];
            g.Speed = g.F[0].Speed; return g;
        }

        public static HoldKind KindOf(WeaponId id) => id switch
        {
            WeaponId.Pistol or WeaponId.Revolver or WeaponId.Autopistol => HoldKind.Pistol,
            WeaponId.Rotary or WeaponId.Minigun => HoldKind.Hip,
            _ => id.ToString() is var s && (s == "Knife" || s == "Karambit") ? HoldKind.Knife : HoldKind.Rifle
        };

        // ---------------------------------------------------------------- comandos
        public void Equip(WeaponId id, bool quick = true)
        {
            _butt = -1; Weapon = id; Hold = KindOf(id); Take(id == WeaponId.None ? null : id.ToString().ToLowerInvariant()); _reload = -1; _action = null; if (!quick) _lower = 1;
        }
        /// <summary>Granada na mão no lugar da arma, até o próximo Equip.</summary>
        public void HoldGrenade(GrenadeId id) { Hold = HoldKind.Grenade; Take(id.ToString().ToLowerInvariant()); _l = _grips.Get("knife.l"); _reload = -1; _lower = 1; }
        private void Take(string id) { _id = id; _r = _grips.Get(id + ".r"); _l = _grips.Get(id + ".l"); _m = _grips.Get(id + ".m"); _two = _r != null && _l != null; }

        public void Fire(float strength = 1) { _kickV += 1.4f + strength * 0.8f; _ready = 1; }
        public void Reload(float seconds) { _reload = 0; _reloadLen = MathF.Max(0.2f, seconds); }
        public void StopReload() { _reload = -1; }
        public void Swing(MeleeKind kind, float seconds) { if (kind == MeleeKind.Butt) { _butt = 0; _buttLen = MathF.Max(0.2f, seconds); return; } Play(_set[kind == MeleeKind.Stab ? "stab" : "slash"], seconds, kind == MeleeKind.Stab ? 1f : 0.42f); }
        private float _butt = -1, _buttLen = 1;
        /// <summary>Coronhada: recolhe a arma e joga a coronha à frente; as mãos seguem a arma.</summary>
        private void Butt(float dt, Quaternion chest)
        {
            if (_butt < 0) return;
            _butt += dt / _buttLen; if (_butt >= 1) { _butt = -1; return; }
            float back = Smooth(0, 0.18f, _butt) * (1 - Smooth(0.2f, 0.34f, _butt)), hit = Smooth(0.2f, 0.36f, _butt) * (1 - Smooth(0.5f, 1, _butt)); bool small = Hold == HoldKind.Pistol;
            WeaponAt += chest * (new Vector3(0.05f, small ? 0.2f : -0.04f, -0.14f) * back + (small ? new Vector3(-0.02f, -0.02f, 0.01f) : new Vector3(-0.04f, 0.08f, 0.1f)) * hit);
            WeaponTurn = WeaponTurn * (small ? Euler(-50 * back + 25 * hit, 0, 0) : Euler(15 * back - 62 * hit, 18 * back - 105 * hit, 0));
        }
        /// <summary>release é o instante, em segundos, em que a granada sai da mão.</summary>
        public void Throw(ThrowKind how, float seconds, float release) { Play(_set[how == ThrowKind.Long ? "throw" : "throw_low"], seconds, 0.95f); _releaseAt = release; }
        /// <summary>Tranco de um tiro que acertou: direção da bala no espaço do personagem.</summary>
        public void Hit(Vector3 dir, float power, bool head = false)
        {
            float k = Clamp(power, 0.2f, 1.6f) * (head ? 1.5f : 1); _flinchPV += -dir.z * 150 * k; _flinchYV += dir.x * 170 * k * (head ? 0.6f : 1);
        }
        /// <summary>Cai. dir é para onde o tiro empurra, no espaço do personagem.</summary>
        public void Die(Vector3 dir, bool head, bool blast, int seed)
        {
            if (Dead) return;
            Dead = true; _butt = -1; _deadT = 0; _action = null; _reload = -1;
            // Os tombos b e c saem do chão: só explosão joga o corpo para o alto.
            string n = blast ? (dir.z < -0.3f ? "death_c" : (seed & 1) == 0 ? "death_b" : "death_spin") : head || dir.z < -0.3f && (seed & 1) == 0 ? "death_d" : "death_a"; _death = _set[n];
        }
        public void Revive() { Dead = false; _first = true; _kick = _kickV = _flinchP = _flinchY = _flinchPV = _flinchYV = 0; _reload = -1; _action = null; _work = 0; }
        private float _cut;
        private void Play(Clip c, float seconds, float portion) { _action = c; _actionT = 0; _cut = c.Length * portion; _actionRate = _cut / MathF.Max(0.1f, seconds); _releaseAt = -1; }

        // ---------------------------------------------------------------- quadro
        public void Update(float dt, in MoveState m)
        {
            var b = Bones; _time += dt;
            if (_first) { _legYaw = m.Yaw; _vel = m.Velocity; _pitch = m.Pitch; _ready = m.Aiming ? 1 : 0; _crouchK = m.Crouched ? 1 : 0; _lag = 0; _wasGrounded = m.Grounded; }
            _vel += (m.Velocity - _vel) * (1 - MathF.Exp(-14 * dt)); float sy = MathF.Sin(m.Yaw * Deg), cy = MathF.Cos(m.Yaw * Deg);
            float fwd = _vel.x * sy + _vel.z * cy, right = _vel.x * cy - _vel.z * sy, speed = m.Grounded ? MathF.Sqrt(fwd * fwd + right * right) : _speed * MathF.Exp(-dt);
            _speed = speed; _move = Damp(_move, Smooth(0.12f, 0.8f, speed), 14, dt); _crouchK = Damp(_crouchK, m.Crouched ? 1 : 0, 11, dt); _air = Damp(_air, m.Grounded ? 0 : 1, m.Grounded ? 16 : 9, dt);
            _pitch = Damp(_pitch, m.Pitch, 28, dt); _sprintK = Damp(_sprintK, Smooth(5.2f, 6.2f, speed) * (fwd > 0 ? 1 : 0), 9, dt); _guard = Damp(_guard, Shield ? m.Guard : 0, 16, dt);
            _ready = Damp(_ready, m.Aiming && _sprintK < 0.5f ? 1 : 0, m.Aiming ? 13 : 5, dt); _lower = Damp(_lower, 0, 9, dt); _daze = Damp(_daze, m.Daze, 6, dt);
            Land(dt, m); Springs(dt); Legs(dt, m, fwd, right);
            if (m.Working || _work > 0.01f) Work(dt, m.Working);

            // Pernas e tronco saem de somas separadas; o tronco só entra da coluna para cima.
            _up.Clear(); string stance = Hold == HoldKind.Rifle || Hold == HoldKind.Hip ? "idle" : "idle_pistol"; if (Shield) stance = "shield"; var st = _set[stance]; _up.Add(st, _time % st.Length, 1, 1); _up.End();
            for (int i = 0; i < b.Count; i++) b.L[i] = _low.Q[i];
            for (int i = 0; i < b.Count; i++) if (Above(i)) b.L[i] = i == b.Spine1 || i == b.Spine2 || i == b.Spine3 ? _low.Q[i] : _up.Q[i];
            b.PelvisAt = b.Rest[b.Pelvis] + _low.Off * b.Scale; b.Solve();
            if (Dead) { Fall(dt); _first = false; return; }
            Feet(dt, m); Torso(m); Act(dt); Arms(dt, m);
            _first = false;
        }

        private bool[] _above;
        private bool Above(int i)
        {
            if (_above == null) { _above = new bool[Bones.Count]; for (int k = 0; k < _above.Length; k++) { int p = _set.Parents[k]; _above[k] = k == Bones.Spine1 || (p >= 0 && _above[p]); } }
            return _above[i];
        }

        private void Land(float dt, in MoveState m)
        {
            if (m.Grounded && !_wasGrounded && !_first) { _dipV = MathF.Min(_dipV, -Clamp((-_fallV - 2) * 0.42f, 0.4f, 3.2f)); Stepped?.Invoke(0, 1); Stepped?.Invoke(1, 1); }
            if (!m.Grounded) _fallV = m.Velocity.y; _wasGrounded = m.Grounded;
            float h = MathF.Min(dt, 0.05f); int n = Math.Max(1, (int)MathF.Ceiling(h * 120)); h /= n;
            for (int i = 0; i < n; i++) { _dipV += (-190 * _dip - 24 * _dipV) * h; _dip += _dipV * h; }
            _dip = Clamp(_dip, -0.34f, 0.05f);
        }
        private float _fallV;

        private void Springs(float dt)
        {
            float h = MathF.Min(dt, 0.05f); int n = Math.Max(1, (int)MathF.Ceiling(h * 120)); h /= n;
            for (int i = 0; i < n; i++)
            {
                _kickV += (-190 * _kick - 19 * _kickV) * h; _kick += _kickV * h;
                _flinchPV += (-160 * _flinchP - 17 * _flinchPV) * h; _flinchP += _flinchPV * h; _flinchYV += (-160 * _flinchY - 17 * _flinchYV) * h; _flinchY += _flinchYV * h;
            }
            _flinchP = Clamp(_flinchP, -28, 28); _flinchY = Clamp(_flinchY, -30, 30);
        }

        // ---------------------------------------------------------------- pernas
        private readonly float[] _ang = new float[5];
        private void Legs(float dt, in MoveState m, float fwd, float right)
        {
            float want = _speed > 0.25f ? MathF.Atan2(right, fwd) / Deg : _angle;
            // Direção: gira pelo lado curto; de costas troca de família com folga, para andar de lado não ficar no meio das duas.
            bool back = MathF.Abs(want) > (_back > 0.5f ? 97 : 112); if (_first || _move < 0.05f) { _angle = want; _back = back ? 1 : 0; }
            float d = Wrap(want - _angle); _angle = Wrap(_angle + d * (1 - MathF.Exp(-12 * dt))); _back = Damp(_back, back ? 1 : 0, 13, dt);

            _low.Clear(); _strideSum = _speedSum = 0; float stride = 0, wsum = 0, residual = 0;
            float run = Smooth(1.3f, 2.8f, _speed), spr = Clamp01((_speed - _run.Speed) / (_sprint.Speed - _run.Speed)) * (1 - _back), cr = _crouchK, mv = _move * (1 - _air);
            Weigh(_walk, (1 - cr) * (1 - run), ref stride, ref wsum, ref residual); Weigh(_run, (1 - cr) * run * (1 - spr), ref stride, ref wsum, ref residual); Weigh(_sprint, (1 - cr) * run * spr, ref stride, ref wsum, ref residual); Weigh(_crouch, cr, ref stride, ref wsum, ref residual);
            stride /= MathF.Max(1e-4f, wsum); residual /= MathF.Max(1e-4f, wsum); float old = _phase; _phase += dt * Clamp(_speed / MathF.Max(0.3f, stride), 0, 3.2f);
            if (m.Grounded && _move > 0.35f) Steps(old, _phase); _phase -= MathF.Floor(_phase);
            Turn(dt, m); float step = _turnT > 0 ? MathF.Sin((1 - _turnT) * MathF.PI) * 0.55f * (1 - _move) : 0; if (_turnT > 0) { _phase += dt * 1.5f; _phase -= MathF.Floor(_phase); }
            _emit = mv;
            Emit(_walk, (1 - cr) * (1 - run)); Emit(_run, (1 - cr) * run * (1 - spr)); Emit(_sprint, (1 - cr) * run * spr); Emit(_crouch, cr);
            float still = (1 - _move) * (1 - _air);
            if (step > 0) { var c = cr > 0.5f ? _crouch.F[0] : _walk.F[0]; _low.Add(c, _phase * c.Length, still * step); still *= 1 - step; }
            var idle = _set[Hold == HoldKind.Rifle || Hold == HoldKind.Hip ? "idle" : "idle_pistol"]; var ci = _set["crouch_idle"]; _low.Add(idle, _time % idle.Length, still * (1 - cr)); _low.Add(ci, _time % ci.Length, still * cr);
            var air = _set["air"]; _low.Add(air, _time % air.Length, _air); _low.End();
            Stand((1 - _move) * (1 - _air) * (1 - cr) * (1 - _work));
            float turn = residual * _move + _lag * (1 - _move) * (1 - _air); _low.Q[Bones.Pelvis] = Norm(Yaw(turn) * _low.Q[Bones.Pelvis]);
            _lean = Damp(_lean, Clamp(fwd, -5, 7) * 1.5f * _move, 8, dt); _side = Damp(_side, Clamp(right, -5, 5) * 1.1f * _move, 8, dt);
        }
        private float _emit, _strideSum, _speedSum;

        /// <summary>Parado com arma longa o clipe junta os joelhos: abre a coxa e deixa canela e pé como estavam.</summary>
        private void Stand(float k)
        {
            if (k < 1e-3f || (Hold != HoldKind.Rifle && Hold != HoldKind.Hip)) return;
            for (int s = 0; s < 2; s++)
            {
                int th = Bones.Thigh[s], ca = Bones.Calf[s]; var open = Axis(Fwd, (s == 0 ? -1 : 1) * StandOpen * k); var leg = _low.Q[th];
                _low.Q[th] = Norm(open * leg); _low.Q[ca] = Norm(Inv(leg) * Inv(open) * leg * _low.Q[ca]);
            }
        }
        private const float StandOpen = 6;

        /// <summary>Os dois clipes vizinhos da direção pedida, o peso do segundo e o que falta girar no quadril.</summary>
        private static void Sector(Clip[] c, float a, bool back, out Clip x, out Clip y, out float k, out float rest)
        {
            float s = a < 0 ? -1 : 1, m = MathF.Abs(a);
            if (!back) { Clip d1 = s > 0 ? c[1] : c[4], d2 = s > 0 ? c[2] : c[3]; if (m < MathF.Abs(d1.Dir)) { x = c[0]; y = d1; } else { x = d1; y = d2; } }
            else { x = s > 0 ? c[1] : c[2]; y = c[0]; }
            float p = back && x.Dir * s < 0 ? 180 : MathF.Abs(x.Dir), q = back && y == c[0] ? 180 : MathF.Abs(y.Dir); k = Clamp01((m - p) / MathF.Max(1, q - p)); rest = Clamp(m - Lerp(p, q, k), -45, 45) * s;
        }
        private void Weigh(Gait g, float w, ref float stride, ref float sum, ref float residual)
        {
            if (w < 1e-3f) return;
            for (int f = 0; f < 2; f++)
            {
                float q = w * (f == 0 ? 1 - _back : _back); if (q < 1e-3f) continue;
                Sector(f == 0 ? g.F : g.B, _angle, f == 1, out var x, out var y, out float k, out float rest); stride += q * Lerp(x.Stride, y.Stride, k); residual += q * rest; sum += q;
            }
        }
        private void Emit(Gait g, float w)
        {
            w *= _emit; if (w < 1e-3f) return;
            for (int f = 0; f < 2; f++)
            {
                float q = w * (f == 0 ? 1 - _back : _back); if (q < 1e-3f) continue;
                Sector(f == 0 ? g.F : g.B, _angle, f == 1, out var x, out var y, out float k, out _); _low.Add(x, _phase * x.Length, q * (1 - k)); _low.Add(y, _phase * y.Length, q * k);
            }
        }
        private void Steps(float a, float b)
        {
            Sector(_back > 0.5f ? _run.B : _run.F, _angle, _back > 0.5f, out var c, out _, out _, out _); float r = c.StepR, power = Clamp01(_speed / 6.5f) * (1 - 0.6f * _crouchK);
            if (MathF.Floor(b) > MathF.Floor(a)) Stepped?.Invoke(0, power);
            if (MathF.Floor(b - r) > MathF.Floor(a - r)) Stepped?.Invoke(1, power);
        }
        /// <summary>Parado, os pés ficam onde estão até o corpo torcer demais; aí dão um passo para se alinhar.</summary>
        private void Turn(float dt, in MoveState m)
        {
            float gap = Wrap(_legYaw - m.Yaw);
            if (_move > 0.3f || _air > 0.5f) { _legYaw = m.Yaw; _turnT = 0; _lag = Damp(_lag, 0, 12, dt); return; }
            if (_turnT <= 0 && MathF.Abs(gap) > TurnHold) { _turnT = 1; }
            if (_turnT > 0) { float was = _turnT; _turnT = MathF.Max(0, _turnT - dt / 0.38f); _legYaw = Wrap(_legYaw - gap * Clamp01((was - _turnT) / MathF.Max(0.05f, was))); if (_turnT == 0) Stepped?.Invoke(1, 0.15f); }
            gap = Clamp(Wrap(_legYaw - m.Yaw), -70, 70); _legYaw = Wrap(m.Yaw + gap); _lag = gap;
        }

        /// <summary>Pés presos ao chão enquanto apoiam; o corpo desce na queda e no degrau, e os joelhos dobram.</summary>
        private void Feet(float dt, in MoveState m)
        {
            var b = Bones; float turn = _first ? 0 : Wrap(m.Yaw - _yawWas), sy = MathF.Sin(m.Yaw * Deg), cy = MathF.Cos(m.Yaw * Deg); _yawWas = m.Yaw; var back = Yaw(-turn);
            var move = new Vector3(m.Velocity.x * cy - m.Velocity.z * sy, 0, m.Velocity.x * sy + m.Velocity.z * cy); float real = MathF.Sqrt(move.sqrMagnitude), drop = MathF.Min(0, MathF.Min(Ground[0], Ground[1])) + _dip * (1 - _air);
            for (int s = 0; s < 2; s++)
            {
                Vector3 foot = b.P[b.Foot[s]], ball = b.P[b.Ball[s]], v = dt > 1e-5f ? (ball - _ballWas[s]) * (1 / dt) + move : default; v.y = 0; _ballWas[s] = ball;
                float low = ball.y - _ballRest; bool near = low < (Planted[s] ? 0.045f : 0.028f) && _air < 0.3f && !_first && real < 9 && MathF.Sqrt(v.sqrMagnitude) < 0.5f + real * 0.5f;
                if (Planted[s]) { _lock[s] = back * (_lock[s] - move * dt); var e = _lock[s] - ball; e.y = 0; if (!near || e.sqrMagnitude > 0.17f * 0.17f) Planted[s] = false; else _fix[s] += (e - _fix[s]) * (1 - MathF.Exp(-60 * dt)); }
                else { if (near && real > 0.2f) { Planted[s] = true; _lock[s] = ball + _fix[s]; } _fix[s] *= MathF.Exp(-14 * dt); }
            }
            if (MathF.Abs(drop) + MathF.Abs(Ground[0]) + MathF.Abs(Ground[1]) + _fix[0].sqrMagnitude + _fix[1].sqrMagnitude < 1e-6f) return;
            _keep[0] = b.P[b.Foot[0]]; _keep[1] = b.P[b.Foot[1]]; b.PelvisAt += Up * drop; b.Solve();
            for (int s = 0; s < 2; s++)
            {
                var foot = b.G[b.Foot[s]]; var ball = b.G[b.Ball[s]]; var knee = b.G[b.Thigh[s]] * Fwd + Fwd * 0.2f;
                b.Reach(b.Thigh[s], b.Calf[s], b.Foot[s], _keep[s] + _fix[s] + Up * Ground[s], knee, 1); b.Set1(b.Foot[s], foot); b.Follow(b.Ball[s]); b.Set1(b.Ball[s], ball);
            }
        }
        /// <summary>Pé apoiado e preso ao chão neste quadro.</summary>
        public readonly bool[] Planted = new bool[2];
        private readonly Vector3[] _lock = new Vector3[2], _fix = new Vector3[2], _ballWas = new Vector3[2], _keep = new Vector3[2]; private float _yawWas; private readonly float _ballRest;

        // ---------------------------------------------------------------- tronco
        private Quaternion _aim = One;
        private void Torso(in MoveState m)
        {
            var b = Bones; float relaxed = 1 - _ready; _aim = Pitch(_pitch);
            // Para onde o peito aponta: base da postura, mais a mira, a corrida, o passo e o tranco.
            float bladed = Hold == HoldKind.Rifle ? 24 : Hold == HoldKind.Hip ? 14 : 8; if (Shield) bladed = -14;
            float swing = MathF.Sin(_phase * 2 * MathF.PI) * _move * (3 + 5 * _sprintK), breath = MathF.Sin(_time * 1.7f) * 0.7f * (1 - _move);
            float bend = (Hold == HoldKind.Rifle ? 9 + 5 * _ready : 5) + _lean + 13 * _crouchK + 9 * _sprintK - _dip * 60 + breath + 22 * _daze + 6 * _air, pitch = _pitch * 0.55f;
            var chest = Yaw(bladed * _ready + swing + _flinchY) * Pitch(bend * (1 - 0.25f * _ready) + pitch + _flinchP - _kick * 1.6f) * Axis(Fwd, -_side + MathF.Sin(_time * 2.1f) * 9 * _daze);
            var hip = b.G[b.Pelvis]; var free = Mix(One, hip, 0.35f);
            b.Set1(b.Spine1, Mix(hip, chest, 0.34f)); b.Follow(b.Spine2); b.Set1(b.Spine2, Mix(hip, chest, 0.68f)); b.Follow(b.Spine3); b.Set1(b.Spine3, chest);
            b.Follow(b.Neck); var look = Pitch(_pitch * 0.92f + 22 * _daze + _flinchP * 0.7f + 4 * _ready) * Axis(Fwd, (Hold == HoldKind.Rifle ? -14 : 0) * _ready * (Shield ? 0 : 1) + MathF.Sin(_time * 1.6f) * 12 * _daze);
            look = Yaw(_flinchY * 0.5f) * look; b.Set1(b.Neck, Mix(chest, look, 0.5f) * Pitch(Hold == HoldKind.Rifle && !Shield ? 16 * _ready : 0)); b.Follow(b.Head); b.Set1(b.Head, look);
            for (int s = 0; s < 2; s++) { b.Follow(b.Clav[s]); b.Follow(b.Upper[s]); b.Follow(b.Lower[s]); b.Follow(b.Hand[s]); for (int i = 0; i < 15; i++) b.Follow(b.Fingers[s][i]); }
        }

        // ---------------------------------------------------------------- gestos de clipe inteiro
        private void Act(float dt)
        {
            float goal = 0;
            if (_action != null)
            {
                float t0 = _actionT / _actionRate; _actionT += dt * _actionRate; float t1 = _actionT / _actionRate; if (_releaseAt >= 0 && t0 <= _releaseAt && t1 > _releaseAt) { _releaseAt = -1; Released?.Invoke(); }
                goal = _actionT < _cut - 0.18f * _actionRate ? 1 : 0; if (_actionT >= _cut) _action = null; else { _act.Clear(); _act.Add(_action, _actionT, 1, 1); _act.End(); }
            }
            _actionK = Damp(_actionK, goal, goal > 0 ? 26 : 13, dt); if (_actionK < 0.01f || _act.W <= 0) return;
            var b = Bones; float k = _actionK; var tilt = Pitch(_pitch * 0.6f);
            // O gesto traz a coluna e os braços dele, girados para a mira.
            Quaternion g = One; for (int i = 0, bone; i < 3; i++) { bone = i == 0 ? b.Spine1 : i == 1 ? b.Spine2 : b.Spine3; g = (i == 0 ? _act.Q[b.Spine1] : g * _act.Q[bone]); if (i > 0) b.Follow(bone); b.Set1(bone, Mix(b.G[bone], (i == 2 ? tilt : Mix(One, tilt, 0.4f * (i + 1))) * g, k)); }
            b.Follow(b.Neck); b.Set1(b.Neck, Mix(b.G[b.Spine3], b.G[b.Head], 0.5f)); b.Follow(b.Head); b.Set1(b.Head, Mix(b.G[b.Head], Pitch(_pitch * 0.9f), 1));
            for (int s = 0; s < 2; s++) { Local(b.Clav[s], k); Local(b.Upper[s], k); Local(b.Lower[s], k); Local(b.Hand[s], k); for (int i = 0; i < 15; i++) Local(b.Fingers[s][i], k); }
        }
        private void Local(int bone, float k) { Bones.L[bone] = Mix(Bones.L[bone], _act.Q[bone], k); Bones.Follow(bone); }

        private void Work(float dt, bool on)
        {
            // Ajoelha, mexe em vaivém enquanto durar e levanta.
            var c = _set["work"]; const float In = 1.3f, Out = 5.2f; _work = Damp(_work, on ? 1 : 0, on ? 9 : 7, dt);
            if (on) { if (_work < 0.05f) _workT = 0.25f; _workT += dt * (_workT < In ? 1.5f : 1); if (_workT > Out) _workT = In + 0.1f; }
            _workBlend ??= new Blend(Bones.Count); _workBlend.Clear(); _workBlend.Add(c, _workT, 1); _workBlend.End();
            for (int i = 0; i < Bones.Count; i++) _low.Q[i] = Mix(_low.Q[i], _workBlend.Q[i], _work); _low.Off += (_workBlend.Off - _low.Off) * _work;
        }
        private Blend _workBlend;

        private void Fall(float dt)
        {
            _deadT += dt; float t = MathF.Min(_deadT * 1.15f, _death.Length); float k = Smooth(0, 0.16f, _deadT); var b = Bones; _act.Clear(); _act.Add(_death, t, 1); _act.End();
            for (int i = 0; i < b.Count; i++) b.L[i] = Mix(_from[i], _act.Q[i], k);
            b.PelvisAt = b.Rest[b.Pelvis] + (_fromOff + (_act.Off - _fromOff) * k) * b.Scale; b.Solve(); Carry();
        }
        private Quaternion[] _from; private Vector3 _fromOff;

        // ---------------------------------------------------------------- braços e arma
        private void Arms(float dt, in MoveState m)
        {
            var b = Bones; float ik = (1 - _actionK) * (1 - _work) * (_r == null ? 0 : 1); var chest = b.G[b.Spine3]; Vector3 neck = b.P[b.Neck], shoulder = b.P[b.Upper[1]];
            float low = 1 - _ready, reload = 0, reach = 0, magK = 0;
            if (_reload >= 0)
            {
                _reload += dt / _reloadLen; if (_reload >= 1) _reload = -1;
                else { float t = _reload; reload = MathF.Pow(MathF.Sin(MathF.Min(1, t * 1.12f) * MathF.PI), 0.6f); reach = Smooth(0.02f, 0.13f, t) * (1 - Smooth(0.76f, 0.92f, t)); magK = Smooth(0.14f, 0.34f, t) - Smooth(0.46f, 0.70f, t); }
            }
            MagOut = magK;
            Hang(b, chest, neck, shoulder, low, reload);
            Butt(dt, chest);
            if (ik > 0.001f)
            {
                // Cotovelos para baixo e para fora, no espaço do peito.
                Vector3 pr = chest * new Vector3(0.75f, -1f, -0.35f), pl = chest * new Vector3(-0.45f, -1f, -0.05f);
                Hand(1, _r, WeaponAt, WeaponTurn, pr, ik, 1);
                if (Shield) { ShieldPose(chest); Hand(0, _grips.Get("shield.l"), ShieldAt, ShieldTurn, chest * new Vector3(-0.8f, -1, 0), 1 - _work, 1); }
                else if (_two && Hold != HoldKind.Knife && Hold != HoldKind.Grenade)
                {
                    Hand(0, _l, WeaponAt, WeaponTurn, pl, ik * (1 - reach), 1);
                    if (reach > 0 && _m != null) { var belt = b.P[b.Pelvis] + b.G[b.Pelvis] * new Vector3(-0.17f, 0.10f, 0.13f); var at = WeaponAt + WeaponTurn * _m.At; at += (belt - at) * magK; _tmp.At = Inv(WeaponTurn) * (at - WeaponAt); _tmp.Turn = _m.Turn; Array.Copy(_m.Fingers, _tmp.Fingers, 15); Hand(0, _tmp, WeaponAt, WeaponTurn, pl, ik * reach, 1); }
                }
                else Hand(0, _l, neck + chest * new Vector3(-0.06f, -0.22f, 0.20f), chest * Euler(-6, 12, 0), pl, ik * (0.35f + 0.65f * _ready), 1);
            }
            if (_actionK > 0.01f || _work > 0.01f) Carry(MathF.Max(_actionK, _work));
            _from ??= new Quaternion[b.Count]; Array.Copy(b.L, _from, b.Count); _fromOff = (b.PelvisAt - b.Rest[b.Pelvis]) * (1 / b.Scale);
        }
        /// <summary>0 a 1: o carregador saiu da arma. Quem desenha esconde ou solta a peça.</summary>
        public float MagOut { get; private set; }
        private readonly Grip _tmp = new Grip();

        private void Hand(int side, Grip g, Vector3 at, Quaternion turn, Vector3 pole, float k, float fingers)
        {
            if (g == null || k <= 0.001f) return;
            var b = Bones; b.Reach(b.Upper[side], b.Lower[side], b.Hand[side], at + turn * g.At, pole, k); b.Wrist(side, turn * g.Turn, k); b.Curl(side, g, k * fingers);
        }

        /// <summary>Onde a arma fica: no ombro e na linha do olho mirando, baixa andando, cruzada correndo.</summary>
        private void Hang(Skeleton b, Quaternion chest, Vector3 neck, Vector3 shoulder, float low, float reload)
        {
            Vector3 eye = b.P[b.Head] + b.G[b.Head] * new Vector3(0, 0.045f, 0.10f), at, rest; Quaternion turn, down;
            switch (Hold)
            {
                case HoldKind.Pistol: at = eye + _aim * new Vector3(0.015f, -0.115f, 0.43f); turn = _aim; rest = neck + chest * new Vector3(0.05f, -0.30f, 0.30f); down = chest * Euler(38, -12, 0); break;
                case HoldKind.Hip: at = neck + chest * new Vector3(0.16f, -0.38f, 0.12f); turn = _aim * Euler(0, 0, 0); rest = at + chest * new Vector3(-0.02f, -0.05f, 0); down = chest * Euler(20, -16, 0); break;
                case HoldKind.Knife: at = neck + chest * new Vector3(0.17f, -0.24f, 0.33f); turn = _aim * Euler(-18, -24, 8); rest = neck + chest * new Vector3(0.24f, -0.42f, 0.22f); down = chest * Euler(10, -20, 10); break;
                case HoldKind.Grenade: at = neck + chest * new Vector3(0.15f, -0.20f, 0.26f); turn = _aim * Euler(-8, -14, 0); rest = neck + chest * new Vector3(0.20f, -0.40f, 0.20f); down = chest * Euler(8, -10, 0); break;
                default: at = eye + _aim * new Vector3(0.066f, -0.182f, 0.130f); turn = _aim; rest = neck + chest * new Vector3(0.085f, -0.33f, 0.20f); down = chest * Euler(34, -34, -10); break;
            }
            if (Shield) { at = neck + _aim * new Vector3(0.20f, -0.10f, 0.42f); turn = _aim; }
            // Correndo a arma atravessa o peito e acompanha o passo.
            float s = _sprintK * low, w = MathF.Sin(_phase * 2 * MathF.PI); if (Hold == HoldKind.Rifle) { rest += chest * new Vector3(0.02f, 0.06f, -0.01f) * s; down = Mix(down, chest * Euler(6, -62, -18), s); }
            rest += chest * new Vector3(w * 0.018f, MathF.Abs(w) * 0.012f, 0) * _move; float k = Smooth(0, 1, low);
            WeaponAt = at + (rest - at) * k; WeaponTurn = Mix(turn, down, k); float away = MathF.Max(_lower, 0);
            WeaponTurn = Norm(WeaponTurn * Euler(-_kick * 2.6f + 42 * away - 14 * reload, 0, 0) * Axis(Fwd, 24 * reload)); WeaponAt += WeaponTurn * new Vector3(0, 0, -_kick * 0.045f) + chest * new Vector3(0, -0.24f * away - 0.05f * reload, -0.04f * away);
            // Mirando, o braço tem que alcançar: puxa a arma para perto se o alvo passar do comprimento.
            var hand = WeaponAt + (_r != null ? WeaponTurn * _r.At : default); float max = (MathF.Sqrt(b.Rest[b.Lower[1]].sqrMagnitude) + MathF.Sqrt(b.Rest[b.Hand[1]].sqrMagnitude)) * 0.96f; var v = hand - shoulder; float l = MathF.Sqrt(v.sqrMagnitude); if (l > max) WeaponAt -= v * ((l - max) / l);
        }
        private void ShieldPose(Quaternion chest)
        {
            var b = Bones; float g = Smooth(0, 1, _guard); Vector3 up = b.P[b.Neck] + new Vector3(-0.06f, -0.22f - 0.06f * _crouchK, 0.40f), down = b.P[b.Neck] + chest * new Vector3(-0.30f, -0.42f, 0.24f);
            ShieldAt = down + (up - down) * g; ShieldTurn = Mix(Yaw(-38) * Pitch(6), Pitch(_pitch * 0.25f), g);
        }
        /// <summary>A arma acompanha a mão direita quando é a mão que manda: golpe, arremesso, queda.</summary>
        private void Carry(float k = 1)
        {
            if (_r == null) return;
            var b = Bones; var t = Norm(b.G[b.Hand[1]] * Inv(_r.Turn)); WeaponAt += (b.P[b.Hand[1]] - t * _r.At - WeaponAt) * k; WeaponTurn = Mix(WeaponTurn, t, k); b.Curl(1, _r, k);
        }
    }
}
