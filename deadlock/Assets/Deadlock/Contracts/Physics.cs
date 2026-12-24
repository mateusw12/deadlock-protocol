namespace Deadlock.Core
{
    /// <summary>Grupos de colisão (src/core/physics.ts). Na implementação do Unity viram camadas.</summary>
    public static class G
    {
        public const int World = 1, Clip = 2, Player = 4, Enemy = 8, Shell = 32, Ally = 64, Glass = 128, Door = 256, Loose = 512, Rival = 1024;
        // Máscaras de consulta: só o conjunto de grupos vistos (sem os 16 bits de "membro" do Rapier).
        public const int Solid = World | Clip | Door | Glass;
        public const int Sight = World | Door;
        public const int PlayerShot = World | Door | Glass | Loose | Enemy | Rival;
        public const int EnemyShot = World | Door | Glass | Loose | Player | Ally;
        public const int Nav = World | Clip;
        public const int GrenadeRest = World | Clip | Door | Shell;
    }

    public enum HitKind { World, Enemy, Player }

    public struct ColliderTag
    {
        public HitKind Kind; public SurfaceKind Surface;
        /// <summary>-1 quando não é personagem... cuidado: -1 também é o jogador; confira Kind antes.</summary>
        public int EnemyId; public bool Head;
        /// <summary>Índice do vidro ou do objeto solto; -1 é nenhum.</summary>
        public int Pane, Prop;
        /// <summary>Face lisa e fixa: aceita marca sem ela boiar.</summary>
        public bool Flat;
        public static readonly ColliderTag Default = new ColliderTag { Kind = HitKind.World, Surface = SurfaceKind.Concrete, EnemyId = -1, Pane = -1, Prop = -1 };
    }

    public struct RayHit
    {
        public float Dist; public Vec3 Normal; public ColliderTag Tag;
        /// <summary>Só em tiro: fração do dano que ficou no que a bala atravessou.</summary>
        public float Lost;
    }

    /// <summary>Corpo criado por IPhysicsWorld; 0 é nenhum.</summary>
    public readonly struct BodyId { public readonly int Value; public BodyId(int v) { Value = v; } public bool Valid => Value != 0; }

    public struct BodyPose { public Vec3 Pos; public float Qx, Qy, Qz, Qw; public Vec3 Vel, AngVel; public bool Sleeping; }

    /// <summary>
    /// Mundo físico da simulação. A implementação padrão (ManagedPhysics) é C# puro e determinística: roda em testes, no jogo e em servidor.
    /// O Core só fala com esta interface.
    /// </summary>
    public interface IPhysicsWorld
    {
        /// <param name="solid">false ignora o volume em que o raio começa.</param>
        /// <param name="skip">Corpo que o raio atravessa.</param>
        bool Raycast(Vec3 origin, Vec3 dir, float max, int mask, out RayHit hit, bool solid = true, BodyId skip = default);
        /// <summary>Verdadeiro se o segmento está livre.</summary>
        bool Clear(Vec3 a, Vec3 b, int mask);
        /// <summary>Cápsula vertical: center é o meio, halfHeight é a metade do trecho reto (convenção do Rapier).</summary>
        bool CapsuleFree(Vec3 center, float halfHeight, float radius, int mask, BodyId skip = default);
        /// <summary>
        /// Move uma cápsula com deslize, degrau e apoio (equivale ao KinematicCharacterController do Rapier).
        /// Devolve o deslocamento permitido.
        /// </summary>
        Vec3 MoveCapsule(BodyId self, Vec3 center, float halfHeight, float radius, Vec3 delta, int mask, float stepHeight, float snapDown, out bool grounded);

        /// <summary>Tronco e cabeça de um personagem, cinemático.</summary>
        BodyId CreateCharacter(int id, HitKind kind, float height, float headY, float radius, int group);
        void SetCharacter(BodyId body, Vec3 feet, float height, float headY);
        /// <summary>Caixa cinemática (folha de porta, vidro). q é a rotação.</summary>
        BodyId CreateBox(Vec3 center, Vec3 size, float qx, float qy, float qz, float qw, int group, ColliderTag tag);
        void SetBox(BodyId body, Vec3 center, float qx, float qy, float qz, float qw);
        void SetEnabled(BodyId body, bool enabled);
        void Remove(BodyId body);

        /// <summary>Corpo do objeto solto de índice prop em LevelDef.Props; inválido se for fixo.</summary>
        BodyId Loose(int prop);
        BodyPose GetPose(BodyId body);
        void Impulse(BodyId body, Vec3 impulse, Vec3 at);
        void SetVelocity(BodyId body, Vec3 vel, Vec3 angVel);

        void Step(float dt);
    }
}
