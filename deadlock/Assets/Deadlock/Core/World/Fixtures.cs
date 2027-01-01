using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class DoorLeaf
    {
        public DoorDef Def;
        /// <summary>A folha e a barreira que só o jogador sente.</summary>
        public BodyId Body, Block;
    }

    /// <summary>Porta de uma ou duas folhas, ou portão. At vai de 0 (fechada) a 1.</summary>
    public sealed class Door
    {
        public int Group;
        public DoorKind Kind;
        public readonly List<DoorLeaf> Leaves = new List<DoorLeaf>();
        /// <summary>Meio do vão, no piso, e a direção que atravessa a parede.</summary>
        public Vec3 P;
        public float Nx, Nz, Width, Height;
        public bool Open;
        public float At, Speed;
        /// <summary>Lado para onde as folhas giram: 1 ou -1.</summary>
        public int Side = 1;
        public float Held;
        /// <summary>Folha já aberta: o jogador passa por ela em vez de ficar preso; bala continua batendo.</summary>
        public bool Soft;
        /// <summary>Porta de um móvel, pela posição em Fixtures.Gadgets; -1 é porta de parede. Não barra corpo nenhum: quem passa a empurra.</summary>
        public int Gadget = -1;
        /// <summary>Onde a porta de móvel descansa quando aberta.</summary>
        internal float Rest = 1;
    }
    public sealed class Pane { public PaneDef Def; public BodyId Body; public bool Broken; }
    public sealed class Tyre { public float X, Z, R, W; public bool Flat; /// <summary>0 cheio, 1 vazio.</summary>
        public float Sag; public float Speed, Leak; }
    public sealed class Vehicle
    {
        public int Prop; public Vehicle Tow; public Tyre[] Tyres; public Vec3 P; public float Ry;
        /// <summary>Altura, arfagem e rolagem atuais.</summary>
        public float Y, Pitch, Roll;
        /// <summary>Entre-eixos; o baú apoia a frente no cavalo ou nos pés.</summary>
        public float Front, Rear;
        public bool Dirty;
    }
    public sealed class Belt { public BeltDef Def; public bool On = true; public float Shift; }
    /// <summary>Luminária que quebra: a pendente do acervo, o poste ou uma peça acesa perto de uma luz da fase.</summary>
    public sealed class Lamp
    {
        /// <summary>Objeto em LevelDef.Props, ou -1 quando a peça é feita de sólidos.</summary>
        public int Prop = -1;
        /// <summary>Meio da parte acesa e metade do comprimento dela, para as tubulares.</summary>
        public Vec3 P, Half;
        public float R;
        /// <summary>Altura do fio acima de P; 0 não balança.</summary>
        public float Wire;
        /// <summary>O que apaga: luzes em LevelDef.Lights e sólidos acesos em LevelDef.Solids.</summary>
        public readonly List<int> Lights = new List<int>(), Glow = new List<int>();
        public bool Broken;
    }
    public sealed class LooseItem
    {
        public BodyId Body; public int Prop; public float Mass, Vy; public bool Moving; public float Half, Quiet;
        /// <summary>Quanto ainda aguenta; infinito não quebra.</summary>
        public float Left = float.PositiveInfinity;
        /// <summary>Já aparece estragado.</summary>
        public bool Worn;
        internal bool Gone;
        /// <summary>Nas mãos de alguém.</summary>
        public bool Held { get; internal set; }
    }
    /// <summary>Tambor que estourou neste passo.</summary>
    public readonly struct FixtureSignal { public readonly Vec3 P; public readonly Author By; public FixtureSignal(Vec3 p, Author by) { P = p; By = by; } }
    /// <summary>O que o botão de usar faria aqui.</summary>
    public enum UseHint { None, OpenDoor, CloseDoor, RaiseGate, LowerGate, StartBelt, StopBelt }

    public static class FixturesRules
    {
        public const float DropOnFlat = 0.28f;
        public static string Text(UseHint h)
        {
            switch (h)
            {
                case UseHint.OpenDoor: return "Abrir a porta";
                case UseHint.CloseDoor: return "Fechar a porta";
                case UseHint.RaiseGate: return "Levantar o portão";
                case UseHint.LowerGate: return "Baixar o portão";
                case UseHint.StartBelt: return "Ligar a esteira";
                case UseHint.StopBelt: return "Parar a esteira";
                default: return null;
            }
        }
    }

    /// <summary>Tudo o que reage na fase: portas, vidros, pneus, objetos soltos, tambores, luminárias e esteiras.</summary>
    public sealed partial class Fixtures
    {
        private const float UseReach = 2;
        /// <summary>Radianos de uma porta escancarada.</summary>
        public const float Wide = 1.66f;
        private const float LeafThick = 0.05f, BodyR = 0.36f;
        /// <summary>Altura do pé da porta e do portão acima do piso.</summary>
        private const float Gap = 0.012f;
        private const float BeltSpeed = 0.55f, BeltNear = 45, BlastReach = 8, LampR = 0.3f;
        private const int Walls = G.World;

        private sealed class Charge { public int Prop; public float Left, Fuse; public Author By; public bool Spent; }

        public readonly List<Door> Doors = new List<Door>();
        public readonly List<Pane> Panes = new List<Pane>();
        public readonly List<Vehicle> Vehicles = new List<Vehicle>();
        public readonly List<Belt> Belts = new List<Belt>();
        /// <summary>Objetos soltos, na ordem de LevelDef.Props.</summary>
        public readonly List<LooseItem> Loose = new List<LooseItem>();
        /// <summary>Luminárias que apagam; a posição na lista é a de LampHit.</summary>
        public readonly List<Lamp> Lamps = new List<Lamp>();
        private readonly List<Charge> _charges = new List<Charge>();
        private readonly List<FixtureSignal> _out = new List<FixtureSignal>();
        private readonly List<LooseItem> _on = new List<LooseItem>();
        /// <summary>Cópia de uma partida em rede: quem decide o que abre, quebra ou explode é o servidor, por Apply e Turn.</summary>
        public bool Mirror;
        /// <summary>Quem está com a tecla de usar apertada.</summary>
        private readonly HashSet<int> _held = new HashSet<int>();
        private readonly IPhysicsWorld _phys;
        private readonly LevelDef _level;
        private readonly Rng _rng;
        private readonly Action<SimEvent> _emit;

        public Fixtures(IPhysicsWorld phys, LevelDef level, Rng rng, Action<SimEvent> emit)
        {
            _phys = phys; _level = level; _rng = rng; _emit = emit;
            var f = level.Fixtures;
            foreach (var d in f.Doors)
            {
                bool lift = d.Kind == DoorKind.Lift;
                var tag = ColliderTag.Default; tag.Surface = d.Style == DoorStyle.Wood || d.Style == DoorStyle.Office ? SurfaceKind.Wood : SurfaceKind.Metal;
                var size = new Vec3(d.W, d.H, lift ? 0.08f : LeafThick);
                var leaf = new DoorLeaf { Def = d, Body = phys.CreateBox(d.P, size, 0, 0, 0, 1, G.Door, tag), Block = phys.CreateBox(d.P, size, 0, 0, 0, 1, PhysicsRules.DoorBody, tag) };
                var g = Doors.Find(o => o.Group == d.Group);
                if (g == null)
                {
                    float c = MathF.Cos(d.Ry), s = MathF.Sin(d.Ry), k = lift ? 0 : d.W / 2;
                    g = new Door { Group = d.Group, Kind = d.Kind, P = new Vec3(d.P.X + c * k, d.P.Y, d.P.Z - s * k), Nx = s, Nz = c, Width = d.W, Height = d.H, Open = d.Open, At = d.Open ? 1 : 0 };
                    Doors.Add(g);
                }
                else
                {
                    // Segunda folha: o meio do vão fica entre as duas dobradiças.
                    var a = g.Leaves[0].Def;
                    g.P.X = (a.P.X + d.P.X) / 2; g.P.Z = (a.P.Z + d.P.Z) / 2; g.Width += d.W;
                }
                g.Leaves.Add(leaf);
            }
            foreach (var d in Doors) Place(d);
            foreach (var def in f.Panes)
            {
                var tag = ColliderTag.Default; tag.Surface = SurfaceKind.Glass; tag.Pane = Panes.Count;
                Panes.Add(new Pane { Def = def, Body = phys.CreateBox(def.P, def.S, 0, MathF.Sin(def.Ry / 2), 0, MathF.Cos(def.Ry / 2), G.Glass, tag) });
            }
            FindLamps(); FindGadgets();
            var made = new List<Vehicle>();
            foreach (var v in f.Vehicles)
            {
                if (v.Prop < 0 || v.Prop >= level.Props.Count) continue;
                var p = level.Props[v.Prop];
                var wheels = Props.Wheels[p.Id]; var tyres = new Tyre[wheels.Length];
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < wheels.Length; i++)
                {
                    var w = wheels[i];
                    tyres[i] = new Tyre { X = w.X * p.Scale, Z = w.Z * p.Scale, R = w.R * p.Scale, W = w.W * p.Scale };
                    lo = MathF.Min(lo, tyres[i].Z); hi = MathF.Max(hi, tyres[i].Z);
                }
                float mid = (lo + hi) / 2, fs = 0, rs = 0, all = 0; int fn = 0, rn = 0;
                foreach (var t in tyres) { all += t.Z; if (t.Z < mid) { fs += t.Z; fn++; } else { rs += t.Z; rn++; } }
                bool trailer = p.Id.StartsWith("trailer", StringComparison.Ordinal);
                made.Add(new Vehicle
                {
                    Prop = v.Prop, Tyres = tyres, P = p.P, Ry = p.Ry,
                    Front = trailer ? -(Props.Get(p.Id).Size.Z / 2 - 0.13f) : fs / Math.Max(1, fn),
                    Rear = trailer ? all / tyres.Length : rs / Math.Max(1, rn),
                });
            }
            Vehicles.AddRange(made);
            for (int i = 0; i < f.Vehicles.Count && i < Vehicles.Count; i++) { int tow = f.Vehicles[i].Tow; if (tow >= 0) Vehicles[i].Tow = tow < Vehicles.Count ? Vehicles[tow] : null; }
            foreach (var def in f.Belts) Belts.Add(new Belt { Def = def });
            for (int i = 0; i < level.Props.Count; i++)
            {
                var p = level.Props[i];
                var body = phys.Loose(i);
                if (!body.Valid) continue;
                var info = Props.Get(p.Id);
                Loose.Add(new LooseItem { Body = body, Prop = i, Mass = info.Mass, Half = info.Size.Y * p.Scale / 2, Left = Breakable.Get(p.Id)?.Health ?? float.PositiveInfinity });
                if (Props.Explosive.Contains(p.Id)) _charges.Add(new Charge { Prop = i, Left = 45, Fuse = -1 });
                if (CanisterDef.Get(p.Id) is CanisterDef can) Canisters.Add(new Canister { Prop = i, Def = can, Left = can.Health, Charge = can.Seconds });
            }
        }

        // ---------------------------------------------------------------- luminárias

        /// <summary>Alcance de uma peça acesa até a luz dela e o quanto a sala escura reduz a visão de um bot.</summary>
        private const float GlowReach = 0.6f, DarkSight = 0.45f, WireR = 0.07f;
        /// <summary>Alguma luz já foi quebrada.</summary>
        public bool Dark => _dark;
        private bool _dark;

        /// <summary>Junta cada luz da fase à peça que se vê acesa. Fogo e luz sem peça (a que só preenche) ficam de fora.</summary>
        private void FindLamps()
        {
            var taken = new bool[_level.Lights.Count];
            for (int i = 0; i < _level.Props.Count; i++)
            {
                var p = _level.Props[i]; bool hung = p.Id == "hanging_industrial_lamp", post = p.Id == "street_lamp_01";
                if (!hung && !post) continue;
                var l = new Lamp { Prop = i, P = new Vec3(p.P.X, p.P.Y + (hung ? 0.3f : 3.6f * p.Scale), p.P.Z), R = LampR, Wire = hung ? 1.35f * p.Scale - 0.3f : 0 };
                for (int k = 0; k < taken.Length; k++)
                {
                    Vec3 at = _level.Lights[k].P; float dx = at.X - p.P.X, dz = at.Z - p.P.Z;
                    if (!taken[k] && dx * dx + dz * dz < 0.5f && MathF.Abs(at.Y - (hung ? p.P.Y : l.P.Y)) < 1.8f) { taken[k] = true; l.Lights.Add(k); }
                }
                // Poste sem luz já está apagado: a cidade está sem energia.
                if (hung || l.Lights.Count > 0) Lamps.Add(l);
            }
            var glow = new List<int>();
            for (int i = 0; i < _level.Solids.Count; i++) { var s = _level.Solids[i]; if (s.Visible && s.Unlit && !s.CastShadow && (s.Mat == "glowWhite" || s.Mat == "glowWarm" || s.Mat == "glowRed" || s.Mat == "glowAmber" || s.Mat == "flat") && MathF.Max(s.S.X, s.S.Z) < 3.2f && s.S.Y < 0.7f) glow.Add(i); }
            var owner = new Dictionary<int, Lamp>();
            for (int k = 0; k < taken.Length; k++)
            {
                if (taken[k]) continue;
                var light = _level.Lights[k]; Lamp l = null; Vec3 lo = default, hi = default;
                foreach (int i in glow)
                {
                    var s = _level.Solids[i]; Vec3 d = light.P - s.P; float c = MathF.Abs(MathF.Cos(s.Ry)), n = MathF.Abs(MathF.Sin(s.Ry)), hx = (s.S.X * c + s.S.Z * n) / 2, hy = s.S.Y / 2, hz = (s.S.X * n + s.S.Z * c) / 2;
                    if (light.Flicker && s.Mat == "glowAmber") continue; // brasa
                    float gx = MathF.Max(0, MathF.Abs(d.X) - hx), gy = MathF.Max(0, MathF.Abs(d.Y) - hy), gz = MathF.Max(0, MathF.Abs(d.Z) - hz);
                    if (gx * gx + gy * gy + gz * gz > GlowReach * GlowReach) continue;
                    if (owner.TryGetValue(i, out var other)) { if (!other.Lights.Contains(k)) other.Lights.Add(k); taken[k] = true; continue; }
                    if (taken[k]) continue; // a luz já é de uma peça vizinha
                    Vec3 a = new Vec3(s.P.X - hx, s.P.Y - hy, s.P.Z - hz), b = new Vec3(s.P.X + hx, s.P.Y + hy, s.P.Z + hz);
                    if (l == null) { l = new Lamp(); l.Lights.Add(k); lo = a; hi = b; }
                    else { lo = new Vec3(MathF.Min(lo.X, a.X), MathF.Min(lo.Y, a.Y), MathF.Min(lo.Z, a.Z)); hi = new Vec3(MathF.Max(hi.X, b.X), MathF.Max(hi.Y, b.Y), MathF.Max(hi.Z, b.Z)); }
                    l.Glow.Add(i);
                }
                if (l == null) continue;
                foreach (int i in l.Glow) owner[i] = l;
                Vec3 size = hi - lo; l.P = (lo + hi) * 0.5f; bool alongX = size.X >= size.Z; float wide = MathF.Max(MathF.Min(size.X, size.Z), size.Y) / 2; l.R = MathF.Max(0.09f, wide + 0.03f);
                float half = MathF.Max(0, MathF.Max(size.X, size.Z) / 2 - wide); l.Half = alongX ? new Vec3(half, 0, 0) : new Vec3(0, 0, half);
                Lamps.Add(l);
            }
        }

        /// <summary>Distância entre o trecho de tiro `o` a `o + d * len` e o segmento `a`-`b`; `t` é onde, no tiro.</summary>
        private static float Apart(Vec3 o, Vec3 d, float len, Vec3 a, Vec3 b, out float t)
        {
            Vec3 u = b - a, w = o - a; float uu = u.LengthSq, du = Vec3.Dot(d, u), dw = Vec3.Dot(d, w), uw = Vec3.Dot(u, w), den = uu - du * du;
            float s = uu < 1e-8f ? 0 : den > 1e-6f ? Mathx.Clamp((uw - du * dw) / den, 0, 1) : 0.5f;
            t = Mathx.Clamp(Vec3.Dot(a + u * s - o, d), 0, len);
            if (uu >= 1e-8f) { s = Mathx.Clamp(Vec3.Dot(o + d * t - a, u) / uu, 0, 1); }
            return Vec3.Distance(o + d * t, a + u * s);
        }

        private void HitLamp(int i, Vec3 dir, bool broke) { var l = Lamps[i]; if (broke) l.Broken = _dark = true; _emit(new LampHit { Lamp = i, P = l.P, Dir = dir, Broke = broke }); }

        /// <summary>
        /// Fração do alcance de visão de um bot até quem está em `p`: 1 com as luzes inteiras, menos quando as que alcançavam o lugar foram quebradas.
        /// `open` é a céu aberto, onde ainda há a luz do céu.
        /// </summary>
        public float Gloom(Vec3 p, bool open)
        {
            if (!_dark) return 1;
            float all = 0, lost = 0;
            foreach (var l in Lamps) foreach (int k in l.Lights) if (l.Broken) lost += Reaching(k, p);
            if (lost <= 0) return 1;
            for (int k = 0; k < _level.Lights.Count; k++) all += Reaching(k, p);
            float dim = lost / MathF.Max(all, 1e-4f) * MathF.Min(1, lost * 2);
            return 1 - (1 - DarkSight) * (open ? 0.4f : 1) * dim;
        }
        private float Reaching(int k, Vec3 p)
        {
            var l = _level.Lights[k]; Vec3 d = new Vec3(p.X, p.Y + 1, p.Z) - l.P; float r = d.Length;
            if (r >= l.Range) return 0;
            float edge = 1 - r / l.Range; return l.Intensity * edge * edge / (1 + r * r);
        }

        public LooseItem LooseOf(int prop) { foreach (var o in Loose) if (o.Prop == prop && !o.Gone) return o; return null; }
        private Charge ChargeOf(int prop) { foreach (var b in _charges) if (b.Prop == prop && !b.Spent) return b; return null; }
        /// <summary>Desgaste de uma explosão colada nos objetos que quebram.</summary>
        private const float BlastWear = 220;
        private void Drop(LooseItem o) { o.Gone = true; _phys.Remove(o.Body); }
        private void Sweep() { for (int i = Loose.Count - 1; i >= 0; i--) if (Loose[i].Gone) Loose.RemoveAt(i); }

        // ---------------------------------------------------------------- tiros

        /// <summary>Espessura que um tiro de 30 de dano vence, em metros: tábua, chapa e objeto solto, que é oco.</summary>
        private const float WoodDeep = 0.25f, MetalDeep = 0.09f, HollowDeep = 1.1f;
        /// <summary>Quantas peças uma bala atravessa.</summary>
        private const int MaxWalls = 2;

        /// <summary>A bala passa pelo que atingiu em `at`? Diz a espessura, a fração do dano que fica nela e a face de saída.</summary>
        private bool Pierces(Vec3 at, Vec3 d, ColliderTag tag, float power, int filter, out float thick, out float lost, out Vec3 exit, float pierce = 1)
        {
            thick = lost = 0; exit = d;
            if (tag.Kind != HitKind.World || power <= 0) return false;
            bool hollow = tag.Prop >= 0 && (tag.Surface == SurfaceKind.Wood || tag.Surface == SurfaceKind.Dirt);
            if (!hollow && (tag.Prop >= 0 || tag.Surface != SurfaceKind.Wood && tag.Surface != SurfaceKind.Metal)) return false;
            float deep = hollow ? HollowDeep : (tag.Surface == SurfaceKind.Wood ? WoodDeep : MetalDeep) * Mathx.Clamp(power / 30, 0.5f, 1.2f);
            deep *= pierce;
            // De fora para trás: a primeira face é a de saída. Sem ar até lá, não passa.
            if (!_phys.Raycast(at + d * deep, d * -1, deep, filter & (G.World | G.Door | G.Loose | G.Glass), out var back) || back.Dist < 0.002f) return false;
            thick = deep - back.Dist; exit = back.Normal;
            lost = hollow ? tag.Surface == SurfaceKind.Wood ? 0.45f : 0.15f : 0.25f + 0.45f * thick / deep;
            return true;
        }

        /// <summary>Um tiro de `power` de dano chega de `a` a `b`, no máximo por coberturas finas. Nada reage.</summary>
        public bool Thin(Vec3 a, Vec3 b, float power)
        {
            const int cover = G.Sight | G.Loose;
            Vec3 d = b - a; float len = d.Length, from = 0; if (len < 1e-4f) return true; d *= 1 / len;
            for (int i = 0; i <= MaxWalls && from < len; i++)
            {
                if (!_phys.Raycast(a + d * from, d, len - from, cover, out var hit)) return true;
                float at = from + hit.Dist;
                if (i == MaxWalls || !Pierces(a + d * at, d, hit.Tag, power, cover, out float thick, out float lost, out _)) return false;
                from = at + thick + 0.005f; power *= 1 - lost;
            }
            return true;
        }

        /// <summary>Raio de um tiro. Vidro no caminho quebra, madeira e chapa fina deixam passar com menos dano (hit.Lost); o que a bala atinge reage.</summary>
        public bool Shot(Vec3 o, Vec3 d, float max, int filter, out RayHit hit, float power, Author by, BodyId skip = default, float pierce = 1)
        {
            float from = 0, lost = 0; int walls = 0; bool got = false;
            filter |= G.Glass | G.Door | G.Loose;
            hit = default; hit.Tag = ColliderTag.Default;
            for (int i = 0; i < 8 && from < max; i++)
            {
                got = _phys.Raycast(o + d * from, d, max - from, filter, out hit, true, skip);
                if (!got) break;
                hit.Dist += from;
                Vec3 p = o + d * hit.Dist;
                if (hit.Tag.Pane >= 0) { Shatter(hit.Tag.Pane, p, d); from = hit.Dist + 0.05f; got = false; continue; }
                if (walls == MaxWalls || !Pierces(p, d, hit.Tag, power, filter, out float thick, out float cut, out Vec3 exit, pierce)) break;
                walls++;
                if (hit.Tag.Prop >= 0) Strike(hit.Tag.Prop, p, d, power, by);
                if (!Mirror)
                {
                    _emit(new Impact { P = p, N = hit.Normal, Surface = hit.Tag.Surface, Prop = hit.Tag.Prop });
                    _emit(new Impact { P = p + d * thick, N = exit, Surface = hit.Tag.Surface, Prop = hit.Tag.Prop });
                }
                lost = 1 - (1 - lost) * (1 - cut); power *= 1 - cut; from = hit.Dist + thick + 0.005f; got = false;
            }
            hit.Lost = lost;
            float end = got ? hit.Dist : max;
            if (!Mirror) for (int i = 0; i < Lamps.Count; i++)
            {
                var l = Lamps[i];
                if (Apart(o, d, end, l.P - l.Half, l.P + l.Half, out _) <= l.R) { if (!l.Broken || l.Wire > 0) HitLamp(i, d, !l.Broken); }
                // No fio ou no suporte, só balança.
                else if (l.Wire > 0 && Apart(o, d, end, l.P, new Vec3(l.P.X, l.P.Y + l.Wire, l.P.Z), out _) <= WireR) HitLamp(i, d, false);
            }
            ShootGadgets(o, d, end, power);
            if (!got) return false;
            Vec3 at = o + d * hit.Dist;
            if (hit.Tag.Prop >= 0) Strike(hit.Tag.Prop, at, d, power, by);
            else if (hit.Tag.Kind == HitKind.World && !Mirror) Puncture(at, 0.09f);
            return true;
        }

        /// <summary>Repete aqui o que aconteceu no servidor; o que já foi visto neste aparelho não se repete.</summary>
        public void Apply(SimEvent ev)
        {
            switch (ev)
            {
                case GlassBreak e: Shatter(e.Pane, e.P, e.Dir); break;
                case TyreBurst e:
                    {
                        if (e.Vehicle < 0 || e.Vehicle >= Vehicles.Count || e.Tyre < 0 || e.Tyre >= Vehicles[e.Vehicle].Tyres.Length) break;
                        var t = Vehicles[e.Vehicle].Tyres[e.Tyre];
                        if (!t.Flat) { t.Flat = true; t.Speed = 0.6f; _emit(e); }
                        break;
                    }
                case LampHit e: { if (e.Lamp >= 0 && e.Lamp < Lamps.Count) { if (e.Broke) Lamps[e.Lamp].Broken = _dark = true; _emit(e); } break; }
                case PropCrack e: { var o = LooseOf(e.Prop); if (o != null && !o.Worn) { o.Worn = true; _emit(e); } break; }
                case PropBreak e: { var o = LooseOf(e.Prop); if (o != null) { Drop(o); Sweep(); _emit(e); } break; }
                case PropGone e: { var o = LooseOf(e.Prop); if (o != null) { Drop(o); Sweep(); _emit(e); } break; }
                case GadgetHit e: Apply(e); break;
                case BeltToggle e: { foreach (var b in Belts) if (Vec3.Flat(b.Def.Panel, e.P) < 0.1f) { b.On = e.On; break; } _emit(e); break; }
            }
        }
        /// <summary>Porta na posição do servidor; diferença pequena se resolve no próprio movimento.</summary>
        public void Turn(int i, bool open, int side, float at)
        {
            if (i < 0 || i >= Doors.Count) return;
            var d = Doors[i];
            d.Open = open; d.Side = side;
            if (MathF.Abs(d.At - at) > 0.2f) { d.At = at; Place(d); }
        }

        /// <summary>Golpe de faca na parede: vidro e pneu também cedem.</summary>
        public void Stab(Vec3 at, Vec3 d, ColliderTag tag, Author by)
        {
            KnockGadget(at, d);
            if (tag.Pane >= 0) Shatter(tag.Pane, at, d);
            else if (tag.Prop >= 0) Strike(tag.Prop, at, d, 12, by, Breakable.Blade);
            else Puncture(at, 0.09f);
        }

        private void Shatter(int i, Vec3 at, Vec3 dir)
        {
            if (i < 0 || i >= Panes.Count || Panes[i].Broken) return;
            Panes[i].Broken = true;
            _phys.Remove(Panes[i].Body);
            _emit(new GlassBreak { Pane = i, P = at, Dir = dir });
        }

        /// <param name="wear">Desgaste, quando não é o próprio dano.</param>
        private void Strike(int prop, Vec3 at, Vec3 d, float power, Author by, float wear = 0)
        {
            var o = LooseOf(prop);
            if (o == null) return;
            float k = MathF.Min(power * 0.3f, o.Mass * 4);
            _phys.Impulse(o.Body, new Vec3(d.X * k, d.Y * k + k * 0.25f, d.Z * k), at);
            o.Moving = true; o.Quiet = 0;
            if (Wear(o, wear > 0 ? wear : power, d)) { Sweep(); return; }
            // Faca e pancada não furam o cilindro.
            if (CanisterOf(prop) is Canister can) { if (wear <= 0) Pierce(can, at, d, power, by); return; }
            var b = ChargeOf(prop);
            if (b == null || b.Fuse >= 0 || Mirror) return;
            b.Left -= power;
            if (b.Left <= 0) { b.Fuse = 0.04f; b.By = by; }
        }

        /// <summary>Tira resistência; verdadeiro se o objeto se desfez. Quem chama limpa a lista com Sweep.</summary>
        private bool Wear(LooseItem o, float power, Vec3 dir)
        {
            if (Mirror) return false;
            o.Left -= power;
            if (o.Left > 0)
            {
                if (o.Worn || float.IsPositiveInfinity(o.Left)) return false;
                var of = Breakable.Get(_level.Props[o.Prop].Id);
                if (of.Cracks && o.Left < of.Health * Breakable.Worn) { o.Worn = true; _emit(new PropCrack { Prop = o.Prop, P = _phys.GetPose(o.Body).Pos, Dir = dir }); }
                return false;
            }
            Vec3 p = _phys.GetPose(o.Body).Pos;
            Drop(o);
            _emit(new PropBreak { Prop = o.Prop, P = p, Dir = dir });
            return true;
        }

        private void Puncture(Vec3 at, float slack)
        {
            for (int vi = 0; vi < Vehicles.Count; vi++)
            {
                var v = Vehicles[vi];
                float dx = at.X - v.P.X, dz = at.Z - v.P.Z;
                if (dx * dx + dz * dz > 64) continue;
                float c = MathF.Cos(v.Ry), s = MathF.Sin(v.Ry), lx = dx * c - dz * s, lz = dx * s + dz * c, ly = at.Y - v.P.Y;
                for (int i = 0; i < v.Tyres.Length; i++)
                {
                    var t = v.Tyres[i];
                    if (t.Flat || MathF.Abs(lx - t.X) > t.W / 2 + slack || Mathx.Hypot(ly - t.R, lz - t.Z) > t.R + slack) continue;
                    t.Flat = true; t.Speed = 0.6f;
                    _emit(new TyreBurst { Vehicle = vi, Tyre = i, P = at, Out = new Vec3(MathF.Sign(t.X) * c, 0.15f, -MathF.Sign(t.X) * s) });
                }
            }
        }

        // ---------------------------------------------------------------- explosões

        /// <summary>Onda de choque: empurra, estilhaça, abre portas, fura pneus e detona o que explode.</summary>
        /// <param name="s">Tamanho dela; 1 é a granada.</param>
        public void Blast(Vec3 at, Author by, float s = 1)
        {
            float reach = BlastReach * s;
            foreach (var o in Loose)
            {
                if (o.Gone || o.Held) continue;
                Vec3 p = _phys.GetPose(o.Body).Pos, v = p - at; float d = v.Length;
                if (d > reach) continue;
                var b = ChargeOf(o.Prop);
                if (b != null && b.Fuse < 0 && d < 4.2f * s && !Mirror && Reaches(at, p, d)) { b.Fuse = _rng.Range(0.12f, 0.38f); b.By = by; }
                if (CanisterOf(o.Prop) is Canister can && can.Fuse < 0 && can.Charge > 0 && d < 3.2f * s && !Mirror && Reaches(at, p, d)) { can.Fuse = _rng.Range(0.1f, 0.3f); can.By = by; }
                float k = o.Mass * 9 * s * MathF.Pow(1 - d / reach, 1.5f) * MathF.Min(1, 14 / o.Mass);
                if (Wear(o, BlastWear * s * (1 - d / reach), v * (1 / (d > 0 ? d : 1)))) continue;
                Vec3 push = v * (k / (d > 0 ? d : 1)); push.Y += k * 0.55f;
                _phys.Impulse(o.Body, push, p);
                Twist(o.Body, p, new Vec3(_rng.Range(-1, 1) * k * 0.06f, _rng.Range(-1, 1) * k * 0.06f, _rng.Range(-1, 1) * k * 0.06f));
                o.Moving = true; o.Quiet = 0;
            }
            Sweep();
            if (Mirror) return;
            for (int i = 0; i < Panes.Count; i++)
            {
                Vec3 v = Panes[i].Def.P - at; float d = v.Length;
                if (!Panes[i].Broken && d < reach) Shatter(i, Panes[i].Def.P, v * (1 / (d > 0 ? d : 1)));
            }
            foreach (var d in Doors) if (d.Gadget < 0 && d.Kind == DoorKind.Swing && !d.Open && Vec3.Distance(new Vec3(d.P.X, d.P.Y + 1, d.P.Z), at) < 5 * s) { Toggle(d, at); d.Speed = 9; }
            BlastGadgets(at, s);
            Puncture(at, 2.4f * s);
            for (int i = 0; i < Lamps.Count; i++)
            {
                var l = Lamps[i]; Vec3 v = l.P - at; float d = v.Length;
                if (d >= 12 * s) continue;
                // A pendente balança e quebra como antes; as outras só com caminho livre até a explosão.
                bool near = d < 6 * s && !l.Broken && (l.Wire > 0 || Reaches(at, l.P, d)); float k = (1 - d / 14) * 2 / MathF.Max(1e-6f, d);
                if (near || l.Wire > 0) HitLamp(i, new Vec3(v.X * k, 0, v.Z * k), near);
            }
        }
        /// <summary>Giro puro, como dois impulsos opostos em volta do centro.</summary>
        private void Twist(BodyId body, Vec3 at, Vec3 torque)
        {
            if (torque.LengthSq < 1e-12f) return;
            Vec3 arm = Vec3.Cross(torque, MathF.Abs(torque.Y) < 0.9f * torque.Length ? Vec3.Up : new Vec3(1, 0, 0)).Normalized, j = Vec3.Cross(torque, arm) * 0.5f;
            _phys.Impulse(body, j, at + arm); _phys.Impulse(body, -j, at - arm);
        }

        /// <summary>Caminho livre até a beirada do objeto.</summary>
        private bool Reaches(Vec3 a, Vec3 b, float d)
        {
            float k = MathF.Max(0, d - 0.5f) / (d > 0 ? d : 1);
            var from = new Vec3(a.X, a.Y + 0.2f, a.Z);
            return _phys.Clear(from, from + (b - a) * k, Walls);
        }

        // ---------------------------------------------------------------- botão de usar

        /// <summary>O que alguém alcança olhando para lá.</summary>
        private void Target(Vec3 p, float yaw, out Door door, out Belt belt)
        {
            float fx = -MathF.Sin(yaw), fz = -MathF.Cos(yaw), bd = float.PositiveInfinity;
            door = null; belt = null;
            foreach (var d in Doors)
            {
                if (MathF.Abs(d.P.Y - p.Y) > 1.5f) continue;
                float dx = d.P.X - p.X, dz = d.P.Z - p.Z, side = MathF.Abs(dx * d.Nz - dz * d.Nx), depth = MathF.Abs(dx * d.Nx + dz * d.Nz), l = Mathx.Hypot(dx, dz);
                // Portão largo: a botoeira fica ao lado, mas vale chegar perto de qualquer ponto dele.
                if (depth > UseReach || side > d.Width / 2 + 0.7f || l > bd) continue;
                if (depth > 0.5f && (dx * d.Nx + dz * d.Nz) * (fx * d.Nx + fz * d.Nz) < 0.25f * depth) continue;
                if (d.Gadget >= 0 && Gadgets[d.Gadget].Broken) continue;
                door = d; bd = l;
            }
            if (door != null) return;
            foreach (var b in Belts)
            {
                float dx = b.Def.Panel.X - p.X, dz = b.Def.Panel.Z - p.Z, l = Mathx.Hypot(dx, dz);
                if (l < 1.7f && MathF.Abs(b.Def.Y - 0.885f - p.Y) < 1.2f && dx * fx + dz * fz > l * 0.4f) { belt = b; return; }
            }
        }
        /// <summary>Aviso para o que está ao alcance.</summary>
        public UseHint Hint(Vec3 p, float yaw)
        {
            Target(p, yaw, out var d, out var b);
            if (b != null) return b.On ? UseHint.StopBelt : UseHint.StartBelt;
            if (d == null) return UseHint.None;
            return d.Kind == DoorKind.Lift ? (d.Open ? UseHint.LowerGate : UseHint.RaiseGate) : d.Open ? UseHint.CloseDoor : UseHint.OpenDoor;
        }
        public string Prompt(Vec3 p, float yaw) => FixturesRules.Text(Hint(p, yaw));

        /// <param name="down">A tecla; só o aperto conta.</param>
        public void Use(Vec3 p, float yaw, bool down, int who = 0)
        {
            bool press = down && !_held.Contains(who) && !Mirror;
            if (down) _held.Add(who); else _held.Remove(who);
            if (!press) return;
            Target(p, yaw, out var d, out var b);
            if (b != null) { b.On = !b.On; _emit(new BeltToggle { On = b.On, P = b.Def.Panel }); } else if (d != null) Toggle(d, p);
        }
        private void Toggle(Door d, Vec3 from)
        {
            d.Open = !d.Open; d.Held = 0;
            if (d.Gadget >= 0) { d.Rest = 1; Opened(d); }
            // Abre para longe de quem mexe.
            else if (d.Open && d.At < 0.05f) d.Side = (from.X - d.P.X) * d.Nx + (from.Z - d.P.Z) * d.Nz > 0 ? 1 : -1;
            var style = d.Leaves[0].Def.Style;
            _emit(new DoorMove { Kind = d.Kind, Open = d.Open, Wood = style == DoorStyle.Wood || style == DoorStyle.Office, P = new Vec3(d.P.X, d.P.Y + 1.1f, d.P.Z) });
        }

        /// <summary>Porta fechada no rumo de quem anda: manda abrir e diz para esperar. Quem só passa ao lado segue.</summary>
        public bool Waits(Vec3 p, float dx, float dz)
        {
            foreach (var d in Doors)
            {
                if (d.Gadget >= 0 || d.At > (d.Kind == DoorKind.Lift ? 0.72f : 0.45f) || MathF.Abs(d.P.Y - p.Y) > 1.2f) continue;
                float x = d.P.X - p.X, z = d.P.Z - p.Z, depth = x * d.Nx + z * d.Nz, go = dx * d.Nx + dz * d.Nz;
                if (MathF.Abs(depth) > 0.95f || go * MathF.Sign(depth) < 0.3f || MathF.Abs(x * d.Nz - z * d.Nx) > d.Width / 2 + 0.1f) continue;
                if (!d.Open) Toggle(d, p);
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- passo

        /// <summary>Avança um passo. Devolve os tambores que estouraram; a lista é reaproveitada.</summary>
        public IReadOnlyList<FixtureSignal> Update(float dt, IReadOnlyList<Player> players, IReadOnlyList<Enemy> bots, IReadOnlyList<LiveGrenade> grenades)
        {
            _out.Clear();
            foreach (var d in Doors) Swing(d, dt, players, bots);
            foreach (var v in Vehicles) Sag(v, dt);
            Push(dt, players, bots);
            foreach (var b in Belts) Carry(b, dt, players);
            for (int k = 0; k < grenades.Count; k++)
            {
                var g = grenades[k];
                if (g.Vel.LengthSq <= 9) continue;
                for (int i = 0; i < Panes.Count; i++) if (!Panes[i].Broken && Crosses(Panes[i].Def, g.Pos)) Shatter(i, g.Pos, g.Vel);
            }
            foreach (var c in Canisters) { c.Venting = c.Hosed || c.Venting && c.Pierced; c.Hosed = false; }
            Leaks(dt); Drain(dt);
            bool spent = false;
            for (int i = 0; i < _charges.Count; i++)
            {
                var b = _charges[i];
                if (b.Fuse < 0 || (b.Fuse -= dt) > 0) continue;
                b.Spent = spent = true;
                var o = LooseOf(b.Prop);
                if (o == null) continue;
                Vec3 p = _phys.GetPose(o.Body).Pos;
                Drop(o);
                _emit(new PropGone { Prop = b.Prop });
                _out.Add(new FixtureSignal(p, b.By));
            }
            if (spent) { _charges.RemoveAll(b => b.Spent); Sweep(); }
            return _out;
        }

        private static bool Crosses(PaneDef d, Vec3 p)
        {
            float x = p.X - d.P.X, z = p.Z - d.P.Z, c = MathF.Cos(d.Ry), s = MathF.Sin(d.Ry);
            return MathF.Abs(p.Y - d.P.Y) < d.S.Y / 2 && MathF.Abs(x * c - z * s) < d.S.X / 2 && MathF.Abs(x * s + z * c) < 0.2f;
        }

        private void Swing(Door d, float dt, IReadOnlyList<Player> players, IReadOnlyList<Enemy> bots)
        {
            if (d.Gadget >= 0) { Hatch(d, dt, players, bots); return; }
            bool lift = d.Kind == DoorKind.Lift;
            if (!Mirror && (!d.Open || (d.At < 0.3f && d.Speed <= 0))) for (int i = 0; i < bots.Count; i++)
            {
                var b = bots[i];
                if (!b.Alive || MathF.Abs(b.Pos.Y - d.P.Y) > 1.2f) continue;
                float x = d.P.X - b.Pos.X, z = d.P.Z - b.Pos.Z, depth = x * d.Nx + z * d.Nz;
                if (MathF.Abs(depth) > (lift ? 3.2f : 1.7f) || MathF.Abs(x * d.Nz - z * d.Nx) > d.Width / 2 + 0.2f) continue;
                // Só quem vai atravessar mexe na porta; parado em cima dela não deixa fechar.
                if (depth * (b.Vel.X * d.Nx + b.Vel.Z * d.Nz) > 0.3f * MathF.Abs(depth) || MathF.Abs(depth) < 0.6f) { if (!d.Open) Toggle(d, b.Pos); break; }
            }
            Soften(d, players);
            float goal = d.Open ? 1 : 0;
            if (d.At == goal) { d.Speed = 0; return; }
            float top = lift ? 0.55f : 3.1f, gap = MathF.Abs(goal - d.At);
            d.Speed = MathF.Max(d.Speed > top ? d.Speed * (1 - dt * 4) : MathF.Min(top, d.Speed + dt * (lift ? 1 : 14)), 0.05f);
            float v = MathF.Min(d.Speed, lift ? top : MathF.Max(0.35f, gap * 7)), next = gap <= v * dt ? goal : d.At + MathF.Sign(goal - d.At) * v * dt;
            if (!Mirror && Blocked(d, next, players, bots))
            {
                d.Speed = 0; d.Held += dt;
                // Alguém no caminho da folha: gira para o outro lado; portão descendo volta a subir.
                if (d.Held > 0.35f) { d.Held = 0; if (lift) d.Open = true; else if (d.Open && d.At < 0.4f) d.Side = -d.Side; }
                return;
            }
            d.At = next;
            Place(d);
            if (next == goal) _emit(new DoorStop { Kind = d.Kind, Open = d.Open, P = new Vec3(d.P.X, d.P.Y + 1, d.P.Z) });
        }
        private static bool Blocked(Door d, float next, IReadOnlyList<Player> players, IReadOnlyList<Enemy> bots)
        {
            // Quem caiu continua no lugar para efeito de porta, como na web.
            if (!(d.Soft && d.Open)) for (int i = 0; i < players.Count; i++) if (Jams(d, next, players[i].Pos)) return true;
            if (d.Kind == DoorKind.Lift) for (int i = 0; i < bots.Count; i++) if (bots[i].Alive && Jams(d, next, bots[i].Pos)) return true;
            return false;
        }

        /// <summary>Só volta a barrar o corpo quando ele já saiu de cima da folha.</summary>
        private void Soften(Door d, IReadOnlyList<Player> players)
        {
            bool soft = d.Kind == DoorKind.Swing && ((d.Open && d.At > 0.4f) || (d.Soft && Over(d, players)));
            if (soft == d.Soft) return;
            d.Soft = soft;
            foreach (var l in d.Leaves) _phys.SetEnabled(l.Block, !soft);
        }
        private static bool Over(Door d, IReadOnlyList<Player> players)
        {
            for (int i = 0; i < players.Count; i++)
            {
                Vec3 p = players[i].Pos;
                if (MathF.Abs(p.Y - d.P.Y) >= 1.6f) continue;
                foreach (var l in d.Leaves) if (GapTo(l.Def, d, d.At, p) < BodyR + LeafThick) return true;
            }
            return false;
        }

        private static bool Jams(Door d, float at, Vec3 p)
        {
            if (MathF.Abs(p.Y - d.P.Y) > 1.6f) return false;
            if (d.Kind == DoorKind.Lift)
            {
                float x = p.X - d.P.X, z = p.Z - d.P.Z;
                return at < d.At && at * d.Height < 1.9f && MathF.Abs(x * d.Nx + z * d.Nz) < BodyR + 0.1f && MathF.Abs(x * d.Nz - z * d.Nx) < d.Width / 2;
            }
            foreach (var l in d.Leaves)
            {
                float now = GapTo(l.Def, d, d.At, p), then = GapTo(l.Def, d, at, p);
                if (then < BodyR + LeafThick && then < now) return true;
            }
            return false;
        }
        /// <summary>Distância de um ponto à folha, vista de cima.</summary>
        private static float GapTo(DoorDef def, Door d, float at, Vec3 p)
        {
            float a = Angle(def, d, at), ux = MathF.Cos(a), uz = -MathF.Sin(a), x = p.X - def.P.X, z = p.Z - def.P.Z, t = Mathx.Clamp(x * ux + z * uz, 0, def.W);
            return Mathx.Hypot(x - ux * t, z - uz * t);
        }
        public static float Angle(DoorDef def, Door d) => Angle(def, d, d.At);
        public static float Angle(DoorDef def, Door d, float at) => def.Ry + at * Wide * d.Side * def.Hand;

        private void Place(Door d)
        {
            foreach (var l in d.Leaves)
            {
                var def = l.Def; bool lift = d.Kind == DoorKind.Lift;
                float a = lift ? def.Ry : Angle(def, d), k = lift ? 0 : def.W / 2, s = MathF.Sin(a / 2), c = MathF.Cos(a / 2);
                var at = new Vec3(def.P.X + MathF.Cos(a) * k, def.P.Y + def.H / 2 + Gap + (lift ? d.At * (def.H - 0.1f) : 0), def.P.Z - MathF.Sin(a) * k);
                _phys.SetBox(l.Body, at, 0, s, 0, c);
                if (l.Block.Valid) _phys.SetBox(l.Block, at, 0, s, 0, c);
            }
        }

        /// <summary>Pneu furado esvazia em uns dois segundos e a suspensão balança até assentar.</summary>
        private static void Sag(Vehicle v, float dt)
        {
            bool live = v.Tow != null && v.Tow.Dirty;
            foreach (var t in v.Tyres)
            {
                if (!t.Flat) continue;
                t.Leak += (1 - t.Leak) * (1 - MathF.Exp(-dt * 1.5f));
                t.Speed += ((t.Leak - t.Sag) * 70 - t.Speed * 4.2f) * dt;
                t.Sag += t.Speed * dt;
                if (MathF.Abs(t.Speed) > 0.002f || t.Leak < 0.995f) live = true;
            }
            v.Dirty = live;
            if (!live) return;
            // Cada canto cede conforme os pneus vazios dele; o par que sobra ainda segura boa parte.
            float mid = (v.Front + v.Rear) / 2; bool trailer = true;
            foreach (var t in v.Tyres) trailer &= t.Z > mid;
            float track = MathF.Abs(v.Tyres[0].X) * 2, rl = Corner(v, trailer, mid, false, -1), rr = Corner(v, trailer, mid, false, 1);
            float fl = trailer ? 0 : Corner(v, trailer, mid, true, -1), fr = trailer ? 0 : Corner(v, trailer, mid, true, 1);
            if (trailer && v.Tow != null)
            {
                // A frente do baú pousa na quinta roda, perto do eixo de trás do cavalo.
                var t = v.Tow; float hitch = -(t.Y - t.Pitch * t.Rear); fl = hitch + t.Roll * track / 2; fr = hitch - t.Roll * track / 2;
            }
            float f = (fl + fr) / 2, r = (rl + rr) / 2;
            v.Pitch = (r - f) / (v.Rear - v.Front);
            v.Roll = (rl - rr + (fl - fr)) / 2 / track;
            v.Y = -(f + (r - f) * (0 - v.Front) / (v.Rear - v.Front));
        }
        private static float Corner(Vehicle v, bool trailer, float mid, bool front, int side)
        {
            float sum = 0, r = 0; int n = 0;
            foreach (var t in v.Tyres) if ((trailer || t.Z < mid == front) && MathF.Sign(t.X) == side) { sum += t.Sag; if (n++ == 0) r = t.R; }
            sum /= Math.Max(1, n);
            return MathF.Sign(sum) * MathF.Pow(MathF.Abs(sum), 1.5f) * r * FixturesRules.DropOnFlat;
        }

        private void Push(float dt, IReadOnlyList<Player> players, IReadOnlyList<Enemy> bots)
        {
            bool gone = false;
            foreach (var o in Loose)
            {
                if (o.Held) continue;
                var pose = _phys.GetPose(o.Body);
                for (int i = 0; i < players.Count; i++) if (players[i].Alive) Nudge(o, pose.Pos, players[i].Pos, players[i].Vel, dt);
                for (int i = 0; i < bots.Count; i++) if (bots[i].Alive) Nudge(o, pose.Pos, bots[i].Pos, bots[i].Vel, dt);
                pose = _phys.GetPose(o.Body);
                if (pose.Sleeping) { if (o.Moving && (o.Quiet += dt) > 0.1f) o.Moving = false; o.Vy = 0; continue; }
                o.Moving = true; o.Quiet = 0;
                float vy = pose.Vel.Y;
                if (o.Vy < -1.4f && vy > o.Vy * 0.4f) _emit(new PropLand { P = pose.Pos, Speed = -o.Vy, Metal = o.Mass > 9 });
                o.Vy = vy;
                if (pose.Pos.Y < _level.BoundsMin.Y - 5) { Drop(o); gone = true; _emit(new PropGone { Prop = o.Prop }); }
            }
            if (gone) Sweep();
        }
        private void Nudge(LooseItem o, Vec3 p, Vec3 who, Vec3 vel, float dt)
        {
            float dx = p.X - who.X, dz = p.Z - who.Z, d = dx * dx + dz * dz;
            if (d > 0.72f * 0.72f) return;
            float sp = Mathx.Hypot(vel.X, vel.Z);
            if (sp < 0.6f || p.Y < who.Y - 0.3f || p.Y > who.Y + 1.5f || dx * vel.X + dz * vel.Z < 0) return;
            d = MathF.Sqrt(d);
            float k = o.Mass * (0.4f + sp * 0.22f) * MathF.Min(1, 16 / o.Mass) * dt * 12 / (d > 0 ? d : 1);
            _phys.Impulse(o.Body, new Vec3(dx * k, 0, dz * k), p);
            o.Moving = true; o.Quiet = 0;
        }

        /// <summary>Carga em cima da esteira anda com ela e, no fim, volta por dentro do túnel da outra ponta.</summary>
        private void Carry(Belt b, float dt, IReadOnlyList<Player> players)
        {
            var def = b.Def; float x = def.X, z0 = def.Z0, z1 = def.Z1, y = def.Y; int dir = def.Dir;
            if (!b.On) return;
            bool near = false;
            for (int i = 0; i < players.Count; i++) { Vec3 p = players[i].Pos; if (Mathx.Hypot(p.X - x, p.Z - Mathx.Clamp(p.Z, z0, z1)) <= BeltNear) near = true; }
            if (!near) return;
            b.Shift += dt * BeltSpeed * dir;
            float a = z0 + 0.5f, e = z1 - 0.5f, last = dir < 0 ? a : e, first = dir < 0 ? e : a;
            _on.Clear();
            foreach (var o in Loose) { if (o.Held) continue; Vec3 p = _phys.GetPose(o.Body).Pos; if (MathF.Abs(p.X - x) < 0.6f && p.Z > z0 && p.Z < z1 && p.Y > y - 0.05f && p.Y < y + 0.7f) _on.Add(o); }
            foreach (var o in _on)
            {
                var q = _phys.GetPose(o.Body); Vec3 v;
                if ((last - q.Pos.Z) * dir <= 0)
                {
                    // Sem vaga na entrada, espera parada no túnel.
                    bool room = true;
                    foreach (var n in _on) if (n != o && MathF.Abs(_phys.GetPose(n.Body).Pos.Z - first) <= 0.75f) { room = false; break; }
                    if (room) _phys.SetBox(o.Body, new Vec3(x, y + o.Half + 0.01f, first), q.Qx, q.Qy, q.Qz, q.Qw);
                    v = new Vec3(0, q.Vel.Y, 0);
                }
                else v = new Vec3(q.Vel.X * 0.9f + (x - q.Pos.X) * 0.05f, q.Vel.Y, BeltSpeed * dir);
                _phys.SetVelocity(o.Body, v, q.AngVel * 0.9f);
            }
        }
    }
}
