using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    public enum UpgradeId { None = 0, Reserve, Armor, Mobility, Reload, Vitality, Stability }
    public enum UpgradeFormat { Percent, Points }

    public sealed class UpgradeDef
    {
        public UpgradeId Id; public string Name, Description;
        /// <summary>Custo de cada nível; o tamanho define o nível máximo.</summary>
        public int[] Costs;
        /// <summary>Valor somado ao atributo base por nível.</summary>
        public float PerLevel;
        /// <summary>Como mostrar o valor para o jogador.</summary>
        public UpgradeFormat Format;
        /// <summary>Atributo mostrado no antes/depois.</summary>
        public string StatLabel;
        public float Base;
        /// <summary>Melhoria exigida e o nível dela; None é nenhuma.</summary>
        public UpgradeId Requires; public int RequiresLevel;
    }

    /// <summary>Nível comprado de cada melhoria; 0 é nenhum.</summary>
    public sealed class UpgradeLevels : IEquatable<UpgradeLevels>
    {
        private readonly int[] _lv = new int[7];
        public int this[UpgradeId id] { get => _lv[(int)id]; set { if (id != UpgradeId.None) _lv[(int)id] = value; } }
        public UpgradeLevels Clone() { var c = new UpgradeLevels(); Array.Copy(_lv, c._lv, _lv.Length); return c; }
        public bool Equals(UpgradeLevels o) { if (o == null) return false; for (int i = 0; i < _lv.Length; i++) if (_lv[i] != o._lv[i]) return false; return true; }
        public override bool Equals(object o) => Equals(o as UpgradeLevels);
        public override int GetHashCode() { int h = 17; foreach (int v in _lv) h = h * 31 + v; return h; }
    }

    public static class Upgrades
    {
        public static readonly IReadOnlyList<UpgradeDef> All = new[]
        {
            new UpgradeDef
            {
                Id = UpgradeId.Reserve, Name = "Cinto estendido", Description = "Mais munição de reserva para todos os equipamentos.",
                Costs = new[] { 400, 700, 1100 }, PerLevel = 0.25f, Format = UpgradeFormat.Percent, StatLabel = "Reserva", Base = 1,
            },
            new UpgradeDef
            {
                Id = UpgradeId.Armor, Name = "Placas compostas", Description = "Aumenta a proteção com que você entra em cada fase.",
                Costs = new[] { 500, 900, 1400 }, PerLevel = 25, Format = UpgradeFormat.Points, StatLabel = "Proteção", Base = 50,
            },
            new UpgradeDef
            {
                Id = UpgradeId.Mobility, Name = "Exo-tornozeleiras", Description = "Velocidade de movimento maior em pé, correndo ou agachado.",
                Costs = new[] { 600, 1000 }, PerLevel = 0.06f, Format = UpgradeFormat.Percent, StatLabel = "Velocidade", Base = 1,
            },
            new UpgradeDef
            {
                Id = UpgradeId.Reload, Name = "Luvas de precisão", Description = "Reduz o tempo de recarga de todos os equipamentos.",
                Costs = new[] { 500, 850, 1300 }, PerLevel = -0.1f, Format = UpgradeFormat.Percent, StatLabel = "Tempo de recarga", Base = 1,
            },
            new UpgradeDef
            {
                Id = UpgradeId.Vitality, Name = "Injetor de campo", Description = "Aumenta a vida máxima.",
                Costs = new[] { 900, 1500 }, PerLevel = 20, Format = UpgradeFormat.Points, StatLabel = "Vida", Base = 100,
                Requires = UpgradeId.Armor, RequiresLevel = 1,
            },
            new UpgradeDef
            {
                Id = UpgradeId.Stability, Name = "Estabilizador", Description = "Reduz recuo visual e dispersão acumulada.",
                Costs = new[] { 700, 1200 }, PerLevel = -0.15f, Format = UpgradeFormat.Percent, StatLabel = "Recuo", Base = 1,
                Requires = UpgradeId.Reload, RequiresLevel = 1,
            },
        };
        public static IReadOnlyList<UpgradeDef> List => All;
        public static UpgradeDef Get(UpgradeId id) => id == UpgradeId.None ? null : All[(int)id - 1];
    }
}
