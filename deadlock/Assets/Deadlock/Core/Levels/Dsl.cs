using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Atalhos para escrever fases. Tudo em double: as contas do mapa seguem as da web e só viram float ao gravar.</summary>
    public static class Dsl
    {
        public static Vec3 V(double x, double y, double z) => new Vec3((float)x, (float)y, (float)z);
        public static void Deconstruct(this Vec3 v, out double x, out double y, out double z) { x = v.X; y = v.Y; z = v.Z; }
        public static void Each<T>(this IReadOnlyList<T> list, Action<T, int> f) { for (int i = 0; i < list.Count; i++) f(list[i], i); }
        public static void Each<T>(this IReadOnlyList<T> list, Action<T> f) { for (int i = 0; i < list.Count; i++) f(list[i]); }
    }

    /// <summary>Math do JavaScript onde o do C# arredonda diferente ou aceita menos argumentos.</summary>
    public static class JsMath
    {
        public static double Round(double v) => Math.Floor(v + 0.5);
        public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
        public static double Hypot(double a, double b, double c) => Math.Sqrt(a * a + b * b + c * c);
        public static double Max(params double[] v) { double m = v[0]; foreach (double x in v) if (x > m) m = x; return m; }
        public static double Min(params double[] v) { double m = v[0]; foreach (double x in v) if (x < m) m = x; return m; }
    }

    /// <summary>Opções de um sólido ou parede; nulo é o padrão.</summary>
    public sealed class SolidOpts
    {
        public SolidShape? Shape; public double? Ry, Rx, Rz; public int? Tint; public SolidCollider? Collider; public bool? Visible, Unlit, CastShadow;
        /// <summary>Só em paredes: espessura e aberturas.</summary>
        public double? T; public Gap[] Gaps;
        public SolidOpts Clone() => (SolidOpts)MemberwiseClone();
        /// <summary>As opções de `o` por cima destas.</summary>
        public SolidOpts With(SolidOpts o)
        {
            if (o == null) return this;
            var r = Clone();
            r.Shape = o.Shape ?? Shape; r.Ry = o.Ry ?? Ry; r.Rx = o.Rx ?? Rx; r.Rz = o.Rz ?? Rz; r.Tint = o.Tint ?? Tint; r.Collider = o.Collider ?? Collider;
            r.Visible = o.Visible ?? Visible; r.Unlit = o.Unlit ?? Unlit; r.CastShadow = o.CastShadow ?? CastShadow; r.T = o.T ?? T; r.Gaps = o.Gaps ?? Gaps;
            return r;
        }
    }

    /// <summary>Abertura numa parede: A..B ao longo dela, de Y0 a Y1 acima da base.</summary>
    public sealed class Gap
    {
        public double A, B; public double? Y0, Y1;
        /// <summary>Vão de gente ganha porta e vão com peitoril ganha vidro, sozinhos; Bare deixa aberto.</summary>
        public bool Bare;
        /// <summary>Portão de enrolar: "closed" ou "open".</summary>
        public string Shutter;
        /// <summary>Porta que começa aberta.</summary>
        public bool Ajar;
        /// <summary>Acabamento da porta (steel, office, lab, wood); sem ele, segue a parede.</summary>
        public string Door;
        public Gap Shift(double d) { var g = (Gap)MemberwiseClone(); g.A += d; g.B += d; return g; }
    }
    public sealed class RoomGaps { public Gap[] N, S, W, E; }
    public sealed class StairOpts { public bool Rail, Solid; public int Tint = 0xffffff; }
    /// <summary>Modelo do contêiner. Auto escolhe pela posição.</summary>
    public enum ContainerKind { Auto, Dry, SideDoor, Reefer, OpenTop, Patched }
    public sealed class ContainerOpts { public bool AlongZ, Open; public double Len = 6.06; public ContainerKind Kind; }
    public sealed class LightOpts { public bool? Spot, Realtime, Flicker; public Vec3? Dir; public double? Range, Angle; }
    public sealed class FacadeStyle { public string Mat; public int Trim; public bool Shops; }
}
