using System.Collections.Generic;

namespace Deadlock.Core
{
    // Espelha src/levels/types.ts. Cores em 0xRRGGBB (sRGB).
    public enum SolidShape { Box, Cyl }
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

    public sealed class EnemySpawn { public EnemyKind Kind; public Vec3 P; public float Yaw; public List<Vec3> Patrol = new List<Vec3>(); public string Group = "start"; public bool Alerted; public EnemySpawn Clone() => (EnemySpawn)MemberwiseClone(); }

    public enum ObjectiveType { Eliminate, Activate, Defend, Reach }
    public struct Zone { public Vec3 P; public float R; }
    public struct WaveDef { public float At; public string Group; }
    public sealed class ObjectiveDef
    {
        public ObjectiveType Type; public string Label; public int Reward;
        public List<string> Groups = new List<string>(), Terminals = new List<string>(), Spawn = new List<string>();
        public float Seconds; public Zone Zone; public List<WaveDef> Waves = new List<WaveDef>();
    }
    public sealed class TerminalDef { public string Id, Label; public Vec3 P; public float Yaw, HoldSeconds; }
    public sealed class PickupDef { public PickupKind Kind; public Vec3 P; }
    public sealed class GateDef { public Vec3 P, S; public string Mat; public int Tint; public int OpensOn; }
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
        /// <summary>dust, rain, ash, none.</summary>
        public string Particles = "none"; public float Reverb; public string Ambience;
    }

    /// <summary>Ajustes de dificuldade; Doctrine só nas mais altas, em partida com bots.</summary>
    public sealed class Difficulty { public float Reaction = 1, Accuracy = 1, Health = 1; public Doctrine Doctrine; }

    public sealed class LevelDef
    {
        public int Index; public string Id, Name, Place, Briefing; public Vec3 BoundsMin, BoundsMax; public LevelEnv Env = new LevelEnv();
        public List<Solid> Solids = new List<Solid>(); public List<PropInstance> Props = new List<PropInstance>();
        public List<LevelLight> Lights = new List<LevelLight>(); public List<LightShaft> Shafts = new List<LightShaft>();
        public List<EnemySpawn> Spawns = new List<EnemySpawn>(); public List<ObjectiveDef> Objectives = new List<ObjectiveDef>();
        public List<TerminalDef> Terminals = new List<TerminalDef>(); public List<PickupDef> Pickups = new List<PickupDef>();
        public List<GateDef> Gates = new List<GateDef>(); public FixtureDefs Fixtures = new FixtureDefs();
        public Vec3 StartP; public float StartYaw; public Zone Exit; public int Reward; public Difficulty Difficulty = new Difficulty();
        /// <summary>Cópia rasa, para trocar listas sem mexer no original (freeLevel, bombLevel).</summary>
        public LevelDef Clone() => (LevelDef)MemberwiseClone();
    }

    /// <summary>Estratégia de combate em equipe (src/enemies/doctrine.ts). Nula: cada um luta por conta própria.</summary>
    public sealed class Doctrine
    {
        public float Radio, Suppress, Flank, Caution; public int NadeFrag, NadeSmoke, NadeFlash; public bool Regroup, Siege; public float PushMin, PushMax;
    }

    /// <summary>Dados de um objeto de cenário (src/data/props.ts).</summary>
    public sealed class PropInfo { public string Id; public Vec3 Size; public SolidCollider Collider; public float Shrink = 1; public bool CastShadow = true; /// <summary>kg; 0 é fixo.</summary>
        public float Mass; }
}
