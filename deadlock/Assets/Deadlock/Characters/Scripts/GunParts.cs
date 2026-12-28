using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Characters
{
    /// <summary>
    /// Acessórios na arma vista de fora, na mão dos soldados ou no chão. Todos viram uma malha só por combinação de arma e acessórios,
    /// guardada para a próxima vez: é um desenho a mais por arma, seja qual for o número de peças.
    /// </summary>
    public static class GunParts
    {
        private static readonly Dictionary<ulong, (Mesh Mesh, Material Mat, Vector3? Tip)> Made = new Dictionary<ulong, (Mesh, Material, Vector3?)>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { foreach (var m in Made.Values) if (m.Mesh != null) Object.Destroy(m.Mesh); Made.Clear(); }

        private static string Mount(AttachmentId id) => id switch
        {
            AttachmentId.Silencer or AttachmentId.Compensator or AttachmentId.FlashHider or AttachmentId.LongBarrel => "muzzle",
            AttachmentId.RedDot or AttachmentId.Holographic or AttachmentId.Scope2 or AttachmentId.Scope4 => "mount_sight",
            AttachmentId.VerticalGrip or AttachmentId.AngledGrip or AttachmentId.Bipod => "mount_under",
            AttachmentId.Laser => "mount_side", AttachmentId.LightStock or AttachmentId.HeavyStock => "mount_stock", AttachmentId.FastMag => "mount_mag", _ => null,
        };

        /// <summary>Monta os acessórios na arma recém-criada; `kit` só com o que cabe nela. Devolve a boca nova, ou nulo se é a mesma.</summary>
        public static Transform Fit(GameObject gun, WeaponId weapon, IReadOnlyList<AttachmentId> kit)
        {
            if (gun == null || kit == null || kit.Count == 0) return null; var root = gun.transform; ulong key = (ulong)weapon, mag = 0; var body = new List<AttachmentId>();
            foreach (var id in kit)
            {
                string at = Mount(id); if (at == "mount_sight") root.Find("optic")?.gameObject.SetActive(false);
                if (id == AttachmentId.BigMag && root.Find("mag") is Transform m && m.TryGetComponent<MeshFilter>(out var f)) { float top = f.sharedMesh.bounds.max.y; m.localScale = new Vector3(1, 1.28f, 1); m.localPosition += Vector3.up * top * (1 - 1.28f); }
                if (at == "mount_mag") mag = (ulong)id; else if (at != null) { body.Add(id); key = key << 8 | (ulong)id; }
            }
            // A alça do carregador some com ele na recarga.
            if (mag != 0 && root.Find("mag") is Transform clip) Put(gun, clip, (ulong)weapon << 8 | mag, new List<AttachmentId> { (AttachmentId)mag });
            if (body.Count == 0) return null; var tip = Put(gun, root, key, body); if (!tip.HasValue) return null;
            var t = new GameObject("boca").transform; t.SetParent(root, false); t.localPosition = tip.Value; return t;
        }

        private static Vector3? Put(GameObject gun, Transform to, ulong key, List<AttachmentId> ids)
        {
            if (!Made.TryGetValue(key, out var made) || made.Mesh == null) Made[key] = made = Build(gun.transform, ids); if (made.Mesh.vertexCount == 0) return null;
            var o = new GameObject("acessórios"); o.layer = gun.layer; o.transform.SetParent(to, false); o.AddComponent<MeshFilter>().sharedMesh = made.Mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = made.Mat; r.shadowCastingMode = ShadowCastingMode.On;
            if (gun.TryGetComponent<LODGroup>(out var lod)) { var levels = lod.GetLODs(); for (int i = 0; i < levels.Length; i++) { var list = new List<Renderer>(levels[i].renderers) { r }; levels[i].renderers = list.ToArray(); } lod.SetLODs(levels); }
            return made.Tip;
        }

        /// <summary>As peças no espaço da arma. O encaixe pode ter escala (soleira) e o do lado é espelhado.</summary>
        private static (Mesh, Material, Vector3?) Build(Transform gun, List<AttachmentId> ids)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var g = new List<Vector4>(); var u = new List<Vector2>(); var tri = new List<int>(); Material mat = null; Vector3? tip = null;
            foreach (var id in ids)
            {
                string at = Mount(id), file = id.ToString(); var mount = gun.Find(at); var prefab = mount != null ? ArtLibrary.Item("attachmentsWorld/" + char.ToLowerInvariant(file[0]) + file.Substring(1)) : null; if (prefab == null) continue;
                var size = mount.localScale; if (at == "mount_side") size.x = -size.x; var put = Matrix4x4.TRS(mount.localPosition, Quaternion.identity, size); var turn = put.inverse.transpose; bool flip = size.x < 0;
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = f.sharedMesh; if (!m.isReadable) { Debug.LogWarning("Acessório sem leitura: " + file); continue; }
                    var local = prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix; var a = put * local; var b = turn * local; int from = v.Count; mat ??= f.GetComponent<MeshRenderer>().sharedMaterial;
                    foreach (var p in m.vertices) v.Add(a.MultiplyPoint3x4(p)); foreach (var p in m.normals) n.Add(b.MultiplyVector(p).normalized); foreach (var p in m.tangents) { var d = a.MultiplyVector(p).normalized; g.Add(new Vector4(d.x, d.y, d.z, flip ? -p.w : p.w)); } u.AddRange(m.uv);
                    var ix = m.triangles; for (int i = 0; i < ix.Length; i += 3) { tri.Add(from + ix[i]); tri.Add(from + ix[flip ? i + 2 : i + 1]); tri.Add(from + ix[flip ? i + 1 : i + 2]); }
                }
                if (at == "muzzle" && prefab.transform.Find("muzzle") is Transform end) tip = put.MultiplyPoint3x4(end.localPosition);
            }
            var mesh = new Mesh { name = "acessórios " + string.Join(" ", ids) }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(g); mesh.SetUVs(0, u); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true); return (mesh, mat, tip);
        }
    }
}
