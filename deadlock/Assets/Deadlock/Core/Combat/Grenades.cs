using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    // ---------------------------------------------------------------- cinto e mão

    /// <summary>Quantas de cada tipo o jogador leva e qual está escolhida.</summary>
    public sealed class GrenadeBelt
    {
        public readonly GrenadeCounts Count = new GrenadeCounts(), Used = new GrenadeCounts();
        public GrenadeId Selected = GrenadeId.Frag;

        public GrenadeBelt(GrenadeCounts start = null)
        {
            if (start != null) foreach (var g in Grenades.All) Add(g.Id, start[g.Id]);
            Settle();
        }
        public int Total => Count.Total;
        public bool Empty => Total == 0;

        /// <summary>Guarda até o limite e devolve quantas couberam.</summary>
        public int Add(GrenadeId id, int n)
        {
            int fit = Math.Max(0, Math.Min(Grenades.Get(id).Max - Count[id], n));
            Count[id] += fit;
            return fit;
        }
        /// <summary>Troca o que há no cinto.</summary>
        public void Set(GrenadeCounts n) { Count.Set(n); Settle(); }
        /// <summary>Próximo tipo que ainda existe no cinto.</summary>
        public void Cycle()
        {
            int len = Grenades.All.Count, at = (int)Selected - 1;
            for (int i = 1; i <= len; i++)
            {
                var id = Grenades.All[(at + i) % len].Id;
                if (Count[id] > 0) { Selected = id; return; }
            }
        }
        /// <summary>Gasta a escolhida; a escolha só muda quando o tipo acaba. None se não há.</summary>
        public GrenadeId Take()
        {
            var id = Selected;
            if (Count[id] <= 0) return GrenadeId.None;
            Count[id]--; Used[id]++;
            Settle();
            return id;
        }
        private void Settle() { if (Count[Selected] <= 0) Cycle(); }
    }

    public enum HandPhase { Idle, Pin, Ready, Throw }
    /// <summary>O que aconteceu na mão neste passo.</summary>
    public struct HandTick { public bool Pin; public ThrowKind? Release; public bool Done; }

    /// <summary>Puxar o pino, segurar e arremessar. Lógica pura.</summary>
    public sealed class GrenadeHand
    {
        public HandPhase Phase = HandPhase.Idle;
        public ThrowKind How = ThrowKind.Long;
        /// <summary>Segundos na etapa atual.</summary>
        public float T;
        private bool _quick, _gone;

        public bool Busy => Phase != HandPhase.Idle;
        /// <summary>Arremesso direto, sem esperar botão.</summary>
        public void Hurry() { if (Phase == HandPhase.Idle) _quick = true; }

        public HandTick Update(float dt, bool lng, bool shrt)
        {
            var o = new HandTick();
            T += dt;
            if (_quick) lng = shrt = false;
            if (lng) How = ThrowKind.Long; else if (shrt) How = ThrowKind.Short;
            if (Phase == HandPhase.Idle)
            {
                if (!lng && !shrt && !_quick) return o;
                if (_quick) How = ThrowKind.Long;
                Go(HandPhase.Pin);
                o.Pin = true;
            }
            else if (Phase == HandPhase.Pin) { if (T >= GrenadesRules.PinTime) Go(HandPhase.Ready); }
            if (Phase == HandPhase.Ready && (_quick || (!lng && !shrt))) { _gone = false; Go(HandPhase.Throw); }
            else if (Phase == HandPhase.Throw)
            {
                if (!_gone && T >= GrenadesRules.ReleaseTime) { _gone = true; o.Release = How; }
                if (T >= GrenadesRules.ThrowTime) { Cancel(); o.Done = true; }
            }
            return o;
        }
        /// <summary>Trocar de arma recoloca o pino.</summary>
        public void Cancel() { _quick = false; Go(HandPhase.Idle); }
        private void Go(HandPhase p) { Phase = p; T = 0; }
    }

    // ---------------------------------------------------------------- arremesso, explosão e clarão

    public readonly struct Thrower
    {
        public readonly Vec3 Pos, Vel; public readonly float EyeY, Yaw, Pitch;
        public Thrower(Vec3 pos, float eyeY, float yaw, float pitch, Vec3 vel) { Pos = pos; EyeY = eyeY; Yaw = yaw; Pitch = pitch; Vel = vel; }
    }
    /// <summary>Ponto e velocidade em que a granada sai da mão.</summary>
    public readonly struct LaunchState { public readonly Vec3 P, V; public LaunchState(Vec3 p, Vec3 v) { P = p; V = v; } }
    /// <summary>Alvo em pé: pés e altura.</summary>
    public readonly struct Body { public readonly Vec3 Pos; public readonly float Height; public Body(Vec3 pos, float height) { Pos = pos; Height = height; } }
    /// <summary>Distância até a parte exposta mais próxima (infinita se nenhuma) e quanto do corpo está exposto, 0–1.</summary>
    public readonly struct Exposed { public readonly float Near, Shown; public Exposed(float near, float shown) { Near = near; Shown = shown; } }

    public static class GrenadesRules
    {
        public const float PinTime = 0.32f;
        /// <summary>Do soltar do botão até a granada sair da mão, e até a mão voltar.</summary>
        public const float ReleaseTime = 0.12f;
        public const float ThrowTime = 0.46f;

        public const float GrenadeR = 0.034f;
        public const float ThrowGravity = 11;
        /// <summary>Parte da velocidade do jogador que vai junto.</summary>
        private const float Inherit = 0.6f;
        /// <summary>Telhados e vigas só decorativos para o resto do jogo: seguram granada e fumaça.</summary>
        public const int Shell = G.Shell;
        public const int RestMask = G.GrenadeRest;
        internal const int FlyMask = RestMask | G.Enemy;
        internal const int PuffMask = G.World | G.Door | G.Shell;

        /// <summary>De onde e com que velocidade a granada sai da mão.</summary>
        public static LaunchState Launch(Thrower who, ThrowKind how)
        {
            bool far = how == ThrowKind.Long;
            float speed = far ? 16.5f : 6.8f, lift = far ? 0.13f : 0.24f, drop = far ? 0.06f : 0.45f;
            // Mirar reto ainda faz um arco; mirando para cima ou para baixo o ajuste some.
            float pitch = Math.Min(1.5f, who.Pitch + lift * MathF.Cos(who.Pitch));
            float cp = MathF.Cos(pitch), sy = MathF.Sin(who.Yaw), cy = MathF.Cos(who.Yaw);
            return new LaunchState(
                new Vec3(who.Pos.X - sy * 0.3f + cy * 0.16f, who.EyeY - drop, who.Pos.Z - cy * 0.3f - sy * 0.16f),
                new Vec3(-sy * cp * speed, MathF.Sin(pitch) * speed, -cy * cp * speed) + who.Vel * Inherit);
        }

        private const float Lethal = 1.3f, BlastFull = 280;
        /// <summary>O jogador sente menos a própria granada: a três metros, sobrevive ferido.</summary>
        public const float SelfBlast = 0.55f;

        public static float BlastDamage(float dist) => BlastDamage(dist, ShockRules.FragBlast);
        public static float BlastDamage(float dist, Blast b)
        {
            if (dist >= b.Radius) return 0;
            float k = Math.Min(1, (b.Radius - dist) / (b.Radius - Lethal));
            return BlastFull * b.Power * k * k;
        }

        private static readonly float[] Parts = { 0.15f, 0.55f, 0.92f };
        private static readonly float[] ShownBy = { 0, 0.55f, 0.85f, 1 };

        /// <summary>Quanto do corpo a explosão enxerga, 0–1, e a distância até a parte exposta mais próxima.</summary>
        public static Exposed Exposure(IPhysicsWorld phys, Vec3 at, Body b)
        {
            float near = float.PositiveInfinity; int shown = 0;
            foreach (float k in Parts)
            {
                var p = new Vec3(b.Pos.X, b.Pos.Y + b.Height * k, b.Pos.Z);
                if (!phys.Clear(at, p, G.Sight)) continue;
                shown++;
                near = Math.Min(near, Vec3.Distance(p, at));
            }
            return new Exposed(near, ShownBy[shown]);
        }
        /// <summary>Dano da explosão em um corpo: vale a parte exposta mais próxima, e cobertura parcial reduz.</summary>
        public static float BlastOn(IPhysicsWorld phys, Vec3 at, Body b)
        {
            var e = Exposure(phys, at, b);
            return BlastDamage(e.Near) * e.Shown;
        }

        /// <summary>0–1. facing é o cosseno entre o olhar e a direção do clarão.</summary>
        public static float FlashStrength(float dist, float facing)
        {
            float r = Grenades.Get(GrenadeId.Flash).Radius;
            if (dist >= r) return 0;
            float far = Math.Min(1, (r - dist) / (r - 5));
            // Cheio até uns 50° do centro da visão; de costas sobra só o reflexo.
            float k = Mathx.Clamp01((facing + 0.15f) / 0.8f);
            return far * (0.12f + 0.88f * k * k * (3 - 2 * k));
        }
        public static float Facing(float yaw, float pitch, Vec3 eye, Vec3 at)
        {
            var d = at - eye;
            float l = d.Length, cp = MathF.Cos(pitch);
            if (l == 0) l = 1;
            return (-MathF.Sin(yaw) * cp * d.X + MathF.Sin(pitch) * d.Y - MathF.Cos(yaw) * cp * d.Z) / l;
        }
        /// <summary>Segundos que um inimigo fica sem atirar nem mirar.</summary>
        public static float StunSeconds(float strength) => strength < 0.2f ? 0 : 2 + 2 * strength;
        /// <summary>Segundos até a visão do jogador voltar por completo.</summary>
        public static float BlindSeconds(float strength) => strength < 0.04f ? 0 : 0.5f + (Grenades.Get(GrenadeId.Flash).Duration - 0.5f) * strength;
        /// <summary>Cobertura da tela, 0–1, t segundos após o clarão. Só desce: nunca pisca.</summary>
        public static float Blindness(float t, float strength)
        {
            float total = BlindSeconds(strength);
            if (t < 0 || t >= total) return 0;
            float hold = total * 0.35f * strength, k = Math.Max(0, (t - hold) / (total - hold));
            return Math.Min(1, 0.35f + strength) * MathF.Pow(1 - k, 1.6f);
        }

        /// <summary>Grade que a fumaça preenche: células em x e z, e em y.</summary>
        public const int SmokeN = 13, SmokeNy = 7;
        public const float SmokeRadius = 4;
        public const float SmokeCell = 2 * SmokeRadius / (SmokeN - 1);
        /// <summary>A nuvem é mais baixa que larga.</summary>
        public const float SmokeSquash = 1.35f;
        /// <summary>Altura da primeira camada acima do piso.</summary>
        public const float SmokeBase = 0.12f;
    }

    public sealed class LiveGrenade
    {
        public readonly int Uid; public readonly GrenadeId Id;
        public Vec3 Pos;
        /// <summary>Posição no passo anterior, para o desenho interpolar.</summary>
        public Vec3 Prev;
        public Vec3 Vel;
        /// <summary>Normal do último apoio; zero enquanto voa.</summary>
        public Vec3 Floor;
        /// <summary>Último ponto em que tocou algo dentro da fase.</summary>
        public Vec3 Safe;
        public float Fuse, Age; public bool Resting;
        public LiveGrenade(int uid, GrenadeId id) { Uid = uid; Id = id; }
    }

    // ---------------------------------------------------------------- fumaça

    public sealed class SmokeCloud
    {
        private const int N = GrenadesRules.SmokeN, Ny = GrenadesRules.SmokeNy;
        private const float Base = GrenadesRules.SmokeBase;
        private readonly float R;
        /// <summary>Lado de cada célula da grade.</summary>
        public readonly float Cell;
        /// <summary>Altura do centro acima do piso.</summary>
        private readonly float Rise;
        /// <summary>Quanto a fumaça anda dobrando esquinas, em células.</summary>
        private const int Reach = (int)(1.75f * GrenadesRules.SmokeRadius / GrenadesRules.SmokeCell);
        private const float Step = 0.3f;
        private readonly float Fade;
        /// <summary>De extintor, e não de granada.</summary>
        public readonly bool Powder;

        public readonly int Uid;
        public float Age;
        /// <summary>255 onde a fumaça chega: ela contorna caixas e passa por portas, mas não atravessa parede. Índice: x + N * (y + Ny * z).</summary>
        public readonly byte[] Cells = new byte[N * Ny * N];
        public readonly Vec3 C;
        /// <summary>Piso em volta: em cima de uma caixa, a fumaça também desce.</summary>
        public readonly Vec3 At;
        public readonly float Life;

        /// <param name="scale">Tamanho; 1 é a granada de fumaça.</param>
        /// <param name="life">Segundos que dura; 0 é a da granada.</param>
        public SmokeCloud(int uid, Vec3 from, IPhysicsWorld phys, float scale = 1, float life = 0)
        {
            Uid = uid; Powder = life > 0; R = GrenadesRules.SmokeRadius * scale; Cell = GrenadesRules.SmokeCell * scale; Rise = scale; Life = Powder ? life : Grenades.Get(GrenadeId.Smoke).Duration; Fade = MathF.Min(2.5f, Life * 0.45f);
            const int puff = GrenadesRules.PuffMask;
            float low = from.Y;
            var near = new Vec3(from.X, from.Y + 0.1f, from.Z);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vec3(from.X + (i % 2 != 0 ? 0 : 1.2f * (i - 1)), from.Y + 0.1f, from.Z + (i % 2 != 0 ? 1.2f * (i - 2) : 0));
                if (phys.Clear(near, p, puff) && phys.Raycast(p, new Vec3(0, -1, 0), 1.9f, puff, out var hit)) low = Math.Min(low, from.Y + 0.13f - hit.Dist);
            }
            At = new Vec3(from.X, low, from.Z);
            C = new Vec3(At.X, At.Y + Rise, At.Z);
            const int mid = (N - 1) / 2;
            var far = new byte[Cells.Length];
            for (int i = 0; i < far.Length; i++) far[i] = 255;
            Vec3 P(int i, int j, int k) => new Vec3(At.X + (i - mid) * Cell, At.Y + Base + j * Cell, At.Z + (k - mid) * Cell);
            // Encostada num degrau, a primeira camada pode cair dentro do sólido.
            int start = Math.Max(0, (int)MathF.Ceiling((from.Y - At.Y - Base) / Cell));
            for (int i = 0; i < 2 && !phys.Clear(P(mid, start, mid), P(mid, start, mid) + new Vec3(0, 0.05f, 0), puff); i++) start++;
            var queue = new int[Cells.Length];
            int tail = 0;
            queue[tail++] = mid + N * (start + Ny * mid);
            far[queue[0]] = 0;
            for (int head = 0; head < tail; head++)
            {
                int o = queue[head], i = o % N, j = o / N % Ny, k = o / (N * Ny), d = far[o];
                Cells[o] = 255;
                if (d >= Reach) continue;
                for (int s = 0; s < 6; s++)
                {
                    int sign = s % 2 == 0 ? 1 : -1, a = i + (s < 2 ? sign : 0), b = j + (s == 2 || s == 3 ? sign : 0), c = k + (s > 3 ? sign : 0);
                    if (a < 0 || b < 0 || c < 0 || a >= N || b >= Ny || c >= N) continue;
                    int t = a + N * (b + Ny * c);
                    if (far[t] < 255 || From(P(a, b, c)) > R + Cell || !phys.Clear(P(i, j, k), P(a, b, c), puff)) continue;
                    far[t] = (byte)(d + 1);
                    queue[tail++] = t;
                }
            }
        }

        public bool Done => Age >= Life;
        /// <summary>Começa a sumir já, para dar lugar a outra.</summary>
        internal void Hurry() => Age = MathF.Max(Age, Life - Fade);
        /// <summary>Abre rápido e continua inchando devagar.</summary>
        public float Radius => R * (1 - 0.88f * MathF.Exp(-Age * 2.6f));
        public float Density => Math.Min(1, Age * 4) * Mathx.Clamp01((Life - Age) / Fade);
        private float From(Vec3 p) => Mathx.Hypot(p.X - C.X, (p.Y - C.Y) * GrenadesRules.SmokeSquash, p.Z - C.Z);

        public float Sample(float x, float y, float z) => Sample(new Vec3(x, y, z));
        /// <summary>0–1 em um ponto, com a borda macia.</summary>
        public float Sample(Vec3 p)
        {
            float r = Radius, d = From(p);
            if (d >= r) return 0;
            int i = Near((p.X - At.X) / Cell) + (N - 1) / 2, j = Math.Max(0, Near((p.Y - At.Y - Base) / Cell)), k = Near((p.Z - At.Z) / Cell) + (N - 1) / 2;
            if (p.Y < At.Y - 0.3f || j >= Ny || Cells[i + N * (j + Ny * k)] == 0) return 0;
            return Math.Min(1, (r - d) / (r * 0.3f)) * Density;
        }
        private static int Near(float v) => (int)MathF.Floor(v + 0.5f);

        /// <summary>Metros equivalentes de fumaça cheia entre dois pontos.</summary>
        public float Thickness(Vec3 a, Vec3 b)
        {
            var d = b - a;
            float len = d.Length, r = Radius;
            if (len < 1e-4f) return 0;
            Vec3 u = d * (1 / len), o = a - C;
            float m = Vec3.Dot(o, u), q = m * m - (o.LengthSq - r * r);
            if (q <= 0) return 0;
            float s = MathF.Sqrt(q), t0 = Math.Max(0, -m - s), t1 = Math.Min(len, -m + s);
            if (t1 <= t0) return 0;
            int n = (int)MathF.Ceiling((t1 - t0) / Step);
            float w = (t1 - t0) / n, sum = 0;
            for (int i = 0; i < n; i++) sum += Sample(a + u * (t0 + (i + 0.5f) * w)) * w;
            return sum;
        }
    }

    // ---------------------------------------------------------------- granadas da fase

    /// <summary>Granadas em voo e nuvens de fumaça. Passo fixo, sem sorteio: a mesma entrada dá sempre o mesmo resultado.</summary>
    public sealed class GrenadeSystem
    {
        private const float Ball = GrenadesRules.GrenadeR, Bounce = 0.42f, Grip = 0.76f, Flesh = 0.12f, Roll = 5.5f, Skin = 0.002f;
        private const float Danger = 7.5f;
        /// <summary>Tempo até alguém entender o que caiu ao lado.</summary>
        private const float Notice = 0.3f;
        /// <summary>Metros de fumaça cheia que bastam para esconder alguém.</summary>
        private const float Opaque = 1.3f;
        private const int Fly = GrenadesRules.FlyMask, Rest = GrenadesRules.RestMask;
        private static readonly Vec3 Down = new Vec3(0, -1, 0);

        public readonly List<LiveGrenade> Live = new List<LiveGrenade>();
        public readonly List<SmokeCloud> Clouds = new List<SmokeCloud>();
        private readonly List<SimEvent> _out = new List<SimEvent>();
        private readonly IPhysicsWorld _phys;
        private readonly ISphereCaster _sweep;
        private readonly Vec3 _min, _max;
        private int _next = 1;

        public GrenadeSystem(IPhysicsWorld phys, LevelDef level)
        {
            _phys = phys; _sweep = phys as ISphereCaster ?? throw new ArgumentException("A física precisa implementar ISphereCaster", nameof(phys));
            _min = level.BoundsMin; _max = level.BoundsMax;
            foreach (var s in level.Solids)
            {
                if (s.Collider != SolidCollider.None || !s.Visible || s.P.Y < 2.5f || s.S.X * s.S.Z < 6) continue;
                var tag = ColliderTag.Default;
                tag.Surface = PhysicsRules.SurfaceOf(s.Mat);
                PhysicsRules.Euler(s.Rx, s.Ry, s.Rz, out float qx, out float qy, out float qz, out float qw);
                phys.CreateBox(s.P, s.S, qx, qy, qz, qw, G.Shell, tag);
            }
        }

        /// <summary>eye é o centro de quem arremessa: a mão nunca começa do outro lado de uma parede.</summary>
        public LiveGrenade Throw(GrenadeId id, Vec3 eye, Vec3 p, Vec3 v)
        {
            var d = p - eye;
            float l = d.Length, k = 1;
            if (l > 1e-4f && _phys.Raycast(eye, d * (1 / l), l + Ball * 2, Rest, out var hit)) k = Math.Min(1, Math.Max(0, hit.Dist - Ball * 2) / l);
            var pos = eye + d * k;
            var g = new LiveGrenade(_next++, id) { Pos = pos, Prev = pos, Vel = v, Safe = eye, Fuse = Grenades.Get(id).Fuse };
            Live.Add(g);
            return g;
        }

        /// <summary>Nuvens de extintor ao mesmo tempo: o desenho comporta quatro com as de granada.</summary>
        public const int PowderMax = 3;
        /// <summary>Pó ou gás de extintor. A nuvem mais velha sai para dar lugar.</summary>
        public void Powder(Vec3 at, float scale, float life)
        {
            SmokeCloud old = null; int n = 0;
            foreach (var c in Clouds) if (c.Powder && c.Age < c.Life * 0.55f) { n++; if (old == null || c.Age > old.Age) old = c; }
            if (n >= PowderMax) old.Hurry();
            Clouds.Add(new SmokeCloud(_next++, at, _phys, scale, life));
        }

        /// <summary>Avança um passo. A lista devolvida (GrenadeBounce e GrenadeBurst) é reaproveitada no seguinte.</summary>
        public IReadOnlyList<SimEvent> Update(float dt)
        {
            _out.Clear();
            for (int i = Clouds.Count - 1; i >= 0; i--) { Clouds[i].Age += dt; if (Clouds[i].Done) Clouds.RemoveAt(i); }
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var g = Live[i];
                g.Prev = g.Pos;
                g.Age += dt; g.Fuse -= dt;
                if (!g.Resting) Move(g, dt);
                if (g.Fuse > 0 && !(g.Id == GrenadeId.Smoke && g.Resting)) continue;
                Live.RemoveAt(i);
                if (g.Id == GrenadeId.Smoke) Clouds.Add(new SmokeCloud(g.Uid, g.Pos, _phys));
                _out.Add(new GrenadeBurst { Id = g.Id, Uid = g.Uid, P = Lifted(g), N = g.Floor });
            }
            return _out;
        }

        /// <summary>Ponto do estouro um pouco acima do apoio, para o piso não fazer sombra sobre os alvos.</summary>
        private Vec3 Lifted(LiveGrenade g)
        {
            if (g.Floor.Equals(Vec3.Zero)) return g.Pos;
            float up = _phys.Raycast(g.Pos, g.Floor, 0.3f, G.Sight, out var hit) ? hit.Dist * 0.5f : 0.2f;
            return g.Pos + g.Floor * up;
        }

        /// <summary>Varre a esfera pelo passo inteiro: não atravessa parede fina em velocidade nenhuma.</summary>
        private void Move(LiveGrenade g, float dt)
        {
            g.Vel.Y -= GrenadesRules.ThrowGravity * dt;
            float left = dt; bool touched = false;
            for (int i = 0; i < 4 && left > 1e-6f; i++)
            {
                Vec3 v = g.Vel;
                float sp = v.Length;
                if (sp < 1e-5f) break;
                bool hit = _sweep.SphereCast(g.Pos, Ball, v * (1 / sp), sp * left, Fly, out var h);
                float dist = h.Dist; Vec3 n = h.Normal;
                g.Pos += v * (hit ? Math.Max(0, dist - Skin) / sp : left);
                if (!hit) break;
                left -= Math.Max(dist / sp, 1e-5f);
                float vn = Vec3.Dot(v, n);
                if (vn >= 0) continue;
                bool flesh = h.Tag.Kind == HitKind.Enemy, rolling = -vn < 0.9f && n.Y > 0.5f;
                float e = rolling ? 0 : flesh ? Flesh : Bounce, k = rolling ? 1 : flesh ? 0.35f : Grip;
                g.Vel = (v - n * vn) * k - n * (vn * e);
                touched = true;
                if (!flesh) { g.Floor = n; g.Safe = g.Pos; }
                if (-vn > 0.9f) _out.Add(new GrenadeBounce { Id = g.Id, Uid = g.Uid, P = g.Pos, Speed = -vn, Surface = h.Tag.Surface });
            }
            if (!touched) g.Floor = Vec3.Zero;
            else if (g.Floor.Y > 0.5f)
            {
                float sp = g.Vel.Length;
                g.Vel *= Math.Max(0, sp - Roll * dt) / (sp > 0 ? sp : 1);
                if (sp < 0.3f) { g.Vel = Vec3.Zero; g.Resting = true; }
            }
            Contain(g);
        }

        /// <summary>O fim do piso funciona como parede invisível; se ainda assim cair no vazio, para no último apoio.</summary>
        private void Contain(LiveGrenade g)
        {
            if (!Ground(g.Pos, out _))
            {
                if (Ground(g.Prev, out _)) { g.Pos.X = g.Prev.X; g.Pos.Z = g.Prev.Z; g.Vel.X *= -0.3f; g.Vel.Z *= -0.3f; }
                else if (g.Pos.Y < _min.Y - 1)
                {
                    g.Pos = g.Safe;
                    if (Ground(g.Pos, out float below)) g.Pos.Y -= below - Ball;
                    g.Prev = g.Pos;
                    g.Vel = Vec3.Zero; g.Floor = Vec3.Up;
                    g.Resting = true;
                    return;
                }
            }
            if (g.Pos.X < _min.X || g.Pos.X > _max.X) { g.Pos.X = Mathx.Clamp(g.Pos.X, _min.X, _max.X); g.Vel.X *= -Bounce; }
            if (g.Pos.Z < _min.Z || g.Pos.Z > _max.Z) { g.Pos.Z = Mathx.Clamp(g.Pos.Z, _min.Z, _max.Z); g.Vel.Z *= -Bounce; }
        }
        private bool Ground(Vec3 p, out float dist) { bool hit = _phys.Raycast(p, Down, 60, Rest, out var h); dist = h.Dist; return hit; }

        /// <summary>Fumaça bastante para esconder um do outro; vale igual nos dois sentidos.</summary>
        public bool BlocksSight(Vec3 a, Vec3 b)
        {
            float sum = 0;
            for (int i = 0; i < Clouds.Count; i++) { sum += Clouds[i].Thickness(a, b); if (sum >= Opaque) return true; }
            return false;
        }
        /// <summary>Há linha limpa, sem parede nem fumaça.</summary>
        public bool Sees(Vec3 a, Vec3 b) => _phys.Clear(a, b, G.Sight) && !BlocksSight(a, b);

        /// <summary>Explosiva por perto que estes olhos enxergam; harms diz se ela fere quem olha.</summary>
        public LiveGrenade Threat(Vec3 eye, Func<LiveGrenade, bool> harms = null)
        {
            for (int i = 0; i < Live.Count; i++)
            {
                var g = Live[i];
                if (g.Id == GrenadeId.Frag && (harms == null || harms(g)) && g.Age > Notice && Vec3.Distance(g.Pos, eye) < Danger && Sees(eye, g.Pos)) return g;
            }
            return null;
        }
    }
}
