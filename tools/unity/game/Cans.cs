using System; using System.IO; using System.Collections.Generic; using System.Linq; using Deadlock.Core; using Deadlock.Game; using Deadlock.UI; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode;
/// <summary>Fotos dos extintores: na parede, na mão, soltando o jato, arremessados, furados e estourando. Tudo pela entrada do jogador.</summary>
public static class Cans
{
    sealed class Hands : IDriver
    {
        public bool Use, Spray, Throw, Fire; public float Yaw, Pitch; public SlotPick Slot;
        public void Drive(MatchRun run, PlayerInput i, float dt) { i.Yaw = Yaw; i.Pitch = Pitch; i.Interact = Use; i.Spray = Spray; i.Aim = Throw; i.Fire = Fire; if (Slot != SlotPick.None) i.Slot = Slot; Slot = SlotPick.None; }
    }
    public static string Run(string file, string folder, string level) { File.WriteAllText(file, ""); Go(file, folder, level); return "indo"; }
    static async void Go(string file, string folder, string level)
    {
        var h = GameHost.I; var me = new Hands(); var log = new List<string>();
        try
        {
            GameHost.Player = () => me; GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var r = h.Run; var sim = r.Sim; var p = sim.Player; foreach (var e in sim.Enemies) e.Frozen = true; await Awaitable.WaitForSecondsAsync(1);
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            Vec3 At(int prop) { var b = sim.Fixtures.LooseOf(prop); return b == null ? default : sim.Phys.GetPose(b.Body).Pos; }
            void Look(Vec3 at) { Vec3 d = at - p.Eye; me.Yaw = Mathf.Atan2(-d.X, -d.Z); me.Pitch = Mathf.Atan2(d.Y, Mathf.Sqrt(d.X * d.X + d.Z * d.Z)); }
            // Fica de frente para a parede do extintor, no lado que tem espaço.
            bool Stand(int prop, float far)
            {
                var c = Map.P(At(prop)); Vector3 best = default; float room = 0;
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { if (Physics.Raycast(c, d, 0.5f, Stage.Solid)) continue; float l = Physics.Raycast(c + d * 0.3f, d, out var hit, 7, Stage.Solid) ? hit.distance : 7; if (l > room) { room = l; best = d; } }
                if (room < far || !Physics.Raycast(c + best * far, Vector3.down, out var floor, 3, Stage.Solid)) return false;
                var at = floor.point; p.Respawn(new Vec3(-at.x, at.y, at.z), 0); return true;
            }
            foreach (var kind in CanisterDef.Ids)
            {
                var all = sim.Fixtures.Canisters.Where(c => c.Def == CanisterDef.Get(kind)).ToList(); log.Add($"{kind}: {all.Count} no mapa"); int held = -1;
                foreach (var c in all.ToList())
                {
                    if (!Stand(c.Prop, 1.5f)) { log.Add($"  {c.Prop} sem espaço"); continue; }
                    await Awaitable.WaitForSecondsAsync(0.3f); Look(At(c.Prop)); await Awaitable.WaitForSecondsAsync(0.5f);
                    if (held < 0)
                    {
                        held = c.Prop; await Snap($"ext_{kind}_1parede"); me.Use = true; await Awaitable.WaitForSecondsAsync(0.15f); me.Use = false; await Awaitable.WaitForSecondsAsync(0.8f); log.Add($"  na mão: {sim.Humans[0].Carry != null}");
                        me.Yaw += Mathf.PI; me.Pitch = -0.05f; await Awaitable.WaitForSecondsAsync(0.4f); await Snap($"ext_{kind}_2mao"); me.Spray = true; await Awaitable.WaitForSecondsAsync(1.7f); await Snap($"ext_{kind}_3jato"); await Awaitable.WaitForSecondsAsync(1.2f); await Snap($"ext_{kind}_4nuvem"); me.Spray = false; log.Add($"  carga {c.Charge:0.0} de {c.Def.Seconds}, nuvens {sim.Grenades.Clouds.Count}");
                        await Awaitable.WaitForSecondsAsync(0.3f); me.Throw = true; await Awaitable.WaitForSecondsAsync(0.7f); me.Throw = false; await Awaitable.WaitForSecondsAsync(0.2f); await Snap($"ext_{kind}_5arremesso"); await Awaitable.WaitForSecondsAsync(2);
                        continue;
                    }
                    me.Slot = SlotPick.Primary; await Awaitable.WaitForSecondsAsync(1); var was = At(c.Prop);
                    for (int k = 0; k < 40 && !c.Venting; k++) { Look(At(c.Prop)); me.Fire = true; await Awaitable.WaitForSecondsAsync(0.05f); me.Fire = false; await Awaitable.WaitForSecondsAsync(0.06f); }
                    await Awaitable.WaitForSecondsAsync(0.25f); await Snap($"ext_{kind}_6furo"); await Awaitable.WaitForSecondsAsync(1.2f); Look(At(c.Prop)); await Awaitable.WaitForSecondsAsync(0.2f); await Snap($"ext_{kind}_7solto"); log.Add($"  furado {c.Venting}, andou {Vec3.Distance(At(c.Prop), was):0.0} m");
                    for (int k = 0; k < 90 && sim.Fixtures.CanisterOf(c.Prop) != null && c.Charge > 0; k++) { Look(At(c.Prop)); me.Fire = true; await Awaitable.WaitForSecondsAsync(0.03f); me.Fire = false; await Awaitable.WaitForSecondsAsync(0.03f); }
                    await Snap($"ext_{kind}_8estouro"); await Awaitable.WaitForSecondsAsync(0.3f); await Snap($"ext_{kind}_9depois"); log.Add($"  estourou {sim.Fixtures.CanisterOf(c.Prop) == null}, carga {c.Charge:0.0}"); await Awaitable.WaitForSecondsAsync(3); break;
                }
            }
            h.LeaveGame(); h.S.Ui.ShowMenu(); File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { GameHost.Player = null; }
    }
    /// <summary>Só as mãos, momento a momento. `tune`: medidas de CanisterHold a experimentar, "Campo=x,y,z;Campo=n".</summary>
    public static string Hold(string file, string folder, string level, string tune) { File.WriteAllText(file, ""); Slow(file, folder, level, tune); return "indo"; }
    static async void Slow(string file, string folder, string level, string tune)
    {
        var h = GameHost.I; var me = new Hands(); var log = new List<string>();
        try
        {
            GameHost.Player = () => me; GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var r = h.Run; var sim = r.Sim; var p = sim.Player; foreach (var e in sim.Enemies) e.Frozen = true; await Awaitable.WaitForSecondsAsync(1);
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            Vec3 At(int prop) { var b = sim.Fixtures.LooseOf(prop); return b == null ? default : sim.Phys.GetPose(b.Body).Pos; }
            void Look(Vec3 at) { Vec3 d = at - p.Eye; me.Yaw = Mathf.Atan2(-d.X, -d.Z); me.Pitch = Mathf.Atan2(d.Y, Mathf.Sqrt(d.X * d.X + d.Z * d.Z)); }
            // Fica de frente para a parede do extintor, no lado que tem espaço.
            bool Stand(int prop, float far)
            {
                var c = Map.P(At(prop)); Vector3 best = default; float room = 0;
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { if (Physics.Raycast(c, d, 0.5f, Stage.Solid)) continue; float l = Physics.Raycast(c + d * 0.3f, d, out var hit, 7, Stage.Solid) ? hit.distance : 7; if (l > room) { room = l; best = d; } }
                if (room < far || !Physics.Raycast(c + best * far, Vector3.down, out var floor, 3, Stage.Solid)) return false;
                var at = floor.point; p.Respawn(new Vec3(-at.x, at.y, at.z), 0); return true;
            }
            var type = typeof(MatchRun).Assembly.GetType("Deadlock.Game.CanisterHold"); foreach (var s2 in tune.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) { var kv = s2.Split('='); var n = kv[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); type.GetField(kv[0], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, n.Length == 1 ? (object)n[0] : new Vector3(n[0], n[1], n[2])); }
            foreach (var kind in CanisterDef.Ids)
            {
                var c = sim.Fixtures.Canisters.FirstOrDefault(x => x.Def == CanisterDef.Get(kind) && Stand(x.Prop, 1.5f)); if (c == null) { log.Add("sem " + kind); continue; }
                await Awaitable.WaitForSecondsAsync(0.3f); Look(At(c.Prop)); await Awaitable.WaitForSecondsAsync(0.4f); me.Use = true; await Awaitable.WaitForSecondsAsync(0.15f); me.Use = false; await Awaitable.WaitForSecondsAsync(0.5f);
                me.Yaw += Mathf.PI; me.Pitch = -0.05f; await Awaitable.WaitForSecondsAsync(0.8f); await Snap($"mao_{kind}_0"); Time.timeScale = 0.25f; me.Spray = true;
                foreach (var (at, n) in new[] { (0.2f, 1), (0.34f, 2), (0.46f, 3), (0.6f, 4), (0.85f, 5), (1f, 6) }) { while (c.Open < at) await Awaitable.NextFrameAsync(); await Snap($"mao_{kind}_{n}"); }
                Time.timeScale = 1; await Awaitable.WaitForSecondsAsync(0.6f); await Snap($"mao_{kind}_7"); me.Spray = false; await Awaitable.WaitForSecondsAsync(0.6f); await Snap($"mao_{kind}_8"); me.Fire = true; await Awaitable.WaitForSecondsAsync(0.12f); await Snap($"mao_{kind}_9"); me.Fire = false; await Awaitable.WaitForSecondsAsync(1.2f); me.Use = true; await Awaitable.WaitForSecondsAsync(0.1f); me.Use = false; await Awaitable.WaitForSecondsAsync(0.6f); log.Add($"{kind}: carga {c.Charge:0.0}, nas mãos {sim.Humans[0].Carry != null}");
            }
            h.LeaveGame(); h.S.Ui.ShowMenu(); File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { GameHost.Player = null; Time.timeScale = 1; }
    }
    /// <summary>Estouro visto de longe, instante a instante, um de cada tipo.</summary>
    public static string Boom(string file, string folder, string level) { File.WriteAllText(file, ""); Pop(file, folder, level); return "indo"; }
    static async void Pop(string file, string folder, string level)
    {
        var h = GameHost.I; var me = new Hands(); var log = new List<string>();
        try
        {
            GameHost.Player = () => me; GameHost.Seed = 7; var s = h.LastOf(PlayMode.FreeForAll).Clone(); s.Mode = PlayMode.FreeForAll; s.Level = Setups.Level(level).Index; s.Players = 2; s.Weather = MatchWeather.Clear; h.StartMatch(s);
            while (!h.Ready) await Awaitable.NextFrameAsync(); h.S.Ui.ShowGame(); h.Resume(); var sim = h.Run.Sim; var p = sim.Player; foreach (var e in sim.Enemies) e.Frozen = true; await Awaitable.WaitForSecondsAsync(1);
            async Awaitable Snap(string n) { ScreenCapture.CaptureScreenshot($"{folder}/{n}.png"); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
            foreach (var kind in CanisterDef.Ids)
            {
                bool done = false;
                foreach (var c in sim.Fixtures.Canisters.Where(x => x.Def == CanisterDef.Get(kind)).ToList())
                {
                    var b = sim.Fixtures.LooseOf(c.Prop); if (b == null) continue; var at = Map.P(sim.Phys.GetPose(b.Body).Pos); Vector3 best = default; float room = 0;
                    for (int a = 0; a < 360; a += 15) { var d = Quaternion.Euler(0, a, 0) * Vector3.forward; if (Physics.SphereCast(at + d * 0.35f, 0.25f, d, out _, 4.6f, Stage.Solid) || Physics.Raycast(at, d, 0.4f, Stage.Solid)) continue; float side = Mathf.Min(Free(at + d * 2, Quaternion.Euler(0, 90, 0) * d), Free(at + d * 2, Quaternion.Euler(0, -90, 0) * d)); if (side > room) { room = side; best = d; } }
                    if (room <= 0 || !Physics.Raycast(at + best * 4.6f, Vector3.down, out var floor, 3, Stage.Solid)) continue;
                    var to = floor.point; p.Respawn(new Vec3(-to.x, to.y, to.z), 0); me.Slot = SlotPick.Primary; await Awaitable.WaitForSecondsAsync(1); float until = Time.time + 12; bool pierced = false;
                    while (c.Charge > 0 && sim.Fixtures.CanisterOf(c.Prop) != null && Time.time < until)
                    {
                        Vec3 d = sim.Phys.GetPose(b.Body).Pos - p.Eye; me.Yaw = Mathf.Atan2(-d.X, -d.Z); me.Pitch = Mathf.Atan2(d.Y, Mathf.Sqrt(d.X * d.X + d.Z * d.Z)); me.Fire = true; await Awaitable.WaitForSecondsAsync(0.03f); me.Fire = false; await Awaitable.WaitForSecondsAsync(0.03f);
                        if (c.Venting && !pierced) { pierced = true; await Awaitable.WaitForSecondsAsync(0.15f); await Snap($"pop_{kind}_0"); }
                    }
                    float born = Time.time; int n = 1; foreach (float t in new[] { 0.04f, 0.15f, 0.35f, 0.8f, 1.8f, 3.2f, 5 }) { while (Time.time - born < t) await Awaitable.NextFrameAsync(); await Snap($"pop_{kind}_{n++}"); }
                    log.Add($"{kind}: estourou {sim.Fixtures.CanisterOf(c.Prop) == null}"); done = true; break;
                }
                if (!done) log.Add(kind + ": sem lugar livre");
            }
            h.LeaveGame(); h.S.Ui.ShowMenu(); File.WriteAllText(file, string.Join("\n", log) + "\nFIM");
        }
        catch (Exception e) { File.WriteAllText(file, string.Join("\n", log) + "\nERRO " + e); }
        finally { GameHost.Player = null; }
    }
    static float Free(Vector3 from, Vector3 way) => Physics.Raycast(from, way, out var hit, 4, Stage.Solid) ? hit.distance : 4;
}
