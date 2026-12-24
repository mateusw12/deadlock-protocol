using Deadlock.Core;

namespace Deadlock.Render
{
    /// <summary>O que cada nível de qualidade liga. Sombra, SSAO e fumaça também ficam gravados nos assets de Assets/Settings (menu Deadlock/Render/Montar recursos).</summary>
    public sealed class TierDef
    {
        public QualityTier Id;
        /// <summary>Teto de memória de vídeo do jogo inteiro, em MB.</summary>
        public int VramMb;
        public int ShadowMap, Cascades; public float ShadowDistance;
        /// <summary>Atlas de sombra das lâmpadas; 0 desliga.</summary>
        public int LampShadowMap;
        /// <summary>Lâmpadas com sombra ao mesmo tempo.</summary>
        public int LampShadows;
        /// <summary>0 desligada, 1 baixa, 2 média, 3 alta.</summary>
        public int SoftShadows;
        /// <summary>Quantos níveis de mipmap descartar em toda textura.</summary>
        public int MipLimit;
        public int TextureMb, Aniso;
        public bool Ao, AoHalf; public int AoSamples;
        public int VolumeDivisor; public bool Air;
        public int Marks; public float Particles;
        /// <summary>Luzes de verdade para tiro e explosão.</summary>
        public int FxLamps;
        public float LodBias; public int BoneWeights;
        public bool Stp, Bloom;
        public int RainDrops, Splashes, Motes;

        public static readonly TierDef[] All =
        {
            new TierDef { Id = QualityTier.Low, VramMb = 870, ShadowMap = 1024, Cascades = 1, ShadowDistance = 24, LampShadowMap = 0, LampShadows = 0, SoftShadows = 1, MipLimit = 1, TextureMb = 350, Aniso = 2,
                Ao = false, AoHalf = true, AoSamples = 4, VolumeDivisor = 3, Air = false, Marks = 48, Particles = 0.35f, FxLamps = 1, LodBias = 0.7f, BoneWeights = 2, Stp = false, Bloom = false, RainDrops = 1500, Splashes = 250, Motes = 0 },
            new TierDef { Id = QualityTier.Medium, VramMb = 1740, ShadowMap = 2048, Cascades = 2, ShadowDistance = 40, LampShadowMap = 1024, LampShadows = 2, SoftShadows = 2, MipLimit = 0, TextureMb = 900, Aniso = 4,
                Ao = true, AoHalf = true, AoSamples = 4, VolumeDivisor = 2, Air = true, Marks = 128, Particles = 0.65f, FxLamps = 2, LodBias = 1f, BoneWeights = 4, Stp = true, Bloom = true, RainDrops = 4000, Splashes = 700, Motes = 250 },
            new TierDef { Id = QualityTier.High, VramMb = 2660, ShadowMap = 4096, Cascades = 3, ShadowDistance = 60, LampShadowMap = 2048, LampShadows = 4, SoftShadows = 2, MipLimit = 0, TextureMb = 1500, Aniso = 8,
                Ao = true, AoHalf = false, AoSamples = 8, VolumeDivisor = 2, Air = true, Marks = 256, Particles = 1f, FxLamps = 3, LodBias = 1.5f, BoneWeights = 4, Stp = true, Bloom = true, RainDrops = 8000, Splashes = 1400, Motes = 500 },
            new TierDef { Id = QualityTier.Ultra, VramMb = 4096, ShadowMap = 4096, Cascades = 4, ShadowDistance = 90, LampShadowMap = 4096, LampShadows = 6, SoftShadows = 3, MipLimit = 0, TextureMb = 2700, Aniso = 16,
                Ao = true, AoHalf = false, AoSamples = 12, VolumeDivisor = 1, Air = true, Marks = 440, Particles = 1.3f, FxLamps = 4, LodBias = 2f, BoneWeights = 4, Stp = true, Bloom = true, RainDrops = 14000, Splashes = 2400, Motes = 800 },
        };

        public static TierDef Of(QualityTier t) => All[(int)t];
    }
}
