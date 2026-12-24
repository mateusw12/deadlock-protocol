using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Peças de src/core/physics.ts que não dependem do motor.</summary>
    public static class PhysicsRules
    {
        /// <summary>
        /// Barreira de corpo da folha de porta. A folha (G.Door) sempre para bala e granada; esta cópia barra só o jogador
        /// e é desligada quando a porta está aberta. No Rapier isso era o filtro do colisor.
        /// </summary>
        public const int DoorBody = 2048;
        public const float StepHeight = 0.36f, SnapDown = 0.32f;

        private static readonly HashSet<string> Metal = new HashSet<string> { "corrugated", "corrugatedTint", "container", "sheet", "paintedSteel", "rustSteel", "rust", "grate", "shutter", "metalFlat", "factory" };
        private static readonly HashSet<string> Wood = new HashSet<string> { "wood", "crateWood", "crateFrame", "woodFloor", "woodDark", "woodSiding" };
        private static readonly HashSet<string> Dirt = new HashSet<string> { "grass", "gravel" };

        public static SurfaceKind SurfaceOf(string mat)
        {
            if (mat == null) return SurfaceKind.Concrete;
            if (Metal.Contains(mat)) return SurfaceKind.Metal;
            if (Wood.Contains(mat)) return SurfaceKind.Wood;
            if (mat == "snow") return SurfaceKind.Snow;
            if (Dirt.Contains(mat)) return SurfaceKind.Dirt;
            if (mat == "glass" || mat == "glowCyan" || mat == "windowDark") return SurfaceKind.Glass;
            return SurfaceKind.Concrete;
        }

        /// <summary>Piso sob os pés.</summary>
        public static SurfaceKind Under(IPhysicsWorld phys, Vec3 p) => phys.Raycast(new Vec3(p.X, p.Y + 0.3f, p.Z), new Vec3(0, -1, 0), 1, G.Solid, out var h) ? h.Tag.Surface : SurfaceKind.Concrete;

        public static SurfaceKind SurfaceOfProp(string id)
        {
            if (id.Contains("crate") && !id.Contains("plastic")) return SurfaceKind.Wood;
            if (id.Contains("wood") || id == "table_round" || id == "tree_stump" || id == "fallen_trunk") return SurfaceKind.Wood;
            if (id.StartsWith("boulder", System.StringComparison.Ordinal) || id.StartsWith("rock_", System.StringComparison.Ordinal) || id.StartsWith("cliff", System.StringComparison.Ordinal)) return SurfaceKind.Concrete;
            if (id.Contains("concrete") || id == "cement_bag") return SurfaceKind.Concrete;
            if (id.StartsWith("cardboard", System.StringComparison.Ordinal) || id == "trashbag") return SurfaceKind.Dirt;
            return SurfaceKind.Metal;
        }

        /// <summary>Quaternion da ordem YXZ usada pelas fases.</summary>
        public static void Euler(float rx, float ry, float rz, out float x, out float y, out float z, out float w)
        {
            float c1 = System.MathF.Cos(rx / 2), s1 = System.MathF.Sin(rx / 2), c2 = System.MathF.Cos(ry / 2), s2 = System.MathF.Sin(ry / 2), c3 = System.MathF.Cos(rz / 2), s3 = System.MathF.Sin(rz / 2);
            x = s1 * c2 * c3 + c1 * s2 * s3;
            y = c1 * s2 * c3 - s1 * c2 * s3;
            z = c1 * c2 * s3 - s1 * s2 * c3;
            w = c1 * c2 * c3 + s1 * s2 * s3;
        }
    }

    /// <summary>Varredura de esfera, para o voo das granadas. ManagedPhysics implementa; IPhysicsWorld não a exige.</summary>
    public interface ISphereCaster
    {
        /// <summary>
        /// Primeiro toque de uma esfera que anda <paramref name="max"/> metros na direção unitária <paramref name="dir"/>.
        /// Contato de partida só conta se o movimento for contra ele (castShape do Rapier com stopAtPenetration falso).
        /// </summary>
        bool SphereCast(Vec3 origin, float radius, Vec3 dir, float max, int mask, out RayHit hit);
    }
}
