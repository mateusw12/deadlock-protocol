using System.IO;
using System.Linq;
using Deadlock.Art;
using UnityEditor;
using UnityEngine;

/// <summary>Uma foto por prefab, com o material final, em cena de pré-visualização (não toca na cena aberta). sheets.py monta as folhas.</summary>
public static class ArtShots
{
    private const int W = 400, H = 320;

    /// <param name="list">"Props/a,Weapons/b"</param>
    public static string Run(string list, string dir, float yaw, float pitch)
    {
        Directory.CreateDirectory(dir);
        // Sem isto, a primeira foto de cada variante sai vazia: o shader ainda está compilando.
        var async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
        var view = new PreviewRenderUtility(); int n = 0;
        try
        {
            var cam = view.camera; cam.fieldOfView = 24; cam.nearClipPlane = 0.01f; cam.farClipPlane = 500; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.42f, 0.45f, 0.48f);
            view.lights[0].intensity = 1.5f; view.lights[0].color = new Color(1, 0.95f, 0.87f); view.lights[0].transform.rotation = Quaternion.Euler(42, yaw - 30, 0);
            view.lights[1].intensity = 0.6f; view.lights[1].color = new Color(0.65f, 0.75f, 1); view.lights[1].transform.rotation = Quaternion.Euler(20, yaw + 110, 0);
            view.ambientColor = new Color(0.45f, 0.47f, 0.5f);
            foreach (var id in list.Split(','))
            {
                var prefab = Resources.Load<GameObject>("Art/" + id); if (!prefab) continue;
                var o = view.InstantiatePrefabInScene(prefab); o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var lod = o.GetComponent<LODGroup>(); if (lod) lod.ForceLOD(0);
                var rs = lod ? lod.GetLODs()[0].renderers : o.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var rot = Quaternion.Euler(pitch, yaw, 0);
                // Distância pelos cantos da caixa, para objeto comprido não sobrar quadro.
                float ty = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tx = ty * W / H, dist = 0.05f;
                for (int i = 0; i < 8; i++)
                {
                    var c = Quaternion.Inverse(rot) * Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    dist = Mathf.Max(dist, Mathf.Abs(c.x) / tx - c.z, Mathf.Abs(c.y) / ty - c.z);
                }
                cam.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * dist * 1.06f, rot);
                view.BeginStaticPreview(new Rect(0, 0, W, H)); view.Render(true, false); var shot = view.EndStaticPreview();
                File.WriteAllBytes($"{dir}/{id.Replace('/', '.')}.png", shot.EncodeToPNG()); n++;
                Object.DestroyImmediate(shot); Object.DestroyImmediate(o);
            }
        }
        finally { view.Cleanup(); ShaderUtil.allowAsyncCompilation = async; }
        return $"{n} fotos em {dir}";
    }
}
