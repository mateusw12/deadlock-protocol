using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Quantidade de cada granada.</summary>
    public sealed class GrenadeCounts : IEquatable<GrenadeCounts>
    {
        public int Frag, Smoke, Flash;
        public GrenadeCounts() { }
        public GrenadeCounts(int frag, int smoke, int flash) { Frag = frag; Smoke = smoke; Flash = flash; }
        public int this[GrenadeId id]
        {
            get => id == GrenadeId.Frag ? Frag : id == GrenadeId.Smoke ? Smoke : id == GrenadeId.Flash ? Flash : 0;
            set { if (id == GrenadeId.Frag) Frag = value; else if (id == GrenadeId.Smoke) Smoke = value; else if (id == GrenadeId.Flash) Flash = value; }
        }
        public int Total => Frag + Smoke + Flash;
        public void Set(GrenadeCounts o) { Frag = o.Frag; Smoke = o.Smoke; Flash = o.Flash; }
        public GrenadeCounts Clone() => new GrenadeCounts(Frag, Smoke, Flash);
        public bool Equals(GrenadeCounts o) => o != null && Frag == o.Frag && Smoke == o.Smoke && Flash == o.Flash;
        public override bool Equals(object o) => Equals(o as GrenadeCounts);
        public override int GetHashCode() => HashCode.Combine(Frag, Smoke, Flash);
        public override string ToString() => $"frag {Frag}, smoke {Smoke}, flash {Flash}";
    }

    public sealed class GrenadeDef
    {
        public GrenadeId Id; public string Name, Kind, Description;
        /// <summary>Preço da unidade; granada é consumível.</summary>
        public int Cost;
        /// <summary>Quantas cabem no cinto.</summary>
        public int Max;
        public int RequiresLevel;
        /// <summary>Segundos entre soltar e estourar. A de fumaça abre ao parar, e o pavio é só o limite.</summary>
        public float Fuse;
        /// <summary>Alcance do efeito, em metros.</summary>
        public float Radius;
        /// <summary>Segundos de fumaça ou da cegueira mais forte.</summary>
        public float Duration;
    }

    public static class Grenades
    {
        /// <summary>Ordem da tecla 4, da loja e da tela.</summary>
        public static readonly IReadOnlyList<GrenadeDef> All = new[]
        {
            new GrenadeDef
            {
                Id = GrenadeId.Frag, Name = "Caroço", Kind = "Granada explosiva", Cost = 160, Max = 1, RequiresLevel = 0, Fuse = 1.6f, Radius = 7, Duration = 0,
                Description = "Quica, rola e estoura em menos de dois segundos. Parede segura o estilhaço; você, não.",
            },
            new GrenadeDef
            {
                Id = GrenadeId.Smoke, Name = "Cerração", Kind = "Granada de fumaça", Cost = 110, Max = 1, RequiresLevel = 0, Fuse = 5, Radius = 4, Duration = 15,
                Description = "Abre uma nuvem de quatro metros quando para. Ninguém enxerga através dela, nem eles, nem você.",
            },
            new GrenadeDef
            {
                Id = GrenadeId.Flash, Name = "Vaga-Lume", Kind = "Granada de luz", Cost = 90, Max = 2, RequiresLevel = 0, Fuse = 1.5f, Radius = 20, Duration = 3.4f,
                Description = "Cega e atordoa quem estiver olhando. Vire o rosto antes que ela acenda.",
            },
        };
        public static IReadOnlyList<GrenadeDef> List => All;
        /// <summary>None devolve nulo.</summary>
        public static GrenadeDef Get(GrenadeId id) => id == GrenadeId.None ? null : All[(int)id - 1];
    }
}
