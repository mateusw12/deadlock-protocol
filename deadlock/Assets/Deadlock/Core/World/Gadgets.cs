using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Móvel fixo que reage: máquina, computador, geladeira, banco e bebedouro. A colisão é a da fase e não muda nunca.</summary>
    public sealed class Gadget
    {
        /// <summary>Posição em LevelDef.Models.</summary>
        public int Model;
        public Reaction Of;
        /// <summary>Pé do modelo, metade do tamanho e o giro dele.</summary>
        public Vec3 P, Half;
        public float Cos, Sin;
        public float Left;
        public int Cans;
        /// <summary>Vidraça que estilhaça junto, ou -1.</summary>
        public int Pane = -1;
        /// <summary>Porta dele em Fixtures.Doors, ou nula.</summary>
        public Door Door;
        public bool Worn, Broken;
        /// <summary>Água no galão e altura do furo mais baixo, de 0 a 1.</summary>
        public float Level = 1, Hole = 1;
        public bool Leaking => Of.Water && Level > Hole;
        internal float Shaken;

        public Vec3 In(Vec3 w) { float x = w.X - P.X, z = w.Z - P.Z; return new Vec3(x * Cos - z * Sin, w.Y - P.Y, x * Sin + z * Cos); }
        public Vec3 Out(Vec3 l) => new Vec3(P.X + l.X * Cos + l.Z * Sin, P.Y + l.Y, P.Z - l.X * Sin + l.Z * Cos);
    }

    public sealed partial class Fixtures
    {
        /// <summary>Na ordem de LevelDef.Models; a posição na lista é a de GadgetHit.</summary>
        public readonly List<Gadget> Gadgets = new List<Gadget>();
        /// <summary>Folga da caixa: a bala para na colisão, rente ao desenho.</summary>
        private const float GadgetSlack = 0.04f;
        /// <summary>Desgaste de uma explosão colada num móvel; cai com o quadrado da distância.</summary>
        private const float GadgetBlast = 420;
        private int _canned;

        private void FindGadgets()
        {
            for (int i = 0; i < _level.Models.Count; i++)
            {
                var m = _level.Models[i]; var of = Reaction.Get(m.Id);
                if (of == null) continue;
                var g = new Gadget { Model = i, Of = of, P = m.P, Half = Props.Get(m.Id).Size * (m.Scale / 2), Cos = MathF.Cos(m.Ry), Sin = MathF.Sin(m.Ry), Left = of.Health, Cans = of.Cans };
                for (int k = 0; k < Panes.Count; k++) if (Holds(g, Panes[k].Def.P, 0.05f)) g.Pane = k;
                if (of.DoorW > 0)
                {
                    var def = new DoorDef { P = g.Out(of.Hinge), W = of.DoorW, H = of.DoorH, Ry = m.Ry, Hand = 1, Style = DoorStyle.Steel, Kind = DoorKind.Swing, Group = -1 - Gadgets.Count };
                    var tag = ColliderTag.Default; tag.Surface = SurfaceKind.Metal; var size = new Vec3(def.W, def.H, LeafThick); Vec3 mid = g.Out(new Vec3(of.Hinge.X + def.W / 2, of.Hinge.Y, of.Hinge.Z));
                    var d = g.Door = new Door { Group = def.Group, Kind = def.Kind, P = new Vec3(mid.X, m.P.Y, mid.Z), Nx = g.Sin, Nz = g.Cos, Width = def.W, Height = def.H, Side = -1, Gadget = Gadgets.Count };
                    d.Leaves.Add(new DoorLeaf { Def = def, Body = _phys.CreateBox(def.P, size, 0, 0, 0, 1, G.Door, tag) }); Doors.Add(d); Place(d);
                }
                Gadgets.Add(g);
            }
        }

        /// <summary>Na primeira vez que abre, cai o que estava solto dentro.</summary>
        private void Opened(Door d) { int i = d.Gadget; var g = Gadgets[i]; if (!Mirror && d.Open && !g.Broken) for (int n = Math.Min(g.Cans, g.Of.Spill); n > 0; n--) Can(i, new Vec3(d.Nx, 0, d.Nz)); }

        /// <summary>Porta de móvel: abre até o fim e, se alguém encosta, cede para o lado em que sobra espaço. Bot não a abre nem espera por ela.</summary>
        private void Hatch(Door d, float dt, IReadOnlyList<Player> players, IReadOnlyList<Enemy> bots)
        {
            if (Gadgets[d.Gadget].Broken) return;
            float was = d.At; int push = 0;
            if (!Mirror && d.Open)
            {
                for (int i = 0; i < players.Count && push == 0; i++) if (players[i].Alive) push = Shoved(d, players[i].Pos);
                for (int i = 0; i < bots.Count && push == 0; i++) if (bots[i].Alive) push = Shoved(d, bots[i].Pos);
            }
            if (push != 0) { d.At = d.Rest = Mathx.Clamp(d.At + push * dt * 5, 0.06f, 1); d.Speed = 0; }
            else
            {
                float goal = d.Open ? d.Rest : 0, gap = MathF.Abs(goal - d.At);
                if (gap == 0) { d.Speed = 0; return; }
                d.Speed = MathF.Max(MathF.Min(2.6f, d.Speed + dt * 9), 0.05f); float v = MathF.Min(d.Speed, MathF.Max(0.3f, gap * 7)); d.At = gap <= v * dt ? goal : d.At + MathF.Sign(goal - d.At) * v * dt;
                if (d.At == goal) _emit(new DoorStop { Kind = d.Kind, Open = d.Open, P = new Vec3(d.P.X, d.P.Y + 1, d.P.Z) });
            }
            if (d.At != was) Place(d);
        }
        /// <summary>Para que lado a folha foge de um corpo: 1 abre, -1 fecha, 0 não encosta.</summary>
        private static int Shoved(Door d, Vec3 p)
        {
            if (MathF.Abs(p.Y - d.P.Y) > 1.2f) return 0;
            var def = d.Leaves[0].Def;
            if (GapTo(def, d, d.At, p) >= BodyR + LeafThick) return 0;
            return GapTo(def, d, MathF.Min(1, d.At + 0.03f), p) >= GapTo(def, d, d.At - 0.03f, p) ? 1 : -1;
        }

        private static bool Holds(Gadget g, Vec3 p, float slack) { Vec3 l = g.In(p); return MathF.Abs(l.X) < g.Half.X + slack && l.Y > -slack && l.Y < g.Half.Y * 2 + slack && MathF.Abs(l.Z) < g.Half.Z + slack; }

        /// <summary>Onde o trecho `o` a `o + d * len` entra na caixa do móvel.</summary>
        private static bool Enters(Gadget g, Vec3 o, Vec3 d, float len, out float t)
        {
            Vec3 a = g.In(o), v = new Vec3(d.X * g.Cos - d.Z * g.Sin, d.Y, d.X * g.Sin + d.Z * g.Cos); float near = 0, far = len; t = 0;
            if (!Slab(a.X, v.X, -g.Half.X - GadgetSlack, g.Half.X + GadgetSlack, ref near, ref far) || !Slab(a.Y, v.Y, 0, g.Half.Y * 2 + GadgetSlack, ref near, ref far) || !Slab(a.Z, v.Z, -g.Half.Z - GadgetSlack, g.Half.Z + GadgetSlack, ref near, ref far)) return false;
            t = near; return true;
        }
        private static bool Slab(float p, float v, float lo, float hi, ref float near, ref float far)
        {
            if (MathF.Abs(v) < 1e-6f) return p >= lo && p <= hi;
            float a = (lo - p) / v, b = (hi - p) / v; near = MathF.Max(near, MathF.Min(a, b)); far = MathF.Min(far, MathF.Max(a, b)); return near <= far;
        }

        /// <summary>Tiro: tudo o que ele cruza até onde parou.</summary>
        private void ShootGadgets(Vec3 o, Vec3 d, float len, float power)
        {
            if (Mirror) return;
            for (int i = 0; i < Gadgets.Count; i++)
            {
                var g = Gadgets[i];
                if (!Enters(g, o, d, len, out float t)) continue;
                Vec3 p = o + d * t; Pierce(i, p, d); Crash(g, p, d);
                if (g.Broken || g.Of.Bends) continue;
                if (g.Cans > 0 && g.Of.Power && (g.Shaken += power) >= Reaction.PerCan) { g.Shaken -= Reaction.PerCan; Can(i, d); }
                Hurt(i, power, p, d);
                if (power >= Reaction.Jolt) Spring(g);
            }
        }
        /// <summary>A vidraça fica logo atrás da colisão, que para a bala antes dela: quem acerta a frente do vidro o estilhaça.</summary>
        private void Crash(Gadget g, Vec3 p, Vec3 d)
        {
            if (g.Pane < 0 || Panes[g.Pane].Broken) return;
            var of = Panes[g.Pane].Def; Vec3 a = g.In(p), c = g.In(of.P);
            if (MathF.Abs(a.X - c.X) < of.S.X / 2 && MathF.Abs(a.Y - c.Y) < of.S.Y / 2 && a.Z > c.Z - 0.05f) Shatter(g.Pane, p, d);
        }
        private void Spring(Gadget g) { if (g.Door != null && !g.Broken && !g.Door.Open) Toggle(g.Door, g.P); }
        /// <summary>Quebrada, a porta fica onde está no modelo estragado.</summary>
        private void Jam(Gadget g) { if (g.Door == null) return; g.Door.Open = true; g.Door.At = g.Of.Ajar; Place(g.Door); }

        /// <summary>Faca, coronhada ou objeto na mão: só o primeiro móvel no rumo do golpe.</summary>
        private void KnockGadget(Vec3 at, Vec3 d)
        {
            if (Mirror) return;
            const float back = 1.1f; int hit = -1; float best = float.PositiveInfinity;
            for (int i = 0; i < Gadgets.Count; i++) if (Enters(Gadgets[i], at - d * back, d, back + 0.05f, out float t) && t < best) { best = t; hit = i; }
            if (hit < 0) return;
            var g = Gadgets[hit]; Crash(g, at, d);
            if (g.Cans > 0 && g.Of.Power) Can(hit, d);
            if (!g.Broken && !g.Of.Bends) Hurt(hit, Reaction.Blow, at, d);
        }

        private void BlastGadgets(Vec3 at, float s)
        {
            float reach = BlastReach * s;
            for (int i = 0; i < Gadgets.Count; i++)
            {
                var g = Gadgets[i];
                if (g.Broken) continue;
                // Mede até a face mais perto: a caixa de uma máquina é larga.
                Vec3 l = g.In(at), near = g.Out(new Vec3(Mathx.Clamp(l.X, -g.Half.X, g.Half.X), Mathx.Clamp(l.Y, 0, g.Half.Y * 2), Mathx.Clamp(l.Z, -g.Half.Z, g.Half.Z))), v = near - at; float r = v.Length;
                if (r >= reach) continue;
                var from = new Vec3(at.X, at.Y + 0.2f, at.Z); Vec3 to = near - from; float n = to.Length;
                if (n > 0.15f && !_phys.Clear(from, from + to * ((n - 0.1f) / n), Walls)) continue;
                float k = 1 - r / reach; Vec3 dir = r > 0.01f ? v * (1 / r) : Vec3.Up;
                Hurt(i, GadgetBlast * s * k * k, near, dir);
                if (r < 4 * s) Spring(g);
            }
        }

        private void Hurt(int i, float power, Vec3 p, Vec3 d)
        {
            var g = Gadgets[i];
            g.Left -= power;
            if (g.Left > 0)
            {
                // Quem só entorta com explosão volta ao que era: pancada fraca não se soma.
                if (g.Of.Bends) { g.Left = g.Of.Health; return; }
                if (g.Worn || g.Left > g.Of.Health * Reaction.Worn) return;
                g.Worn = true; Tell(i, GadgetTurn.Worn, p, d); return;
            }
            g.Broken = true; g.Worn = true; Jam(g); Tell(i, GadgetTurn.Broke, p, d);
            if (g.Pane >= 0) Shatter(g.Pane, Panes[g.Pane].Def.P, d);
            if (g.Of.Water && g.Level > 0) { g.Level = g.Hole = 0; Tell(i, GadgetTurn.Dry, p, d); }
            for (int n = Math.Min(g.Cans, g.Of.Spill); n > 0; n--) Can(i, d);
        }

        private void Pierce(int i, Vec3 p, Vec3 d)
        {
            var g = Gadgets[i];
            if (!g.Of.Water || g.Broken) return;
            float h = (p.Y - g.P.Y - g.Of.WaterLow) / (g.Of.WaterHigh - g.Of.WaterLow);
            if (h < -0.1f || h > 1.1f) return;
            h = Mathx.Clamp(h, 0.04f, 1);
            if (h >= g.Hole || h >= g.Level) return;
            g.Hole = h; Tell(i, GadgetTurn.Leak, p, d);
        }

        /// <summary>A água desce até o furo, cada vez mais devagar.</summary>
        private void Drain(float dt)
        {
            for (int i = 0; i < Gadgets.Count; i++)
            {
                var g = Gadgets[i];
                if (!g.Leaking) continue;
                g.Level -= dt / Reaction.DrainTime * (0.35f + 1.3f * MathF.Sqrt(g.Level - g.Hole));
                if (g.Level > g.Hole) continue;
                g.Level = g.Hole;
                if (!Mirror) Tell(i, GadgetTurn.Dry, g.Out(new Vec3(0, g.Of.WaterLow, 0)), Vec3.Zero);
            }
        }

        private void Can(int i, Vec3 d)
        {
            var g = Gadgets[i]; g.Cans--; int slot = _canned++ % Reaction.MaxCans;
            _emit(new GadgetHit { Gadget = i, Turn = GadgetTurn.Can, P = g.Out(g.Of.Mouth), Dir = d, Can = slot });
        }
        private void Tell(int i, GadgetTurn turn, Vec3 p, Vec3 d) => _emit(new GadgetHit { Gadget = i, Turn = turn, P = p, Dir = d });

        /// <summary>O que o servidor contou; repetido, não muda nada.</summary>
        private void Apply(GadgetHit e)
        {
            if (e.Gadget < 0 || e.Gadget >= Gadgets.Count) return;
            var g = Gadgets[e.Gadget];
            switch (e.Turn)
            {
                case GadgetTurn.Worn: if (g.Worn) return; g.Worn = true; break;
                case GadgetTurn.Broke: if (g.Broken) return; g.Broken = g.Worn = true; g.Left = 0; Jam(g); break;
                case GadgetTurn.Can: if (g.Cans > 0) g.Cans--; break;
                case GadgetTurn.Leak: g.Hole = MathF.Min(g.Hole, Mathx.Clamp((e.P.Y - g.P.Y - g.Of.WaterLow) / (g.Of.WaterHigh - g.Of.WaterLow), 0.04f, 1)); break;
                case GadgetTurn.Dry: if (g.Broken) g.Hole = 0; g.Level = MathF.Min(g.Level, g.Hole); break;
            }
            _emit(e);
        }
    }
}
