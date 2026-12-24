using System;
using System.Collections.Generic;
using System.IO;
using Deadlock.Characters;
using Deadlock.Core;
using UnityEngine;

/// <summary>Cenas curtas da pose do soldado. Grava as poses pedidas e mede o que dá para conferir por número: pé escorregando, mão fora da arma, cano fora da mira.</summary>
static class Sim
{
    const float Dt = 1f / 60;
    static readonly List<(string name, float[] data)> Out = new List<(string, float[])>();
    static ClipSet _set; static GripSet _grips; static int _fail;

    static void Main(string[] a)
    {
        string res = Environment.GetEnvironmentVariable("CHAR_RES") ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../../deadlock/Assets/Deadlock/Characters/Resources/Characters"));
        _set = ClipSet.Parse(File.ReadAllBytes(res + "/clips.bytes")); _grips = GripSet.Parse(File.ReadAllBytes(res + "/grips.bytes"));
        var R = WeaponId.Carbine;
        Still("parado_mira", R, 0, true); Still("mira_cima", R, -40, true); Still("mira_baixo", R, 40, true); Still("arma_baixa", R, 0, false); Still("pistola", WeaponId.Pistol, 0, true); Still("faca", WeaponId.Knife, 0, true);
        Still("agachado", R, 0, true, crouch: true); Still("escudo", WeaponId.Pistol, 0, true, shield: true); Still("minigun", WeaponId.Minigun, 0, true); Still("sniper", WeaponId.Marksman, 0, true);
        foreach (var (n, ang) in new[] { ("f", 0f), ("fr", 45f), ("r", 90f), ("br", 135f), ("b", 180f), ("l", -90f) }) { Walk("run_" + n, 4.4f, ang, false); Walk("walk_" + n, 1.5f, ang, false); Walk("crouch_" + n, 2.2f, ang, true); }
        Walk("sprint", 6.5f, 0, false, aim: false);
        Act("recarga", R, p => p.Reload(2.2f), 2.2f, 8); Act("faca_corte", WeaponId.Knife, p => p.Swing(MeleeKind.Slash, 0.5f), 0.5f, 6); Act("faca_estocada", WeaponId.Knife, p => p.Swing(MeleeKind.Stab, 0.7f), 0.7f, 6);
        foreach (var g in new[] { R, WeaponId.Pistol, WeaponId.Shotgun }) { Act("coronha_" + g.ToString().ToLowerInvariant(), g, p => p.Swing(MeleeKind.Butt, 0.7f), 0.7f, 8); Butt(g); }
        Act("granada", R, p => { p.HoldGrenade(GrenadeId.Frag); p.Throw(ThrowKind.Long, 1.0f, 0.5f); }, 1.0f, 8); Act("tiro_levado", R, p => p.Hit(new Vector3(0.4f, 0, -1), 1), 0.4f, 5);
        Act("morte_tras", R, p => p.Die(new Vector3(0, 0, -1), false, false, 0), 2.4f, 8); Act("morte_frente", R, p => p.Die(new Vector3(0, 0, 1), false, false, 0), 3.4f, 8); Act("morte_cabeca", R, p => p.Die(new Vector3(0, 0, -1), true, false, 0), 2.4f, 8);
        Work(); Jump();
        if (a.Length == 0) { Console.WriteLine($"{Out.Count} poses, {_fail} avisos"); return; }
        using var w = new BinaryWriter(File.Create(a[0])); w.Write(Out.Count); w.Write(_set.Bones.Length); foreach (var b in _set.Bones) w.Write(b);
        foreach (var (n, d) in Out) { w.Write(n); foreach (float x in d) w.Write(x); }
        Console.WriteLine($"{Out.Count} poses, {_fail} avisos");
    }

    static void Keep(string name, SoldierPose p)
    {
        var b = p.Bones; var d = new List<float> { p.WeaponAt.x, p.WeaponAt.y, p.WeaponAt.z, p.WeaponTurn.x, p.WeaponTurn.y, p.WeaponTurn.z, p.WeaponTurn.w, p.Shield ? 1 : 0, p.ShieldAt.x, p.ShieldAt.y, p.ShieldAt.z, p.ShieldTurn.x, p.ShieldTurn.y, p.ShieldTurn.z, p.ShieldTurn.w, (float)p.Weapon };
        for (int i = 0; i < b.Count; i++) { d.Add(b.P[i].x); d.Add(b.P[i].y); d.Add(b.P[i].z); d.Add(b.G[i].x); d.Add(b.G[i].y); d.Add(b.G[i].z); d.Add(b.G[i].w); if (float.IsNaN(d[^1])) Warn(name + ": NaN em " + _set.Bones[i]); }
        Out.Add((name, d.ToArray()));
    }
    static void Warn(string s) { _fail++; Console.WriteLine("  aviso: " + s); }
    static SoldierPose New(WeaponId w) { var p = new SoldierPose(_set, _grips); p.Equip(w); return p; }
    static MoveState At(float pitch = 0, bool aim = true, bool crouch = false) => new MoveState { Grounded = true, Aiming = aim, Pitch = pitch, Crouched = crouch };

