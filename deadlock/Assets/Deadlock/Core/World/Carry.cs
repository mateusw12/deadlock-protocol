using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Objeto nas mãos de alguém. Enquanto dura, ele sai da física e a regra diz onde fica.</summary>
    public sealed class Carried
    {
        public LooseItem Item { get; internal set; }
        public CarryDef Def { get; internal set; }
        public int Prop => Item.Prop;
        /// <summary>Força juntada para o arremesso, de 0 a 1.</summary>
        public float Wind { get; internal set; }
        /// <summary>Segundos da batida em andamento; -1 sem batida.</summary>
        public float Swing { get; internal set; } = -1;
        internal bool Fresh = true;
        /// <summary>Metade do tamanho, já na escala da peça.</summary>
        public Vec3 Half { get; internal set; }
    }

    public sealed partial class Fixtures
    {
        /// <summary>Alcance da mão, no chão, e folga da mira: cosseno de 38 graus.</summary>
        public const float CarryReach = 1.9f, CarryAim = 0.79f;

        /// <summary>O objeto que se pega olhando para lá, e o quanto ele está no centro da mira.</summary>
        internal LooseItem Reachable(Vec3 eye, Vec3 feet, Vec3 f, out float aim)
        {
            LooseItem best = null; aim = CarryAim;
            foreach (var o in Loose)
            {
                if (o.Gone || o.Held || CarryDef.Get(_level.Props[o.Prop].Id) == null) continue;
                Vec3 p = _phys.GetPose(o.Body).Pos;
                if (Vec3.Flat(p, feet) > CarryReach || p.Y < feet.Y - 0.6f || p.Y > feet.Y + 1.9f) continue;
                Vec3 d = p - eye; float l = d.Length, k = l > 0 ? Vec3.Dot(d * (1 / l), f) : 1;
                if (k <= aim || l > 0 && _phys.Raycast(eye, d * (1 / l), l, G.Sight, out _, true, o.Body)) continue;
                best = o; aim = k;
            }
            return best;
        }

        internal Carried Grab(LooseItem o)
        {
            var place = _level.Props[o.Prop];
            o.Held = true; o.Moving = true; o.Quiet = 0; o.Vy = 0;
            _phys.SetEnabled(o.Body, false);
            return new Carried { Item = o, Def = CarryDef.Get(place.Id), Half = Props.Get(place.Id).Size * (place.Scale / 2) };
        }

        /// <summary>Põe o objeto preso num ponto, virado para `yaw`.</summary>
        internal void Pose(LooseItem o, Vec3 at, float yaw, float tilt = 0)
        {
            PhysicsRules.Euler(tilt, yaw, 0, out float x, out float y, out float z, out float w);
            _phys.SetBox(o.Body, at, x, y, z, w);
        }

        /// <summary>Devolve à física, com a velocidade dada.</summary>
        internal void Release(LooseItem o, Vec3 v, Vec3 spin)
        {
            o.Held = false; o.Vy = 0;
            if (o.Gone) return;
            _phys.SetEnabled(o.Body, true);
            _phys.SetVelocity(o.Body, v, spin);
        }

        internal Vec3 Where(LooseItem o) => _phys.GetPose(o.Body).Pos;
        internal Vec3 Pace(LooseItem o) => _phys.GetPose(o.Body).Vel;
        internal bool Resting(LooseItem o) => _phys.GetPose(o.Body).Sleeping;
        internal void Deflect(LooseItem o, Vec3 v) => _phys.SetVelocity(o.Body, v, _phys.GetPose(o.Body).AngVel);

        /// <summary>Gasta o objeto; verdadeiro se ele se desfez.</summary>
        internal bool Spend(LooseItem o, float wear, Vec3 dir)
        {
            if (!Wear(o, wear, dir)) return false;
            Sweep();
            return true;
        }

        /// <summary>Tiro no que explode, ainda nas mãos: estoura ali.</summary>
        internal bool Prick(LooseItem o, float power, Author by)
        {
            if (CanisterOf(o.Prop) is Canister can) { if (can.Charge <= 0) return false; var at = Where(o); Pierce(can, at, by.Who != null ? (at - by.Who.Pos).Normalized : new Vec3(0, 0, 1), power, by); return true; }
            var b = ChargeOf(o.Prop);
            if (b == null || b.Fuse >= 0 || Mirror) return false;
            b.Left -= power;
            if (b.Left <= 0) { b.Fuse = 0.04f; b.By = by; }
            return true;
        }

        /// <summary>Vidro que o objeto arremessado encontra no caminho.</summary>
        internal void Smash(Vec3 at, Vec3 v)
        {
            float l = v.Length;
            if (l > 0 && _phys.Raycast(at, v * (1 / l), 1, G.Glass, out var hit) && hit.Tag.Pane >= 0) Shatter(hit.Tag.Pane, at + v * (hit.Dist / l), v * (1 / l));
        }
    }

    public partial class Simulation
    {
        /// <summary>Quanto dura cada parte da batida e o alcance dela.</summary>
        public const float BlowWindup = 0.2f;
        private const float BlowReach = 2.1f, BlowArc = 0.72f;
        /// <summary>Segundos até a força máxima, a força mínima e a velocidade abaixo da qual ele não machuca mais.</summary>
        private const float WindTime = 0.7f, Weakest = 0.35f, Harmless = 3.5f;
        /// <summary>Quantas batidas ou tiros bem dados um objeto que quebra aguenta nas mãos.</summary>
        private const float BlowWear = 0.34f;

        private sealed class Flying
        {
            public LooseItem Item; public CarryDef Def; public Author By; public Vec3 At, V, Half; public float Age;
            /// <summary>Quem ele já acertou.</summary>
            public readonly List<int> Struck = new List<int>();
        }
        private readonly List<Flying> _flying = new List<Flying>();

        private void Haul(Human h, float dt, PlayerInput input)
        {
            var c = h.Carry; var p = h.Player;
            if (c.Swing >= 0)
            {
                float was = c.Swing; c.Swing += dt;
                if (was < BlowWindup && c.Swing >= BlowWindup) { Blow(h, c); if (h.Carry == null) return; }
                if (c.Swing >= c.Def.Interval) c.Swing = -1;
                c.Wind = 0;
                return;
            }
            var can = Fixtures.CanisterOf(c.Prop);
            if (input.Spray && can != null) { c.Wind = 0; Spray(h, c, can, dt); return; }
            if (can != null && can.Open < PinOut) can.Open = 0;
            // O botão que ainda vinha apertado da arma não conta.
            if (!input.Fire && !input.Aim) c.Fresh = false;
            if (c.Fresh) return;
            if (input.Fire || input.FireTap) { c.Wind = 0; c.Swing = 0; h.Emit(new CarryBlow { Prop = c.Prop, Seconds = c.Def.Interval, Windup = BlowWindup }); return; }
            if (input.Aim) c.Wind = MathF.Min(1, c.Wind + dt / WindTime);
            else if (c.Wind > 0) Hurl(h, c);
        }

        /// <summary>A batida chega: o adversário mais no centro, ou o que houver na frente.</summary>
        private void Blow(Human h, Carried c)
        {
            var p = h.Player; Axes(p, out Vec3 f, out _, out _); Vec3 eye = p.Eye; var by = new Author(h.Me, CauseId.Thing); h.Me.Safe = false;
            ITargetView foe = null; float best = BlowArc; Vec3 spot = default;
            foreach (var t in Bodies())
            {
                if (t == h.Me || !t.Alive || !Harms(h.Me, t.Team)) continue;
                var chest = new Vec3(t.Pos.X, t.Pos.Y + (t.Crouched ? 0.7f : 1.15f), t.Pos.Z); Vec3 d = chest - eye; float l = d.Length, k = l > 0 ? Vec3.Dot(d * (1 / l), f) : 1;
                if (l > BlowReach || k <= best || !Phys.Clear(eye, chest, G.Sight)) continue;
                foe = t; best = k; spot = chest;
            }
            var way = new Vec3(f.X, 0, f.Z).Normalized;
            if (foe != null) Struck(foe, c.Def.Blow, spot, way, by, c.Def.Stagger, 2);
            else
            {
                if (!Phys.Raycast(eye, f, BlowReach - 0.3f, AimMask(h), out var hit, true, p.Body)) return;
                Vec3 at = eye + f * hit.Dist;
                Fixtures.Stab(at, f, hit.Tag, by);
                Emit(new Impact { P = at, N = hit.Normal, Surface = hit.Tag.Surface, Prop = hit.Tag.Prop, ByPlayer = true, Blade = true, Blunt = true }, -2 - h.Crew);
            }
            Noise(h.Me, c.Def.Loud * 0.6f, p.Pos);
            if (!float.IsPositiveInfinity(c.Item.Left) && Fixtures.Spend(c.Item, Life(c.Item) * BlowWear, way)) Lose(h);
        }
        /// <summary>Todos que um objeto pode acertar.</summary>
        private IEnumerable<ITargetView> Bodies() { foreach (var h in Humans) yield return h.Me; foreach (var e in Enemies) yield return e; }
        private float Life(LooseItem o) => Breakable.Get(Level.Props[o.Prop].Id)?.Health ?? 0;

        private void Struck(ITargetView t, float damage, Vec3 at, Vec3 dir, Author by, float stagger, float shove)
        {
            var h = HumanOf(t.Id);
            if (h != null) { HurtPlayer(h, damage, at - dir, null, dir, by, 1.2f, at, false, true); if (h.Player.Alive && Open(h, by.Who)) { h.Player.Shove(dir.X * shove, 0.6f, dir.Z * shove); if (stagger > 0.4f) h.Emit(new Shocked { Strength = 0.25f, From = at - dir }); } return; }
            var e = EnemyOf(t.Id);
            if (e == null) return;
            HurtEnemy(e.Id, damage, false, at, dir, false, by, 0, true);
            if (!e.Alive || e.Safe) return;
            e.Shove(dir.X * shove, dir.Z * shove, stagger);
            Emit(new EnemyStunned { Id = e.Id, Seconds = stagger });
        }

        // ---------------------------------------------------------------- pegar e soltar

        private LooseItem AimedThing(Human h, out float aim)
        {
            aim = -1; var p = h.Player;
            if (h.Carry != null || !p.Alive || p.Climbing || p.Shield || p.VisorBusy || (p.Holding && p.Hand.Phase != HandPhase.Idle)) return null;
            Axes(p, out Vec3 f, out _, out _);
            return Fixtures.Reachable(p.Eye, p.Pos, f, out aim);
        }

        private void TakeThing(Human h, LooseItem o)
        {
            var p = h.Player;
            p.Weapon.Holster(); if (p.Weapon.Reloading > 0) h.Emit(new ReloadEnd { Cut = true });
            p.Melee.Cancel(); p.Stow(h.Emit); p.Aim = 0;
            h.Carry = Fixtures.Grab(o); p.Load = h.Carry.Def;
            _flying.RemoveAll(x => x.Item == o);
            Hold(h);
            Emit(new PropTaken { Prop = o.Prop, By = h.Me.Id, P = Fixtures.Where(o) });
        }

        /// <summary>Onde o objeto fica para quem olha de fora: na frente do peito.</summary>
        private void Hold(Human h)
        {
            var p = h.Player; var c = h.Carry; float s = MathF.Sin(p.Yaw), k = MathF.Cos(p.Yaw), far = 0.4f + c.Half.Z;
            Fixtures.Pose(c.Item, new Vec3(p.Pos.X - s * far, p.Pos.Y + p.Height * 0.62f, p.Pos.Z - k * far), p.Yaw);
        }

        /// <summary>Ponto livre à frente para soltar o objeto sem enfiá-lo na parede.</summary>
        private Vec3 Ahead(Human h, Vec3 from, Vec3 dir, float want)
        {
            var c = h.Carry; float bulk = MathF.Max(c.Half.X, c.Half.Z), room = Phys.Raycast(from, dir, want + bulk, G.Solid, out var hit) ? MathF.Max(0, hit.Dist - bulk - 0.05f) : want;
            return from + dir * MathF.Min(want, room);
        }

        private void Hurl(Human h, Carried c)
        {
            var p = h.Player; Axes(p, out Vec3 f, out Vec3 r, out _); float force = Weakest + (1 - Weakest) * c.Wind;
            Vec3 at = Ahead(h, p.Eye + new Vec3(0, -0.12f, 0), f, 0.45f + c.Half.Z), v = f * (c.Def.Speed * force) + new Vec3(p.Vel.X, 0, p.Vel.Z) * 0.6f; v.Y += 1.4f;
            bool round = Wheels.Is(Level.Props[c.Prop].Id);
            // O pneu sai em pé e já rodando no sentido em que vai.
            Fixtures.Pose(c.Item, at, round ? p.Yaw + MathF.PI / 2 : p.Yaw);
            Send(c.Item, c.Def, c.Half, new Author(h.Me, CauseId.Thing), at, v, r * (round ? -v.Length / MathF.Max(0.1f, c.Half.Y) : -4 * force));
            h.Me.Safe = false;
            Lose(h);
        }
        private void Send(LooseItem o, CarryDef def, Vec3 half, Author by, Vec3 at, Vec3 v, Vec3 spin)
        {
            Fixtures.Release(o, v, spin);
            _flying.Add(new Flying { Item = o, Def = def, By = by, At = at, V = v, Half = half });
            Emit(new PropThrown { Prop = o.Prop, By = by.Who.Id, P = at, Heavy = def.Heavy });
        }

        /// <summary>Põe no chão, sem força.</summary>
        private void PutDown(Human h, bool draw = true)
        {
            var c = h.Carry; var p = h.Player;
            if (!c.Item.Gone)
            {
                var way = new Vec3(-MathF.Sin(p.Yaw), 0, -MathF.Cos(p.Yaw)); var at = Ahead(h, p.Pos + new Vec3(0, MathF.Max(0.5f, c.Half.Y + 0.05f), 0), way, 0.45f + c.Half.Z);
                Fixtures.Pose(c.Item, at, p.Yaw);
                Fixtures.Release(c.Item, new Vec3(p.Vel.X * 0.4f, 0, p.Vel.Z * 0.4f), Vec3.Zero);
            }
            Lose(h, draw);
        }
        /// <summary>As mãos ficam livres e a arma volta.</summary>
        private void Lose(Human h, bool draw = true)
        {
            h.Carry = null; h.Player.Load = null;
            if (draw && h.Player.Alive) h.Player.Draw(h.Emit);
        }

        /// <summary>Tiro ou golpe de frente: parte fica no objeto, que se gasta; o que explode estoura ali mesmo.</summary>
        private float Shielded(Human h, float amount, Vec3 from, Author by)
        {
            var c = h.Carry; var p = h.Player;
            if (c == null || GrenadesRules.Facing(p.Yaw, 0, p.Pos, new Vec3(from.X, p.Pos.Y, from.Z)) < 0.6f) return amount;
            if (Fixtures.Prick(c.Item, amount, by)) return amount;
            var o = c.Item; float left = amount * (1 - c.Def.Cover);
            if (!float.IsPositiveInfinity(o.Left) && c.Def.Cover > 0 && Fixtures.Spend(o, amount, (p.Pos - from).Normalized)) Lose(h);
            return left;
        }

        // ---------------------------------------------------------------- passo

        /// <summary>Antes de a física andar: quem leva acompanha o objeto, e quem não pode mais larga.</summary>
        private void CarryHeld()
        {
            foreach (var h in Humans)
            {
                if (h.Carry == null) continue;
                if (h.Carry.Item.Gone) Lose(h);
                else if (!h.Player.Alive || h.Player.Climbing) PutDown(h);
                else Hold(h);
            }
            for (int i = _hurls.Count - 1; i >= 0; i--) if (!Lug(_hurls[i])) _hurls.RemoveAt(i);
            foreach (var x in _flying) { x.At = Fixtures.Where(x.Item); x.V = Fixtures.Pace(x.Item); }
        }

        /// <summary>Depois da física: em quem e no que os arremessados bateram.</summary>
        private void CarryFlown(float dt)
        {
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                var x = _flying[i];
                x.Age += dt;
                if (x.Item.Gone || x.Item.Held || x.Age > 6 || Fixtures.Resting(x.Item)) { _flying.RemoveAt(i); continue; }
                Vec3 now = Fixtures.Where(x.Item), v = Fixtures.Pace(x.Item); float speed = x.V.Length;
                if (speed < Harmless) continue;
                if (Touch(x, now, speed)) { if (x.Item.Gone) _flying.RemoveAt(i); continue; }
                Fixtures.Smash(now, x.V);
                // Freada brusca: bateu em algo firme.
                if ((v - x.V).Length < 3) continue;
                Noise(x.By.Who, x.Def.Loud, now); Fixtures.Dent(x.Item, speed, x.By);
                if (x.Def.Frail && speed > 5 && Fixtures.Spend(x.Item, 1e6f, x.V * (1 / speed))) _flying.RemoveAt(i);
            }
        }

        private bool Touch(Flying x, Vec3 now, float speed)
        {
            float bulk = (x.Half.X + x.Half.Y + x.Half.Z) / 3;
            foreach (var t in Bodies())
            {
                if (t == x.By.Who || !t.Alive || !Harms(x.By.Who, t.Team) || x.Struck.Contains(t.Id)) continue;
                float tall = t.Crouched ? 1.2f : 1.75f; Vec3 mid = (x.At + now) * 0.5f;
                if (mid.Y < t.Pos.Y - bulk || mid.Y > t.Pos.Y + tall + bulk) continue;
                // Ponto do trecho voado mais perto do eixo do corpo.
                float ax = x.At.X - t.Pos.X, az = x.At.Z - t.Pos.Z, dx = now.X - x.At.X, dz = now.Z - x.At.Z, l = dx * dx + dz * dz, k = l > 1e-8f ? Mathx.Clamp(-(ax * dx + az * dz) / l, 0, 1) : 0;
                if (Mathx.Hypot(ax + dx * k, az + dz * k) > 0.38f + bulk) continue;
                // Só quem está no rumo dele: o que passou não acerta de costas.
                if (x.V.X * -ax + x.V.Z * -az < 0) continue;
                x.Struck.Add(t.Id);
                var way = new Vec3(x.V.X, 0, x.V.Z).Normalized; float force = Mathx.Clamp(speed / x.Def.Speed, 0.3f, 1);
                Struck(t, x.Def.Throw * force, new Vec3(t.Pos.X, Mathx.Clamp(now.Y, t.Pos.Y + 0.3f, t.Pos.Y + tall - 0.2f), t.Pos.Z), way, x.By, x.Def.Stagger * force, 2.6f * force);
                Noise(x.By.Who, x.Def.Loud, now); Fixtures.Dent(x.Item, speed, x.By);
                if (!x.Def.Frail || !Fixtures.Spend(x.Item, 1e6f, way)) Fixtures.Deflect(x.Item, new Vec3(-x.V.X * 0.15f, MathF.Max(0.8f, x.V.Y * 0.3f), -x.V.Z * 0.15f));
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- bots

        /// <summary>Bot com um objeto acima da cabeça, prestes a jogar.</summary>
        private sealed class Lugging { public Enemy By; public Carried Load; public ITargetView At; public float Left; }
        private readonly List<Lugging> _hurls = new List<Lugging>();
        private const float LugTime = 0.6f;

        /// <summary>Um objeto ao alcance do bot e com caminho livre até o adversário. Verdadeiro se ele pegou.</summary>
        private bool BotGrab(Enemy e, ITargetView at)
        {
            LooseItem best = null; float near = 1.9f;
            foreach (var o in Fixtures.Loose)
            {
                if (o.Gone || o.Held) continue;
                string id = Level.Props[o.Prop].Id; var d = CarryDef.Get(id);
                // Botijão na mão de bot seria suicídio, e papelão não assusta ninguém.
                if (d == null || d.Throw < 15 || Props.Explosive.Contains(id)) continue;
                Vec3 p = Fixtures.Where(o); float l = Vec3.Flat(p, e.Pos);
                if (l < near && MathF.Abs(p.Y - e.Pos.Y) < 1.2f) { near = l; best = o; }
            }
            if (best == null || !Phys.Clear(new Vec3(e.Pos.X, e.EyeY + 0.3f, e.Pos.Z), new Vec3(at.Pos.X, at.Pos.Y + 1.2f, at.Pos.Z), G.Solid)) return false;
            _flying.RemoveAll(x => x.Item == best);
            _hurls.Add(new Lugging { By = e, Load = Fixtures.Grab(best), At = at, Left = LugTime });
            Emit(new PropTaken { Prop = best.Prop, By = e.Id, P = e.Pos });
            return true;
        }

        private bool Lug(Lugging l)
        {
            var e = l.By; var c = l.Load;
            if (c.Item.Gone) { e.Hauling = false; return false; }
            float s = MathF.Sin(e.Yaw), k = MathF.Cos(e.Yaw); var at = new Vec3(e.Pos.X - s * 0.35f, e.Pos.Y + e.BodyHeight + 0.12f + c.Half.Y, e.Pos.Z - k * 0.35f);
            Fixtures.Pose(c.Item, at, e.Yaw);
            bool can = e.Alive && e.Stunned <= 0 && !e.Climbing;
            if (can && (l.Left -= SimulationRules.FixedDt) > 0) return true;
            e.Hauling = false;
            if (!can || !l.At.Alive) { Fixtures.Release(c.Item, new Vec3(e.Vel.X, 0, e.Vel.Z), Vec3.Zero); return false; }
            // Compensa a queda no caminho; a mão treme conforme a dificuldade.
            Vec3 to = new Vec3(l.At.Pos.X, l.At.Pos.Y + (l.At.Crouched ? 0.7f : 1.1f), l.At.Pos.Z) - at; float flat = Mathx.Hypot(to.X, to.Z), speed = c.Def.Speed, time = flat / speed, miss = 0.06f / Level.Difficulty.Accuracy;
            var v = new Vec3(to.X / MathF.Max(0.1f, time), to.Y / MathF.Max(0.1f, time) + 6 * time, to.Z / MathF.Max(0.1f, time));
            v.X += Rng.Range(-miss, miss) * speed; v.Z += Rng.Range(-miss, miss) * speed;
            Send(c.Item, c.Def, c.Half, new Author(e, CauseId.Thing), at, v, new Vec3(-k * 4, 0, s * 4));
            e.Safe = false;
            return false;
        }

        /// <summary>Objeto que vem na direção deste bot e chega em menos de um segundo: para que lado sair.</summary>
        private Vec3? Incoming(Enemy e)
        {
            foreach (var x in _flying)
            {
                if (x.By.Who == e || !Harms(x.By.Who, e.Team) || x.Struck.Contains(e.Id)) continue;
                float speed = Mathx.Hypot(x.V.X, x.V.Z), dx = e.Pos.X - x.At.X, dz = e.Pos.Z - x.At.Z;
                if (speed < 5) continue;
                float ux = x.V.X / speed, uz = x.V.Z / speed, along = dx * ux + dz * uz, side = dx * uz - dz * ux;
                if (along < 0 || along > speed || MathF.Abs(side) > 1.1f) continue;
                // O próprio objeto não conta como parede.
                Vec3 eye = new Vec3(e.Pos.X, e.EyeY, e.Pos.Z) - x.At; float far = eye.Length;
                if (far > 0 && Phys.Raycast(x.At, eye * (1 / far), far, G.Sight, out _, true, x.Item.Body)) continue;
                float k = side >= 0 ? 1 : -1;
                return new Vec3(uz * k, 0, -ux * k);
            }
            return null;
        }

        /// <summary>Rodada nova: ninguém começa com um objeto nas mãos.</summary>
        private void CarryClear() { foreach (var h in Humans) if (h.Carry != null) PutDown(h, false); foreach (var l in _hurls) { l.By.Hauling = false; if (!l.Load.Item.Gone) Fixtures.Release(l.Load.Item, Vec3.Zero, Vec3.Zero); } _hurls.Clear(); _flying.Clear(); }
    }

    /// <summary>Objetos redondos em volta do eixo Z do modelo: rolam em pé.</summary>
    public static class Wheels { public static bool Is(string prop) => prop == "old_tyre"; }
}
