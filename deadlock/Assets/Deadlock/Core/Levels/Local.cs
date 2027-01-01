using System;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>Desenha em coordenadas locais: +w ao longo da parede, +d para a frente (`face`: n, s, e, w).</summary>
    public sealed class LocalBuilder
    {
        private readonly LevelBuilder _b; private readonly double _x, _y, _z, _deg; private readonly int _fx, _fz;
        public LocalBuilder(LevelBuilder b, double x, double y, double z, string face)
        {
            _b = b; _x = x; _y = y; _z = z;
            (_fx, _fz) = face == "e" ? (1, 0) : face == "w" ? (-1, 0) : face == "s" ? (0, 1) : (0, -1);
            _deg = face == "s" ? 0 : face == "e" ? 90 : face == "n" ? 180 : -90;
        }
        public Vec3 At(double w, double h, double d) => V(_x + _fx * d + _fz * w, _y + h, _z + _fz * d - _fx * w);
        public Vec3 Size(double w, double h, double d) => _fx != 0 ? V(d, h, w) : V(w, h, d);
        public void Box(double w, double h, double d, double sw, double sh, double sd, string mat, int tint, SolidOpts o = null) => _b.Deco(At(w, h, d), Size(sw, sh, sd), mat, new SolidOpts { Tint = tint }.With(o));
        /// <summary>Cilindro: eixo "h" em pé, "w" ao longo da parede, "d" para a frente.</summary>
        public void Cyl(double w, double h, double d, double dia, double len, string axis, string mat, int tint, SolidOpts o = null)
        {
            bool alongX = axis == "w" ? _fx == 0 : _fx != 0;
            var s = new SolidOpts { Collider = SolidCollider.None, Tint = tint };
            if (axis != "h") { if (alongX) s.Rz = Math.PI / 2; else s.Rx = Math.PI / 2; }
            _b.Cyl(At(w, h, d), dia, len, mat, s.With(o));
        }
        public void Solid(double w, double d, double sw, double sh, double sd, SolidCollider kind = SolidCollider.World)
        {
            Vec3 c = At(w, 0, d), l = Size(sw, 0, sd);
            _b.Clip(c.X - l.X / 2, _y, c.Z - l.Z / 2, c.X + l.X / 2, _y + sh, c.Z + l.Z / 2, kind);
        }
        /// <summary>Modelo só de desenho: a colisão é dada à parte, com Solid.</summary>
        public void Model(string id, double w, double h, double d, double r = 0) => _b.Model(id, At(w, h, d), null, (_deg + r) * Math.PI / 180);
        public void Prop(string id, double w, double h, double d, double r = 0, double s = 1) { var p = At(w, h, d); _b.Prop(id, p.X, p.Y, p.Z, _deg + r, s); }
    }
}
