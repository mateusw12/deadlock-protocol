using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Ficha de um extintor.</summary>
    public sealed class CanisterDef
    {
        /// <summary>Dano que aguenta antes de estourar e segundos de carga, pelo furo ou pela mangueira.</summary>
        public float Health, Seconds;
        /// <summary>Tamanho e duração de cada nuvem; tamanho 1 é a da granada de fumaça.</summary>
        public float Cloud, Linger;
        /// <summary>Força do jato, em newtons.</summary>
        public float Thrust;
        /// <summary>Gás carbônico: névoa rente ao chão, e o frio embaça a vista de quem está perto.</summary>
        public bool Cold;

        private static readonly Dictionary<string, CanisterDef> All = new Dictionary<string, CanisterDef>
        {
            ["fire_extinguisher"] = new CanisterDef { Health = 65, Seconds = 6, Cloud = 0.62f, Linger = 6, Thrust = 60 },
            ["extinguisher_co2"] = new CanisterDef { Health = 85, Seconds = 5, Cloud = 0.42f, Linger = 3.5f, Thrust = 260, Cold = true },
            ["extinguisher_old"] = new CanisterDef { Health = 32, Seconds = 3, Cloud = 0.45f, Linger = 5, Thrust = 30 },
        };
        /// <summary>Nulo: não é extintor.</summary>
        public static CanisterDef Get(string prop) => All.TryGetValue(prop, out var d) ? d : null;
        public static IEnumerable<string> Ids => All.Keys;
    }

    /// <summary>Extintor da fase: a carga que resta e o furo, se houver.</summary>
    public sealed class Canister
    {
        public int Prop { get; internal set; }
        public CanisterDef Def { get; internal set; }
        /// <summary>Segundos de carga que restam.</summary>
        public float Charge { get; internal set; }
        /// <summary>Quanto do destravar já foi, de 0 a 1: puxar o pino e pegar a mangueira. Depois de 1 não trava mais.</summary>
        public float Open { get; internal set; }
        /// <summary>Soltando pó ou gás neste passo, por onde e para onde.</summary>
        public bool Venting { get; internal set; }
        public Vec3 At { get; internal set; }
        public Vec3 Way { get; internal set; }
        internal float Left, Fuse = -1, Puff, Hiss;
        internal bool Pierced, Burst, Hosed;
        /// <summary>Furo e saída do jato no espaço do cilindro.</summary>
        internal Vec3 Hole, Out;
        internal Author By;
    }

    public sealed partial class Fixtures
    {
        /// <summary>Segundos entre nuvens, e a velocidade em que o jato já não empurra, em m/s.</summary>
        private const float PuffEvery = 1.6f, TopSpeed = 7, PuffFar = 3.2f;
        internal const float HissEvery = 0.8f;
        public readonly List<Canister> Canisters = new List<Canister>();
        /// <summary>Nuvem nova no lugar: quem cuida das nuvens é a simulação.</summary>
        internal Action<Vec3, Canister> Puff;
        internal readonly List<Canister> Bursts = new List<Canister>();

        public Canister CanisterOf(int prop) { foreach (var c in Canisters) if (c.Prop == prop && !c.Burst) return c; return null; }

        /// <summary>Furo de bala: solta a carga por ali. Dano demais, e o cilindro estoura.</summary>
        private void Pierce(Canister c, Vec3 at, Vec3 d, float power, Author by)
        {
            if (Mirror || c.Fuse >= 0) return;
            c.By = by; c.Left -= power;
            if (c.Charge <= 0) return;
            // Vazio não tem pressão para estourar.
            if (c.Left <= 0) { c.Fuse = 0.03f; return; }
            if (c.Pierced) return;
            var p = _phys.GetPose(LooseOf(c.Prop).Body); c.Pierced = true;
            c.Hole = Unturn(p, at - p.Pos); c.Out = Unturn(p, d * -1);
            _emit(new CanisterLeak { Prop = c.Prop, P = at, Cold = c.Def.Cold });
        }

        /// <summary>Pancada forte: o cilindro velho não aguenta.</summary>
        internal void Dent(LooseItem o, float speed, Author by)
        {
            var c = CanisterOf(o.Prop);
            if (c == null || Mirror || c.Fuse >= 0 || c.Charge <= 0) return;
            c.By = by; c.Left -= speed * 3.4f;
            if (c.Left <= 0) c.Fuse = 0;
        }

        /// <summary>Jato pela mangueira, nas mãos de alguém. Falso quando a carga acabou.</summary>
        internal bool Vent(Canister c, Vec3 at, Vec3 way, float dt, Author by)
        {
            if (c.Charge <= 0 || c.Fuse >= 0) return false;
            c.Charge = MathF.Max(0, c.Charge - dt); c.Venting = c.Hosed = true; c.At = at; c.Way = way; c.By = by;
            Hissing(c, dt);
            if ((c.Puff -= dt) <= 0) { c.Puff = PuffEvery * 0.6f; Puff?.Invoke(at + way * (_phys.Raycast(at, way, PuffFar, G.Sight, out var wall) ? MathF.Max(0, wall.Dist - 0.3f) : PuffFar), c); }
            return true;
        }
        private void Hissing(Canister c, float dt) { if ((c.Hiss -= dt) > 0) return; c.Hiss = HissEvery; _emit(new CanisterHiss { Prop = c.Prop, P = c.At, Left = c.Charge / c.Def.Seconds, Cold = c.Def.Cold }); }

        private void Leaks(float dt)
        {
            Bursts.Clear();
            for (int i = Canisters.Count - 1; i >= 0; i--)
            {
                var c = Canisters[i]; var o = LooseOf(c.Prop);
                if (o == null) { Canisters.RemoveAt(i); continue; }
                if (c.Fuse >= 0)
                {
                    if ((c.Fuse -= dt) > 0) continue;
                    c.Burst = true; c.Venting = false; c.At = _phys.GetPose(o.Body).Pos; Drop(o); Sweep(); Canisters.RemoveAt(i); Bursts.Add(c);
                    _emit(new PropGone { Prop = c.Prop });
                    continue;
                }
                if (!c.Pierced) { continue; }
                c.Venting = c.Charge > 0;
                if (!c.Venting) continue;
                var p = _phys.GetPose(o.Body); float full = c.Charge / c.Def.Seconds; c.Charge = MathF.Max(0, c.Charge - dt);
                c.At = p.Pos + Turned(p, c.Hole); c.Way = Turned(p, c.Out).Normalized;
                Hissing(c, dt);
                if ((c.Puff -= dt) <= 0) { c.Puff = PuffEvery; Puff?.Invoke(c.At, c); }
                if (o.Held) continue;
                // O jato empurra o cilindro para o lado oposto e o faz girar; um pouco para cima, para não cravar no piso.
                float push = c.Def.Thrust * MathF.Sqrt(full) * MathF.Max(0, 1 - p.Vel.Length / TopSpeed) * dt; Vec3 to = c.Way * -push; to.Y = MathF.Max(to.Y, 0) * 0.5f + push * 0.12f;
                _phys.Impulse(o.Body, to, p.Pos + (c.At - p.Pos) * 0.2f); o.Moving = true; o.Quiet = 0;
            }
        }

        private static Vec3 Turned(in BodyPose p, Vec3 v) { var u = new Vec3(p.Qx, p.Qy, p.Qz); Vec3 t = Vec3.Cross(u, v) * 2; return v + t * p.Qw + Vec3.Cross(u, t); }
        private static Vec3 Unturn(in BodyPose p, Vec3 v) { var u = new Vec3(-p.Qx, -p.Qy, -p.Qz); Vec3 t = Vec3.Cross(u, v) * 2; return v + t * p.Qw + Vec3.Cross(u, t); }
    }

    public partial class Simulation
    {
        /// <summary>Estouro de pressão, sem fogo: até uns 60 de dano em 3 m.</summary>
        private static readonly Blast CanisterBlast = new Blast(3, 0.215f);
        /// <summary>Alcance e abertura do jato, e quanto cada passo dele cega.</summary>
        private const float SprayReach = 4, SprayArc = 0.86f, SprayBlind = 1.1f, ColdReach = 2.4f, PuffNoise = 14;

        /// <summary>Segundos para destravar o extintor, e em que ponto o pino sai.</summary>
        public const float PinTime = 1.2f, PinOut = 0.4f;

        /// <summary>Na primeira vez, o pino sai e a mão pega a mangueira; largar o botão antes do fim recomeça.</summary>
        private bool Unpin(Human h, Canister can, float dt)
        {
            if (can.Open >= 1 || can.Charge <= 0) return true;
            float was = can.Open; can.Open = MathF.Min(1, was + dt / PinTime);
            if (was < PinOut && can.Open >= PinOut) h.Emit(new CanisterPin { Prop = can.Prop });
            return false;
        }

        private void Spray(Human h, Carried c, Canister can, float dt)
        {
            if (!Unpin(h, can, dt)) return;
            var p = h.Player; Axes(p, out Vec3 f, out Vec3 r, out _); Vec3 at = p.Eye + f * 0.55f + r * 0.12f + new Vec3(0, -0.22f, 0);
            if (!Fixtures.Vent(can, at, f, dt, new Author(h.Me, CauseId.Thing))) return;
            h.Me.Safe = false;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Stunned > SprayBlind * 0.5f || !Harms(h.Me, e.Team)) continue;
                var head = new Vec3(e.Pos.X, e.EyeY, e.Pos.Z); Vec3 d = head - p.Eye; float l = d.Length;
                if (l > SprayReach || l > 0 && Vec3.Dot(d * (1 / l), f) < SprayArc || !Phys.Clear(p.Eye, head, G.Sight)) continue;
                e.Stun(SprayBlind); Emit(new EnemyStunned { Id = e.Id, Seconds = SprayBlind });
            }
            foreach (var o in Humans)
            {
                if (o == h || !o.Player.Alive || !Harms(h.Me, o.Me.Team)) continue;
                Vec3 d = o.Player.Eye - p.Eye; float l = d.Length;
                if (can.Hiss == Fixtures.HissEvery && l < SprayReach && l > 0 && Vec3.Dot(d * (1 / l), f) > SprayArc && Phys.Clear(p.Eye, o.Player.Eye, G.Sight)) o.Emit(new Flashed { Strength = 0.4f });
            }
        }

        private void PuffCloud(Vec3 at, Canister c)
        {
            Grenades.Powder(at, c.Def.Cloud, c.Def.Linger);
            Noise(c.By.Who ?? Me, PuffNoise, at);
            if (!c.Def.Cold) return;
            foreach (var h in Humans) if (h.Player.Alive && h.Carry?.Prop != c.Prop && Vec3.Distance(h.Player.Eye, at) < ColdReach) h.Emit(new Shocked { Strength = 0.14f, From = at });
        }

        private void CanisterBursts()
        {
            for (int i = 0; i < Fixtures.Bursts.Count; i++)
            {
                var c = Fixtures.Bursts[i]; var by = new Author(c.By.Who ?? Me, CauseId.Thing);
                Emit(new CanisterBurst { Prop = c.Prop, P = c.At, Cold = c.Def.Cold });
                Fixtures.Blast(c.At, by, 0.38f); Hit(c.At, by, CanisterBlast);
                Noise(by.Who, float.PositiveInfinity, c.At, 1.1f);
                Grenades.Powder(c.At, c.Def.Cloud * 1.15f, c.Def.Linger);
            }
        }
    }
}
