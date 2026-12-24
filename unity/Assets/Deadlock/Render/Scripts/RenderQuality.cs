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
        public static event Action Changed;

        internal static void Set(TierDef tier, bool reduce, bool blood)
        {
            bool same = Tier == tier && Reduce == reduce && Blood == blood;
            Tier = tier; Reduce = reduce; Blood = blood;
            if (!same) Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() { Tier = TierDef.Of(QualityTier.Medium); Reduce = false; Blood = true; Changed = null; }
    }
}
