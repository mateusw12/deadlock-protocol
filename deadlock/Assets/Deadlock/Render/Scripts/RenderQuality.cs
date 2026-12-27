using System;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Render
{
    /// <summary>Nível em vigor. GraphicsDirector escreve; Fx e Weather leem.</summary>
    public static class RenderQuality
    {
        public static TierDef Tier { get; private set; } = TierDef.Of(QualityTier.Medium);
        public static bool Reduce { get; private set; }
        public static bool Blood { get; private set; } = true;
        /// <summary>Reflexo do céu em metal, vidro e água.</summary>
        public static bool Reflections { get; private set; } = true;
        /// <summary>Gotas e flocos na lente.</summary>
        public static bool Lens { get; private set; } = true;
        public static event Action Changed;

        internal static void Set(TierDef tier, bool reduce, bool blood, bool reflections, bool lens)
        {
            bool same = Tier == tier && Reduce == reduce && Blood == blood && Reflections == reflections && Lens == lens;
            Tier = tier; Reduce = reduce; Blood = blood; Reflections = reflections; Lens = lens;
            if (!same) Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() { Tier = TierDef.Of(QualityTier.Medium); Reduce = false; Blood = true; Reflections = true; Lens = true; Changed = null; }
    }
}
