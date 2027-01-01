using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Ficha de um objeto que se pega com as mãos. Objeto novo entra só com uma linha aqui.</summary>
    public sealed class CarryDef
    {
        /// <summary>Dano da batida e do arremesso em cheio.</summary>
        public float Blow, Throw;
        /// <summary>Velocidade do arremesso com força máxima, em m/s, e quanto quem leva fica mais lento.</summary>
        public float Speed, Pace;
        /// <summary>Segundos entre batidas.</summary>
        public float Interval;
        /// <summary>Parte do tiro de frente que fica no objeto.</summary>
        public float Cover;
        /// <summary>Até onde se ouve o tombo.</summary>
        public float Loud;
        /// <summary>Segundos que quem leva o objeto no corpo fica sem reagir.</summary>
        public float Stagger;
        /// <summary>Desfaz-se ao acertar com força.</summary>
        public bool Frail;
        /// <summary>Com ele não se corre.</summary>
        public bool Heavy => Pace < 0.8f;

        private static CarryDef Light(float blow, float thrown, float loud, bool frail = false, float cover = 0) => new CarryDef { Blow = blow, Throw = thrown, Speed = 15, Pace = 0.98f, Interval = 0.6f, Cover = cover, Loud = loud, Stagger = 0.25f, Frail = frail };
        private static CarryDef Medium(float blow, float thrown, float loud, bool frail = false, float cover = 0.35f) => new CarryDef { Blow = blow, Throw = thrown, Speed = 12, Pace = 0.88f, Interval = 0.85f, Cover = cover, Loud = loud, Stagger = 0.5f, Frail = frail };
        private static CarryDef Weighty(float blow, float thrown, float loud, bool frail = false, float cover = 0.5f) => new CarryDef { Blow = blow, Throw = thrown, Speed = 9.5f, Pace = 0.72f, Interval = 1.1f, Cover = cover, Loud = loud, Stagger = 0.8f, Frail = frail };

        private static readonly Dictionary<string, CarryDef> All = new Dictionary<string, CarryDef>
        {
            ["cardboard_box_01"] = Light(5, 5, 8), ["trashbag"] = Light(5, 5, 8), ["medical_box"] = Light(10, 15, 14), ["wetfloorsign_01"] = Light(15, 15, 16), ["planter_pot_clay"] = Light(15, 25, 24, true), ["classic_laptop"] = Light(15, 20, 16, true),
            ["plastic_crate_02"] = Light(15, 20, 16, cover: 0.15f), ["bucket_wood"] = Light(20, 25, 18, cover: 0.15f), ["industrial_pastic_container"] = Medium(20, 25, 18, cover: 0.2f),
            ["cafe_chair"] = Medium(40, 45, 24, true), ["office_chair"] = Medium(40, 45, 24, true), ["office_chair_used"] = Medium(40, 45, 24, true), ["office_chair_broken"] = Medium(40, 45, 24, true), ["television_02"] = Medium(30, 45, 26, true), ["ladder_wood"] = Medium(35, 35, 24, cover: 0.2f), ["wooden_crate_01"] = Medium(45, 55, 26, true, 0.5f),
            ["old_tyre"] = Weighty(30, 35, 14), ["trash_can"] = Weighty(35, 40, 34), ["trash_can_rust"] = Weighty(35, 40, 34), ["potted_plant_02"] = Weighty(35, 50, 26, true), ["cafe_table"] = Weighty(40, 45, 26), ["ammo_crate"] = Weighty(45, 50, 30, cover: 0.7f),
            ["fire_extinguisher"] = Weighty(55, 50, 32, cover: 0), ["extinguisher_co2"] = Weighty(55, 55, 34, cover: 0), ["extinguisher_old"] = Medium(40, 45, 28, cover: 0),
            // Estoura com tiro, também nas mãos de quem leva.
            ["propane_tank"] = Weighty(45, 40, 30, cover: 0), ["small_lpg_tank"] = Weighty(45, 40, 30, cover: 0),
        };
        /// <summary>Nulo: não dá para pegar.</summary>
        public static CarryDef Get(string prop) => All.TryGetValue(prop, out var d) ? d : null;
        public static IEnumerable<string> Ids => All.Keys;
    }
}
