using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deadlock.Render
{
    /// <summary>Tudo o que o render usa em jogo, com referência direta para entrar no build. Montado por Deadlock/Render/Montar recursos.</summary>
    public sealed class GraphicsLibrary : ScriptableObject
    {
        [Tooltip("Low, Medium, High, Ultra")] public UniversalRenderPipelineAsset[] Pipelines;
        public VolumeProfile Profile;
        public Texture2D Noise, Detail;
        public Material Puff, Jet, Boom, Spark, Halo, MuzzleSide, MuzzleFront, Mark, Blood, Chip, Metal, Shard, Rain, Splash, Mote, Ash, Snow, Sky;

        private static GraphicsLibrary loaded;
        public static GraphicsLibrary Load()
        {
            if (loaded == null) loaded = Resources.Load<GraphicsLibrary>("Render/GraphicsLibrary");
            if (loaded == null) Debug.LogError("GraphicsLibrary ausente: rode Deadlock/Render/Montar recursos");
            return loaded;
        }
    }
}
