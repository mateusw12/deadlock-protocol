using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Audio
{
    /// <summary>Avisos de interface que não vêm da simulação.</summary>
    public enum UiSound { Hover, Click, Buy, Deny, Alert, Objective, Win, Lose, Terminal, Beep }

    public sealed partial class AudioDirector
    {
        private const int TagReload = 1, TagCycle = 2, TagRound = 3;
        /// <summary>Entre estas distâncias o tiro passa do clipe de perto para o de longe.</summary>
        private const float NearShot = 22f, FarShot = 55f;

        private enum Mag { Pistol, Smg, Rifle, Heavy, Sniper }

        private sealed class Gun
        {
            public SoundSet Close, Far, TailIn, TailOut, Mech, MagOut, MagIn, Bolt, Cycle;
            public float SpinUp;
            public bool PerShell, Revolver, Hull, Brass, Hush;
        }

        private Gun[] _guns;
        private SoundSet[] _ui, _walk, _run, _crouch, _land, _impact;
        private SoundSet _shellConcrete, _shellMetal, _shellWood, _shellDirt, _shellHull, _gear, _cloth, _jump;
        private SoundSet _pin, _toss, _bounceHard, _bounceSoft, _smoke, _flash, _flashFar, _blastNear, _blastFar, _debris, _bombBlast, _ringing;
        private SoundSet _bombBeep, _bombKey, _bombArm, _bombDisarm;
        private SoundSet _draw, _aim, _selector, _dry, _shellIn, _cylOpen, _cylEject, _cylLoad, _cylClose, _spinUp, _spinLoop, _spinDown;
        private SoundSet _byCrack, _byWhiz, _slash, _stab, _knifeDraw, _bladeWall, _bladeFlesh, _ricochet;
        private SoundSet _impBody, _impVest, _impHelmet, _impShield, _bodyFall, _hurt;
        private SoundSet _doorSteelOpen, _doorSteelClose, _doorWoodOpen, _doorWoodClose, _doorLabOpen, _doorLabClose, _gateStart, _gateLoop, _gateStop;
        private SoundSet _glassBreak, _glassFall, _lampBreak, _lampHit, _dropMetal, _dropWood, _tyrePop, _tyreLeak, _relay, _pickup, _shieldRaise, _shieldLower;
        private SoundSet _hit, _head, _kill;

        private bool _lab;
        private float _spinUntil;
        private SurfaceKind _groundSurface;
        private WeaponId _weapon;
        private Vector3 _plantedAt;
        /// <summary>Portas de madeira já vistas: DoorStop não diz o material.</summary>
        private readonly Vector3[] _woodDoors = new Vector3[24];
        private int _woodCount;

        private static readonly string[] Surfaces = { "concrete", "metal", "wood", "dirt", "glass", "snow" };

        private void LoadSets()
        {
            SoundSet S(string id) => _lib.Get(id);
            SoundSet[] BySurface(string prefix)
            {
                var a = new SoundSet[Surfaces.Length];
                for (int i = 0; i < a.Length; i++) a[i] = S(prefix.Replace("*", Surfaces[i]));
                return a;
            }

            _walk = BySurface("Footsteps/step_*_walk");
            _run = BySurface("Footsteps/step_*_run");
            _crouch = BySurface("Footsteps/step_*_crouch");
            _land = BySurface("Footsteps/land_*");
            _impact = BySurface("Impacts/imp_*");
            _gear = S("Footsteps/gear"); _cloth = S("Footsteps/cloth"); _jump = S("Footsteps/jump");

            _ui = new[]
            {
                S("UI/hover"), S("UI/click"), S("UI/buy"), S("UI/deny"), S("UI/alert"), S("UI/objective"), S("UI/win"), S("UI/lose"),
                S("UI/terminal"), S("UI/beep"),
            };
            _hit = S("UI/hit"); _head = S("UI/head"); _kill = S("UI/kill");

            _shellConcrete = S("Impacts/shell_concrete"); _shellMetal = S("Impacts/shell_metal"); _shellWood = S("Impacts/shell_wood");
            _shellDirt = S("Impacts/shell_dirt"); _shellHull = S("Impacts/shell_hull");
            _pin = S("Grenades/pin"); _toss = S("Grenades/toss"); _bounceHard = S("Grenades/bounce_hard"); _bounceSoft = S("Grenades/bounce_soft");
            _smoke = S("Grenades/smoke"); _flash = S("Grenades/flash"); _flashFar = S("Grenades/flash_far"); _ringing = S("Ears/ringing");
            _blastNear = S("World/blast_near"); _blastFar = S("World/blast_far"); _debris = S("World/blast_debris"); _bombBlast = S("World/bomb_blast");
            _bombBeep = S("Bomb/beep"); _bombKey = S("Bomb/key"); _bombArm = S("Bomb/arm"); _bombDisarm = S("Bomb/disarm");

            _draw = S("Weapons/draw"); _aim = S("Weapons/aim"); _selector = S("Weapons/selector"); _dry = S("Weapons/dry");
            _shellIn = S("Weapons/shellin"); _cylOpen = S("Weapons/cylopen"); _cylEject = S("Weapons/cyleject");
            _cylLoad = S("Weapons/cylload"); _cylClose = S("Weapons/cylclose");
            _spinUp = S("Weapons/spin_up"); _spinLoop = S("Weapons/spin_loop"); _spinDown = S("Weapons/spin_down");
            _byCrack = S("Weapons/by_crack"); _byWhiz = S("Weapons/by_whiz");
            _slash = S("Weapons/knife_slash"); _stab = S("Weapons/knife_stab"); _knifeDraw = S("Weapons/knife_draw");
            _bladeWall = S("Impacts/blade_wall"); _bladeFlesh = S("Impacts/blade_flesh"); _ricochet = S("Impacts/ricochet");
            _impBody = S("Impacts/imp_body"); _impVest = S("Impacts/imp_vest"); _impHelmet = S("Impacts/imp_helmet"); _impShield = S("Impacts/imp_shield");

            _bodyFall = S("World/body_fall"); _hurt = S("World/hurt");
            _doorSteelOpen = S("World/door_steel_open"); _doorSteelClose = S("World/door_steel_close");
            _doorWoodOpen = S("World/door_wood_open"); _doorWoodClose = S("World/door_wood_close");
            _doorLabOpen = S("World/door_lab_open"); _doorLabClose = S("World/door_lab_close");
            _gateStart = S("World/gate_start"); _gateLoop = S("World/gate_loop"); _gateStop = S("World/gate_stop");
            _glassBreak = S("World/glass_break"); _glassFall = S("World/glass_fall"); _lampBreak = S("World/lamp_break"); _lampHit = S("World/lamp_hit");
            _dropMetal = S("World/drop_metal"); _dropWood = S("World/drop_wood"); _tyrePop = S("World/tyre_pop"); _tyreLeak = S("World/tyre_leak");
            _relay = S("World/relay"); _pickup = S("World/pickup"); _shieldRaise = S("World/shield_raise"); _shieldLower = S("World/shield_lower");

            var magOut = new SoundSet[5]; var magIn = new SoundSet[5]; var bolt = new SoundSet[5];
            var mags = new[] { "pistol", "smg", "rifle", "heavy", "sniper" };
            for (int i = 0; i < mags.Length; i++)
            {
                magOut[i] = S("Weapons/magout_" + mags[i]); magIn[i] = S("Weapons/magin_" + mags[i]); bolt[i] = S("Weapons/bolt_" + mags[i]);
            }
            SoundSet slide = S("Weapons/mech_slide"), open = S("Weapons/mech_open"), mbolt = S("Weapons/mech_bolt"), heavy = S("Weapons/mech_heavy");
            SoundSet pump = S("Weapons/pumpcycle"), lever = S("Weapons/levercycle"), boltCycle = S("Weapons/boltcycle");

            var ids = (WeaponId[])System.Enum.GetValues(typeof(WeaponId)); _guns = new Gun[ids.Length];
            foreach (var w in ids)
            {
                if (w == WeaponId.None || w.Blade()) continue;
                string n = w.ToString().ToLowerInvariant();
                var g = new Gun
                {
                    Close = S("Weapons/shot_" + n + "_close"), Brass = true, Hush = w == WeaponId.Silent,
                };
                // A Coral já é abafada: não tem tiro de longe nem cauda.
                if (!g.Hush) { g.Far = S("Weapons/shot_" + n + "_far"); g.TailIn = S("Weapons/shot_" + n + "_tailin"); g.TailOut = S("Weapons/shot_" + n + "_tailout"); }
                Mag m = Mag.Heavy;
                switch (w)
                {
                    case WeaponId.Pistol: case WeaponId.Autopistol: case WeaponId.Magnum: m = Mag.Pistol; g.Mech = slide; break;
                    case WeaponId.Revolver: m = Mag.Pistol; g.Revolver = true; g.Brass = false; g.Cycle = S("Weapons/hammer"); break;
                    // Abre, tira os cartuchos, põe outros e fecha.
                    case WeaponId.Sawnoff: g.Revolver = true; g.Brass = false; break;
                    case WeaponId.Smg: case WeaponId.Grease: m = Mag.Smg; g.Mech = open; break;
                    case WeaponId.Pdw: case WeaponId.Silent: m = Mag.Smg; g.Mech = mbolt; break;
                    case WeaponId.Carbine: case WeaponId.Bullpup: case WeaponId.Scout: case WeaponId.Support: m = Mag.Rifle; g.Mech = mbolt; break;
                    case WeaponId.Lever: m = Mag.Rifle; g.Cycle = lever; g.Brass = false; break;
                    case WeaponId.Marksman: case WeaponId.Antimat: m = Mag.Sniper; g.Cycle = boltCycle; break;
                    case WeaponId.Precision: m = Mag.Sniper; g.Mech = heavy; break;
                    case WeaponId.Pump: g.Cycle = pump; g.PerShell = g.Hull = true; g.Brass = false; break;
                    case WeaponId.Shotgun: case WeaponId.Drum: g.Mech = heavy; g.Hull = true; break;
                    case WeaponId.Rotary: g.SpinUp = 0.6f; break;
                    case WeaponId.Minigun: g.SpinUp = 0.9f; break;
                    default: g.Mech = heavy; break;
                }
                g.MagOut = magOut[(int)m]; g.MagIn = magIn[(int)m]; g.Bolt = bolt[(int)m];
                _guns[(int)w] = g;
            }
        }

        private Gun GunOf(WeaponId w) => (int)w >= 0 && (int)w < _guns.Length ? _guns[(int)w] : null;

        private static Vector3 V(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
        private static float Vary(float spread) => 1f + Random.Range(-spread, spread);

        // ---------- fora da simulação

        /// <summary>Menus, loja e HUD.</summary>
        public void PlayUi(UiSound id) => Emit(_ui[(int)id], Cat.Ui, Play.Flat(id == UiSound.Hover ? 0.5f : 1f));

        /// <summary>Bipe da bomba armada; near vai de 0 (recém-armada) a 1 (vai explodir). A integração dita o ritmo.</summary>
        public void BombBeep(Vector3 at, float near) =>
            Emit(_bombBeep, Cat.World, Play.World(at, 0.8f + 0.2f * near, near > 0.85f ? 1.25f : 1f, 6f, 90f, 0.3f));

        /// <summary>Tecla apertada enquanto alguém arma.</summary>
        public void BombKey(Vector3 at) => Emit(_bombKey, Cat.World, Play.World(at, 0.7f, Vary(0.05f), 2f, 30f));

        /// <summary>Mira levantada ou baixada (não há evento).</summary>
        public void Aim() => Emit(_aim, Cat.Mech, Play.Flat(0.7f, Vary(0.04f)));

        /// <summary>Móvel que reage: falha, quebra, solta lata ou vaza.</summary>
        private void Gadget(GadgetHit h)
        {
            if (ReactOf == null) return; var of = ReactOf(h.Gadget);
            var at = V(h.P);
            switch (h.Turn)
            {
                case GadgetTurn.Worn: if (of.Power) Emit(_lampHit, Cat.World, Play.World(at, 0.5f, Vary(0.1f), 3f, 35f)); break;
                case GadgetTurn.Broke:
                    if (of.Of == SurfaceKind.Glass) Emit(_glassBreak, Cat.World, Play.World(at, 0.65f, Vary(0.1f) * 1.25f, 3f, 45f));
                    else Emit(_impact[(int)of.Of], Cat.World, Play.World(at, 1f, Vary(0.08f) * 0.6f, 5f, 60f));
                    if (of.Power) Later(0.06f, _lampBreak, Cat.World, Play.World(at, 0.7f, Vary(0.08f), 3f, 45f));
                    if (of.Water) Emit(_splashRun, Cat.World, Play.World(at, 1f, Vary(0.06f) * 0.8f, 3f, 30f));
                    break;
                // A lata bate no chão pouco depois de sair.
                case GadgetTurn.Can: Later(UnityEngine.Random.Range(0.25f, 0.6f), _dropMetal, Cat.World, Play.World(at, 0.35f, Vary(0.15f) * 1.5f, 2f, 22f)); break;
                case GadgetTurn.Leak: Emit(_splashWalk, Cat.World, Play.World(at, 0.6f, Vary(0.08f) * 1.1f, 2f, 18f)); break;
            }
        }

        /// <summary>Troca do modo de tiro, caso a integração tenha.</summary>
        public void Selector() => Emit(_selector, Cat.Mech, Play.Flat(1f));

        // ---------- eventos

        public void On(SimEvent e)
        {
            switch (e)
            {
                case PlayerShot s: Shot(s.Weapon, s.Quiet); break;
                case EnemyShot s: Enemy(s); break;
                case Footstep s: Step(s); break;
                case Impact i: Hit(i); break;

                case GrenadePin _: Emit(_pin, Cat.Grenade, Play.Flat(1f, Vary(0.04f))); break;
                case GrenadeDraw _: Emit(_draw, Cat.Mech, Play.Flat(0.8f, 1.15f)); break;
                case GrenadeThrow t:
                    Emit(_toss, Cat.Grenade, t.From.HasValue
                        ? Play.World(V(t.From.Value), 0.8f, t.How == ThrowKind.Long ? 1f : 0.8f, 2f, 25f)
                        : Play.Flat(0.8f, t.How == ThrowKind.Long ? 1f : 0.8f));
                    break;
                case GrenadeBounce b:
                    Emit(b.Surface == SurfaceKind.Dirt || b.Surface == SurfaceKind.Wood || b.Surface == SurfaceKind.Snow ? _bounceSoft : _bounceHard, Cat.Grenade,
                        Play.World(V(b.P), Mathf.Min(1f, 0.2f + b.Speed / 11f), Vary(0.08f), 3f, 45f));
                    break;
                case GrenadeBurst b: Burst(b); break;
                case Shocked s:
                    _deaf = Mathf.Max(_deaf, Mathf.Clamp01(s.Strength));
                    if (s.Strength > 0.1f) Emit(_ringing, Cat.Ear, Play.Flat(0.7f * s.Strength));
                    break;
                case Flashed f:
                    _deaf = Mathf.Max(_deaf, 0.6f * Mathf.Clamp01(f.Strength));
                    if (f.Strength > 0.15f) Emit(_ringing, Cat.Ear, Play.Flat(0.6f * f.Strength, 1.03f));
                    break;

                case SwingStart s:
                    if (s.Kind == MeleeKind.Butt) { Emit(_cloth, Cat.Mech, Play.Flat(1f, Vary(0.07f))); Emit(_gear, Cat.Mech, Play.Flat(0.8f, Vary(0.07f))); break; }
                    Emit(s.Kind == MeleeKind.Slash ? _slash : _stab, Cat.Mech, Play.Flat(0.9f, Vary(0.07f)));
                    break;
                case Inspect _: Emit(_weapon.Blade() ? _knifeDraw : _cloth, Cat.Mech, Play.Flat(0.4f)); break;
                case DryFire _: Emit(_dry, Cat.Mech, Play.Flat(1f, Vary(0.03f))); break;
                case SpinUp _: Spin(); break;
                case ReloadStart r: Reload(r.Seconds); break;
                case ReloadEnd r:
                    Cancel(TagReload);
                    var held = GunOf(_weapon);
                    if (held != null && held.PerShell && !r.Cut) Later(0.24f, held.Cycle, Cat.Mech, Play.Flat(1f), TagCycle);
                    break;
                case WeaponSwitch s: Switch(s.Weapon); break;

                case EnemyHit h: Wounded(h); break;
                case EnemyDeath d: Later(0.45f, _bodyFall, Cat.World, Play.World(V(d.P), 0.9f, Vary(0.08f), 3f, 40f)); break;
                case EnemySpotted s: Emit(_ui[(int)UiSound.Alert], Cat.World, Play.World(V(s.P), 0.7f, 1f, 4f, 45f)); break;
                case PlayerHit _: Emit(_hurt, Cat.Ear, Play.Flat(0.8f, Vary(0.06f))); break;
                case ShieldStruck s:
                    Emit(_impShield, Cat.Impact, Play.World(V(s.P), 1f, Vary(0.06f), 3f, 60f));
                    break;
                case VisorMove v: VisorSound(v.On, v.Done); break;
                case GuardChange g: Emit(g.Up ? _shieldRaise : _shieldLower, Cat.Mech, Play.Flat(1f, Vary(0.04f))); break;
                case PlayerDeath _:
                    Cancel(TagReload);
                    Cancel(TagCycle);
                    SpinDown();
                    if (TeamMatch) Emit(_land[(int)_groundSurface], Cat.Step, Play.Flat(0.9f, 0.7f));
                    else PlayUi(UiSound.Lose);
                    break;
                case PlayerSpawn _:
                    _deaf = 0f;
                    Emit(_draw, Cat.Mech, Play.Flat(0.8f));
                    break;

                case Vault v when v.Id != Teams.PlayerId: Emit(_jump, Cat.Step, Play.World(V(v.P), 0.8f, 1f, 3f, 25f)); break;
                case Called _: PlayUi(UiSound.Alert); break;
                case Vault _:
                case Jump _:
                    Emit(_jump, Cat.Step, Play.Flat(0.7f, Vary(0.05f)));
                    break;
                case Land l:
                    Emit(_land[(int)_groundSurface], Cat.Step, Play.Flat(Mathf.Min(1f, l.Speed / 9f), Vary(0.05f), 0.15f));
                    Splash(Ear + Vector3.down * 1.6f, Mathf.Min(1f, l.Speed / 9f), true);
                    break;

                case DoorMove d: Door(d); break;
                case DoorStop d: DoorEnd(d); break;
                case GlassBreak g:
                    Emit(_glassBreak, Cat.World, Play.World(V(g.P), 1f, Vary(0.1f), 5f, 80f));
                    Later(0.4f, _glassFall, Cat.World, Play.World(V(g.P), 0.7f, Vary(0.1f), 3f, 40f));
                    break;
                case TyreBurst t:
                    Emit(_tyrePop, Cat.World, Play.World(V(t.P), 1f, Vary(0.05f), 6f, 90f));
                    Emit(_tyreLeak, Cat.World, Play.World(V(t.P), 0.9f, Vary(0.05f), 2f, 35f));
                    break;
                case LampHit l:
                    Emit(l.Broke ? _lampBreak : _lampHit, Cat.World, Play.World(V(l.P), l.Broke ? 1f : 0.7f, Vary(0.08f), 3f, 50f));
                    break;
                case PropBreak b:
                    // Madeira estala e cai; louça e tela tilintam; o resto só amassa. O material vem do objeto da fase.
                    var kind = BreakOf?.Invoke(b.Prop) ?? SurfaceKind.Dirt; var spot = V(b.P);
                    if (kind == SurfaceKind.Glass) Emit(_glassBreak, Cat.World, Play.World(spot, 0.6f, Vary(0.1f) * 1.25f, 3f, 45f));
                    else Emit(_impact[(int)kind], Cat.World, Play.World(spot, 1f, Vary(0.1f) * 0.75f, 4f, 50f));
                    if (kind == SurfaceKind.Wood) Later(0.12f, _dropWood, Cat.World, Play.World(spot, 0.8f, Vary(0.12f), 3f, 35f));
                    break;
                case GadgetHit h: Gadget(h); break;
                case PropCrack c:
                    Emit(_impact[(int)(BreakOf?.Invoke(c.Prop) ?? SurfaceKind.Dirt)], Cat.World, Play.World(V(c.P), 0.8f, Vary(0.1f) * 0.85f, 3f, 40f));
                    break;
                case PropLand p:
                    Emit(p.Metal ? _dropMetal : _dropWood, Cat.World, Play.World(V(p.P), Mathf.Min(0.9f, p.Speed / 6f), Vary(0.15f), 3f, 26f));
                    break;
                case BeltToggle b: Emit(_relay, Cat.World, Play.World(V(b.P), 0.9f, b.On ? 1.05f : 0.9f, 3f, 40f)); break;

                case Pickup _: Emit(_pickup, Cat.Mech, Play.Flat(1f)); break;
                case CanisterPin _: Emit(_pin, Cat.World, Play.Flat(1f, 0.85f)); break;
                case CanisterLeak c: Emit(_tyrePop, Cat.World, Play.World(V(c.P), 0.8f, 1.25f, 4f, 60f)); break;
                case CanisterHiss c: Emit(_tyreLeak, Cat.World, Play.World(V(c.P), 0.35f + 0.5f * c.Left, (c.Cold ? 0.85f : 1.15f) + 0.1f * c.Left, 2.5f, 40f)); break;
                case CanisterBurst c: Emit(_tyrePop, Cat.World, Play.World(V(c.P), 1f, 0.55f, 10f, 160f)); Emit(_dropMetal, Cat.World, Play.World(V(c.P), 1f, 0.8f, 6f, 90f)); break;
                case PropTaken t:
                    if (t.By == Teams.PlayerId) { Emit(_cloth, Cat.Mech, Play.Flat(1f, Vary(0.07f))); Emit(_dropWood, Cat.Mech, Play.Flat(0.35f, 0.9f)); }
                    else Emit(_cloth, Cat.World, Play.World(V(t.P), 0.8f, Vary(0.08f), 2f, 16f));
                    break;
                case PropThrown t:
                    if (t.By == Teams.PlayerId) Emit(_slash, Cat.Mech, Play.Flat(0.8f, t.Heavy ? 0.7f : 0.85f)); else Emit(_slash, Cat.World, Play.World(V(t.P), 0.9f, t.Heavy ? 0.7f : 0.85f, 3f, 24f));
                    break;
                case CarryBlow _: Emit(_cloth, Cat.Mech, Play.Flat(1f, Vary(0.07f))); Emit(_slash, Cat.Mech, Play.Flat(0.8f, 0.75f)); break;
                case GunDropped d: Later(0.3f, _gear, Cat.World, Play.World(V(d.P), 0.8f, Vary(0.1f), 2f, 25f)); break;
                case GunTaken t:
                    if (t.By == LocalPlayerId) Emit(_pickup, Cat.Mech, Play.Flat(0.8f));
                    else Emit(_gear, Cat.World, Play.World(V(t.P), 0.8f, Vary(0.08f), 2f, 20f));
                    break;
                case PurchaseDenied _: PlayUi(UiSound.Deny); break;
                case LastMinute _: PlayUi(UiSound.Beep); break;
                case MatchOver m:
                    PlayUi(Outcome(m.Winner));
                    break;

                case BombPhase p:
                    if (p.Phase == Phase.Live) Emit(_ui[(int)UiSound.Objective], Cat.Ui, Play.Flat(0.6f));
                    break;
                case BombDropped d: Emit(_dropWood, Cat.World, Play.World(V(d.At), 0.5f, 1.1f, 2f, 20f)); break;
                case BombPicked p:
                    if (p.By == LocalPlayerId) Emit(_pickup, Cat.Mech, Play.Flat(0.8f, 0.9f));
                    break;
                case BombPlanted p:
                    _plantedAt = V(p.At);
                    Emit(_bombArm, Cat.World, Play.World(_plantedAt, 1f, 1f, 6f, 90f));
                    Emit(_ui[(int)UiSound.Alert], Cat.Ui, Play.Flat(1f, 0.7f));
                    break;
                case BombDefused _:
                    Emit(_bombDisarm, Cat.World, Play.World(_plantedAt, 1f, 1f, 6f, 90f));
                    PlayUi(UiSound.Terminal);
                    break;
                case BombExploded x:
                    Emit(_bombBlast, Cat.Blast, Play.World(V(x.At), 1f, 1f, 30f, 600f, 1f));
                    Later(0.5f, _debris, Cat.Blast, Play.World(V(x.At), 1f, 0.7f, 10f, 200f));
                    break;
                case BombRoundEnd r:
                    Later(r.Reason == EndReason.Explosion ? 1.2f : 0.3f, _ui[(int)Outcome(r.Winner)], Cat.Ui, Play.Flat(0.6f), TagRound);
                    break;
                case BombMatchEnd m:
                    Cancel(TagRound);
                    PlayUi(Outcome(m.Winner));
                    break;
                // Sem som, como na web: Kill, EnemySpawned, EnemyStunned, PropGone, PickupTaken, Restock, BombRound, BombSides.
            }
        }

        /// <summary>Nulo ou -1 é empate.</summary>
        private UiSound Outcome(int? winner) => winner == LocalTeam ? UiSound.Win : winner >= 0 ? UiSound.Lose : UiSound.Objective;

        // ---------- armas

        private void Switch(WeaponId w)
        {
            _weapon = w;
            Cancel(TagReload);
            Cancel(TagCycle);
            SpinDown();
            Emit(w.Blade() ? _knifeDraw : _draw, Cat.Mech, Play.Flat(1f, Vary(0.03f)));
        }

        /// <summary>O silenciador deixa passar só o grave do estampido, em Hz.</summary>
        private const float QuietCut = 1500f;

        private void Shot(WeaponId w, bool quiet)
        {
            var g = GunOf(w);
            if (g == null) return;
            _weapon = w;
            float pitch = Vary(0.025f);
            if (quiet) { var puff = g.Hush ? Play.Flat(0.8f, pitch, 0.15f) : Play.Flat(0.34f, pitch * 1.12f, 0.15f); if (!g.Hush) puff.Muffle = QuietCut; Emit(g.Close, Cat.Gun, puff); }
            else Emit(g.Close, Cat.Gun, Play.Flat(1f, pitch, 0.5f));
            if (!quiet) Emit(_indoor > 0.55f ? g.TailIn : g.TailOut, Cat.Tail, Play.Flat(0.9f, pitch, 0.3f));
            if (g.Mech != null) Emit(g.Mech, Cat.Mech, Play.Flat(0.6f, Vary(0.04f)));
            if (g.Cycle != null) Later(g.PerShell ? 0.16f : 0.3f, g.Cycle, Cat.Mech, Play.Flat(1f), TagCycle);
            if (g.SpinUp > 0f) KeepSpinning();
            if (g.Hull || g.Brass)
            {
                var shell = g.Hull ? _shellHull
                    : _groundSurface == SurfaceKind.Metal ? _shellMetal
                    : _groundSurface == SurfaceKind.Wood ? _shellWood
                    : _groundSurface == SurfaceKind.Dirt || _groundSurface == SurfaceKind.Snow ? _shellDirt : _shellConcrete;
                Later(Random.Range(0.45f, 0.6f), shell, Cat.Casing, Play.Flat(0.8f, Vary(0.08f), 0.2f));
            }
        }

        private void Reload(float seconds)
        {
            Cancel(TagReload);
            var g = GunOf(_weapon);
            if (g == null) return;
            if (g.PerShell)
            {
                Later(seconds * 0.55f, _shellIn, Cat.Mech, Play.Flat(1f, Vary(0.05f)), TagReload);
                return;
            }
            if (g.Revolver)
            {
                Emit(_cylOpen, Cat.Mech, Play.Flat(1f));
                Later(seconds * 0.22f, _cylEject, Cat.Mech, Play.Flat(1f), TagReload);
                Later(seconds * 0.55f, _cylLoad, Cat.Mech, Play.Flat(1f), TagReload);
                Later(seconds * 0.82f, _cylClose, Cat.Mech, Play.Flat(1f), TagReload);
                return;
            }
            Emit(g.MagOut, Cat.Mech, Play.Flat(1f, Vary(0.03f)));
            Later(seconds * 0.68f, g.MagIn, Cat.Mech, Play.Flat(1f, Vary(0.03f)), TagReload);
            Later(seconds * 0.8f, g.Bolt, Cat.Mech, Play.Flat(1f, Vary(0.03f)), TagReload);
        }

        private void Spin()
        {
            var g = GunOf(_weapon);
            float time = g != null && g.SpinUp > 0f ? g.SpinUp : 0.6f;
            // O clipe chega ao giro cheio em 0,75 s.
            Emit(_spinUp, Cat.Mech, Play.Flat(0.8f, 0.75f / time));
            _spinUntil = Time.time + time + 0.2f;
            if (!_spin.isPlaying && _spinLoop != null && (_spin.clip = _spinLoop.Next()) != null)
            {
                if (SfxGroup != null) _spin.outputAudioMixerGroup = SfxGroup;
                _spin.volume = 0f;
                _spin.PlayDelayed(time);
            }
        }

        private void KeepSpinning()
        {
            _spinUntil = Time.time + 0.15f;
            if (_spin.isPlaying || _spinLoop == null || (_spin.clip = _spinLoop.Next()) == null) return;
            _spin.volume = _settings.VolMaster * _settings.VolSfx;
            _spin.Play();
        }

        private void SpinDown()
        {
            _spinUntil = 0f;
            if (!_spin.isPlaying) return;
            _spin.Stop();
            Emit(_spinDown, Cat.Mech, Play.Flat(0.8f));
        }

        private void Enemy(EnemyShot s)
        {
            var w = EnemyWeapon != null ? EnemyWeapon(s.Id) : WeaponId.Carbine;
            var g = GunOf(w) ?? _guns[(int)WeaponId.Carbine];
            Vector3 from = V(s.From), to = V(s.To);
            float d = Vector3.Distance(from, Ear);
            float far = Mathf.InverseLerp(NearShot, FarShot, d), pitch = Vary(0.04f);
            if (s.Quiet) { var puff = g.Hush ? Play.World(from, 1f, pitch, 2f, 30f, 0.2f) : Play.World(from, 0.5f, pitch * 1.12f, 2f, 30f, 0.2f); if (!g.Hush) puff.Muffle = QuietCut; Emit(g.Close, Cat.Gun, puff); }
            else
            {
                if (far < 1f) Emit(g.Close, Cat.Gun, Play.World(from, 1f - far, pitch, 7f, 200f, 0.6f));
                if (far > 0f) Emit(g.Far, Cat.Gun, Play.World(from, far * Mathf.Lerp(0.5f, 1f, _hush), pitch, 40f, 400f, 0.6f));
                var tail = Play.World(from, 0.8f, pitch, 14f, 220f, 0.4f);
                tail.Spread = 90f;
                if (d < FarShot) Emit(_indoor > 0.55f ? g.TailIn : g.TailOut, Cat.Tail, tail);
            }

            if (s.Hit) return;
            // Ponto da trajetória mais perto do ouvido.
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 1f) return;
            dir /= len;
            var near = from + dir * Mathf.Clamp(Vector3.Dot(Ear - from, dir), 0f, len);
            if ((near - Ear).sqrMagnitude > 16f) return;
            Emit(_byCrack, Cat.Impact, Play.World(near, 0.7f, Vary(0.1f), 2f, 20f, 0.2f));
            Emit(_byWhiz, Cat.Impact, Play.World(near, 0.8f, Vary(0.2f), 2f, 20f, 0.2f));
        }

        private void Hit(Impact i)
        {
            var at = V(i.P);
            if (i.Blade && !i.Blunt)
            {
                Emit(_bladeWall, Cat.Impact, Play.World(at, i.Surface == SurfaceKind.Metal ? 1f : 0.6f, Vary(0.08f), 2f, 30f));
                return;
            }
            Emit(_impact[(int)i.Surface], Cat.Impact, Play.World(at, 0.8f, Vary(0.12f), 3f, 60f));
            if ((i.Surface == SurfaceKind.Metal || i.Surface == SurfaceKind.Concrete) && Random.value < 0.08f)
                Emit(_ricochet, Cat.Impact, Play.World(at, 0.7f, Vary(0.15f), 4f, 70f));
        }

        private void Wounded(EnemyHit h)
        {
            var at = V(h.P);
            bool mine = h.By == LocalPlayerId;
            if (!h.Blade || h.Blunt) Emit(h.Armored ? (h.Head ? _impHelmet : _impVest) : _impBody, Cat.Impact, Play.World(at, 0.9f, Vary(0.08f), 3f, 60f));
            if (!mine) return;
            if (h.Blade && !h.Blunt) Emit(_bladeFlesh, Cat.Impact, Play.Flat(0.9f, Vary(0.08f)));
            Emit(h.Killed ? _kill : h.Head ? _head : _hit, Cat.Ui, Play.Flat(1f));
        }

        // ---------- mundo

        private void Step(Footstep s)
        {
            int surface = (int)s.Surface;
            var set = s.Loud <= 0.4f ? _crouch[surface] : s.Loud < 0.8f ? _walk[surface] : _run[surface];
            if (s.Player)
            {
                _groundSurface = s.Surface;
                Emit(set, Cat.Step, Play.Flat(0.75f, Vary(0.06f), 0.12f));
                Splash(V(s.P), s.Loud, true);
                if (s.Loud >= 0.8f && Random.value < 0.4f) Emit(_gear, Cat.Step, Play.Flat(0.6f, Vary(0.08f)));
                return;
            }
            Emit(set, Cat.Step, Play.World(V(s.P), _hush, Vary(0.07f), 3f * _hush, 24f * _hush, 0.3f));
            Splash(V(s.P), s.Loud, false);
        }

        private void Burst(GrenadeBurst b)
        {
            var at = V(b.P);
            if (b.Id == GrenadeId.Smoke) { Emit(_smoke, Cat.Grenade, Play.World(at, 1f, Vary(0.05f), 4f, 55f)); return; }
            float d = Vector3.Distance(at, Ear);
            float far = Mathf.InverseLerp(18f, 50f, d), pitch = Vary(0.05f);
            if (b.Id == GrenadeId.Flash)
            {
                if (far < 1f) Emit(_flash, Cat.Blast, Play.World(at, 1f - far, pitch, 8f, 200f, 0.8f));
                if (far > 0f) Emit(_flashFar, Cat.Blast, Play.World(at, far, pitch, 40f, 300f, 0.8f));
                return;
            }
            if (far < 1f) Emit(_blastNear, Cat.Blast, Play.World(at, 1f - far, pitch, 10f, 250f, 0.9f));
            if (far > 0f) Emit(_blastFar, Cat.Blast, Play.World(at, far, pitch, 55f, 450f, 0.9f));
            Later(0.35f, _debris, Cat.World, Play.World(at, 0.8f, Vary(0.1f), 5f, 50f));
        }

        private void Door(DoorMove d)
        {
            var at = V(d.P);
            if (d.Kind == DoorKind.Lift)
            {
                Emit(_relay, Cat.World, Play.World(at, 0.7f, 1f, 3f, 40f));
                Emit(_gateStart, Cat.World, Play.World(at, 1f, Vary(0.03f), 5f, 70f));
                if (_gateLoop == null || (_gate.clip = _gateLoop.Next()) == null) return;
                // ponytail: um motor de portão por vez; dois ao mesmo tempo dividem a fonte.
                _gate.transform.position = at;
                _gate.spatialBlend = 1f;
                _gate.minDistance = 4f;
                _gate.maxDistance = 60f;
                if (SfxGroup != null) _gate.outputAudioMixerGroup = SfxGroup;
                _gate.volume = _settings.VolMaster * _settings.VolSfx;
                _gate.Play();
                return;
            }
            if (d.Wood && !WoodAt(at) && _woodCount < _woodDoors.Length) _woodDoors[_woodCount++] = at;
            // Fechar soa na batida (DoorStop).
            if (!d.Open) return;
            Emit(d.Wood ? _doorWoodOpen : _lab ? _doorLabOpen : _doorSteelOpen, Cat.World, Play.World(at, 0.9f, Vary(0.08f), 3f, 45f));
        }

        private bool WoodAt(Vector3 at)
        {
            for (int i = 0; i < _woodCount; i++)
                if ((_woodDoors[i] - at).sqrMagnitude < 1f) return true;
            return false;
        }

        private void DoorEnd(DoorStop d)
        {
            var at = V(d.P);
            if (d.Kind == DoorKind.Lift)
            {
                _gate.Stop();
                Emit(_gateStop, Cat.World, Play.World(at, 1f, Vary(0.04f), 5f, 70f));
                return;
            }
            if (d.Open) return;
            var set = WoodAt(at) ? _doorWoodClose : _lab ? _doorLabClose : _doorSteelClose;
            Emit(set, Cat.World, Play.World(at, 0.9f, Vary(0.06f), 3f, 45f));
        }
    }
}
