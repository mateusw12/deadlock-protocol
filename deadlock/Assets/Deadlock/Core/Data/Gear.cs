using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class GearDef
    {
        public GearId Id; public string Name, Kind, Description; public int Cost;
        /// <summary>Proteção somada à inicial.</summary>
        public float Armor;
        /// <summary>Parte do dano que a proteção segura enquanto existir.</summary>
        public float Absorb;
        /// <summary>Capacete: tiro na cabeça vale como tiro no corpo.</summary>
        public bool Helmet;
        /// <summary>Multiplicador da velocidade. No escudo, com ele abaixado.</summary>
        public float Mobility;
    }

    public static class GearRules
    {
        public static bool IsVest(GearId id) => id == GearId.Vest || id == GearId.Military;
        /// <summary>Visor noturno: id na loja, preço e segundos para baixar e levantar.</summary>
        public const string Visor = "nvg";
        public const int VisorPrice = 600;
        public const float VisorDon = 0.42f, VisorDoff = 0.3f;
        /// <summary>Clarão visto pelo aparelho ofusca este tanto a mais.</summary>
        public const float VisorGlare = 1.35f;
    }

    public static class Gears
    {
        /// <summary>Na ordem da loja.</summary>
        public static readonly IReadOnlyList<GearDef> All = new[]
        {
            new GearDef
            {
                Id = GearId.Vest, Name = "Tatu", Kind = "Colete policial", Cost = 650, Armor = 40, Absorb = 0.66f, Helmet = false, Mobility = 1,
                Description = "Veste por cima da roupa e não pesa. Cobre o tronco; a cabeça continua por sua conta.",
            },
            new GearDef
            {
                Id = GearId.Military, Name = "Jabuti", Kind = "Colete militar e capacete", Cost = 2100, Armor = 90, Absorb = 0.75f, Helmet = true, Mobility = 0.95f,
                Description = "Placas rígidas na frente e nas costas e capacete balístico. Aguenta muito mais e deixa você um pouco mais lento.",
            },
            new GearDef
            {
                Id = GearId.Shield, Name = "Paredão", Kind = "Escudo policial", Cost = 1500, Armor = 0, Absorb = 0, Helmet = false, Mobility = 0.84f,
                Description = "Levantado, repele qualquer tiro que bater nele. Ocupa uma mão inteira: só dá para usar pistola, faca e granada.",
            },
        };
        public static IReadOnlyList<GearDef> List => All;
        /// <summary>None devolve nulo.</summary>
        public static GearDef Get(GearId id) => id == GearId.None ? null : All[(int)id - 1];
    }
}
