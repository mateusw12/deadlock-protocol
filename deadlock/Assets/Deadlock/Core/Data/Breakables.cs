using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Objeto solto que se desfaz a tiro, faca ou explosão.</summary>
    public sealed class Breakable
    {
        /// <summary>Dano que aguenta; um tiro de carabina tira cerca de 30.</summary>
        public float Health;
        /// <summary>De que são os cacos: Wood, Glass (vidro e louça) ou Dirt (papelão, plástico e pano).</summary>
        public SurfaceKind Of;
        public int Tint;
        /// <summary>Um golpe de faca vale mais que o dano dele: três ou quatro abrem um caixote e dois rasgam o papelão.</summary>
        public const float Blade = 30;
        /// <summary>Abaixo desta fração da resistência a peça aparece estragada. Vidro e louça vão de inteiro a caco.</summary>
        public const float Worn = 0.55f;
        public bool Cracks => Of != SurfaceKind.Glass;
        private Breakable(float health, SurfaceKind of, int tint) { Health = health; Of = of; Tint = tint; }

        private static readonly Dictionary<string, Breakable> All = new Dictionary<string, Breakable>
        {
            ["cardboard_box_01"] = new Breakable(45, SurfaceKind.Dirt, 0x9a7a52), ["trashbag"] = new Breakable(60, SurfaceKind.Dirt, 0x26282a),
            ["plastic_crate_02"] = new Breakable(70, SurfaceKind.Dirt, 0x4a5a66), ["industrial_pastic_container"] = new Breakable(90, SurfaceKind.Dirt, 0x4a5258), ["wetfloorsign_01"] = new Breakable(30, SurfaceKind.Dirt, 0xc8a020),
            ["planter_pot_clay"] = new Breakable(10, SurfaceKind.Glass, 0x9a5a3c), ["potted_plant_02"] = new Breakable(40, SurfaceKind.Glass, 0x8a6a52), ["potted_pachira"] = new Breakable(40, SurfaceKind.Glass, 0x8a6a52), ["potted_palm"] = new Breakable(40, SurfaceKind.Glass, 0x8a6a52), ["television_02"] = new Breakable(35, SurfaceKind.Glass, 0x1c1e20), ["classic_laptop"] = new Breakable(30, SurfaceKind.Glass, 0x2a2c2e),
            ["wooden_crate_01"] = new Breakable(100, SurfaceKind.Wood, 0x8a6a46), ["wooden_crate_02"] = new Breakable(120, SurfaceKind.Wood, 0x8a6a46), ["wooden_military_crate"] = new Breakable(170, SurfaceKind.Wood, 0x5a5c3e),
            ["cafe_chair"] = new Breakable(80, SurfaceKind.Wood, 0x6a4a32), ["cafe_table"] = new Breakable(120, SurfaceKind.Wood, 0x6a4a32),
            ["office_chair"] = new Breakable(80, SurfaceKind.Dirt, 0x26282a), ["office_chair_used"] = new Breakable(80, SurfaceKind.Dirt, 0x2c2b28), ["office_chair_broken"] = new Breakable(80, SurfaceKind.Dirt, 0x2c2b28),
            ["bucket_wood"] = new Breakable(60, SurfaceKind.Wood, 0x7a5a3c), ["ladder_wood"] = new Breakable(80, SurfaceKind.Wood, 0x7a5a3c), ["bench_wood"] = new Breakable(130, SurfaceKind.Wood, 0x7a5a3c), ["barrel_wood_small"] = new Breakable(160, SurfaceKind.Wood, 0x6e4e32),
        };
        /// <summary>Nulo: não quebra.</summary>
        public static Breakable Get(string prop) => All.TryGetValue(prop, out var b) ? b : null;
    }
}
