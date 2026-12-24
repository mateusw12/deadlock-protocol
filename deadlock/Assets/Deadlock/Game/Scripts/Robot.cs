#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>
    /// Joga pela mesma entrada da pessoa, para teste repetível: compra, anda pela malha dos bots, mira com velocidade de gente, atira, planta e desarma.
    /// Usar: GameHost.Player = () => new Robot(). Só no Editor e em build de desenvolvimento.
    /// </summary>
    public sealed class Robot : IDriver
    {
        private const float Turn = 7, React = 0.22f, Reach = 0.45f;
        private readonly System.Random _rng; private readonly List<Vec3> _path = new List<Vec3>(); private int _at; private Vec3 _goal; private float _replan, _stuck, _seenFor, _buyIn = 0.8f, _tap, _strafe, _side = 1, _useIn; private Vec3 _was; private int _round = -1, _target = -1; private bool _bought; private Site _site; private Vec3 _roam; private float _roamFor;

        /// <summary>O que está fazendo, para o relato do teste.</summary>
        public string Doing { get; private set; } = "";
        public Robot(int seed = 1) => _rng = new System.Random(seed);

        public void Drive(MatchRun run, PlayerInput s, float dt)
        {
            var sim = run.Sim; var p = sim.Player; s.Forward = s.Right = 0; s.Fire = s.Aim = s.Jump = s.Sprint = s.Crouch = s.Interact = false; _tap -= dt; _useIn -= dt;
            if (!p.Alive) { Doing = "caído"; _path.Clear(); _target = -1; return; }
            var play = sim.Bomb; if (play != null && play.Rules.Round != _round) { _round = play.Rules.Round; _site = _rng.Next(2) == 0 ? Site.A : Site.B; _bought = false; _buyIn = 0.8f; _path.Clear(); }
            if (!_bought && (_buyIn -= dt) <= 0) { _bought = true; Shop(run); }
            if (play != null && play.Rules.Phase == Phase.Buy) { Doing = "compra"; return; }

            var foe = Look(sim, p, dt); bool act = play != null && play.Chance != ActKind.None && (foe == null || play.Chance == ActKind.Defuse && play.Rules.Bomb.State == BombState.Planted && play.Rules.Left < 9);
            if (act) { s.Interact = true; Doing = play.Chance == ActKind.Plant ? "planta" : "desarma"; return; }
            if (foe != null) { Fight(p, foe, s, dt); return; }
            if (p.Weapon.Def.Melee == null && p.Weapon.Reloading <= 0 && p.Weapon.Ammo < p.Weapon.Capacity * 0.4f && p.Weapon.Reserve > 0) s.Reload = true;
            Walk(sim, p, Goal(sim, p, dt), s, dt);
        }

        // ---------------------------------------------------------------- compra

        private void Shop(MatchRun run)
        {
            var sim = run.Sim; run.S.Ui.Hud.CloseBuy(); if (sim.Bomb == null) return; var r = sim.Bomb.Rules;
            foreach (var x in ArsenalRules.Shopping(_round % 5, r.Money(0), r.Members[0].Items, r.SideOf(0))) GameHost.I.Buy(x.Id);
        }

        // ---------------------------------------------------------------- combate

        private Enemy Look(Simulation sim, Player p, float dt)
        {
            Enemy best = null; float near = 70; foreach (var e in sim.Enemies)
            {
                if (!e.Alive || e.Team == 0 && sim.Match?.Board.Solo != true) continue; float d = Vec3.Distance(e.Pos, p.Pos) * (e.Id == _target ? 0.6f : 1); if (d > near) continue;
                var to = new Vec3(e.Pos.X - p.Pos.X, 0, e.Pos.Z - p.Pos.Z).Normalized; float front = -Mathf.Sin(p.Yaw) * to.X - Mathf.Cos(p.Yaw) * to.Z; if (front < 0.2f && d > 6 && e.Id != _target) continue;
                if (sim.Grenades.Sees(p.Eye, new Vec3(e.Pos.X, e.EyeY - 0.15f, e.Pos.Z))) { near = d; best = e; }
            }
            if (best == null) { _seenFor = 0; _target = -1; return null; }
            if (best.Id != _target) { _target = best.Id; _seenFor = 0; } _seenFor += dt; return best;
        }

        private void Fight(Player p, Enemy e, PlayerInput s, float dt)
        {
            Doing = "atira em " + e.Id; var aim = new Vec3(e.Pos.X + e.Vel.X * 0.03f, e.Pos.Y + e.BodyHeight * 0.72f, e.Pos.Z + e.Vel.Z * 0.03f); float off = Face(p, s, aim, dt, Turn), far = Vec3.Distance(p.Pos, e.Pos); var w = p.Weapon;
            if (w.Def.Melee == null && w.Ammo == 0) { if (w.Reserve > 0) s.Reload = true; else s.Slot = p.Active == 0 ? SlotPick.Sidearm : SlotPick.Melee; }
            s.Aim = far > 9 && w.Def.Melee == null; if ((_strafe -= dt) <= 0) { _strafe = 0.5f + (float)_rng.NextDouble(); _side = -_side; } s.Right = far < 30 ? _side * 0.7f : 0; if (w.Def.Melee != null) s.Forward = 1;
            if (_seenFor < React || off > Mathf.Atan2(0.28f, far) + 0.01f) return; s.Fire = true; if (_tap <= 0) { s.FireTap = true; _tap = 60f / Mathf.Max(60, w.Def.FireRate) + 0.03f; }
        }

        /// <summary>Gira até o ponto com velocidade limitada; devolve quanto falta, em radianos. Desconta o recuo, como a mão faz.</summary>
        private static float Face(Player p, PlayerInput s, Vec3 at, float dt, float speed)
        {
            float dx = at.X - p.Pos.X, dy = at.Y - p.EyeY, dz = at.Z - p.Pos.Z, yaw = Mathf.Atan2(-dx, -dz) - p.KickYaw, pitch = Mathf.Atan2(dy, Mathf.Sqrt(dx * dx + dz * dz)) - p.KickPitch;
            float a = Mathf.DeltaAngle(s.Yaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad, b = pitch - s.Pitch, k = 1 - Mathf.Exp(-14 * dt), top = speed * dt; s.Yaw += Mathf.Clamp(a * k, -top, top); s.Pitch = Mathf.Clamp(s.Pitch + Mathf.Clamp(b * k, -top, top), -1.5f, 1.5f); return Mathf.Sqrt(a * a + b * b);
        }

        // ---------------------------------------------------------------- andar

        private Vec3 Goal(Simulation sim, Player p, float dt)
        {
            var play = sim.Bomb;
            if (play != null && play.Rules.HasBomb)
            {
                var r = play.Rules; var b = r.Bomb; bool attack = r.SideOf(0) == Side.Attack;
                if (b.State == BombState.Planted) { Doing = attack ? "segura a bomba" : "vai desarmar"; return b.At; } if (attack && b.State == BombState.Dropped) { Doing = "busca a bomba"; return b.At; }
                Doing = (attack ? "ataca " : "defende ") + _site; return play.Sites[_site];
            }
            // Sem bomba: caça o inimigo vivo mais perto, revisto de tempos em tempos.
            Doing = "caça"; if ((_roamFor -= dt) <= 0) { _roamFor = 4; float near = 1e9f; _roam = p.Pos; foreach (var e in sim.Enemies) if (e.Alive && (e.Team != 0 || sim.Match?.Board.Solo == true)) { float d = Vec3.Distance(e.Pos, p.Pos); if (d < near) { near = d; _roam = e.Pos; } } } return _roam;
        }

        private void Walk(Simulation sim, Player p, Vec3 goal, PlayerInput s, float dt)
        {
            _replan -= dt; if (_path.Count == 0 && _replan <= 0 || Vec3.Distance(goal, _goal) > 2 && _replan <= 0) { _goal = goal; _replan = 1.5f; _at = 0; if (!sim.Nav.FindPath(p.Pos, goal, _path)) _path.Clear(); }
            while (_at < _path.Count && Flat(_path[_at], p.Pos) < Reach) _at++;
            if (_at >= _path.Count)
            {
                // Chegou: vigia em volta.
                if (_path.Count > 0 && Flat(goal, p.Pos) > 2.5f) _path.Clear(); s.Yaw += Mathf.Sin(sim.Time * 0.7f) * dt * 1.2f; s.Pitch = Mathf.MoveTowards(s.Pitch, 0, dt); _stuck = 0; return;
            }
            var to = _path[_at]; Face(p, s, new Vec3(to.X, p.EyeY + (to.Y - p.Pos.Y) * 0.6f, to.Z), dt, 5); float dx = to.X - p.Pos.X, dz = to.Z - p.Pos.Z, l = Mathf.Sqrt(dx * dx + dz * dz) + 1e-4f; dx /= l; dz /= l; float sin = Mathf.Sin(s.Yaw), cos = Mathf.Cos(s.Yaw);
            s.Forward = -sin * dx - cos * dz; s.Right = cos * dx - sin * dz; s.Sprint = s.Forward > 0.9f && Flat(goal, p.Pos) > 12;
            _stuck = Flat(p.Pos, _was) < 1.2f * dt ? _stuck + dt : 0; _was = p.Pos; if (_stuck > 0.4f && _useIn <= 0 && sim.NearHint != UseHint.None) { s.Interact = true; _useIn = 1; } if (_stuck > 0.9f) s.Jump = true; if (_stuck > 1.6f) { _stuck = 0; _path.Clear(); _replan = 0; }
        }
        private static float Flat(Vec3 a, Vec3 b) { float x = a.X - b.X, z = a.Z - b.Z; return Mathf.Sqrt(x * x + z * z); }
    }
}
#endif
