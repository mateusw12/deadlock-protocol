using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using Deadlock.UI;
using UnityEngine;
using PlayMode = Deadlock.UI.PlayMode;
using Text = Deadlock.UI.Text;

namespace Deadlock.Game
{
    /// <summary>Traduz a simulação para os modelos da interface: HUD, loja, placar, avisos e fim de rodada.</summary>
    public sealed class HudFeed
    {
        private readonly MatchRun _run; private readonly HudView _hud; private readonly PlayMode _mode; private HudState _s; private readonly BuyVm _buy = new BuyVm(); private (int, int, int, int, Phase, bool, WeaponId, WeaponId, GearId, int, int) _bought; private float _scoresIn; private bool _tableOn, _ended, _turned; private readonly MapBlip[] _blips = new MapBlip[64]; private readonly AllyMark[] _allies = new AllyMark[32]; private readonly EyeMark[] _eyes = new EyeMark[16]; private readonly float[] _seen = new float[96];
        /// <summary>Abre a loja sozinha no começo da rodada.</summary>
        public bool AutoBuy = true; private bool _wantBuy;

        private Simulation Sim => _run.Sim; private BombPlay Play => _run.Sim.Bomb; private const int Human = BombPlayRules.Human;

        public HudFeed(MatchRun run)
        {
            _run = run; _hud = run.S.Ui.Hud; _mode = run.Setup.Mode; _s.Mode = _mode; _s.Blips = _blips; _s.Allies = _allies; _s.Eyes = _eyes; _buy.KillPrize = BombRules.KillPrize; _buy.AllyFine = BombRules.AllyFine;
        }

        public SquadId MySquad => Play != null ? Play.Rules.Squads[0] : Sim.Match != null ? Sim.Match.Board.SideOf(Me).Id : SquadId.Police;
        private Member Me => Sim.Match.Board.Members.First(m => m.Human);
        private string NameOf(int id) => TallyRules.NameOf(id, Play.Rules, Human);

        public void Begin()
        {
            _hud.Reset(); _hud.SetPlan(PlanPainter.Of(Sim.Level)); if (Play != null && Play.Arena != null) { _s.SiteA = Map.P(Play.Sites.A); _s.SiteB = Map.P(Play.Sites.B); }
            Refresh(true); _hud.SetBuy(_buy); _wantBuy = AutoBuy && Play != null;
        }

        // ---------------------------------------------------------------- eventos

        public void On(SimEvent ev)
        {
            switch (ev)
            {
                case EnemyHit e when e.By == Teams.PlayerId: { bool mate = _mode != PlayMode.FreeForAll && e.Id < Sim.Enemies.Count && Sim.Enemies[e.Id].Team == 0; _hud.HitMarker(e.Killed, e.Head, mate); if (mate && e.Killed) _hud.Note("Fogo amigo"); break; }
                // Queda vem do próprio lugar: não há direção para apontar.
                case PlayerHit e when Map.E(e.From) != Map.P(Sim.Player.Pos): _hud.Damage(Map.E(e.From)); break;
                case Shocked e: _hud.Shock(e.Strength); break;
                case Kill e: Killed(e); break;
                case Called e when e.By == Teams.PlayerId:
                    _s.CallAt = Map.E(e.P) + Vector3.up * (e.Foe >= 0 ? 2 : 0.4f); _s.CallFoe = e.Foe >= 0; _s.CallLeft = e.Foe >= 0 ? 4 : 8;
                    _hud.Note(e.Foe >= 0 ? "Inimigo marcado" : e.Crew == 0 ? "Ninguém livre por perto" : e.Crew == 1 ? "1 aliado a caminho" : e.Crew + " aliados a caminho"); break;
                case Pickup e when e.Index >= 0: _hud.Note(e.Kind == PickupKind.Ammo ? "Munição" : e.Kind == PickupKind.Armor ? "Colete" : "Kit médico"); break;
                case Pickup e when e.Index < 0 && Play == null: _hud.Note("Pente de emergência"); break;
                // Ensina os comandos nas primeiras vezes de cada partida.
                case PropTaken e when e.By == Teams.PlayerId && _taught < 2: _taught++; _hud.Note(Text.Get("hud.thing.how")); if (Sim.Fixtures.CanisterOf(e.Prop) != null) _hud.Note(Text.Get("hud.thing.spray")); break;
                case LastMinute _: _hud.Banner("Último minuto", null, 2.4f); break;
                case SectorChange e: { string at = "Setor " + SectorName(e.Sector); bool ours = e.By == 0; _hud.Banner(e.Owner < 0 ? at + (ours ? " neutralizado" : " perdido") : at + (ours ? " é nosso" : " é do inimigo"), null, 2); break; }
                case MatchOver _: _hud.Banner("Fim da partida", _mode == PlayMode.FreeForAll ? null : string.Join(" a ", Sim.Match.Board.Score), 3); break;
                case BombRound _: _hud.HideRound(); _hud.Banner(null); _ended = _turned = false; _wantBuy = AutoBuy; break;
                case BombPhase e when e.Phase == Phase.Live: Live(); break;
                case BombPlanted e: _hud.Banner("Bomba plantada em " + e.Site, Attacking ? "Segure até a explosão" : "Desarme antes da explosão"); break;
                case BombDropped _ when Attacking: _hud.Banner("A bomba caiu", "Passe por cima para recolher", 2.4f); break;
                case BombPicked e when e.By == Human: _hud.Banner("Você pegou a bomba", null, 2.4f); break;
            }
        }

