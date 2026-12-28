using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Deadlock.Editor.Art
{
    /// <summary>O que os scripts de tools/unity/art escrevem em Art/Manifest.</summary>
    public static class ArtManifest
    {
        public const string Root = "Assets/Deadlock/Art";

        [Serializable] public class Surface { public string id, c, n, m; public float tile, bump, alpha, emissive, metal, rough; public int tint; public float[] wear; public bool hasWear; }
        [Serializable] public class Surfaces { public Surface[] items; }
        [Serializable] public class Mat { public string name, kind, c, n, m, e; public float[] color, emit; public float metal, rough, cutoff, bump = 1, glow, trans = -1; public bool twoSided, leaf, wood; }
        [Serializable] public class Prop { public string id; public float[] size; public int[] tris; public int tris0; public bool big, leaf; public Mat[] materials; }
        [Serializable] public class Weapon { public string id, folder, model; public float[] size; public int[] tris; public int side; public Mat[] materials; }
        [Serializable] public class Weapons { public Weapon[] items; }
        [Serializable] public class Built { public string id, model; public int[] tris; public string[] materials; public Mat[] maps; public int levels; }
        [Serializable] public class Builts { public Built[] items; }
        [Serializable] public class ArenaProp { public string id; public float[] min, max; }
        [Serializable] public class Arena { public string level; public ArenaProp[] props; public string[] surfaces; }

        private static T Read<T>(string file) => JsonUtility.FromJson<T>(File.ReadAllText($"{Root}/Manifest/{file}"));
        public static Dictionary<string, Surface> ReadSurfaces() => Read<Surfaces>("surfaces.json").items.ToDictionary(s => s.id);
        public static Prop ReadProp(string id) => Read<Prop>($"props/{id}.json");
        public static Weapon[] ReadWeapons() => Read<Weapons>("weapons.json").items;
        public static Built[] ReadBuilt() => Read<Builts>("built.json").items;
        public static Arena ReadArena()
        {
            // Um arquivo por mapa (arena_*.json): monta-se a soma, sem repetir objeto.
            var all = Directory.GetFiles($"{Root}/Manifest", "arena_*.json").OrderBy(f => f).Select(f => Read<Arena>(Path.GetFileName(f))).ToArray();
            return new Arena { level = "todas", props = all.SelectMany(a => a.props).GroupBy(p => p.id).Select(g => g.First()).ToArray(), surfaces = all.SelectMany(a => a.surfaces).Distinct().ToArray() };
        }

        /// <summary>Superfícies que o mapa e os modelos construídos pedem.</summary>
        public static string[] UsedSurfaces() => ReadArena().surfaces.Append("crate").Concat(ReadBuilt().SelectMany(b => b.materials.Select(m => m.Split('#')[0]))).Distinct().OrderBy(s => s).ToArray();
    }
}
