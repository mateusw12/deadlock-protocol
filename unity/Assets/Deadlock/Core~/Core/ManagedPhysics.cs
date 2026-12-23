using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>
    /// Mundo físico em C# puro, no lugar do Rapier. As consultas não alocam e o resultado só depende da ordem das chamadas.
    /// Não é seguro para várias threads: cada simulação tem o seu.
    /// </summary>
    public sealed partial class ManagedPhysics : IPhysicsWorld, ISphereCaster
    {
        private enum BodyKind : byte { Character, Box, Loose }

        private sealed class Body
        {
            public BodyKind Kind;
            public bool Removed, Enabled = true;
            public int Shape = -1, Head = -1;
            public Vec3 Pos;
            public float Qx, Qy, Qz, Qw = 1;
            // Personagem.
            public float Radius; public HitKind Who;
            // Objeto solto.
            public Vec3 V, W, InvI, Move, Turn, Start; public float InvM; public bool Asleep = true; public float Quiet; public int Island, Slot = -1;
        }

        /// <summary>Folga das caixas móveis na árvore, para não reinserir a cada passo.</summary>
        private const float Fat = 0.08f;
        /// <summary>Distância que o personagem guarda de tudo.</summary>
        private const float Skin = 0.015f;
        private const float Touch = 5e-5f;

        private Shape[] _shapes;
        private int _shapeCount;
        private readonly Stack<int> _freeShapes = new Stack<int>();
        private readonly AabbTree _static = new AabbTree(), _moving = new AabbTree();
        private readonly List<Body> _bodies = new List<Body> { null };
        private readonly List<Body> _loose = new List<Body>();
        private readonly int[] _gates;
        private readonly BodyId[] _byProp;
        private readonly int[] _stack = new int[256];
        private int[] _found = new int[256];
        private int _foundCount;

        public ManagedPhysics(LevelDef level)
        {
            var list = new List<Shape>(level.Solids.Count);
            foreach (var s in level.Solids)
            {
                if (s.Collider == SolidCollider.None) continue;
                var shape = new Shape { Kind = s.Shape == SolidShape.Cyl ? ShapeKind.Cylinder : ShapeKind.Box, C = s.P, H = s.Shape == SolidShape.Cyl ? new Vec3(s.S.X / 2, s.S.Y / 2, s.S.X / 2) : s.S * 0.5f, Group = s.Collider == SolidCollider.World ? G.World : G.Clip, Tag = Tagged(HitKind.World, PhysicsRules.SurfaceOf(s.Mat)) };
                shape.Tag.Flat = s.Visible && s.Shape == SolidShape.Box;
                PhysicsRules.Euler(s.Rx, s.Ry, s.Rz, out float x, out float y, out float z, out float w);
                shape.Turn(x, y, z, w);
                list.Add(shape);
            }
            _byProp = new BodyId[level.Props.Count];
            var loose = new List<(int prop, Shape shape, float mass, float yaw)>();
            for (int i = 0; i < level.Props.Count; i++)
            {
                var p = level.Props[i]; var info = Props.Get(p.Id);
                if (info.Collider == SolidCollider.None && info.Mass <= 0) continue;
                float k = info.Shrink * p.Scale;
                var shape = new Shape { Kind = ShapeKind.Box, H = new Vec3(info.Size.X * k / 2, info.Size.Y * p.Scale / 2, info.Size.Z * k / 2), Tag = Tagged(HitKind.World, PhysicsRules.SurfaceOfProp(p.Id)) };
                shape.C = new Vec3(p.P.X, p.P.Y + shape.H.Y, p.P.Z);
                shape.Group = info.Collider == SolidCollider.World ? G.World : info.Mass > 0 ? G.Loose | (info.Collider == SolidCollider.Clip ? G.Clip : 0) : G.Clip;
                shape.Turn(0, MathF.Sin(p.Ry / 2), 0, MathF.Cos(p.Ry / 2));
                if (info.Mass > 0) { shape.Tag.Prop = i; loose.Add((i, shape, info.Mass, p.Ry)); } else list.Add(shape);
            }
            foreach (var t in level.Terminals)
            {
                var shape = new Shape { Kind = ShapeKind.Box, C = new Vec3(t.P.X, t.P.Y + 0.62f, t.P.Z), H = new Vec3(0.4f, 0.62f, 0.24f), Group = G.World, Tag = Tagged(HitKind.World, SurfaceKind.Metal) };
                shape.Turn(0, MathF.Sin(t.Yaw / 2), 0, MathF.Cos(t.Yaw / 2));
                list.Add(shape);
            }
            _gates = new int[level.Gates.Count];
            for (int i = 0; i < _gates.Length; i++)
            {
                var g = level.Gates[i];
                var shape = new Shape { Kind = ShapeKind.Box, C = g.P, H = g.S * 0.5f, Group = G.Gate, Tag = Tagged(HitKind.Gate, SurfaceKind.Metal) };
                shape.Turn(0, 0, 0, 1);
                _gates[i] = list.Count; list.Add(shape);
            }

            int fixedCount = list.Count;
            _shapes = new Shape[fixedCount + loose.Count + 64];
            var items = new int[fixedCount]; var min = new Vec3[fixedCount]; var max = new Vec3[fixedCount]; var groups = new int[fixedCount];
            for (int i = 0; i < fixedCount; i++)
            {
                var s = list[i]; s.Enabled = true; s.Leaf = -1; _shapes[i] = s; items[i] = i; groups[i] = s.Group; s.Bounds(out min[i], out max[i]);
            }
            _shapeCount = fixedCount;
            _static.Build(items, min, max, groups, fixedCount);

            var born = new List<int>();
            foreach (var (prop, shape, mass, yaw) in loose)
            {
                float h = MathF.Sin(yaw / 2), w = MathF.Cos(yaw / 2);
                var b = new Body { Kind = BodyKind.Loose, Pos = shape.C, Qy = h, Qw = w, InvM = 1 / mass };
                Vec3 e = shape.H; float k = mass / 3;
                b.InvI = new Vec3(1 / (k * (e.Y * e.Y + e.Z * e.Z)), 1 / (k * (e.X * e.X + e.Z * e.Z)), 1 / (k * (e.X * e.X + e.Y * e.Y)));
                int id = Add(b);
                b.Shape = Attach(shape, id, true);
                _byProp[prop] = new BodyId(id);
                born.Add(prop);
            }
            // Peça que nasce enterrada em outra vira fixa: solta, ela seria cuspida.
            foreach (int prop in born)
            {
                var b = _bodies[_byProp[prop].Value]; float s = level.Props[prop].Scale * 0.36f; Vec3 size = Props.Get(level.Props[prop].Id).Size;
                var probe = _shapes[b.Shape]; probe.H = size * s;
                if (Buried(probe, b.Shape)) { _shapes[b.Shape].Dynamic = false; b.Kind = BodyKind.Box; _byProp[prop] = default; }
                else _loose.Add(b);
            }
        }

        private static ColliderTag Tagged(HitKind kind, SurfaceKind surface) { var t = ColliderTag.Default; t.Kind = kind; t.Surface = surface; return t; }

        private bool Buried(in Shape probe, int self)
        {
            probe.Bounds(out Vec3 min, out Vec3 max);
            Gather(min, max, G.Nav);
            for (int i = 0; i < _foundCount; i++)
            {
                int k = _found[i];
                if (k == self) continue;
                if (BoxBox(probe, AsBox(_shapes[k], 1f), 0, null) != 0) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ corpos

        private int Add(Body b) { _bodies.Add(b); return _bodies.Count - 1; }
        private Body Get(BodyId id) { var b = id.Value > 0 && id.Value < _bodies.Count ? _bodies[id.Value] : null; return b == null || b.Removed ? null : b; }

        private int Attach(Shape s, int body, bool dynamic)
        {
            int i;
            if (_freeShapes.Count > 0) i = _freeShapes.Pop();
            else { if (_shapeCount == _shapes.Length) Array.Resize(ref _shapes, _shapes.Length * 2); i = _shapeCount++; }
            s.Body = body; s.Enabled = true; s.Dynamic = dynamic;
            _shapes[i] = s;
            Plant(i);
            return i;
        }
        private void Plant(int i)
        {
            ref var s = ref _shapes[i];
            s.Bounds(out Vec3 min, out Vec3 max);
            var f = new Vec3(Fat, Fat, Fat);
            s.Leaf = _moving.Insert(i, min - f, max + f, s.Group);
        }
        /// <summary>Reposiciona na árvore só quem saiu da folga.</summary>
        private void Moved(int i)
        {
            ref var s = ref _shapes[i];
            if (!s.Enabled) return;
            s.Bounds(out Vec3 min, out Vec3 max);
            ref var n = ref _moving.N[s.Leaf];
            if (min.X >= n.Min.X && min.Y >= n.Min.Y && min.Z >= n.Min.Z && max.X <= n.Max.X && max.Y <= n.Max.Y && max.Z <= n.Max.Z) return;
            _moving.Remove(s.Leaf);
            Plant(i);
        }
        private void Detach(int i)
        {
            if (i < 0) return;
            if (_shapes[i].Enabled) _moving.Remove(_shapes[i].Leaf);
            _shapes[i] = default;
            _freeShapes.Push(i);
        }

        public BodyId CreateCharacter(int id, HitKind kind, float height, float headY, float radius, int group)
        {
            var b = new Body { Kind = BodyKind.Character, Radius = radius, Who = kind };
            int n = Add(b);
            var tag = Tagged(kind, SurfaceKind.Dirt); tag.EnemyId = id;
            var s = new Shape { Kind = ShapeKind.Capsule, Group = group, Tag = tag, H = new Vec3(radius, 0.1f, radius) };
            s.Turn(0, 0, 0, 1);
            b.Shape = Attach(s, n, false);
            // Pessoa é uma cápsula só: a cabeça dela sai da altura do acerto (Player.IsHead).
            if (kind == HitKind.Enemy) { tag.Head = true; b.Head = Attach(new Shape { Kind = ShapeKind.Ball, Group = group, Tag = tag, H = new Vec3(0.17f, 0, 0), Ax = new Vec3(1, 0, 0), Ay = Vec3.Up, Az = new Vec3(0, 0, 1), Upright = true }, n, false); }
            SetCharacter(new BodyId(n), Vec3.Zero, height, headY);
            return new BodyId(n);
        }

        public void SetCharacter(BodyId body, Vec3 feet, float height, float headY)
        {
            var b = Get(body);
            if (b == null) return;
            b.Pos = feet;
            float top = b.Head >= 0 ? headY - 0.2f : height;
            ref var s = ref _shapes[b.Shape];
            s.H.Y = MathF.Max(0.01f, top / 2 - b.Radius);
            s.C = new Vec3(feet.X, feet.Y + top / 2, feet.Z);
            Moved(b.Shape);
            if (b.Head < 0) return;
            _shapes[b.Head].C = new Vec3(feet.X, feet.Y + MathF.Min(headY, height - 0.12f), feet.Z);
            Moved(b.Head);
        }

        public BodyId CreateBox(Vec3 center, Vec3 size, float qx, float qy, float qz, float qw, int group, ColliderTag tag)
        {
            var b = new Body { Kind = BodyKind.Box, Pos = center, Qx = qx, Qy = qy, Qz = qz, Qw = qw };
            int n = Add(b);
            var s = new Shape { Kind = ShapeKind.Box, C = center, H = size * 0.5f, Group = group, Tag = tag };
            s.Turn(qx, qy, qz, qw);
            b.Shape = Attach(s, n, false);
            return new BodyId(n);
        }

        /// <summary>Também serve para recolocar um objeto solto em outro ponto; ele acorda.</summary>
        public void SetBox(BodyId body, Vec3 center, float qx, float qy, float qz, float qw)
        {
            var b = Get(body);
            if (b == null || b.Kind == BodyKind.Character) return;
            if (b.Kind == BodyKind.Box) Rouse(b.Shape);
            b.Pos = center; b.Qx = qx; b.Qy = qy; b.Qz = qz; b.Qw = qw;
            ref var s = ref _shapes[b.Shape];
            s.C = center; s.Turn(qx, qy, qz, qw);
            Moved(b.Shape);
            if (b.Kind == BodyKind.Loose) Wake(b); else Rouse(b.Shape);
        }

        public void SetEnabled(BodyId body, bool enabled)
        {
            var b = Get(body);
            if (b == null || b.Enabled == enabled) return;
            if (!enabled && b.Kind != BodyKind.Character) Rouse(b.Shape);
            b.Enabled = enabled;
            Enable(b.Shape, enabled); if (b.Head >= 0) Enable(b.Head, enabled);
        }
        private void Enable(int i, bool on)
        {
            if (_shapes[i].Enabled == on) return;
            if (!on) _moving.Remove(_shapes[i].Leaf);
            _shapes[i].Enabled = on;
            if (on) Plant(i);
        }

        public void Remove(BodyId body)
        {
            var b = Get(body);
            if (b == null) return;
            if (b.Enabled && b.Kind != BodyKind.Character) Rouse(b.Shape);
            Detach(b.Shape); Detach(b.Head);
            if (b.Kind == BodyKind.Loose) _loose.Remove(b);
            b.Removed = true;
            _bodies[body.Value] = null;
        }

        public void OpenGate(int index)
        {
            if (index < 0 || index >= _gates.Length) return;
            if (!_shapes[_gates[index]].Enabled) return;
            Rouse(_gates[index]);
            _shapes[_gates[index]].Enabled = false;
        }

        public BodyId Loose(int prop) => prop >= 0 && prop < _byProp.Length && Get(_byProp[prop]) != null ? _byProp[prop] : default;

        public BodyPose GetPose(BodyId body)
        {
            var b = Get(body);
            if (b == null) return new BodyPose { Qw = 1, Sleeping = true };
            return new BodyPose { Pos = b.Pos, Qx = b.Qx, Qy = b.Qy, Qz = b.Qz, Qw = b.Qw, Vel = b.V, AngVel = b.W, Sleeping = b.Kind != BodyKind.Loose || b.Asleep };
        }

        // ------------------------------------------------------------ raios

        public bool Raycast(Vec3 origin, Vec3 dir, float max, int mask, out RayHit hit, bool solid = true, BodyId skip = default)
        {
            hit = default; hit.Normal = Vec3.Up; hit.Tag = ColliderTag.Default;
            int best = -1; float t = max; Vec3 n = default;
            var inv = new Vec3(Inverse(dir.X), Inverse(dir.Y), Inverse(dir.Z));
            Cast(_static, origin, dir, inv, mask, solid, 0, false, ref best, ref t, ref n);
            Cast(_moving, origin, dir, inv, mask, solid, skip.Value, false, ref best, ref t, ref n);
            if (best < 0) return false;
            hit.Dist = t; hit.Normal = n; hit.Tag = _shapes[best].Tag;
            return true;
        }

        public bool Clear(Vec3 a, Vec3 b, int mask)
        {
            Vec3 d = b - a; float len = d.Length;
            if (len < 1e-4f) return true;
            d *= 1 / len;
            float t = len - 0.02f;
            if (t < 0) return true;
            int best = -1; Vec3 n = default;
            var inv = new Vec3(Inverse(d.X), Inverse(d.Y), Inverse(d.Z));
            return !Cast(_static, a, d, inv, mask, true, 0, true, ref best, ref t, ref n) && !Cast(_moving, a, d, inv, mask, true, 0, true, ref best, ref t, ref n);
        }

        private static float Inverse(float d) => MathF.Abs(d) > 1e-12f ? 1 / d : d < 0 ? -1e12f : 1e12f;

        private static float Enter(in AabbTree.Node n, in Vec3 o, in Vec3 inv, float max)
        {
            float a = (n.Min.X - o.X) * inv.X, b = (n.Max.X - o.X) * inv.X, near = a < b ? a : b, far = a < b ? b : a;
            a = (n.Min.Y - o.Y) * inv.Y; b = (n.Max.Y - o.Y) * inv.Y;
            if (a > b) { float k = a; a = b; b = k; }
            if (a > near) near = a; if (b < far) far = b;
            a = (n.Min.Z - o.Z) * inv.Z; b = (n.Max.Z - o.Z) * inv.Z;
            if (a > b) { float k = a; a = b; b = k; }
            if (a > near) near = a; if (b < far) far = b;
            return near <= far && far >= 0 && near <= max ? near : float.PositiveInfinity;
        }

        private bool Cast(AabbTree tree, in Vec3 o, in Vec3 d, in Vec3 inv, int mask, bool solid, int skip, bool any, ref int best, ref float t, ref Vec3 n)
        {
            if (tree.Root < 0) return false;
            var nodes = tree.N; var stack = _stack; int top = 0, at = tree.Root;
            if ((nodes[at].Groups & mask) == 0 || Enter(nodes[at], o, inv, t) == float.PositiveInfinity) return false;
            bool got = false;
            for (; ; )
            {
                ref var node = ref nodes[at];
                if (node.Item >= 0)
                {
                    ref var s = ref _shapes[node.Item];
                    if (s.Enabled && (s.Group & mask) != 0 && (skip == 0 || s.Body != skip) && s.Ray(o, d, t, solid, out float h, out Vec3 m) && (h < t || best < 0))
                    {
                        got = true; best = node.Item; t = h; n = m;
                        if (any || h <= 0) return true;
                    }
                }
                else
                {
                    int l = node.Left, r = node.Right;
                    float el = (nodes[l].Groups & mask) == 0 ? float.PositiveInfinity : Enter(nodes[l], o, inv, t), er = (nodes[r].Groups & mask) == 0 ? float.PositiveInfinity : Enter(nodes[r], o, inv, t);
                    if (el <= er)
                    {
                        if (er != float.PositiveInfinity) stack[top++] = r;
                        if (el != float.PositiveInfinity) { at = l; continue; }
                    }
                    else
                    {
                        if (el != float.PositiveInfinity) stack[top++] = l;
                        at = r; continue;
                    }
                }
                do
                {
                    if (top == 0) return got;
                    at = stack[--top];
                } while (Enter(nodes[at], o, inv, t) == float.PositiveInfinity);
            }
        }

        // ------------------------------------------------------------ volumes

        /// <summary>Junta em _found as peças ligadas cuja caixa toca esta.</summary>
        private void Gather(in Vec3 min, in Vec3 max, int mask) { _foundCount = 0; Gather(_static, min, max, mask); Gather(_moving, min, max, mask); }
        private void Gather(AabbTree tree, in Vec3 min, in Vec3 max, int mask)
        {
            if (tree.Root < 0) return;
            var nodes = tree.N; int top = 0; _stack[top++] = tree.Root;
            while (top > 0)
            {
                ref var n = ref nodes[_stack[--top]];
                if ((n.Groups & mask) == 0 || n.Min.X > max.X || n.Max.X < min.X || n.Min.Y > max.Y || n.Max.Y < min.Y || n.Min.Z > max.Z || n.Max.Z < min.Z) continue;
                if (n.Item < 0) { _stack[top++] = n.Right; _stack[top++] = n.Left; continue; }
                if (!_shapes[n.Item].Enabled) continue;
                if (_foundCount == _found.Length) Array.Resize(ref _found, _found.Length * 2);
                _found[_foundCount++] = n.Item;
            }
        }

        public bool CapsuleFree(Vec3 center, float halfHeight, float radius, int mask, BodyId skip = default)
        {
            var e = new Vec3(radius, halfHeight + radius, radius);
            Gather(center - e, center + e, mask);
            for (int i = 0; i < _foundCount; i++)
            {
                ref var s = ref _shapes[_found[i]];
                if (skip.Value != 0 && s.Body == skip.Value) continue;
                if (s.Distance(center, halfHeight, out _, out _) <= radius) return false;
            }
            return true;
        }

        private struct Sweep { public float T; public Vec3 N; public int Shape; }

        /// <summary>
        /// Cápsula em linha reta até ficar a gap de algo. Avança pelo plano que separa os volumes, que nunca passa do toque.
        /// Quem já começa encostado só conta se o movimento for contra ele.
        /// </summary>
        private bool Cast(in Vec3 c, float hh, float r, in Vec3 dir, float max, int mask, int skip, float gap, bool loose, out Sweep hit)
        {
            hit = new Sweep { T = max, Shape = -1 };
            float reach = r + gap;
            var e = new Vec3(reach, reach + hh, reach); Vec3 end = c + dir * max;
            Gather(AabbTree.Min(c, end) - e, AabbTree.Max(c, end) + e, mask);
            for (int i = 0; i < _foundCount; i++)
            {
                ref var s = ref _shapes[_found[i]];
                if ((skip != 0 && s.Body == skip) || (!loose && s.Dynamic)) continue;
                float t = 0;
                for (int k = 0; k < 40; k++)
                {
                    float left = s.Distance(c + dir * t, hh, out Vec3 n, out _) - reach, v = -Vec3.Dot(dir, n);
                    if (v <= 1e-5f) break;
                    if (left <= Touch || k == 39)
                    {
                        if (t < hit.T || (hit.Shape < 0 && t <= hit.T)) { hit.T = t; hit.N = n; hit.Shape = _found[i]; }
                        break;
                    }
                    t += left / v;
                    if (t > hit.T) break;
                }
            }
            return hit.Shape >= 0;
        }

        public bool SphereCast(Vec3 origin, float radius, Vec3 dir, float max, int mask, out RayHit hit)
        {
            hit = default; hit.Normal = Vec3.Up; hit.Tag = ColliderTag.Default;
            if (!Cast(origin, 0, radius, dir, max, mask, 0, 0, true, out var s)) return false;
            hit.Dist = s.T; hit.Normal = s.N; hit.Tag = _shapes[s.Shape].Tag;
            return true;
        }

        // ------------------------------------------------------------ andar

        private static readonly float MaxSlope = MathF.Cos(50 * Mathx.Deg), NoSlip = MathF.Cos(45 * Mathx.Deg);
        /// <summary>Piso livre exigido em cima do degrau.</summary>
        private const float StepWidth = 0.18f;

        /// <summary>Mesmo algoritmo do KinematicCharacterController do Rapier 0.19: varre, desliza, sobe degrau, confere apoio e cola no chão.</summary>
        public Vec3 MoveCapsule(BodyId self, Vec3 center, float halfHeight, float radius, Vec3 delta, int mask, float stepHeight, float snapDown, out bool grounded)
        {
            Vec3 moved = Vec3.Zero, left = delta;
            int me = self.Value;
            bool was = Grounded(center, halfHeight, radius, mask, me);
            grounded = was;
            for (int i = 0; i < 20; i++)
            {
                float dist = left.Length;
                if (dist < 1e-5f) break;
                Vec3 dir = left * (1 / dist);
                if (!Cast(center + moved, halfHeight, radius, dir, dist, mask, me, Skin, true, out var hit)) { moved += left; left = Vec3.Zero; grounded = Grounded(center + moved, halfHeight, radius, mask, me); break; }
                Vec3 done = dir * hit.T;
                moved += done; left -= done;
                bool ceiling = hit.N.Y < 0, wall = !ceiling && hit.N.Y <= MaxSlope;
                if (!(wall && stepHeight > 0 && Climb(center, halfHeight, radius, mask, me, stepHeight, hit, ref moved, ref left))) left = Slide(hit.N, delta, left, wall);
                grounded = Grounded(center + moved, halfHeight, radius, mask, me);
            }
            if (was && snapDown > 0 && moved.Y < -1e-5f && Cast(center + moved, halfHeight, radius, new Vec3(0, -1, 0), snapDown, mask, me, Skin, true, out var floor)) { moved.Y -= floor.T; grounded = true; }
            return moved;
        }

        private bool Grounded(in Vec3 c, float hh, float r, int mask, int skip)
        {
            const float near = Skin + 0.05f;
            var e = new Vec3(r + near, hh + r + near, r + near);
            Gather(c - e, c + e, mask);
            for (int i = 0; i < _foundCount; i++)
            {
                ref var s = ref _shapes[_found[i]];
                if (skip != 0 && s.Body == skip) continue;
                if (s.Distance(c, hh, out Vec3 n, out _) - r <= near && n.Y >= 1e-3f) return true;
            }
            return false;
        }

        /// <summary>O que resta do movimento depois de bater em uma superfície.</summary>
        private static Vec3 Slide(in Vec3 n, in Vec3 wish, in Vec3 left, bool wall)
        {
            Split(n, new Vec3(wish.X, 0, wish.Z), out _, out _, out Vec3 wishUp);
            Split(n, left, out Vec3 away, out Vec3 side, out Vec3 up);
            bool climbing = up.Y > 0 && !(wish.Y > 0), slipping = up.Y < 0 && !(wishUp.Y < 0);
            // Parede não se escala com o impulso para a frente; rampa suave não escorrega sozinha.
            Vec3 k = (wall && climbing) || (n.Y >= NoSlip && slipping) ? side + away : side + up + away;
            return k + n * 1e-4f;
        }
        private static void Split(in Vec3 n, in Vec3 v, out Vec3 away, out Vec3 side, out Vec3 up)
        {
            float d = Vec3.Dot(v, n);
            away = d > 0 ? n * d : Vec3.Zero;
            Vec3 tangent = v - n * d, across = Vec3.Cross(n, Vec3.Up);
            float l = across.Length;
            side = l > 1e-5f ? across * (Vec3.Dot(tangent, across) / (l * l)) : tangent;
            up = tangent - side;
        }

        private bool Climb(in Vec3 center, float hh, float r, int mask, int me, float step, in Sweep wall, ref Vec3 moved, ref Vec3 left)
        {
            // Objeto solto não é degrau.
            if (_shapes[wall.Shape].Dynamic) return false;
            const float width = StepWidth + Skin; float high = step + Skin;
            var flat = new Vec3(left.X, 0, left.Z); float l = flat.Length;
            if (l < 1e-5f) return false;
            flat *= 1 / l;
            Vec3 at = center + moved, over = at + new Vec3(0, high, 0);
            if (Cast(at, hh, r, Vec3.Up, high, mask, me, Skin, false, out _)) return false;
            if (Cast(over, hh, r, flat, width, mask, me, Skin, false, out _)) return false;
            bool ground = Cast(over + flat * width, hh, r, new Vec3(0, -1, 0), high, mask, me, Skin, false, out var top);
            if (ground)
            {
                Vec3 rise = new Vec3(0, left.Y, 0), run = new Vec3(left.X, 0, left.Z);
                rise -= top.N * MathF.Min(0, Vec3.Dot(rise, top.N)); run -= top.N * MathF.Min(0, Vec3.Dot(run, top.N));
                if (rise.Y + run.Y >= 0 && top.N.Y < MaxSlope) return false;
            }
            float height = high - (ground ? top.T : high);
            left.Y -= height;
            Vec3 nudge = flat * MathF.Min(Vec3.Dot(flat, left), width);
            left -= nudge;
            moved += nudge; moved.Y += height;
            return true;
        }
    }
}
