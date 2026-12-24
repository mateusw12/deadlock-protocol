using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deadlock.Art;
using Deadlock.Core;
using Deadlock.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

/// <summary>Conferência do que o Galpão 12 carrega: ids, materiais, texturas, LOD, colisor, espelhamento e memória por nível.</summary>
public static class ArtCheck
{
    private static readonly List<string> Bad = new List<string>();
    private static readonly HashSet<Texture> Map = new HashSet<Texture>(), Guns = new HashSet<Texture>();
    private static readonly HashSet<Mesh> MapMeshes = new HashSet<Mesh>(), GunMeshes = new HashSet<Mesh>();

    private static void Material(string owner, Material m, HashSet<Texture> into)
    {
        if (m == null) { Bad.Add($"{owner}: material nulo"); return; }
        var s = m.shader;
        if (s == null || s.name == "Hidden/InternalErrorShader" || !s.isSupported || ShaderUtil.ShaderHasError(s)) Bad.Add($"{owner}: shader ruim em {m.name}");
        foreach (var p in m.GetTexturePropertyNames())
        {
            var t = m.GetTexture(p) as Texture2D; if (t == null || !m.HasProperty(p)) continue;
            var path = AssetDatabase.GetAssetPath(t); if (!path.StartsWith("Assets/")) continue;
            into.Add(t);
            if (!GraphicsFormatUtility.IsCompressedFormat(t.graphicsFormat)) Bad.Add($"{owner}: sem compressão {t.name} {t.format}");
            if (p == "_BumpMap" ? t.format != TextureFormat.BC5 : t.format != TextureFormat.BC7) Bad.Add($"{owner}: formato {t.format} em {p} {t.name}");
            if (t.mipmapCount <= 1 || !t.streamingMipmaps) Bad.Add($"{owner}: sem mipmap ou streaming {t.name}");
            if (Mathf.Max(t.width, t.height) > 2048) Bad.Add($"{owner}: maior que 2K {t.name}");
        }
    }

