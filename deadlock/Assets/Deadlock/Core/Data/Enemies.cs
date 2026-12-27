using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Jeito de quem joga por conta própria: sem padrão, caça, chega por trás, segura um ângulo, anda com alguém.</summary>
    public enum Temper { Drifter, Hunter, Sneak, Guard, Buddy }

    public sealed class EnemyDef
    {
        public EnemyKind Kind; public string Name; public float Health, Armor, WalkSpeed, RunSpeed;
        /// <summary>Segundos entre ver o jogador e reagir.</summary>
        public float Reaction;
        public float SightRange;
        /// <summary>Meio-ângulo do cone de visão, em graus.</summary>
        public float SightHalfAngle;
        public float Hearing, Damage;
        /// <summary>Disparos por rajada e intervalos, em segundos.</summary>
        public int[] Burst; public float ShotInterval; public float[] BurstPause;
        /// <summary>Erro angular da mira, em graus, com o jogador parado.</summary>
        public float AimError;
        /// <summary>Distância em que prefere combater.</summary>
        public float[] Preferred;
        /// <summary>0–1: chance de avançar em vez de reposicionar.</summary>
        public float Aggression;
        /// <summary>Troca de posição lateral durante o combate.</summary>
        public bool Strafes; public bool HoldsPosition;
        public float HeadY, Height, Radius; public WeaponId Weapon;
        /// <summary>Modelo do corpo ("police_scout"); nulo é o da função.</summary>
        public string Body;
        /// <summary>Só na Partida Livre: circula pelo mapa atrás de combate, procura cobertura e se recupera.</summary>
        public bool Roams;
        /// <summary>Segundos parado em cada ponto da ronda; nulo é o padrão.</summary>
        public float[] Linger;
        public Temper Temper;
        /// <summary>Acessórios da arma, já contados nesta ficha; nulo é nenhum.</summary>
        public AttachmentId[] Kit;
        /// <summary>Até onde se ouve o tiro dele, em metros; 0 é a audição de cada um.</summary>
        public float Quiet;
        /// <summary>Tamanho do clarão; 1 é o da arma.</summary>
        public float Flash = 1;
        /// <summary>Cópia rasa: troque os vetores, não o conteúdo deles.</summary>
        public EnemyDef Clone() => (EnemyDef)MemberwiseClone();
    }

    public static class Enemies
    {
        public static readonly IReadOnlyList<EnemyDef> All = new[]
        {
            new EnemyDef
            {
                Kind = EnemyKind.Scout, Name = "Batedor", Health = 80, Armor = 0, WalkSpeed = 1.5f, RunSpeed = 4.6f, Reaction = 0.55f, SightRange = 38,
                SightHalfAngle = 62, Hearing = 26, Damage = 7, Burst = new[] { 3, 5 }, ShotInterval = 0.1f, BurstPause = new float[] { 0.7f, 1.4f }, AimError = 2.6f,
                Preferred = new float[] { 6, 16 }, Aggression = 0.7f, Strafes = true, HeadY = 1.62f, Height = 1.76f, Radius = 0.32f,
                Weapon = WeaponId.Smg,
            },
            new EnemyDef
            {
                Kind = EnemyKind.Heavy, Name = "Couraça", Health = 170, Armor = 90, WalkSpeed = 1.2f, RunSpeed = 2.7f, Reaction = 0.85f, SightRange = 32,
                SightHalfAngle = 52, Hearing = 22, Damage = 10, Burst = new[] { 6, 10 }, ShotInterval = 0.12f, BurstPause = new float[] { 1.1f, 1.9f },
                AimError = 3.2f, Preferred = new float[] { 3, 12 }, Aggression = 0.95f, HeadY = 1.74f, Height = 1.9f, Radius = 0.4f,
                Weapon = WeaponId.Carbine,
            },
            new EnemyDef
            {
                Kind = EnemyKind.Marksman, Name = "Vigia", Health = 75, Armor = 15, WalkSpeed = 1.3f, RunSpeed = 3.8f, Reaction = 1.1f, SightRange = 70,
                SightHalfAngle = 48, Hearing = 34, Damage = 30, Burst = new[] { 1, 1 }, ShotInterval = 0.2f, BurstPause = new float[] { 2, 3 }, AimError = 0.9f,
                Preferred = new float[] { 18, 45 }, Aggression = 0.1f, HoldsPosition = true, HeadY = 1.66f, Height = 1.8f, Radius = 0.32f,
                Weapon = WeaponId.Marksman,
            },
        };
        public static EnemyDef Get(EnemyKind kind) => All[(int)kind];
    }
}
