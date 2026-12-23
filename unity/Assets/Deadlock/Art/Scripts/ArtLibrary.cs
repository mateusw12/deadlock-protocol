using UnityEngine;

namespace Deadlock.Art
{
    /// <summary>
    /// Carrega arte por id, sob demanda, de Art/Resources/Art. Nada fica referenciado por cena, então só o que a fase usa ocupa memória de vídeo.
    /// Prefabs saem no sistema do glTFast (X espelhado em relação à versão web), em metros, com a origem no pé do objeto.
    /// </summary>
    public static class ArtLibrary
    {
        public static GameObject Prop(string id) => Load<GameObject>("Props/" + id);
        /// <summary>Arma em primeira pessoa. Filhos: body, bolt, mag, muzzle, eject, hand_l, lens, conforme a arma.</summary>
        public static GameObject Weapon(string id) => Load<GameObject>("Weapons/" + id);
        /// <summary>Versão leve da arma, para a mão dos personagens e o chão.</summary>
        public static GameObject WeaponWorld(string id) => Load<GameObject>("WeaponsWorld/" + id);
        public static GameObject Character(string id) => Load<GameObject>("Characters/" + id);
        /// <summary>grenades/frag, gear/shield, arms, bomb...</summary>
        public static GameObject Item(string id) => Load<GameObject>("Items/" + id);
        /// <summary>Material de superfície pelo id de src/data/materials.ts.</summary>
        public static Material Surface(string id) => Load<Material>("Surfaces/" + id);

        private static T Load<T>(string path) where T : Object
        {
            var a = Resources.Load<T>("Art/" + path);
            if (a == null) Debug.LogWarning($"Arte ausente: {path}");
            return a;
        }
    }
}
