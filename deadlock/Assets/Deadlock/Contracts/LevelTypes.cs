using System.Collections.Generic;

namespace Deadlock.Core
{
    // Espelha src/levels/types.ts. Cores em 0xRRGGBB (sRGB).
    /// <summary>`Heap`: monte de neve encostado em Z negativo, que desce até o chão em Z positivo. `Bag`: saco de areia. Os dois são só desenho.</summary>
    public enum SolidShape { Box, Cyl, Heap, Bag }
    /// <summary>World bloqueia tudo; Clip só movimento; None é decorativo.</summary>
    public enum SolidCollider { World, Clip, None }

    public sealed class Solid
    {
        public SolidShape Shape; public Vec3 P;
        /// <summary>Tamanho total. Em cilindros: (diâmetro, altura, diâmetro).</summary>
        public Vec3 S;
        /// <summary>Radianos. Ordem YXZ: rx (rampa) e rz (rolamento) antes de ry.</summary>
        public float Ry, Rx, Rz;
        /// <summary>Id de material, como em src/data/materials.ts ("concreteFloor").</summary>
        public string Mat; public int Tint = 0xffffff;
        public SolidCollider Collider = SolidCollider.World;
        public bool Visible = true, Unlit, CastShadow = true;
        /// <summary>Posição em LevelDef.Models do modelo que aparece no lugar desta peça; -1 é nenhum. Ela continua colidindo.</summary>
        public int Model = -1;
        public Solid Clone() => (Solid)MemberwiseClone();
    }

    public sealed class PropInstance { public string Id; public Vec3 P; public float Ry, Scale = 1f; }

    public sealed class LevelLight
    {
        public bool Spot; public Vec3 P, Dir; public int Color;
        /// <summary>Candela.</summary>
        public float Intensity, Range;
        /// <summary>Meio-ângulo do spot, em graus.</summary>
        public float Angle; public bool Realtime, Flicker;
    }
    public sealed class LightShaft { public Vec3 P, Dir; public float Length, W0, W1; public int Color; public float Opacity; }

    public sealed class EnemySpawn { public EnemyKind Kind; public Vec3 P; public float Yaw; public List<Vec3> Patrol = new List<Vec3>(); public EnemySpawn Clone() => (EnemySpawn)MemberwiseClone(); }

    public sealed class PickupDef { public PickupKind Kind; public Vec3 P; }
    public sealed class DoorDef { public DoorKind Kind; public DoorStyle Style; public Vec3 P; public float Ry, W, H; public int Group, Hand = 1; public bool Open; }
    /// <summary>S é (largura, altura, espessura).</summary>
    public sealed class PaneDef { public Vec3 P, S; public float Ry; }
    public sealed class VehicleDef { public int Prop; public int Tow = -1; }
    public sealed class BeltDef { public float X, Z0, Z1, Y; public int Dir = 1; public Vec3 Panel; }
    public sealed class FixtureDefs { public List<DoorDef> Doors = new List<DoorDef>(); public List<PaneDef> Panes = new List<PaneDef>(); public List<VehicleDef> Vehicles = new List<VehicleDef>(); public List<BeltDef> Belts = new List<BeltDef>(); }

    public sealed class LevelEnv
    {
        public string Hdri, Sky; public float SkyRotation, SkyIntensity, EnvIntensity;
        public bool HasSun; public Vec3 SunDir; public int SunColor; public float SunIntensity;
        public int FogColor; public float FogNear, FogFar; public int Background; public float Exposure, Fill;
        /// <summary>Ganho da luz do céu, a que enche a sombra: rua larga e poeira no ar pedem mais que 1.</summary>
        public float Shade = 1;
        /// <summary>Quanto da luz do céu sobra no ponto mais fechado, para o interior sem energia não ficar preto.</summary>
        public float Indoor = 0.2f;
        /// <summary>dust, rain, ash, none.</summary>
        public string Particles = "none"; public float Reverb; public string Ambience;
    }

    /// <summary>Ajustes de dificuldade; Doctrine só nas mais altas, em partida com bots.</summary>
    public sealed class Difficulty { public float Reaction = 1, Accuracy = 1, Health = 1; public Doctrine Doctrine; }

    /// <summary>
    /// Setor da Conquista: captura num círculo de centro P e raio Radius; Spawns são os pés de quem renasce nele.
    /// Em LevelDef.Sectors as bases dos times entram na mesma lista, com Id "base-attack" (a primeira) e "base-defense" (a última):
    /// não se capturam. Entre elas vêm os setores, na ordem de quem sai da base do ataque.
    /// </summary>
    public sealed class SectorDef { public string Id, Name; public Vec3 P; public float Radius; public List<Vec3> Spawns = new List<Vec3>(); }

    public sealed class LevelDef
    {
        /// <summary>Vazio nas fases sem Conquista.</summary>
        public List<SectorDef> Sectors = new List<SectorDef>();
        public int Index; public string Id, Name, Place, Briefing; public Vec3 BoundsMin, BoundsMax; public LevelEnv Env = new LevelEnv();
        public List<Solid> Solids = new List<Solid>(); public List<PropInstance> Props = new List<PropInstance>();
        /// <summary>Modelos só de aparência, no lugar de peças de Solids.</summary>
        public List<PropInstance> Models = new List<PropInstance>();
        public List<LevelLight> Lights = new List<LevelLight>(); public List<LightShaft> Shafts = new List<LightShaft>();
        public List<PickupDef> Pickups = new List<PickupDef>(); public FixtureDefs Fixtures = new FixtureDefs();
        public Vec3 StartP; public float StartYaw; public Difficulty Difficulty = new Difficulty();
        /// <summary>Cópia rasa, para trocar listas sem mexer no original (freeLevel, bombLevel).</summary>
        public LevelDef Clone() => (LevelDef)MemberwiseClone();
    }

    /// <summary>Combate com cobertura, granadas e fogo de supressão (src/enemies/doctrine.ts); nula nas dificuldades baixas.</summary>
    public sealed class Doctrine
    {
        /// <summary>Tática de equipe: rádio, duplas, volta combinada e ataque em alas. Falso: cada um luta por conta própria, no seu jeito.</summary>
        public bool Team;
        public float Radio, Suppress, Flank, Caution; public int NadeFrag, NadeSmoke, NadeFlash; public bool Regroup, Siege; public float PushMin, PushMax;
        public Doctrine Clone() => (Doctrine)MemberwiseClone();
    }

    /// <summary>Dados de um objeto de cenário (src/data/props.ts).</summary>
    public sealed class PropInfo { public string Id; public Vec3 Size; public SolidCollider Collider; public float Shrink = 1; public bool CastShadow = true; /// <summary>kg; 0 é fixo.</summary>
        public float Mass; }
}
