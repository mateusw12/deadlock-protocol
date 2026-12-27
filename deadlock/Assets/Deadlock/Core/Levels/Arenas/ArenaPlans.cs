using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Nome de um lugar da fase, para planta, rádio e tela.</summary>
    public sealed class Callout
    {
        public readonly string Name, NameEn; public readonly Vec3 P;
        public Callout(string name, string nameEn, double x, double y, double z) { Name = name; NameEn = nameEn; P = Dsl.V(x, y, z); }
    }

    /// <summary>Rota principal: por onde passa, da base do ataque à da defesa.</summary>
    public sealed class Lane
    {
        public readonly string Name; public readonly Vec3[] Via;
        public Lane(string name, params Vec3[] via) { Name = name; Via = via; }
    }

    /// <summary>O desenho de uma fase competitiva: lugares, rotas e onde a bomba acontece.</summary>
    public sealed class ArenaPlan
    {
        public string Id; public Arena Arena; public Lane[] Lanes; public Callout[] Callouts;
        /// <summary>Nascimentos espalhados pela área toda, para Cada um por si: vizinhos não se enxergam.</summary>
        public Vec3[] Solo;
    }

    /// <summary>Desenho de cada fase nova, por id.</summary>
    public static class ArenaPlans
    {
        public static readonly IReadOnlyList<ArenaPlan> All = new[] { ArenaWarehouse.Plan, ArenaMarket.Plan, ArenaSnowBase.Plan };
        /// <summary>Nulo se a fase não tem desenho registrado.</summary>
        public static ArenaPlan Get(string id) { foreach (var p in All) if (p.Id == id) return p; return null; }
    }
}