        private int _taught;
        private bool Attacking => Play != null && Play.Rules.SideOf(0) == Side.Attack;

        private void Live()
        {
            var r = Play.Rules; string what = !r.HasBomb ? "Elimine o outro time" : !Attacking ? "Defenda os pontos A e B" : r.Bomb.State == BombState.Carried && r.Bomb.By == Human ? "Você leva a bomba até A ou B" : "Leve a bomba até A ou B"; _hud.Banner("Rodada " + r.Round, what);
        }

        /// <summary>Abates da pessoa na partida, sem contar aliados.</summary>
        public int Kills { get; private set; }
        public int Heads { get; private set; }
        private void Killed(Kill e)
        {
            var n = new KillNote { Head = e.Head, Cause = e.Weapon };
            if (Play != null) { var m = Play.Rules.Members; n.Victim = NameOf(e.Victim); n.VictimOurs = m[e.Victim].Team == 0; n.VictimMe = e.Victim == Human; n.VictimSquad = Play.Rules.Squads[m[e.Victim].Team]; if (e.By.HasValue) { n.By = NameOf(e.By.Value); n.ByOurs = m[e.By.Value].Team == 0; n.ByMe = e.By == Human; n.BySquad = Play.Rules.Squads[m[e.By.Value].Team]; } }
            else
            {
                var b = Sim.Match.Board; Member v = b.Members.First(x => x.Id == e.Victim), by = e.By.HasValue ? b.Members.First(x => x.Id == e.By.Value) : null; bool solo = b.Solo; n.Victim = v.Name; n.VictimMe = v.Human; n.VictimOurs = solo ? v.Human : v.Team == 0; n.VictimSquad = b.SideOf(v).Id;
                if (by != null) { n.By = by.Name; n.ByMe = by.Human; n.ByOurs = solo ? by.Human : by.Team == 0; n.BySquad = b.SideOf(by).Id; }
            }
            if (n.ByMe && !n.VictimOurs) { Kills++; if (n.Head) Heads++; }
            _hud.Kill(in n);
        }

        // ---------------------------------------------------------------- loja

