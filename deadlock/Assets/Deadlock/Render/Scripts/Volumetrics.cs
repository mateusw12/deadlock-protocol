using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Render
{
    /// <summary>Nuvens de fumaça, furos de bala nelas e poeira do ar. Guarda o estado que Volumetrics.shader lê.</summary>
    public static class Volumetrics
    {
        /// <summary>Iguais a MAX_SMOKE e MAX_HOLES em Volumetrics.shader.</summary>
        public const int MaxSmoke = 4, MaxHoles = 12;
        /// <summary>Grade que a simulação preenche: x + CellsX * (y + CellsY * z).</summary>
        public const int CellsX = 13, CellsY = 7;
        private const int W = 16, H = 10;

        /// <summary>Força do sol na poeira. A fase ajusta; 0 desliga.</summary>
        public static float SunDust = 0.0012f;
        /// <summary>Brilho das luzes de efeito no ar.</summary>
        public static float Glow = 0.02f;
        /// <summary>Até onde a poeira é marchada, em metros.</summary>
        public static float Range = 40;
        public static Color SmokeTint = new Color(0.82f, 0.83f, 0.85f), PowderTint = new Color(0.97f, 0.96f, 0.94f);

        private struct Cloud { public bool On, Powder; public int Id; public Vector4 Body; public float Density, Age, Cell; }
        private static readonly Cloud[] clouds = new Cloud[MaxSmoke];
        private static readonly int[] order = new int[MaxSmoke];
        private static readonly Vector4[] body = new Vector4[MaxSmoke], look = new Vector4[MaxSmoke], amb = new Vector4[MaxSmoke * 2], kind = new Vector4[MaxSmoke];
        private static readonly Vector4[] holeA = new Vector4[MaxHoles], holeB = new Vector4[MaxHoles], outA = new Vector4[MaxHoles], outB = new Vector4[MaxHoles];
        private static readonly float[] holeBorn = new float[MaxHoles], holeLife = new float[MaxHoles];
        private static int nextHole;
        private static readonly byte[] slab = new byte[W * H * W * MaxSmoke];
        private static Texture3D cells;
        private static readonly Vector3[] upDown = { Vector3.up, Vector3.down };
        private static readonly Color[] skyGround = new Color[2];

        private static readonly int SmokeId = Shader.PropertyToID("_DL_Smoke"), LookId = Shader.PropertyToID("_DL_SmokeLook"), AmbId = Shader.PropertyToID("_DL_SmokeAmb"),
            SmokeCountId = Shader.PropertyToID("_DL_SmokeCount"), HoleAId = Shader.PropertyToID("_DL_HoleA"), HoleBId = Shader.PropertyToID("_DL_HoleB"),
            HoleCountId = Shader.PropertyToID("_DL_HoleCount"), CellsId = Shader.PropertyToID("_DL_SmokeCells"), KindId = Shader.PropertyToID("_DL_SmokeKind");

        /// <summary>
        /// Cria ou atualiza a nuvem `id`; chame a cada quadro. `at` é o piso no centro, já em coordenadas do Unity.
        /// `powder` é pó de extintor, mais branco e que assenta. `filled` vem na ordem do Core (x espelhado aqui) e só é lido quando a nuvem aparece.
        /// </summary>
        public static void SetSmoke(int id, Vector3 at, float radius, float density, float age, float cell, byte[] filled, bool powder = false)
        {
            int slot = Find(id);
            if (slot < 0)
            {
                // Sem vaga, sai a mais velha: é a que está mais perto de sumir.
                slot = 0;
                for (int i = 0; i < MaxSmoke; i++) { if (!clouds[i].On) { slot = i; break; } if (clouds[i].Age > clouds[slot].Age) slot = i; }
                Fill(slot, filled);
            }
            clouds[slot] = new Cloud { On = true, Powder = powder, Id = id, Body = new Vector4(at.x, at.y, at.z, radius), Density = density, Age = age, Cell = cell };
        }

        public static void RemoveSmoke(int id) { int s = Find(id); if (s >= 0) clouds[s].On = false; }

        /// <summary>Abre um túnel na fumaça que se fecha em `seconds`: bala (a até b) ou explosão (a igual a b).</summary>
        public static void AddHole(Vector3 a, Vector3 b, float radius, float seconds)
        {
            int i = nextHole; nextHole = (nextHole + 1) % MaxHoles;
            holeA[i] = new Vector4(a.x, a.y, a.z, radius); holeB[i] = new Vector4(b.x, b.y, b.z, 1);
            holeBorn[i] = Time.time; holeLife[i] = Mathf.Max(seconds, 1e-3f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            for (int i = 0; i < MaxSmoke; i++) clouds[i].On = false;
            System.Array.Clear(holeLife, 0, MaxHoles); nextHole = 0;
        }

        internal static bool Wanted(bool air)
        {
            if (FxLights.Count > 0 || (air && SunDust > 0)) return true;
            for (int i = 0; i < MaxSmoke; i++) if (clouds[i].On) return true;
            return false;
        }

        /// <summary>x sol no pó, y brilho das luzes, z quadro do ruído (0 parado, sem acumulação temporal), w alcance.</summary>
        internal static Vector4 Air(bool air, bool temporal) => new Vector4(air ? SunDust : 0, Glow, temporal ? 1 + (Time.frameCount & 63) : 0, Range);

        internal static void Upload(Vector3 eye)
        {
            int n = 0;
            for (int i = 0; i < MaxSmoke; i++)
            {
                if (!clouds[i].On || clouds[i].Density <= 0) continue;
                int j = n++; float d = Dist(i, eye);
                while (j > 0 && Dist(order[j - 1], eye) > d) { order[j] = order[j - 1]; j--; }
                order[j] = i;
            }
            for (int i = 0; i < n; i++)
            {
                var c = clouds[order[i]];
                var tint = (c.Powder ? PowderTint : SmokeTint).linear; kind[i] = new Vector4(tint.r, tint.g, tint.b, c.Powder ? 1 : 0);
                body[i] = c.Body; look[i] = new Vector4(c.Density, c.Age, order[i], c.Cell);
                LightProbes.GetInterpolatedProbe((Vector3)c.Body + Vector3.up, null, out SphericalHarmonicsL2 sh);
                sh.Evaluate(upDown, skyGround);
                amb[i * 2] = skyGround[0]; amb[i * 2 + 1] = skyGround[1];
            }
            int m = 0;
            for (int i = 0; i < MaxHoles && n > 0; i++)
            {
                float k = holeLife[i] > 0 ? (Time.time - holeBorn[i]) / holeLife[i] : 1;
                if (k < 0 || k >= 1) continue;
                outA[m] = holeA[i]; outB[m] = holeB[i]; outB[m++].w = 1 - k * k;
            }
            Shader.SetGlobalInteger(SmokeCountId, n); Shader.SetGlobalInteger(HoleCountId, m);
            Shader.SetGlobalVectorArray(SmokeId, body); Shader.SetGlobalVectorArray(LookId, look); Shader.SetGlobalVectorArray(AmbId, amb);
            Shader.SetGlobalVectorArray(HoleAId, outA); Shader.SetGlobalVectorArray(HoleBId, outB);
            Shader.SetGlobalVectorArray(KindId, kind);
            Shader.SetGlobalTexture(CellsId, Cells());
        }

        private static float Dist(int i, Vector3 eye) => ((Vector3)clouds[i].Body - eye).sqrMagnitude;
        private static int Find(int id) { for (int i = 0; i < MaxSmoke; i++) if (clouds[i].On && clouds[i].Id == id) return i; return -1; }

        private static Texture3D Cells()
        {
            if (cells != null) return cells;
            cells = new Texture3D(W, H, W * MaxSmoke, TextureFormat.R8, false) { name = "Deadlock Smoke Cells", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            cells.SetPixelData(slab, 0); cells.Apply(false);
            return cells;
        }

        // O centro da grade de 13 cai entre dois texels da de 16: cada texel é a média das células vizinhas.
        private static void Fill(int slot, byte[] filled)
        {
            int At(int x, int y, int z) => x < 0 || z < 0 || x >= CellsX || z >= CellsX ? 0 : filled[CellsX - 1 - x + CellsX * (y + CellsY * z)];
            for (int z = 0; z < W; z++)
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        slab[x + W * (y + H * (z + W * slot))] = y >= CellsY ? (byte)0 : (byte)((At(x - 2, y, z - 2) + At(x - 1, y, z - 2) + At(x - 2, y, z - 1) + At(x - 1, y, z - 1)) / 4);
            var t = Cells(); t.SetPixelData(slab, 0); t.Apply(false);
        }
    }
}
