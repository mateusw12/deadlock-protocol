using System;

namespace Deadlock.Core
{
    /// <summary>O bot que troca a arma fraca pela de quem caiu, quando isso não o tira da briga nem do objetivo.</summary>
    public sealed partial class Enemy
    {
        /// <summary>Até onde vale ir, em linha reta e pelo caminho, e por quantos segundos insistir.</summary>
        private const float LootNear = 8, LootPath = 12, LootFor = 6;
        /// <summary>Diferença de preço que faz uma principal valer mais que outra.</summary>
        private const int MuchBetter = 1500;

        private DroppedGun _loot;
        private float _lootIn, _lootUntil;
        /// <summary>A última que não deu para alcançar.</summary>
        private int _spurned = -1;
        /// <summary>Balas já atiradas com a arma da mão e quantas ela tinha; 0 é a carga de fábrica.</summary>
        private int _fired, _load;

        /// <summary>Ficha da arma que ele leva, com os acessórios.</summary>
        public WeaponDef Carried => AttachmentRules.Fit(Weapons.Get(Gun), Def.Kit);

        /// <summary>Carregador e reserva que sobram. O bot não fica sem munição: a conta só vale para a arma que ele larga.</summary>
        public (int Ammo, int Reserve) Rounds(WeaponDef gun)
        {
            int left = Math.Max(1, (_load > 0 ? _load : gun.Capacity + gun.Reserve) - _fired), ammo = Math.Min(left, gun.Capacity - _fired % gun.Capacity);
            return (ammo, left - ammo);
        }

        public bool Wants(WeaponDef gun)
        {
            var held = Weapons.Get(Gun);
            return gun.Slot == WeaponSlot.Primary && gun.Id != held.Id && !Gear.Shield && (held.Slot != WeaponSlot.Primary || gun.Cost - held.Cost >= MuchBetter);
        }

        /// <summary>Passa a lutar com a arma recolhida; o corpo, a vida e o jeito continuam os dele.</summary>
        public void Rearm(DroppedGun g)
        {
            var like = RosterRules.Gunner(g.Def.Id, SquadId.Police);
            var d = Def.Clone();
            d.Weapon = g.Def.Id; d.Damage = like.Damage; d.Burst = like.Burst; d.ShotInterval = like.ShotInterval; d.BurstPause = like.BurstPause;
            d.AimError = like.AimError; d.Preferred = like.Preferred; d.Aggression = like.Aggression; d.SightRange = like.SightRange;
            d.Kit = null; d.Quiet = 0; d.Flash = 1;
            Def = AttachmentRules.Fit(d, g.Def.Kit);
            Held = d.Weapon;
            _load = g.Ammo + g.Reserve; _fired = 0; _burstLeft = 0;
        }

        private bool AtEase => (Orders == null || (!Orders.Hold && !Orders.Focus)) && _calledFor <= 0 && !SeesTarget && Fleeing <= 0 && _lobbing == null && _sinceHit > 3;

        /// <summary>Verdadeiro enquanto ele estiver indo buscar uma arma.</summary>
        private bool Scavenge(float dt, AIContext ctx)
        {
            var drops = ctx.Drops;
            if (drops == null) return false;
            if (_loot != null && (!drops.Has(_loot) || ctx.Time > _lootUntil || !Wants(_loot.Def) || !AtEase))
            {
                if (ctx.Time > _lootUntil) _spurned = _loot.Uid;
                _loot = null; _wait = 0;
                if (!Climbing) _path.Clear();
            }
            if (_loot == null)
            {
                _lootIn -= dt;
                if (_lootIn > 0 || Climbing || drops.Items.Count == 0 || !AtEase) return false;
                _lootIn = 0.5f;
                DroppedGun best = null; float near = LootNear;
                for (int i = 0; i < drops.Items.Count; i++)
                {
                    var g = drops.Items[i];
                    float d = Vec3.Flat(g.P, _pos);
                    if (d < near && g.Uid != _spurned && MathF.Abs(g.P.Y - _pos.Y) < 2.5f && Wants(g.Def)) { near = d; best = g; }
                }
                if (best == null) return false;
                Go(best.P, ctx);
                var end = _path.Count > 0 ? _path[_path.Count - 1] : _pos;
                if (Vec3.Flat(end, best.P) > 1 || MathF.Abs(end.Y - best.P.Y) > 1 || PathLength() > LootPath) { _path.Clear(); _spurned = best.Uid; return false; }
                _loot = best; _lootUntil = ctx.Time + LootFor;
            }
            if (Vec3.Flat(_pos, _loot.P) < 1.1f && MathF.Abs(_pos.Y - _loot.P.Y) < 1.2f)
            {
                var found = _loot; _loot = null; _wait = 0; _path.Clear();
                ctx.Take(this, found);
            }
            else if (Arrived) Go(_loot.P, ctx);
            return true;
        }
    }
}
