namespace Deadlock.Core
{
    /// <summary>Sorteio das fases: o mapa precisa ser idêntico no jogo, nos testes e no pré-cálculo de luz. Por linha de execução, para dois mapas poderem ser montados ao mesmo tempo.</summary>
    public static class Noise
    {
        [System.ThreadStatic] private static long _seed;
        public static void Reseed(double n) => _seed = (long)n;
        public static double Rnd(double a = 0, double b = 1)
        {
            _seed = _seed * 16807 % 2147483647;
            return a + (_seed - 1) / 2147483646.0 * (b - a);
        }
    }
}