    static void Still(string n, WeaponId w, float pitch, bool aim, bool crouch = false, bool shield = false)
    {
        var p = New(w); p.Shield = shield; var m = At(pitch, aim, crouch); m.Guard = shield ? 1 : 0; for (int i = 0; i < 90; i++) p.Update(Dt, m); Keep(n, p); if (aim) Grips(n, p, pitch); var q = p.Bones; Console.WriteLine($"  {n}: entre joelhos {(q.P[q.Calf[1]].x - q.P[q.Calf[0]].x) * 100:0} cm, entre pés {(q.P[q.Foot[1]].x - q.P[q.Foot[0]].x) * 100:0} cm, altura dos pés {q.P[q.Foot[0]].y * 100:0.0}/{q.P[q.Foot[1]].y * 100:0.0}");
    }
    static void Grips(string n, SoldierPose p, float pitch)
    {
        var b = p.Bones; string id = p.Weapon.ToString().ToLowerInvariant(); var f = p.WeaponTurn * new Vector3(0, 0, 1); float up = MathF.Asin(f.y) * 57.3f, side = MathF.Atan2(f.x, f.z) * 57.3f;
        float R(string g, int h) { var q = _grips.Get(id + g); return q == null ? 0 : (p.WeaponAt + p.WeaponTurn * q.At - b.P[h]).magnitude * 100; }
        float r = R(".r", b.Hand[1]), l = p.Shield || p.Hold == HoldKind.Knife ? 0 : R(".l", b.Hand[0]); Console.WriteLine($"{n,-14} mão dir {r:0.0} cm, esq {l:0.0} cm, cano {-up:0.0} graus (pedido {pitch:0}), lado {side:0.0}");
        if (r > 1.5f || l > 1.5f) Warn(n + ": mão fora da arma"); if (p.Hold != HoldKind.Knife && MathF.Abs(up + pitch) > 3) Warn(n + ": cano fora da mira");
    }
    static void Walk(string n, float speed, float ang, bool crouch, bool aim = true)
    {
        var p = New(WeaponId.Carbine); float a = ang * MathF.PI / 180; var v = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * speed; var m = At(0, aim, crouch); m.Velocity = v; int steps = 0; p.Stepped = (_, __) => steps++;
        for (int i = 0; i < 120; i++) p.Update(Dt, m); steps = 0; float slip = 0, planted = 0; var last = new Vector3[2]; var was = new bool[2]; float low = 9, high = 0; var kept = 0; float ph = p.Phase;
        for (int i = 0; i < 180; i++)
        {
            for (int s = 0; s < 2; s++) { last[s] = p.Bones.P[p.Bones.Ball[s]]; was[s] = p.Planted[s]; } p.Update(Dt, m);
            for (int s = 0; s < 2; s++) { var q = p.Bones.P[p.Bones.Ball[s]]; if (was[s] && p.Planted[s]) { var d = q - last[s] + v * Dt; d.y = 0; slip += d.magnitude; planted += Dt; } low = MathF.Min(low, q.y); }
            high = MathF.Max(high, p.Bones.P[p.Bones.Pelvis].y); if (kept < 4 && p.Phase >= kept * 0.25f && p.Phase < kept * 0.25f + 0.06f) { Keep($"{n}/{kept}", p); kept++; }
        }
        float sl = planted > 0 ? slip / planted : 0; Console.WriteLine($"{n,-10} {speed:0.0} m/s: pé no chão {planted / 6:0%}, escorrega {sl:0.00} m/s, {steps / 3f:0.0} passos/s, ponta mais baixa {low * 100:0.0} cm"); if (steps == 0) Warn(n + ": sem passos");
    }
    static void Act(string n, WeaponId w, Action<SoldierPose> go, float len, int shots)
    {
        var p = New(w); var m = At(); for (int i = 0; i < 60; i++) p.Update(Dt, m); go(p); int k = 0, total = (int)(len / Dt);
        for (int i = 0; i <= total; i++) { p.Update(Dt, m); if (i >= k * total / (shots - 1)) Keep($"{n}/{k++}", p); }
    }
    /// <summary>Quanto o punho dobra em relação ao antebraço e quanto as mãos se afastam da arma durante a coronhada.</summary>
    static void Butt(WeaponId w)
    {
        var p = New(w); var m = At(); for (int i = 0; i < 60; i++) p.Update(Dt, m); p.Swing(MeleeKind.Butt, 0.7f); var b = p.Bones; string id = w.ToString().ToLowerInvariant(); var s = "coronha " + id + ":";
        for (int i = 0; i < 42; i++) { p.Update(Dt, m); if (i % 5 != 0) continue; s += $" {i * Dt / 0.7f:0.00}"; for (int h = 1; h >= 0; h--) { var g = _grips.Get(id + (h == 1 ? ".r" : ".l")); float far = (p.WeaponAt + p.WeaponTurn * g.At - b.P[b.Hand[h]]).magnitude * 100; int k = Array.IndexOf(_set.Bones, h == 1 ? "middle_01_r" : "middle_01_l"), e = Array.IndexOf(_set.Bones, h == 1 ? "lowerarm_r" : "lowerarm_l"); var x = (b.P[k] - b.P[b.Hand[h]]).normalized; var y = (b.P[b.Hand[h]] - b.P[e]).normalized; s += $" {(h == 1 ? 'd' : 'e')}{MathF.Acos(Vector3.Dot(x, y)) * 57.3f:0}g/{far:0}cm"; } s += ";"; }
        Console.WriteLine(s);
    }
    static void Work() { var p = New(WeaponId.Carbine); var m = At(); for (int i = 0; i < 30; i++) p.Update(Dt, m); m.Working = true; for (int i = 0; i < 300; i++) { p.Update(Dt, m); if (i % 60 == 20) Keep($"bomba/{i / 60}", p); } }
    static void Jump()
    {
        var p = New(WeaponId.Carbine); var m = At(); m.Velocity = new Vector3(0, 0, 4.4f); for (int i = 0; i < 60; i++) p.Update(Dt, m); float vy = 6; m.Grounded = false; int k = 0;
        for (int i = 0; i < 60; i++) { vy -= 15 * Dt; m.Velocity = new Vector3(0, vy, 4.4f); m.Grounded = i > 48; if (m.Grounded) m.Velocity.y = 0; p.Update(Dt, m); if (i % 12 == 5) Keep($"pulo/{k++}", p); }
    }
}
