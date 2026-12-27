using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Cenários do jogo. Gerados sob demanda e idênticos a cada chamada.</summary>
    public static class Levels
    {
        private static readonly Func<LevelDef>[] Factories = { ArenaWarehouse.Warehouse, ClassicStation.Station, ClassicCity.City, ClassicLab.Lab, ClassicPort.Port, ArenaVillage.Village, ArenaMarket.Market, ArenaRuins.Ruins, ArenaSnowBase.SnowBase };
        /// <summary>As fases da versão web, só para referência e comparação.</summary>
        private static readonly Func<LevelDef>[] Old = { ClassicWarehouse.Warehouse, ClassicStation.Station, ClassicCity.City, ClassicLab.Lab, ClassicPort.Port };
        private static readonly Dictionary<Func<LevelDef>, LevelDef> Cache = new Dictionary<Func<LevelDef>, LevelDef>();
        public static int Count => Factories.Length;

        public static LevelDef Get(int index)
        {
            if (index < 0 || index >= Factories.Length) throw new ArgumentOutOfRangeException(nameof(index), $"Fase inexistente: {index}");
            return Make(Factories[index]);
        }
        public static IEnumerable<LevelDef> All() { for (int i = 0; i < Count; i++) yield return Get(i); }
        public static IEnumerable<LevelDef> Classic() { foreach (var f in Old) yield return Make(f); }

        private static LevelDef Make(Func<LevelDef> f)
        {
            lock (Cache) return Cache.TryGetValue(f, out var hit) ? hit : Cache[f] = f();
        }
    }
}
