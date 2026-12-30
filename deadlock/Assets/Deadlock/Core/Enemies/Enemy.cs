using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>O que uma pessoa leva nas mãos além da arma, numa partida em rede; o padrão é só a arma.</summary>
    public struct Gear
    {
        /// <summary>Granada sacada, no lugar da arma.</summary>
        public GrenadeId Nade;
        /// <summary>Braço armado, com o pino fora; deixa de estar um pouco antes de soltar. Low: arremesso curto, por baixo.</summary>
        public bool Armed, Low;
        /// <summary>Já saiu da mão.</summary>
        public bool Thrown;
        public bool Shield;
        /// <summary>Escudo: 0 abaixado, 1 levantado.</summary>
        public float Guard;
    }

    /// <summary>Estado de um personagem vindo da rede. Aware é quanto ele percebeu deste jogador.</summary>
    public struct EnemyMirror
    {
        public Vec3 Pos; public float Yaw, Pitch, Vx, Vz; public AIState State; public bool Crouched; public float Reel; public bool Seen; public float Aware; public WeaponId Held; public Gear Gear;
    }

    public sealed partial class Enemy : IVitals, ISafeTarget
    {
        private const float ThinkNear = 0.12f, ThinkFar = 0.35f;
        /// <summary>Distância em que percebe alguém fora do campo de visão: de pé e agachado.</summary>
        /// <summary>Piso do último passo.</summary>
        private SurfaceKind _ground;
        private const float Sense = 2.2f, SenseCrouched = 0.9f;
        private const float MaxKnock = 8f;
        /// <summary>Granada: segundos até sair da mão, até a mão voltar à arma e entre duas ideias de arremesso.</summary>
        private const float Windup = 0.5f, Follow = 0.85f, NadeEvery = 0.5f;
        /// <summary>Aliado mais perto que isto de onde a explosiva vai cair cancela o arremesso.</summary>
        private const float DangerClose = 8.5f;
        /// <summary>Aliados até esta distância lutam como um grupo.</summary>
        private const float SquadRange = 30f;
        /// <summary>Até onde vale correr para se abrigar no meio da briga.</summary>
        private const float Dash = 5f;
        /// <summary>Quem espia do posto: a cada quantos segundos levanta, e por quantos fica olhando.</summary>
        private const float PeekEvery = 4.5f, Peek = 2.8f;
        /// <summary>Tiroteio de aliado a esta distância tira os escondidos do lugar.</summary>
        private const float Rally = 30f;
        /// <summary>Quem dá a volta só para por adversário mais perto que isto.</summary>
        private const float Ambush = 14f;
        /// <summary>Quantos do time vão ver o mesmo barulho ou aviso; os outros seguem o próprio caminho, a não ser que seja ali do lado.</summary>
        private const int Responders = 2;
        private const float AtHand = 9f;
        /// <summary>A esta distância de onde o adversário sumiu, para de correr e chega andando.</summary>
        private const float Creep = 12f;
        /// <summary>Metros a mais por nó no caminho de um aliado: aceita uma volta de até umas duas vezes a distância.</summary>
        private const float LaneToll = 0.6f;
        /// <summary>Quanto o corpo baixa agachado.</summary>
        private const float Duck = 0.45f;
        private static readonly Vec3 Down = new Vec3(0, -1, 0);

        /// <summary>O que se sabe de um adversário.</summary>
        private sealed class Contact
        {
            public ITargetView Who;
            /// <summary>0–1: quanto falta para identificar.</summary>
            public float Awareness;
            public float LostFor = 99;
            public bool Seen;
            /// <summary>Última posição conhecida.</summary>
            public Vec3 At;
        }

        /// <summary>O jogador deste aparelho, do ponto de vista de uma cópia de rede.</summary>
        private sealed class Viewer : ITargetView
        {
            public static readonly Viewer One = new Viewer();
            public int Id => Teams.PlayerId; public int Team => Teams.Player; public Vec3 Pos => Vec3.Zero; public float EyeY => 0; public Vec3 Vel => Vec3.Zero;
            public bool Crouched => false; public bool Alive => true; public bool Safe => false;
        }

        public int Id { get; }
        public EnemySpawn Spawn { get; }
        public EnemyDef Def { get; private set; }
        public int Team { get; }
        private Vec3 _pos, _vel;
        /// <summary>Pés. Quem move por fora chama Sync depois.</summary>
        public Vec3 Pos { get => _pos; set => _pos = value; }
        public Vec3 Vel => _vel;
        public Vec3 Home;
        public float Yaw;
        /// <summary>Elevação da mira.</summary>
        public float AimPitch;
        public float Speed;
        public float Health { get; set; }
        public float Armor { get; set; }
        public AIState State { get; private set; } = AIState.Patrol;
        public bool Crouched { get; set; }
        /// <summary>Segundos restantes do clarão do último tiro.</summary>
        public float Firing;
        /// <summary>Arma na mão; só muda em pessoas numa partida em rede.</summary>
        public WeaponId Held;
        public Gear Gear;
        public bool Safe { get; set; }
        public Orders Orders;
        /// <summary>Segundos restantes atordoado pelo clarão e fugindo de uma granada.</summary>
        public float Stunned, Fleeing;
        /// <summary>0–1: desequilíbrio depois de uma explosão.</summary>
        public float Reel;
        public BodyId Body { get; }
        /// <summary>Como luta; nula nas dificuldades baixas.</summary>
        public Doctrine Doctrine;
        /// <summary>Granadas que leva.</summary>
        public readonly GrenadeCounts Nades;
        /// <summary>Parado e sem pensar: para testes e cenas montadas.</summary>
        public bool Frozen;

        private readonly LevelDef _level;
        private readonly bool _hunter;
        private float _knockX, _knockZ;
        /// <summary>Adversário da vez e tudo o que se sabe dos outros, na ordem em que apareceram.</summary>
        private Contact _focus = new Contact();
        private readonly List<Contact> _contacts = new List<Contact>();
        private float _coverIn, _roamLeft, _sinceHit = 99, _reactIn, _stateTime, _thinkIn;
        private readonly List<Vec3> _path = new List<Vec3>();
        private int _pathI;
        /// <summary>Pulando um obstáculo: de onde, para onde, por que altura e quanto já andou, de 0 a 1.</summary>
        private Vec3 _hopFrom, _hopTo;
        private float _hopTop, _hopK, _hopTime;
        private int _hopSeen = -1;
        public bool Climbing { get; private set; }
        private float _repath, _wait, _nextShot, _warmup = 1, _strafeIn, _stuck, _stepDist;
        private Tread _tread;
        private int _patrolI, _burstLeft, _searchLeft;
        /// <summary>Rumo atual da passada; vira aos poucos.</summary>
        private float _dirX, _dirZ = -1;
        /// <summary>Velocidade do giro, em rad/s.</summary>
        private float _turn;
        private float _lastX, _lastZ;
        /// <summary>Arremesso em andamento e há quanto tempo.</summary>
        private Lob? _lobbing;
        /// <summary>Com um objeto nas mãos, prestes a jogá-lo.</summary>
        public bool Hauling { get; internal set; }
        private float _haulIn = 3;
        private float _lobTime, _nadeIn;
        /// <summary>Coronhada: segundos que restam do golpe, até ele chegar e até poder dar outro.</summary>
        private float _smash, _smashLands, _smashIn;
        /// <summary>Segundos que restam dando a volta no adversário, e até poder tentar de novo.</summary>
        private float _flanking, _flankIn;
        /// <summary>Lado por onde chegar quando outro já vai de frente.</summary>
        private Vec3? _side;
        /// <summary>Agachado aqui, some da vista do adversário: levanta só para atirar.</summary>
        private bool _dug;
        // Listas reaproveitadas a cada decisão.
        private readonly List<Lob> _ideas = new List<Lob>();
        private readonly List<Foe> _foes = new List<Foe>();
        private readonly List<Vec3> _mates = new List<Vec3>();

        public Enemy(int id, EnemySpawn spawn, IPhysicsWorld phys, NavGrid nav, LevelDef level, Rng rng, int team = Teams.Rival, EnemyDef def = null)
        {
            Id = id; Spawn = spawn; _level = level; Team = team;
            Def = def ?? Enemies.Get(spawn.Kind);
            Held = Def.Weapon;
            int n = nav.Nearest(spawn.P, 2.5f);
            _pos = Home = n >= 0 ? nav.Point(n) : spawn.P;
            Yaw = spawn.Yaw;
            Health = Def.Health * level.Difficulty.Health;
            Armor = Def.Armor;
            Doctrine = level.Difficulty.Doctrine;
            if (Doctrine != null && !Doctrine.Team) Doctrine = DoctrineRules.Own(Doctrine, Def.Temper);
            Nades = new GrenadeCounts();
            if (Doctrine != null) { Nades[GrenadeId.Frag] = Doctrine.NadeFrag; Nades[GrenadeId.Smoke] = Doctrine.NadeSmoke; Nades[GrenadeId.Flash] = Doctrine.NadeFlash; }
            _thinkIn = rng.Range(0, ThinkFar);
            Body = phys.CreateCharacter(id, HitKind.Enemy, Def.Height, Def.HeadY, Def.Radius, team == 0 ? G.Ally : G.Enemy);
            _phys = phys;
            Sync();
        }
        private readonly IPhysicsWorld _phys;

        public bool Alive => State != AIState.Dead;
        /// <summary>Arma de fogo que se ouve quando ele atira.</summary>
        public WeaponId Gun => Held.Blade() ? Def.Weapon : Held;
        private float Drop => Crouched ? Duck : 0;
        public float EyeY => _pos.Y + Def.HeadY - 0.06f - Drop;
        private Vec3 Eye => new Vec3(_pos.X, EyeY, _pos.Z);

        /// <summary>0–1: quanto falta para identificar o adversário da vez (indicador na tela).</summary>
        public float Awareness { get => _focus.Awareness; set => _focus.Awareness = value; }
        public Vec3 LastSeen { get => _focus.At; set => _focus.At = value; }
        public bool SeesTarget => _focus.Seen;
        public bool SeesPlayer => _focus.Seen && _focus.Who != null && _focus.Who.Id == Teams.PlayerId;
        public ITargetView Target => _focus.Who;
        /// <summary>Dando a volta no adversário agora.</summary>
        public bool Flanking => _flanking > 0;
        /// <summary>Altura atual do corpo, a partir dos pés.</summary>
        public float BodyHeight => Def.Height - Drop;
        public int LevelIndex => _level.Index;

        private static float FlatSq(Vec3 a, Vec3 b) { float x = a.X - b.X, z = a.Z - b.Z; return x * x + z * z; }
        private static float Face(Vec3 from, Vec3 to) => MathF.Atan2(-(to.X - from.X), -(to.Z - from.Z));

        /// <summary>Ficha do adversário; a primeira herda o que já se suspeitava.</summary>
        private Contact ContactOf(ITargetView who)
        {
            foreach (Contact k in _contacts) if (k.Who.Id == who.Id) return k;
            Contact c = _focus.Who != null ? new Contact() : _focus;
            c.Who = who;
            _contacts.Add(c);
            return c;
        }
        /// <summary>Larga a ronda atual e pede outro destino.</summary>
        public void Reroute() { if (State == AIState.Patrol) { _path.Clear(); _wait = 0; } }

        /// <summary>Clarão nos olhos: larga o que fazia e depois procura.</summary>
        public void Stun(float seconds)
        {
            if (!Alive) return;
            Stunned = MathF.Max(Stunned, seconds);
            Fleeing = Firing = _flanking = 0;
            _burstLeft = 0;
            Unhand();
            _focus.Seen = false;
            Awareness = MathF.Max(Awareness, 0.6f);
            Set(AIState.Alert);
            _path.Clear();
        }

        /// <summary>Sopro de explosão: arrasta e tira o equilíbrio. Recupera-se sozinho.</summary>
        public void Shove(float x, float z, float seconds)
        {
            if (!Alive) return;
            Stun(seconds);
            Speed = 0;
            Reel = MathF.Min(1, seconds / 1.4f);
            _knockX += x; _knockZ += z;
            float l = Mathx.Hypot(_knockX, _knockZ), k = MathF.Min(1, MaxKnock / (l == 0 ? 1 : l));
            _knockX *= k; _knockZ *= k;
        }
        private bool Slides(float dx, float dz, AIContext ctx)
        {
            float l = Mathx.Hypot(dx, dz);
            if (l <= 0) return false;
            float k = (l + Def.Radius) / l;
            return ctx.Nav.Walkable(_pos.X + dx, _pos.Y, _pos.Z + dz) && ctx.Phys.Clear(new Vec3(_pos.X, _pos.Y + 0.9f, _pos.Z), new Vec3(_pos.X + dx * k, _pos.Y + 0.9f, _pos.Z + dz * k), G.Solid);
        }
        /// <summary>Só avança para piso caminhável e sem nada no caminho; contra a parede, escorrega de lado.</summary>
        private void Slide(float dt, AIContext ctx)
        {
            if (_knockX == 0 && _knockZ == 0) return;
            float dx = _knockX * dt, dz = _knockZ * dt;
            if (Slides(dx, dz, ctx)) { _pos.X += dx; _pos.Z += dz; }
            else if (Slides(dx, 0, ctx)) { _pos.X += dx; _knockZ = 0; }
            else if (Slides(0, dz, ctx)) { _pos.Z += dz; _knockX = 0; }
            else _knockX = _knockZ = 0;
            float k = MathF.Exp(-dt * 4.5f);
            _knockX *= k; _knockZ *= k;
            if (Mathx.Hypot(_knockX, _knockZ) < 0.15f) _knockX = _knockZ = 0;
        }

        private static readonly float[] Escapes = { 0, 0.7f, -0.7f, 1.4f, -1.4f };
        /// <summary>Corre para o ponto mais longe da granada, de preferência atrás de algo.</summary>
        private void Flee(LiveGrenade g, AIContext ctx)
        {
            Vec3 at = g.Pos;
            float away = MathF.Atan2(_pos.Z - at.Z, _pos.X - at.X), top = 0;
            int best = -1;
            foreach (float turn in Escapes)
            {
                int n = ctx.Nav.Nearest(_pos.X + MathF.Cos(away + turn) * 6, _pos.Y, _pos.Z + MathF.Sin(away + turn) * 6, 2f);
                if (n < 0) continue;
                Vec3 q = ctx.Nav.Point(n);
                bool hidden = !ctx.Phys.Clear(new Vec3(at.X, at.Y + 0.1f, at.Z), new Vec3(q.X, q.Y + 1, q.Z), G.Sight);
                float score = Vec3.Flat(q, at) + (hidden ? 3 : 0);
                if (score > top) { top = score; best = n; }
            }
            Fleeing = g.Fuse + 0.5f;
            _burstLeft = 0; _flanking = 0;
            Unhand();
            Crouched = false;
            if (Awareness < 0.6f) { Awareness = 0.6f; LastSeen = at; }
            if (!Engaged) Set(AIState.Alert);
            if (best >= 0) Go(ctx.Nav.Point(best), ctx);
        }

        /// <summary>Um passo rápido para o lado livre.</summary>
        private void Sidestep(Vec3 side, AIContext ctx)
        {
            foreach (float k in new[] { 1.6f, -1.6f })
            {
                int n = ctx.Nav.Nearest(_pos.X + side.X * k, _pos.Y, _pos.Z + side.Z * k, 0.8f);
                if (n < 0 || !ctx.Phys.Clear(new Vec3(_pos.X, _pos.Y + 0.9f, _pos.Z), ctx.Nav.Point(n) + new Vec3(0, 0.9f, 0), G.Solid)) continue;
                Fleeing = 0.45f; Crouched = false; Go(ctx.Nav.Point(n), ctx);
                return;
            }
        }

        private void Set(AIState state)
        {
            // Quem circula não tem posto para onde voltar.
            if (state == AIState.Return && Def.Roams) state = AIState.Patrol;
            if (State == state || State == AIState.Dead) return;
            State = state;
            _dug = false;
            _stateTime = 0;
            _path.Clear();
            _repath = 0;
            _wait = 0;
        }

        /// <summary>Com estratégia e sem ordens do modo com bomba, decide sozinho por onde andar e a que atender.</summary>
        private bool Roving => Doctrine != null && Orders == null;

        /// <summary>Som ou aviso de aliado.</summary>
        /// <param name="all">Pedido de quem joga: atendem todos.</param>
        public void Hear(Vec3 p, AIContext ctx, ITargetView from, bool all = false)
        {
            if (!Alive || (Orders != null && Orders.Focus) || Engaged) return;
            if (Roving && !all && (State == AIState.Patrol || State == AIState.Return))
            {
                int there = 0; Enemy first = null;
                foreach (Enemy o in ctx.Others) if (o != this && o.Team == Team && o.Alive && o._focus.Who == from && o.State != AIState.Patrol && o.State != AIState.Return) { there++; first ??= o; }
                if (there >= Responders && FlatSq(p, _pos) > AtHand * AtHand) return;
                _side = first != null ? DoctrineRules.FlankSpot(ctx.Nav, ctx.Phys, ctx.Rng, _pos, new Foe(p, p.Y + 1.55f), first._pos, 10) : null;
            }
            if (!_focus.Seen) _focus = ContactOf(from);
            else if (_focus.Who != from) return;
            LastSeen = p;
            Awareness = MathF.Max(Awareness, 0.6f);
            // Com estratégia, parte do grupo segura o ângulo por mais tempo, enquanto os outros vão conferir.
            if (State != AIState.Alert) { Set(AIState.Alert); _wait = Doctrine != null && ctx.Rng.Next() < 0.5 ? ctx.Rng.Range(2.5f, 5) : ctx.Rng.Range(0.25f, 0.7f); }
        }

        public void OnDamaged(ITargetView by)
        {
            Contact c = ContactOf(by);
            if (State != AIState.Attack || !_focus.Seen) _focus = c;
            c.At = by.Pos;
            c.Awareness = 1;
            _sinceHit = 0;
            _warmup = MathF.Max(_warmup, 0.5f);
            if (State != AIState.Attack) Set(AIState.Chase);
        }

        public void Die(IPhysicsWorld phys)
        {
            State = AIState.Dead;
            phys.Remove(Body);
        }

        public void Update(float dt, AIContext ctx)
        {
            if (!Alive || Frozen) return;
            _stateTime += dt;
            _sinceHit += dt;
            _calledFor = MathF.Max(0, _calledFor - dt);
            if (Def.Roams && _sinceHit > 5 && Health < Def.Health * 0.6f) Health += dt * 9;
            Firing = MathF.Max(0, Firing - dt);
            Reel = MathF.Max(0, Reel - dt * 0.75f);
            if (Stunned > 0)
            {
                Slide(dt, ctx);
                Stunned = MathF.Max(0, Stunned - dt);
                _smash = 0;
                _path.Clear();
                Walk(dt, ctx);
                Sync(dt);
                return;
            }
            Fleeing = MathF.Max(0, Fleeing - dt);
            if (_lobbing != null) Throw(dt, _lobbing.Value, ctx);
            _thinkIn -= dt;
            if (_thinkIn <= 0)
            {
                float near = float.PositiveInfinity;
                foreach (ITargetView o in ctx.Targets) if (o.Team != Team && o.Alive) near = MathF.Min(near, Vec3.Flat(o.Pos, _pos));
                float step = near < 30 || State == AIState.Attack ? ThinkNear : ThinkFar;
                _thinkIn += step;
                if (_thinkIn < 0) _thinkIn = 0;
                Perceive(step, ctx);
                ITargetView t = _focus.Who;
                float d = t != null ? Vec3.Flat(t.Pos, _pos) : float.PositiveInfinity;
                LiveGrenade g = Fleeing > 0 ? null : ctx.Threat(this);
                if (g != null) Flee(g, ctx);
                else if (Fleeing <= 0 && !Climbing && ctx.Incoming?.Invoke(this) is Vec3 side) Sidestep(side, ctx);
                if (Fleeing <= 0) Decide(step, d, ctx);
            }
            if (!Climbing && !Smash(dt, ctx) && State == AIState.Attack && Fleeing <= 0 && _lobbing == null && !Hauling) Shoot(dt, ctx);
            Walk(dt, ctx);
            Sync(dt);
        }

        private bool Engaged => State == AIState.Attack || State == AIState.Chase;

        private void Perceive(float dt, AIContext ctx)
        {
            for (int i = 0; i < _contacts.Count;) if (_contacts[i].Who.Alive) i++; else _contacts.RemoveAt(i);
            if (_focus.Who != null && !_focus.Who.Alive)
            {
                _focus = new Contact { At = _focus.At };
                _burstLeft = 0;
                if (State != AIState.Patrol) Set(AIState.Return);
            }
            foreach (ITargetView t in ctx.Targets) if (t.Team != Team && t.Alive) Look(dt, t, ctx);
            Choose(ctx);
            // Quem não vê o adversário sabe dele pelo rádio de quem vê.
            ITargetView who = _focus.Who;
            if (Doctrine == null || !Doctrine.Team || who == null || _focus.Seen || _focus.Awareness < 1) return;
            foreach (Enemy o in ctx.Others) if (o._focus.Seen && o._focus.Who == who && Mate(o)) { _focus.At = who.Pos; break; }
        }

        /// <summary>Fica com o adversário à vista mais próximo, sem trocar por diferença pequena.</summary>
        private void Choose(AIContext ctx)
        {
            if (_contacts.Count < 2) return;
            Contact best = null;
            float top = float.PositiveInfinity;
            foreach (Contact c in _contacts)
            {
                if (!c.Seen || (c != _focus && Engaged && c.Awareness < 1)) continue;
                // Fogo concentrado: dois atirando no mesmo derrubam mais rápido.
                int also = 0;
                if (Doctrine != null && Doctrine.Team) foreach (Enemy o in ctx.Others) if (o._focus.Who == c.Who && Mate(o)) also++;
                float s = Vec3.Flat(c.At, _pos) - (c == _focus ? 6 : 0) + (c.Awareness < 1 ? 10 : 0) - 4 * Math.Min(2, also);
                if (s < top) { top = s; best = c; }
            }
            if (best == null || best == _focus) return;
            _focus = best;
            _burstLeft = 0;
            _reactIn = MathF.Max(_reactIn, 0.25f);
        }

        private void Look(float dt, ITargetView t, AIContext ctx)
        {
            Contact c = ContactOf(t);
            Vec3 at = t.Pos;
            float d = Vec3.Flat(at, _pos);
            bool engaged = Engaged;
            c.Seen = false;
            float reach = Def.SightRange * ctx.Climate.Sight(_pos, at) * (ctx.Lamps != null && ctx.Lamps.Dark ? ctx.Lamps.Gloom(at, !ctx.Climate.Sheltered(at)) : 1);
            if (d < reach)
            {
                float half = (engaged ? 100 : Def.SightHalfAngle) * Mathx.Pi / 180, a = Mathx.WrapAngle(Face(_pos, at) - Yaw);
                if (MathF.Abs(a) < half || d < (t.Crouched ? SenseCrouched : Sense) * ctx.Climate.Sound(_pos, at))
                {
                    Vec3 eye = Eye, head = new Vec3(at.X, t.EyeY, at.Z);
                    c.Seen = (ctx.Phys.Clear(eye, head, G.Sight) || ctx.Phys.Clear(eye, new Vec3(at.X, at.Y + 0.75f, at.Z), G.Sight)) && !ctx.Grenades.BlocksSight(eye, head);
                }
            }
            if (c.Seen)
            {
                c.LostFor = 0;
                c.At = at;
                float near = 1 - MathF.Min(1, d / reach), rate = (0.55f + near * 3.2f) * (t.Crouched ? 0.6f : 1) / ctx.Level.Difficulty.Reaction;
                if (c.Awareness < 1)
                {
                    c.Awareness = MathF.Min(1, c.Awareness + rate * dt);
                    if (c.Awareness >= 1 && (c == _focus || !engaged)) { _focus = c; Spot(t, ctx); }
                }
            }
            else
            {
                c.LostFor += dt;
                if (State == AIState.Patrol || State == AIState.Return || c != _focus) c.Awareness = MathF.Max(0, c.Awareness - dt * 0.35f);
            }
            // Reforços recebem a posição do jogador por rádio de tempos em tempos.
            if (_hunter && c == _focus && c.LostFor > 4) { c.LostFor = 0.5f; c.At = at; c.Awareness = 1; if (!Engaged) Set(AIState.Chase); }
        }

        /// <summary>O objetivo vem antes deste adversário.</summary>
        private bool Ignores(float d) => Orders != null && d > Orders.Far && _sinceHit > 1.2f;

        private void Spot(ITargetView t, AIContext ctx)
        {
            if (Ignores(Vec3.Flat(t.Pos, _pos))) return;
            // Quem esperava parado, de arma apontada, reage antes.
            float ready = (Orders != null && Orders.Look != null && State == AIState.Patrol && Speed < 0.3f) || HoldsAngle(t) ? 0.4f : 1;
            _reactIn = Def.Reaction * ctx.Level.Difficulty.Reaction * ctx.Rng.Range(0.8f, 1.25f) * ready;
            _warmup = ready;
            Set(AIState.Attack);
            ctx.Emit(new EnemySpotted { Id = Id, P = _pos });
            float radio = Doctrine != null ? Doctrine.Radio : 15;
            foreach (Enemy o in ctx.Others) if (o != this && o.Team == Team && Vec3.Flat(o._pos, _pos) < radio && MathF.Abs(o._pos.Y - _pos.Y) < 5) o.Hear(t.Pos, ctx, t);
        }

        /// <summary>Com estratégia: já esperava alguém dali, parado e com a arma apontada para lá.</summary>
        private bool HoldsAngle(ITargetView t) => Doctrine != null && (Speed < 0.6f || (Orders != null && Orders.Assault)) && MathF.Abs(Mathx.WrapAngle(Face(_pos, t.Pos) - Yaw)) < 0.35f;

        private void Decide(float dt, float d, AIContext ctx)
        {
            bool pass = Ignores(d);
            if (Doctrine != null && Strategy(dt, d, Doctrine, ctx)) return;
            if (pass && Engaged) { _burstLeft = 0; Set(AIState.Patrol); }
            if (!pass && SeesTarget && Awareness >= 1 && State != AIState.Attack)
            {
                _reactIn = MathF.Max(_reactIn, 0.18f);
                Set(AIState.Attack);
            }
            _coverIn -= dt;
            if (Def.Roams && State == AIState.Attack && _coverIn <= 0 && Health < Def.Health * 0.4f && Hide(ctx)) return;
            _repath -= dt;
            if (Orders != null && Orders.Focus && !SeesTarget && (State == AIState.Search || (State == AIState.Chase && (Orders.Stay || _stateTime > 1.5f)))) Set(AIState.Return);
            switch (State)
            {
                case AIState.Patrol:
                {
                    if (Scavenge(dt, ctx)) break;
                    if (Def.Roams) { Roam(dt, ctx); break; }
                    List<Vec3> pts = Spawn.Patrol;
                    if (pts.Count == 0) break;
                    if (Arrived)
                    {
                        _wait -= dt;
                        if (_wait <= 0)
                        {
                            Go(pts[_patrolI++ % pts.Count], ctx);
                            _wait = ctx.Rng.Range(1.2f, 3.5f);
                        }
                    }
                    break;
                }
                case AIState.Alert:
                    // Olha para o som, depois vai conferir.
                    _wait -= dt;
                    if (Def.Roams && Arrived && Health < Def.Health * 0.5f) Crouched = true;
                    if (_wait <= 0) Set(Def.HoldsPosition ? AIState.Search : AIState.Chase);
                    break;
                case AIState.Chase:
                    if (Def.HoldsPosition && !_hunter) { if (_focus.LostFor > 5) Set(AIState.Search); break; }
                    if (_side != null && (SeesTarget || _hunter || _stateTime > 12 || Vec3.Flat(_side.Value, _pos) < 2)) { _side = null; _repath = 0; }
                    if (_repath <= 0) { Go(_side ?? LastSeen, ctx); if (_side != null && _path.Count == 0) _side = null; _repath = 0.8f; }
                    if (_side != null) break;
                    if (_stateTime > 0.4f && Arrived && !SeesTarget) { Set(AIState.Search); _searchLeft = Def.Roams ? 1 : 3; }
                    if (_path.Count == 0 && _stateTime > 3 && !_hunter) Set(AIState.Return);
                    break;
                case AIState.Attack:
                    if (!SeesTarget && _focus.LostFor > (Def.HoldsPosition ? 3.5f : Doctrine != null ? Doctrine.Suppress : 1.3f)) { Set(AIState.Chase); break; }
                    Maneuver(dt, d, ctx);
                    break;
                case AIState.Search:
                    if (Def.HoldsPosition) { if (_stateTime > 7) Set(AIState.Return); break; }
                    if (Arrived)
                    {
                        _wait -= dt;
                        if (_wait <= 0)
                        {
                            if (_searchLeft-- <= 0) { Set(AIState.Return); break; }
                            Vec3? p = RandomNear(LastSeen, 7, ctx);
                            if (p != null) Go(p.Value, ctx);
                            _wait = ctx.Rng.Range(0.6f, 1.4f);
                        }
                    }
                    break;
                case AIState.Return:
                    if (_path.Count == 0 && _stateTime < 0.6f) Go(Home, ctx);
                    Awareness = MathF.Max(0, Awareness - dt * 0.25f);
                    if (Arrived && _stateTime > 0.6f) { Yaw = Spawn.Yaw; Set(AIState.Patrol); }
                    break;
            }
        }

        /// <summary>Lugar pedido por quem joga e quanto tempo o pedido ainda vale.</summary>
        private Vec3 _called;
        private float _calledFor;
        /// <summary>Atende ao chamado se estiver livre: quem briga, planta ou desarma continua.</summary>
        public bool Answer(Vec3 at, float seconds)
        {
            if (!Alive || Engaged || State == AIState.Attack || (Orders != null && (Orders.Hold || Orders.Focus))) return false;
            _called = at; _calledFor = seconds; _wait = 0; if (!Climbing) _path.Clear(); if (State != AIState.Patrol) Set(AIState.Patrol);
            return true;
        }

        /// <summary>Vai de ponto em ponto; destino que demora demais é trocado.</summary>
        private void Roam(float dt, AIContext ctx)
        {
            Crouched = Hides(ctx);
            if (Orders != null && Orders.Hold) { _path.Clear(); return; }
            if (!Arrived) { _roamLeft -= dt; if (_roamLeft <= 0) _path.Clear(); return; }
            _wait -= dt;
            if (_wait > 0) return;
            // Já no lugar pedido, espera um pouco e volta ao que fazia.
            if (_calledFor > 0 && Vec3.Flat(_called, _pos) < 1.5f) { _wait = 4; _calledFor = 0; return; }
            bool own = Roving && _calledFor <= 0;
            if (own) { if (ctx.LanedAt == ctx.Time) return; ctx.LanedAt = ctx.Time; }
            Vec3? p = _calledFor > 0 ? _called : ctx.Goal(this);
            if (p != null) { if (own) Go(p.Value, ctx, Lanes(ctx), LaneToll); else Go(p.Value, ctx); }
            _wait = Orders != null ? 0.3f : Def.Linger != null ? ctx.Rng.Range(Def.Linger[0], Def.Linger[1]) : ctx.Rng.Range(0.2f, 1);
            _roamLeft = 30;
        }

        /// <summary>Por onde os outros do time estão indo e onde acabaram de cair: quem pode, escolhe outro caminho.</summary>
        private Func<int, bool> Lanes(AIContext ctx)
        {
            bool[] marks = ctx.ClearLanes();
            foreach (Enemy o in ctx.Others)
            {
                if (o == this || o.Team != Team) continue;
                if (!o.Alive) { ctx.Nav.Mark(o._pos, 6, 2, marks); continue; }
                Vec3 a = o._pos;
                for (int i = o._pathI; i < o._path.Count; i++)
                {
                    Vec3 b = o._path[i]; int n = Math.Max(1, (int)MathF.Ceiling(Vec3.Flat(a, b) / 3));
                    for (int k = 1; k <= n; k++) ctx.Nav.Mark(a + (b - a) * (k / (float)n), 3, 1.5f, marks);
                    a = b;
                }
            }
            return ctx.InLane;
        }

        /// <summary>Escondido no posto agora; cada um espia no seu tempo.</summary>
        private bool Hides(AIContext ctx)
        {
            Orders o = Orders;
            if (o == null || o.Hide == HideMode.None || o.Hold || !Arrived || Speed > 0.3f || Def.Kind == EnemyKind.Heavy) return false;
            // Aliado ao lado trocando tiro: a emboscada acabou, todos levantam.
            foreach (Enemy p in ctx.Others) if (p.State == AIState.Attack && Mate(p) && FlatSq(p._pos, _pos) < Rally * Rally) return false;
            return o.Hide == HideMode.Low || (ctx.Time + Id * 1.7f) % PeekEvery > Peek;
        }

        /// <summary>Ferido, corre para o ponto próximo que ninguém à vista enxerga e espera um pouco.</summary>
        private bool Hide(AIContext ctx)
        {
            _coverIn = 3;
            Vec3? best = null;
            float top = float.PositiveInfinity;
            for (int i = 0; i < 12; i++)
            {
                Vec3? q = RandomNear(_pos, 11, ctx);
                if (q == null) continue;
                Vec3 p = q.Value, chest = new Vec3(p.X, p.Y + 1.2f, p.Z);
                bool exposed = false;
                foreach (Contact c in _contacts) if (c.Seen && ctx.Phys.Clear(new Vec3(c.At.X, c.Who.EyeY, c.At.Z), chest, G.Sight)) { exposed = true; break; }
                if (exposed) continue;
                float d = Vec3.Flat(p, _pos);
                if (d < top) { top = d; best = p; }
            }
            if (best == null) return false;
            Set(AIState.Alert);
            Go(best.Value, ctx);
            float len = PathLength();
            // Com estratégia, abrigo longe não serve: atravessar o campo de costas é pior que seguir lutando.
            if (len == 0 || len > (Doctrine != null ? Dash : 16)) { _path.Clear(); Set(AIState.Attack); return false; }
            _coverIn = 10;
            Crouched = false;
            _burstLeft = 0;
            Fleeing = len / Def.RunSpeed + 0.4f;
            _wait = ctx.Rng.Range(2, 4.5f);
            return true;
        }

        /// <summary>Aliado de pé por perto: faz parte do grupo.</summary>
        private bool Mate(Enemy o) => o != this && o.Team == Team && o.Alive && FlatSq(o._pos, _pos) < SquadRange * SquadRange;

        /// <summary>Decisões de quem luta em equipe; verdadeiro quando elas já ocuparam este instante.</summary>
        private bool Strategy(float dt, float d, Doctrine k, AIContext ctx)
        {
            _nadeIn -= dt;
            _flankIn -= dt;
            if (_flanking > 0)
            {
                _flanking -= dt;
                bool surprise = SeesTarget && Awareness >= 1 && d < Ambush;
                if (!surprise && _sinceHit > 0.4f && !Arrived && _flanking > 0) return true;
                _flanking = 0;
                _repath = 0;
            }
            // De perto, o que está ao lado vira arma: cadeira, caixote, pneu.
            _haulIn -= dt;
            if (_haulIn <= 0 && !Hauling && _lobbing == null && SeesTarget && Awareness >= 1 && d > 1.8f && d < 9 && !Gear.Shield)
            {
                _haulIn = ctx.Rng.Range(1.5f, 3);
                if (ctx.Rng.Next() < 0.5 && ctx.Grab != null && ctx.Grab(this, _focus.Who)) { Hauling = true; _haulIn = ctx.Rng.Range(9, 16); _burstLeft = 0; return true; }
            }
            if (Hauling) return true;
            if (_lobbing == null && _nadeIn <= 0)
            {
                _nadeIn = NadeEvery;
                if (Orders == null || !Orders.Hold)
                {
                    Lob? lob = Orders != null ? FirstFit(Orders.Lobs, ctx) : null;
                    if (lob == null) { Ideas(d, ctx); lob = FirstFit(_ideas, ctx); }
                    if (lob != null) { _lobbing = lob; _lobTime = 0; _burstLeft = 0; }
                }
            }
            if (!Engaged) return false;
            if (State == AIState.Attack && _coverIn <= 0 && Health < Def.Health * k.Caution)
            {
                int facing = 0;
                foreach (Contact c in _contacts) if (c.Seen && c.Awareness >= 1) facing++;
                if (facing > 1 + Fighting(ctx) && Hide(ctx)) return true;
            }
            return Outflank(k, ctx);
        }
        private Lob? FirstFit(IReadOnlyList<Lob> lobs, AIContext ctx)
        {
            if (lobs != null) for (int i = 0; i < lobs.Count; i++) if (Fits(lobs[i], ctx)) return lobs[i];
            return null;
        }
        /// <summary>Quantos do grupo estão na briga.</summary>
        private int Fighting(AIContext ctx)
        {
            int n = 0;
            foreach (Enemy o in ctx.Others) if (o.Engaged && Mate(o)) n++;
            return n;
        }

        /// <summary>Parte do grupo larga a frente e dá a volta, fora da linha de tiro de quem segura o adversário.</summary>
        private bool Outflank(Doctrine k, AIContext ctx)
        {
            ITargetView t = _focus.Who;
            if (!k.Team || t == null || Orders != null || _lobbing != null || _flankIn > 0 || Def.Kind != EnemyKind.Scout || Awareness < 1) return false;
            // Quem está na mira não vira as costas; e a volta só vale com alguém segurando o adversário.
            if (SeesTarget) return false;
            int front = 0, squad = 0, turning = 0;
            bool held = false;
            float mx = 0, mz = 0;
            foreach (Enemy o in ctx.Others)
            {
                if (!o.Engaged || !Mate(o)) continue;
                squad++;
                if (o._flanking > 0) { turning++; continue; }
                if (o._focus.Who != t) continue;
                front++;
                held |= o._focus.Seen;
                mx += o._pos.X; mz += o._pos.Z;
            }
            if (!held) return false;
            _flankIn = ctx.Rng.Range(1, 2);
            if (turning + 1 > (squad + 1) * k.Flank) return false;
            Vec3 mid = new Vec3(mx / front, _pos.Y, mz / front), at = LastSeen;
            Vec3? p = DoctrineRules.FlankSpot(ctx.Nav, ctx.Phys, ctx.Rng, _pos, new Foe(at, at.Y + 1.55f), mid, MathF.Max(6, MathF.Min(12, Def.Preferred[1] * 0.7f)));
            if (p == null) return false;
            Set(AIState.Chase);
            Go(p.Value, ctx, DoctrineRules.FrontLine(ctx.Nav, at, mid));
            float len = PathLength();
            _flankIn = ctx.Rng.Range(8, 14);
            // Volta longa demais: quando chegasse, a briga já teria acabado.
            if (len < 4 || len > 45) { _path.Clear(); return false; }
            Crouched = _dug = false;
            _burstLeft = 0;
            _flanking = len / Def.RunSpeed + 2;
            return true;
        }

        /// <summary>Vai para a melhor posição de tiro por perto e confere se ela serve de trincheira.</summary>
        private void TakeCover(ITargetView t, AIContext ctx)
        {
            _foes.Clear(); _mates.Clear();
            foreach (Contact c in _contacts) if (c != _focus && c.Awareness >= 1 && c.LostFor < 4) _foes.Add(new Foe(c.At, c.At.Y + 1.55f));
            foreach (Enemy o in ctx.Others) if (o._focus.Who == t && Mate(o)) _mates.Add(o._pos);
            var target = new Foe(t.Pos, t.EyeY);
            Vec3? p = DoctrineRules.FightingSpot(ctx.Nav, ctx.Phys, ctx.Rng, new Stand { Me = _pos, Target = target, Others = _foes, Mates = _mates, Near = Def.Preferred[0], Far = Def.Preferred[1], Reach = Orders != null && Orders.Stay ? 2.5f : 7 });
            Crouched = false;
            if (p != null && Vec3.Flat(p.Value, _pos) > 0.7f) { _dug = false; Go(p.Value, ctx); return; }
            _dug = Def.Kind != EnemyKind.Heavy && !ctx.Phys.Clear(new Vec3(_pos.X, EyeY - Duck, _pos.Z), target.Eye, G.Sight);
        }

        /// <summary>Vale atirar às cegas: ele acabou de sumir e nada barra a bala logo na saída, ou a cobertura é fina e ela atravessa.</summary>
        private bool Suppresses(AIContext ctx)
        {
            if (Doctrine == null || _focus.Awareness < 1 || _focus.LostFor > Doctrine.Suppress) return false;
            Vec3 m = Muzzle(), at = _focus.At;
            var chest = new Vec3(at.X, at.Y + 1.18f, at.Z);
            return ctx.Phys.Clear(m, Vec3.Lerp(m, chest, 0.7f), G.Sight) || ctx.Thin(m, chest, this);
        }

        /// <summary>Granadas que esta briga pede, da mais útil à menos, em _ideas.</summary>
        private void Ideas(float d, AIContext ctx)
        {
            _ideas.Clear();
            ITargetView who = _focus.Who;
            Vec3 at = _focus.At;
            float lost = _focus.LostFor;
            if (who == null || _focus.Awareness < 1 || who.Safe) return;
            int seen = 0;
            bool pair = false;
            foreach (Contact c in _contacts)
            {
                if (c.Awareness < 1 || c.LostFor >= 3) continue;
                if (c.Seen) seen++;
                if (pair || c.Who == who || Vec3.Flat(c.At, at) >= 5) continue;
                pair = true;
                _ideas.Add(new Lob(GrenadeId.Frag, new Vec3((at.X + c.At.X) / 2, at.Y, (at.Z + c.At.Z) / 2)));
            }
            // Com alguém na mira, trocar a arma pela granada é entregar a briga: só a fumaça, para sair dela.
            if (seen > 0) _ideas.Clear();
            // Atrás da cobertura: a explosiva o tira de lá, a luz cobre a entrada.
            if (!_focus.Seen && lost > 0.4f && lost < 5) { _ideas.Add(new Lob(GrenadeId.Frag, at)); _ideas.Add(new Lob(GrenadeId.Flash, at)); }
            if (d > 9 && seen > 1 + Fighting(ctx)) _ideas.Add(new Lob(GrenadeId.Smoke, new Vec3(_pos.X + (at.X - _pos.X) * 0.4f, _pos.Y, _pos.Z + (at.Z - _pos.Z) * 0.4f)));
        }

        /// <summary>Tem a granada, alcança o lugar, ninguém já cuidou dele e nenhum aliado se machuca.</summary>
        private bool Fits(Lob l, AIContext ctx)
        {
            GrenadeId id = l.Id;
            Vec3 at = l.At;
            if (Nades[id] <= 0) return false;
            float d = Vec3.Flat(_pos, at);
            if (d < (id == GrenadeId.Frag ? DangerClose : 4) || d >= 22) return false;
            if (id == GrenadeId.Frag) foreach (ITargetView t in ctx.Targets) if (t.Team == Team && t.Alive && Vec3.Flat(t.Pos, at) < DangerClose) return false;
            if (id == GrenadeId.Flash && ctx.Friendly) return false;
            foreach (LiveGrenade g in ctx.Grenades.Live) if (Vec3.Flat(g.Pos, at) < 6) return false;
            if (id == GrenadeId.Smoke) foreach (SmokeCloud c in ctx.Grenades.Clouds) if (Vec3.Flat(c.At, at) < 5) return false;
            foreach (Enemy o in ctx.Others) if (o._lobbing != null && Vec3.Flat(o._lobbing.Value.At, at) < 6 && Mate(o)) return false;
            return AimLob(l, ctx) != null;
        }
        private Vec3 Hand(Vec3 at)
        {
            float yaw = Face(_pos, at), s = MathF.Sin(yaw), c = MathF.Cos(yaw);
            return new Vec3(_pos.X - s * 0.3f + c * 0.16f, EyeY - 0.06f, _pos.Z - c * 0.3f - s * 0.16f);
        }
        /// <summary>O arremesso cai um pouco antes do alvo: a granada ainda rola.</summary>
        private Vec3? AimLob(Lob l, AIContext ctx)
        {
            Vec3 at = l.At, from = Hand(at);
            float d = Vec3.Flat(at, from), k = MathF.Max(0.5f, 1 - 1.2f / (d == 0 ? 1 : d));
            return DoctrineRules.Arc(ctx.Phys, from, new Vec3(from.X + (at.X - from.X) * k, at.Y + 0.1f, from.Z + (at.Z - from.Z) * k), l.Id == GrenadeId.Smoke ? 2.5f : 1.45f);
        }
        /// <summary>Arma o braço, solta e volta à arma.</summary>
        private void Throw(float dt, Lob l, AIContext ctx)
        {
            float was = _lobTime;
            _lobTime += dt;
            Gear = new Gear { Nade = l.Id, Armed = _lobTime < Windup - GrenadesRules.ReleaseTime, Thrown = _lobTime >= Windup };
            if (was < Windup && _lobTime >= Windup)
            {
                // Andou enquanto armava o braço: confere o arco de novo.
                Vec3? v = AimLob(l, ctx);
                if (v == null) { Unhand(); return; }
                Nades[l.Id]--;
                _nadeIn = ctx.Rng.Range(3, 6);
                ctx.Toss(this, l.Id, Hand(l.At), v.Value);
            }
            if (_lobTime >= Follow) Unhand();
        }
        private void Unhand() { if (_lobbing != null) { _lobbing = null; Gear = default; } }

        /// <summary>Alguém do mesmo time entre a arma e o alvo.</summary>
        private bool Blocked(ITargetView t, AIContext ctx)
        {
            Vec3 at = t.Pos;
            float dx = at.X - _pos.X, dz = at.Z - _pos.Z, l = Mathx.Hypot(dx, dz);
            if (l == 0) l = 1;
            foreach (ITargetView o in ctx.Targets)
            {
                if (o == this || o.Team != Team || !o.Alive) continue;
                Vec3 q = o.Pos;
                float ox = q.X - _pos.X, oz = q.Z - _pos.Z, k = (ox * dx + oz * dz) / l;
                // Com fogo amigo a bala que erra também conta: a folga cresce com a distância e vai além do alvo.
                if (k > 0.3f && k < l + (ctx.Friendly ? 6 : 0) && MathF.Abs(ox * dz - oz * dx) / l < (ctx.Friendly ? 0.6f + k * 0.05f : 0.4f) && MathF.Abs(q.Y - _pos.Y) < 1.2f) return true;
            }
            return false;
        }

        /// <summary>Escolhe posição durante o tiroteio: avança, recua ou troca de lado.</summary>
        private void Maneuver(float dt, float d, AIContext ctx)
        {
            float near = Def.Preferred[0], far = Def.Preferred[1];
            ITargetView t = _focus.Who;
            if (t == null) return;
            _strafeIn -= dt;
            if (_strafeIn > 0 || (Def.HoldsPosition && d > near * 0.5f)) return;
            _strafeIn = ctx.Rng.Range(1.1f, 2.6f);
            if (Doctrine != null) { TakeCover(t, ctx); return; }
            float l = d == 0 ? 1 : d, dx = (LastSeen.X - _pos.X) / l, dz = (LastSeen.Z - _pos.Z) / l, along = 0;
            if (d > far) along = MathF.Min(6, d - far + 2);
            else if (d < near) along = -3;
            else if (ctx.Rng.Next() < Def.Aggression * 0.5) along = 2.5f;
            bool stay = Orders != null && Orders.Stay;
            if (stay) along = MathF.Min(0, along);
            float side = stay ? ctx.Rng.Range(-1.5f, 1.5f) : Def.Strafes || along == 0 ? ctx.Rng.Range(1.6f, 4) * (ctx.Rng.Next() < 0.5 ? -1 : 1) : 0;
            Crouched = Def.Kind != EnemyKind.Heavy && ctx.Rng.Next() < 0.22;
            int n = ctx.Nav.Nearest(_pos.X + dx * along - dz * side, _pos.Y, _pos.Z + dz * along + dx * side, 1.5f);
            if (n < 0) return;
            Vec3 q = ctx.Nav.Point(n), at = t.Pos;
            // Prefere pontos que mantenham linha de tiro.
            if (ctx.Phys.Clear(new Vec3(q.X, q.Y + Def.HeadY, q.Z), new Vec3(at.X, t.EyeY, at.Z), G.Sight) || along > 0) Go(q, ctx);
        }

        /// <summary>Colado no adversário, bate com a arma em vez de atirar. Verdadeiro enquanto o golpe dura.</summary>
        private bool Smash(float dt, AIContext ctx)
        {
            ITargetView t = _focus.Who;
            _smashIn -= dt;
            if (_smash > 0)
            {
                _smash -= dt;
                bool waits = _smashLands > 0;
                _smashLands -= dt;
                // O dano acompanha o da arma na dificuldade da partida: vale uns quatro tiros.
                if (waits && _smashLands <= 0 && Touching(t, 1.7f)) ctx.Smash(this, t, MathF.Min(MeleeRules.Butt(Weapons.Get(Def.Weapon)).Damage, Def.Damage * 4));
                return true;
            }
            if (_smashIn > 0 || _reactIn > 0 || State != AIState.Attack || Fleeing > 0 || _lobbing != null || !SeesTarget || !Touching(t, 1.35f)) return false;
            MeleeAttack a = MeleeRules.Butt(Weapons.Get(Def.Weapon));
            if (a == null) return false;
            // Preparo mais longo que o de uma pessoa: dá para ver o golpe e recuar.
            _smash = a.Interval; _smashLands = a.Windup * 2; _smashIn = a.Interval + 1.2f;
            _burstLeft = 0;
            ctx.Emit(new EnemySwing { Id = Id, Seconds = a.Interval });
            return true;
        }
        private bool Touching(ITargetView t, float reach)
        {
            if (t == null || !t.Alive || t.Safe) return false;
            float dx = t.Pos.X - _pos.X, dz = t.Pos.Z - _pos.Z, l = Mathx.Hypot(dx, dz);
            return l < reach && MathF.Abs(t.Pos.Y - _pos.Y) < 1.2f && -(dx * MathF.Sin(Yaw) + dz * MathF.Cos(Yaw)) > 0.6f * l;
        }

        private void Shoot(float dt, AIContext ctx)
        {
            ITargetView t = _focus.Who;
            _reactIn -= dt;
            if (SeesTarget) _warmup = MathF.Max(0, _warmup - dt * 0.7f);
            if (_reactIn > 0 || t == null || !t.Alive || t.Safe) return;
            _nextShot -= dt;
            // Entrincheirado, abaixa entre as rajadas e levanta para a próxima.
            if (_dug) Crouched = _burstLeft <= 0 && _nextShot > 0.3f;
            if (_nextShot > 0) return;
            if (ctx.Friendly && _burstLeft > 0 && Blocked(t, ctx)) _burstLeft = 0;
            if (_burstLeft <= 0)
            {
                if (!(SeesTarget || Suppresses(ctx))) { _nextShot = 0.25f; return; }
                if (Def.Roams && Blocked(t, ctx)) { _nextShot = 0.2f; if (Arrived) _strafeIn = 0; return; }
                _burstLeft = ctx.Rng.Int(Def.Burst[0], Def.Burst[1]);
            }
            // Sem ver o adversário, atira onde ele sumiu.
            bool blind = Doctrine != null && !SeesTarget;
            Vec3 spot = blind ? LastSeen : t.Pos, from = Muzzle(), line = new Vec3(spot.X, spot.Y + (t.Crouched && !blind ? 0.72f : 1.18f), spot.Z) - from;
            float d = line.Length;
            if (d == 0) d = 1;
            float dx = line.X / d, dy = line.Y / d, dz = line.Z / d, moving = blind ? 5 : Mathx.Hypot(t.Vel.X, t.Vel.Z);
            float err = Def.AimError / ctx.Level.Difficulty.Accuracy * (1 + _warmup * 1.6f + moving * 0.16f + (Speed > 1 ? 0.5f : 0)) * Mathx.Pi / 180;
            // Desvio em dois eixos perpendiculares à linha de tiro.
            float h = Mathx.Hypot(dx, dz);
            if (h == 0) h = 1;
            float rx = -dz / h, rz = dx / h, ex = ctx.Rng.Gauss() * err * 0.62f, ey = ctx.Rng.Gauss() * err * 0.62f;
            dx += rx * ex - dx / h * dy * ey; dz += rz * ex - dz / h * dy * ey; dy += h * ey;
            float l = Mathx.Hypot(dx, dy, dz), max = Def.SightRange * 1.6f;
            var dir = new Vec3(dx / l, dy / l, dz / l);
            bool got = ctx.Shoot(from, dir, max, Team == 0 ? G.PlayerShot : G.EnemyShot, out RayHit hit, this);
            float dist = got ? hit.Dist : max;
            Vec3 to = from + dir * dist;
            bool foe = hit.Tag.Kind == HitKind.Enemy, struck = got && (foe || hit.Tag.Kind == HitKind.Player);
            Vec3? stop = ctx.Deflect(from, dir, dist, this);
            ctx.Emit(new EnemyShot { Id = Id, From = from, To = stop ?? to, Hit = struck || stop != null, Quiet = Def.Quiet > 0 });
            if (stop == null && struck) ctx.Hurt(hit.Tag.EnemyId, Def.Damage * (1 - hit.Lost) * (d > 25 && Def.Kind != EnemyKind.Marksman ? 0.7f : 1) * (foe && hit.Tag.Head ? ShieldRules.HeadBonus : 1), hit.Tag.Head, from, to, dir, this);
            else if (stop == null && got) ctx.Emit(new Impact { P = to, N = hit.Normal, Surface = hit.Tag.Surface, Prop = hit.Tag.Prop });
            ctx.Heard(this);
            Firing = 0.12f;
            _burstLeft--; _fired++;
            _nextShot = _burstLeft > 0 ? Def.ShotInterval : ctx.Rng.Range(Def.BurstPause[0], Def.BurstPause[1]);
        }

        public Vec3 Muzzle()
        {
            float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw);
            // Perto do ombro direito, um pouco à frente do corpo.
            return new Vec3(_pos.X - s * 0.35f + c * 0.14f, EyeY - 0.17f, _pos.Z - c * 0.35f - s * 0.14f);
        }

        private static Vec3? RandomNear(Vec3 p, float r, AIContext ctx)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = ctx.Rng.Range(0, Mathx.Pi * 2), k = ctx.Rng.Range(2, r);
                int n = ctx.Nav.Nearest(p.X + MathF.Cos(a) * k, p.Y, p.Z + MathF.Sin(a) * k, 1f);
                if (n >= 0) return ctx.Nav.Point(n);
            }
            return null;
        }

        private void Go(Vec3 p, AIContext ctx, Func<int, bool> avoid = null, float toll = 6)
        {
            // No meio do pulo, a rota nova sai de onde ele vai pisar.
            ctx.Nav.FindPath(Climbing ? _hopTo : _pos, p, _path, avoid, toll);
            _pathI = 1; _hopSeen = -1;
        }
        private float PathLength()
        {
            float len = 0;
            for (int i = 1; i < _path.Count; i++) len += Vec3.Flat(_path[i], _path[i - 1]);
            return len;
        }
        private bool Arrived => _pathI >= _path.Count;

        /// <summary>No começo de um trecho de pulo, larga o passo e vence o obstáculo. Verdadeiro enquanto durar.</summary>
        private bool Climb(float dt, AIContext ctx)
        {
            if (!Climbing)
            {
                if (Stunned > 0 || _lobbing != null || _pathI < 1 || _pathI >= _path.Count || _hopSeen == _pathI) return false;
                _hopSeen = _pathI; Vec3 to = _path[_pathI];
                if (Vec3.Flat(_pos, to) > 3.2f || !ctx.Nav.Hops(_path[_pathI - 1], to, out _hopTop)) return false;
                Climbing = true; _hopFrom = _pos; _hopTo = to; _hopK = 0; _hopTime = VaultRules.Seconds(_hopTop - _pos.Y);
                ctx.Emit(new Vault { Id = Id, P = _pos, Seconds = _hopTime });
            }
            _hopK = MathF.Min(1, _hopK + dt / _hopTime);
            _pos = VaultRules.At(_hopFrom, _hopTo, _hopTop, _hopK);
            float dx = _hopTo.X - _hopFrom.X, dz = _hopTo.Z - _hopFrom.Z, l = Mathx.Hypot(dx, dz);
            if (l > 0) { _dirX = dx / l; _dirZ = dz / l; Yaw += Mathx.WrapAngle(MathF.Atan2(-dx, -dz) - Yaw) * MathF.Min(1, dt * 12); }
            _turn = 0; Crouched = true; Speed = MathF.Min(Def.WalkSpeed, l / _hopTime);
            if (_hopK >= 1) { Climbing = Crouched = false; if (_pathI < _path.Count && Vec3.Flat(_path[_pathI], _pos) < 0.05f) _pathI++; }
            return true;
        }

        private void Walk(float dt, AIContext ctx)
        {
            if (Climb(dt, ctx)) return;
            bool going = _pathI < _path.Count, flee = Fleeing > 0;
            Vec3 wp = going ? _path[_pathI] : default;
            bool creep = Roving && !_hunter && !SeesTarget && FlatSq(_pos, LastSeen) < Creep * Creep;
            bool run = _loot != null || (State == AIState.Chase && !creep) || (State == AIState.Attack && !Crouched) || (State == AIState.Patrol && (_calledFor > 0 || (Orders != null && Orders.Run)));
            float max = flee ? Def.RunSpeed * 1.1f : State == AIState.Attack ? Def.RunSpeed * 0.62f : run ? Def.RunSpeed : State == AIState.Search ? Def.WalkSpeed * 1.4f : Def.WalkSpeed;
            float dx = 0, dz = 0, want = 0;
            if (going)
            {
                dx = wp.X - _pos.X; dz = wp.Z - _pos.Z;
                float d = Mathx.Hypot(dx, dz);
                // Antes da quina já mira o próximo trecho, se der para cortar caminho em linha reta.
                if (d < 0.18f || (_pathI + 1 < _path.Count && d < 0.8f && Speed > 1 && ctx.Nav.Free(_pos, _path[_pathI + 1]))) { _pathI++; dx = _dirX; dz = _dirZ; want = max; }
                else { dx /= d; dz /= d; want = max; if (State != AIState.Attack) Crouched = false; }
            }
            // Espera a porta abrir antes de passar.
            if (want > 0 && ctx.Waits(_pos, dx, dz)) want = 0;
            if (want > 0)
            {
                // Troca de rumo leva tempo e custa velocidade, tanto mais quanto mais rápido se corre.
                float along = Speed > 0.4f ? dx * _dirX + dz * _dirZ : 1;
                want *= 0.4f + 0.6f * MathF.Max(0, along);
                float k = Speed > 0.4f ? 1 - MathF.Exp(-dt * 11) : 1;
                _dirX += (dx - _dirX) * k; _dirZ += (dz - _dirZ) * k;
                float l = Mathx.Hypot(_dirX, _dirZ);
                if (l == 0) l = 1;
                _dirX /= l; _dirZ /= l;
            }
            // Arranca em cerca de meio segundo e freia um pouco mais rápido.
            Speed = want > Speed ? MathF.Min(want, Speed + dt * 9) : MathF.Max(want, Speed - dt * 14);
            // Rotação: encara o jogador em combate, senão a direção do passo.
            float face = Yaw;
            if (Stunned > 0) face = Yaw;
            else if (_lobbing != null) face = Face(_pos, _lobbing.Value.At);
            else if (flee && want > 0) face = MathF.Atan2(-dx, -dz);
            else if (State == AIState.Attack || State == AIState.Alert || (Def.HoldsPosition && State == AIState.Chase)) face = Face(_pos, LastSeen);
            else if (want > 0) face = MathF.Atan2(-dx, -dz);
            else if (State == AIState.Patrol && Orders != null && Orders.Look != null) face = Face(_pos, Orders.Look.Value);
            else if (State == AIState.Search) face = Yaw + MathF.Sin(_stateTime * 1.4f) * 0.03f;
            float a = Mathx.WrapAngle(face - Yaw);
            // O giro acelera e freia: começa macio e assenta sem tranco.
            float spin = Mathx.Clamp(a * (State == AIState.Attack ? 12 : 8), -9, 9), jerk = dt * 70;
            _turn += Mathx.Clamp(spin - _turn, -jerk, jerk);
            Yaw += _turn * dt;
            float pitch = Stunned > 0 ? -0.55f : State == AIState.Attack && !flee ? MathF.Atan2(LastSeen.Y + 1.2f - (EyeY - 0.17f), MathF.Max(1, Vec3.Flat(LastSeen, _pos))) : 0;
            AimPitch += (pitch - AimPitch) * MathF.Min(1, dt * 8);

            if (want > 0 && going)
            {
                float step = Speed * Climate.Pace(_ground) * dt, d = Vec3.Flat(wp, _pos), sx = _pos.X + _dirX * step, sz = _pos.Z + _dirZ * step;
                // Curva aberta onde há piso; no aperto, direto ao ponto.
                if (d > step + 0.3f && ctx.Nav.Walkable(sx, _pos.Y, sz)) { _pos.X = sx; _pos.Z = sz; }
                else
                {
                    // Já em cima do ponto não há para onde andar (na web, 0/0 vira NaN só se o passo também for zero).
                    float k = d > 0 ? MathF.Min(1, step / d) : 1, t = MathF.Min(1, dt * 18);
                    _pos.X += (wp.X - _pos.X) * k;
                    _pos.Z += (wp.Z - _pos.Z) * k;
                    if (d > 0.05f) { _dirX += ((wp.X - _pos.X) / d - _dirX) * t; _dirZ += ((wp.Z - _pos.Z) / d - _dirZ) * t; }
                }
                _stepDist += step;
                float reach = Mathx.Hypot(_dirX, _dirZ);
                if (reach > 0.1f) _tread.Walk(ctx.Phys, _pos, _dirX / reach, _dirZ / reach, step, Speed, ctx.Emit);
                if (_stepDist > (Speed > 3 ? 2.3f : 1.5f)) { _stepDist = 0; _ground = PhysicsRules.Under(ctx.Phys, _pos); ctx.Emit(new Footstep { P = _pos, Surface = _ground, Loud = Def.Kind == EnemyKind.Heavy ? 1 : Speed > 3 ? 0.7f : 0.35f }); }
                Avoid(dt, ctx);
            }
            else if (Speed > 0.05f)
            {
                // Sem destino, ainda dá os últimos passos em vez de travar no lugar.
                float x = _pos.X + _dirX * Speed * dt, z = _pos.Z + _dirZ * Speed * dt;
                if (ctx.Nav.Walkable(x, _pos.Y, z) && !ctx.Waits(_pos, _dirX, _dirZ)) { _pos.X = x; _pos.Z = z; } else Speed = 0;
            }
            if (Floor(ctx, out float y)) _pos.Y += (y - _pos.Y) * MathF.Min(1, dt * 14);
        }

        /// <summary>Chão sob os pés. Objeto solto não conta: o bot passa por ele, e sem isto uma lixeira caída o levantava para fora da malha.</summary>
        private bool Floor(AIContext ctx, out float y)
        {
            var phys = ctx.Phys;
            var from = new Vec3(_pos.X, _pos.Y + 0.6f, _pos.Z);
            float left = 1.6f;
            // Embaixo do solto o raio recomeça dentro dele e, sem ser maciço, o atravessa.
            for (bool solid = true; left > 0 && phys.Raycast(from, Down, left, G.Solid, out RayHit hit, solid); solid = false)
            {
                // Raspando na quina de um sólido o raio nasce dentro dele e não diz onde é o chão: vale a altura da malha.
                if (solid && hit.Dist < 0.001f)
                {
                    int n = ctx.Nav.Nearest(_pos, 0.5f);
                    y = n >= 0 ? ctx.Nav.Point(n).Y : _pos.Y;
                    return n >= 0;
                }
                y = from.Y - hit.Dist;
                if (hit.Tag.Prop < 0 || !phys.Loose(hit.Tag.Prop).Valid) return true;
                left -= hit.Dist + 0.01f; from.Y = y - 0.01f;
            }
            y = 0;
            return false;
        }

        /// <summary>Afasta de aliados, mas só para pontos caminháveis.</summary>
        private void Avoid(float dt, AIContext ctx)
        {
            foreach (Enemy o in ctx.Others)
            {
                if (o == this || !o.Alive) continue;
                float dx = _pos.X - o._pos.X, dz = _pos.Z - o._pos.Z, d = Mathx.Hypot(dx, dz);
                if (d > 0.9f || d < 1e-3f || MathF.Abs(_pos.Y - o._pos.Y) > 1) continue;
                // Lado fixo por id evita empate de frente em corredor.
                float push = (0.9f - d) / d * MathF.Min(1, dt * 6), side = Id > o.Id ? 0.6f : -0.6f;
                float nx = _pos.X + (dx - dz * side) * push, nz = _pos.Z + (dz + dx * side) * push;
                if (!ctx.Nav.Walkable(nx, _pos.Y, nz)) { _stuck += dt; continue; }
                _pos.X = nx; _pos.Z = nz;
            }
            if (_stuck > 1.5f) { _stuck = 0; _repath = 0; }
        }

        /// <summary>Cópia de rede: a IA roda no servidor e aqui só chega o resultado.</summary>
        public void Mirror(in EnemyMirror o)
        {
            _pos = o.Pos;
            Yaw = o.Yaw; AimPitch = o.Pitch; State = o.State; Crouched = o.Crouched; Reel = o.Reel; Held = o.Held; Gear = o.Gear;
            _focus.Who = Viewer.One; _focus.Seen = o.Seen; _focus.Awareness = o.Aware;
            Sync();
            _vel = new Vec3(o.Vx, 0, o.Vz);
        }
        /// <summary>Entre dois avisos do servidor, segue na última velocidade conhecida.</summary>
        public void Coast(float dt)
        {
            Vec3 v = _vel;
            _pos.X += v.X * dt; _pos.Z += v.Z * dt;
            Firing = MathF.Max(0, Firing - dt);
            Sync();
            _vel = v;
        }

        /// <summary>Leva o corpo físico até Pos e mede a velocidade; sem dt, ela zera.</summary>
        public void Sync(float dt = 0)
        {
            _vel = dt > 0 ? new Vec3((_pos.X - _lastX) / dt, 0, (_pos.Z - _lastZ) / dt) : Vec3.Zero;
            _lastX = _pos.X; _lastZ = _pos.Z;
            _phys.SetCharacter(Body, _pos, Def.Height - Drop, Def.HeadY - Drop);
        }
    }
}