        private void Refresh(bool force = false)
        {
            var p = Sim.Player; var shop = Sim.Humans[0].Shop; int money = Play != null ? Play.Rules.Money(Human) : shop?.Money ?? 0; var phase = Play?.Rules.Phase ?? Phase.Live; bool open = p.Alive && Sim.Status == SimStatus.Running && (Play != null ? phase == Phase.Buy && !Play.Config.Watch : shop != null);
            var g = p.Belt.Count; var items = Play != null ? Play.Rules.Members[Human].Items : null; int have = items?.Count ?? shop?.Items.Count ?? 0, mates = 0; if (Play != null) foreach (var m in Play.Rules.Members) if (m.Team == 0) mates += m.Items.Count;
            var now = (money, have, mates, Play?.Rules.Round ?? 0, phase, open, p.Slots[0]?.Def.Id ?? WeaponId.None, p.Slots[1]?.Def.Id ?? WeaponId.None, p.Loadout.Vest, Mathf.CeilToInt(p.Armor), g.Frag * 100 + g.Smoke * 10 + g.Flash); if (!force && now.Equals(_bought)) return; _bought = now;
            var offers = Play != null ? Play.Offers : shop?.Offers; _buy.Offers = offers == null ? new BuyOffer[0] : offers.Select(o => new BuyOffer { Id = o.Id, Price = o.Price, Block = o.Refused switch { Refusal.None => BuyBlock.None, Refusal.Closed => BuyBlock.Closed, Refusal.Side => BuyBlock.Side, Refusal.Owned => BuyBlock.Owned, Refusal.Money => BuyBlock.Money, _ => BuyBlock.Shield } }).ToList();
            _buy.Open = open; _buy.Money = money; _buy.Round = Play?.Rules.Round ?? 0; _buy.Bomb = Play != null; _buy.Attacking = Attacking; _buy.Items = items ?? shop?.Items; _buy.Primary = now.Item7; _buy.Sidearm = now.Item8; _buy.Vest = p.Loadout.Vest; _buy.VestArmor = now.Item10; _buy.Frags = g.Frag; _buy.Smokes = g.Smoke; _buy.Flashes = g.Flash; _buy.Kit = items != null && items.Contains(BombRules.Kit);
            _buy.Mates = Play == null ? null : Play.Rules.Members.Where(m => m.Team == 0 && m.Id != Human).Select(m => new BuyMate { Name = NameOf(m.Id), Items = m.Items }).ToList(); _buy.Version++;
        }

        // ---------------------------------------------------------------- placar

        public ScoresVm Scores(bool live)
        {
            var v = new ScoresVm { Mode = _mode, Squad = MySquad, Live = live };
            if (Play != null)
            {
                var r = Play.Rules; var t = Play.Tally; int half = r.Options.WinRounds - 1; v.Ours = r.Score[0]; v.Theirs = r.Score[1]; v.RoundsMax = r.MaxRounds; v.SwapAfter = half; v.Now = r.Phase == Phase.Ended || r.Phase == Phase.Over ? 0 : r.Round; var mine = r.Squads[0];
                ScoreRow Row(int id) => new ScoreRow { Name = NameOf(id), Kills = t.Marks[id].Kills, Deaths = t.Marks[id].Deaths, Money = r.Money(id), Alive = r.Members[id].Alive, Bomb = r.HasBomb && r.Bomb.State == BombState.Carried && r.Bomb.By == id, Me = id == Human, Squad = mine };
                v.OursRows = t.Ranking(0).Select(Row).ToList(); v.TheirsRows = t.Ranking(1).Select(Row).ToList();
                v.Rounds = t.Rounds.Select(x => new RoundMark { Won = x.Winner == 0, Draw = x.Winner < 0, Winner = BombMatchRules.SquadOf(x.Side), Reason = x.Reason }).ToList(); return v;
            }
            var b = Sim.Match.Board; ScoreRow Of(Member m) => new ScoreRow { Name = m.Name, Kills = m.Kills, Deaths = m.Deaths, Alive = true, Me = m.Human, Squad = b.SideOf(m).Id };
            if (b.Solo) { v.OursRows = b.Ranking().Select(Of).ToList(); return v; } v.Ours = b.Score[0]; v.Theirs = b.Score[1]; v.OursRows = b.Ranking(0).Select(Of).ToList(); v.TheirsRows = b.Ranking(1).Select(Of).ToList(); return v;
        }

        public (int Place, int People) Standing()
        {
            var b = Sim.Match.Board; var all = b.Ranking(); return (all.FindIndex(m => m.Human) + 1, all.Count);
        }

        // ---------------------------------------------------------------- quadro

