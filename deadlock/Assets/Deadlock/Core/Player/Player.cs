using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class Loadout
    {
        /// <summary>None é sem arma principal.</summary>
        public WeaponId Primary;
        public WeaponId Sidearm = WeaponId.Pistol, Melee = WeaponId.Knife;
        /// <summary>Nulo é nenhuma.</summary>
        public GrenadeCounts Grenades;
        public GearId Vest;
        public bool Shield;
        /// <summary>Leva o visor noturno.</summary>
        public bool Nvg;
        public PlayerStats Stats = StatsRules.ComputeStats();
        /// <summary>Acessórios escolhidos para cada arma; nulo é nenhum. Valem também para a arma comprada no meio da partida.</summary>
        public IReadOnlyDictionary<WeaponId, AttachmentId[]> Kits;
        public Loadout Clone() => (Loadout)MemberwiseClone();
    }

    /// <summary>Armas e colete de alguém.</summary>
    public readonly struct Arms
    {
        public readonly WeaponId Primary, Sidearm, Melee; public readonly GearId Vest;
        public Arms(WeaponId primary, WeaponId sidearm, WeaponId melee, GearId vest) { Primary = primary; Sidearm = sidearm; Melee = melee; Vest = vest; }
    }

    public static class PlayerRules
    {
        public const float Radius = 0.34f, Stand = 1.78f, Crouch = 1.22f, EyeDrop = 0.14f;
        /// <summary>Do topo do corpo até o queixo.</summary>
        public const float Head = 0.26f;
        public const float Walk = 4.4f, Sprint = 6.5f, Crouched = 2.2f;
        public const float SwitchTime = 0.42f;
        /// <summary>Posição da granada na roda, depois das armas.</summary>
        public const int Belt = 3;
        /// <summary>A folha de porta entra pela barreira própria, que some com a porta aberta.</summary>
        private const int Solid = (G.Solid & ~G.Door) | PhysicsRules.DoorBody;
        /// <summary>Só adversário barra o caminho; aliado se atravessa.</summary>
        public static int MoveMask(int team) => team == Teams.Player ? Solid | G.Enemy | G.Rival : Solid | G.Ally | G.Player;
    }

    /// <summary>Dano de queda pela velocidade ao tocar o chão: nada até uns 2,5 m, mortal perto de 15 m.</summary>
    public static class FallRules
    {
        public const float Safe = 9, Deadly = 22;
        public static float Damage(float speed) => speed <= Safe ? 0 : 100 * (speed - Safe) / (Deadly - Safe);
    }

    public sealed partial class Player : IVitals
    {
        private const float Gravity = 16, JumpSpeed = 5.4f;
        /// <summary>Segundos em que o pulo pedido antes de tocar o chão ainda vale.</summary>
        private const float JumpAsk = 0.12f;
        /// <summary>Segundos para ainda pular depois de sair andando de uma borda; a folga garante seis passos inteiros.</summary>
        private const float Ledge = 0.11f;
        /// <summary>Resposta da velocidade, por segundo: arrancar, virar ou inverter, parar e no ar.</summary>
        private const float Go = 16, TurnRate = 24, Stop = 19, Air = 2.2f;
        /// <summary>Freada mínima em m/s²: corta o fim da curva, que parecia patinar.</summary>
        private const float GripMin = 10;
        /// <summary>Rapidez com que o olho alcança os pés depois de um degrau: some em cerca de 0,15 s.</summary>
        private const float EyeCatch = 32;
        /// <summary>Teto do atraso do olho: a altura de um degrau.</summary>
        private const float EyeLagMax = 0.36f;
        /// <summary>Piso mais íngreme que isto (cosseno) não conta como rampa.</summary>
        private const float RampMin = 0.6f;
        private const float MaxShove = 9, Aiming = 0.62f, RegenDelay = 6, RegenTo = 0.4f, RegenRate = 9, QuickDraw = 0.16f;
        /// <summary>Pontos sob o corpo, ao longo do passo, onde a rampa é procurada.</summary>
        private static readonly float[] RampProbes = { 0, PlayerRules.Radius / 2, -PlayerRules.Radius / 2 };
        private static readonly Vec3 Down = new Vec3(0, -1, 0);

        /// <summary>Pés.</summary>
        public Vec3 Pos, Vel;
        public float Health { get; set; }
        public float Armor { get; set; }
        public float Yaw, Pitch;
        /// <summary>Deslocamento de mira causado pelo recuo, em radianos.</summary>
        public float KickPitch, KickYaw;
        public bool Grounded = true, Crouched, Sprinting;
        /// <summary>0–1: transição de mira.</summary>
        public float Aim;
        public float Height = PlayerRules.Stand;
        /// <summary>Quanto o olho ainda está acima (+) ou abaixo (-) do lugar depois de um degrau, e a velocidade disso.</summary>
        private float _eyeLag, _eyeLagVel;
        /// <summary>Já vinha andando no chão: o passo seguinte ao pouso ainda assenta os pés e não é degrau.</summary>
        private bool _walked;
        /// <summary>Escudo: 0 abaixado, 1 levantado.</summary>
        public float Guard;
        public readonly bool Shield;
        private GearDef _vest;
        /// <summary>Principal, secundária e faca.</summary>
        public readonly WeaponState[] Slots;
        public MeleeState Melee { get; private set; }
        public readonly GrenadeBelt Belt;
        public readonly GrenadeHand Hand = new GrenadeHand();
        /// <summary>Granada na mão; Active guarda a arma que volta depois.</summary>
        public bool Holding;
        /// <summary>Objeto nas mãos; com ele, as armas ficam guardadas.</summary>
        public CarryDef Load { get; internal set; }
        public int Active;
        /// <summary>Espaço usado antes do atual (tecla Q).</summary>
        private int _previous;
        public float Switching;
        /// <summary>Visor noturno: 0 na testa, 1 nos olhos; VisorOn é para onde vai.</summary>
        public float Visor;
        public bool VisorOn;
        public int Shots, Hits;
        private float _sinceHit = 99, _stepDist;
        private Tread _tread;
        public BodyId Body { get; }
        private bool _jumpHeld;
        /// <summary>Tempo que resta ao pulo pedido e à margem da borda.</summary>
        private float _jumpAsk, _ledge;
        /// <summary>Pulando um obstáculo: de onde, para onde, por que altura e quanto já andou, de 0 a 1.</summary>
        private Vec3 _climbFrom, _climbTo;
        private float _climbTop, _climbK, _climbTime;
        public bool Climbing { get; private set; }
        /// <summary>Pulou cedo demais: ainda se agarra ao obstáculo por este tempo, medido do chão de onde saiu.</summary>
        private const float Grab = 0.45f;
        private float _grab, _grabY;
        /// <summary>Velocidade com que tocou o chão neste passo; 0 se não caiu.</summary>
        public float Landing { get; private set; }
        private Vec3 _safe;
        private readonly float _minY;
        private readonly IPhysicsWorld _phys;
        private readonly int _team;
        public Loadout Loadout;
        /// <summary>Nulo é tempo seco.</summary>
        public Climate Climate;
        /// <summary>Piso sob os pés.</summary>
        private SurfaceKind _ground;

        public Player(IPhysicsWorld phys, LevelDef level, Loadout loadout, int team = Teams.Player, int id = Teams.PlayerId)
        {
            _phys = phys; _team = team; Loadout = loadout;
            Pos = new Vec3(level.StartP.X, level.StartP.Y + 0.02f, level.StartP.Z);
            _safe = Pos;
            Yaw = level.StartYaw;
            _minY = level.BoundsMin.Y - 4;
            Health = loadout.Stats.MaxHealth;
            _vest = Gears.Get(loadout.Vest);
            Shield = loadout.Shield;
            Armor = loadout.Stats.StartArmor + (_vest?.Armor ?? 0);
            // O escudo ocupa a mão que seguraria a arma grande.
            Slots = new[] { loadout.Primary != WeaponId.None && !Shield ? Arm(loadout.Primary) : null, Arm(loadout.Sidearm == WeaponId.None ? WeaponId.Pistol : loadout.Sidearm), Arm(loadout.Melee == WeaponId.None ? WeaponId.Knife : loadout.Melee) };
            Melee = new MeleeState(Slots[2].Def.Melee ?? Weapons.Get(WeaponId.Knife).Melee);
            Belt = new GrenadeBelt(loadout.Grenades);
            Active = Slots[0] != null ? 0 : 1;
            _previous = Slots[0] != null ? 1 : 2;
            Body = phys.CreateCharacter(id, HitKind.Player, PlayerRules.Stand, PlayerRules.Stand, PlayerRules.Radius, team == Teams.Player ? G.Player : G.Rival);
            Place(PlayerRules.Stand);
        }
        private WeaponState Arm(WeaponId id) => new WeaponState(AttachmentRules.Fit(Weapons.Get(id), Loadout.Kits != null && Loadout.Kits.TryGetValue(id, out var kit) ? kit : null), Loadout.Stats);
        private void Place(float height) => _phys.SetCharacter(Body, Pos, height, height);

        public WeaponState Weapon => Slots[Active];
        /// <summary>Mãos no visor: não atira, não mira e não recarrega.</summary>
        public bool VisorBusy => Visor != (VisorOn ? 1 : 0);
        public bool Alive => Health > 0;
        public float EyeY => Pos.Y + Height - PlayerRules.EyeDrop + _eyeLag;
        public Vec3 Eye => new Vec3(Pos.X, EyeY, Pos.Z);
        /// <summary>Proteção com o colete novo.</summary>
        public float FullArmor => Loadout.Stats.StartArmor + (_vest?.Armor ?? 0);
        public float MaxArmor => MathF.Max(100, FullArmor);
        /// <summary>Escudo na frente do corpo; a arma não atira.</summary>
        public bool Guarding => Guard >= ShieldRules.GuardUp;
        /// <summary>Dispersão atual em graus, com movimento, pulo e mira considerados.</summary>
        public float Spread
        {
            get
            {
                var w = Weapon;
                float speed = Mathx.Hypot(Vel.X, Vel.Z), s = w.Spread * (w.Def.HipSpread + (w.Def.AimSpread - w.Def.HipSpread) * Aim);
                s += speed * 0.22f * (1 - 0.75f * Aim);
                if (!Grounded) s += 2.5f;
                if (Crouched) s *= 0.72f;
                return s;
            }
        }

        public void Update(float dt, PlayerInput input, Action<SimEvent> emit)
        {
            Yaw = input.Yaw;
            Pitch = input.Pitch;
            Landing = 0;
            Move(dt, input, emit);
            Handle(dt, input, emit);
            float decay = MathF.Exp(-9 * dt);
            KickPitch *= decay;
            KickYaw *= decay;
            _sinceHit += dt;
            float cap = Loadout.Stats.MaxHealth * RegenTo;
            if (_sinceHit > RegenDelay && Health < cap) Health = MathF.Min(cap, Health + RegenRate * dt);
        }

        private void Move(float dt, PlayerInput input, Action<SimEvent> emit)
        {
            if (Climbing) { Climb(dt); return; }
            // Agachar: só levanta se houver espaço.
            bool blocked = !input.Crouch && Crouched && !_phys.CapsuleFree(new Vec3(Pos.X, Pos.Y + PlayerRules.Stand / 2 + 0.06f, Pos.Z), PlayerRules.Stand / 2 - PlayerRules.Radius - 0.1f, PlayerRules.Radius - 0.02f, G.Solid);
            Crouched = blocked || input.Crouch;
            float bodyH = Crouched ? PlayerRules.Crouch : PlayerRules.Stand;
            Height += (bodyH - Height) * MathF.Min(1, dt * 12);

            float len = Mathx.Hypot(input.Right, input.Forward), r = len > 1 ? input.Right / len : input.Right, f = len > 1 ? input.Forward / len : input.Forward;
            // Golpe de faca não corta a corrida: senão quem foge nunca é alcançado.
            bool firing = input.Fire && (Holding || Weapon.Def.Melee == null);
            Sprinting = input.Sprint && f > 0.3f && !Crouched && Aim < 0.3f && Guard == 0 && Weapon.Reloading <= 0 && !firing && !(Load?.Heavy ?? false);
            float speed = Crouched ? PlayerRules.Crouched : Sprinting ? PlayerRules.Sprint : PlayerRules.Walk;
            speed *= Loadout.Stats.SpeedMul * (Load != null ? Load.Pace : Holding ? 1 : Weapon.Def.Mobility) * (1 + (Aiming - 1) * Aim) * (_vest?.Mobility ?? 1);
            if (Shield) speed *= Gears.Get(GearId.Shield).Mobility * (1 + (ShieldRules.GuardSpeed - 1) * Guard);
            if (Grounded) _ground = PhysicsRules.Under(_phys, Pos);
            speed *= Climate.Pace(_ground);
            float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), wx = (c * r - s * f) * speed, wz = (-s * r - c * f) * speed, accel = Grip(wx, wz, dt * (Climate?.Grip(Pos, _ground) ?? 1));
            Vel.X += (wx - Vel.X) * accel;
            Vel.Z += (wz - Vel.Z) * accel;

            // Agachado o pedido se perde, para o pulo não sair sozinho ao levantar.
            _jumpAsk = Crouched ? 0 : input.Jump && !_jumpHeld ? JumpAsk : _jumpAsk - dt;
            _ledge = Grounded ? Ledge : _ledge - dt;
            _grab = Grounded ? 0 : _grab - dt;
            if ((_jumpAsk > 0 && Grounded || _grab > 0) && f > 0.3f && Climbs(wx, wz, Grounded ? Pos.Y : _grabY, emit)) { _jumpHeld = input.Jump; return; }
            if (_jumpAsk > 0 && _ledge > 0)
            {
                Vel.Y = JumpSpeed; _grab = Grab; _grabY = Pos.Y;
                Grounded = false;
                _jumpAsk = _ledge = 0;
                emit(new Jump());
            }
            _jumpHeld = input.Jump;
            Vel.Y -= Gravity * dt;
            if (Grounded && Vel.Y < 0) Vel.Y = MathF.Max(Vel.Y, -2);

            // O corpo é posicionado pelos pés; a altura do colisor muda ao agachar.
            Vec3 m = _phys.MoveCapsule(Body, new Vec3(Pos.X, Pos.Y + bodyH / 2, Pos.Z), bodyH / 2 - PlayerRules.Radius, PlayerRules.Radius, Vel * dt, PlayerRules.MoveMask(_team), PhysicsRules.StepHeight, PhysicsRules.SnapDown, out bool ground);
            bool wasGrounded = Grounded;
            float fall = Vel.Y;
            Grounded = ground && Vel.Y <= 0.01f;
            Pos += m;
            EaseEye(dt, m, wasGrounded && Grounded);
            if (dt > 0)
            {
                // Velocidade real após colisões, para não acumular contra paredes.
                float ax = m.X / dt, az = m.Z / dt;
                if (MathF.Abs(ax) < MathF.Abs(Vel.X)) Vel.X = ax;
                if (MathF.Abs(az) < MathF.Abs(Vel.Z)) Vel.Z = az;
                if (Vel.Y > 0 && m.Y / dt < Vel.Y * 0.5f) Vel.Y = 0;
            }
            if (Grounded)
            {
                if (!wasGrounded && fall < -4) { Landing = -fall; emit(new Land { Speed = -fall }); }
                Vel.Y = 0;
                _safe = Pos;
            }
            else if (Pos.Y < _minY)
            {
                Pos = _safe;
                Vel = Vec3.Zero;
                _jumpAsk = _ledge = _eyeLag = _eyeLagVel = 0;
            }
            Place(bodyH);

            float sp = Mathx.Hypot(Vel.X, Vel.Z);
            if (Grounded && sp > 1)
            {
                _stepDist += sp * dt;
                _tread.Walk(_phys, Pos, Vel.X / sp, Vel.Z / sp, sp * dt, sp, emit);
                if (_stepDist > (Sprinting ? 2.5f : 1.9f))
                {
                    _stepDist = 0;
                    emit(new Footstep { Player = true, P = Pos, Surface = _ground, Loud = Crouched ? 0.25f : Sprinting ? 1 : 0.6f });
                }
            }
        }

        /// <summary>Com algo baixo à frente, o pulo vira subida.</summary>
        private bool Climbs(float wx, float wz, float feet, Action<SimEvent> emit)
        {
            float l = Mathx.Hypot(wx, wz);
            if (l < 0.1f || !VaultRules.Find(_phys, new Vec3(Pos.X, feet, Pos.Z), wx / l, wz / l, PlayerRules.MoveMask(_team), out _climbTo, out _climbTop) || _climbTop < Pos.Y) return false;
            _climbFrom = Pos; _climbK = 0; _climbTime = VaultRules.Seconds(_climbTop - Pos.Y); Climbing = true;
            _jumpAsk = _ledge = _grab = 0; Sprinting = false;
            emit(new Vault { Id = Teams.PlayerId, P = Pos, Seconds = _climbTime });
            return true;
        }

        /// <summary>O corpo vai pelo caminho já conferido, encolhido e com a arma baixa; sai andando.</summary>
        private void Climb(float dt)
        {
            Crouched = true; Height += (PlayerRules.Crouch - Height) * MathF.Min(1, dt * 12);
            Switching = MathF.Max(Switching, 0.25f);
            _climbK = MathF.Min(1, _climbK + dt / _climbTime);
            Vec3 next = VaultRules.At(_climbFrom, _climbTo, _climbTop, _climbK), m = next - Pos;
            Pos = next; Grounded = false; EaseEye(dt, m, false);
            if (_climbK >= 1)
            {
                float dx = _climbTo.X - _climbFrom.X, dz = _climbTo.Z - _climbFrom.Z, l = Mathx.Hypot(dx, dz);
                Climbing = false; Vel = l > 0 ? new Vec3(dx / l * PlayerRules.Walk, 0, dz / l * PlayerRules.Walk) : Vec3.Zero;
            }
            else Vel = Vec3.Zero;
            Place(PlayerRules.Crouch);
        }

        /// <summary>Fração do caminho até a velocidade desejada neste passo: quanto mais o rumo muda, mais firme.</summary>
        private float Grip(float wx, float wz, float dt)
        {
            if (!Grounded) return 1 - MathF.Exp(-Air * dt);
            float v = Mathx.Hypot(Vel.X, Vel.Z), w = Mathx.Hypot(wx, wz);
            if (v < 1e-3f) return 1 - MathF.Exp(-Go * dt);
            if (w < 1e-3f) return MathF.Min(1, MathF.Max(1 - MathF.Exp(-Stop * dt), GripMin * dt / v));
            float turn = (1 - (Vel.X * wx + Vel.Z * wz) / (v * w)) / 2;
            return 1 - MathF.Exp(-(Go + (TurnRate - Go) * turn) * dt);
        }

        /// <summary>O salto dos pés num degrau vira atraso do olho, que logo some. Fica aqui e não no desenho porque o tiro sai do olho.</summary>
        private void EaseEye(float dt, Vec3 m, bool walked)
        {
            bool settled = _walked;
            _walked = walked;
            RayHit h;
            if (walked && settled)
            {
                // Até onde a inclinação do piso explica é rampa e passa direto; o resto é degrau ou encaixe no chão.
                // Na ponta da rampa o corpo a toca antes ou depois do centro: vale o ponto que mais explica.
                float l = Mathx.Hypot(m.X, m.Z), step = m.Y;
                if (l > 1e-4f && MathF.Abs(m.Y) > 1e-3f) foreach (float o in RampProbes)
                {
                    if (!_phys.Raycast(new Vec3(Pos.X + m.X / l * o, Pos.Y + 0.4f, Pos.Z + m.Z / l * o), Down, 1, G.Solid, out h) || h.Normal.Y < RampMin) continue;
                    float ramp = -(h.Normal.X * m.X + h.Normal.Z * m.Z) / h.Normal.Y;
                    if (ramp * m.Y > 0) step = MathF.Sign(m.Y) * MathF.Min(MathF.Abs(step), MathF.Max(0, MathF.Abs(m.Y) - MathF.Abs(ramp)));
                }
                _eyeLag = Mathx.Clamp(_eyeLag - step, -EyeLagMax, EyeLagMax);
            }
            // Mola sem oscilação: a câmera parte e chega sem tranco.
            float c = _eyeLagVel + EyeCatch * _eyeLag, k = MathF.Exp(-EyeCatch * dt);
            _eyeLag = (_eyeLag + c * dt) * k;
            _eyeLagVel = (_eyeLagVel - EyeCatch * c * dt) * k;
            // Ao descer o olho fica acima do lugar: não pode entrar no teto.
            if (_eyeLag > 0 && _phys.Raycast(new Vec3(Pos.X, Pos.Y + Height - PlayerRules.EyeDrop, Pos.Z), Vec3.Up, _eyeLag + PlayerRules.EyeDrop, G.Solid, out h)) _eyeLag = MathF.Min(_eyeLag, MathF.Max(0, h.Dist - PlayerRules.EyeDrop));
        }

        private void Handle(float dt, PlayerInput input, Action<SimEvent> emit)
        {
            var w = Weapon;
            var tick = w.Update(dt);
            if (tick == ReloadTick.End) emit(new ReloadEnd());
            else if (tick == ReloadTick.Next) emit(new ReloadStart { Seconds = w.ReloadTime, Next = true });
            Nvg(dt, input, emit);
            bool free = input.Aim && !VisorBusy && !Holding && Load == null && Switching <= 0 && w.Reloading <= 0, canAim = free && !Shield && w.Def.Melee == null && !w.Butting;
            if (Shield) Cover(dt, free, emit);
            Aim += ((canAim ? 1 : 0) - Aim) * MathF.Min(1, dt * (w.Def.Scope ? 9 : 14) / w.Def.AimTime);
            if (Aim < 0.001f) Aim = 0;
            if (Switching > 0) Switching = MathF.Max(0, Switching - dt);
            int want = Wanted(input.Slot);
            if (want == PlayerRules.Belt) Raise(input.Slot == SlotPick.Grenade, emit);
            else if ((want != Active || Holding) && Slots[want] != null && Hand.Phase != HandPhase.Throw) Wield(want, emit);
            if (input.Quick && !Belt.Empty)
            {
                if (!Holding) { Raise(false, emit); Switching = QuickDraw; }
                Hand.Hurry();
            }
            if (!Holding && Load == null && !VisorBusy && (input.Reload || (w.Ammo == 0 && w.Cooldown <= 0 && !input.Fire && Guard == 0))) StartReload(emit);
            if (input.Inspect && !Holding && Load == null && Weapon.Def.Melee != null && Switching <= 0 && !Melee.Busy) emit(new Inspect());
            input.Slot = SlotPick.None;
            input.Reload = input.Inspect = input.Quick = false;
        }

        /// <summary>Baixa ou levanta o visor; no meio do caminho a tecla desfaz.</summary>
        private void Nvg(float dt, PlayerInput input, Action<SimEvent> emit)
        {
            if (input.Visor && Loadout.Nvg && !Climbing && !Weapon.Butting && !Melee.Busy && (!Holding || Hand.Phase == HandPhase.Idle))
            {
                VisorOn = !VisorOn;
                if (Weapon.Reloading > 0) { Weapon.CancelReload(); emit(new ReloadEnd { Cut = true }); }
                emit(new VisorMove { On = VisorOn });
            }
            input.Visor = false;
            if (!VisorBusy) return;
            Visor = VisorOn ? MathF.Min(1, Visor + dt / GearRules.VisorDon) : MathF.Max(0, Visor - dt / GearRules.VisorDoff);
            // A folga cobre o resto da divisão em passos fixos.
            if (MathF.Abs(Visor - (VisorOn ? 1 : 0)) < 1e-3f) Visor = VisorOn ? 1 : 0;
            if (!VisorBusy) emit(new VisorMove { On = VisorOn, Done = true });
        }
        private void DropVisor() { Visor = 0; VisorOn = false; }

        /// <summary>Levanta ou abaixa o escudo.</summary>
        private void Cover(float dt, bool up, Action<SimEvent> emit)
        {
            float was = Guard;
            Guard = up ? MathF.Min(1, was + dt / ShieldRules.GuardTime) : MathF.Max(0, was - dt / ShieldRules.GuardTime);
            if (up ? was == 0 : was == 1) emit(new GuardChange { Up = up });
        }

        /// <summary>Empunha a arma do espaço, guardando a granada se houver.</summary>
        private void Wield(int slot, Action<SimEvent> emit)
        {
            Weapon?.Holster();
            Melee.Cancel();
            Hand.Cancel();
            Holding = false;
            if (slot != Active) { _previous = Active; Active = slot; }
            Switching = PlayerRules.SwitchTime;
            Aim = 0;
            emit(new WeaponSwitch { Weapon = Weapon.Def.Id });
        }

        /// <summary>Saca a granada escolhida; com ela já na mão, next passa ao próximo tipo.</summary>
        private void Raise(bool next, Action<SimEvent> emit)
        {
            if (Belt.Empty || Hand.Phase == HandPhase.Throw) return;
            if (Holding)
            {
                var was = Belt.Selected;
                if (next) Belt.Cycle();
                if (Belt.Selected == was) return;
            }
            else { Weapon.Holster(); Melee.Cancel(); Holding = true; Aim = 0; }
            Hand.Cancel();
            Switching = PlayerRules.SwitchTime * 0.7f;
            emit(new GrenadeDraw { Id = Belt.Selected });
        }

        /// <summary>Depois do arremesso, a arma de antes volta sozinha.</summary>
        public void Stow(Action<SimEvent> emit) { if (Holding) Wield(Active, emit); }

        /// <summary>A arma volta à mão que levava um objeto.</summary>
        internal void Draw(Action<SimEvent> emit) => Wield(Active, emit);

        /// <summary>Espaço pedido pela entrada; a roda pula os vazios e dá a volta.</summary>
        private int Wanted(SlotPick slot)
        {
            int at = Holding ? PlayerRules.Belt : Active;
            if (slot == SlotPick.None) return at;
            if (slot == SlotPick.Last) return Holding ? Active : _previous;
            if (slot <= SlotPick.Grenade) return (int)slot - 1;
            const int n = PlayerRules.Belt + 1;
            int d = slot == SlotPick.Next ? 1 : n - 1, i = at;
            do i = (i + d) % n; while (i == PlayerRules.Belt ? Belt.Empty : Slots[i] == null);
            return i;
        }

        private void StartReload(Action<SimEvent> emit)
        {
            if (Switching > 0 || Weapon.Butting) return;
            if (Weapon.StartReload()) emit(new ReloadStart { Seconds = Weapon.ReloadTime });
        }

        public void AddKick(float pitchDeg, float yawDeg)
        {
            float k = Mathx.Deg * Loadout.Stats.RecoilMul * (Crouched ? 0.8f : 1) * (Crouched && Mathx.Hypot(Vel.X, Vel.Z) < 0.3f ? Weapon.Def.Brace : 1);
            KickPitch = MathF.Min(0.22f, KickPitch + pitchDeg * k);
            KickYaw += yawDeg * k;
        }

        /// <summary>Sopro de explosão: tira do chão; no passo seguinte a colisão segura nas paredes.</summary>
        public void Shove(float x, float y, float z)
        {
            float k = Crouched ? 0.6f : 1;
            Vel.X += x * k; Vel.Z += z * k;
            float v = Mathx.Hypot(Vel.X, Vel.Z), m = v > 0 ? MathF.Min(1, MaxShove / v) : 1;
            Vel.X *= m; Vel.Z *= m;
            Vel.Y = MathF.Min(JumpSpeed, MathF.Max(0, Vel.Y) + y * k);
            Grounded = false;
            _ledge = 0;
        }

        /// <summary>Se o ponto atingido fica na altura da cabeça.</summary>
        public bool IsHead(Vec3 at) => at.Y > Pos.Y + (Crouched ? PlayerRules.Crouch : PlayerRules.Stand) - PlayerRules.Head;

        /// <summary>Devolve o dano antes da proteção. `bare` ignora o colete.</summary>
        public float Damage(float amount, bool head = false, bool bare = false)
        {
            _sinceHit = 0;
            if (bare) { Health = MathF.Max(0, Health - amount); return amount; }
            float total = head && !(_vest?.Helmet ?? false) ? amount * ShieldRules.HeadBonus : amount;
            DamageRules.ApplyDamage(this, total, _vest?.Absorb ?? DamageRules.ArmorAbsorb);
            return total;
        }

        /// <summary>Caído: o corpo sai do caminho das balas até renascer.</summary>
        public void Fall() { DropVisor(); Weapon.Holster(); Hand.Cancel(); _phys.SetCharacter(Body, new Vec3(Pos.X, _minY - 60, Pos.Z), PlayerRules.Stand, PlayerRules.Stand); }

        /// <summary>Troca o equipamento no meio da partida. Só muda o que for diferente, e a arma nova vem para a mão.</summary>
        public void Equip(Outfit o, Action<SimEvent> emit)
        {
            if (!Alive) GiveBack();
            bool armor = o.Vest != Loadout.Vest; int fresh = -1;
            var next = Loadout.Clone();
            next.Primary = o.Primary; next.Sidearm = o.Sidearm; next.Melee = o.Melee; next.Vest = o.Vest; next.Grenades = o.Grenades; next.Nvg = o.Nvg;
            if (!o.Nvg) DropVisor();
            Loadout = next;
            if (armor) { _vest = Gears.Get(o.Vest); Armor = Loadout.Stats.StartArmor + (_vest?.Armor ?? 0); }
            for (int i = 0; i < 2; i++)
            {
                var id = i == 0 ? o.Primary : o.Sidearm;
                if (id == (Slots[i]?.Def.Id ?? WeaponId.None)) continue;
                Slots[i] = id != WeaponId.None ? Arm(id) : null;
                _borrowed[i] = false; _own[i] = null;
                if (id != WeaponId.None && fresh < 0) fresh = i;
            }
            // A lâmina nova fica guardada, a não ser que a velha esteja na mão.
            if (o.Melee != Slots[2].Def.Id) { Slots[2] = Arm(o.Melee); Melee = new MeleeState(Slots[2].Def.Melee); if (Active == 2 && fresh < 0) fresh = 2; }
            Belt.Set(o.Grenades);
            bool lost = Slots[Active] == null;
            if (lost) Active = 1;
            if (Slots[_previous] == null) _previous = 2;
            if (fresh >= 0 || lost || (Holding && Belt.Empty)) Wield(fresh >= 0 ? fresh : Active, emit);
        }

        /// <summary>Troca armas e colete sem mexer nas granadas com que se renasce.</summary>
        public void Arm(Arms o, Action<SimEvent> emit)
        {
            var grenades = Loadout.Grenades;
            Equip(new Outfit { Primary = o.Primary, Sidearm = o.Sidearm, Melee = o.Melee, Vest = o.Vest, Nvg = Loadout.Nvg, Grenades = Belt.Count.Clone() }, emit);
            var next = Loadout.Clone(); next.Grenades = grenades; Loadout = next;
        }
        /// <summary>Arma e colete atuais, como Arm os recebe.</summary>
        public Arms Arms => new Arms(Slots[0]?.Def.Id ?? WeaponId.None, Slots[1].Def.Id, Slots[2].Def.Id, Loadout.Vest);

        /// <summary>Recebe um item comprado no meio da partida, pelo id da loja.</summary>
        public void Gain(string id, Action<SimEvent> emit)
        {
            var a = Arms;
            if (id == GearRules.Visor) { var next = Loadout.Clone(); next.Nvg = true; Loadout = next; }
            else if (Names.TryParse(id, out GrenadeId g)) { var n = Belt.Count.Clone(); n[g]++; Belt.Set(n); }
            else if (Names.TryParse(id, out GearId v) && GearRules.IsVest(v)) { Arm(new Arms(a.Primary, a.Sidearm, a.Melee, v), emit); Armor = FullArmor; }
            else if (Names.TryParse(id, out WeaponId w)) { var s = Weapons.Get(w).Slot; Arm(new Arms(s == WeaponSlot.Primary ? w : a.Primary, s == WeaponSlot.Sidearm ? w : a.Sidearm, s == WeaponSlot.Melee ? w : a.Melee, a.Vest), emit); }
        }

        /// <summary>Volta ao jogo em outro ponto, com o equipamento que tem.</summary>
        public void Respawn(Vec3 at, float yaw)
        {
            if (!Alive) GiveBack();
            Pos = new Vec3(at.X, at.Y + 0.02f, at.Z);
            _safe = Pos;
            Vel = Vec3.Zero;
            KickPitch = KickYaw = Pitch = Aim = Guard = Switching = _stepDist = _jumpAsk = _ledge = _grab = _eyeLag = _eyeLagVel = 0;
            Yaw = yaw;
            Health = Loadout.Stats.MaxHealth;
            Armor = FullArmor;
            _sinceHit = 99;
            Height = PlayerRules.Stand;
            DropVisor();
            Crouched = Sprinting = Holding = _walked = Climbing = false;
            Grounded = true;
            foreach (var w in Slots) if (w != null) { w.Holster(); w.Ammo = w.Capacity; w.Reserve = w.MaxReserve; w.Cooldown = w.Bloom = 0; }
            Melee.Cancel();
            Hand.Cancel();
            foreach (var d in Grenades.All) Belt.Add(d.Id, Math.Max(0, (Loadout.Grenades?[d.Id] ?? 0) - Belt.Count[d.Id]));
            Active = Slots[0] != null ? 0 : 1;
            _previous = Slots[0] != null ? 1 : 2;
            Place(PlayerRules.Stand);
        }
    }
}
