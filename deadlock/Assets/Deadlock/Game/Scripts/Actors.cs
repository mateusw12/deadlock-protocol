using System.Collections.Generic;
using Deadlock.Characters;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>Personagens em cena: um CharacterRig por combatente, tirado de uma reserva por time, mais o corpo do jogador quando ele cai.</summary>
    public sealed class Actors : MonoBehaviour
    {
        private const float Lie = 14, Sink = 2.5f;

        private sealed class Actor
        {
            public CharacterRig Rig; public Enemy Who; public (SquadId, EnemyKind) Kind; public Vector3 From, To; public float DeadFor = -1, Daze; public Renderer[] Skins; public WeaponId Held = (WeaponId)(-1); public GrenadeId Nade; public bool Thrown, Shield;
        }

        private Simulation _sim; private Transform _pool; private readonly Dictionary<int, Actor> _live = new Dictionary<int, Actor>(); private readonly List<Actor> _bodies = new List<Actor>(); private readonly Dictionary<(SquadId, EnemyKind), Stack<CharacterRig>> _spare = new Dictionary<(SquadId, EnemyKind), Stack<CharacterRig>>();
        private static readonly Dictionary<(SquadId, EnemyKind), bool> Has = new Dictionary<(SquadId, EnemyKind), bool>(); private Actor _me; private Vector3 _hitDir = Vector3.forward;

        public static Actors Create(Transform parent, Simulation sim) { var go = new GameObject("Personagens"); go.transform.SetParent(parent, false); var a = go.AddComponent<Actors>(); a._sim = sim; a._pool = go.transform; return a; }

        /// <summary>Função sem modelo próprio usa o batedor.</summary>
        private static EnemyKind Body(SquadId squad, EnemyKind kind)
        {
            if (kind == EnemyKind.Scout) return kind; if (!Has.TryGetValue((squad, kind), out bool on)) Has[(squad, kind)] = on = Resources.Load<GameObject>("Characters/" + CharacterRig.IdOf(squad, kind)) != null; return on ? kind : EnemyKind.Scout;
        }

        /// <summary>Deixa `n` corpos prontos por time, para nascer sem engasgo.</summary>
        public IEnumerable<int> WarmUp(int n)
        {
            var list = new List<(CharacterRig, (SquadId, EnemyKind))>(); foreach (var squad in Squads.Ids) for (int i = 0; i < n; i++) { var k = (squad, EnemyKind.Scout); var r = Take(k); if (r == null) yield break; list.Add((r, k)); yield return list.Count; }
            foreach (var (r, k) in list) Give(r, k);
        }

        private CharacterRig Take((SquadId Squad, EnemyKind Kind) k)
        {
            CharacterRig r; if (_spare.TryGetValue(k, out var s) && s.Count > 0) { r = s.Pop(); r.gameObject.SetActive(true); r.Revive(); }
            else { r = CharacterRig.Create(k.Squad, k.Kind, _pool); if (r == null) return null; r.Ground = Stage.Solid; }
            r.SetShield(false); return r;
        }
        private void Give(CharacterRig r, (SquadId, EnemyKind) k) { if (r == null) return; r.gameObject.SetActive(false); if (!_spare.TryGetValue(k, out var s)) _spare[k] = s = new Stack<CharacterRig>(); s.Push(r); }

        public SquadId SquadOf(int body, int team)
        {
            if (_sim.Bomb != null) { int? id = _sim.Bomb.MemberOf(body); return _sim.Bomb.Rules.Squads[id.HasValue ? _sim.Bomb.Rules.Members[id.Value].Team : team]; }
            var m = _sim.Match?.MemberOf(body); return m != null ? _sim.Match.Board.SideOf(m).Id : team == 0 ? SquadId.Police : SquadId.Rust;
        }

        private (SquadId, EnemyKind) KindOf(Enemy e) { var squad = SquadOf(e.Id, e.Team); return (squad, Body(squad, e.Def.Kind)); }

        /// <summary>Depois de cada passo da simulação.</summary>
        public void Sync()
        {
            for (int i = 0; i < _sim.Enemies.Count; i++)
            {
                var e = _sim.Enemies[i]; _live.TryGetValue(e.Id, out var a);
                // Combatente novo no lugar de um vivo é começo de rodada: o mesmo corpo serve. No lugar de um caído, o corpo fica no chão.
                if (a != null && a.Who != e) { if (a.DeadFor < 0 && e.Alive && a.Kind == KindOf(e)) { a.Who = e; a.From = a.To = Map.P(e.Pos); a.Rig.Revive(); } else { Rest(a); _live.Remove(e.Id); a = null; } }
                if (a == null)
                {
                    if (!e.Alive) continue; var kind = KindOf(e); var rig = Take(kind); if (rig == null) continue;
                    a = new Actor { Rig = rig, Who = e, Kind = kind, From = Map.P(e.Pos), To = Map.P(e.Pos) }; _live[e.Id] = a; Pose(a); rig.transform.position = a.To; Dress(a); continue;
                }
                a.From = a.To; a.To = Map.P(e.Pos); if ((a.To - a.From).sqrMagnitude > 9) a.From = a.To;
                if (e.Alive && a.DeadFor >= 0) { a.Rig.Revive(); a.DeadFor = -1; a.Held = (WeaponId)(-1); a.From = a.To; }
                if (e.Alive) { Pose(a); Dress(a); }
            }
        }

        private void Pose(Actor a)
        {
            var e = a.Who; var act = _sim.Bomb?.Rules.Action; int? me = act.HasValue ? _sim.Bomb.MemberOf(e.Id) : null;
            a.Rig.Drive(new MoveState
            {
                Velocity = Map.P(new Vec3(e.Vel.X, 0, e.Vel.Z)), Yaw = Map.Yaw(e.Yaw), Pitch = Map.Pitch(e.AimPitch), Crouched = e.Crouched, Grounded = true, Aiming = e.State == AIState.Attack || e.State == AIState.Chase || e.State == AIState.Alert || e.Firing > 0,
                Guard = e.Gear.Guard, Daze = Mathf.Clamp01(Mathf.Max(e.Reel, e.Stunned > 0 ? 0.6f : 0)), Working = act.HasValue && me == act.Value.By,
            });
        }

        private static void Dress(Actor a)
        {
            var e = a.Who; var g = e.Gear; if (a.Shield != g.Shield) { a.Shield = g.Shield; a.Rig.SetShield(g.Shield); }
            if (g.Nade != a.Nade) { a.Nade = g.Nade; a.Thrown = false; if (g.Nade != GrenadeId.None) a.Rig.HoldGrenade(g.Nade); else a.Held = (WeaponId)(-1); }
            if (g.Nade != GrenadeId.None) { if (g.Thrown && !a.Thrown) { a.Thrown = true; a.Rig.Throw(g.Low ? ThrowKind.Short : ThrowKind.Long, GrenadesRules.ThrowTime, GrenadesRules.ReleaseTime); } return; }
            if (a.Held != e.Held) { a.Held = e.Held; a.Rig.Equip(e.Held); }
        }

        private void Rest(Actor a) { if (a.DeadFor < 0) { a.Rig.Die(a.Rig.transform.forward); a.DeadFor = 0; } _bodies.Add(a); }

        /// <summary>Evento já em coordenadas do Unity.</summary>
        public void On(SimEvent ev, Vector3 me)
        {
            switch (ev)
            {
                case EnemyShot e: { if (_live.TryGetValue(e.Id, out var a)) a.Rig.Fire(); break; }
                case EnemySwing e: { if (_live.TryGetValue(e.Id, out var a)) a.Rig.Swing(MeleeKind.Butt, e.Seconds); break; }
                case EnemyHit e: { if (_live.TryGetValue(e.Id, out var a) && a.DeadFor < 0) a.Rig.Hit(Map.E(e.Dir), Mathf.Clamp01(e.Dealt / 60), e.Head); if (e.Blade && !e.Blunt && _live.TryGetValue(e.By, out var by)) by.Rig.Swing(MeleeKind.Slash, 0.5f); break; }
                case EnemyDeath e: { if (_live.TryGetValue(e.Id, out var a)) { a.Rig.Die(Map.E(e.Dir), e.Head, e.Blast); a.DeadFor = 0; } break; }
                case PlayerHit e: _hitDir = me - Map.E(e.From); break;
                // Na troca de lado muda a farda.
                case BombSides _: foreach (var a in _live.Values) Give(a.Rig, a.Kind); _live.Clear(); break;
            }
        }

        /// <summary>Corpo do jogador, visto por quem assiste.</summary>
        public void Fall(Player p, SquadId squad)
        {
            Stand(); var k = (squad, EnemyKind.Scout); var rig = Take(k); if (rig == null) return; rig.transform.SetPositionAndRotation(Map.P(p.Pos), Quaternion.Euler(0, Map.Yaw(p.Yaw), 0)); rig.Drive(new MoveState { Yaw = Map.Yaw(p.Yaw), Grounded = true, Crouched = p.Crouched }); rig.Equip(p.Weapon.Def.Id); rig.Tick(0.02f);
            rig.Die(_hitDir.sqrMagnitude > 0.01f ? _hitDir : -rig.transform.forward); _me = new Actor { Rig = rig, Kind = k, DeadFor = 0 };
        }
        /// <summary>O próprio corpo some enquanto a câmera está caindo dentro dele.</summary>
        public void ShowMe(bool on) { if (_me != null && _me.Rig.gameObject.activeSelf != on) _me.Rig.gameObject.SetActive(on); }
        public void Stand() { if (_me == null) return; Give(_me.Rig, _me.Kind); _me = null; }

        /// <summary>Rodada nova: saem os corpos. Antes de Sync, para os que voltam da reserva já servirem a quem nasce.</summary>
        public void NewRound() { foreach (var a in _bodies) Give(a.Rig, a.Kind); _bodies.Clear(); List<int> gone = null; foreach (var kv in _live) if (kv.Value.DeadFor >= 0) (gone ??= new List<int>()).Add(kv.Key); if (gone != null) foreach (int id in gone) { Give(_live[id].Rig, _live[id].Kind); _live.Remove(id); } Stand(); }

        /// <summary>Boca da arma do personagem, se ele está em cena.</summary>
        public bool Muzzle(int id, out Vector3 at) { if (_live.TryGetValue(id, out var a) && a.Rig.Muzzle != null) { at = a.Rig.Muzzle.position; return true; } at = default; return false; }
        public Vector3 Head(int id, Vector3 fallback) => _live.TryGetValue(id, out var a) ? a.Rig.Head.position : fallback;
        public Vector3 Feet(int id, Vector3 fallback) => _live.TryGetValue(id, out var a) ? a.Rig.transform.position : fallback;
        public int Count => _live.Count;
        /// <summary>Alguma parte dele, ou a sombra, entrou no último quadro. Fora de vista a pose anda a 15 por segundo.</summary>
        private static bool Seen(Actor a) { a.Skins ??= a.Rig.GetComponentsInChildren<SkinnedMeshRenderer>(true); foreach (var s in a.Skins) if (s.isVisible) return true; return false; }

        public void Tick(float dt, float k, Vector3 eye)
        {
            foreach (var a in _live.Values) { if (a.DeadFor >= 0) { a.DeadFor += dt; continue; } var at = Vector3.Lerp(a.From, a.To, k); a.Rig.transform.position = at; float d = (at - eye).sqrMagnitude; a.Rig.Rate = d > 70 * 70 ? 20 : d > 40 * 40 ? 40 : d > 36 && !Seen(a) ? 15 : 0; }
            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                var a = _bodies[i]; a.DeadFor += dt; if (a.DeadFor < Lie) continue; a.Rig.transform.position += Vector3.down * dt * 0.35f; if (a.DeadFor > Lie + Sink) { Give(a.Rig, a.Kind); _bodies.RemoveAt(i); }
            }
        }
    }
}
