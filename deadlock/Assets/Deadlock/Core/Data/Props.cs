using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Pneu no espaço do modelo: x, z, raio e largura.</summary>
    public readonly struct Wheel { public readonly float X, Z, R, W; public Wheel(float x, float z, float r, float w) { X = x; Z = z; R = r; W = w; } }

    public static class Props
    {
        private static PropInfo I(string id, float x, float y, float z, SolidCollider c = SolidCollider.World, float shrink = 0.96f, bool shadow = true, float mass = 0) =>
            new PropInfo { Id = id, Size = new Vec3(x, y, z), Collider = c, Shrink = shrink, CastShadow = shadow, Mass = mass };

        public static readonly IReadOnlyList<PropInfo> All = new[]
        {
            I("aircon", 0.8f, 0.928f, 0.374f, SolidCollider.None),
            I("aircon_rusted", 0.8f, 0.928f, 0.374f, SolidCollider.None),
            I("ammo_crate", 0.815f, 0.301f, 0.538f, mass: 13),
            I("barrel_01", 0.563f, 0.88f, 0.563f, mass: 26),
            I("barrel_03", 0.634f, 0.93f, 0.639f, mass: 24),
            I("bench", 1.912f, 0.867f, 0.67f),
            I("boulder_b", 2.522f, 1.9f, 2.496f),
            I("boulder_c", 1.364f, 0.538f, 0.748f),
            I("bush_a", 1.312f, 1.689f, 1.641f, SolidCollider.None),
            I("bush_c", 1.767f, 1.315f, 2.285f, SolidCollider.None),
            I("bush_snow", 1.312f, 1.689f, 1.641f, SolidCollider.None),
            I("cafe_chair", 0.574f, 0.859f, 0.661f, SolidCollider.Clip, mass: 5),
            I("cafe_table", 0.692f, 0.726f, 0.692f, SolidCollider.Clip, mass: 12),
            I("cardboard_box_01", 0.387f, 0.342f, 0.516f, mass: 3),
            I("cement_bag", 0.462f, 0.18f, 0.7f),
            I("chainlink", 1.914f, 2.37f, 0.049f, SolidCollider.Clip),
            I("classic_laptop", 0.652f, 0.543f, 0.486f, SolidCollider.None, mass: 2),
            I("concrete_road_barrier_02", 1.565f, 1.112f, 0.442f),
            I("covered_car", 1.789f, 1.411f, 4.38f, shrink: 0.92f),
            I("drawer_cabinet", 1.141f, 1.881f, 0.488f),
            I("fern", 0.99f, 0.428f, 0.894f, SolidCollider.None),
            I("fire_extinguisher", 0.28f, 0.659f, 0.367f, SolidCollider.Clip, mass: 9),
            I("extinguisher_co2", 0.24f, 0.86f, 0.34f, SolidCollider.Clip, mass: 12),
            I("extinguisher_old", 0.17f, 0.42f, 0.2f, SolidCollider.Clip, mass: 4),
            I("flowers_gazania", 0.943f, 0.29f, 0.766f, SolidCollider.None),
            I("flowers_violet", 0.755f, 0.456f, 0.522f, SolidCollider.None),
            I("flowers_yellow", 0.86f, 0.3f, 0.68f, SolidCollider.None),
            I("fluorescent", 0.912f, 0.035f, 0.04f, SolidCollider.None, shadow: false),
            I("grass_tuft", 0.589f, 0.511f, 0.515f, SolidCollider.None),
            I("hand_truck", 0.593f, 1.403f, 0.693f, SolidCollider.Clip, mass: 12),
            I("hanging_industrial_lamp", 0.55f, 1.355f, 0.55f, SolidCollider.None),
            I("hydrant", 0.275f, 0.799f, 0.318f, shrink: 0.8f),
            I("industrial_microscope", 0.215f, 0.462f, 0.498f, SolidCollider.None),
            I("industrial_pastic_container", 0.457f, 0.419f, 0.631f, mass: 5),
            I("industrial_storage_cart", 1.603f, 1.377f, 1.103f),
            I("large_iron_gate", 2.95f, 2.929f, 0.097f, SolidCollider.Clip),
            I("lifebuoy", 0.783f, 0.841f, 0.155f, SolidCollider.None),
            I("manhole", 0.691f, 0.068f, 0.691f, SolidCollider.None, shadow: false),
            I("medical_box", 0.525f, 0.098f, 0.35f, SolidCollider.None, mass: 2),
            I("metal_office_desk", 2, 0.788f, 0.947f),
            I("metal_tool_chest", 0.685f, 0.652f, 0.407f),
            I("modular_fire_escape", 6.661f, 9.757f, 1.421f, SolidCollider.None),
            I("old_tyre", 0.6f, 0.6f, 0.165f, mass: 9),
            I("overhead_crane", 12.492f, 5.133f, 4, SolidCollider.None),
            I("planter_box_02", 1.252f, 0.453f, 0.467f),
            I("planter_pot_clay", 0.266f, 0.222f, 0.263f, mass: 3),
            I("plastic_crate_02", 0.506f, 0.254f, 0.406f, mass: 3),
            I("portable_generator", 0.818f, 0.577f, 0.564f),
            I("potted_plant_02", 0.701f, 0.841f, 0.657f, mass: 12),
            // Copa larga num vaso de 46 cm: só o vaso barra a passagem. Quebram e tombam, mas altos demais para levar nas mãos.
            I("potted_pachira", 1.012f, 1.627f, 0.934f, shrink: 0.48f, mass: 16),
            I("potted_palm", 1.906f, 1.688f, 1.795f, shrink: 0.25f, mass: 18),
            I("power_box_01", 0.461f, 0.503f, 0.399f, SolidCollider.None),
            I("propane_tank", 0.337f, 0.554f, 0.337f, mass: 14),
            I("rock_a", 2.238f, 1.473f, 3.369f),
            I("rock_b", 2.128f, 1.768f, 1.965f),
            I("rock_c", 1.817f, 1.205f, 2.999f),
            I("security_camera_01", 0.17f, 0.286f, 0.554f, SolidCollider.None),
            I("security_light", 0.323f, 0.531f, 0.417f, SolidCollider.None),
            I("shrub_low", 0.459f, 0.604f, 0.479f, SolidCollider.None),
            I("shrub_snow", 0.459f, 0.604f, 0.479f, SolidCollider.None),
            I("shutter_door", 1.08f, 2.4f, 0.3f, SolidCollider.None),
            I("shutter_door_graffiti", 1.08f, 2.4f, 0.3f, SolidCollider.None),
            I("shutter_window", 2.1f, 1.851f, 0.3f, SolidCollider.None),
            I("shutter_window_graffiti", 2.1f, 1.851f, 0.3f, SolidCollider.None),
            I("small_lpg_tank", 0.41f, 0.642f, 0.409f, mass: 16),
            I("steel_frame_shelves_01", 1.097f, 2.141f, 0.502f),
            I("steel_frame_shelves_03", 2.351f, 2.312f, 0.721f),
            I("street_lamp_01", 0.704f, 3.871f, 0.386f, shrink: 0.35f),
            I("television_02", 0.4f, 0.411f, 0.35f, SolidCollider.None, mass: 8),
            I("trailer", 2.542f, 3.89f, 11.12f, SolidCollider.None),
            I("trailer_short", 2.542f, 3.89f, 8.52f, SolidCollider.None),
            I("trash_can", 0.778f, 0.906f, 0.556f, mass: 9),
            I("trash_can_rust", 0.773f, 0.906f, 0.549f, mass: 9),
            I("trashbag", 0.528f, 0.575f, 0.463f, mass: 4),
            I("tree_a", 3.306f, 4.862f, 4.702f, SolidCollider.None),
            I("tree_b", 4.115f, 3.994f, 4.298f, SolidCollider.None),
            I("tree_c", 4.422f, 5.664f, 4.53f, SolidCollider.None),
            I("pine_snow", 3.6f, 7f, 3.6f, SolidCollider.None),
            I("pine_thicket", 7.4f, 4.6f, 2.6f, SolidCollider.None),
            I("truck_cab", 3.1f, 3.692f, 6.226f, SolidCollider.None),
            I("utility_box_01", 0.52f, 1.12f, 0.432f),
            I("utility_box_02", 0.92f, 1.12f, 0.432f),
            I("wetfloorsign_01", 0.3f, 0.63f, 0.359f, SolidCollider.None, mass: 2),
            I("wooden_crate_01", 0.825f, 0.35f, 0.409f, mass: 8),
            I("wooden_crate_02", 0.529f, 0.464f, 1.166f, mass: 16),
            I("wooden_military_crate", 1.242f, 0.465f, 0.52f, mass: 22),
            I("worn_metal_rack", 0.915f, 1.9f, 0.6f),
            // Plantas tropicais (tools/unity/art/tropical.py).
            I("anthurium", 1f, 0.523f, 1.221f, SolidCollider.None),
            I("calathea", 0.661f, 0.449f, 0.625f, SolidCollider.None),
            I("pachira", 1.063f, 1.927f, 0.993f, SolidCollider.None),
            I("banana", 3.337f, 3.508f, 3.528f, SolidCollider.None),
            I("palm", 4.941f, 6.973f, 5.049f, SolidCollider.None),
            I("palm_low", 2.538f, 1.755f, 2.422f, SolidCollider.None),
            I("bamboo", 3.949f, 4.579f, 4.538f, SolidCollider.None),
            I("ivy_wall", 1.916f, 2.427f, 0.208f, SolidCollider.None),
            I("ivy_hang", 0.768f, 0.785f, 0.8f, SolidCollider.None),
            // Escritório, espera e copa (tools/unity/art/furniture.py). Só desenho: a colisão é a dos Solid da fase.
            I("vending", 1.0f, 1.91f, 0.78f, SolidCollider.None),
            I("vending_used", 1.0f, 1.91f, 0.78f, SolidCollider.None),
            I("vending_broken", 1.0f, 1.91f, 0.78f, SolidCollider.None),
            I("vending_clean_broken", 1.0f, 1.91f, 0.78f, SolidCollider.None),
            I("waiting_seats", 2.19f, 0.876f, 0.53f, SolidCollider.None),
            I("waiting_seats_used", 2.19f, 0.876f, 0.53f, SolidCollider.None),
            I("waiting_seats_broken", 2.19f, 0.876f, 0.53f, SolidCollider.None),
            I("waiting_seats_clean_broken", 2.19f, 0.876f, 0.53f, SolidCollider.None),
            I("fridge", 0.72f, 1.85f, 0.69f, SolidCollider.None),
            I("fridge_used", 0.72f, 1.85f, 0.69f, SolidCollider.None),
            I("fridge_broken", 0.72f, 1.85f, 0.69f, SolidCollider.None),
            I("fridge_steel", 0.9f, 1.94f, 0.52f, SolidCollider.None),
            I("fridge_steel_broken", 0.9f, 1.94f, 0.52f, SolidCollider.None),
            I("cooler", 0.34f, 1.42f, 0.34f, SolidCollider.None),
            I("pc_set", 0.66f, 0.824f, 0.45f, SolidCollider.None),
            I("pc_set_used", 0.66f, 0.824f, 0.45f, SolidCollider.None),
            I("pc_set_broken", 0.66f, 0.824f, 0.45f, SolidCollider.None),
            I("pc_set_clean_broken", 0.66f, 0.824f, 0.45f, SolidCollider.None),
            I("pc_monitor", 0.56f, 0.476f, 0.19f, SolidCollider.None),
            I("pc_monitor_used", 0.56f, 0.476f, 0.19f, SolidCollider.None),
            I("pc_monitor_broken", 0.56f, 0.476f, 0.19f, SolidCollider.None),
            I("pc_monitor_clean_broken", 0.56f, 0.476f, 0.19f, SolidCollider.None),
            I("pc_monitor_b", 0.56f, 0.476f, 0.19f, SolidCollider.None),
            I("pc_monitor_b_used", 0.56f, 0.476f, 0.19f, SolidCollider.None),
            // A cadeira de escritório bate, pesa e quebra como a de café: mesma caixa.
            I("office_chair", 0.574f, 0.859f, 0.661f, SolidCollider.Clip, mass: 5),
            I("office_chair_used", 0.574f, 0.859f, 0.661f, SolidCollider.Clip, mass: 5),
            I("office_chair_broken", 0.574f, 0.859f, 0.661f, SolidCollider.Clip, mass: 5),
            // Vila na montanha.
            I("boulder_a", 1.272f, 1.004f, 1.83f),
            I("boulder_d", 2.532f, 0.883f, 1.234f),
            I("rock_d", 1.206f, 0.529f, 0.984f, SolidCollider.None),
            I("rock_e", 1.58f, 0.736f, 1.443f, SolidCollider.None),
            I("cliff_a", 8.279f, 4.961f, 4.39f, SolidCollider.None),
            I("cliff_b", 4.954f, 3.564f, 3.827f, SolidCollider.None),
            I("cliff_c", 10.209f, 10.522f, 5.247f, SolidCollider.None),
            I("tree_stump", 1.426f, 0.573f, 1.59f),
            I("fallen_trunk", 4.014f, 0.567f, 1.088f),
            I("barrel_wood", 0.743f, 0.917f, 0.743f, mass: 30),
            I("barrel_wood_small", 0.743f, 0.92f, 0.743f, mass: 18),
            I("bench_wood", 1.165f, 0.889f, 0.497f, SolidCollider.Clip, mass: 14),
            I("bucket_wood", 0.367f, 0.55f, 0.342f, SolidCollider.Clip, mass: 4),
            I("ladder_wood", 0.959f, 1.335f, 0.5f, SolidCollider.Clip, mass: 8),
            I("table_round", 1.399f, 1.005f, 1.399f),
            I("barrel_stove", 0.593f, 0.856f, 0.593f),
        };

        private static readonly Dictionary<string, PropInfo> ById = Index();
        private static Dictionary<string, PropInfo> Index() { var d = new Dictionary<string, PropInfo>(); foreach (var p in All) d[p.Id] = p; return d; }
        public static PropInfo Get(string id) => ById.TryGetValue(id, out var p) ? p : throw new KeyNotFoundException("Objeto de cenário desconhecido: " + id);
        public static bool Has(string id) => id != null && ById.ContainsKey(id);

        /// <summary>O que estoura quando leva tiro.</summary>
        public static readonly HashSet<string> Explosive = new HashSet<string> { "barrel_01", "propane_tank", "small_lpg_tank" };

        /// <summary>Pneus por veículo.</summary>
        public static readonly IReadOnlyDictionary<string, Wheel[]> Wheels = new Dictionary<string, Wheel[]>
        {
            ["truck_cab"] = new[] { new Wheel(-1.02f, -2.12f, 0.5f, 0.34f), new Wheel(1.02f, -2.12f, 0.5f, 0.34f), new Wheel(-0.9f, 1.18f, 0.5f, 0.64f), new Wheel(0.9f, 1.18f, 0.5f, 0.64f), new Wheel(-0.9f, 2.36f, 0.5f, 0.64f), new Wheel(0.9f, 2.36f, 0.5f, 0.64f) },
            ["trailer"] = new[] { new Wheel(-0.92f, 3.2f, 0.5f, 0.66f), new Wheel(0.92f, 3.2f, 0.5f, 0.66f), new Wheel(-0.92f, 4.4f, 0.5f, 0.66f), new Wheel(0.92f, 4.4f, 0.5f, 0.66f) },
            ["trailer_short"] = new[] { new Wheel(-0.92f, 1.9f, 0.5f, 0.66f), new Wheel(0.92f, 1.9f, 0.5f, 0.66f), new Wheel(-0.92f, 3.1f, 0.5f, 0.66f), new Wheel(0.92f, 3.1f, 0.5f, 0.66f) },
            ["covered_car"] = new[] { new Wheel(-0.74f, -1.34f, 0.33f, 0.26f), new Wheel(0.74f, -1.34f, 0.33f, 0.26f), new Wheel(-0.74f, 1.32f, 0.33f, 0.26f), new Wheel(0.74f, 1.32f, 0.33f, 0.26f) },
        };
    }
}
