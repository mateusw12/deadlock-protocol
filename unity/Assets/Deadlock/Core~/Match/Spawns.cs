using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Olhos de quem não pode ver o ponto.</summary>
    public readonly struct Watcher
    {
        public readonly Vec3 Pos; public readonly float EyeY;
        public Watcher(Vec3 pos, float eyeY) { Pos = pos; EyeY = eyeY; }
        public Watcher(ITargetView t) : this(t.Pos, t.EyeY) { }
    }

    public static class SpawnsRules
    {
        /// <summary>Distância que se espera de qualquer adversário ao nascer.</summary>
        public const float Far = 16;
        private const float Sight = 90;
        /// <summary>Dois personagens não nascem no mesmo lugar.</summary>
        private const float Apart = 1.4f;

        private static Vec3 Any(NavGrid nav, Rng rng) => nav.Point(nav.Open[rng.Int(0, nav.Open.Length - 1)]);

        /// <summary>Alguém enxerga um corpo em pé neste ponto.</summary>
        public static bool Exposed(IPhysicsWorld phys, Vec3 p, IReadOnlyList<Watcher> foes)
        {
            for (int i = 0; i < foes.Count; i++)
            {
                Watcher f = foes[i];
                if (Vec3.Flat(f.Pos, p) >= Sight) continue;
                var eye = new Vec3(f.Pos.X, f.EyeY, f.Pos.Z);
                if (phys.Clear(eye, new Vec3(p.X, p.Y + 1.6f, p.Z), G.Sight) || phys.Clear(eye, new Vec3(p.X, p.Y + 0.9f, p.Z), G.Sight)) return true;
            }
            return false;
        }

        /// <summary>Ponto de volta: longe dos adversários, fora da vista deles e diferente do último.</summary>
        public static Vec3 PickSpawn(NavGrid nav, IPhysicsWorld phys, Rng rng, IReadOnlyList<Watcher> foes, IReadOnlyList<Vec3> taken, Vec3? last)
        {
            Vec3 best = Any(nav, rng);
            float top = float.NegativeInfinity;
            for (int i = 0; i < 90; i++)
            {
                // Achou lugar bom entre os primeiros: não precisa procurar mais.
                if (i >= 30 && top > 0) break;
                Vec3 p = Any(nav, rng);
                bool busy = false;
                for (int k = 0; k < taken.Count && !busy; k++) busy = Vec3.Flat(p, taken[k]) < Apart && MathF.Abs(p.Y - taken[k].Y) < 2;
                if (busy) continue;
                float d = float.PositiveInfinity;
                for (int k = 0; k < foes.Count; k++) d = MathF.Min(d, Vec3.Flat(foes[k].Pos, p));
                // Perto demais é perigo; longe demais é caminhada.
                float s = float.IsInfinity(d) ? 0 : MathF.Min(d, 32) - MathF.Max(0, d - 45) * 0.5f;
                if (d < Far) s -= 100;
                if (last != null && Vec3.Flat(p, last.Value) < 8) s -= 100;
                s += rng.Range(1, 14);
                if (s <= top) continue;
                if (Exposed(phys, p, foes)) s -= 100;
                if (s > top) { top = s; best = p; }
            }
            return best;
        }

        /// <summary>Lados do começo: duas áreas distantes, sem linha de visão entre elas.</summary>
        public static (Vec3, Vec3) PickBases(NavGrid nav, IPhysicsWorld phys, Rng rng)
        {
            Vec3 one = Any(nav, rng), two = Any(nav, rng);
            float top = float.NegativeInfinity;
            var eye = new Watcher[1];
            for (int i = 0; i < 80; i++)
            {
                Vec3 a = Any(nav, rng), b = Any(nav, rng);
                float s = -MathF.Abs(Vec3.Flat(a, b) - 52) + rng.Range(0, 12);
                eye[0] = new Watcher(a, a.Y + 1.6f);
                if (s > top && !Exposed(phys, b, eye)) { top = s; one = a; two = b; }
            }
            return (one, two);
        }

        /// <summary>Lugares em volta de uma base, espaçados e fora da vista dos adversários.</summary>
        public static List<Vec3> Around(NavGrid nav, IPhysicsWorld phys, Rng rng, Vec3 at, IReadOnlyList<Vec3> foes, int count)
        {
            var spots = new List<Vec3>(count);
            var eyes = new Watcher[foes.Count];
            for (int i = 0; i < eyes.Length; i++) eyes[i] = new Watcher(foes[i], foes[i].Y + 1.6f);
            var near = new List<Vec3>();
            for (float r = 7; spots.Count < count && r < 40; r += 5)
            {
                near.Clear();
                foreach (int n in nav.Open) { Vec3 p = nav.Point(n); if (Vec3.Flat(p, at) < r && MathF.Abs(p.Y - at.Y) < 1.5f) near.Add(p); }
                for (int i = 0; i < 120 && near.Count > 0 && spots.Count < count; i++)
                {
                    Vec3 p = near[rng.Int(0, near.Count - 1)];
                    if (!Close(p, spots) && (r > 30 || !Exposed(phys, p, eyes))) spots.Add(p);
                }
            }
            while (spots.Count < count) spots.Add(Any(nav, rng));
            return spots;
        }
        private static bool Close(Vec3 p, IReadOnlyList<Vec3> taken)
        {
            for (int i = 0; i < taken.Count; i++) if (Vec3.Flat(p, taken[i]) < Apart) return true;
            return false;
        }

        private static readonly float[] Reaches = { 2, 4, 7, 11, 16, 24 };
        /// <summary>Olha para o lado mais aberto.</summary>
        public static float OpenYaw(IPhysicsWorld phys, Vec3 p)
        {
            float best = 0, top = -1;
            var eye = new Vec3(p.X, p.Y + 1.5f, p.Z);
            for (int i = 0; i < 12; i++)
            {
                float yaw = i / 12f * Mathx.Pi * 2, dx = -MathF.Sin(yaw), dz = -MathF.Cos(yaw), lo = 0;
                foreach (float d in Reaches) { if (!phys.Clear(eye, new Vec3(p.X + dx * d, eye.Y, p.Z + dz * d), G.Sight)) break; lo = d; }
                if (lo > top) { top = lo; best = yaw; }
            }
            return best;
        }

        /// <summary>Campanha: varia a posição marcada, sem sair do setor nem aparecer na frente do jogador.</summary>
        public static Vec3 Scatter(NavGrid nav, IPhysicsWorld phys, Rng rng, EnemySpawn s, Vec3 eye, IReadOnlyList<Vec3> placed)
        {
            bool guard = s.Kind == EnemyKind.Marksman;
            float r = guard ? 2.5f : 7;
            Vec3 from = s.P;
            var watch = new[] { new Watcher(eye, eye.Y) };
            float far = MathF.Min(12, Vec3.Flat(from, eye));
            for (int i = 0; i < 10; i++)
            {
                float a = rng.Range(0, Mathx.Pi * 2), k = r * (float)Math.Sqrt(rng.Next());
                int n = nav.Nearest(from.X + MathF.Cos(a) * k, from.Y, from.Z + MathF.Sin(a) * k, 0.6f, guard ? 0.4f : 1.2f);
                if (n < 0) continue;
                Vec3 p = nav.Point(n);
                if (Vec3.Flat(p, eye) < far || Close(p, placed) || Exposed(phys, p, watch)) continue;
                List<Vec3> path = nav.FindPath(from, p);
                float len = 0;
                for (int j = 1; j < path.Count; j++) len += Vec3.Flat(path[j], path[j - 1]);
                if (path.Count > 0 && len < r * 1.6f + 1) return p;
            }
            return s.P;
        }
    }
}
