using System;

namespace Deadlock.Core
{
    /// <summary>Pular obstáculo: o que dá para vencer com as mãos, e o caminho do corpo. Vale para pessoas e bots.</summary>
    public static class VaultRules
    {
        /// <summary>Alturas que pedem as mãos: abaixo é degrau, acima não alcança.</summary>
        public const float Low = 0.42f, High = 1.35f;
        /// <summary>Até onde o corpo alcança a beirada, e a espessura que ele passa por cima em vez de subir.</summary>
        private const float Reach = 0.5f, Thin = 0.6f;
        /// <summary>Corpo encolhido na passagem.</summary>
        private const float Curl = 1, Slim = 0.3f, Skim = 0.03f;

        public static float Seconds(float rise) => 0.28f + 0.3f * rise;

        private static bool Fits(IPhysicsWorld phys, float x, float y, float z, float height, int mask) => phys.CapsuleFree(new Vec3(x, y + height / 2 + Skim, z), height / 2 - Slim, Slim, mask);

        /// <summary>Altura do que está sob o ponto, medida de `from` para baixo; falso se o ponto já está dentro de algo ou não há nada até `to`.</summary>
        private static bool Top(IPhysicsWorld phys, float x, float z, float from, float to, int mask, out float y)
        {
            y = to;
            if (!phys.Raycast(new Vec3(x, from, z), new Vec3(0, -1, 0), from - to, mask, out var h)) return false;
            y = from - h.Dist;
            return h.Dist > 0.001f && h.Normal.Y > 0.7f;
        }

        /// <summary>Obstáculo à frente de quem está em `p`: passa por cima se for fino, senão sobe nele.</summary>
        public static bool Find(IPhysicsWorld phys, Vec3 p, float dx, float dz, int mask, out Vec3 land, out float top)
        {
            land = p; top = 0; float edge = -1, high = p.Y + High;
            for (float r = PlayerRules.Radius; r <= PlayerRules.Radius + Reach; r += 0.08f)
            {
                float x = p.X + dx * r, z = p.Z + dz * r;
                if (Top(phys, x, z, high + 0.05f, p.Y + Low, mask, out top)) { edge = r; break; }
                if (top > p.Y + Low) return false;
            }
            if (edge < 0 || top > high || !Fits(phys, p.X, top, p.Z, Curl, mask)) return false;
            bool on = false; float peak = top, ledge = top;
            for (float r = edge; r <= edge + Thin + PlayerRules.Radius + 0.15f; r += 0.08f)
            {
                float x = p.X + dx * r, z = p.Z + dz * r, bottom = ledge - High;
                bool floor = Top(phys, x, z, high + 0.05f, bottom, mask, out float y);
                if (!floor && y > bottom || y > high) break;
                if (y > peak) peak = y;
                if (!Fits(phys, x, peak, z, Curl, mask)) break;
                if (y < peak - 0.3f)
                {
                    if (!Fits(phys, x, y, z, PlayerRules.Crouch, mask)) continue;
                    land = new Vec3(x, y + 0.02f, z); top = peak; return true;
                }
                if (r >= edge + 0.25f && !on && Fits(phys, x, y, z, PlayerRules.Crouch, mask)) { on = true; land = new Vec3(x, y + 0.02f, z); top = peak; }
            }
            return on;
        }

        /// <summary>Um bot passa de `a` a `b`, no mesmo piso, por cima do que há entre os dois.</summary>
        public static bool Across(IPhysicsWorld phys, Vec3 a, Vec3 b, out float top)
        {
            float low = MathF.Max(a.Y, b.Y), high = MathF.Min(a.Y, b.Y) + High, len = Vec3.Flat(a, b), dx = (b.X - a.X) / len, dz = (b.Z - a.Z) / len; int n = (int)MathF.Ceiling(len / 0.1f);
            top = low;
            for (int i = 0; i <= n; i++)
            {
                float k = len * i / n, x = a.X + dx * k, z = a.Z + dz * k;
                if (!Top(phys, x, z, high + 0.05f, low - 0.5f, G.Solid, out float y) || y > high) return false;
                if (y > top) top = y;
            }
            if (top < low + Low) return false;
            for (int i = 0; i <= n; i++) { float k = len * i / n; if (!Fits(phys, a.X + dx * k, top, a.Z + dz * k, Curl, G.Solid)) return false; }
            return true;
        }

        /// <summary>Posição dos pés em k, de 0 a 1: sobe rente ao obstáculo, passa e desce.</summary>
        public static Vec3 At(Vec3 from, Vec3 to, float top, float k)
        {
            static float Ease(float t) { t = Mathx.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
            float go = Ease((k - 0.15f) / 0.85f), y = k < 0.7f ? from.Y + (top - from.Y) * Ease(k / 0.5f) : top + (to.Y - top) * Ease((k - 0.7f) / 0.3f);
            return new Vec3(from.X + (to.X - from.X) * go, y, from.Z + (to.Z - from.Z) * go);
        }
    }
}
