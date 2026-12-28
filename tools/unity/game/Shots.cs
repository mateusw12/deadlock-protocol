using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using Deadlock.Core; using Deadlock.Game; using UnityEngine; using PlayMode = Deadlock.UI.PlayMode; using Random = UnityEngine.Random;
/// <summary>Fotos dos mapas para o carregamento. Scout sorteia pontos de vista e grava miniaturas numeradas; Take fotografa as poses escolhidas. Sem HUD, arma nem soldados.</summary>
public static class Shots
{
    static GameHost H => GameHost.I; static MatchRun R => H != null ? H.Run : null; static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static void Say(string file, string s) => File.AppendAllText(file, s + "\n");
    static string F(float v) => v.ToString("0.00", C);

    static async Awaitable Open(string id)
    {
        var g = H.Settings.Clone(); g.Quality = QualityTier.Ultra; g.Mode = PerfMode.Performance; g.FpsLimit = 0; g.VSync = false; g.AutoResolution = false; g.Resolution = 1; g.Detail = DetailLevel.High; g.Shadows = ShadowLevel.Ultra; g.Reflections = true; H.S.Graphics.Apply(g);
        GameHost.Seed = 7; GameHost.Speed = 1; GameHost.Player = () => new Robot(); int at = Setups.Level(id).Index; var s = H.LastOf(PlayMode.Teams).Clone(); s.Mode = PlayMode.Teams; s.Level = at; s.PerTeam = s.Rivals = 1; s.Weather = H.Setup.Levels[at].Weathers[0]; H.StartMatch(s); await Awaitable.NextFrameAsync();
        while (!H.Ready) await Awaitable.NextFrameAsync(); H.S.Ui.ShowGame(); H.Resume(); await Awaitable.NextFrameAsync(); foreach (var e in R.Sim.Enemies) e.Frozen = true; R.Driver = null; var i = R.Input; i.Forward = i.Right = 0; i.Fire = i.Aim = i.Jump = i.Sprint = i.Crouch = false; Bare();
    }
    static void Bare() { H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.None; foreach (var r in R.Actors.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true; foreach (var c in UnityEngine.Object.FindObjectsByType<Deadlock.Characters.CharacterRig>()) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true; }
    static void Restore() { if (H == null) return; H.S.Ui.Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; foreach (var c in UnityEngine.Object.FindObjectsByType<Deadlock.Characters.CharacterRig>(FindObjectsInactive.Include)) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false; H.S.Graphics.Apply(H.Settings); }
    static async Awaitable Save(string file, int w, int q)
    {
        await Awaitable.EndOfFrameAsync(); var t = ScreenCapture.CaptureScreenshotAsTexture(); if (t.width == w) { File.WriteAllBytes(file, t.EncodeToJPG(q)); UnityEngine.Object.Destroy(t); await Awaitable.NextFrameAsync(); return; } var rt = RenderTexture.GetTemporary(w, w * 9 / 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); var old = RenderTexture.active; RenderTexture.active = rt; var o = new Texture2D(w, w * 9 / 16, TextureFormat.RGB24, false); o.ReadPixels(new UnityEngine.Rect(0, 0, o.width, o.height), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(file, o.EncodeToJPG(q)); UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(o); await Awaitable.NextFrameAsync();
    }

    public static string Scout(string folder, string levels, int each) { File.WriteAllText(folder + "/poses.txt", ""); Seek(folder, folder + "/poses.txt", levels, each); return "procurando"; }
    static async void Seek(string folder, string file, string levels, int each)
    {
        try
        {
            Setups.Level(0); var ids = levels != "" ? levels.Split(',') : H.Setup.Levels.Select(l => l.Id).Where(x => x != "village").ToArray();
            foreach (var id in ids)
            {
                await Open(id); var b = R.Stage.Bounds; Random.InitState(5); var got = new List<(float Score, Vector3 At, float Yaw, float Pitch)>(); float low = -R.Sim.Player.Pos.X, home = R.Sim.Player.Pos.Y;
                for (int i = 0; i < 30000 && got.Count < 3000; i++)
                {
                    var top = new Vector3(Random.Range(b.min.x, b.max.x), home + Random.Range(0.6f, 2.6f), Random.Range(b.min.z, b.max.z)); if (Physics.CheckSphere(top, 0.3f, Stage.Solid) || !Physics.Raycast(top, Vector3.down, out var h, 9, Stage.Solid) || h.normal.y < 0.9f) continue;
                    var at = h.point + Vector3.up * Random.Range(1.5f, 2.3f); if (Physics.CheckSphere(at, 0.5f, Stage.Solid)) continue; bool inside = Physics.Raycast(at, Vector3.up, 14, Stage.Solid); float yaw = Random.Range(0, 24) * 15, pitch = Random.Range(-6f, 5f); var turn = Quaternion.Euler(pitch, yaw, 0); float sum = 0, sq = 0, sky = 0; int n = 0; bool bad = false;
                    for (int x = -4; x <= 4 && !bad; x++) for (int y = -2; y <= 2; y++) { var d = turn * new Vector3(x * 0.27f, y * 0.24f, 1).normalized; float f = Physics.Raycast(at, d, out var q, 60, Stage.Solid) ? q.distance : 60; if (f < 1.6f) { bad = true; break; } if (f >= 60) sky++; f = Mathf.Min(f, 40); sum += f; sq += f * f; n++; }
                    if (bad || sky / n > 0.42f) continue; float mean = sum / n, dev = Mathf.Sqrt(Mathf.Max(0, sq / n - mean * mean)); if (mean < (inside ? 4 : 6)) continue; if (inside && sky > 0) continue; got.Add((dev + mean * 0.35f - sky / n * 8 + (inside ? 1000 : 0), at, yaw, pitch));
                }
                var pick = new List<(float Score, Vector3 At, float Yaw, float Pitch)>(); foreach (bool inside in new[] { true, false }) foreach (float gap in new[] { 12f, 7f, 4f }) foreach (var g in got.Where(x => x.Score > 500 == inside).OrderByDescending(x => x.Score)) { if (pick.Count >= (inside ? each * 2 / 3 : each)) break; if (pick.All(p => (p.At - g.At).magnitude > gap && (p.At - g.At).magnitude > 4 || Mathf.Abs(Mathf.DeltaAngle(p.Yaw, g.Yaw)) > 100 && (p.At - g.At).magnitude > 3)) pick.Add(g); }
                for (int k = 0; k < pick.Count; k++) { var p = pick[k]; R.Free = (p.At, p.Yaw, p.Pitch, 65); for (int i = 0; i < 25; i++) await Awaitable.NextFrameAsync(); await Save($"{folder}/{id}_{k:00}.jpg", 480, 80); Say(file, $"{id} {k} {F(p.At.x)} {F(p.At.y)} {F(p.At.z)} {F(p.Yaw)} {F(p.Pitch)}"); }
                Say(file, $"# {id}: candidatos {got.Count}, limites {b.min} {b.max}"); R.Free = null; Restore();
            }
            Say(file, "FIM");
        }
        catch (Exception e) { Say(file, "ERRO " + e); Restore(); }
    }

    /// <summary>Importação das fotos, fora do Play Mode: até 2048, comprimida, sem mipmaps nem streaming.</summary>
    public static string Import()
    {
        UnityEditor.AssetDatabase.Refresh(); int n = 0; foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Deadlock/Game/Resources/Game/Photos" }))
        {
            var t = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); t.textureType = UnityEditor.TextureImporterType.Default; t.sRGBTexture = true; t.maxTextureSize = 2048; t.textureCompression = UnityEditor.TextureImporterCompression.Compressed; t.mipmapEnabled = false; t.streamingMipmaps = false; t.npotScale = UnityEditor.TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.SaveAndReimport(); n++;
        }
        var one = Resources.Load<Texture2D>("Game/Photos/warehouse_1"); return $"{n} fotos, {one.width}x{one.height} {one.format}";
    }

    /// <summary>Lista: uma linha por foto, "fase número x y z yaw pitch campo". Grava em `folder`/fase_número.jpg.</summary>
    public static string Take(string list, string folder, string done) { File.WriteAllText(done, ""); Final(File.ReadAllLines(list), folder, done); return "fotografando"; }
    static async void Final(string[] lines, string folder, string done)
    {
        try
        {
            foreach (var g in lines.Where(l => l.Trim() != "").Select(l => l.Split(' ')).GroupBy(p => p[0]))
            {
                await Open(g.Key); foreach (var p in g) { float V(int i) => float.Parse(p[i], C); R.Free = (new Vector3(V(2), V(3), V(4)), V(5), V(6), V(7)); for (int i = 0; i < 150; i++) await Awaitable.NextFrameAsync(); await Save($"{folder}/{g.Key}_{p[1]}.jpg", 1920, 88); Say(done, g.Key + " " + p[1]); } R.Free = null; Restore();
            }
            Say(done, "FIM");
        }
        catch (Exception e) { Say(done, "ERRO " + e); Restore(); }
    }
}