        public void Tick(float dt, Camera cam)
        {
            var p = Sim.Player; var w = p.Weapon; Refresh(); if (_wantBuy && _buy.Open) { _wantBuy = false; _hud.OpenBuy(); }
            var ally = Play?.Watching; bool watch = ally != null; _s.Dt = dt; _s.Camera = cam; _s.ShowScores = _run.S.Ui.Keys.Player.FindAction("Scores").IsPressed() || _run.ShowScores;
            _s.Alive = p.Alive; _s.Pos = watch ? Map.P(ally.Pos) : Map.P(p.Pos); _s.Yaw = Map.Yaw(_run.Input.Yaw); _s.Health = Mathf.Max(0, p.Health); _s.MaxHealth = p.Loadout.Stats.MaxHealth; _s.Armor = p.Armor; _s.Visor = p.Loadout.Nvg; _s.VisorOn = p.VisorOn; _s.MaxArmor = p.MaxArmor;
            _s.Weapon = w.Def.Id; _s.Primary = p.Slots[0]?.Def.Id ?? WeaponId.None; _s.Sidearm = p.Slots[1]?.Def.Id ?? WeaponId.None; _s.Melee = p.Slots[2]?.Def.Id ?? WeaponId.None; _s.Ammo = w.Ammo; _s.Reserve = w.Reserve; _s.Capacity = w.Capacity; _s.Reload = w.Reloading > 0 ? Mathf.Clamp01(1 - w.Reloading / w.ReloadTime) : 0;
            _s.Slot = p.Active; _s.Shield = p.Shield; _s.Guarding = p.Guarding; _s.HoldingGrenade = p.Holding; _s.Grenade = p.Belt.Selected; _s.Frags = p.Belt.Count.Frag; _s.Smokes = p.Belt.Count.Smoke; _s.Flashes = p.Belt.Count.Flash; _s.Spread = p.Spread; _s.Aim = p.Alive ? p.Aim : 0; _s.Power = GunView.ScopePower(w.Def); _s.Scope = p.Alive && (w.Def.Scope || _s.Power > 0); _s.Sprinting = p.Sprinting;
            _s.Squad = MySquad; _s.FriendlyFire = _run.Setup.FriendlyFire; _s.PerTeam = _run.Setup.PerTeam; _s.Act = PromptKind.None; _s.Prompt = PromptKind.None; _s.PromptProgress = 0; if (Sim.NearHint != UseHint.None) { _s.Prompt = PromptKind.Tap; _s.PromptLabel = Sim.NearUse; } else if (Sim.Humans[0].NearGun != null) { _s.Prompt = PromptKind.Tap; _s.PromptLabel = GunPrompt(Sim.Humans[0]); }
            else if (Sim.Humans[0].Carry != null) { _s.Prompt = PromptKind.Tap; _s.PromptLabel = Text.Get("hud.thing.drop"); var c = Sim.Humans[0].Carry; var can = c.Wind > 0 ? null : Sim.Fixtures.CanisterOf(c.Prop); _s.PromptProgress = can != null ? can.Charge / can.Def.Seconds : c.Wind; }
            else if (Sim.Humans[0].NearThing != null) { _s.Prompt = PromptKind.Tap; _s.PromptLabel = ThingPrompt(Sim.Level.Props[Sim.Humans[0].NearThing.Prop].Id); }
            if (Play != null) Rounds(p, ally); else Free(p);
            Marks(dt, p, ally); if (_s.ShowScores) { _scoresIn -= dt; if (!_tableOn || _scoresIn <= 0) { _scoresIn = 0.5f; _hud.SetScores(Scores(true)); } } _tableOn = _s.ShowScores; _hud.Set(in _s);
        }

        private (WeaponId, bool, Language) _gunKey = (WeaponId.None, false, default); private string _gunLabel;
        /// <summary>O texto é guardado: a tela só o redesenha quando o objeto muda.</summary>
        private string GunPrompt(Human h)
        {
            var key = (h.NearGun.Def.Id, h.NearSwap, Text.Language);
            if (!key.Equals(_gunKey)) { _gunKey = key; _gunLabel = Text.Get(h.NearSwap ? "hud.gun.swap" : "hud.gun.take", Text.Name(h.NearGun.Def.Id)); }
            return _gunLabel;
        }

        private (string, Language) _thingKey; private string _thingLabel;
        private string ThingPrompt(string id)
        {
            var key = (id, Text.Language); if (!key.Equals(_thingKey)) { _thingKey = key; _thingLabel = Text.Get("hud.thing.take", Text.Get("prop." + id)); } return _thingLabel;
        }

        private static readonly string[] Letters = { "A", "B", "C", "D", "E", "F", "G" };
        private static string SectorName(int i) => Letters[i];

