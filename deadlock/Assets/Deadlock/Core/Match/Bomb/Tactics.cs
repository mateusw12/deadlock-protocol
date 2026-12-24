using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Um bot em campo e o lugar dele na partida.</summary>
    public readonly struct Bot
    {
        public readonly int Id, Team; public readonly Enemy Body;
        public Bot(int id, int team, Enemy body) { Id = id; Team = team; Body = body; }
    }

    /// <summary>O que cada bot faz pelo objetivo. Combate, mira e abrigo continuam com o próprio bot.</summary>
    public sealed class Tactics
    {
        private sealed class Task : Orders { public Vec3 At; }
        /// <summary>
        /// Onde esperar, por onde passar (nulo depois de passar) e aonde chegar. Com estratégia, Stage é onde o time se reúne antes de entrar (nulo depois),
        /// e Door, a entrada que ele usa ou vigia; Hide, como se esconde depois de plantar.
        /// </summary>
        private sealed class Scheme { public Vec3 Wait, Spot, Door; public Vec3? Via, Stage; public float Delay; public HideMode Hide; }
        /// <summary>Os dois caminhos até um ponto: a metade de cada um, para separar o time, a entrada que ele usa e o último lugar fora da vista de quem está lá dentro.</summary>
        private sealed class Approach { public Vec3[] Halves, Doors, Stages; }
        /// <summary>Ponto que um defensor guarda.</summary>
        private sealed class Watch { public int Id; public Site Site; public Vec3 Spot, Look; public float Until; public HideMode Hide; }

        private static readonly Site[] BothSites = { Site.A, Site.B };
        private static Site Other(Site s) => s == Site.A ? Site.B : Site.A;
        /// <summary>Segundos entre duas revisões das ordens.</summary>
        private const float ReviewEvery = 0.25f;
        /// <summary>Ritmo do ataque: segundos de rodada até entrar, da investida à espera longa.</summary>
        private static readonly float[] Paces = { 3, 11, 16, 22 };
        /// <summary>Espera máxima da defesa para retomar o ponto junta.</summary>
        private const float RegroupMax = 22;
        /// <summary>
        /// Atraso de cada um ao sair, em segundos, por dificuldade. Cinco juntos passariam por cima de qualquer defesa, tanto mais quanto pior a pontaria dela:
        /// por isso entram espalhados.
        /// </summary>
        private static readonly float[] Stagger = { 18, 11, 2, 2 };
        /// <summary>Chance de o ataque ler a defesa e entrar inteiro pelo lado fraco. Com pontaria boa, quem espera leva vantagem, e isto a compensa.</summary>
        private static readonly double[] Read = { 0, 0, 0.8, 1 };
        /// <summary>Quem leva a bomba espera tanto tempo sem ninguém do time ver adversário, mas não mais que o limite.</summary>
        private const float ClearFor = 1.5f, ClearMax = 9;
        /// <summary>Quem corre para o objetivo só para por adversário mais perto que isto; quem abre caminho, por um pouco mais longe.</summary>
        private const float Driven = 14, Escort = 26;
        /// <summary>Com este tempo de rodada, o ataque entra do jeito que estiver.</summary>
        private const float Hurry = 45;
        /// <summary>Com a bomba na mão do jogador, a esta distância o ponto escolhido fica claro.</summary>
        private const float Lead = 20;
        /// <summary>Perto do ponto: adversário visto aqui chama reforço.</summary>
        private const float AlarmRange = 26;
        /// <summary>Segundos sem notícia até a defesa voltar a se dividir.</summary>
        private const float Calm = 12;
        /// <summary>Distâncias em que as granadas de entrada saem: nem do outro lado do mapa, nem em cima do ponto.</summary>
        private const float EntryMin = 9, EntryMax = 24;
        /// <summary>Quanto pesa, na escolha do esconderijo, ser visto de todos os lados.</summary>
        private const float ExposedCost = 24;
        /// <summary>Espera máxima pelo time na reunião e, reunido, até as granadas fazerem efeito.</summary>
        private const float GatherMax = 9, Pop = 1.7f;
        private const float Never = float.PositiveInfinity;

        private readonly MatchWorld _w;
        private readonly BombMatch _m;
        private readonly Arena _arena;
        private readonly BotSkill _skill;
        private readonly Dictionary<int, Task> _tasks = new Dictionary<int, Task>();
        private readonly Dictionary<int, Scheme> _plans = new Dictionary<int, Scheme>();
        private readonly BySide<BySite<Approach>> _ways;
        private readonly BySite<List<Vec3>> _area, _floor;
        private readonly BySite<Vec3> _mid;
        private Vec3? _refuge;
        /// <summary>Ponto que o ataque escolheu.</summary>
        private Site _target = Site.A;
        /// <summary>Na ordem em que foram postos, como o Map da web: os sorteios de alerta seguem esta ordem.</summary>
        private readonly List<Watch> _posts = new List<Watch>();
        /// <summary>Último alarme de cada ponto, por (int)Site.</summary>
        private readonly float[] _alarm = { 0, -99, -99 };
        /// <summary>Quem deixa o ponto calmo para ajudar no outro, e quando sai.</summary>
        private readonly Dictionary<int, float> _shift = new Dictionary<int, float>();
        private float _clock, _next, _started, _goAt, _contactAt, _pushedAt;
        private bool _pushing, _planted;
        /// <summary>Quando o primeiro chegou à reunião e quando o time entra.</summary>
        private float _gathered = Never, _entered = Never;
        /// <summary>Corpo de quem leva a bomba, informado por quem conhece os lugares.</summary>
        public ITargetView Carrier;

        // Reaproveitados a cada revisão.
        private readonly List<Bot> _attack = new List<Bot>(), _defense = new List<Bot>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<Vec3> _taken = new List<Vec3>(), _threats = new List<Vec3>();
        private readonly Orders _idle = new Orders();
        private static readonly Vec3[] NoSpots = Array.Empty<Vec3>();

        public Tactics(MatchWorld w, BombMatch m, Arena arena, BotSkill skill)
        {
            _w = w; _m = m; _arena = arena; _skill = skill;
            NavGrid nav = w.Nav;
            BySite<Area> sites = arena.Sites;
            // Longe da borda: quem para um pouco antes do lugar ainda está dentro do ponto.
            _floor = new BySite<List<Vec3>>(ArenaRules.FloorOf(nav, ArenaRules.Grow(sites.A, -1)), ArenaRules.FloorOf(nav, ArenaRules.Grow(sites.B, -1)));
            _mid = new BySite<Vec3>(ArenaRules.Middle(nav, sites.A), ArenaRules.Middle(nav, sites.B));
            _area = new BySite<List<Vec3>>(Around(_mid.A), Around(_mid.B));
            _ways = new BySide<BySite<Approach>>(new BySite<Approach>(Way(Side.Attack, Site.A), Way(Side.Attack, Site.B)), new BySite<Approach>(Way(Side.Defense, Site.A), Way(Side.Defense, Site.B)));
        }
        private List<Vec3> Around(Vec3 c)
        {
            var list = new List<Vec3>();
            foreach (int n in _w.Nav.Open) { Vec3 p = _w.Nav.Point(n); if (Vec3.Flat(p, c) < 15 && MathF.Abs(p.Y - c.Y) < 1.5f) list.Add(p); }
            return list;
        }
        private Approach Way(Side side, Site site)
        {
            (List<Vec3> first, List<Vec3> second) = ArenaRules.Routes(_w.Nav, _arena.Bases[side], _arena.Sites[site]);
            var paths = new List<List<Vec3>>();
            if (first.Count > 0) paths.Add(first);
            if (second.Count > 0) paths.Add(second);
            Vec3 mid = _mid[site];
            List<Vec3> inner = _area[site].FindAll(p => Vec3.Flat(p, mid) < 9), watch = new List<Vec3>();
            int every = Math.Max(1, (inner.Count + 15) / 16);
            for (int i = 0; i < inner.Count; i += every) watch.Add(inner[i]);
            Vec3 Stage(List<Vec3> p)
            {
                for (int i = p.Count - 1; i > p.Count / 2f; i--) if (Vec3.Flat(p[i], mid) > EntryMin && !watch.Exists(o => Sees(o, p[i]))) return p[i];
                return p[p.Count / 2];
            }
            return new Approach { Halves = paths.ConvertAll(p => p[p.Count / 2]).ToArray(), Doors = paths.ConvertAll(p => p[Math.Max(0, p.Count - 16)]).ToArray(), Stages = paths.ConvertAll(Stage).ToArray() };
        }

        private bool Sees(Vec3 a, Vec3 b) => _w.Phys.Clear(new Vec3(a.X, a.Y + 1.5f, a.Z), new Vec3(b.X, b.Y + 1.3f, b.Z), G.Sight);

        private Doctrine Doctrine => _w.Level.Difficulty.Doctrine is Doctrine d && d.Team ? d : null;
        /// <summary>Cerco: entra por dois lados com a arma apontada, cega a porta vigiada e luta de esconderijos.</summary>
        private bool Siege => Doctrine != null && Doctrine.Siege;

        /// <summary>Granadas para tomar um lugar: a luz cega quem o guarda e a fumaça fecha as portas por onde chega ajuda.</summary>
        private void Entry(Bot b, Vec3 at, Vec3[] doors, List<Lob> lobs)
        {
            float d = Vec3.Flat(b.Body.Pos, at);
            if (Doctrine == null || d < EntryMin || d > EntryMax) return;
            lobs.Add(new Lob(GrenadeId.Flash, at));
            foreach (Vec3 p in doors) lobs.Add(new Lob(GrenadeId.Smoke, p));
        }
        private List<Lob> Entry(Bot b, Vec3 at, Vec3[] doors)
        {
            if (Doctrine == null) return null;
            var lobs = new List<Lob>();
            Entry(b, at, doors, lobs);
            return lobs;
        }

        private void Split(List<Bot> bots)
        {
            _attack.Clear(); _defense.Clear();
            foreach (Bot b in bots) (b.Team == _m.Attacker ? _attack : _defense).Add(b);
        }

        /// <summary>Sorteia o plano da rodada para os dois lados.</summary>
        public void Plan(List<Bot> bots)
        {
            Rng rng = _w.Rng;
            Split(bots);
            _tasks.Clear(); _plans.Clear(); _posts.Clear(); _shift.Clear();
            _alarm[(int)Site.A] = _alarm[(int)Site.B] = -99;
            _pushing = _planted = false;
            _clock = _next = _started = 0;
            _gathered = _entered = Never;
            // Dois defensores em cada ponto; o quinto reforça um deles. Os melhores atacantes escolhem quase sempre o outro.
            Site extra = rng.Pick(BothSites);
            bool smart = rng.Next() < Read[(int)_skill];
            _target = smart ? Other(extra) : rng.Pick(BothSites);
            _goAt = rng.Pick(Paces);
            Approach way = _ways.Attack[_target];
            bool regroup = Doctrine != null && Doctrine.Regroup, split = way.Halves.Length > 1 && (Siege || (!smart && rng.Next() < 0.5));
            int main = rng.Int(0, way.Halves.Length - 1);
            var spots = new List<Vec3>();
            for (int i = 0; i < _attack.Count; i++)
            {
                Bot b = _attack[i];
                // Dividido, dois vão pelo outro caminho; a bomba segue com o grupo maior.
                bool minor = split && _attack.Count > 3 && i % 2 == 1 && !Carries(b.Id);
                int k = minor ? (main + 1) % way.Halves.Length : main;
                Vec3 spot = Pick(_area[_target], _mid[_target], 3, 11, null, spots);
                spots.Add(spot);
                _plans[b.Id] = new Scheme { Wait = b.Body.Pos, Via = way.Halves[k], Spot = spot, Delay = rng.Range(0, Stagger[(int)_skill]), Stage = regroup ? way.Stages[k] : (Vec3?)null, Door = way.Doors[k] };
            }
            bool reverse = rng.Int(0, 1) == 1;
            for (int i = 0; i < _defense.Count; i++) Post(_defense[reverse ? _defense.Count - 1 - i : i].Id, i == 4 ? extra : BothSites[i % 2]);
        }

        /// <summary>Começou a valer: todos saem da base.</summary>
        public void Go(List<Bot> bots)
        {
            _started = _clock;
            Review(bots);
            foreach (Bot b in bots) b.Body.Reroute();
        }

        public Vec3? Goal(Enemy e, Bot bot) => _tasks.TryGetValue(bot.Id, out Task t) && !t.Hold && Vec3.Flat(e.Pos, t.At) > 0.6f ? t.At : (Vec3?)null;

        public void Update(float dt, List<Bot> bots)
        {
            _clock += dt;
            if (_m.Phase != Phase.Live && _m.Phase != Phase.Planted) { Rest(bots); return; }
            if (_clock >= _next) { _next = _clock + ReviewEvery; Review(bots); }
            Act(bots);
        }

        /// <summary>Fora da ação ninguém recebe ordem de andar.</summary>
        private void Rest(List<Bot> bots)
        {
            _tasks.Clear();
            _idle.Focus = _m.Phase == Phase.Buy;
            foreach (Bot b in bots) b.Body.Orders = _idle;
        }

        private bool Carries(int id) => _m.Bomb.State == BombState.Carried && _m.Bomb.By == id;

        /// <summary>Recolher, plantar e desarmar, a cada passo.</summary>
        private void Act(List<Bot> bots)
        {
            foreach (Bot b in bots)
            {
                Enemy body = b.Body;
                Bomb bomb = _m.Bomb;
                Vec3 pos = body.Pos;
                bool mine = b.Team == _m.Attacker, calm = body.State == AIState.Patrol && body.Stunned <= 0;
                if (mine && bomb.State == BombState.Dropped && MathF.Abs(bomb.At.Y - pos.Y) < 1) _m.Pickup(b.Id, Vec3.Flat(pos, bomb.At));
                if (!_tasks.TryGetValue(b.Id, out Task t)) continue;
                if (mine && Carries(b.Id))
                {
                    Site site = ArenaRules.SiteAt(_arena, pos);
                    t.Hold = calm && _pushing && site != Site.None && Vec3.Flat(pos, t.At) < 0.8f;
                    _m.Plant(b.Id, site, pos, t.Hold && body.Speed < 0.2f);
                }
                else if (!mine && bomb.State == BombState.Planted)
                {
                    float d = Vec3.Flat(pos, bomb.At);
                    bool first = Defuser(bots) == b.Id;
                    t.Hold = first && calm && d < BombRules.DefuseRange - 0.3f;
                    if (first) _m.Defuse(b.Id, d, t.Hold && body.Speed < 0.2f);
                }
            }
        }

        /// <summary>Quem desarma, ou -1: já está nisso ou termina primeiro, somando corrida e desarme; quem tem kit compensa vir de mais longe.</summary>
        private int Defuser(List<Bot> bots)
        {
            if (_m.Bomb.State != BombState.Planted) return -1;
            BombAction? now = _m.Action;
            if (now != null)
            {
                foreach (Bot b in bots) if (b.Id == now.Value.By && b.Team != _m.Attacker) return b.Id;
                // O jogador já está nisso: os bots dão cobertura.
                return -1;
            }
            int best = -1;
            float least = 0;
            foreach (Bot b in bots)
            {
                if (b.Team == _m.Attacker) continue;
                float needs = Travel(b, _m.Bomb.At) + _m.DefuseTime(b.Id);
                if (best < 0 || needs < least) { best = b.Id; least = needs; }
            }
            return best;
        }
        /// <summary>Segundos de corrida, com folga para as curvas.</summary>
        private static float Travel(Bot b, Vec3 at) => Vec3.Flat(b.Body.Pos, at) * 1.3f / b.Body.Def.RunSpeed;

        private void Review(List<Bot> bots)
        {
            Split(bots);
            if (_m.Phase == Phase.Planted && !_planted) OnPlant();
            if (_planted) { Guard(); Retake(); return; }
            Advance();
            Defend();
        }

        private void Order(Bot b, Vec3 at, Task t)
        {
            bool had = _tasks.TryGetValue(b.Id, out Task old);
            t.At = at;
            t.Hold = had && old.Hold;
            _tasks[b.Id] = t;
            b.Body.Orders = t;
            if (!had || Vec3.Flat(old.At, at) > 1) b.Body.Reroute();
        }

        /// <summary>Ataque antes de plantar: reúne, entra junto, busca a bomba caída.</summary>
        private void Advance()
        {
            List<Bot> bots = _attack;
            Bomb bomb = _m.Bomb;
            if (bomb.State == BombState.Dropped)
            {
                int first = -1;
                float least = 0;
                foreach (Bot b in bots) { float d = Vec3.Flat(b.Body.Pos, bomb.At); if (first < 0 || d < least) { first = b.Id; least = d; } }
                foreach (Bot b in bots) Order(b, b.Id == first ? bomb.At : _plans[b.Id].Spot, new Task { Run = true, Focus = true, Assault = Siege, Far = b.Id == first ? Driven : Escort });
                return;
            }
            if (Carrier != null && !bots.Exists(b => b.Body == Carrier)) Follow(Carrier);
            if (!_pushing && (_clock - _started > _goAt || _m.Left < Hurry)) { _pushing = true; _pushedAt = _contactAt = _clock; }
            foreach (Bot b in bots) if (b.Body.SeesTarget) { _contactAt = _clock; break; }
            if (_pushing) Gather();
            bool late = _m.Left < Hurry / 2;
            Vec3 mid = _mid[_target];
            Vec3[] look = _ways.Defense[_target].Doors;
            foreach (Bot b in bots)
            {
                Scheme p = _plans[b.Id];
                if (!_pushing || (_clock - _pushedAt < p.Delay && !late)) { Order(b, p.Wait, new Task { Focus = true, Look = p.Via }); continue; }
                if (p.Via != null && Vec3.Flat(b.Body.Pos, p.Via.Value) < 3) p.Via = null;
                if (p.Via != null && !late) { Order(b, p.Via.Value, new Task { Run = true, Focus = true, Assault = Siege, Far = Escort }); continue; }
                if (p.Stage != null && !late)
                {
                    if (_clock < _entered) { Order(b, p.Stage.Value, new Task { Run = true, Focus = true, Assault = Siege, Far = Escort, Look = p.Door, Lobs = _entered < Never ? Entry(b, p.Door, look) : null }); continue; }
                    p.Stage = null;
                }
                if (!Carries(b.Id))
                {
                    List<Lob> lobs = null;
                    if (Doctrine != null) { lobs = new List<Lob>(); if (Siege) Entry(b, p.Door, NoSpots, lobs); Entry(b, mid, look, lobs); }
                    Order(b, p.Spot, new Task { Run = true, Focus = true, Assault = Siege, Far = Escort, Look = look[b.Id % look.Length], Lobs = lobs });
                    continue;
                }
                // Quem leva a bomba para no meio do caminho até os outros abrirem espaço.
                bool wait = !late && bots.Count > 1 && _clock - _contactAt < ClearFor && _clock - _pushedAt < ClearMax;
                Order(b, wait ? b.Body.Pos : PlantSpot(b), new Task { Run = true, Focus = true, Assault = Siege, Far = wait ? Never : late ? 6 : Driven, Look = mid });
            }
        }

        /// <summary>Reunido o time, ou esgotada a espera, marca a hora de entrar. Contato antes disso adianta a entrada.</summary>
        private void Gather()
        {
            if (_entered < Never) return;
            int there = 0;
            foreach (Bot b in _attack) { Scheme p = _plans[b.Id]; if (p.Stage != null && p.Via == null && Vec3.Flat(b.Body.Pos, p.Stage.Value) < 4) there++; }
            if (there > 0 && _gathered == Never) _gathered = _clock;
            if (there == _attack.Count || _clock - _gathered > GatherMax) _entered = _clock + Pop;
        }

        /// <summary>O jogador leva a bomba: o time entra com ele no ponto de que ele se aproximar.</summary>
        private void Follow(ITargetView lead)
        {
            Site site = Vec3.Flat(lead.Pos, _mid.A) < Lead ? Site.A : Vec3.Flat(lead.Pos, _mid.B) < Lead ? Site.B : Site.None;
            if (site == Site.None) return;
            if (!_pushing) { _pushing = true; _pushedAt = _contactAt = _clock; }
            bool moved = site != _target;
            var spots = new List<Vec3>();
            _target = site;
            foreach (Bot b in _attack)
            {
                Scheme p = _plans[b.Id];
                // Ninguém mais espera a vez nem dá a volta.
                p.Delay = 0; p.Via = p.Stage = null;
                if (moved) p.Spot = Pick(_area[site], _mid[site], 3, 11, null, spots);
                spots.Add(p.Spot);
            }
        }

        private Vec3 PlantSpot(Bot b) => _tasks.TryGetValue(b.Id, out Task old) && ArenaRules.SiteAt(_arena, old.At) == _target ? old.At : _w.Rng.Pick(_floor[_target]);

        private void OnPlant()
        {
            Bomb bomb = _m.Bomb;
            if (bomb.State != BombState.Planted) return;
            _planted = true;
            _pushing = false;
            _pushedAt = _clock;
            _target = bomb.Site;
            var spots = new List<Vec3>();
            List<Vec3> area = _area[bomb.Site];
            Approach way = _ways.Defense[bomb.Site];
            for (int i = 0; i < _attack.Count; i++)
            {
                Vec3 door = way.Doors[i % way.Doors.Length];
                HideMode hide = !Siege ? HideMode.None : i % 2 == 1 ? HideMode.Peek : HideMode.Low;
                Vec3 spot = hide != HideMode.None ? Nest(area, bomb.At, 4, 14, door, spots, hide) : Pick(area, bomb.At, 4, 12, bomb.At, spots);
                spots.Add(spot);
                _plans[_attack[i].Id] = new Scheme { Wait = spot, Spot = spot, Door = door, Hide = hide };
            }
            foreach (Bot b in _defense)
            {
                Vec3 spot = Pick(area, bomb.At, 2, 8, bomb.At, spots), meet = way.Halves[0];
                foreach (Vec3 q in way.Halves) if (Vec3.Flat(q, b.Body.Pos) < Vec3.Flat(meet, b.Body.Pos)) meet = q;
                spots.Add(spot);
                _plans[b.Id] = new Scheme { Wait = Near(meet, 3), Spot = spot };
            }
        }

        /// <summary>Ataque depois de plantar: vigia a bomba e corre até quem tenta desarmar.</summary>
        private void Guard()
        {
            Bomb bomb = _m.Bomb;
            BombAction? act = _m.Action;
            Vec3[] doors = _ways.Defense[_target].Doors;
            if (bomb.State != BombState.Planted) return;
            bool rush = act != null && act.Value.Kind == ActKind.Defuse;
            Lob[] lobs = rush && Doctrine != null ? new[] { new Lob(GrenadeId.Frag, bomb.At), new Lob(GrenadeId.Flash, bomb.At) } : null;
            foreach (Bot b in _attack)
            {
                Scheme p = _plans[b.Id];
                bool hides = p.Hide != HideMode.None, watch = hides ? p.Hide == HideMode.Low : b.Id % 2 == 1;
                Order(b, rush ? bomb.At : p.Spot, new Task { Run = true, Focus = true, Stay = !rush, Hide = rush ? HideMode.None : p.Hide, Look = rush || watch ? bomb.At : hides ? p.Door : doors[b.Id % doors.Length], Lobs = lobs });
            }
        }

        /// <summary>Defesa depois de plantada: junta quem sobrou, entra e desarma. Sem tempo para isso, vai embora.</summary>
        private void Retake()
        {
            List<Bot> bots = _defense;
            Bomb bomb = _m.Bomb;
            if (bomb.State != BombState.Planted) return;
            float left = _m.Left, work = 0, travel = 0;
            BombAction? act = _m.Action;
            int first = Defuser(bots);
            bool close = true;
            foreach (Bot b in bots)
            {
                if (b.Id == first) { work = _m.DefuseTime(first); travel = Travel(b, bomb.At); }
                close &= Vec3.Flat(b.Body.Pos, bomb.At) < 14 || Vec3.Flat(b.Body.Pos, _plans[b.Id].Wait) < 4;
            }
            if (!_pushing && (close || _clock - _pushedAt > RegroupMax || left < work + travel + 8)) _pushing = true;
            bool lost = !(act != null && act.Value.Kind == ActKind.Defuse) && left < work;
            Vec3[] doors = _ways.Attack[_target].Doors, on = { bomb.At };
            foreach (Bot b in bots)
            {
                Scheme p = _plans[b.Id];
                if (lost) Order(b, _refuge ??= ArenaRules.Middle(_w.Nav, _arena.Bases.Defense), new Task { Run = true });
                else if (!_pushing) Order(b, p.Wait, new Task { Run = true, Focus = true, Look = bomb.At });
                else Order(b, b.Id == first ? bomb.At : p.Spot, new Task { Run = true, Focus = true, Far = b.Id != first ? Never : left < work + travel + 3 ? 0 : Driven, Look = b.Id % 2 < doors.Length ? doors[b.Id % 2] : bomb.At, Lobs = Entry(b, bomb.At, on) });
            }
        }

        /// <summary>Defesa antes de plantar: segura os dois pontos e reforça o que for atacado.</summary>
        private void Defend()
        {
            foreach (Site s in BothSites)
            {
                _seen.Clear();
                bool bomb = false;
                foreach (Bot b in _defense)
                {
                    ITargetView t = b.Body.SeesTarget && b.Body.Awareness >= 1 ? b.Body.Target : null;
                    if (t != null && Vec3.Flat(t.Pos, _mid[s]) < AlarmRange) { _seen.Add(t.Id); bomb |= Carrier == t; }
                }
                if (_seen.Count >= 2 || bomb) Alert(s);
            }
            foreach (Bot b in _defense)
            {
                Watch p = PostOf(b.Id);
                Site hot = _clock - _alarm[(int)Site.A] < Calm ? Site.A : _clock - _alarm[(int)Site.B] < Calm ? Site.B : Site.None;
                if (hot != Site.None && _shift.TryGetValue(b.Id, out float leave) && _clock >= leave)
                {
                    _shift.Remove(b.Id);
                    Post(b.Id, hot);
                }
                else if (_clock > p.Until) Post(b.Id, p.Site);
                Watch now = PostOf(b.Id);
                Order(b, now.Spot, new Task { Run = hot == now.Site || _clock - _started < 12, Focus = true, Stay = true, Look = now.Look, Hide = hot == now.Site ? HideMode.None : now.Hide });
            }
        }

        /// <summary>Caiu um bot: se era da defesa, o ponto que ele guardava está sob ataque.</summary>
        public void Fell(int id)
        {
            Watch post = PostOf(id);
            if (post == null) return;
            _posts.Remove(post);
            if (_m.Phase == Phase.Live) Alert(post.Site);
        }

        /// <summary>Ponto sob ataque: chama quem guarda o outro.</summary>
        private void Alert(Site site)
        {
            if (_clock - _alarm[(int)site] > Calm) foreach (Watch p in _posts) if (p.Site == Other(site)) _shift[p.Id] = _clock + _w.Rng.Range(0.6f, 1.8f);
            _alarm[(int)site] = _clock;
        }

        private Watch PostOf(int id) { foreach (Watch p in _posts) if (p.Id == id) return p; return null; }

        /// <summary>Posto de guarda com vista para uma das entradas.</summary>
        private void Post(int id, Site site)
        {
            Rng rng = _w.Rng;
            Approach way = _ways.Attack[site];
            Vec3 look = rng.Pick(way.Doors);
            Watch old = null;
            bool peeks = false;
            _taken.Clear();
            foreach (Watch p in _posts)
            {
                if (p.Id == id) { old = p; continue; }
                _taken.Add(p.Spot);
                peeks |= p.Site == site && p.Hide == HideMode.Peek;
            }
            // Escondidos, um vigia a entrada e o próximo espera quem passar por ela.
            HideMode hide = !Siege ? HideMode.None : peeks ? HideMode.Low : HideMode.Peek;
            Vec3 spot = hide != HideMode.None ? Nest(_area[site], _mid[site], 1, 11, look, _taken, hide) : Pick(_area[site], _mid[site], 1, 8, look, _taken, way.Halves);
            if (old == null) _posts.Add(old = new Watch { Id = id });
            old.Site = site; old.Spot = spot; old.Look = look; old.Until = _clock + rng.Range(18, 32); old.Hide = hide;
        }

        private static bool Crowded(Vec3 p, List<Vec3> taken) { foreach (Vec3 q in taken) if (Vec3.Flat(p, q) < 3) return true; return false; }

        /// <summary>Lugar entre min e max metros de c, com vista para view, fora da vista de hidden e longe dos já ocupados.</summary>
        private Vec3 Pick(List<Vec3> from, Vec3 c, float min, float max, Vec3? view, List<Vec3> taken, Vec3[] hidden = null)
        {
            if (from.Count == 0) return c;
            Vec3 best = from[0];
            float top = float.NegativeInfinity;
            for (int i = 0; i < 40; i++)
            {
                Vec3 p = _w.Rng.Pick(from);
                float d = Vec3.Flat(p, c), s = _w.Rng.Range(0, 3) - (d < min || d > max ? 20 : 0) - (Crowded(p, taken) ? 8 : 0);
                if (view != null && Vec3.Flat(p, view.Value) > 5 && Sees(p, view.Value)) s += 10;
                if (hidden != null) foreach (Vec3 h in hidden) if (Sees(p, h)) { s -= 6; break; }
                if (s > top) { top = s; best = p; }
            }
            return best;
        }

        private Site SiteOf(Vec3 p) => Vec3.Flat(p, _mid.A) < Vec3.Flat(p, _mid.B) ? Site.A : Site.B;
        /// <summary>Quem está de pé em q vê a altura h em p.</summary>
        private bool Shows(Vec3 p, float h, Vec3 q) => _w.Phys.Clear(new Vec3(q.X, q.Y + 1.55f, q.Z), new Vec3(p.X, p.Y + h, p.Z), G.Sight);

        /// <summary>
        /// Esconderijo em volta de c. Peek: vê door por cima ou ao lado da cobertura, com o corpo protegido. Low: fora da vista de door, mas com tiro para c.
        /// </summary>
        private Vec3 Nest(List<Vec3> from, Vec3 c, float min, float max, Vec3 door, List<Vec3> taken, HideMode hide)
        {
            if (from.Count == 0) return c;
            Rng rng = _w.Rng;
            // De onde alguém pode aparecer: as entradas dos dois lados e uma volta em torno do ponto.
            Site site = SiteOf(c);
            _threats.Clear();
            _threats.AddRange(_ways.Attack[site].Doors);
            _threats.AddRange(_ways.Defense[site].Doors);
            for (int i = 0, k = 0; i < from.Count && k < 14; i += 5) if (Vec3.Flat(from[i], c) > 11) { _threats.Add(from[i]); k++; }
            Vec3 best = from[0], aim = hide == HideMode.Peek ? door : c;
            float top = float.NegativeInfinity;
            for (int i = 0; i < 60; i++)
            {
                Vec3 p = rng.Pick(from);
                float d = Vec3.Flat(p, c), s = rng.Range(0, 3) - (d < min || d > max ? 20 : 0) - (Crowded(p, taken) ? 8 : 0);
                // Nem com todos os bônus passaria do melhor: dispensa os raios.
                if (s + 24 <= top) continue;
                if (Shows(p, 1.55f, aim)) s += 10;
                if (!Shows(p, 1, aim)) s += 7;
                if (hide == HideMode.Low && !Shows(p, 1.55f, door)) s += 7;
                if (s <= top) continue;
                // Agachado no meio do salão não é esconderijo: conta quantos lados ainda o veem.
                int open = 0;
                foreach (Vec3 q in _threats) if (Shows(p, 0.7f, q)) open++;
                if (_threats.Count > 0) s -= ExposedCost * open / _threats.Count;
                if (s > top) { top = s; best = p; }
            }
            return best;
        }

        private Vec3 Near(Vec3 p, float r)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = _w.Rng.Range(0, Mathx.Pi * 2), k = r * (float)Math.Sqrt(_w.Rng.Next());
                int n = _w.Nav.Nearest(p.X + MathF.Cos(a) * k, p.Y, p.Z + MathF.Sin(a) * k, 1f, 1f);
                if (n >= 0) return _w.Nav.Point(n);
            }
            return p;
        }
    }
}
