using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Arma de fogo no chão.</summary>
    public sealed class DroppedGun
    {
        public int Uid { get; internal set; }
        /// <summary>Ficha já com os acessórios que a arma tinha.</summary>
        public WeaponDef Def { get; internal set; }
        public int Ammo { get; internal set; }
        public int Reserve { get; internal set; }
        /// <summary>Onde ela para, no chão.</summary>
        public Vec3 P { get; internal set; }
        public float Yaw { get; internal set; }
        /// <summary>Altura de onde caiu: só o desenho usa.</summary>
        public float From { get; internal set; }
        /// <summary>Segundos até sumir.</summary>
        public float Left { get; internal set; }
    }

    /// <summary>As armas no chão: onde param, quanto duram e quantas cabem. Não sorteia nada.</summary>
    public sealed class Drops
    {
        public const int Max = 24;
        /// <summary>Tempo de vida nos modos com renascimento; nos de rodada ficam até a próxima.</summary>
        public const float Life = 45;
        /// <summary>Alcance de quem pega e folga da mira: cosseno de 45 graus.</summary>
        public const float Reach = 1.8f, Aim = 0.7f;
        private const float Side = 0.65f, Ahead = 0.2f, Ledge = 0.5f, Deep = 30;
        private static readonly Vec3 Down = new Vec3(0, -1, 0);

        private readonly IPhysicsWorld _phys;
        private readonly LevelDef _level;
        private readonly List<DroppedGun> _items = new List<DroppedGun>(Max);
        private readonly float _life;
        private int _uid, _check;

        public IReadOnlyList<DroppedGun> Items => _items;

        public Drops(IPhysicsWorld phys, LevelDef level, float life = Life) { _phys = phys; _level = level; _life = life; }

        public bool Has(DroppedGun g) => _items.Contains(g);
        public void Remove(DroppedGun g) => _items.Remove(g);
        public void Clear() => _items.Clear();

        /// <summary>Solta a arma de quem caiu ao lado do corpo, que ao tombar não a cobre. Nulo se não há chão por baixo.</summary>
        public DroppedGun Fall(WeaponDef def, int ammo, int reserve, Vec3 feet, float yaw)
        {
            float s = MathF.Sin(yaw), c = MathF.Cos(yaw);
            var at = new Vec3(feet.X + c * Side - s * Ahead, feet.Y, feet.Z - s * Side - c * Ahead);
            var chest = new Vec3(0, 0.9f, 0);
            // Parede no caminho ou beirada: fica onde o corpo está.
            if (!_phys.Clear(feet + chest, at + chest, G.Solid) || !Floor(at, out float y) || y < feet.Y - Ledge)
            {
                at = feet;
                if (!Floor(at, out y)) return null;
            }
            return Put(def, ammo, reserve, new Vec3(at.X, y, at.Z), yaw, MathF.Max(y, feet.Y + 1));
        }

        /// <summary>Põe num lugar que já é chão.</summary>
        public DroppedGun Put(WeaponDef def, int ammo, int reserve, Vec3 at, float yaw, float from)
        {
            if (at.X < _level.BoundsMin.X || at.X > _level.BoundsMax.X || at.Z < _level.BoundsMin.Z || at.Z > _level.BoundsMax.Z) return null;
            if (_items.Count >= Max) _items.RemoveAt(0);
            var g = new DroppedGun { Uid = ++_uid, Def = def, Ammo = ammo, Reserve = reserve, P = at, Yaw = yaw, From = from, Left = _life };
            _items.Add(g);
            return g;
        }

        public void Update(float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--) if ((_items[i].Left -= dt) <= 0) _items.RemoveAt(i);
            if (_items.Count == 0) return;
            // Uma por passo: o que sustentava pode ter quebrado ou saído do lugar.
            _check = (_check + 1) % _items.Count;
            var g = _items[_check];
            if (!Floor(g.P, out float y, 0.05f)) _items.RemoveAt(_check);
            else if (y < g.P.Y - 0.05f) { g.From = g.P.Y; g.P = new Vec3(g.P.X, y, g.P.Z); }
        }

        /// <summary>Chão sob o ponto; objeto solto não conta.</summary>
        private bool Floor(Vec3 at, out float y, float above = 0.6f)
        {
            var from = new Vec3(at.X, at.Y + above, at.Z);
            float bottom = _level.BoundsMin.Y - 4, left = MathF.Min(Deep, from.Y - bottom);
            // Nascendo dentro de um sólido o raio não diz onde é o chão: recomeça sem contar esse.
            for (bool solid = true; left > 0 && _phys.Raycast(from, Down, left, G.Solid, out RayHit hit, solid); solid = false)
            {
                if (hit.Dist < 0.001f) { if (solid) continue; y = at.Y; return true; }
                y = from.Y - hit.Dist;
                if (hit.Tag.Prop < 0 || !_phys.Loose(hit.Tag.Prop).Valid) return true;
                left -= hit.Dist + 0.01f; from.Y = y - 0.01f;
            }
            y = 0;
            return false;
        }
    }

    public sealed partial class Player
    {
        /// <summary>O que era desta pessoa nos espaços em que ela leva uma arma recolhida.</summary>
        private readonly WeaponState[] _own = new WeaponState[2];
        private readonly bool[] _borrowed = new bool[2];

        /// <summary>Se a arma recolhida rende algo: o escudo ocupa a mão da principal, e a mesma arma só vale pela munição.</summary>
        public bool Wants(DroppedGun g)
        {
            int slot = SlotOf(g.Def);
            if (slot == 0 && Shield) return false;
            var s = Slots[slot];
            return s == null || s.Def.Id != g.Def.Id || (s.Reserve < s.MaxReserve && g.Ammo + g.Reserve > 0);
        }
        public static int SlotOf(WeaponDef d) => d.Slot == WeaponSlot.Primary ? 0 : 1;

        /// <summary>Pega a arma do chão e a saca. Devolve a que saiu do espaço, ou nulo.</summary>
        internal WeaponState Take(DroppedGun g, Action<SimEvent> emit)
        {
            int slot = SlotOf(g.Def);
            var old = Slots[slot];
            if (old != null && old.Def.Id == g.Def.Id)
            {
                old.Reserve = Math.Min(old.MaxReserve, old.Reserve + g.Ammo + g.Reserve);
                Wield(slot, emit);
                return null;
            }
            if (!_borrowed[slot]) { _borrowed[slot] = true; _own[slot] = old; }
            old?.Holster();
            var w = new WeaponState(g.Def, Loadout.Stats);
            w.Ammo = Math.Min(g.Ammo, w.Capacity); w.Reserve = Math.Min(g.Reserve, w.MaxReserve);
            Slots[slot] = w;
            Wield(slot, emit);
            return old;
        }

        /// <summary>Quem caiu volta com o que era dele, não com o que recolheu.</summary>
        private void GiveBack()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_borrowed[i]) Slots[i] = _own[i];
                _borrowed[i] = false;
                _own[i] = null;
            }
        }
    }

    public partial class Simulation
    {
        /// <summary>Lugar onde não há porta nem esteira: a tecla conta como apertada sem mexer em nada.</summary>
        private static readonly Vec3 Nowhere = new Vec3(1e6f, 1e6f, 1e6f);
        /// <summary>Armar e desarmar vêm antes de qualquer arma.</summary>
        private bool Busy(Human h) => Bomb != null && h.Crew == 0 && Bomb.Chance != ActKind.None;

        /// <summary>A tecla de usar: a arma no chão, se está mais no centro da mira que a porta ou a esteira; senão, elas.</summary>
        private void UseKey(Human h, PlayerInput input, bool down, int i)
        {
            bool press = down && !h.UseHeld;
            h.UseHeld = down;
            if (!down) h.TookGun = false;
            // Com um objeto nas mãos a tecla só o põe no chão.
            if (press && h.Carry != null) { h.TookGun = true; PutDown(h); }
            else if (press && !Busy(h))
            {
                var g = AimedGun(h);
                if (g != null) { h.TookGun = true; TakeGun(h, g); }
                else if (BestThing(h) is LooseItem o) { h.TookGun = true; TakeThing(h, o); }
            }
            var p = h.Player;
            Fixtures.Use(h.TookGun ? Nowhere : p.Pos, p.Yaw, input.Interact, i);
        }

        /// <summary>O objeto na mira, se está mais no centro dela que a porta ou a esteira.</summary>
        private LooseItem BestThing(Human h)
        {
            var o = AimedThing(h, out float aim);
            if (o == null) return null;
            Axes(h.Player, out Vec3 f, out _, out _);
            return aim >= FixtureAim(h.Player, h.Player.Eye, f) ? o : null;
        }

        private DroppedGun AimedGun(Human h)
        {
            var p = h.Player;
            if (Drops.Items.Count == 0 || !p.Alive || p.Climbing || (p.Holding && p.Hand.Phase != HandPhase.Idle)) return null;
            Axes(p, out Vec3 f, out _, out _);
            Vec3 eye = p.Eye; DroppedGun best = null; float top = Drops.Aim;
            for (int i = 0; i < Drops.Items.Count; i++)
            {
                var g = Drops.Items[i];
                if (Vec3.Flat(g.P, p.Pos) > Drops.Reach || MathF.Abs(g.P.Y - p.Pos.Y) > 1.2f || !p.Wants(g)) continue;
                var at = new Vec3(g.P.X, g.P.Y + 0.08f, g.P.Z);
                float k = Vec3.Dot((at - eye).Normalized, f);
                if (k <= top || !Phys.Clear(eye, at, G.Sight)) continue;
                best = g; top = k;
            }
            return best != null && top >= FixtureAim(p, eye, f) ? best : null;
        }

        /// <summary>Quanto a porta ou a esteira ao alcance está no centro da mira; -1 se não há.</summary>
        private float FixtureAim(Player p, Vec3 eye, Vec3 f)
        {
            float best = -1;
            if (Fixtures.Hint(p.Pos, p.Yaw) == UseHint.None) return best;
            foreach (var d in Fixtures.Doors)
            {
                float tx = d.Nz, tz = -d.Nx, half = d.Width / 2, me = (p.Pos.X - d.P.X) * tx + (p.Pos.Z - d.P.Z) * tz, depth = (p.Pos.X - d.P.X) * d.Nx + (p.Pos.Z - d.P.Z) * d.Nz;
                if (MathF.Abs(d.P.Y - p.Pos.Y) > 1.5f || MathF.Abs(depth) > 2 || MathF.Abs(me) > half + 0.7f) continue;
                // Ponto da folha mais perto de onde a mira cruza o plano da porta.
                float toward = f.X * d.Nx + f.Z * d.Nz;
                if (MathF.Abs(toward) < 1e-3f) continue;
                float t = ((d.P.X - eye.X) * d.Nx + (d.P.Z - eye.Z) * d.Nz) / toward;
                if (t <= 0) continue;
                Vec3 hit = eye + f * t;
                float along = Mathx.Clamp((hit.X - d.P.X) * tx + (hit.Z - d.P.Z) * tz, -half, half);
                var at = new Vec3(d.P.X + tx * along, Mathx.Clamp(hit.Y, d.P.Y + 0.2f, d.P.Y + d.Height), d.P.Z + tz * along);
                best = MathF.Max(best, Vec3.Dot((at - eye).Normalized, f));
            }
            foreach (var b in Fixtures.Belts)
                if (Vec3.Flat(b.Def.Panel, p.Pos) < 1.7f) best = MathF.Max(best, Vec3.Dot((b.Def.Panel - eye).Normalized, f));
            return best;
        }

        private void TakeGun(Human h, DroppedGun g)
        {
            Drops.Remove(g);
            var old = h.Player.Take(g, h.Emit);
            if (old != null) Drops.Put(old.Def, old.Ammo, old.Reserve, g.P, g.Yaw, g.P.Y);
            Keep(h.Me.Id, g.Def.Id);
            Emit(new GunTaken { Weapon = g.Def.Id, By = h.Me.Id, P = g.P });
        }

        private void BotTake(Enemy e, DroppedGun g)
        {
            var old = e.Carried;
            var (ammo, reserve) = e.Rounds(old);
            Drops.Remove(g);
            Drops.Put(old, ammo, reserve, g.P, g.Yaw, g.P.Y);
            e.Rearm(g);
            Keep(e.Id, g.Def.Id);
            Emit(new GunTaken { Weapon = g.Def.Id, By = e.Id, P = g.P });
        }

        /// <summary>Em rodadas, quem sobrevive leva o que tem na mão: a arma recolhida entra nos itens.</summary>
        private void Keep(int body, WeaponId gun)
        {
            int? member = Bomb?.MemberOf(body);
            if (member.HasValue) Bomb.Rules.Carry(member.Value, gun);
        }

        private void DropGun(Enemy e)
        {
            var def = e.Carried;
            var (ammo, reserve) = e.Rounds(def);
            var g = Drops.Fall(def, ammo, reserve, e.Pos, e.Yaw);
            if (g != null) Emit(new GunDropped { Body = e.Id, FromHand = e.Gear.Nade == GrenadeId.None, P = g.P });
        }

        /// <summary>A arma de fogo da mão; com faca ou granada, a principal, ou a pistola.</summary>
        private void DropGun(Human h)
        {
            var p = h.Player;
            bool hand = !p.Holding && p.Weapon.Def.Melee == null;
            var w = hand ? p.Weapon : p.Slots[0] ?? p.Slots[1];
            var g = Drops.Fall(w.Def, w.Ammo, w.Reserve, p.Pos, p.Yaw);
            if (g != null) Emit(new GunDropped { Body = h.Me.Id, FromHand = hand, P = g.P });
        }
    }
}
