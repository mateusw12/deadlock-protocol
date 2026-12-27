using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class MaterialDef
    {
        public string Id;
        /// <summary>Slug da textura (sem sufixo); nulo é cor lisa.</summary>
        public string Tex;
        /// <summary>Usa a variante cinza, feita para ser tingida.</summary>
        public bool Gray;
        /// <summary>Metros por repetição.</summary>
        public float Tile;
        public int Tint;
        public float? Rough, Metal, Normal;
        /// <summary>Intensidade emissiva (a cor é a do Tint).</summary>
        public float? Emissive;
        public float? Transparent;
        /// <summary>Envelhecimento: manchas largas, sujeira junto ao piso e escorridos, quinas gastas (0–1). Nulo é o padrão de WearOf.</summary>
        public float[] Wear;
    }

    public static class MaterialsRules
    {
        /// <summary>Desgaste padrão: metal pintado descasca nas quinas; o resto só acumula sujeira.</summary>
        public static float[] WearOf(MaterialDef d)
        {
            if (d.Wear != null) return d.Wear;
            if ((d.Transparent ?? 0) != 0) return new float[] { 0, 0, 0 };
            if (d.Tex == null) return new[] { 0.35f, 0.45f, 0.5f };
            return (d.Metal ?? 0) != 0 ? new[] { 0.6f, 0.7f, 0.9f } : new[] { 0.6f, 0.7f, 0f };
        }
    }

    public static class Materials
    {
        public static readonly IReadOnlyList<MaterialDef> All = new[]
        {
            new MaterialDef { Id = "concreteFloor", Tex = "hangar_concrete_floor", Tile = 4, Tint = 0xffffff, Rough = 0.9f },
            new MaterialDef { Id = "concreteWorn", Tex = "concrete_floor_worn_001", Tile = 3, Tint = 0xffffff },
            new MaterialDef { Id = "antislip", Tex = "anti_slip_concrete", Tile = 2, Tint = 0xd8d4cc },
            new MaterialDef { Id = "asphalt", Tex = "asphalt_02", Tile = 4, Tint = 0xe0e0e0 },
            new MaterialDef { Id = "asphaltWet", Tex = "asphalt_02", Tile = 4, Tint = 0x8d9298, Rough = 0.8f },
            new MaterialDef { Id = "pavers", Tex = "concrete_pavers", Tile = 2.2f, Tint = 0xe6e2dc },
            new MaterialDef { Id = "gravel", Tex = "gravel_floor_02", Tile = 2, Tint = 0x8d8880 },
            new MaterialDef { Id = "grass", Tex = "sparse_grass", Tile = 3, Tint = 0xffffff },
            new MaterialDef { Id = "soil", Tex = "brown_mud_leaves_01", Tile = 2.4f, Tint = 0xd8cfc2 },
            new MaterialDef { Id = "stone", Tex = "sandstone_blocks_05", Tile = 2.6f, Tint = 0xf2ece0 },
            new MaterialDef { Id = "tilesWhite", Tex = "long_white_tiles", Tile = 1.8f, Tint = 0xf2f0ea },
            new MaterialDef { Id = "tilesOld", Tex = "long_white_tiles", Tile = 1.8f, Tint = 0xa9b3a4, Rough = 1.2f },
            new MaterialDef { Id = "tilesGreen", Tex = "long_white_tiles", Tile = 1.8f, Tint = 0x3f6f60 },
            new MaterialDef { Id = "tilesFloor", Tex = "interior_tiles", Gray = true, Tile = 2.4f, Tint = 0xb9b4a8, Rough = 0.7f },
            new MaterialDef { Id = "labFloor", Tex = "interior_tiles", Gray = true, Tile = 2.4f, Tint = 0xe3ebef, Rough = 0.45f, Wear = new float[] { 0.8f, 0, 0 } },
            new MaterialDef { Id = "rubber", Tex = "rubber_tiles", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "concrete", Tex = "concrete_wall_008", Tile = 3, Tint = 0xd9d9d6 },
            new MaterialDef { Id = "concreteDark", Tex = "concrete_wall_008", Tile = 3, Tint = 0xb9bdb9 },
            new MaterialDef { Id = "plaster", Tex = "worn_plaster_wall", Tile = 3, Tint = 0xf0ece4 },
            new MaterialDef { Id = "plasterClean", Tex = "white_plaster_02", Tile = 3, Tint = 0xffffff },
            new MaterialDef { Id = "labWall", Tex = "beige_wall_001", Gray = true, Tile = 2.5f, Tint = 0xe9eeee, Rough = 0.7f, Normal = 0.4f, Wear = new float[] { 0.4f, 0.7f, 0 } },
            new MaterialDef { Id = "labSteel", Tex = "blue_metal_plate", Gray = true, Tile = 2.5f, Tint = 0xa3b6be, Rough = 0.75f, Metal = 0.3f, Wear = new float[] { 0.3f, 0.6f, 0 } },
            new MaterialDef { Id = "plasterOchre", Tex = "white_plaster_02", Tile = 3, Tint = 0xcdb592 },
            new MaterialDef { Id = "plasterBlue", Tex = "white_plaster_02", Tile = 3, Tint = 0x9db4c0 },
            new MaterialDef { Id = "plasterRose", Tex = "white_plaster_02", Tile = 3, Tint = 0xc6a596 },
            new MaterialDef { Id = "brick", Tex = "red_brick_03", Tile = 2, Tint = 0xf4ece6 },
            new MaterialDef { Id = "brickPale", Tex = "brick_wall_09", Tile = 2.5f, Tint = 0xffffff },
            new MaterialDef { Id = "brickPainted", Tex = "painted_worn_brick", Gray = true, Tile = 2.5f, Tint = 0xc9c5b4 },
            new MaterialDef { Id = "corrugated", Tex = "corrugated_iron_02", Tile = 2.2f, Tint = 0xffffff, Metal = 0.45f },
            new MaterialDef { Id = "corrugatedTint", Tex = "corrugated_iron_02", Gray = true, Tile = 2.2f, Tint = 0xffffff, Metal = 0.45f },
            new MaterialDef { Id = "factory", Tex = "factory_wall", Tile = 4, Tint = 0xd6ded2 },
            new MaterialDef { Id = "cladding", Tex = "exterior_wall_cladding", Tile = 3, Tint = 0xffffff },
            new MaterialDef { Id = "container", Tex = "container_side", Gray = true, Tile = 2.4f, Tint = 0xffffff, Normal = 1.3f, Rough = 0.9f, Metal = 0.45f },
            new MaterialDef { Id = "sheet", Tex = "box_profile_metal_sheet", Gray = true, Tile = 2, Tint = 0xffffff, Metal = 0.45f },
            new MaterialDef { Id = "paintedSteel", Tex = "blue_metal_plate", Gray = true, Tile = 2, Tint = 0xffffff, Rough = 0.9f, Metal = 0.45f },
            new MaterialDef { Id = "rustSteel", Tex = "green_metal_rust", Gray = true, Tile = 2, Tint = 0xffffff, Metal = 0.45f },
            new MaterialDef { Id = "rust", Tex = "metal_plate_02", Tile = 2, Tint = 0xffffff, Metal = 0.45f },
            new MaterialDef { Id = "grate", Tex = "metal_grate_rusty", Gray = true, Tile = 1.2f, Tint = 0x8f9394, Metal = 0.45f },
            new MaterialDef { Id = "wood", Tex = "wood_planks_grey", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "crateWood", Tex = "plywood", Gray = true, Tile = 1.6f, Tint = 0xcbb08a },
            new MaterialDef { Id = "crateFrame", Tex = "plywood", Gray = true, Tile = 1, Tint = 0x9d835f },
            new MaterialDef { Id = "shutter", Tex = "worn_shutter", Tile = 2.2f, Tint = 0xffffff },
            new MaterialDef { Id = "flat", Tile = 1, Tint = 0xffffff, Rough = 0.75f, Metal = 0 },
            new MaterialDef { Id = "metalFlat", Tile = 1, Tint = 0xffffff, Rough = 0.45f, Metal = 0.7f },
            new MaterialDef { Id = "windowDark", Tile = 1, Tint = 0x1b242b, Rough = 0.12f, Metal = 0.3f, Wear = new float[] { 0.15f, 0, 0 } },
            new MaterialDef { Id = "water", Tile = 1, Tint = 0x16262b, Rough = 0.12f, Metal = 0.1f, Wear = new float[] { 0.15f, 0, 0 } },
            new MaterialDef { Id = "puddle", Tile = 1, Tint = 0x2a2f33, Rough = 0.06f, Metal = 0, Wear = new float[] { 0.15f, 0, 0 } },
            new MaterialDef { Id = "glass", Tile = 1, Tint = 0xa9c7cf, Rough = 0.08f, Metal = 0, Transparent = 0.18f },
            new MaterialDef { Id = "glowWhite", Tile = 1, Tint = 0xeaf4ff, Emissive = 6 },
            new MaterialDef { Id = "glowWarm", Tile = 1, Tint = 0xffca8a, Emissive = 6 },
            new MaterialDef { Id = "glowRed", Tile = 1, Tint = 0xff3420, Emissive = 5 },
            new MaterialDef { Id = "glowCyan", Tile = 1, Tint = 0x5fd8ff, Emissive = 3 },
            new MaterialDef { Id = "glowAmber", Tile = 1, Tint = 0xff9a2e, Emissive = 4 },
            // Vila na montanha.
            new MaterialDef { Id = "snow", Tex = "snow_02", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "snowRoad", Tex = "asphalt_snow", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "snowPacked", Tex = "snow_02", Tile = 1.3f, Tint = 0xc9d2e0 },
            new MaterialDef { Id = "snowDirty", Tex = "asphalt_snow", Tile = 1.6f, Tint = 0xb8a894 },
            new MaterialDef { Id = "ice", Tile = 1, Tint = 0xc4d4dc, Rough = 0.08f, Metal = 0.05f, Wear = new float[] { 0.15f, 0, 0 } },
            new MaterialDef { Id = "stoneRustic", Tex = "rustic_stone_wall", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "stoneStacked", Tex = "stacked_stone_wall", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "stoneBlocks", Tex = "medieval_blocks_02", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "stoneFloor", Tex = "monastery_stone_floor", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "cobble", Tex = "cobblestone_floor_08", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "cobbleLarge", Tex = "cobblestone_large_01", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "plasterWhitewash", Tex = "whitewashed_brick", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "woodFloor", Tex = "wood_floor_worn", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "woodDark", Tex = "dark_wooden_planks", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "woodSiding", Tex = "weathered_plank_siding", Tile = 2, Tint = 0xffffff },
            new MaterialDef { Id = "crate", Tex = "crate_set", Tile = 1, Tint = 0xffffff }, // desenho do caixote grande (MeshKit.Crate)
            new MaterialDef { Id = "canvas", Tex = "rough_linen", Gray = true, Tile = 1, Tint = 0xffffff },
        };

        private static readonly Dictionary<string, MaterialDef> ById = Index();
        private static Dictionary<string, MaterialDef> Index() { var d = new Dictionary<string, MaterialDef>(); foreach (var m in All) d[m.Id] = m; return d; }
        public static MaterialDef Get(string id) => ById[id];
        public static bool Has(string id) => id != null && ById.ContainsKey(id);
    }
}
