using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using Deadlock.Core; using Deadlock.Game; using UnityEngine; using UnityEngine.Profiling; using PlayMode = Deadlock.UI.PlayMode; using Random = UnityEngine.Random;
/// <summary>Relevo das superfícies: acha pontos de vista por material, fotografa e mede ligado e desligado na mesma vista. Em Play Mode, por play.sh ou `ed.sh script run --file ../tools/unity/game/Relief.cs`. Sem HUD nem soldados.</summary>
public static class Relief
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null; static readonly CultureInfo C = CultureInfo.InvariantCulture; static readonly int Id = Shader.PropertyToID("_Relief"), Ice = Shader.PropertyToID("_Frost");
    static void Say(string file, string s) => File.AppendAllText(file, s + "\n");
    static string F(float v) => v.ToString("0.00", C);

    static void Tier(string tier) { var g = H.Settings.Clone(); g.Quality = (QualityTier)Enum.Parse(typeof(QualityTier), tier); g.Mode = PerfMode.Performance; g.FpsLimit = 0; g.VSync = false; g.AutoResolution = false; g.Resolution = 1; g.DynamicWeather = false; H.S.Graphics.Apply(g); }
    static async Awaitable Open(string id, string tier)
    {
        Tier(tier); GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); int at = Setups.Level(id).Index; var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = at; s.PerTeam = s.Rivals = 1; s.Weather = H.Setup.Levels[at].Weathers[0]; H.StartMatch(s); await Awaitable.NextFrameAsync();
        while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); await Awaitable.NextFrameAsync(); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; var i = R.Input; i.Forward = i.Right = 0; i.Fire = i.Aim = i.Jump = i.Sprint = i.Crouch = false;
        H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; foreach (var r in R.Actors.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true; foreach (var c in UnityEngine.Object.FindObjectsByType<Deadlock.Characters.CharacterRig>()) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        Time.timeScale = 0.02f; Own();
    }
    /// <summary>O Editor pinta de ciano o que ainda compila: foto ou medida tirada nessa hora não vale.</summary>
    static async Awaitable Ready() { for (int calm = 0, i = 0; calm < 8 && i < 9000; i++) { calm = UnityEditor.ShaderUtil.anythingCompiling ? 0 : calm + 1; await Awaitable.NextFrameAsync(); } }
    static void Close() { Time.timeScale = 1; if (H == null) return; if (R != null) Set("phdmn"); H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; H.S.Graphics.Apply(H.Settings); }

    // Materiais de parede e piso (Paint) com o relevo de fábrica; as fases dividem o mesmo material, então vale o valor da primeira leitura e Close() o devolve. Sem isso a segunda fase media desligado contra desligado.
    // marcas de Grime.cs à parte.
    static readonly Dictionary<Material, Vector4> own = new Dictionary<Material, Vector4>(), ice = new Dictionary<Material, Vector4>();
    static void Own() { foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (m.name.Contains("#") && m.HasProperty(Id)) { if (!own.ContainsKey(m)) own[m] = m.GetVector(Id); m.SetVector(Id, own[m]); if (m.name.EndsWith("#neve")) { if (!ice.ContainsKey(m)) ice[m] = m.GetVector(Ice); m.SetVector(Ice, ice[m]); } } }
    /// <summary>`mode`: letras do que fica ligado. p paralaxe, h mistura pela altura, d normal de detalhe, m marcas nas paredes, n neve nas pedras soltas. "-" desliga tudo.</summary>
    static void Set(string mode)
    {
        foreach (var kv in own) if (kv.Key != null) { var v = kv.Value; kv.Key.SetVector(Id, new Vector4(mode.Contains('p') ? v.x : 0, mode.Contains('h') ? v.y : 0, mode.Contains('d') ? v.z : 0, v.w)); }
        foreach (var kv in ice) if (kv.Key != null) kv.Key.SetVector(Ice, mode.Contains('n') ? kv.Value : Vector4.zero);
        foreach (var r in R.Stage.GetComponentsInChildren<Renderer>(true)) if (r.name == "Marcas") r.enabled = mode.Contains('m');
    }

    /// <summary>`each` pontos por material: de perto (1,4 m, um pouco de lado) e rasante (0,45 m da parede, ou 1,6 m de altura no piso). Grava poses e miniaturas.</summary>
    public static string Scout(string folder, string levels, string mats, int each) { File.WriteAllText(folder + "/poses.txt", ""); Seek(folder, folder + "/poses.txt", levels.Split(','), mats.Split(','), each); return "procurando"; }
    static async void Seek(string folder, string file, string[] levels, string[] mats, int each)
    {
        try
        {
            foreach (var id in levels)
            {
                await Open(id, "High"); Random.InitState(5); int n = 0; Physics.SyncTransforms();
                foreach (var mat in mats)
                {
                    var all = R.Stage.Level.Solids.Where(s => s.Visible && s.Mat == mat && s.Shape == SolidShape.Box && s.Rx == 0 && s.Rz == 0 && (s.S.Y > 1.8f ? Mathf.Max(s.S.X, s.S.Z) > 2.5f : s.S.X * s.S.Z > 12)).ToList(); if (all.Count == 0) continue; var got = new List<Vector3>();
                    for (int k = 0; k < 4000 && got.Count < each; k++)
                    {
                        var s = all[Random.Range(0, all.Count)]; var c = Map.P(s.P); var turn = Map.Euler(s.Rx, s.Ry, s.Rz); bool wall = s.S.Y > 1.8f;
                        if (!wall)
                        {
                            var g = c + turn * new Vector3(Random.Range(-0.45f, 0.45f) * s.S.X, s.S.Y / 2, Random.Range(-0.45f, 0.45f) * s.S.Z); if (got.Any(q => (q - g).magnitude < 6) || !Physics.Raycast(g + Vector3.up * 1.7f, Vector3.down, out var h, 2, Stage.Solid) || Mathf.Abs(h.point.y - g.y) > 0.03f || Physics.CheckSphere(g + Vector3.up * 1.6f, 0.5f, Stage.Solid)) continue;
                            float yaw = Random.Range(0, 24) * 15; var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (Physics.Raycast(g + Vector3.up * 0.5f, d, 7, Stage.Solid)) continue; got.Add(g); string f0 = $"{id} {mat}"; await Pose(folder, file, f0, n++, "perto", g + Vector3.up * 1.6f, yaw, 52); await Pose(folder, file, f0, n++, "lado", g + Vector3.up * 1.6f, yaw, 16); continue;
                        }
                        int side = Random.Range(0, 4); var nl = side == 0 ? Vector3.right : side == 1 ? Vector3.left : side == 2 ? Vector3.forward : Vector3.back; float wide = side < 2 ? s.S.Z : s.S.X, half = (side < 2 ? s.S.X : s.S.Z) / 2; if (wide < 2.5f) continue;
                        var nw = turn * nl; var along = Vector3.Cross(Vector3.up, nw); var at = c + nw * half + along * Random.Range(-0.4f, 0.4f) * wide; at.y = c.y + s.S.Y / 2 - 0.05f; if (!Physics.Raycast(at + nw * 1.2f, Vector3.down, out var floor, s.S.Y + 1, Stage.Solid)) continue; at.y = floor.point.y + 1.6f; if (Mathf.Abs(at.y - c.y) > s.S.Y / 2 - 0.2f) continue;
                        if (got.Any(q => (q - at).magnitude < 5) || Physics.CheckSphere(at + nw * 1.4f, 0.45f, Stage.Solid) || !Physics.Raycast(at + nw * 1.4f, -nw, out var hit, 3, Stage.Solid) || Mathf.Abs(hit.distance - 1.4f) > 0.03f) continue; float sgn = Random.value < 0.5f ? -1 : 1; if (Physics.Raycast(at + nw * 0.45f, along * sgn, 4, Stage.Solid)) sgn = -sgn; if (Physics.Raycast(at + nw * 0.45f, along * sgn, 4, Stage.Solid)) continue;
                        got.Add(at); float yn = Quaternion.LookRotation(-nw).eulerAngles.y, ya = Quaternion.LookRotation(along * sgn - nw * 0.18f).eulerAngles.y; string f = $"{id} {mat}"; await Pose(folder, file, f, n++, "perto", at + nw * 1.4f, yn + 22, 4); await Pose(folder, file, f, n++, "lado", at + nw * 0.45f, ya, 3);
                    }
                }
                R.Free = null; Close();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); Close(); }
    }
    /// <summary>Uma pose de frente para cada marca de parede (malha "Marcas" de Grime.cs), até `each` por fase, e quantas há.</summary>
    public static string Marks(string folder, string levels, int each) { File.WriteAllText(folder + "/marcas.txt", ""); Walls(folder, folder + "/marcas.txt", levels.Split(','), each); return "procurando"; }
    static async void Walls(string folder, string file, string[] levels, int each)
    {
        try
        {
            foreach (var id in levels)
            {
                await Open(id, "High"); Set("phdm"); var r = R.Stage.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == "Marcas"); if (r == null) { Say(file, $"# {id}: nenhuma"); Close(); continue; }
                var v = r.sharedMesh.vertices; var nor = r.sharedMesh.normals; int all = v.Length / 4; Say(file, $"# {id}: {all} marcas");
                for (int k = 0, n = 0; k < all && n < each; k++, n++) { int q = Mathf.Min(all - 1, n * all / Mathf.Min(each, all)); var c = (v[q * 4] + v[q * 4 + 2]) / 2; var o = nor[q * 4]; float far = Physics.Raycast(c + o * 0.05f, o, out var h, 3.2f, Stage.Solid) ? h.distance - 0.3f : 3.2f; await Pose(folder, file, $"{id} marca", q, "perto", c + o * Mathf.Max(far, 0.6f), Quaternion.LookRotation(-o).eulerAngles.y, 0); }
                R.Free = null; Close();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); Close(); }
    }
    /// <summary>Pedras e troncos soltos (`ids`): até `each` de cada por fase, de perto (2,4 m) e a 15 m, só onde a vista está livre.</summary>
    public static string Stones(string folder, string levels, string ids, int each) { File.WriteAllText(folder + "/pedras.txt", ""); Rocks(folder, folder + "/pedras.txt", levels.Split(','), ids.Split(','), each); return "procurando"; }
    static async void Rocks(string folder, string file, string[] levels, string[] ids, int each)
    {
        try
        {
            foreach (var id in levels)
            {
                await Open(id, "High"); Physics.SyncTransforms(); int n = 0;
                foreach (var prop in ids)
                {
                    int got = 0;
                    foreach (var p in R.Stage.Level.Props.Where(p => p.Id == prop))
                    {
                        if (got >= each) break; var c = Map.P(p.P) + Vector3.up * (Props.Get(prop).Size.Y * p.Scale * 0.6f);
                        bool Look(float far, float up, out Vector3 eye, out float yaw, out float pitch)
                        {
                            for (int k = 0; k < 24; k++) { var d = Quaternion.Euler(0, k * 15, 0) * Vector3.forward; eye = c - d * far + Vector3.up * up; if (Physics.CheckSphere(eye, 0.35f, Stage.Solid)) continue; if (Physics.Linecast(eye, c, out var h, Stage.Solid) && (h.point - c).magnitude > 1.8f) continue; var a = Quaternion.LookRotation(c - eye).eulerAngles; yaw = a.y; pitch = a.x; return true; }
                            eye = default; yaw = pitch = 0; return false;
                        }
                        if (!Look(2.4f, 0.8f, out var e, out var y, out var x) || !Look(15, 0.9f, out var e2, out var y2, out var x2)) continue; got++; await Pose(folder, file, $"{id} {prop}", n++, "perto", e, y, x); await Pose(folder, file, $"{id} {prop}", n++, "longe", e2, y2, x2);
                    }
                }
                R.Free = null; Close();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); Close(); }
    }
    static async Awaitable Pose(string folder, string file, string head, int n, string kind, Vector3 at, float yaw, float pitch)
    {
        R.Free = (at, yaw, pitch, 70); for (int i = 0; i < 30; i++) await Awaitable.NextFrameAsync(); await Ready(); await Save($"{folder}/{head.Replace(' ', '_')}_{n:00}_{kind}.jpg", 480); Say(file, $"{head} {n} {kind} {F(at.x)} {F(at.y)} {F(at.z)} {F(yaw)} {F(pitch)} 70");
    }
    static async Awaitable Save(string file, int w)
    {
        await Awaitable.EndOfFrameAsync(); var t = ScreenCapture.CaptureScreenshotAsTexture(); if (w >= t.width) { File.WriteAllBytes(file, file.EndsWith(".png") ? t.EncodeToPNG() : t.EncodeToJPG(94)); UnityEngine.Object.Destroy(t); return; }
        var rt = RenderTexture.GetTemporary(w, w * 9 / 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); var old = RenderTexture.active; RenderTexture.active = rt; var o = new Texture2D(w, w * 9 / 16, TextureFormat.RGB24, false); o.ReadPixels(new UnityEngine.Rect(0, 0, o.width, o.height), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(file, o.EncodeToJPG(82)); UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(o);
    }

    /// <summary>`list`: linhas de Scout escolhidas. Uma foto por nível e modo; modos separados por vírgula.</summary>
    public static string Shoot(string list, string folder, string tiers, string modes, string done) { File.WriteAllText(done, ""); Snap(File.ReadAllLines(list), folder, tiers.Split(','), modes.Split(','), done, 0); return "fotografando"; }
    /// <summary>Tempo de placa por vista e modo, em `rounds` voltas alternadas de 60 quadros.</summary>
    public static string Cost(string list, string tiers, string modes, int rounds, string done) { File.WriteAllText(done, ""); Snap(File.ReadAllLines(list), null, tiers.Split(','), modes.Split(','), done, rounds); return "medindo"; }
    static async void Snap(string[] lines, string folder, string[] tiers, string[] modes, string done, int rounds)
    {
        try
        {
            // DrawOpaqueObjects é o passe das superfícies; FrameTiming dá o quadro inteiro da placa.
            var pass = Sampler.Get("DrawOpaqueObjects").GetRecorder(); pass.enabled = true; var ft = new FrameTiming[1];
            foreach (var g in lines.Where(l => l.Trim() != "").Select(l => l.Split(' ')).GroupBy(p => p[0]))
            {
                await Open(g.Key, tiers[0]);
                foreach (var tier in tiers)
                {
                    Tier(tier); for (int i = 0; i < 40; i++) await Awaitable.NextFrameAsync();
                    foreach (var p in g)
                    {
                        float V(int i) => float.Parse(p[i], C); R.Free = (new Vector3(V(4), V(5), V(6)), V(7), V(8), V(9)); for (int i = 0; i < 40; i++) await Awaitable.NextFrameAsync(); await Ready(); string name = $"{p[0]}_{p[1]}_{p[2]}_{p[3]}";
                        if (rounds == 0) { foreach (var m in modes) { Set(m); await Awaitable.NextFrameAsync(); await Ready(); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); await Save($"{folder}/{name}_{tier}_{(m == "-" ? "antes" : m)}.png", 9999); } continue; }
                        var opaque = modes.Select(_ => new List<float>()).ToArray(); var whole = modes.Select(_ => new List<float>()).ToArray();
                        for (int r = 0; r < rounds; r++) for (int k = 0; k < modes.Length; k++) { int m = r % 2 == 0 ? k : modes.Length - 1 - k; Set(modes[m]); await Awaitable.NextFrameAsync(); if (r == 0) await Ready(); for (int i = 0; i < 12; i++) await Awaitable.NextFrameAsync(); for (int i = 0; i < 60; i++) { await Awaitable.NextFrameAsync(); if (pass.gpuElapsedNanoseconds > 0) opaque[m].Add(pass.gpuElapsedNanoseconds * 1e-6f); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) whole[m].Add((float)ft[0].gpuFrameTime); } }
                        float Mid(List<float> l) { if (l.Count == 0) return -1; l.Sort(); return l[l.Count / 2]; } Say(done, $"{tier} {name} | " + string.Join(" | ", modes.Select((m, k) => $"{m}: opacos {F(Mid(opaque[k]))} quadro {F(Mid(whole[k]))}")));
                    }
                }
                R.Free = null; Close(); Say(done, "ok " + g.Key);
            }
            Say(done, "FIM");
        }
        catch (Exception e) { Say(done, "ERRO " + e); Close(); }
    }
}
