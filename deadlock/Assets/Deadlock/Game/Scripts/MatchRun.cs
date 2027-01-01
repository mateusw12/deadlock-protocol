using System;
using System.Collections.Generic;
using System.Linq;
using Deadlock.Audio;
using Deadlock.Core;
using Deadlock.Render;
using Deadlock.UI;
using Unity.Profiling;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Serviços que vivem de uma partida para outra.</summary>
    public sealed class Services
    {
        public Common Common; public Camera Camera; public GraphicsDirector Graphics; public Fx Fx; public Weather Weather; public AudioDirector Audio; public UiRoot Ui; public Func<GameSettings> Settings; public Func<SquadId, string> Outfit;
    }

    /// <summary>Uma partida em andamento: passo fixo da simulação, câmera, eventos e fim. Espelha Game.ts.</summary>
    public sealed class MatchRun : MonoBehaviour
    {
        private static readonly ProfilerMarker InSim = new ProfilerMarker("DL Simulação"), InActors = new ProfilerMarker("DL Personagens"), InEvents = new ProfilerMarker("DL Eventos"), InDraw = new ProfilerMarker("DL Quadro"), InFeed = new ProfilerMarker("DL Interface");
        private const int MaxSteps = 5; private const float KickRise = 45;

        public static MatchRun Current { get; private set; }
        public Simulation Sim { get; private set; }
        public Stage Stage { get; private set; }
        public Services S { get; private set; }
        public MatchSetup Setup { get; private set; }
        public GunView Gun { get; private set; }
        public Actors Actors { get; private set; }
        public HudFeed Feed { get; private set; }
        public readonly PlayerInput Input = new PlayerInput();
        public IDriver Driver;
        /// <summary>Quem escuta depois do jogo; eventos já em coordenadas do Unity.</summary>
        public event Action<SimEvent> Happened;
        /// <summary>Fim, depois da pausa que mostra o último lance.</summary>
        public event Action Finished;
        /// <summary>A mira gira mais devagar com o zoom.</summary>
        public float LookScale { get; private set; } = 1;
        public bool Paused { get; set; }
        /// <summary>Mostra o placar sem a tecla.</summary>
        public bool ShowScores;
        public bool Over { get; private set; }
        /// <summary>Câmera livre para captura: posição, guinada, inclinação e campo de visão, no Unity.</summary>
        public (Vector3 At, float Yaw, float Pitch, float Fov)? Free;

        private FixtureView _fixtures; private LooseView _loose; private DropView _drops; private VisorView _visor; private DefuseView _pliers; private CarryView _carry; private readonly CameraMotion _motion = new CameraMotion(); private readonly Daze _daze = new Daze(); private readonly List<(float At, Action Run)> _later = new List<(float, Action)>();
        private float _acc, _aim0, _guard0, _kickP, _kickY, _fovEase, _hurt, _endIn, _clock, _flashT, _flash; private Vector3 _eye0, _eye1, _chase; private Vector2 _kick0; private bool _aimCut, _down; private int _chased = -1;

        public static MatchRun Create(Transform parent, Services s, MatchSetup setup, Stage stage, Simulation sim)
        {
            var go = new GameObject("Partida"); go.transform.SetParent(parent, false); var m = go.AddComponent<MatchRun>(); m.S = s; m.Setup = setup; m.Stage = stage; m.Sim = sim; Current = m;
            m._fixtures = FixtureView.Create(stage, sim, s.Fx); m._loose = LooseView.Create(go.transform, sim, s.Audio); m._drops = DropView.Create(go.transform, sim); m.Actors = Actors.Create(go.transform, sim, s.Common); m.Gun = GunView.Create(s.Camera); m._visor = VisorView.Create(s.Camera, m.Gun); m._pliers = DefuseView.Create(s.Camera, m.Gun); m._carry = CarryView.Create(s.Camera, stage, m._fixtures, sim); m.Feed = new HudFeed(m); return m;
        }

        public bool Started { get; private set; }

        /// <summary>Durante o carregamento: monta os corpos e aponta a câmera, para nada disso pesar na partida.</summary>
        public IEnumerable<float> Prepare()
        {
            var p = Sim.Player; _eye0 = _eye1 = Map.P(p.Eye); S.Camera.transform.SetPositionAndRotation(_eye0, Quaternion.Euler(0, Map.Yaw(p.Yaw), 0)); int each = (Sim.Enemies.Count + 1) / 2 + 1;
            foreach (float n in S.Common.Fill(each)) yield return n;
            Actors.Sync(); Gun.SetWeapon(p.Weapon.Def.Id); Gun.Show(false);
        }

        public void Begin()
        {
            Started = true;
            var p = Sim.Player; Gun.SetWeapon(p.Weapon.Def.Id); Gun.SetShield(p.Shield); Input.Yaw = p.Yaw; _eye0 = _eye1 = Map.P(p.Eye); var a = S.Audio; a.BreakOf = i => Breakable.Get(Sim.Level.Props[i].Id)?.Of ?? SurfaceKind.Dirt; a.ReactOf = i => { var r = Sim.Fixtures.Gadgets[i].Of; return (r.Of, r.Power, r.Water); }; a.EnemyWeapon = id => id >= 0 && id < Sim.Enemies.Count ? Sim.Enemies[id].Gun : WeaponId.Carbine; a.TeamMatch = Sim.IsTeams; a.OpenSky = Weather.Exposed; a.LocalPlayerId = Teams.PlayerId; a.LocalTeam = Teams.Player;
            Actors.Sync(); Stage.ShowPickups(Sim.PickupsTaken); foreach (var e in Sim.Drain()) { Map.Turn(e); On(e); } Feed.Begin();
        }

        /// <summary>Quanto do desarme com o kit já foi; -1 se quem joga não está nisso.</summary>
        private float Cutting()
        {
            var r = Sim.Bomb?.Rules; return r?.Action is BombAction a && a.Kind == ActKind.Defuse && a.By == BombPlayRules.Human && r.Members[a.By].Items.Contains(BombRules.Kit) ? a.Progress : -1;
        }

        private void OnDestroy() { if (Current == this) Current = null; if (Gun != null) Destroy(Gun.gameObject); if (_visor != null) Destroy(_visor.gameObject); if (_pliers != null) Destroy(_pliers.gameObject); if (_carry != null) Destroy(_carry.gameObject); ScreenBlind.Clear(); LensWater.Clear(); if (S?.Ui != null) S.Ui.Root.style.opacity = 1; }

        private void Later(float seconds, Action run) => _later.Add((_clock + seconds, run));

        private void Update()
        {
            if (Paused || Sim == null || Time.timeScale == 0) return;
            float dt = Mathf.Min(0.25f, Time.deltaTime); _clock += dt; for (int i = 0; i < _later.Count; i++) if (_later[i].At <= _clock) { var run = _later[i].Run; _later.RemoveAt(i--); run(); }
            if (Over) { Input.Fire = Input.Aim = Input.Jump = Input.Interact = false; Input.Forward = Input.Right = 0; } else Driver?.Drive(this, Input, dt);
            _acc = Mathf.Min(_acc + dt, SimulationRules.FixedDt * MaxSteps); var p = Sim.Player;
            while (_acc >= SimulationRules.FixedDt)
            {
                _acc -= SimulationRules.FixedDt; _eye0 = _eye1; _kick0 = new Vector2(p.KickPitch, p.KickYaw); _aim0 = p.Aim; _guard0 = p.Guard;
                using (InSim.Auto()) _daze.Through(Input, Step); _eye1 = Map.P(p.Eye);
                // Trocar de arma zera a mira de uma vez: a arma nova não pode aparecer mirando.
                if (p.Aim == 0) { _aimCut |= _aim0 > 0.01f; _aim0 = 0; }
                var list = Sim.Drain(); using (InActors.Auto()) { foreach (var ev in list) if (ev is BombRound) Actors.NewRound(); Actors.Sync(); } using (InEvents.Auto()) for (int i = 0; i < list.Count; i++) { Map.Turn(list[i]); On(list[i]); }
                if (Sim.Status != SimStatus.Running && !Over) { Over = true; Input.FireTap = Input.AimTap = false; bool won = Sim.Match != null ? Sim.Match.Board.Winner == 0 : Sim.Bomb?.Rules.Winner == 0; _endIn = Sim.Match != null ? 2.4f : won ? 1.6f : 2; }
            }
            using (InDraw.Auto()) Draw(dt); if (!Over) return; _endIn -= dt; if (_endIn <= 0) { Paused = true; Finished?.Invoke(); }
        }

        private void Step() => Sim.Step(Input);

        // ---------------------------------------------------------------- quadro

        private void Draw(float dt)
        {
            var p = Sim.Player; var cam = S.Camera; var set = S.Settings(); bool reduce = set.ReduceEffects; float k = _acc / SimulationRules.FixedDt, sway = reduce ? 0.4f : 1; var at = Vector3.Lerp(_eye0, _eye1, k);
            _kickP = GunMotionRules.Damp(_kickP, _kick0.x + (p.KickPitch - _kick0.x) * k, KickRise, dt); _kickY = GunMotionRules.Damp(_kickY, _kick0.y + (p.KickYaw - _kick0.y) * k, KickRise, dt);
            if (!p.Alive || Free.HasValue) _motion.Clear(); else { var w = Walker.Still; if (!Over) w = new Walker { Vel = p.Vel, Yaw = p.Yaw, Grounded = p.Grounded, Sprinting = p.Sprinting, Aim = p.Aim, Hand = p.Hand.Phase, How = p.Hand.How, HandT = p.Hand.T }; _motion.Update(dt, in w, reduce); }
            _daze.Update(dt, reduce); at += Map.P(_motion.X, _motion.Y, _motion.Z); float pitch = Input.Pitch + _kickP * sway + _daze.Pitch, yaw = Input.Yaw + _kickY * sway + _daze.Yaw, roll = _motion.Roll + _daze.Roll;
            bool down = Sim.IsTeams && !p.Alive; var ally = Sim.Bomb?.Watching; if (down && !_down) { Actors.Fall(p, Feed.MySquad, S.Outfit(Feed.MySquad)); Gun.StopReload(); } else if (!down && _down) Actors.Stand(); _down = down; Actors.ShowMe(ally != null || Free.HasValue);
            if (ally != null) at = Follow(ally, dt);
            else
            {
                _chased = -1; if (down) { float f = Mathf.Min(1, (Sim.Match != null ? Sim.Match.RespawnTime - Sim.Match.Wait : Sim.Bomb.DownFor) / 2 * 2.2f); at.y -= (p.EyeY - p.Pos.Y - 0.3f) * f * f; roll = f * 0.9f; }
            }
            var turn = Quaternion.Euler(Map.Pitch(pitch), Map.Yaw(yaw), roll * Mathf.Rad2Deg); if (ally == null) turn *= Quaternion.Euler(S.Fx.Shake);

            var def = p.Weapon.Def; float aim = _aim0 + (p.Aim - _aim0) * k, zoom = ally != null || down ? 1 : 1 + (def.AimZoom - 1) * (def.Scope ? (p.Aim > 0.8f ? 1 : 0) : aim * aim * (3 - 2 * aim)), fov = set.Fov * zoom;
            // O zoom anda junto com a arma; só o que muda de repente é amortecido.
            if (_aimCut && !def.Scope) _fovEase = cam.fieldOfView - fov; _aimCut = false; _fovEase = GunMotionRules.Damp(_fovEase, p.Sprinting && !reduce ? 3 : 0, 18, dt); fov += _fovEase; LookScale = 1 + (zoom - 1) * 0.85f;
            if (Free.HasValue) { var c = Free.Value; at = c.At; turn = Quaternion.Euler(c.Pitch, c.Yaw, 0); fov = c.Fov; }
            cam.transform.SetPositionAndRotation(at, turn); cam.fieldOfView = fov;

            _carry.Tick(dt, !down && !Free.HasValue && p.Alive, reduce); _fixtures.Tick(dt, _clock); Actors.Tick(dt, k, at); _loose.Tick(dt, k); _drops.Tick(dt); Stage.ShowPickups(Sim.PickupsTaken);
            Gun.Show(!Free.HasValue && !down && !_carry.On); if (!down && !Free.HasValue) Gun.Tick(dt, p, Input.Yaw, Input.Pitch, aim, _guard0 + (p.Guard - _guard0) * k, reduce);
            _visor.Tick(dt, p, !down && !Free.HasValue && !Over, reduce); _pliers.Tick(dt, Cutting(), !down && !Free.HasValue && !Over && p.Alive, reduce);

            _hurt = Mathf.Max(0, _hurt - dt * 1.7f); float ratio = down ? 1 : p.Health / p.Loadout.Stats.MaxHealth; S.Graphics.Grade(Mathf.Min(1, _hurt + (ratio < 0.3f ? 0.35f : 0)), Mathf.Max(0, 1 - ratio / 0.3f), _daze.Haze, _daze.Blur); S.Audio.SetCondition(ratio, _daze.Muffle); S.Audio.SetWeather(S.Weather.Rain, Sim.Climate.Sound(p.Pos, p.Pos), Weather.Wet, S.Weather.Snow);
            _flashT += dt; float blind = _flash > 0 ? GrenadesRules.Blindness(_flashT, _flash) : 0; if (_flash > 0 && _flashT > GrenadesRules.BlindSeconds(_flash)) _flash = 0; ScreenBlind.Set(blind, reduce); S.Ui.Root.style.opacity = 1 - blind * 0.92f;
            LensWater.Step(dt, S.Weather.Rain, S.Weather.Snow, Weather.Exposed(at), cam.transform.forward.y);
            using (InFeed.Auto()) Feed.Tick(dt, cam);
        }

        /// <summary>Segue um aliado por cima do ombro, com a direção livre e sem atravessar parede.</summary>
        private Vector3 Follow(Enemy ally, float dt)
        {
            var from = Map.P(new Vec3(ally.Pos.X, ally.Pos.Y + 1.62f, ally.Pos.Z)); if (_chased != ally.Id) { _chased = ally.Id; _chase = from; } else _chase = Vector3.Lerp(_chase, from, 1 - Mathf.Exp(-dt * 14));
            var w = Quaternion.Euler(Map.Pitch(Input.Pitch), Map.Yaw(Input.Yaw), 0) * new Vector3(0.5f, 0, -2.7f); float far = w.magnitude; w /= far; float free = Sim.Phys.Raycast(Map.Back(_chase), Map.Back(w), far + 0.25f, G.Sight, out var hit) ? Mathf.Max(0, hit.Dist - 0.25f) : far; return _chase + w * free;
        }

        // ---------------------------------------------------------------- eventos

        private void On(SimEvent ev)
        {
            var p = Sim.Player; var fx = S.Fx; var cam = S.Camera.transform; S.Audio.On(ev);
            switch (ev)
            {
                case PlayerShot e:
                {
                    var def = p.Weapon.Def; Gun.Fire(def.Recoil); var from = Gun.Muzzle; fx.Muzzle(from, cam.forward, e.Weapon, def.Flash); for (int i = 0; i < e.Ends.Length && i < 3; i++) if (def.Pellets > 1 || UnityEngine.Random.value < 0.5f) fx.Tracer(from, Map.E(e.Ends[i]));
                    for (int i = 0; i < e.Ends.Length; i++) { var end = Map.E(e.Ends[i]); _fixtures.Pierce(end, Map.E(e.Dirs[i]), (end - cam.position).magnitude, true); }
                    // Alavanca e bomba só soltam o cartucho quando abrem.
                    if (def.Id == WeaponId.Lever || def.Id == WeaponId.Pump) Later(0.16f, () => { if (Sim.Player.Weapon.Def == def) fx.Shell(Gun.Window, cam.right, def.Id); }); else fx.Shell(Gun.Window, cam.right, def.Id);
                    break;
                }
                case EnemyShot e:
                {
                    var from = Map.E(e.From); var path = Map.E(e.To) - from; _fixtures.Pierce(from + path, path.normalized, path.magnitude, false); if (Actors.Muzzle(e.Id, out var at) && (at - from).sqrMagnitude < 4) from = at; var to = Map.E(e.To); var gun = e.Id < Sim.Enemies.Count ? Sim.Enemies[e.Id].Gun : WeaponId.Carbine; var dir = (to - from).normalized;
                    fx.Muzzle(from, dir, gun, e.Id < Sim.Enemies.Count ? Sim.Enemies[e.Id].Def.Flash : 1); fx.Tracer(from, to); fx.Shell(from - dir * 0.4f, Vector3.Cross(Vector3.up, dir), gun); break;
                }
                case Impact e: Hit(e, cam.position); break;
                case SwingStart e: _swing = e.SwingSide; Gun.Swing(e.Kind, e.SwingSide, e.Seconds, e.Windup); break;
                case Inspect _: Gun.Inspect(); break;
                case ReloadStart e: Gun.Reload(e.Seconds); break;
                case ReloadEnd e: Gun.StopReload(); if (p.Weapon.Def.PerShell && !e.Cut) Gun.Rack(); break;
                case WeaponSwitch e: Gun.SetWeapon(e.Weapon); break;
                case GrenadeDraw e: Gun.HoldGrenade(e.Id); break;
                case GrenadeBurst e: { var at = Map.E(e.P); if (e.Id == GrenadeId.Smoke) fx.SmokePop(at); else if (e.Id == GrenadeId.Flash) fx.Flash(at); else fx.Explosion(at, Map.E(e.N)); break; }
                case Shocked e: _daze.Hit(e.Strength, Map.Back(Map.E(e.From)), p.Pos, p.Yaw); Gun.Jolt(); break;
                case Flashed e: if (e.Strength > 0.04f && GrenadesRules.BlindSeconds(_flash) - _flashT <= GrenadesRules.BlindSeconds(e.Strength)) { _flash = e.Strength; _flashT = 0; ScreenBlind.Flash(); } break;
                case EnemyHit e: fx.Body(Map.E(e.P), Map.E(e.Dir), e.Dealt, e.Head, e.Killed, e.Armored); if (e.By == Teams.PlayerId && e.Blade) Gun.Jolt(); break;
                case EnemyDeath e: { var at = Map.E(e.P); Later(1.1f, () => fx.Pool(at)); break; }
                case PlayerHit e: _hurt = Mathf.Min(1, _hurt + 0.25f + e.Amount / 60); break;
                case ShieldStruck e: Gun.ShieldHit(e.U, e.V, e.Raised); fx.Tracer(Map.E(e.P), Map.E(e.To)); fx.Spark(Map.E(e.P)); break;
                case PlayerSpawn _:
                    // Teletransporte: sem isto a câmera atravessaria o mapa num quadro.
                    Input.Yaw = p.Yaw; Input.Pitch = 0; _eye0 = _eye1 = Map.P(p.Eye); _kickP = _kickY = _guard0 = _fovEase = _hurt = _flash = 0; _aimCut = false; _daze.Clear(); _motion.Clear(); Gun.SetWeapon(p.Weapon.Def.Id); break;
                case Footstep e: if (e.Player) _motion.Step(); fx.Step(Map.E(e.P), e.Surface, e.Loud); break;
                case SnowPrint e: fx.Print(Map.E(e.P), Map.E(e.Dir), e.Left); break;
                case Land e: Gun.Landed(e.Speed); _motion.Land(e.Speed, p.Aim); break;
                case BombPicked e: if (e.By == BombPlayRules.Human) S.Audio.On(new Pickup { Index = -1 }); break;
                case BombExploded e: fx.Bomb(Map.E(e.At)); break;
                case SkyChange e: if (GameHost.Climate == null) S.Weather.Set((WeatherKind)e.To, e.Seconds); break;
                case Thunder e: S.Weather.Strike(e.Angle, e.Power); break;
            }
            if (ev is PropBreak || ev is PropCrack || ev is PropGone) _carry.Free();
            _fixtures.On(ev); _loose.On(ev); Actors.On(ev, Map.P(p.Pos)); Feed.On(ev); Happened?.Invoke(ev);
        }

        private int _swing;
        private void Hit(Impact e, Vector3 eye)
        {
            Vector3 at = Map.E(e.P), n = Map.E(e.N); Transform host = null; bool mark;
            if (e.Prop >= 0) mark = (host = _fixtures.Host(e.Prop)) != null;
            else if (mark = Physics.Raycast(at + n * 0.06f, -n, out var hit, 0.16f, Stage.Solid)) { if (hit.collider.GetComponentInParent<FixtureView>() != null) mark = (host = _fixtures.Host(hit.collider, at)) != null; }
            if (e.Blade && e.ByPlayer) Gun.Jolt();
            S.Fx.Impact(at, n, e.Surface, e.ByPlayer ? (at - eye).normalized : default, e.Blade, mark && !e.Blunt, host, e.ByPlayer ? _swing : 0);
        }
    }
}