        private void Free(Player p)
        {
            var b = Sim.Match.Board; _s.Time = b.Left; _s.Timed = b.Timed; _s.KillLimit = b.Limit; _s.Money = Sim.Humans[0].Shop?.Money ?? 0; var me = Me;
            if (b.Solo) { Member best = null; int place = 1; foreach (var m in b.Members) if (!m.Human) { if (best == null || m.Kills > best.Kills) best = m; if (m.Kills > me.Kills) place++; } _s.Ours = me.Kills; _s.Theirs = best?.Kills ?? 0; _s.Place = place; _s.People = b.Members.Count; _s.LeaderName = best?.Name; if (best != null) _s.LeaderSquad = b.SideOf(best).Id; }
            else { _s.Ours = b.Score[0]; _s.Theirs = b.Score[1]; }
            if (Sim.Match.War is Conquest war)
            {
                _s.KillLimit = 0; _s.GoalPoints = b.Limit; _s.InSector = p.Alive ? war.At(p.Pos) : 0; _s.SectorCount = war.Sectors.Length; _s.Sectors ??= new SectorMark[war.Sectors.Length]; _s.ShowMap = _run.S.Ui.Keys.Player.FindAction("Map").IsPressed();
                static int Seen(int team) => team == 0 ? 1 : team == 1 ? -1 : 0;
                foreach (var c in war.Sectors) _s.Sectors[c.Index] = new SectorMark { Name = SectorName(c.Index), Pos = Map.P(c.Def.P), Owner = Seen(c.Owner), Taking = Seen(c.Taking), Progress = c.Progress, Contested = c.Contested, Mine = c.Inside[0], Rivals = c.Inside[1] };
                _run.Input.Deploy = _hud.DeployPick;
            }
            _s.WatchName = null; _s.RespawnIn = p.Alive ? 0 : Sim.Match.Wait; var k = Sim.Match.Killer; _s.KillerName = p.Alive ? null : k?.Name; if (k != null) { _s.KillerCause = k.Weapon; _s.KillerMate = !b.Solo && k.Team == 0; }
        }

        private void Rounds(Player p, Enemy ally)
        {
            var r = Play.Rules; var b = r.Bomb; var me = r.Members[Human]; _s.Phase = r.Phase; _s.Round = r.Round; _s.Left = r.Left; _s.Ours = r.Score[0]; _s.Theirs = r.Score[1]; _s.AliveOurs = r.Alive(0); _s.AliveTheirs = r.Alive(1); _s.Attacking = Attacking; _s.Money = r.Money(Human); _s.Kit = me.Items.Contains(BombRules.Kit); _s.MeCarry = r.HasBomb && b.State == BombState.Carried && b.By == Human && p.Alive;
            _s.Bomb = !r.HasBomb ? BombWhere.Gone : b.State == BombState.Planted ? BombWhere.Planted : b.State == BombState.Dropped ? BombWhere.Dropped : BombWhere.Carried; _s.BombSite = b.Site; _s.BombPos = Map.P(b.At);
            if (Play.Chance != ActKind.None) _s.Prompt = Play.Chance == ActKind.Plant ? PromptKind.Plant : PromptKind.Defuse;
            if (r.Action.HasValue && r.Action.Value.By == Human) { var a = r.Action.Value; float total = a.Kind == ActKind.Plant ? BombRules.PlantTime : r.DefuseTime(Human); _s.Act = a.Kind == ActKind.Plant ? PromptKind.Plant : PromptKind.Defuse; _s.ActProgress = a.Progress; _s.ActLeft = total * (1 - a.Progress); }
            int? seat = ally != null ? Play.MemberOf(ally.Id) : null; _s.WatchName = seat.HasValue ? NameOf(seat.Value) : null; if (ally != null) { _s.WatchHealth = Mathf.Max(0, ally.Health); _s.WatchArmor = ally.Armor; _s.WatchWeapon = ally.Gun; _s.WatchCarries = r.HasBomb && b.State == BombState.Carried && b.By == seat; }
            _s.RespawnIn = 0; _s.KillerName = null; End(r);
        }

