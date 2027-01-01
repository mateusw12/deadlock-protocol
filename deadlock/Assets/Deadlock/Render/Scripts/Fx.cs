using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Render
{
    /// <summary>
    /// Fachada única dos efeitos visuais. Tudo em coordenadas do Unity, tudo em reserva fixa: nenhuma chamada aloca.
    /// Quem integra: Create, SetView por câmera, World com as camadas do cenário e um método por acontecimento.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class Fx : MonoBehaviour
    {
        /// <summary>Camadas que seguram marca, piso de caco e sombra de explosão.</summary>
        public LayerMask World = ~0;
        /// <summary>Tranco da câmera neste quadro, em graus (x cabeceio, y guinada, z rolagem). Some à rotação da câmera.</summary>
        public Vector3 Shake { get; private set; }
        public int MarkCount => marks.Count;
        /// <summary>Brilho extra do clarão do cano; o padrão serve para a exposição das fases.</summary>
        public float FlashGain = 1;

        private struct Flame { public Vector3 P, Dir; public float T, Life, Size, Roll, Gain; public int Row, Col; public bool Fresh; }
        private struct Shot { public Vector3 A, Dir; public float D, T; public float Gain; }
        private struct Trail { public Vector3 P, V; public float T, Life, Acc, Floor; }
        private struct Plume { public Vector3 P; public float T, Life, Acc, Power; }
        private struct Glow { public Vector3 P; public float T, Life, Size, Gain; public Color Tint; }

        private GraphicsLibrary lib; private Camera view; private Vector3 eye, look = Vector3.forward; private float cosHalf = 0.5f;
        private ParticleSystem puff, smoke, jet, boom, hearth, powder;
        private Vector3[] vents = new Vector3[0]; private float[] ventNext = new float[0];
        private Batch sparkB, haloB, sideB, frontB, chipB, metalB, shardB, markB, bloodB, printB;
        private readonly SparkPool sparks = new SparkPool();
        private readonly SolidPool chips = new SolidPool(320, 0.32f), shells = new SolidPool(64, 0.42f), shards = new SolidPool(220, 0.2f);
        private readonly MarkPool marks = new MarkPool(), prints = new MarkPool(); private Material printMat;
        private readonly Flame[] flames = new Flame[12]; private int flameI;
        private readonly Shot[] shots = new Shot[32]; private int shotI;
        private readonly Trail[] trails = new Trail[24]; private int trailI;
        private readonly Plume[] plumes = new Plume[4]; private int plumeI;
        private readonly Glow[] glows = new Glow[16]; private int glowI;
        private Light[] lamps; private readonly float[] lampFade = new float[4]; private int lampOn;
        private readonly Vector4[] burns = new Vector4[12], burnHeat = new Vector4[12]; private int burnI, burnN;
        private float trauma, k = 1; private RaycastHit hit; private readonly List<Mesh> meshes = new List<Mesh>();
        private static readonly int BurnsId = Shader.PropertyToID("_DL_Burns"), BurnHeatId = Shader.PropertyToID("_DL_BurnHeat"), BurnCountId = Shader.PropertyToID("_DL_BurnCount");
        private static readonly Color Warm = new Color(1f, 0.7f, 0.4f), Cold = new Color(0.82f, 0.9f, 1f);

        public static Fx Create(Transform parent)
        {
            var go = new GameObject("Fx"); go.transform.SetParent(parent, false); return go.AddComponent<Fx>();
        }

        /// <summary>Câmera do mundo: orienta os quadros e diz quais marcas estão fora da visão.</summary>
        public void SetView(Camera cam) => view = cam;

        // ---------------------------------------------------------------- montagem

        private void Awake()
        {
            lib = GraphicsLibrary.Load();
            Mesh quad = Own(FxMeshes.Quad()), cube = Own(FxMeshes.Cube()), chip = Own(FxMeshes.Chip()), shell = Own(FxMeshes.Shell()), shard = Own(FxMeshes.Shard());
            sparkB = new Batch(quad, lib.Spark, "_Cell", "_Glow"); haloB = new Batch(quad, lib.Halo, "_Cell", "_Glow"); sideB = new Batch(quad, lib.MuzzleSide, "_Cell", "_Glow"); frontB = new Batch(quad, lib.MuzzleFront, "_Cell", "_Glow");
            chipB = new Batch(chip, lib.Chip, "_Dye", null); metalB = new Batch(shell, lib.Metal, "_Dye", null); shardB = new Batch(shard, lib.Shard, "_Dye", null);
            markB = new Batch(cube, lib.Mark, "_Cell", "_Look", "_Dye", "_Edge"); bloodB = new Batch(cube, lib.Blood, "_Cell", "_Look", "_Dye", "_Edge");
            printMat = new Material(lib.Mark) { name = "Pisada" }; printMat.SetFloat("_Print", 1); printB = new Batch(cube, printMat, "_Cell", "_Look", "_Dye", "_Edge");
            // Poeira que freia logo; fumaça que sobe e demora; jato parado no furo; bola de fogo.
            puff = System("Poeira", lib.Puff, 8, 8, 320, 3.2f, 0.02f, 0.45f); smoke = System("Fumaça", lib.Puff, 8, 8, 260, 1.3f, -0.035f, 0.5f);
            hearth = System("Chaminés", lib.Puff, 8, 8, 220, 0.25f, -0.006f, 0.22f); jet = System("Jato", lib.Jet, 8, 4, 64, 0, 0, 0.7f); boom = System("Fogo", lib.Boom, 8, 8, 64, 3.5f, -0.05f, 0.5f);
            powder = System("Pó", Resources.Load<Material>("Render/Powder"), 8, 8, 200, 2.6f, 0.05f, 0.22f); var sheet = powder.textureSheetAnimation; sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.07f, 1, 0.9999f)); // os primeiros quadros são uma bola lisa
            lamps = new Light[4];
            for (int i = 0; i < lamps.Length; i++)
            {
                var go = new GameObject("Luz de efeito " + i); go.transform.SetParent(transform, false);
                var l = lamps[i] = go.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; l.renderMode = LightRenderMode.ForcePixel;
            }
            RenderQuality.Changed += Refresh; Refresh();
        }

        private void OnDestroy()
        {
            RenderQuality.Changed -= Refresh; foreach (var m in meshes) Destroy(m); Destroy(printMat); burnN = 0; Shader.SetGlobalInteger(BurnCountId, 0);
        }

        private Mesh Own(Mesh m) { meshes.Add(m); return m; }

        private void Refresh()
        {
            var t = RenderQuality.Tier; k = t.Particles * (RenderQuality.Reduce ? 0.4f : 1); marks.Limit = prints.Limit = t.Marks; marks.Trim(eye, look, cosHalf); prints.Trim(eye, look, cosHalf);
            chipB.Shadows = metalB.Shadows = t.Id >= QualityTier.High ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private ParticleSystem System(string name, Material mat, int cols, int rows, int max, float drag, float gravity, float from)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.playOnAwake = false; m.loop = true; m.gravityModifier = gravity; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; m.startSpeed = 0;
            var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false;
            if (drag > 0) { var v = p.limitVelocityOverLifetime; v.enabled = true; v.limit = 1000; v.dampen = 0; v.drag = drag; v.multiplyDragByParticleSize = false; v.multiplyDragByParticleVelocity = false; }
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from, 0, (1 - from) * 2.4f), new Keyframe(1, 1, 0, 0)));
            var a = p.textureSheetAnimation; a.enabled = true; a.numTilesX = cols; a.numTilesY = rows; a.animation = ParticleSystemAnimationType.WholeSheet; a.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, 0.9999f));
            var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard; r.alignment = ParticleSystemRenderSpace.View; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 8;
            r.shadowCastingMode = ShadowCastingMode.Off; r.applyActiveColorSpace = false;
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend, ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.Tangent });
            p.Play(); return p;
        }

        /// <summary>Apaga tudo: fase nova ou rodada nova.</summary>
        public void Clear()
        {
            sparks.Clear(); chips.Clear(); shells.Clear(); shards.Clear(); marks.Clear(); prints.Clear(); puff.Clear(); smoke.Clear(); jet.Clear(); boom.Clear(); hearth.Clear(); powder.Clear();
            for (int i = 0; i < flames.Length; i++) flames[i].T = 0; for (int i = 0; i < shots.Length; i++) shots[i].D = 0; for (int i = 0; i < trails.Length; i++) trails[i].T = 0; for (int i = 0; i < plumes.Length; i++) plumes[i].T = 0; for (int i = 0; i < glows.Length; i++) glows[i].T = 0;
            foreach (var l in lamps) l.enabled = false; burnN = burnI = 0; trauma = 0; Shake = Vector3.zero; FxLights.Clear(); Volumetrics.Clear(); ScreenBlind.Clear(); Shader.SetGlobalInteger(BurnCountId, 0);
        }

        /// <summary>Chaminés acesas da fase, de cima para fora; valem até a próxima chamada.</summary>
        public void Hearths(Vector3[] tops) { vents = tops; ventNext = new float[tops.Length]; for (int i = 0; i < tops.Length; i++) ventNext[i] = R(0, 1.2f); }

        private void Hearth(float dt)
        {
            for (int i = 0; i < vents.Length; i++)
            {
                if ((ventNext[i] -= dt) > 0) continue; ventNext[i] = R(0.8f, 1.2f) / Mathf.Max(0.4f, k); if ((vents[i] - eye).sqrMagnitude > 120 * 120) continue;
                Puff(hearth, vents[i] + Ball(0.08f), Weather.Breeze + new Vector3(R(-0.1f, 0.1f), R(0.8f, 1.1f), R(-0.1f, 0.1f)), R(6, 9), R(2, 3.1f), new Color(0.74f, 0.75f, 0.78f), R(0.16f, 0.26f));
            }
        }

        /// <summary>Desenha um pouco de cada coisa, invisível, para a placa preparar os shaders antes da partida. Chame com a fase já montada.</summary>
        public void WarmUp()
        {
            var p = eye + look * 3; sparks.Emit(p, Vector3.up * 0.01f, 0.1f, 1e-4f, 1e-3f); chips.Emit(p, Vector3.zero, Vector3.one * 1e-4f, Color.black, 0.1f, -999); shells.Emit(p, Vector3.zero, Vector3.one * 1e-4f, Color.black, 0.1f, -999); shards.Emit(p, Vector3.zero, Vector3.one * 1e-4f, Color.black, 0.1f, -999);
            Puff(puff, p, Vector3.zero, 0.1f, 1e-3f, Color.black, 0); Puff(jet, p, Vector3.zero, 0.1f, 1e-3f, Color.black, 0); Puff(boom, p, Vector3.zero, 0.1f, 1e-3f, Color.black, 0); Puff(powder, p, Vector3.zero, 0.1f, 1e-3f, Color.black, 0); Halo(p, 1e-3f, 1e-3f, Color.black, 0.1f);
            flames[flameI] = new Flame { P = p, Dir = Vector3.up, T = 0.1f, Life = 0.1f, Size = 1e-3f, Gain = 1e-3f, Fresh = true }; flameI = (flameI + 1) % flames.Length;
        }

        // ---------------------------------------------------------------- blocos

        private static float R(float a, float b) => Random.Range(a, b);
        private static Vector3 Ball(float r) => Random.insideUnitSphere * r;
        /// <summary>Quantidade no nível atual; a sobra vira sorteio, para pouco não virar nada.</summary>
        private int N(float n) { n *= k; int i = (int)n; return Random.value < n - i ? i + 1 : i; }
        private System.Func<Vector3, float> ground;
        private float FloorUnder(Vector3 p, float reach = 8) => Physics.Raycast(p + Vector3.up * 0.06f, Vector3.down, out hit, reach, World, QueryTriggerInteraction.Ignore) ? hit.point.y : p.y - reach;

        private static void Puff(ParticleSystem s, Vector3 p, Vector3 v, float life, float size, Color c, float alpha, float turn = float.NaN)
        {
            c.a = alpha;
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startLifetime = life, startSize = size, startColor = c, rotation = float.IsNaN(turn) ? R(0, 360) : turn, angularVelocity = float.IsNaN(turn) ? R(-22, 22) : 0, applyShapeToPosition = false };
            s.Emit(e, 1);
        }

        private void Halo(Vector3 p, float size, float gain, Color c, float life) { glows[glowI] = new Glow { P = p, Size = size, Gain = gain, Tint = c, T = life, Life = life }; glowI = (glowI + 1) % glows.Length; }

        /// <summary>Luz de verdade, que clareia o cenário. Uma fraca não toma o lugar de uma forte.</summary>
        public void Lamp(Vector3 p, float power, float range, Color c, float fade)
        {
            int n = RenderQuality.Tier.FxLamps, best = 0; if (RenderQuality.Reduce) power *= 0.3f;
            for (int i = 1; i < n; i++) if (Level(i) < Level(best)) best = i;
            if (Level(best) > power) return;
            var l = lamps[best]; l.transform.position = p; l.color = c; l.intensity = power; l.range = range; l.enabled = true; lampFade[best] = fade;
        }
        private float Level(int i) => lamps[i].enabled ? lamps[i].intensity : 0;

        // Folha de marcas 2048: dois queimados de 1024 em cima, 8 x 4 células de 256 embaixo.
        private static Vector4 Cell(int col, int row) => new Vector4(0.125f, 0.125f, col * 0.125f, 1 - (0.5f + (row + 1) * 0.125f));
        private static Vector4 Scorch(int i) => new Vector4(0.5f, 0.5f, i * 0.5f, 0.5f);

        private void Mark(Vector3 p, Vector3 n, float size, Vector4 cell, Color dye, float opacity, float turn, bool large = false, bool blood = false, float heat = 0, float cool = 1, float grow = 0, float depth = 0, Transform host = null)
        {
            var q = Quaternion.LookRotation(-n, Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, turn); if (depth <= 0) depth = large ? size * 0.35f : Mathf.Max(0.05f, size * 0.5f);
            var m = new MarkPool.M { P = p, N = n, Q = q, Size = size, Depth = depth, At = Matrix4x4.TRS(p, q, new Vector3(size, size, depth)), Cell = cell, Dye = dye, Opacity = opacity, Large = large, Blood = blood, Heat = heat, Cool = cool, Grow = grow, Edge = Whole };
            if (host != null) { m.Host = host; m.Hosted = true; m.HostP = host.InverseTransformPoint(p); m.HostQ = Quaternion.Inverse(host.rotation) * q; }
            else if (!large && grow <= 0) Rim(p, n, size, q, out m.Edge, out m.Slant);
            marks.Add(m, eye, look, cosHalf);
        }

        private static readonly Vector4 Whole = Vector4.one * 9;
        /// <summary>
        /// Até onde a peça atingida vai, para a marca não continuar na vizinha: distância às quatro bordas da face, em tamanhos da marca, e o giro delas.
        /// Borda com outra peça rente (parede feita de pedaços) não conta.
        /// </summary>
        private void Rim(Vector3 p, Vector3 n, float size, Quaternion q, out Vector4 edge, out float slant)
        {
            edge = Whole; slant = 0; if (!Physics.Raycast(p + n * 0.06f, -n, out hit, 0.16f, World, QueryTriggerInteraction.Ignore) || !(hit.collider is BoxCollider box)) return;
            var t = box.transform; Vector3 at = Vector3.Scale(t.InverseTransformPoint(p) - box.center, t.lossyScale), half = Vector3.Scale(box.size, t.lossyScale) / 2, up = t.InverseTransformDirection(n); int face = Mathf.Abs(up.x) > 0.7f ? 0 : Mathf.Abs(up.y) > 0.7f ? 1 : 2, a = (face + 1) % 3, b = (face + 2) % 3; float gap = hit.distance;
            Vector3 u = Axis(t, a), v = Axis(t, b), x = q * Vector3.right, y = q * Vector3.up; slant = Mathf.Atan2(Vector3.Dot(u, y), Vector3.Dot(u, x)); if (Vector3.Dot(v, y * Mathf.Cos(slant) - x * Mathf.Sin(slant)) < 0) { v = -v; at[b] = -at[b]; }
            float Side(Vector3 dir, float room) => room > size / 2 || Physics.Raycast(p + dir * (Mathf.Max(room, 0) + 0.02f) + n * 0.06f, -n, out var next, 0.16f, World, QueryTriggerInteraction.Ignore) && Mathf.Abs(next.distance - gap) < 0.003f ? 9 : Mathf.Max(room, 0) / size;
            edge = new Vector4(Side(u, half[a] - at[a]), Side(-u, half[a] + at[a]), Side(v, half[b] - at[b]), Side(-v, half[b] + at[b]));
        }
        private static Vector3 Axis(Transform t, int i) => i == 0 ? t.right : i == 1 ? t.up : t.forward;

        private void Burn(Vector3 p, float radius)
        {
            burns[burnI] = new Vector4(p.x, p.y, p.z, radius); burnHeat[burnI] = new Vector4(RenderQuality.Reduce ? 0.3f : 1, 0, 0, 0); burnI = (burnI + 1) % burns.Length; burnN = Mathf.Min(burnN + 1, burns.Length);
            Shader.SetGlobalVectorArray(BurnsId, burns); Shader.SetGlobalInteger(BurnCountId, burnN);
        }

        // ---------------------------------------------------------------- tiro

        /// <summary>Forma e força do clarão por arma: linha da folha, tamanho em metros, força da luz.</summary>
        private static void Barrel(WeaponId w, out int row, out float size, out float power)
        {
            switch (w)
            {
                case WeaponId.Pistol: case WeaponId.Autopistol: row = 0; size = 0.42f; power = 0.8f; break;
                case WeaponId.Smg: case WeaponId.Pdw: case WeaponId.Grease: case WeaponId.Silent: row = 0; size = 0.46f; power = 0.85f; break;
                case WeaponId.Revolver: case WeaponId.Lever: case WeaponId.Magnum: row = 2; size = 0.6f; power = 1.2f; break;
                case WeaponId.Shotgun: case WeaponId.Pump: case WeaponId.Sawnoff: row = 2; size = 0.85f; power = 1.5f; break;
                case WeaponId.Marksman: case WeaponId.Scout: case WeaponId.Precision: row = 3; size = 0.85f; power = 1.4f; break;
                case WeaponId.Antimat: row = 3; size = 1.35f; power = 2f; break;
                case WeaponId.Battle: case WeaponId.Dmr: row = 3; size = 0.7f; power = 1.2f; break;
                default: row = 1; size = 0.62f; power = 1f; break;
            }
        }

        /// <summary>Clarão, fumaça, fagulhas e luz na boca do cano. `dir` normalizada.</summary>
        /// <param name="gain">Tamanho do clarão: o acessório de boca aumenta ou apaga.</param>
        public void Muzzle(Vector3 at, Vector3 dir, WeaponId weapon, float gain = 1)
        {
            Barrel(weapon, out int row, out float size, out float power); bool soft = RenderQuality.Reduce;
            flames[flameI] = new Flame { P = at, Dir = dir, T = 0.045f, Life = 0.045f, Size = size * R(0.85f, 1.15f) * Mathf.Sqrt(gain), Roll = R(-12, 12), Row = row, Col = Random.Range(0, 4), Gain = (soft ? 0.3f : 1) * FlashGain * gain, Fresh = true }; flameI = (flameI + 1) % flames.Length;
            Lamp(at + dir * 0.25f, 3.4f * power * gain, 10, Warm, 30); FxLights.Flash(at + dir * 0.2f, 7, Warm.linear * (0.9f * power * gain * (soft ? 0.3f : 1)), 0.07f);
            for (int i = N(4 * power * gain); i > 0; i--) sparks.Emit(at, dir * R(6, 16) + Ball(2.2f), R(0.05f, 0.16f), R(0.0025f, 0.005f), R(0.7f, 1.3f), 6, 4);
            if (soft) return;
            for (int i = N(2.2f); i > 0; i--) Puff(puff, at + dir * R(0.02f, 0.2f), dir * R(0.8f, 3) + Ball(0.25f) + Vector3.up * 0.25f, R(0.5f, 1.1f), R(0.35f, 0.7f) * power, new Color(0.62f, 0.62f, 0.61f), 0.16f);
        }

        /// <summary>Bala de `from` até `to`: risco de luz e túnel na fumaça.</summary>
        public void Tracer(Vector3 from, Vector3 to, float gain = 1)
        {
            var d = to - from; float l = d.magnitude; Volumetrics.AddHole(from, to, 0.13f, 0.7f); if (l < 2) return;
            shots[shotI] = new Shot { A = from, Dir = d / l, D = l, T = 0, Gain = gain * (RenderQuality.Reduce ? 0.45f : 1) }; shotI = (shotI + 1) % shots.Length;
        }

        /// <summary>Cápsula ejetada. `right` é o lado da janela da arma.</summary>
        public void Shell(Vector3 at, Vector3 right, WeaponId weapon)
        {
            float len, rad; var dye = new Color(0.78f, 0.52f, 0.2f);
            switch (weapon)
            {
                // Ficam na arma até a recarga.
                case WeaponId.Revolver: case WeaponId.Sawnoff: return;
                case WeaponId.Pistol: case WeaponId.Autopistol: case WeaponId.Smg: case WeaponId.Pdw: case WeaponId.Magnum: case WeaponId.Grease: case WeaponId.Silent: len = 0.019f; rad = 0.0048f; break;
                case WeaponId.Shotgun: case WeaponId.Pump: len = 0.062f; rad = 0.0105f; dye = new Color(0.42f, 0.03f, 0.02f); break;
                case WeaponId.Antimat: len = 0.099f; rad = 0.0102f; break;
                case WeaponId.Battle: case WeaponId.Marksman: case WeaponId.Precision: case WeaponId.Scout: case WeaponId.Dmr: case WeaponId.Lmg: case WeaponId.Minigun: len = 0.051f; rad = 0.006f; break;
                default: len = 0.044f; rad = 0.0048f; break;
            }
            shells.Emit(at, right * R(1.6f, 2.6f) + Vector3.up * R(1.3f, 2.3f) + Ball(0.3f), new Vector3(rad * 5, rad * 5, len), dye, 6, FloorUnder(at, 4));
        }

        // ---------------------------------------------------------------- impacto

        private static Color DustOf(SurfaceKind s) => s switch { SurfaceKind.Metal => new Color(0.55f, 0.56f, 0.57f), SurfaceKind.Wood => new Color(0.55f, 0.48f, 0.4f), SurfaceKind.Dirt => new Color(0.42f, 0.38f, 0.33f), SurfaceKind.Glass => new Color(0.76f, 0.83f, 0.86f), SurfaceKind.Snow => new Color(0.9f, 0.93f, 0.97f), _ => new Color(0.68f, 0.66f, 0.62f) };

        /// <summary>
        /// Bala ou lâmina no cenário. `n` sai da superfície; `incoming` é o sentido da bala (zero se não souber): raspando em metal ou concreto, ricocheteia.
        /// `mark` falso não deixa furo: vidro, onde a marca ficaria no ar. `host` é a porta ou o objeto solto que leva a marca com ele; `swing`, o lado do golpe de faca.
        /// </summary>
        public void Impact(Vector3 p, Vector3 n, SurfaceKind surface, Vector3 incoming = default, bool blade = false, bool mark = true, Transform host = null, int swing = 0)
        {
            bool soft = RenderQuality.Reduce; float f = blade ? 0.45f : 1; var o = p + n * 0.02f; var dust = DustOf(surface);
            bool hard = surface == SurfaceKind.Metal || surface == SurfaceKind.Glass; float floor = float.NaN; float Floor() => float.IsNaN(floor) ? floor = FloorUnder(o) : floor;
            if (!blade)
            {
                // O jato só tem perfil: visto de frente vira um sopro redondo.
                var toEye = (eye - o).normalized; float side = 1 - Mathf.Abs(Vector3.Dot(toEye, n));
                if (!hard && side > 0.35f && k > 0.2f) Puff(jet, o + n * 0.24f, n * 0.35f, R(0.45f, 0.7f), R(0.62f, 0.95f), dust, 0.55f, Roll(n));
                for (int i = N(hard ? 1 : 3); i > 0; i--) Puff(puff, o + n * 0.04f, n * R(0.5f, 2.4f) + Ball(0.5f), R(0.5f, 1.2f), R(0.35f, 0.8f), dust, hard ? 0.14f : 0.3f);
            }
            var grit = dust.linear * (surface == SurfaceKind.Glass ? 1.1f : 0.55f);
            int bits = N((surface == SurfaceKind.Metal ? 1 : surface == SurfaceKind.Glass ? 5 : 8) * f);
            for (int i = 0; i < bits; i++)
            {
                var v = n * R(1, 4.5f) + Ball(1.5f) + Vector3.up * R(0, 1.4f);
                if (surface == SurfaceKind.Glass) { float z = R(0.008f, 0.022f); shards.Emit(o, v, Vector3.one * z, grit, R(1, 2), Floor()); }
                else { float z = R(0.006f, 0.02f); chips.Emit(o, v, surface == SurfaceKind.Wood ? new Vector3(z * 0.35f, z * 0.35f, z * 2.6f) : Vector3.one * z, grit * R(0.6f, 1.2f), R(1, 2.4f), Floor()); }
            }
            float sp = (surface == SurfaceKind.Metal ? 15 : surface == SurfaceKind.Concrete ? 4 : 0) * (soft ? 0.5f : 1) * (blade ? 0.7f : 1);
            for (int i = N(sp); i > 0; i--) sparks.Emit(o, n * R(1.5f, 7) + Ball(3.2f) + Vector3.up * R(0, 2), R(0.12f, 0.5f), R(0.003f, 0.006f), R(0.8f, 1.7f), 12, 1.6f, Floor());
            if (surface == SurfaceKind.Metal && !soft) { Halo(o, blade ? 0.16f : 0.34f, 1.4f, Warm, 0.07f); FxLights.Flash(o, 2.5f, Warm.linear * 0.5f, 0.08f); }
            if (!blade && incoming.sqrMagnitude > 0.5f && (surface == SurfaceKind.Metal || surface == SurfaceKind.Concrete))
            {
                float graze = -Vector3.Dot(incoming, n); if (graze > 0 && (graze < 0.38f || Random.value < 0.07f)) Ricochet(o, (Vector3.Reflect(incoming, n) + Ball(0.18f)).normalized);
            }
            if (!mark) return;
            if (!blade) { Dent(p, n, surface, host); return; }
            Mark(p, n, R(0.2f, 0.3f), Cell(7, 2), surface == SurfaceKind.Wood ? new Color(0.8f, 0.62f, 0.42f) : Color.white, 0.9f, (swing != 0 ? swing : Random.value < 0.5f ? -1 : 1) * R(15, 50), depth: 0.08f, host: host);
        }

        /// <summary>Só a marca do tiro, sem faísca nem poeira.</summary>
        public void Dent(Vector3 p, Vector3 n, SurfaceKind surface, Transform host = null)
        {
            bool soft = RenderQuality.Reduce; float roll = R(0, 360);
            switch (surface)
            {
                case SurfaceKind.Metal: Mark(p, n, R(0.075f, 0.1f), Cell(Random.Range(0, 6), 1), Color.white, 1, roll, heat: soft ? 0 : 1, cool: 1.1f, host: host); break;
                case SurfaceKind.Glass: Mark(p, n, R(0.2f, 0.32f), Cell(6 + Random.Range(0, 2), Random.Range(0, 2)), Color.white, 0.95f, roll, host: host); break;
                case SurfaceKind.Wood: Mark(p, n, R(0.13f, 0.18f), Cell(Random.Range(0, 4), 2), Color.white, 1, Random.value < 0.5f ? 0 : 180, host: host); break;
                case SurfaceKind.Snow: Mark(p, n, R(0.14f, 0.22f), Cell(4 + Random.Range(0, 3), 2), Color.white, 0.4f, roll, host: host); break;
                case SurfaceKind.Dirt: Mark(p, n, R(0.2f, 0.32f), Cell(4 + Random.Range(0, 3), 2), Color.white, 0.9f, roll, host: host); break;
                default: Mark(p, n, R(0.11f, 0.17f), Cell(Random.Range(0, 6), 0), new Color(0.95f, 0.93f, 0.88f), 1, roll, host: host); break;
            }
        }

        // Giro do quadro para o "cima" da folha seguir `n` na tela.
        private float Roll(Vector3 n) { if (view == null) return 0; var t = view.transform; return Mathf.Atan2(Vector3.Dot(n, t.right), Vector3.Dot(n, t.up)) * Mathf.Rad2Deg; }

        /// <summary>Bala desviada: risco curto e um leque de fagulhas na direção nova.</summary>
        public void Ricochet(Vector3 p, Vector3 dir)
        {
            float far = Physics.Raycast(p + dir * 0.05f, dir, out hit, 14, World, QueryTriggerInteraction.Ignore) ? hit.distance : 14;
            if (far > 1) { shots[shotI] = new Shot { A = p, Dir = dir, D = far, T = 0, Gain = 0.55f }; shotI = (shotI + 1) % shots.Length; }
            for (int i = N(8); i > 0; i--) sparks.Emit(p, dir * R(4, 15) + Ball(1.6f), R(0.12f, 0.38f), R(0.003f, 0.006f), R(1, 1.8f), 10, 2);
        }

        /// <summary>Curto-circuito: lâmpada, painel ou portão.</summary>
        public void Spark(Vector3 p)
        {
            float floor = FloorUnder(p); Halo(p, 0.5f, 2, Cold, 0.09f); Lamp(p, 3, 6, Cold, 24); FxLights.Flash(p, 3, Cold.linear, 0.1f);
            for (int i = N(20); i > 0; i--) sparks.Emit(p, Ball(3.4f) + Vector3.up * R(-0.4f, 1.4f), R(0.3f, 0.95f), R(0.003f, 0.007f), R(1, 1.8f), 10, 0.8f, floor);
            Puff(puff, p, Vector3.up * 0.4f, 1.2f, 0.6f, new Color(0.5f, 0.5f, 0.5f), 0.2f);
        }

        /// <summary>Ar com pressão: pneu, cano. Uma baforada por chamada.</summary>
        public void Blow(Vector3 p, Vector3 dir, float power) => Puff(puff, p, dir * (2.6f * power) + Ball(0.35f * power), R(0.4f, 0.8f), 0.5f + 0.7f * power, new Color(0.7f, 0.68f, 0.64f), 0.4f);

        private static readonly Color Drop = new Color(0.3f, 0.33f, 0.35f);
        /// <summary>Água que escorre de um furo ou espirra: `n` gotas, que somem no piso.</summary>
        public void Water(Vector3 p, Vector3 v, float spread, float n)
        {
            int many = N(n); if (many == 0) return; float floor = FloorUnder(p);
            for (int i = many; i > 0; i--) { float z = R(0.006f, 0.013f); shards.Emit(p + Ball(0.008f), v + Ball(spread), new Vector3(z * 0.7f, z * 0.7f, z * 1.9f), Drop, R(0.45f, 0.8f), floor); }
        }

        private static readonly Color Frost = new Color(0.88f, 0.94f, 0.99f), Dust = new Color(0.97f, 0.96f, 0.94f);
        /// <summary>Jato de extintor: pó branco e pesado, ou gás frio, que se abre rente ao chão. `power` de 0 a 1.</summary>
        public void Powder(Vector3 p, Vector3 dir, float power, bool cold)
        {
            var v = dir * (R(5.5f, 9) * power) + Ball(0.7f) + (cold ? Vector3.down * 0.8f : Vector3.zero);
            Puff(powder, p + dir * R(0, 0.15f), v, cold ? R(0.4f, 0.75f) : R(0.7f, 1.25f), (cold ? 0.35f : 0.5f) + R(0.35f, 0.75f) * power, cold ? Frost : Dust, cold ? 0.45f : 0.7f);
        }

        /// <summary>O pó assenta e deixa o piso branco onde o jato caiu; some quando o limite de marcas do nível gráfico pede o lugar.</summary>
        public void Settle(Vector3 p, Vector3 dir, float power)
        {
            var at = p + new Vector3(dir.x, 0, dir.z) * R(1.2f, 3) + new Vector3(R(-0.4f, 0.4f), 0, R(-0.4f, 0.4f)); if (Physics.Linecast(p, at, World, QueryTriggerInteraction.Ignore)) at = p;
            if (!Physics.Raycast(at + Vector3.up * 0.05f, Vector3.down, out hit, 3, World, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f) return;
            Mark(hit.point, hit.normal, R(1.5f, 2.3f), Scorch(Random.Range(0, 2)), new Color(1.72f, 1.7f, 1.66f), 0.3f + 0.3f * power, R(0, 360), true);
        }

        /// <summary>Cilindro que estoura por pressão: nuvem branca de uma vez, estilhaço de chapa e nenhum fogo.</summary>
        public void Burst(Vector3 p, bool cold)
        {
            float floor = FloorUnder(p); Trauma(p, 0.6f, 12); Volumetrics.AddHole(p, p, 1.2f, 0.6f); var c = cold ? Frost : Dust; float slow = cold ? 0.65f : 1;
            // Miolo que incha no lugar, bolas atiradas para os lados, saia rente ao piso e grãos que caem.
            Puff(powder, p + Vector3.up * 0.25f, Vector3.up * 0.5f, 2.1f * slow, 3.4f, c, 0.95f);
            for (int i = Mathf.Max(4, N(9)); i > 0; i--) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.7f; Puff(powder, p + d * 0.2f, d * R(3, 7), R(1.1f, 2) * slow, R(1.3f, 2.4f), c, 0.85f); }
            int m = Mathf.Max(5, N(12)); for (int i = 0; i < m; i++) { float a = (i + R(-0.4f, 0.4f)) / m * Mathf.PI * 2; Puff(powder, new Vector3(p.x, Mathf.Max(floor + 0.25f, p.y - 0.8f), p.z), new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * R(5, 9), R(1.2f, 2.2f) * slow, R(1.1f, 1.9f), c, 0.65f); }
            if (!cold) for (int i = N(60); i > 0; i--) { float z = R(0.004f, 0.012f); chips.Emit(p, Random.onUnitSphere * R(2, 7) + Vector3.up * R(1, 3), Vector3.one * z, new Color(0.85f, 0.84f, 0.81f), R(0.8f, 1.8f), floor); }
            for (int i = N(26); i > 0; i--) { float z = R(0.008f, 0.03f); chips.Emit(p, Random.onUnitSphere * R(3, 9) + Vector3.up * 2, new Vector3(z, z * 0.3f, z * 1.6f), i % 3 == 0 ? new Color(0.5f, 0.5f, 0.5f) : new Color(0.5f, 0.06f, 0.04f), R(1.2f, 2.4f), floor); }
            for (int i = N(14); i > 0; i--) sparks.Emit(p, Ball(6) + Vector3.up * 2, R(0.1f, 0.35f), 0.004f, 1, 9, 2, floor);
            if (!cold) for (int i = 0; i < 3; i++) Settle(p, Quaternion.Euler(0, i * 120 + R(-30, 30), 0) * Vector3.forward, 1);
        }

        /// <summary>Vidro que se parte. `right` e `up` são os lados do pano, com o tamanho dele; `dir` é para onde a bala ia.</summary>
        public void GlassBreak(Vector3 center, Vector3 right, Vector3 up, Vector3 dir)
        {
            float floor = FloorUnder(center - up * 0.45f), area = right.magnitude * up.magnitude; int n = Mathf.Min(150, N(46 * Mathf.Sqrt(Mathf.Max(0.2f, area)) + 20)); var tint = new Color(0.34f, 0.44f, 0.45f);
            for (int i = 0; i < n; i++)
            {
                float u = R(-0.5f, 0.5f), v = R(-0.5f, 0.5f), near = Mathf.Exp(-4 * (u * u + v * v)), z = Mathf.Lerp(0.02f, 0.13f, Random.value * Random.value);
                shards.Emit(center + right * u + up * v, dir * R(0.4f, 4.5f) * near + Ball(0.8f), Vector3.one * z, tint * R(0.7f, 1.2f), R(3, 6), floor);
            }
            // Placas finas caem quase no lugar, com atraso; pó de vidro sai junto da bala.
            var face = Vector3.Cross(right, up).normalized; if (Vector3.Dot(face, dir) < 0) face = -face; var turn = face.sqrMagnitude > 0.1f ? Quaternion.LookRotation(face) : Quaternion.identity;
            for (int i = Mathf.Min(26, N(9 * Mathf.Sqrt(Mathf.Max(0.2f, area)))); i > 0; i--)
                shards.Emit(center + right * R(-0.45f, 0.45f) + up * R(-0.35f, 0.48f), face * R(0.1f, 0.7f) + Vector3.up * R(-0.2f, 0.5f), turn * new Vector3(R(0.07f, 0.2f), R(0.1f, 0.28f), 0.012f), tint * R(0.9f, 1.4f), R(4, 7), floor);
            for (int i = N(30); i > 0; i--) shards.Emit(center + right * R(-0.15f, 0.15f) + up * R(-0.15f, 0.15f), dir * R(2, 7) + Ball(1.8f), Vector3.one * R(0.004f, 0.012f), tint * 1.6f, R(0.8f, 1.8f), floor);
            for (int i = N(8); i > 0; i--) Puff(puff, center + right * R(-0.4f, 0.4f) + up * R(-0.4f, 0.4f), dir * R(0.3f, 1.2f), R(0.6f, 1.1f), R(0.5f, 0.9f), new Color(0.82f, 0.87f, 0.9f), 0.07f);
        }

        /// <summary>Objeto solto que se desfez: ripas, cacos ou retalhos na cor dele, do tamanho dele.</summary>
        public void Break(Vector3 p, Quaternion turn, Vector3 size, Vector3 dir, SurfaceKind of, Color tint, float amount = 1)
        {
            float floor = FloorUnder(p), big = Mathf.Clamp(Mathf.Max(size.x, Mathf.Max(size.y, size.z)), 0.2f, 1.2f); var dye = tint.linear; var pool = of == SurfaceKind.Glass ? shards : chips;
            for (int i = N((16 + 14 * big) * amount); i > 0; i--)
            {
                var at = p + turn * new Vector3(R(-0.5f, 0.5f) * size.x, R(-0.5f, 0.5f) * size.y, R(-0.5f, 0.5f) * size.z); float z = R(0.03f, 0.1f) * big;
                var shape = of == SurfaceKind.Wood ? new Vector3(z * 0.5f, z * 0.3f, z * R(2.5f, 5)) : of == SurfaceKind.Glass ? new Vector3(z, z * R(0.6f, 1.1f), z * 0.25f) : new Vector3(z * 1.4f, z * 0.12f, z * 1.1f);
                pool.Emit(at, dir * R(0.5f, 3) + (at - p) * R(1, 4) + Ball(0.8f) + Vector3.up * R(0.4f, 1.8f), shape, dye * R(0.6f, 1.15f), R(4, 7), floor);
            }
            for (int i = N(5); i > 0; i--) Puff(puff, p + Ball(0.2f * big), dir * R(0.2f, 0.9f) + Vector3.up * 0.3f, R(0.6f, 1.2f), R(0.6f, 1) * big, Color.Lerp(tint, new Color(0.7f, 0.68f, 0.64f), 0.6f), 0.28f);
        }

        // ---------------------------------------------------------------- corpo

        /// <summary>Acerto em alguém: poeira do tecido, faísca da placa e, com a opção ligada, sangue. `dir` é o sentido da bala; `dealt`, a vida perdida.</summary>
        public void Body(Vector3 p, Vector3 dir, float dealt, bool head, bool killed, bool armored)
        {
            if (armored) { for (int i = N(9 * (head ? 1.4f : 1)); i > 0; i--) sparks.Emit(p, -dir * R(1, 4) + Ball(2.6f), R(0.1f, 0.3f), R(0.003f, 0.005f), R(0.7f, 1.3f), 9, 1.5f); if (!RenderQuality.Reduce) Halo(p, 0.22f, 0.9f, Warm, 0.06f); }
            for (int i = N(2.4f); i > 0; i--) Puff(puff, p, -dir * R(0.2f, 0.9f) + Ball(0.4f), R(0.4f, 0.8f), R(0.3f, 0.55f), new Color(0.46f, 0.42f, 0.37f), 0.2f);
            if (!RenderQuality.Blood || dealt <= 0) return;
            float w = Mathf.Min(2, Mathf.Min(1, 0.25f + dealt / 70) * (head ? 1.5f : 1) * (killed ? 1.4f : 1) * (armored ? 0.35f : 1)); var red = new Color(0.09f, 0.004f, 0.003f);
            for (int i = N(1 + 2.2f * w); i > 0; i--) Puff(puff, p + dir * 0.05f, dir * R(0.5f, 2) + Ball(0.5f), R(0.3f, 0.6f), R(0.3f, 0.6f) * (0.6f + 0.4f * w), new Color(0.3f, 0.03f, 0.025f), 0.42f);
            float floor = FloorUnder(p);
            for (int i = N(7 * w); i > 0; i--) { float z = R(0.004f, 0.012f); chips.Emit(p, dir * R(0.6f, 4) + Ball(1.3f) + Vector3.up * R(0, 1.2f), new Vector3(z, z, z * 1.8f), red, R(0.8f, 1.6f), floor); }
            // Manchas atrás do alvo; tiro que a proteção segurou não chega a manchar.
            int splats = w < 0.3f ? 0 : w < 1 ? 1 : w < 1.6f ? 2 : 3;
            for (int i = 0; i < splats; i++)
            {
                var d = (dir + Ball(0.32f) + Vector3.down * (i == 0 ? 0.12f : 0.55f)).normalized;
                if (Physics.Raycast(p, d, out hit, 3.2f, World, QueryTriggerInteraction.Ignore)) Mark(hit.point, hit.normal, R(0.32f, 0.6f) * (0.7f + 0.3f * w), Cell(i == 0 ? Random.Range(0, 5) : 5 + Random.Range(0, 2), 3), Color.white, 0.95f, R(0, 360), blood: true);
            }
        }

        /// <summary>Poça que cresce sob o corpo parado.</summary>
        public void Pool(Vector3 at)
        {
            if (RenderQuality.Blood && Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out hit, 1.5f, World, QueryTriggerInteraction.Ignore)) Mark(hit.point, hit.normal, R(0.75f, 1.1f), Cell(7, 3), Color.white, 0.97f, R(0, 360), blood: true, grow: 7);
        }

        private static readonly Color Trodden = new Color(0.78f, 0.81f, 0.87f);
        /// <summary>Pisada funda na neve, com o bico da bota para `dir`. No limite do nível, a mais antiga some.</summary>
        public void Print(Vector3 p, Vector3 dir, bool left)
        {
            if (!Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out hit, 0.8f, World, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f) return;
            const float size = 0.42f, depth = 0.3f; var q = Quaternion.LookRotation(-hit.normal, dir) * Quaternion.Euler(0, 0, R(-7, 7));
            prints.Add(new MarkPool.M { P = hit.point, N = hit.normal, Q = q, Size = size, Depth = depth, At = Matrix4x4.TRS(hit.point, q, new Vector3(size, size, depth)), Dye = Trodden, Opacity = 1, Slant = left ? -1 : 1, Edge = Whole }, eye, look, cosHalf);
        }

        /// <summary>Poeira, ou respingo no molhado, sob o pé. `loud` de 0 a 1.</summary>
        public void Step(Vector3 p, SurfaceKind surface, float loud)
        {
            if (k < 0.3f || loud < 0.35f) return;
            if (Weather.Wet > 0.35f && Weather.Exposed(p + Vector3.up * 0.2f))
            {
                for (int i = N(5 * loud); i > 0; i--) { float z = R(0.004f, 0.009f); shards.Emit(p + Vector3.up * 0.02f, Ball(1.1f) + Vector3.up * R(0.6f, 1.8f), Vector3.one * z, new Color(0.3f, 0.33f, 0.35f), 0.6f, p.y); }
                return;
            }
            float a = surface == SurfaceKind.Dirt || surface == SurfaceKind.Snow ? 0.6f : surface == SurfaceKind.Concrete ? 0.28f : surface == SurfaceKind.Wood ? 0.07f : 0; if (a == 0) return;
            for (int i = N(1.6f * loud); i > 0; i--) Puff(puff, p + Vector3.up * 0.18f, Ball(0.35f) + Vector3.up * 0.35f, R(0.6f, 1.1f), R(0.4f, 0.8f), DustOf(surface), a * loud);
        }

        // ---------------------------------------------------------------- explosão

        /// <summary>Granada ou barril. `n` é a superfície de apoio, ou zero se estourou no ar. `power` 1 é a granada; a bomba do ponto usa Bomb.</summary>
        public void Explosion(Vector3 p, Vector3 n = default, float power = 1)
        {
            bool soft = RenderQuality.Reduce; float s = Mathf.Pow(power, 0.5f), floor = FloorUnder(p); bool low = p.y - floor < 1.2f; var c = p + Vector3.up * (low ? 0.55f * s : 0);
            Lamp(c + Vector3.up * 0.5f, 90 * power, 22 * s, new Color(1, 0.55f, 0.24f), 9); FxLights.Flash(c, 16 * s, new Color(1, 0.4f, 0.12f) * (soft ? 5 : 14) * power, 0.55f);
            Halo(c, 5.5f * s, soft ? 0.5f : 2.6f, new Color(1, 0.6f, 0.3f), 0.1f); Volumetrics.AddHole(c, c, 4.2f * s, 3.5f); Trauma(p, 0.9f * s, 22 * s);
            var fire = soft ? new Color(0.3f, 0.29f, 0.28f) : new Color(0.44f, 0.41f, 0.38f);
            Puff(boom, c + Vector3.up * 0.35f * s, Vector3.up * 0.8f, 1.5f * s, 5.6f * s, fire, 0.95f);
            for (int i = Mathf.Max(2, N(4)); i > 0; i--) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.7f; Puff(boom, c + d * 0.5f * s, d * R(3, 6) * s, R(0.8f, 1.4f) * s, R(2.4f, 3.6f) * s, fire, 0.85f); }
            for (int i = Mathf.Max(3, N(9)); i > 0; i--) { var d = Ball(1); d.y = Mathf.Abs(d.y); Puff(smoke, c + d * 0.7f * s, d * R(1.5f, 4) * s + Vector3.up * R(0.5f, 1.8f), R(4, 7) * s, R(2.6f, 4.4f) * s, Color.Lerp(new Color(0.24f, 0.23f, 0.22f), new Color(0.5f, 0.47f, 0.43f), Random.value), 0.75f); }
            // Saia de poeira correndo rente ao piso.
            if (low) { int m = Mathf.Max(6, N(16)); for (int i = 0; i < m; i++) { float a = (i + R(-0.4f, 0.4f)) / m * Mathf.PI * 2; Puff(puff, new Vector3(p.x, floor + 0.3f, p.z), new Vector3(Mathf.Cos(a), R(0.03f, 0.1f), Mathf.Sin(a)) * R(8, 13) * s, R(1.1f, 2.1f), R(1.8f, 3.2f) * s, new Color(0.6f, 0.57f, 0.52f), 0.5f); } }
            for (int i = N(90); i > 0; i--) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); sparks.Emit(c, d * R(6, 24) * s, R(0.25f, 0.9f), R(0.005f, 0.013f), R(1, 2), 12, 1.7f, floor); }
            for (int i = N(34); i > 0; i--) sparks.Emit(c + Ball(0.6f), Ball(4) + Vector3.up * R(1.5f, 6), R(1.2f, 2.8f), R(0.004f, 0.009f), R(0.7f, 1.3f), 1.6f, 1.4f, floor);
            for (int i = N(46); i > 0; i--) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); float z = R(0.012f, 0.06f); chips.Emit(p + Vector3.up * 0.1f, d * R(3, 11) * s, new Vector3(z, z * R(0.5f, 1), z * R(0.7f, 1.4f)), new Color(0.2f, 0.19f, 0.175f) * R(0.4f, 1.1f), R(3, 7), floor, Random.value < 0.25f ? 0.9f : 0); }
            for (int i = N(6); i > 0; i--) { var d = Random.onUnitSphere; d.y = 0.25f + Mathf.Abs(d.y) * 0.7f; trails[trailI] = new Trail { P = c, V = d.normalized * R(8, 14) * s, T = R(0.5f, 0.95f), Floor = floor }; trails[trailI].Life = trails[trailI].T; trailI = (trailI + 1) % trails.Length; }
            plumes[plumeI] = new Plume { P = new Vector3(p.x, Mathf.Max(floor, p.y - 0.6f), p.z), T = 5 * s, Life = 5 * s, Power = s }; plumeI = (plumeI + 1) % plumes.Length;
            Stain(p, n, floor, low, 3.4f * s); Burn(p, 2.7f * s);
        }

        // Queimado no piso e no que houver em volta: paredes e teto recebem a mancha deles.
        private void Stain(Vector3 p, Vector3 n, float floor, bool low, float size)
        {
            float heat = RenderQuality.Reduce ? 0.3f : 1; var o = p + (n.sqrMagnitude > 0.5f ? n : Vector3.up) * 0.12f;
            if (low) Mark(new Vector3(p.x, floor, p.z), Vector3.up, size, Scorch(0), Color.white, 0.95f, R(0, 360), true, heat: heat, cool: 4);
            int spare = 2;
            for (int i = 0; i < 5 && spare > 0; i++)
            {
                var d = i == 4 ? Vector3.up : Quaternion.Euler(0, i * 90, 0) * Vector3.forward;
                if (!Physics.Raycast(o, d, out hit, size * 0.5f, World, QueryTriggerInteraction.Ignore)) continue;
                Mark(hit.point, hit.normal, size * Mathf.Lerp(1.05f, 0.5f, hit.distance / (size * 0.5f)), Scorch(1), Color.white, 0.85f, R(0, 360), true, heat: heat * 0.5f, cool: 2.5f); spare--;
            }
        }

        /// <summary>A bomba do ponto: estouro central e outros em volta.</summary>
        public void Bomb(Vector3 p)
        {
            Explosion(p + Vector3.up * 0.4f, Vector3.up, 3.2f);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + R(0, 1); Puff(boom, p + new Vector3(Mathf.Cos(a) * 2.6f, 1.6f, Mathf.Sin(a) * 2.6f), Vector3.up * 2, R(1.6f, 2.4f), R(5, 7), Color.white, 0.9f); }
        }

        /// <summary>Granada de clarão: estouro branco. A cegueira de quem viu é ScreenBlind.</summary>
        public void Flash(Vector3 p)
        {
            bool soft = RenderQuality.Reduce; float floor = FloorUnder(p); Lamp(p + Vector3.up * 0.3f, 220, 26, Cold, 16); FxLights.Flash(p, 20, Cold.linear * (soft ? 6 : 40), 0.35f); Halo(p, soft ? 1.6f : 6.5f, soft ? 0.6f : 9, Cold, 0.14f); Trauma(p, 0.45f, 12);
            for (int i = N(60); i > 0; i--) sparks.Emit(p, Random.onUnitSphere * R(4, 17), R(0.15f, 0.6f), R(0.003f, 0.008f), R(1.3f, 2.4f), 10, 2.4f, floor);
            for (int i = N(6); i > 0; i--) Puff(smoke, p + Ball(0.2f), Ball(1.6f) + Vector3.up * 0.5f, R(1.4f, 2.6f), R(1.1f, 2), new Color(0.82f, 0.83f, 0.84f), 0.4f);
            if (p.y - floor < 0.8f) Mark(new Vector3(p.x, floor, p.z), Vector3.up, 1.1f, Scorch(1), Color.white, 0.6f, R(0, 360), true);
        }

        /// <summary>Granada de fumaça abrindo. A nuvem em si é Volumetrics.SetSmoke, a cada quadro, com a grade da simulação.</summary>
        public void SmokePop(Vector3 p)
        {
            float floor = FloorUnder(p); for (int i = N(9); i > 0; i--) sparks.Emit(p, Ball(4) + Vector3.up * 2, R(0.1f, 0.35f), 0.004f, 1, 9, 2, floor);
            for (int i = Mathf.Max(3, N(8)); i > 0; i--) { float a = R(0, 6.28f); Puff(puff, p + Vector3.up * 0.15f, new Vector3(Mathf.Cos(a) * 3.4f, R(0.4f, 2), Mathf.Sin(a) * 3.4f), R(0.9f, 1.5f), R(1.1f, 2), new Color(0.84f, 0.85f, 0.87f), 0.65f); }
        }

        /// <summary>Sacode a câmera conforme a distância.</summary>
        public void Trauma(Vector3 from, float strength, float reach) { float f = 1 - Vector3.Distance(from, eye) / reach; if (f > 0) trauma = Mathf.Min(1, Mathf.Max(trauma, strength * f * (RenderQuality.Reduce ? 0.25f : 1))); }

        // ---------------------------------------------------------------- quadro

        private void LateUpdate()
        {
            float dt = Time.deltaTime; var cam = view != null ? view : view = Camera.main;
            if (cam != null) { eye = cam.transform.position; look = cam.transform.forward; float h = cam.fieldOfView * Mathf.Deg2Rad * 0.5f; cosHalf = Mathf.Cos(Mathf.Atan(Mathf.Tan(h) * Mathf.Sqrt(1 + cam.aspect * cam.aspect)) + 0.08f); }
            sparkB.Begin(); haloB.Begin(); sideB.Begin(); frontB.Begin(); chipB.Begin(); metalB.Begin(); shardB.Begin(); markB.Begin(); bloodB.Begin(); printB.Begin();
            Burning(dt); Rounds(dt); Flashes(dt); Lights(dt);
            sparks.Tick(dt, eye, sparkB); ground ??= p => FloorUnder(p, 40); chips.Tick(dt, chipB, ground); shells.Tick(dt, metalB, ground); shards.Tick(dt, shardB, ground); marks.Tick(dt, markB, bloodB); prints.Tick(dt, printB, printB);
            printB.Draw(); markB.Draw(); bloodB.Draw(); chipB.Draw(); metalB.Draw(); shardB.Draw(); sparkB.Draw(); haloB.Draw(); sideB.Draw(); frontB.Draw();
            trauma = Mathf.Max(0, trauma - dt * 1.5f); float q = trauma * trauma * 2.6f, t = Time.time * 24;
            Shake = q > 1e-4f ? new Vector3(Mathf.PerlinNoise(t, 1.7f) - 0.5f, Mathf.PerlinNoise(5.3f, t) - 0.5f, (Mathf.PerlinNoise(t, 9.1f) - 0.5f) * 1.4f) * 2 * q : Vector3.zero;
        }

        private void Burning(float dt)
        {
            for (int i = 0; i < trails.Length; i++)
            {
                ref var r = ref trails[i]; if (r.T <= 0) continue; r.T -= dt; r.V.y -= 9.8f * dt; r.P += r.V * dt; r.Acc += dt; if (r.P.y < r.Floor) { r.T = 0; continue; }
                float left = Mathf.Max(0, r.T / r.Life); sparks.Emit(r.P, r.V * 0.3f, 0.12f, 0.016f * (0.4f + left), 1.6f, 0, 0);
                for (; r.Acc > 0.03f; r.Acc -= 0.03f) Puff(smoke, r.P - r.V * r.Acc, r.V * 0.06f + Vector3.up * 0.25f, R(0.8f, 1.5f), R(0.35f, 0.7f) * (0.5f + left), new Color(0.3f, 0.29f, 0.28f), 0.5f * left + 0.1f);
            }
            Hearth(dt);
            for (int i = 0; i < plumes.Length; i++)
            {
                ref var l = ref plumes[i]; if (l.T <= 0) continue; l.T -= dt; l.Acc += dt; float left = Mathf.Max(0, l.T / l.Life); if (l.Acc < 0.16f / Mathf.Max(0.35f, k)) continue; l.Acc = 0;
                Puff(smoke, l.P + new Vector3(R(-0.5f, 0.5f), 0.25f, R(-0.5f, 0.5f)) * l.Power, new Vector3(R(-0.2f, 0.2f), R(0.7f, 1.5f), R(-0.2f, 0.2f)) + Weather.Breeze, R(2, 3.6f), R(1, 1.9f) * l.Power, new Color(0.3f, 0.29f, 0.28f), 0.1f + 0.3f * left);
                if (left > 0.5f) sparks.Emit(l.P + Ball(0.7f), Vector3.up * R(0.6f, 1.8f) + Ball(0.4f), R(0.8f, 1.8f), R(0.003f, 0.007f), 0.9f, -0.4f, 0.8f);
            }
            if (burnN == 0) return; bool hot = false;
            for (int i = 0; i < burnN; i++) { if (burnHeat[i].x <= 0) continue; burnHeat[i].x = Mathf.Max(0, burnHeat[i].x - dt / 4.5f); hot = true; }
            if (hot) Shader.SetGlobalVectorArray(BurnHeatId, burnHeat);
        }

        private void Rounds(float dt)
        {
            for (int i = 0; i < shots.Length; i++)
            {
                ref var s = ref shots[i]; if (s.D <= 0) continue; s.T += dt * 230; float len = Mathf.Min(6, s.D * 0.45f), head = Mathf.Min(s.D, s.T), tail = Mathf.Max(0, s.T - len); if (tail >= s.D) { s.D = 0; continue; }
                var mid = s.A + s.Dir * ((head + tail) * 0.5f); float d = Vector3.Distance(mid, eye), w = Mathf.Clamp(d * 0.0036f, 0.026f, 0.14f);
                sparkB.Add(SparkPool.Streak(mid, s.Dir, Mathf.Max(0.05f, head - tail), w, eye), new Vector4(1, 1, 0, 0), new Vector4(1, 0.86f, 0.62f, 3.2f * s.Gain));
            }
        }

        private void Flashes(float dt)
        {
            for (int i = 0; i < flames.Length; i++)
            {
                ref var f = ref flames[i]; if (f.T <= 0) continue; float a = Mathf.Clamp01(f.T / f.Life); var cell = new Vector4(0.25f, 0.25f, f.Col * 0.25f, 1 - (f.Row + 1) * 0.25f); var to = (eye - f.P).normalized; float face = Mathf.Abs(Vector3.Dot(to, f.Dir)), z = f.Size * (1.12f - 0.25f * a);
                float g = f.Gain * (0.35f + 0.65f * a) * 1.5f, sideK = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 0.98f, face)), frontK = 0.4f + 0.6f * face;
                if (sideK > 0.02f) sideB.Add(SparkPool.Streak(f.P + f.Dir * z * 0.5f, f.Dir, z, z, eye), cell, new Vector4(1, 1, 1, g * sideK));
                frontB.Add(Face(f.P + f.Dir * z * 0.05f + to * 0.02f, z * 0.85f, f.Roll), cell, new Vector4(1, 1, 1, g * frontK));
                haloB.Add(Face(f.P + f.Dir * z * 0.15f, z * 1.8f, 0), new Vector4(1, 1, 0, 0), new Vector4(1, 0.56f, 0.26f, 0.25f * f.Gain * a));
                // Um quadro inteiro à vista, mesmo quando ele dura mais que o clarão.
                f.T = f.Fresh && dt > f.T ? 1e-4f : f.T - dt; f.Fresh = false;
            }
            for (int i = 0; i < glows.Length; i++)
            {
                ref var g = ref glows[i]; if (g.T <= 0) continue; float a = g.T / g.Life; haloB.Add(Face(g.P, g.Size * (1.2f - 0.2f * a), 0), new Vector4(1, 1, 0, 0), new Vector4(g.Tint.r, g.Tint.g, g.Tint.b, g.Gain * a * a)); g.T -= dt;
            }
        }

        private Matrix4x4 Face(Vector3 p, float size, float roll) { var z = eye - p; return Matrix4x4.TRS(p, (z.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(z, view != null ? view.transform.up : Vector3.up) : Quaternion.identity) * Quaternion.Euler(0, 0, roll), new Vector3(size, size, size)); }

        private void Lights(float dt)
        {
            for (int i = 0; i < lamps.Length; i++) { var l = lamps[i]; if (!l.enabled) continue; l.intensity *= Mathf.Exp(-lampFade[i] * dt); if (l.intensity < 0.05f) l.enabled = false; }
        }
    }
}