    private static int Tris(Mesh m) { long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i); return (int)(n / 3); }

    private static void Object(string owner, GameObject p, bool gun, bool needsLod)
    {
        if (p == null) { Bad.Add($"{owner}: não carrega"); return; }
        if (p.GetComponentsInChildren<Collider>(true).Length > 0) Bad.Add($"{owner}: tem colisor");
        var rs = p.GetComponentsInChildren<MeshRenderer>(true);
        if (rs.Length == 0) Bad.Add($"{owner}: sem malha");
        var lod = p.GetComponent<LODGroup>();
        var first = lod ? lod.GetLODs()[0].renderers.Cast<MeshRenderer>().ToArray() : rs;
        int tris = 0;
        foreach (var r in rs)
        {
            var f = r.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh) { Bad.Add($"{owner}: malha nula"); continue; }
            (gun ? GunMeshes : MapMeshes).Add(f.sharedMesh);
            if (first.Contains(r)) tris += Tris(f.sharedMesh);
            if (r.sharedMaterials.Length != f.sharedMesh.subMeshCount) Bad.Add($"{owner}: {r.name} com {r.sharedMaterials.Length} materiais para {f.sharedMesh.subMeshCount} submalhas");
            foreach (var m in r.sharedMaterials) Material(owner, m, gun ? Guns : Map);
        }
        if (needsLod && tris > 500 && (lod == null || lod.lodCount < 2)) Bad.Add($"{owner}: {tris} triângulos sem LOD");
    }

    private static Bounds Whole(GameObject prefab)
    {
        var o = UnityEngine.Object.Instantiate(prefab); o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        try
        {
            var lod = o.GetComponent<LODGroup>(); var rs = lod ? lod.GetLODs()[0].renderers : o.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }
        finally { UnityEngine.Object.DestroyImmediate(o); }
    }

    private static long Bytes(Texture t, int skip)
    {
        var x = (Texture2D)t; long n = 0;
        for (int i = Mathf.Min(skip, x.mipmapCount - 1); i < x.mipmapCount; i++) n += GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, x.width >> i), Mathf.Max(1, x.height >> i), x.graphicsFormat);
        return n;
    }

    private static long Bytes(Mesh m)
    {
        long n = 0; for (int i = 0; i < m.vertexBufferCount; i++) n += (long)m.vertexCount * m.GetVertexBufferStride(i);
        for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
        return n;
    }

    private static string Mb(long b) => (b / 1048576.0).ToString("0") + " MB";

    public static string Run()
    {
        Bad.Clear(); Map.Clear(); Guns.Clear(); MapMeshes.Clear(); GunMeshes.Clear();
        var arena = ArtManifest.ReadArena(); var built = ArtManifest.ReadBuilt(); var log = new StringBuilder();

        foreach (var s in ArtManifest.UsedSurfaces()) { var m = ArtLibrary.Surface(s); if (m == null) Bad.Add($"superfície {s}: não carrega"); else Material("superfície " + s, m, Map); }
        int mirrored = 0, telling = 0;
        foreach (var a in arena.props)
        {
            var p = ArtLibrary.Prop(a.id); Object(a.id, p, false, true);
            if (p == null || a.min == null || a.min.Length != 3) continue;
            // Web -> Unity: x espelhado, y e z iguais.
            var b = Whole(p); float tol = 0.03f + 0.02f * b.size.magnitude;
            var min = new Vector3(-a.max[0], a.min[1], a.min[2]); var max = new Vector3(-a.min[0], a.max[1], a.max[2]);
            if ((b.min - min).magnitude > tol || (b.max - max).magnitude > tol) Bad.Add($"{a.id}: caixa {b.min.ToString("F2")}..{b.max.ToString("F2")}, web espelhada {min.ToString("F2")}..{max.ToString("F2")}");
            else { mirrored++; if (Mathf.Abs(a.min[0] + a.max[0]) > 2 * tol) telling++; }
        }
        foreach (var b in built) if (b.id != "bomb" && b.id != "kit") Object(b.id, ArtLibrary.Prop(b.id), false, true);
        foreach (var id in new[] { "bomb", "kit", "grenades/frag", "grenades/smoke", "grenades/flash", "gear/shield" }) Object("item " + id, ArtLibrary.Item(id), false, true);
        Object("item arms", ArtLibrary.Item("arms"), true, false);
        var weapons = System.Enum.GetValues(typeof(WeaponId)).Cast<WeaponId>().Where(w => w != WeaponId.None).Select(w => w.ToString().ToLowerInvariant()).ToArray();
        foreach (var w in weapons)
        {
            var fp = ArtLibrary.Weapon(w); var world = ArtLibrary.WeaponWorld(w);
            Object("arma " + w, fp, true, false); Object("arma leve " + w, world, true, true);
            foreach (var (name, o) in new[] { ("pessoa", fp), ("leve", world) })
            {
                if (o == null) continue;
                var names = o.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
                foreach (var need in new[] { "body", "muzzle" }) if (!names.Contains(need)) Bad.Add($"arma {w} {name}: falta {need}");
                var muzzle = o.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "muzzle");
                if (muzzle && muzzle.position.z >= 0) Bad.Add($"arma {w} {name}: cano não aponta para -Z (muzzle z={muzzle.position.z:0.00})");
            }
        }
        // CharacterRig.Equip: mesmo caminho e os mesmos nomes que Show() procura.
        var rigType = System.AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("Deadlock.Characters.CharacterRig")).FirstOrDefault(x => x != null);
        var host = new GameObject("rig") { hideFlags = HideFlags.HideAndDontSave }; int held = 0;
        try
        {
            var rig = host.AddComponent(rigType); var weapon = new GameObject("weapon").transform; weapon.SetParent(host.transform, false);
            rigType.GetProperty("Weapon").SetValue(rig, weapon);
            var show = rigType.GetMethod("Show"); var muzzleOf = rigType.GetProperty("Muzzle");
            foreach (var w in weapons)
            {
                show.Invoke(rig, new object[] { ArtLibrary.WeaponWorld(w) });
                var m = (Transform)muzzleOf.GetValue(rig);
                if (m != null && m.name == "muzzle" && m.position.z > 0) held++; else Bad.Add($"CharacterRig não acha o cano de {w}");
            }
        }
        catch (System.Exception e) { Bad.Add("CharacterRig: " + (e.InnerException ?? e).Message); }
        finally { UnityEngine.Object.DestroyImmediate(host); }

        log.AppendLine($"superfícies {ArtManifest.UsedSurfaces().Length}, objetos {arena.props.Length}, construídos {built.Length}, armas {weapons.Length}x2, na mão do personagem {held}");
        log.AppendLine($"espelhamento: {mirrored} de {arena.props.Count(a => a.min != null && a.min.Length == 3)} batem com a web ({telling} assimétricos em X)");
        string[] tiers = { "Low", "Medium", "High", "Ultra" }; int[] budget = { 350, 900, 1500, 2200 };
        long meshMap = MapMeshes.Sum(Bytes), meshGun = GunMeshes.Sum(Bytes);
        log.AppendLine($"texturas: mapa {Map.Count}, armas {Guns.Count} | malhas: mapa {Mb(meshMap)}, armas e braços {Mb(meshGun)}");
        for (int i = 0; i < 4; i++)
        {
            int skip = i == 0 ? 1 : 0; long map = Map.Sum(t => Bytes(t, skip)), gun = Guns.Sum(t => Bytes(t, skip));
            log.AppendLine($"{tiers[i]}: texturas do mapa {Mb(map)} + todas as armas {Mb(gun)} = {Mb(map + gun)} de {budget[i]} MB ({(map + gun) * 100.0 / (budget[i] * 1048576.0):0}%), malhas {Mb(meshMap + meshGun)}");
        }
        log.AppendLine($"problemas: {Bad.Count}");
        foreach (var b in Bad.Distinct().Take(60)) log.AppendLine("  " + b);
        return log.ToString();
    }
}
