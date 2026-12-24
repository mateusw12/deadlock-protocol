using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Deadlock.Characters;
using Deadlock.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Deadlock.Render.Dev
{
    /// <summary>
    /// Cena de demonstração, só no Editor. Em jogo, Run("tiers" | "fx" | "weather" | "measure" | "alloc") roda um roteiro e grava capturas de 1920 x 1080 em Folder.
    /// Sem roteiro, dispara os efeitos em rodízio.
    /// </summary>
    public sealed class RenderDemo : MonoBehaviour
    {
        public static RenderDemo Instance { get; private set; }
        public static string Folder = "";
        public static bool Busy { get; private set; }
        public static readonly StringBuilder Report = new StringBuilder();

        public Camera Cam; public Light Sun; public Texture Sky; public Vector4 Area = new Vector4(-22, -14, 22, 16);
        public GraphicsDirector Director { get; private set; } public Fx Effects { get; private set; } public Weather Climate { get; private set; }

        private readonly GameSettings settings = new GameSettings { AutoResolution = false, Mode = PerfMode.Performance, FpsLimit = 0 };
        private readonly CharacterRig[] men = new CharacterRig[2]; private RenderTexture target; private Texture2D read; private float next; private int turn;
        private static readonly Vector3 Eye = new Vector3(-1.5f, 1.75f, -9.5f), Aim = new Vector3(1.2f, 1.5f, 3);
        // Painéis da parede do fundo: concreto, metal, madeira, tijolo.
        private static readonly float[] PanelX = { -9, -4.5f, 0, 4.5f }; private static readonly SurfaceKind[] PanelKind = { SurfaceKind.Concrete, SurfaceKind.Metal, SurfaceKind.Wood, SurfaceKind.Concrete };
        private const float WallZ = 7.85f;

        private void Start()
        {
            Instance = this; Busy = false; Application.runInBackground = true;
            target = new RenderTexture(new RenderTextureDescriptor(1920, 1080, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.D24_UNorm_S8_UInt)) { name = "Captura" }; read = new Texture2D(1920, 1080, TextureFormat.RGB24, false); Cam.targetTexture = target;
            Director = GraphicsDirector.Create(transform); Effects = Fx.Create(transform); Climate = Weather.Create(transform); Director.Attach(Cam); Effects.SetView(Cam); Climate.SetView(Cam); Director.Apply(settings);
            Climate.Begin(new Air
            {
                Sun = Sun, SunColor = new Color(1, 0.93f, 0.82f), SunIntensity = 3, Sky = Sky, SkyExposure = 1, SkyRotation = 6, Up = new Color(0.62f, 0.74f, 0.95f) * 0.62f, Side = new Color(0.72f, 0.72f, 0.7f) * 0.46f, Down = new Color(0.4f, 0.36f, 0.32f) * 0.3f,
                Fog = new Color(0.6f, 0.65f, 0.7f), FogNear = 35, FogFar = 230, Dust = 0.0012f
            }, WeatherKind.Clear, 7);
            Physics.SyncTransforms(); Climate.BuildShelter(new Bounds(new Vector3((Area.x + Area.z) / 2, 4, (Area.y + Area.w) / 2), new Vector3(Area.z - Area.x, 10, Area.w - Area.y)), ~0, 0.25f);
            for (int i = 0; i < 2; i++)
            {
                men[i] = CharacterRig.Create(i == 0 ? SquadId.Police : SquadId.Rust, EnemyKind.Scout, transform); if (men[i] == null) continue;
                men[i].Equip(WeaponId.Carbine); men[i].transform.position = i == 0 ? new Vector3(-3.1f, 0, -4.2f) : new Vector3(0.6f, 0, -3.6f);
                men[i].Drive(new MoveState { Yaw = i == 0 ? 150 : 215, Grounded = true, Aiming = i == 1 });
            }
            Look(Eye, Aim);
        }

        private void OnDestroy() { Instance = null; if (target != null) { Cam.targetTexture = null; target.Release(); Destroy(target); } Destroy(read); }

        private void Look(Vector3 from, Vector3 to, float fov = 60) { Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); Cam.fieldOfView = fov; }

        private void Update()
        {
            if (Busy || Time.time < next) return; next = Time.time + 0.9f; var p = new Vector3(PanelX[turn % 4] + UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(0.6f, 2.2f), WallZ);
            var gun = men[turn & 1] != null ? men[turn & 1].Muzzle.position : Eye; Shoot(gun, p, PanelKind[turn % 4], WeaponId.Carbine); if (++turn % 12 == 0) Effects.Explosion(new Vector3(-6, 0.1f, 3), Vector3.up);
        }

        private void Shoot(Vector3 from, Vector3 to, SurfaceKind s, WeaponId w) { var d = (to - from).normalized; Effects.Muzzle(from, d, w); Effects.Tracer(from, to); Effects.Impact(to, Vector3.back, s, d); Effects.Shell(from - d * 0.4f, Vector3.Cross(Vector3.up, d), w); }

        // ---------------------------------------------------------------- roteiros

        public void Run(string plan) { if (Busy) return; Busy = true; Report.Clear(); StartCoroutine(Guard(plan)); }

        private IEnumerator Guard(string plan)
        {
            var body = plan switch { "tiers" => Tiers(), "fx" => Efeitos(), "boom" => Boom(), "smoke" => Smoke(), "weather" => Skies(), "measure" => Measure(), "alloc" => Alloc(), "governor" => Adapt(), _ => null };
            if (body == null) { Report.Append("roteiro desconhecido"); Busy = false; yield break; }
            while (true) { bool more; try { more = body.MoveNext(); } catch (Exception e) { Report.AppendLine("EXCEÇÃO " + e); break; } if (!more) break; yield return body.Current; }
            Time.captureDeltaTime = 0; Time.timeScale = 1; Busy = false;
        }

        private void Use(QualityTier t, bool reduce = false, bool blood = true) { settings.Quality = t; settings.ReduceEffects = reduce; settings.Blood = blood; Director.Apply(settings); }

        private IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame(); var old = RenderTexture.active; RenderTexture.active = target; read.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = old;
            var px = read.GetRawTextureData<byte>(); double sum = 0; int white = 0, black = 0, pink = 0, n = 0;
            for (int i = 0; i + 2 < px.Length; i += 3 * 37) { int r = px[i], g = px[i + 1], b = px[i + 2]; sum += r * 0.21 + g * 0.72 + b * 0.07; if (r > 250 && g > 250 && b > 250) white++; if (r < 4 && g < 4 && b < 4) black++; if (r > 200 && b > 200 && g < 60) pink++; n++; }
            File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), read.EncodeToJPG(90)); Report.AppendLine($"{name}: média {sum / n:0}, branco {100.0 * white / n:0.0}%, preto {100.0 * black / n:0.0}%, rosa {100.0 * pink / n:0.00}%");
        }

        private IEnumerator Tiers()
        {
            Climate.Set(WeatherKind.Clear, 0); Look(Eye, Aim);
            foreach (QualityTier t in Enum.GetValues(typeof(QualityTier))) { Effects.Clear(); Use(t); yield return Frames(50); yield return Shot("nivel_" + t.ToString().ToLowerInvariant()); }
        }

        private IEnumerator Efeitos()
        {
            Climate.Set(WeatherKind.Clear, 0); Use(QualityTier.High); Effects.Clear(); Effects.WarmUp(); Look(Eye, Aim); yield return Frames(40); Time.captureDeltaTime = 1f / 60;
            // Clarão de lado e de frente.
            var gun = men[1].Muzzle.position; var dir = new Vector3(-0.92f, 0, -0.1f).normalized; Look(gun + new Vector3(-0.2f, 0.12f, -2.1f), gun + new Vector3(-0.3f, -0.1f, 0), 50); yield return Frames(12);
            Effects.Muzzle(gun, dir, WeaponId.Carbine); Effects.Shell(gun + new Vector3(0.45f, 0, -0.05f), Vector3.back, WeaponId.Carbine); yield return Shot("fx_clarao_lado"); yield return Frames(6); yield return Shot("fx_clarao_depois");
            Effects.Muzzle(gun, new Vector3(0, 0, -1), WeaponId.Precision); yield return Shot("fx_clarao_frente"); yield return Frames(30);
            // Traçante e impacto em cada material, de perto.
            for (int m = 0; m < 4; m++)
            {
                var at = new Vector3(PanelX[m], 1.4f, WallZ); Look(at + new Vector3(-1.1f, 0.25f, -1.5f), at, 50); yield return Frames(10);
                for (int i = 0; i < 5; i++) { var p = at + new Vector3((i % 3 - 1) * 0.32f, (i / 3 - 0.5f) * 0.4f, 0); Effects.Impact(p, Vector3.back, PanelKind[m], new Vector3(0.25f, -0.05f, 0.96f)); yield return Frames(i == 4 ? 1 : 3); }
                yield return Shot("fx_impacto_" + new[] { "concreto", "metal", "madeira", "tijolo" }[m]); yield return Frames(150); yield return Shot("fx_furos_" + new[] { "concreto", "metal", "madeira", "tijolo" }[m]);
            }
            Look(new Vector3(-2, 1.6f, -5.5f), new Vector3(-3, 1.2f, 3)); yield return Frames(8); Effects.Muzzle(new Vector3(-5.8f, 1.4f, -1), new Vector3(0.6f, 0, 0.8f), WeaponId.Lmg); Effects.Tracer(new Vector3(-5.8f, 1.4f, -1), new Vector3(1, 1.3f, WallZ)); yield return Shot("fx_tracante"); yield return Frames(20);
            var rk = new Vector3(-4.5f, 1.4f, WallZ); Look(rk + new Vector3(-2.4f, 0.3f, -2.6f), rk, 55); yield return Frames(6); Effects.Impact(rk, Vector3.back, SurfaceKind.Metal, new Vector3(0.96f, 0, 0.27f)); yield return Frames(1); yield return Shot("fx_ricochete"); yield return Frames(20);
            // Sangue com e sem a opção.
            foreach (bool on in new[] { true, false })
            {
                Effects.Clear(); Use(QualityTier.High, false, on); var chest = new Vector3(4.5f, 1.35f, 6.4f); Look(chest + new Vector3(-2.2f, 0.2f, -1.6f), chest + new Vector3(0, -0.2f, 0.8f), 50); yield return Frames(8);
                Effects.Body(chest, Vector3.forward, 60, true, true, false); yield return Frames(5); yield return Shot(on ? "fx_sangue" : "fx_sangue_desligado"); if (on) { Effects.Pool(chest + new Vector3(0, -1, 0)); yield return Frames(300); yield return Shot("fx_poca"); }
            }
            Use(QualityTier.High); Effects.Clear(); var pane = new Vector3(-1.5f, 1.3f, 4); Look(pane + new Vector3(-1.8f, 0.3f, -2.4f), pane, 55); yield return Frames(8); Effects.GlassBreak(pane, Vector3.right * 1.6f, Vector3.up * 1.8f, Vector3.forward); yield return Frames(9); yield return Shot("fx_vidro"); yield return Frames(70); yield return Shot("fx_vidro_chao");
            Effects.Spark(new Vector3(-1.5f, 2.2f, 4)); yield return Frames(6); yield return Shot("fx_curto"); yield return Frames(40);
            Look(new Vector3(-1.5f, 0.9f, 0.4f), new Vector3(-1.5f, 0.1f, 3)); yield return Frames(20); Effects.Step(new Vector3(-1.5f, 0, 2.6f), SurfaceKind.Dirt, 1); yield return Frames(14); yield return Shot("fx_passo");
        }

        private IEnumerator Boom()
        {
            Climate.Set(WeatherKind.Clear, 0); Use(QualityTier.High); Effects.Clear(); Look(new Vector3(-9, 2, -7), new Vector3(-6.5f, 1.2f, 5)); yield return Frames(40); Time.captureDeltaTime = 1f / 60;
            Effects.Explosion(new Vector3(-6.2f, 0.08f, 4.6f), Vector3.up); int[] at = { 2, 6, 14, 30, 70, 160, 480 }; int f = 0; foreach (int a in at) { yield return Frames(a - f); f = a; yield return Shot("fx_explosao_" + a.ToString("000")); }
            Use(QualityTier.High, true); Effects.Clear(); yield return Frames(20); Effects.Explosion(new Vector3(-6.2f, 0.08f, 4.6f), Vector3.up); yield return Frames(6); yield return Shot("fx_explosao_reduzida");
            Use(QualityTier.Low); Effects.Clear(); yield return Frames(30); Effects.Explosion(new Vector3(-6.2f, 0.08f, 4.6f), Vector3.up); yield return Frames(14); yield return Shot("fx_explosao_low"); Use(QualityTier.High); Effects.Clear(); yield return Frames(20);
            Effects.Flash(new Vector3(-6, 0.5f, 3)); ScreenBlind.Flash(); yield return Frames(2); yield return Shot("fx_clarao_granada"); for (int i = 0; i < 30; i++) { ScreenBlind.Set(1 - i / 40f, false); yield return null; } yield return Shot("fx_cegueira"); ScreenBlind.Set(0, false);
        }

        private static readonly byte[] Cells = Dome();
        // Grade cheia em forma de cúpula, como a simulação entrega em campo aberto.
        private static byte[] Dome()
        {
            int X = Volumetrics.CellsX, Y = Volumetrics.CellsY; var b = new byte[X * Y * X];
            for (int z = 0; z < X; z++) for (int y = 0; y < Y; y++) for (int x = 0; x < X; x++) { float dx = x - 6, dz = z - 6; b[x + X * (y + Y * z)] = (byte)(dx * dx + dz * dz + y * y * 1.4f < 38 ? 255 : 0); }
            return b;
        }

        private IEnumerator Smoke()
        {
            Climate.Set(WeatherKind.Clear, 0); foreach (var t in new[] { QualityTier.Low, QualityTier.Medium, QualityTier.High, QualityTier.Ultra })
            {
                Use(t); Effects.Clear(); Look(new Vector3(-9, 1.8f, -8), new Vector3(-5, 1.3f, 3)); yield return Frames(20); Time.captureDeltaTime = 1f / 60; var at = new Vector3(-5, 0, 2.5f); Effects.SmokePop(at);
                for (int i = 0; i < 150; i++) { float a = i / 60f; Volumetrics.SetSmoke(1, at, Mathf.Lerp(1.2f, 3.9f, 1 - Mathf.Exp(-a * 2.2f)), Mathf.Min(1, a * 1.6f), a, 0.6f, Cells); if (t == QualityTier.High && i == 12) yield return Shot("fx_fumaca_abrindo"); yield return null; }
                yield return Shot("fx_fumaca_" + t.ToString().ToLowerInvariant());
                if (t == QualityTier.High) { for (int i = 0; i < 4; i++) Effects.Tracer(new Vector3(-9, 1.5f, -7), new Vector3(-5 + i * 0.5f, 1.2f + i * 0.2f, WallZ)); for (int i = 0; i < 5; i++) { Volumetrics.SetSmoke(1, at, 3.9f, 1, 2.6f, 0.6f, Cells); yield return null; } yield return Shot("fx_fumaca_furada"); }
                Volumetrics.RemoveSmoke(1); Time.captureDeltaTime = 0;
            }
        }

        private IEnumerator Skies()
        {
            Use(QualityTier.High); Effects.Clear(); Look(Eye, Aim); Time.captureDeltaTime = 1f / 60;
            foreach (WeatherKind w in Enum.GetValues(typeof(WeatherKind))) { Climate.Set(w, 0); yield return Frames(60); yield return Shot("clima_" + w.ToString().ToLowerInvariant()); }
            Climate.Set(WeatherKind.Storm, 0); bool hit = false; void On(Vector3 p, float s) { hit = true; Report.AppendLine($"raio a {p.magnitude:0} m, trovão em {s:0.0} s"); } Climate.Thunder += On; for (int i = 0; i < 1800 && !hit; i++) yield return null; Climate.Thunder -= On; yield return Frames(1); yield return Shot("clima_raio");
            yield return Frames(80); Look(new Vector3(14, 1.7f, 5.5f), new Vector3(3, 1.2f, -5)); yield return Frames(30); yield return Shot("clima_abrigo"); Look(new Vector3(-6, 1.5f, -7), new Vector3(-5.5f, 0, -3)); yield return Frames(30); yield return Shot("clima_pocas");
            Climate.Set(WeatherKind.Clear, 4); yield return Frames(120); yield return Shot("clima_transicao"); yield return Frames(200); Climate.Set(WeatherKind.Clear, 0);
        }

        // ---------------------------------------------------------------- medidas

        private IEnumerator Measure()
        {
            Report.AppendLine("nível;textura MB;malha MB;alvos MB;placa MB;textura pedida MB;quadro ms;1% pior ms;placa ms;faces mil");
            using var tex = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory"); using var mesh = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Mesh Memory"); using var rt = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Render Textures Bytes"); using var gfx = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory"); using var tri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            Climate.Set(WeatherKind.Storm, 0); Look(Eye, Aim); var times = new List<float>(400); var gpu = new FrameTiming[1];
            foreach (QualityTier t in Enum.GetValues(typeof(QualityTier)))
            {
                Use(t); Effects.Clear(); yield return Frames(90); yield return Resources.UnloadUnusedAssets(); yield return Frames(30); times.Clear(); double g = 0; int gn = 0; var at = new Vector3(-5, 0, 2.5f);
                for (int i = 0; i < 400; i++)
                {
                    // Pior caso da cena: chuva, uma fumaça, tiro contínuo e duas explosões.
                    Volumetrics.SetSmoke(1, at, 3.9f, 1, i / 60f, 0.6f, Cells); if (i % 6 == 0) Shoot(men[1].Muzzle.position, new Vector3(PanelX[i / 6 % 4], 1.4f, WallZ), PanelKind[i / 6 % 4], WeaponId.Carbine); if (i == 60 || i == 220) Effects.Explosion(new Vector3(3, 0.1f, 5), Vector3.up);
                    FrameTimingManager.CaptureFrameTimings(); yield return null; times.Add(Time.unscaledDeltaTime * 1000); if (FrameTimingManager.GetLatestTimings(1, gpu) > 0 && gpu[0].gpuFrameTime > 0) { g += gpu[0].gpuFrameTime; gn++; }
                }
                float sum = 0; foreach (var x in times) sum += x; times.Sort(); const double MB = 1048576.0;
                Report.AppendLine($"{t};{tex.LastValue / MB:0};{mesh.LastValue / MB:0};{rt.LastValue / MB:0};{gfx.LastValue / MB:0};{Texture.desiredTextureMemory / MB:0};{sum / times.Count:0.0};{times[(int)(times.Count * 0.99f)]:0.0};{(gn > 0 ? (g / gn).ToString("0.0") : "sem dado")};{tri.LastValue / 1000}");
                Volumetrics.RemoveSmoke(1);
            }
            Report.AppendLine($"placa: {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB, sugerido {GraphicsDirector.Suggest()}"); Climate.Set(WeatherKind.Clear, 0); Use(QualityTier.High); Effects.Clear();
        }

        /// <summary>Bytes que cada chamada aloca, já aquecida.</summary>
        private IEnumerator Alloc()
        {
            Use(QualityTier.High); Effects.Clear(); yield return Frames(5); var p = new Vector3(-9, 1.4f, WallZ); var calls = new (string, Action)[]
            {
                ("Muzzle", () => Effects.Muzzle(p, Vector3.back, WeaponId.Carbine)), ("Tracer", () => Effects.Tracer(p, Eye)), ("Shell", () => Effects.Shell(p + Vector3.back, Vector3.right, WeaponId.Carbine)), ("Impact", () => Effects.Impact(p, Vector3.back, SurfaceKind.Concrete, new Vector3(0.95f, 0, 0.3f))), ("Impact metal", () => Effects.Impact(p, Vector3.back, SurfaceKind.Metal, new Vector3(0.95f, 0, 0.3f))),
                ("Body", () => Effects.Body(p + Vector3.back, Vector3.forward, 50, true, true, true)), ("Pool", () => Effects.Pool(p + Vector3.back)), ("GlassBreak", () => Effects.GlassBreak(p + Vector3.back, Vector3.right, Vector3.up, Vector3.forward)), ("Spark", () => Effects.Spark(p + Vector3.back)), ("Step", () => Effects.Step(p + Vector3.back, SurfaceKind.Dirt, 1)),
                ("Explosion", () => Effects.Explosion(p + Vector3.back * 3, Vector3.zero)), ("Flash", () => Effects.Flash(p + Vector3.back * 3)), ("SmokePop", () => Effects.SmokePop(p + Vector3.back * 3)), ("Bomb", () => Effects.Bomb(p + Vector3.back * 3)),
            };
            foreach (var (name, act) in calls) { for (int i = 0; i < 30; i++) act(); yield return null; yield return null; long a = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 50; i++) act(); a = GC.GetAllocatedBytesForCurrentThread() - a; Report.AppendLine($"{name}: {a / 50.0:0.#} bytes por chamada"); }
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); yield return Frames(20); long max = 0; for (int i = 0; i < 60; i++) { Effects.Impact(p, Vector3.back, SurfaceKind.Metal, new Vector3(0.95f, 0, 0.3f)); yield return null; max = Math.Max(max, gc.LastValue); } Report.AppendLine($"quadro com efeitos, Editor inteiro: até {max} bytes; marcas {Effects.MarkCount} de {TierDef.Of(QualityTier.High).Marks}");
            Effects.Clear();
        }

        /// <summary>Força quadros lentos e confere que o governador baixa a resolução, corta e devolve no asset em uso.</summary>
        private IEnumerator Adapt()
        {
            settings.AutoResolution = true; settings.Mode = PerfMode.Quality; Use(QualityTier.High); yield return Frames(10); Report.AppendLine($"limite {Application.targetFrameRate}, sincronia {QualitySettings.vSyncCount}, escala {Director.RenderScale:0.00}"); float end = Time.unscaledTime + 14;
            while (Time.unscaledTime < end) { System.Threading.Thread.Sleep(34); yield return null; }
            Report.AppendLine($"com 34 ms a mais por quadro: escala {Director.RenderScale:0.00}, cortes {Director.Governor.CutCount}"); settings.AutoResolution = false; settings.Mode = PerfMode.Performance; Use(QualityTier.High); yield return Frames(5); Report.AppendLine($"desligado: escala {Director.RenderScale:0.00}, cortes {Director.Governor.CutCount}, limite {Application.targetFrameRate}");
        }
    }
}
