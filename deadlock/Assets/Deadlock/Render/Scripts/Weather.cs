using System;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Render
{
    public enum WeatherKind { Clear, Cloudy, Drizzle, Storm, Fog, Snow }

    /// <summary>O ar da fase com tempo limpo. O clima só multiplica ou mistura em cima disto.</summary>
    [Serializable]
    public struct Air
    {
        public Light Sun; public Color SunColor; public float SunIntensity;
        [Tooltip("HDRI retangular")] public Texture Sky; public float SkyExposure, SkyRotation;
        [Tooltip("Luz ambiente: céu, horizonte e chão, em cor linear HDR")] [ColorUsage(false, true)] public Color Up, Side, Down;
        public Color Fog; public float FogNear, FogFar;
        [Tooltip("Sol na poeira do ar")] public float Dust;
    }

    /// <summary>
    /// Clima e atmosfera: céu, sol, neblina, chuva, molhado, vento e raios, com transição suave. Alimenta Sky, FxWeather, Volumetrics e o shader Surface.
    /// O sorteio e os raios saem de uma semente: todos os jogadores veem o mesmo.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class Weather : MonoBehaviour
    {
        /// <summary>Quanto o chão está molhado, 0 a 1.</summary>
        public static float Wet { get; private set; }
        /// <summary>Vento em m/s, para fumaça e objetos leves.</summary>
        public static Vector3 Breeze { get; private set; }
        public WeatherKind Kind { get; private set; }
        /// <summary>0 a 1, já com a transição: volume da chuva e do vento no som.</summary>
        public float Rain => now.Rain; public float Wind => now.Wind; public float Snow => now.Snow;
        /// <summary>Raio: ponto no céu e atraso do trovão em segundos. Vem mesmo com ReduceEffects, que só apaga o clarão.</summary>
        public event Action<Vector3, float> Thunder;

        private struct Look
        {
            public float Cloud, Rain, Wet, Wind, Sun, Sky, Haze, Near, Far, Mix, Ambient, Dust, Bolts, Snow;
            public static Look Lerp(in Look a, in Look b, float t) => new Look
            {
                Cloud = L(a.Cloud, b.Cloud, t), Rain = L(a.Rain, b.Rain, t), Wet = L(a.Wet, b.Wet, t), Wind = L(a.Wind, b.Wind, t), Sun = L(a.Sun, b.Sun, t), Sky = L(a.Sky, b.Sky, t), Haze = L(a.Haze, b.Haze, t),
                Near = L(a.Near, b.Near, t), Far = L(a.Far, b.Far, t), Mix = L(a.Mix, b.Mix, t), Ambient = L(a.Ambient, b.Ambient, t), Dust = L(a.Dust, b.Dust, t), Bolts = L(a.Bolts, b.Bolts, t), Snow = L(a.Snow, b.Snow, t)
            };
            private static float L(float a, float b, float t) => a + (b - a) * t;
        }

        // Near e Far multiplicam a neblina da fase; Mix leva a cor dela para o cinza do nublado; Bolts é por minuto.
        private static readonly Look[] Looks =
        {
            new Look { Cloud = 0, Rain = 0, Wet = 0, Wind = 0.25f, Sun = 1, Sky = 1, Haze = 0.35f, Near = 1, Far = 1, Mix = 0, Ambient = 1, Dust = 1 },
            new Look { Cloud = 0.8f, Rain = 0, Wet = 0, Wind = 0.45f, Sun = 0.36f, Sky = 1.35f, Haze = 0.6f, Near = 0.8f, Far = 0.85f, Mix = 0.7f, Ambient = 2.2f, Dust = 0.5f },
            new Look { Cloud = 0.92f, Rain = 0.35f, Wet = 0.75f, Wind = 0.5f, Sun = 0.2f, Sky = 1.15f, Haze = 0.8f, Near = 0.5f, Far = 0.62f, Mix = 0.85f, Ambient = 2.2f, Dust = 0.2f },
            new Look { Cloud = 1, Rain = 1, Wet = 1, Wind = 1, Sun = 0.08f, Sky = 0.95f, Haze = 0.9f, Near = 0.3f, Far = 0.45f, Mix = 1, Ambient = 2.1f, Dust = 0, Bolts = 5 },
            new Look { Cloud = 0.85f, Rain = 0, Wet = 0.3f, Wind = 0.12f, Sun = 0.2f, Sky = 1.35f, Haze = 1, Near = 0.02f, Far = 0.2f, Mix = 0.9f, Ambient = 2, Dust = 0.6f },
            new Look { Cloud = 0.9f, Snow = 1, Wind = 0.4f, Sun = 0.32f, Sky = 1.75f, Haze = 0.85f, Near = 0.3f, Far = 0.45f, Mix = 0.75f, Ambient = 2.8f, Dust = 0 },
        };
        private static readonly Color Grey = new Color(0.46f, 0.5f, 0.54f);

        private Air air; private Look now = Looks[0], from = Looks[0], to = Looks[0]; private float step = 1, span = 1, phase, wind;
        private Material sky, rain, splash, mote, snow; private MaterialPropertyBlock rainP, splashP, moteP, snowP; private Camera view; private Vector3 lastEye, velocity;
        private System.Random dice = new System.Random(1); private float nextBolt = 9, bolt = 9, boltPeak; private Light flash; private ReflectionProbe mirror; private float mirrorAge; private Vector2 heading = new Vector2(0.8f, 0.6f);
        private static float[] roofs; private static int roofW, roofH; private static Vector3 roofMin; private static float roofCell = 1; private Texture2D roofMap;

        private const float CloudHeight = 280; private Vector2 drift; private LensFlareComponentSRP flare; private LensFlareDataSRP flareData;
        private static readonly int CloudsId = Shader.PropertyToID("_DL_Clouds");
        private static readonly int WeatherId = Shader.PropertyToID("_DL_Weather"), WindId = Shader.PropertyToID("_DL_Wind"), AmountId = Shader.PropertyToID("_DL_WeatherAmount"), CamVelId = Shader.PropertyToID("_DL_CamVel"), SpecId = Shader.PropertyToID("_DL_SpecOcc"),
            ShelterId = Shader.PropertyToID("_DL_Shelter"), ShelterMinId = Shader.PropertyToID("_DL_ShelterMin"), ShelterScaleId = Shader.PropertyToID("_DL_ShelterScale"),
            TexId = Shader.PropertyToID("_Tex"), ExposureId = Shader.PropertyToID("_Exposure"), RotationId = Shader.PropertyToID("_Rotation"), CloudId = Shader.PropertyToID("_Cloud"), HazeId = Shader.PropertyToID("_HazeAmount"), HazeTopId = Shader.PropertyToID("_Haze");

        public static Weather Create(Transform parent) { var go = new GameObject("Weather"); go.transform.SetParent(parent, false); return go.AddComponent<Weather>(); }
        public void SetView(Camera cam) => view = cam;

        /// <summary>Clima da partida: mesma semente e mesma lista, mesmo clima em todas as máquinas.</summary>
        public static WeatherKind Pick(int seed, WeatherKind[] options)
        {
            if (options == null || options.Length == 0) return WeatherKind.Clear;
            unchecked { uint h = (uint)seed * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16; return options[h % (uint)options.Length]; }
        }

        private void Awake()
        {
            var lib = GraphicsLibrary.Load(); sky = Instantiate(lib.Sky); rain = lib.Rain; splash = lib.Splash; mote = lib.Mote; snow = lib.Snow;
            rainP = new MaterialPropertyBlock(); splashP = new MaterialPropertyBlock(); moteP = new MaterialPropertyBlock(); snowP = new MaterialPropertyBlock();
            var go = new GameObject("Relâmpago"); go.transform.SetParent(transform, false); flash = go.AddComponent<Light>(); flash.type = LightType.Directional; flash.shadows = LightShadows.None; flash.color = new Color(0.78f, 0.86f, 1); flash.enabled = false;
            // O reflexo padrão do Unity guarda o céu de quando a cena abriu; este acompanha o clima. Prioridade zero: sonda da fase vence.
            go = new GameObject("Céu refletido"); go.transform.SetParent(transform, false); mirror = go.AddComponent<ReflectionProbe>(); mirror.mode = ReflectionProbeMode.Realtime; mirror.refreshMode = ReflectionProbeRefreshMode.ViaScripting; mirror.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            mirror.clearFlags = ReflectionProbeClearFlags.Skybox; mirror.cullingMask = 0; mirror.resolution = 128; mirror.hdr = true; mirror.importance = 0; mirror.size = Vector3.one * 4000;
        }

        private void Reflect() { mirrorAge = 0; DynamicGI.UpdateEnvironment(); mirror.RenderProbe(); }

        private void OnDestroy()
        {
            Destroy(sky); if (flare != null) Destroy(flare); if (flareData != null) Destroy(flareData); Shader.SetGlobalVector(CloudsId, Vector4.zero); if (roofMap != null) Destroy(roofMap); roofs = null; Wet = 0; Breeze = Vector3.zero;
            Shader.SetGlobalVector(WeatherId, Vector4.zero); Shader.SetGlobalVector(ShelterMinId, Vector4.zero);
        }

        /// <summary>Começo de fase. `seed` decide os raios e a direção do vento.</summary>
        public void Begin(in Air stage, WeatherKind kind, int seed)
        {
            LensWater.Clear(); air = stage; dice = new System.Random(seed); float a = (float)dice.NextDouble() * Mathf.PI * 2; heading = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            sky.SetTexture(TexId, air.Sky); sky.SetFloat(RotationId, air.SkyRotation); RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.sun = air.Sun;
            drift = new Vector2((float)dice.NextDouble(), (float)dice.NextDouble()) * 420; Dazzle();
            bolt = 9; nextBolt = 4 + 8 * (float)dice.NextDouble(); Set(kind, 0);
        }

        // Olhar para o sol ofusca: halo e reflexos da lente, tapados por parede e teto (usa a profundidade da cena).
        private void Dazzle()
        {
            if (air.Sun == null) return;
            if (flareData == null)
            {
                flareData = ScriptableObject.CreateInstance<LensFlareDataSRP>(); flareData.hideFlags = HideFlags.DontSave;
                flareData.elements = new[] { Ghost(0, 5, 0.5f, 1), Ghost(0.55f, 0.5f, 0.05f, 0.5f), Ghost(1.25f, 0.9f, 0.035f, 0.4f), Ghost(1.7f, 0.35f, 0.06f, 0.3f), Ghost(2.2f, 1.6f, 0.025f, 0.5f) };
            }
            if (flare == null || flare.gameObject != air.Sun.gameObject)
            {
                if (flare != null) Destroy(flare);
                flare = air.Sun.gameObject.AddComponent<LensFlareComponentSRP>(); flare.useOcclusion = true; flare.occlusionRadius = 0.6f; flare.sampleCount = 16; flare.attenuationByLightShape = false; flare.lensFlareData = flareData;
            }
        }

        private static LensFlareDataElementSRP Ghost(float at, float size, float power, float fall) => new LensFlareDataElementSRP
        {
            visible = true, flareType = at > 0 ? SRPLensFlareType.Polygon : SRPLensFlareType.Circle, position = at, uniformScale = size, localIntensity = power, fallOff = fall, edgeOffset = at > 0 ? 0.35f : 1, sideCount = 7,
            blendMode = SRPLensFlareBlendMode.Additive, modulateByLightColor = true, tint = at > 0 ? new Color(0.75f, 0.9f, 1) : Color.white,
        };

        /// <summary>Muda o clima em `seconds`; 0 troca na hora, já molhado ou seco.</summary>
        public void Set(WeatherKind kind, float seconds = 25)
        {
            Kind = kind; from = now; to = Looks[(int)kind]; span = Mathf.Max(seconds, 1e-3f); step = 0;
            if (seconds > 0) return;
            step = 1; now = to; Wet = to.Wet; Apply(); Reflect();
        }

        // ---------------------------------------------------------------- telhado

        /// <summary>
        /// Mede a altura do teto em toda a fase: debaixo dele não chove nem molha. Uma vez, ao montar a fase, e de novo se um telhado mudar.
        /// `solid`: camadas que seguram chuva.
        /// </summary>
        public void BuildShelter(Bounds area, LayerMask solid, float cell = 0.5f)
        {
            float side = Mathf.Max(area.size.x, area.size.z); cell = Mathf.Max(cell, side / 512); int w = Mathf.CeilToInt(area.size.x / cell), h = Mathf.CeilToInt(area.size.z / cell);
            var data = new float[w * h]; float top = area.max.y + 1, reach = area.size.y + 3;
            for (int z = 0; z < h; z++) for (int x = 0; x < w; x++)
                data[x + z * w] = Physics.Raycast(new Vector3(area.min.x + (x + 0.5f) * cell, top, area.min.z + (z + 0.5f) * cell), Vector3.down, out var hit, reach, solid, QueryTriggerInteraction.Ignore) ? hit.point.y : -1000;
            roofs = data; roofW = w; roofH = h; roofMin = area.min; roofCell = cell;
            if (roofMap != null) Destroy(roofMap);
            roofMap = new Texture2D(w, h, TextureFormat.RHalf, false, true) { name = "Deadlock Shelter", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var half = new ushort[w * h]; for (int i = 0; i < half.Length; i++) half[i] = Mathf.FloatToHalf(data[i]); roofMap.SetPixelData(half, 0); roofMap.Apply(false, true);
            Shader.SetGlobalTexture(ShelterId, roofMap); Shader.SetGlobalVector(ShelterMinId, new Vector4(area.min.x, area.min.y, area.min.z, 1)); Shader.SetGlobalVector(ShelterScaleId, new Vector4(1 / (w * cell), 1 / (h * cell), 1, 0));
        }

        /// <summary>Verdadeiro a céu aberto.</summary>
        public static bool Exposed(Vector3 p)
        {
            if (roofs == null) return true; int x = (int)((p.x - roofMin.x) / roofCell), z = (int)((p.z - roofMin.z) / roofCell);
            return x < 0 || z < 0 || x >= roofW || z >= roofH || roofs[x + z * roofW] <= p.y + 0.4f;
        }

        // ---------------------------------------------------------------- quadro

        private void LateUpdate()
        {
            float dt = Time.deltaTime; if (view == null) view = Camera.main; if (sky == null || air.Sun == null) return;
            if (step < 1) { step = Mathf.Min(1, step + dt / span); now = Look.Lerp(from, to, Mathf.SmoothStep(0, 1, step)); mirrorAge += dt; if (step >= 1 || mirrorAge > 2.5f && RenderQuality.Reflections) Reflect(); }
            else if (mirror.texture == null && (mirrorAge += dt) > 1) Reflect();
            // Molha em segundos, seca em minutos.
            Wet = Mathf.MoveTowards(Wet, now.Wet, dt * (now.Wet > Wet ? 0.015f + 0.07f * now.Rain : 0.008f));
            Bolt(dt); Apply();
            if (view == null) return;
            var eye = view.transform.position; if (dt > 0) velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude((eye - lastEye) / dt, 20), 0.2f); lastEye = eye; Shader.SetGlobalVector(CamVelId, velocity);
            var t = RenderQuality.Tier; float soft = RenderQuality.Reduce ? 0.6f : 1;
            Fall(rain, rainP, t.RainDrops, now.Rain * soft, eye); Fall(splash, splashP, t.Splashes, now.Rain * soft, eye); Fall(mote, moteP, t.Motes, (1 - now.Rain) * (1 - now.Snow) * soft, eye); Fall(snow, snowP, t.RainDrops, now.Snow * soft, eye);
        }

        private static void Fall(Material m, MaterialPropertyBlock block, int count, float amount, Vector3 eye)
        {
            if (count == 0 || amount < 0.01f || m == null) return; block.SetFloat(AmountId, amount);
            var rp = new RenderParams(m) { matProps = block, worldBounds = new Bounds(eye, Vector3.one * 60), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            Graphics.RenderPrimitives(rp, MeshTopology.Triangles, count * 6);
        }

        /// <summary>Quem chama Strike é a partida, para o trovão valer nas regras; falso, os raios saem daqui.</summary>
        public bool Scripted;

        private void Bolt(float dt)
        {
            bolt += dt; if (Scripted || now.Bolts < 0.05f) return;
            nextBolt -= dt; if (nextBolt > 0) return;
            nextBolt = 60 / now.Bolts * (0.4f + 1.2f * (float)dice.NextDouble()); Strike((float)dice.NextDouble() * Mathf.PI * 2, (float)dice.NextDouble());
        }

        /// <summary>Um raio agora. `power` de 0 (longe e fraco) a 1.</summary>
        public void Strike(float a, float power)
        {
            bolt = 0; boltPeak = 0.55f + 0.45f * power; float far = 300 + 1800 * (1 - power); var at = new Vector3(Mathf.Cos(a) * far, 400, Mathf.Sin(a) * far);
            flash.transform.rotation = Quaternion.LookRotation(-at); Thunder?.Invoke(at, at.magnitude / 340);
        }

        // Dois ou três pulsos rápidos e uma sobra que apaga.
        private float Glare() => bolt > 0.9f || RenderQuality.Reduce ? 0 : boltPeak * Mathf.Exp(-bolt * 5) * (0.55f + 0.45f * Mathf.Sign(Mathf.Sin(bolt * 46)));

        private void Apply()
        {
            float z = Glare(); phase += Time.deltaTime * (0.5f + 1.8f * now.Wind); wind = now.Wind * (0.8f + 0.2f * Mathf.Sin(phase * 0.7f)); Breeze = new Vector3(heading.x, 0, heading.y) * (wind * 1.6f);
            Shader.SetGlobalVector(WeatherId, new Vector4(Wet, now.Rain, z, wind)); Shader.SetGlobalVector(WindId, new Vector4(heading.x, 0, heading.y, phase));
            air.Sun.color = Color.Lerp(air.SunColor, new Color(0.8f, 0.87f, 0.95f), now.Cloud * 0.8f); air.Sun.intensity = air.SunIntensity * now.Sun; air.Sun.shadowStrength = Mathf.Lerp(1, 0.75f, now.Cloud);
            // Só há sombra de nuvem com sol: no nublado a luz já vem espalhada.
            drift -= heading * (Time.deltaTime * (3 + 9 * now.Wind)); Shader.SetGlobalVector(CloudsId, new Vector4(drift.x, drift.y, 1 - now.Cloud, CloudHeight));
            if (flare != null) { flare.intensity = (1 - now.Cloud) * Mathf.Clamp01(air.Sun.intensity); flare.enabled = flare.intensity > 0.02f && !RenderQuality.Reduce; }
            flash.enabled = z > 0.01f; flash.intensity = z * 1.6f;
            sky.SetFloat(ExposureId, air.SkyExposure * now.Sky); sky.SetFloat(CloudId, now.Cloud); sky.SetFloat(HazeId, now.Haze); sky.SetFloat(HazeTopId, 0.12f + 0.24f * Mathf.Clamp01((now.Haze - 0.35f) / 0.65f)); // tempo fechado: a bruma sobe até o topo da serra
            float amb = now.Ambient + z * 0.6f; float tint = now.Cloud * 0.7f; Color up = Flat(air.Up, tint) * amb, side = Flat(air.Side, tint) * amb, down = Flat(air.Down, tint) * amb;
            RenderSettings.ambientSkyColor = up.gamma; RenderSettings.ambientEquatorColor = side.gamma; RenderSettings.ambientGroundColor = down.gamma; mirror.intensity = RenderSettings.reflectionIntensity = RenderQuality.Reflections ? 1 : 0.25f; // zerar deixaria os metais pretos
            // A cor da neblina acompanha a luz do nublado: a mesma do horizonte.
            float level = Mathf.Max(0.02f, Lum(air.Fog.linear)); RenderSettings.fogColor = (Color.Lerp(air.Fog.linear, Grey.linear * (level / Lum(Grey.linear)), now.Mix) * (now.Sky * (1 + z))).gamma;
            RenderSettings.fogStartDistance = air.FogNear * now.Near; RenderSettings.fogEndDistance = air.FogFar * now.Far;
            Volumetrics.SunDust = air.Dust * now.Dust; Shader.SetGlobalFloat(SpecId, 1 / Mathf.Max(0.02f, Lum(up) * 0.6f + Lum(side) * 0.4f));
        }

        private static float Lum(Color c) => c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
        private static Color Flat(Color c, float t) { float l = Lum(c); return Color.Lerp(c, new Color(l * 0.94f, l, l * 1.08f), t); }
    }
}