        /// <summary>A queda ou a explosão que decidiu aparece antes do resultado.</summary>
        private void End(BombMatch r)
        {
            var t = Play.Tally; if (r.Phase != Phase.Ended || t.Rounds.Count == 0) return; var last = t.Rounds[t.Rounds.Count - 1]; int half = r.Options.WinRounds - 1; bool over = r.Winner.HasValue || r.Round >= r.MaxRounds;
            if (!_ended && r.Left < BombRules.EndTime - (last.Reason == EndReason.Explosion ? 1.7f : 0.6f))
            {
                _ended = true; var gains = new List<GainRow>(); bool draw = last.Winner < 0; if (r.Prizes[0] > 0) gains.Add(new GainRow { Key = last.Winner == 0 ? "win" : "lose", Times = 1, Total = r.Prizes[0] }); foreach (var g in t.Gains(Human)) gains.Add(new GainRow { Key = g.What.ToString().ToLowerInvariant(), Times = g.Times, Total = g.Total });
                _hud.RoundEnd(new RoundEndVm { Mode = _mode, Won = last.Winner == 0, Draw = draw, Over = over, Reason = last.Reason, Site = r.Bomb.Site, Hero = t.Hero.HasValue ? NameOf(t.Hero.Value) : null, Scores = Scores(true), Gains = gains, Money = r.Money(Human), MoneyMax = r.Money(Human) >= BombRules.MaxMoney });
            }
            if (!_turned && !over && r.Left < 2.6f && (r.Round == half || r.Round == half * 2)) { _turned = true; _hud.SideSwap(new SideSwapVm { Mode = _mode, Attacking = !Attacking, Decisive = r.Round == half * 2, Scores = Scores(true), WinRounds = r.Options.WinRounds, StartMoney = r.Options.StartMoney, FuseTime = (int)BombRules.FuseTime, DefuseTime = (int)BombRules.DefuseTime, KitTime = (int)BombRules.KitTime }); }
        }

        /// <summary>Nomes sobre os aliados, olhos de quem desconfia e pontos do mapa. Inimigo só aparece no mapa enquanto um dos nossos o vê.</summary>
        private void Marks(float dt, Player p, Enemy watched)
        {
            _s.CallLeft = Mathf.Max(0, _s.CallLeft - dt); int blips = 0, allies = 0, eyes = 0; bool solo = _mode == PlayMode.FreeForAll;
            foreach (var e in Sim.Enemies)
            {
                if (e.Alive && !solo && e.Team == 0 && e.Target is Enemy t && e.SeesTarget && t.Id < _seen.Length) _seen[t.Id] = 0.6f;
            }
            foreach (var e in Sim.Enemies)
            {
                if (!e.Alive) continue; bool mate = !solo && e.Team == 0; var feet = _run.Actors.Feet(e.Id, Map.P(e.Pos));
                if (mate)
                {
                    if (blips < _blips.Length) _blips[blips++] = new MapBlip { Pos = feet, Squad = MySquad }; if (e != watched && allies < _allies.Length) _allies[allies++] = new AllyMark { Head = feet + Vector3.up * e.Def.Height * (e.Crouched ? 0.72f : 1), Name = MateName(e), Always = Play != null && Play.Rules.Phase == Phase.Buy };
                }
                else
                {
                    if (e.Id < _seen.Length) { if (Vec3.Distance(e.Pos, p.Pos) < 60 && p.Alive && Facing(e, p)) _seen[e.Id] = 0.6f; _seen[e.Id] -= dt; if (_seen[e.Id] > 0 && blips < _blips.Length) _blips[blips++] = new MapBlip { Pos = feet, Enemy = true, Squad = _run.Actors.SquadOf(e.Id, e.Team) }; }
                    if (Play == null && Sim.Match == null && e.Awareness > 0.05f && eyes < _eyes.Length) _eyes[eyes++] = new EyeMark { Head = feet + Vector3.up * e.Def.Height, Awareness = e.Awareness };
                }
            }
            _s.BlipCount = blips; _s.AllyCount = allies; _s.EyeCount = eyes;
        }

        private readonly Dictionary<int, string> _names = new Dictionary<int, string>(); private int _nameKey = -1;
        private string MateName(Enemy e)
        {
            int key = Play != null ? (int)Play.Rules.Squads[0] : 9; if (key != _nameKey) { _nameKey = key; _names.Clear(); } if (_names.TryGetValue(e.Id, out var n)) return n;
            if (Play != null) { int? id = Play.MemberOf(e.Id); n = id.HasValue ? NameOf(id.Value) : ""; } else n = Sim.Match?.MemberOf(e.Id)?.Name ?? ""; return _names[e.Id] = n;
        }

       
        /// <summary>No meu campo de visão e sem parede; um raio por quadro basta.</summary>
        private bool Facing(Enemy e, Player p)
        {
            if ((Time.frameCount + e.Id) % 6 != 0) return false; Vec3 d = new Vec3(e.Pos.X - p.Pos.X, 0, e.Pos.Z - p.Pos.Z).Normalized, f = new Vec3(-Mathf.Sin(p.Yaw), 0, -Mathf.Cos(p.Yaw)); return Vec3.Dot(d, f) > 0.55f && Sim.Grenades.Sees(p.Eye, new Vec3(e.Pos.X, e.EyeY, e.Pos.Z));
        }
    }
}
