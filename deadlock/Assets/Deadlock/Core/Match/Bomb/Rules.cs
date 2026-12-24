namespace Deadlock.Core
{
    /// <summary>Valores do modo com bomba, a ajustar jogando. Tempos em segundos, distâncias em metros.</summary>
    public static class BombRules
    {
        // PerTeam, LiveTime, WinRounds, HalfRounds e StartMoney são o padrão; o que vale vem de RoundConfig.
        public const int PerTeam = 5;

        public const float BuyTime = 15;
        public const float LiveTime = 105;
        public const float FuseTime = 40;
        public const float EndTime = 5;
        public const float PlantTime = 3;
        /// <summary>Desarmar na mão e com o kit, que só a defesa compra.</summary>
        public const float DefuseTime = 15;
        public const float KitTime = 7;
        public const string Kit = "kit";
        public const int KitPrice = 400;

        /// <summary>Vitórias que fecham a partida.</summary>
        public const int WinRounds = 7;
        /// <summary>Rodadas antes da troca de lado; depois de duas metades empatadas vem a decisiva.</summary>
        public const int HalfRounds = 6;

        /// <summary>Até onde se alcança a bomba no chão e a bomba plantada.</summary>
        public const float PickupRange = 1.2f;
        public const float DefuseRange = 1.6f;

        public const int StartMoney = 800;
        public const int MaxMoney = 9000;
        public const int KillPrize = 300;
        public const int AllyFine = 300;
        public const int WinPrize = 3000;
        /// <summary>Primeira derrota, acréscimo por derrota seguida e teto.</summary>
        public const int LossPrize = 1400;
        public const int LossStep = 500;
        public const int LossMax = 2900;
        public const int PlantPrize = 300;
        public const int DefusePrize = 300;
    }
}
