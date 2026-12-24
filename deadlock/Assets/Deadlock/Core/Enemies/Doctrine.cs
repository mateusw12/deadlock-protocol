using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Lugar que se pretende atingir e com quê.</summary>
    public readonly struct Lob
    {
        public readonly GrenadeId Id; public readonly Vec3 At;
        public Lob(GrenadeId id, Vec3 at) { Id = id; At = at; }
    }

    public readonly struct Foe
    {
        public readonly Vec3 Pos; public readonly float EyeY;
        public Foe(Vec3 pos, float eyeY) { Pos = pos; EyeY = eyeY; }
        public Vec3 Eye => new Vec3(Pos.X, EyeY, Pos.Z);
    }

    public struct Stand
    {
        public Vec3 Me;
        public Foe Target;
        /// <summary>Outros adversários de quem é bom se esconder.</summary>
        public List<Foe> Others;
        /// <summary>Aliados na mesma briga: ficam espalhados e em ângulos diferentes.</summary>
        public List<Vec3> Mates;
        /// <summary>Distância preferida.</summary>
        public float Near, Far;
        /// <summary>Quanto pode andar.</summary>
        public float Reach;
    }

    /// <summary>Contas de quem luta em equipe; o tipo Doctrine fica em Contracts.</summary>
    public static class DoctrineRules
    {
        /// <summary>Altura do peito e dos olhos de quem está de pé.</summary>
        private const float Chest = 1f, Eyes = 1.55f;
        private const float MaxThrow = 17f;

        /// <summary>Ajuste de quem luta por conta própria: o mesmo repertório, usado do jeito de cada um.</summary>
        public static Doctrine Own(Doctrine k, Temper who)
        {
            var o = k.Clone(); o.Radio = 15; o.Siege = o.Regroup = false;
            switch (who)
            {
                // Avança ferido e não perde tempo atirando em quem sumiu.
                case Temper.Hunter: o.Caution = 0.3f; o.Suppress *= 0.6f; break;
                case Temper.Sneak: o.Caution = 0.6f; o.Suppress *= 0.5f; o.NadeFrag = 0; o.NadeFlash++; break;
                case Temper.Guard: o.Caution = 0.85f; o.Suppress *= 1.5f; o.NadeFlash = 0; o.NadeSmoke++; break;
                case Temper.Buddy: o.Caution = 0.5f; o.Suppress *= 1.4f; o.NadeFrag++; break;
            }
            return o;
        }

        private static Vec3 High(Vec3 p, float y) => new Vec3(p.X, p.Y + y, p.Z);

        /// <summary>Velocidade para a granada sair de <paramref name="from"/> e cair em <paramref name="to"/> em até <paramref name="limit"/> segundos, ou nulo se algo barra o arco.</summary>
        public static Vec3? Arc(IPhysicsWorld phys, Vec3 from, Vec3 to, float limit)
        {
            float g = GrenadesRules.ThrowGravity;
            float d = Vec3.Flat(from, to), dy = to.Y - from.Y;
            for (int k = 0; k < 2; k++)
            {
                float t = k == 0 ? 0.35f + d * 0.045f : 0.6f + d * 0.06f;
                var v = new Vec3((to.X - from.X) / t, dy / t + g * t / 2, (to.Z - from.Z) / t);
                if (t > limit || v.Length > MaxThrow) continue;
                Vec3 a = from;
                bool open = true;
                for (int i = 1; i <= 10 && open; i++)
                {
                    // Para um pouco antes do fim: o próprio piso não conta.
                    float s = t * i / 10.5f;
                    var b = new Vec3(from.X + v.X * s, from.Y + v.Y * s - g * s * s / 2, from.Z + v.Z * s);
                    open = phys.Clear(a, b, G.GrenadeRest);
                    a = b;
                }
                if (open) return v;
            }
            return null;
        }

        /// <summary>Posição de tiro: vê o alvo, com o peito protegido, longe dos outros adversários e abrindo ângulo com os aliados.</summary>
        public static Vec3? FightingSpot(NavGrid nav, IPhysicsWorld phys, Rng rng, in Stand s)
        {
            Vec3 me = s.Me, eye = s.Target.Eye;
            Vec3? best = null;
            float top = float.NegativeInfinity;
            for (int i = 0; i < 12; i++)
            {
                float a = rng.Range(0, Mathx.Pi * 2), k = i > 0 ? s.Reach * (float)Math.Sqrt(rng.Next()) : 0;
                int n = nav.Nearest(me.X + MathF.Cos(a) * k, me.Y, me.Z + MathF.Sin(a) * k, 1f);
                if (n < 0) continue;
                Vec3 p = nav.Point(n);
                float d = Vec3.Flat(p, s.Target.Pos);
                if (!phys.Clear(High(p, Eyes), eye, G.Sight)) continue;
                float score = rng.Range(0, 1.5f) - Vec3.Flat(p, me) * 0.2f - MathF.Max(0, s.Near - d) * 0.6f - MathF.Max(0, d - s.Far) * 0.6f;
                if (!phys.Clear(High(p, Chest), eye, G.Sight)) score += 4;
                foreach (Foe o in s.Others) if (phys.Clear(High(p, Eyes), o.Eye, G.Sight)) score -= 2.5f;
                foreach (Vec3 m in s.Mates)
                {
                    if (Vec3.Flat(p, m) < 2.5f) score -= 3;
                    // Fogo cruzado: o alvo não consegue se proteger dos dois ao mesmo tempo.
                    score += MathF.Min(2, Angle(p, m, s.Target.Pos) * 1.6f) / s.Mates.Count;
                }
                if (score > top) { top = score; best = p; }
            }
            return best;
        }

        /// <summary>Ângulo entre dois pontos vistos de <paramref name="c"/>, de 0 a π.</summary>
        public static float Angle(Vec3 a, Vec3 b, Vec3 c) => MathF.Abs(Mathx.WrapAngle(MathF.Atan2(a.Z - c.Z, a.X - c.X) - MathF.Atan2(b.Z - c.Z, b.X - c.X)));

        /// <summary>Lados por onde dar a volta em um alvo, em relação a quem o segura de frente.</summary>
        private static readonly float[] Turns = { 1.2f, -1.2f, 1.75f, -1.75f, 2.3f, -2.3f };

        /// <summary>Ponto ao lado ou atrás do alvo, de preferência fora da vista dele.</summary>
        public static Vec3? FlankSpot(NavGrid nav, IPhysicsWorld phys, Rng rng, Vec3 me, Foe target, Vec3 front, float r)
        {
            Vec3 t = target.Pos;
            float face = MathF.Atan2(front.Z - t.Z, front.X - t.X), top = float.NegativeInfinity;
            Vec3? best = null;
            foreach (float turn in Turns)
            {
                int n = nav.Nearest(t.X + MathF.Cos(face + turn) * r, t.Y, t.Z + MathF.Sin(face + turn) * r, 2.5f);
                if (n < 0) continue;
                Vec3 p = nav.Point(n);
                bool hidden = !phys.Clear(High(p, Eyes), target.Eye, G.Sight);
                float score = (hidden ? 4 : 0) - Vec3.Flat(p, me) * 0.15f + rng.Range(0, 2);
                if (score > top) { top = score; best = p; }
            }
            return best;
        }

        /// <summary>Piso a evitar ao dar a volta: a faixa entre o alvo e quem o segura.</summary>
        public static Func<int, bool> FrontLine(NavGrid nav, Vec3 target, Vec3 front) => n => Angle(nav.Point(n), front, target) < 0.7f;
    }
}
