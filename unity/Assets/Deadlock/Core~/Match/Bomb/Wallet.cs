using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Dinheiro da partida. Lógica pura: quando se pode gastar é decisão da partida.</summary>
    public sealed class Wallet
    {
        private readonly int[] _cash;
        private readonly int[] _teams;
        private readonly int _start;
        /// <summary>Derrotas seguidas de cada time.</summary>
        private readonly int[] _losses = new int[2];

        /// <summary>Time de cada participante, na ordem dos ids.</summary>
        public Wallet(IReadOnlyList<int> teams, int start = BombRules.StartMoney)
        {
            _start = start;
            _teams = new int[teams.Count]; _cash = new int[teams.Count];
            for (int i = 0; i < _teams.Length; i++) _teams[i] = teams[i];
            Reset();
        }

        private bool Has(int id) => id >= 0 && id < _cash.Length;
        public int Of(int id) => Has(id) ? _cash[id] : 0;

        /// <summary>Todos voltam ao valor inicial e as sequências de derrota zeram.</summary>
        public void Reset() { for (int i = 0; i < _cash.Length; i++) _cash[i] = _start; _losses[0] = _losses[1] = 0; }

        /// <summary>Soma ou desconta, sempre entre zero e o teto.</summary>
        public void Earn(int id, int amount) { if (Has(id)) _cash[id] = Math.Min(BombRules.MaxMoney, Math.Max(0, _cash[id] + amount)); }

        /// <summary>Adversário rende, aliado custa; cair sozinho não muda nada.</summary>
        public void Kill(int by, int victim)
        {
            if (by != victim && Has(by)) Earn(by, Has(victim) && _teams[by] == _teams[victim] ? -BombRules.AllyFine : BombRules.KillPrize);
        }

        /// <summary>Paga os dois times pelo fim da rodada e devolve quanto coube a cada um.</summary>
        public int[] Round(int winner)
        {
            int loser = winner == 0 ? 1 : 0, loss = Math.Min(BombRules.LossMax, BombRules.LossPrize + BombRules.LossStep * _losses[loser]);
            _losses[winner] = 0;
            _losses[loser]++;
            for (int id = 0; id < _teams.Length; id++) Earn(id, _teams[id] == winner ? BombRules.WinPrize : loss);
            return winner == 0 ? new[] { BombRules.WinPrize, loss } : new[] { loss, BombRules.WinPrize };
        }

        /// <summary>Rodada empatada: os dois times recebem como derrota simples e as sequências não mudam.</summary>
        public int[] Draw()
        {
            for (int id = 0; id < _teams.Length; id++) Earn(id, BombRules.LossPrize);
            return new[] { BombRules.LossPrize, BombRules.LossPrize };
        }

        public bool Spend(int id, int price)
        {
            if (!Has(id) || price < 0 || price > _cash[id]) return false;
            _cash[id] -= price;
            return true;
        }
    }
}
