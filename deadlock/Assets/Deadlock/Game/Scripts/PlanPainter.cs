using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using Deadlock.UI;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Planta da fase vista de cima, desenhada das próprias peças que colidem: o minimapa nunca discorda do cenário.</summary>
    public static class PlanPainter
    {
        private const int PerMetre = 6; private const float Ceiling = 2.6f, Low = 0.3f, Cover = 1.5f;
        private static readonly Color32 Ground = Map.Rgb(0x334063), CoverTone = Map.Rgb(0x5E6E96), Wall = Map.Rgb(0xB3BFD9), Void = new Color32(0, 0, 0, 0);
        private static readonly Dictionary<string, PlanVm> _plans = new Dictionary<string, PlanVm>();

        /// <summary>Uma por fase: a tela de pausa e o minimapa usam a mesma imagem.</summary>
        public static PlanVm Of(LevelDef level) => _plans.TryGetValue(level.Id, out var p) && p.Image != null ? p : _plans[level.Id] = Paint(level);
        public static void Clear() { foreach (var p in _plans.Values) if (p.Image != null) Object.Destroy(p.Image); _plans.Clear(); }

        private static PlanVm Paint(LevelDef level)
        {
            Vec3 a = level.BoundsMin, b = level.BoundsMax; int w = Mathf.Max(1, Mathf.CeilToInt((b.X - a.X) * PerMetre)), h = Mathf.Max(1, Mathf.CeilToInt((b.Z - a.Z) * PerMetre));
            var px = new Color32[w * h]; for (int i = 0; i < px.Length; i++) px[i] = Void;

            // Do mais baixo ao mais alto; o que começa acima da cabeça é cobertura e esconderia o interior.
            foreach (var s in level.Solids.Where(s => s.Collider == SolidCollider.World && s.P.Y - s.S.Y / 2 < Ceiling).OrderBy(s => s.P.Y + s.S.Y / 2))
            {
                // Nos mapas de setores os planaltos são chão, não parede.
                float top = s.P.Y + s.S.Y / 2; var tone = top < Low || level.Sectors.Count > 0 && s.S.X * s.S.Z > 60 ? Ground : top < Cover ? CoverTone : Wall;
                float c = Mathf.Cos(s.Ry), n = Mathf.Sin(s.Ry), hx = s.S.X / 2, hz = s.S.Z / 2, rx = Mathf.Abs(c) * hx + Mathf.Abs(n) * hz, rz = Mathf.Abs(n) * hx + Mathf.Abs(c) * hz;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((b.X - s.P.X - rx) * PerMetre)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((b.X - s.P.X + rx) * PerMetre));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((s.P.Z - rz - a.Z) * PerMetre)), z1 = Mathf.Min(h - 1, Mathf.CeilToInt((s.P.Z + rz - a.Z) * PerMetre));
                for (int j = z0; j <= z1; j++)
                    for (int i = x0; i <= x1; i++)
                    {
                        float dx = b.X - (i + 0.5f) / PerMetre - s.P.X, dz = a.Z + (j + 0.5f) / PerMetre - s.P.Z, lx = c * dx - n * dz, lz = n * dx + c * dz;
                        if (s.Shape == SolidShape.Cyl ? lx * lx + lz * lz <= hx * hx : Mathf.Abs(lx) <= hx && Mathf.Abs(lz) <= hz) px[j * w + i] = tone;
                    }
            }

            var image = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Planta " + level.Id, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            image.SetPixels32(px); image.Apply(false, true);
            var plan = new PlanVm { Image = image, Min = new Vector2(-b.X, a.Z), Size = new Vector2(w / (float)PerMetre, h / (float)PerMetre) }; var arena = ArenaRules.Get(level.Id);
            if (arena != null) { plan.SiteA = Map.P(arena.Sites.A.Center); plan.SiteB = Map.P(arena.Sites.B.Center); }
            return plan;
        }
    }
}
