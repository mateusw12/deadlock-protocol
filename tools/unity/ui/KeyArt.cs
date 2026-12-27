using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Deadlock.Characters;
using Deadlock.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Imagens dos menus, com a arte do próprio jogo, em cena de pré-visualização (não toca na cena aberta). Grava cor, distância e posição das lâmpadas;
/// keyart.py junta neblina, luz, chuva e tratamento. Rodar de novo quando os soldados mudarem.
/// </summary>
public static class KeyArt
{
    static PreviewRenderUtility _view; static Transform _set; static readonly List<Light> Lamps = new List<Light>();

    /// <param name="names">menu,mode_teams,mode_bomb,mode_elimination,mode_freeforall,mode_conquest,team_police,team_rust,yard,hud</param>
    public static string Run(string names, string dir, int w, int h)
    {
        Directory.CreateDirectory(dir); var log = new StringBuilder(); var was = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false; var wet = Shader.GetGlobalVector("_DL_Weather");
        try { foreach (var n in names.Split(',')) { log.Append(Shot(n, dir, n.StartsWith("mode_") ? h * 5 / 4 : n.StartsWith("team_") ? h * 3 / 4 : w, h)).Append("; "); } }
        finally { ShaderUtil.allowAsyncCompilation = was; Shader.SetGlobalVector("_DL_Weather", wet); if (_view != null) { _view.Cleanup(); _view = null; } }
        return log.ToString();
    }
    public static string Sizes(string ids) => string.Join("\n", ids.Split(',').Select(i => { var p = Resources.Load<GameObject>("Art/" + i); if (!p) return i + " ausente"; var o = Object.Instantiate(p); o.hideFlags = HideFlags.HideAndDontSave; var b = Box(o); Object.DestroyImmediate(o); return i + " " + b.min.ToString("0.00") + " " + b.max.ToString("0.00"); }));
    static Bounds Box(GameObject o) { var rs = o.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

    static GameObject Put(string id, float x, float z, float yaw = 0, float y = 0, float scale = 1)
    {
        var p = Resources.Load<GameObject>("Art/" + id); if (!p) { Debug.LogWarning("KeyArt: falta " + id); return null; }
        var o = Object.Instantiate(p, _set); o.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); o.transform.localScale = Vector3.one * scale; var l = o.GetComponent<LODGroup>(); if (l) l.ForceLOD(0); return o;
    }
    static void Man(SquadId squad, WeaponId gun, float x, float z, float yaw, MoveState s, float y = 0)
    {
        // O papel sai da arma; sem o soldado do papel, vai o batedor.
        var role = gun == WeaponId.Shotgun || gun == WeaponId.Lmg ? EnemyKind.Heavy : gun == WeaponId.Marksman || gun == WeaponId.Precision ? EnemyKind.Marksman : EnemyKind.Scout;
        if (!Resources.Load<GameObject>("Characters/" + CharacterRig.IdOf(squad, role))) role = EnemyKind.Scout; var r = CharacterRig.Create(squad, role, _set); if (r == null) return; r.transform.position = new Vector3(x, y, z); r.Equip(gun); s.Yaw = yaw; s.Grounded = true;
        if (s.Velocity != Vector3.zero) s.Velocity = Quaternion.Euler(0, yaw, 0) * s.Velocity; for (int i = 0; i < 70; i++) { r.Drive(s); r.Tick(1 / 30f); }
        r.transform.position = new Vector3(x, y, z); var g = r.GetComponentInChildren<LODGroup>(); if (g) g.ForceLOD(0);
    }
    static void Slab(string surface, Vector3 at, Vector3 size, float yaw = 0)
    {
        var o = new GameObject("Slab"); o.transform.SetParent(_set, false); o.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var m = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Face(Vector3 c, Vector3 a, Vector3 b) { int k = v.Count; v.Add(c - a - b); v.Add(c - a + b); v.Add(c + a + b); v.Add(c + a - b); float A = a.magnitude, B = b.magnitude; uv.Add(new Vector2(-A, -B)); uv.Add(new Vector2(-A, B)); uv.Add(new Vector2(A, B)); uv.Add(new Vector2(A, -B)); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        var e = size / 2; Vector3 X = Vector3.right * e.x, Y = Vector3.up * e.y, Z = Vector3.forward * e.z; Face(Y, X, Z); Face(-Z, X, Y); Face(Z, -X, Y); Face(X, Z, Y); Face(-X, -Z, Y);
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); o.AddComponent<MeshFilter>().sharedMesh = m; var mat = Resources.Load<Material>("Art/Surfaces/" + surface); o.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }
    static void Lamp(float x, float y, float z, Color c, float power, float range, bool shown = true, Vector3? aim = null, float angle = 70)
    {
        var o = new GameObject(shown ? "Lamp" : "Fill"); o.transform.SetParent(_set, false); o.transform.position = new Vector3(x, y, z); var l = o.AddComponent<Light>(); l.type = aim.HasValue ? LightType.Spot : LightType.Point; l.color = c; l.intensity = power; l.range = range; l.shadows = aim.HasValue ? LightShadows.Soft : LightShadows.None; if (aim.HasValue) { l.spotAngle = angle; l.innerSpotAngle = angle * 0.4f; o.transform.rotation = Quaternion.LookRotation(aim.Value - o.transform.position); } Lamps.Add(l);
    }

    static string Shot(string name, string dir, int w, int h)
    {
        if (_view != null) _view.Cleanup(); _view = new PreviewRenderUtility(); Lamps.Clear(); var root = new GameObject("Set") { hideFlags = HideFlags.HideAndDontSave }; _view.AddSingleGO(root); _set = root.transform;
        var cam = _view.camera; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = true; Vector3 eye = Vector3.zero, aim = Vector3.forward; float fov = 40;
        Color cold = new Color(0.62f, 0.76f, 0.9f), warm = new Color(1, 0.72f, 0.45f); var sun = _view.lights[0]; var fill = _view.lights[1]; sun.shadows = LightShadows.Soft; Shader.SetGlobalVector("_DL_Weather", new Vector4(1, 0, 0, 0)); Shader.SetGlobalVector("_DL_ShelterMin", Vector4.zero);
        sun.color = cold; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(24, 200, 0); fill.color = cold; fill.intensity = 0.22f; fill.transform.rotation = Quaternion.Euler(30, 20, 0); _view.ambientColor = new Color(0.1f, 0.12f, 0.14f);

        void Yard()
        {
            Slab("gravel", new Vector3(0, -0.5f, 40), new Vector3(160, 1, 160));
            foreach (float x in new[] { -5.2f, 0f, 5.4f, 11f }) for (int i = 0; i < 4; i++) Put("Props/rail_track_166", x, 4 + i * 16.6f, TrackYaw);
        }
        switch (name)
        {
            case "menu":
                Yard();
                Put("Props/wagon_box_100_9c4a2f", 5.4f, 13, TrackYaw); Put("Props/wagon_box_120_4c6b4a", 5.4f, 26, TrackYaw); Put("Props/wagon_tank_090_8f9a8c", 11, 20, TrackYaw); Put("Props/wagon_hopper_120_9c4a2f", -5.2f, 27, TrackYaw); Put("Props/wagon_box_110_35586b", -5.2f, 40, TrackYaw);
                Put("Props/water_tower", -13, 52); Put("Props/signal_cabin", 14.5f, 38, 180); Put("Props/gantry", 0, 46, 0);
                Man(SquadId.Police, WeaponId.Carbine, 0.98f, 2.75f, 192, new MoveState()); Man(SquadId.Police, WeaponId.Pdw, 2.05f, 4.1f, 204, new MoveState { Velocity = new Vector3(0, 0, 1.4f) }); Man(SquadId.Police, WeaponId.Marksman, 0.42f, 5.6f, 176, new MoveState { Velocity = new Vector3(0, 0, 1.5f) });
                Lamp(0.4f, 3.2f, 33, warm, 900, 60, true, new Vector3(1, 0.6f, 4), 60); Lamp(-1.0f, 3.2f, 33, warm, 900, 60, true, new Vector3(1, 0.6f, 4), 60); Lamp(-9, 7, 24, cold, 60, 30); Lamp(9, 7.5f, 33, cold, 60, 30); Lamp(-2.6f, 2.6f, 0.4f, cold, 4.5f, 9, false); Lamp(-1.2f, 2.9f, 9.5f, warm, 260, 14, false, new Vector3(1.2f, 1.3f, 3), 50); Lamp(2.9f, 2.6f, 6.4f, warm, 9, 6, false);
                eye = new Vector3(-0.75f, 1.0f, -0.2f); aim = new Vector3(-0.25f, 1.55f, 8); fov = 46; break;
            case "mode_teams":
                Yard(); Put("Props/wagon_box_120_4c6b4a", -5.2f, 16, TrackYaw); Put("Props/wagon_box_100_9c4a2f", 5.4f, 18, TrackYaw);
                for (int i = 0; i < 3; i++) Man(SquadId.Police, i == 1 ? WeaponId.Shotgun : WeaponId.Carbine, -0.9f + i * 0.95f, 5.4f + (i == 1 ? 0 : 1.1f), 178 + i * 4, new MoveState { Velocity = new Vector3(0, 0, 1.4f + i * 0.2f) });
                Lamp(0, 4, 24, warm, 700, 50, true, new Vector3(0, 0.6f, 4), 60); Lamp(-3, 3, 1.5f, cold, 6, 9, false); eye = new Vector3(0, 1.1f, 0.2f); aim = new Vector3(0.05f, 1.25f, 6); fov = 34; break;
            case "mode_bomb":
                Slab("concreteFloor", new Vector3(0, -0.5f, 5), new Vector3(30, 1, 30)); Put("Items/bomb", 0, 1.1f, 205); Put("Props/wooden_military_crate", -1.3f, 3.2f, 20); Put("Props/barrel_01", 1.3f, 3.4f); Put("Props/wooden_military_crate", 0.9f, 4.4f, 80);
                sun.intensity = 0.25f; Lamp(0.5f, 2.2f, 4.6f, warm, 22, 14, true, new Vector3(0, 0, 1), 90); Lamp(0.12f, 0.42f, 0.75f, new Color(1, 0.16f, 0.1f), 1.3f, 3, false); Lamp(-1, 1.1f, 0, cold, 1.6f, 4, false); eye = new Vector3(0.05f, 0.5f, -0.2f); aim = new Vector3(0, 0.1f, 1.1f); fov = 42; break;
            case "mode_elimination":
                Yard(); Put("Props/wagon_hopper_120_9c4a2f", 5.4f, 14, TrackYaw); Man(SquadId.Police, WeaponId.Precision, 0.1f, 3.6f, 118, new MoveState { Aiming = true, Crouched = true }); Put("Props/water_tower", -4, 30);
                Lamp(2.2f, 4, 16, warm, 500, 40, true, new Vector3(0, 0.6f, 3.4f), 60); Lamp(-2, 2.4f, 0.5f, cold, 4, 8, false); eye = new Vector3(0.1f, 0.95f, 0.2f); aim = new Vector3(0.2f, 1.0f, 4); fov = 40; break;
            case "mode_freeforall":
                Yard(); Put("Props/wagon_box_110_35586b", 5.4f, 12, TrackYaw); Put("Props/wagon_hopper_090_b58a3a", -5.2f, 15, TrackYaw); Man(SquadId.Rust, WeaponId.Smg, 0.1f, 3.1f, 196, new MoveState { Aiming = true });
                Lamp(-1.6f, 4, 18, warm, 500, 42, true, new Vector3(0, 0.8f, 3), 60); Lamp(-2, 2.4f, 0.6f, cold, 4, 8, false); eye = new Vector3(0, 1.35f, 0.4f); aim = new Vector3(0.05f, 1.35f, 3); fov = 36; break;
            case "mode_conquest":
                Yard(); Put("Props/water_tower", 1.5f, 34); Put("Props/signal_cabin", -8, 30, 180); Put("Props/wagon_box_100_9c4a2f", -5.2f, 14, TrackYaw); Put("Props/wagon_tank_096_b9bdb6", 5.4f, 18, TrackYaw); for (int i = 0; i < 4; i++) Man(i < 2 ? SquadId.Police : SquadId.Rust, WeaponId.Carbine, -2.4f + i * 1.5f, 10 + i % 2 * 2.4f - 2, 0, new MoveState { Velocity = new Vector3(0, 0, 3.4f) });
                Lamp(0, 6, 44, warm, 900, 70, true, new Vector3(0, 0, 8), 60); sun.color = warm; sun.intensity = 2.4f; sun.transform.rotation = Quaternion.Euler(14, 214, 0); fill.intensity = 0.6f; _view.ambientColor = new Color(0.3f, 0.34f, 0.4f); eye = new Vector3(0, 1.7f, 0); aim = new Vector3(0, 3.6f, 20); fov = 46; break;
            case "team_police": case "team_rust":
                { var q = name == "team_police" ? SquadId.Police : SquadId.Rust; Man(q, WeaponId.Carbine, 0, 3.6f, 186, new MoveState()); Man(q, WeaponId.Shotgun, -0.62f, 4.5f, 170, new MoveState()); Man(q, WeaponId.Marksman, 0.66f, 4.6f, 196, new MoveState()); }
                Shader.SetGlobalVector("_DL_Weather", Vector4.zero); sun.color = new Color(1, 0.95f, 0.88f); sun.intensity = 1.7f; sun.transform.rotation = Quaternion.Euler(35, 38, 0); fill.intensity = 0.25f; fill.transform.rotation = Quaternion.Euler(20, -60, 0); Lamp(1.9f, 2.4f, 5.4f, warm, 26, 8, false); Lamp(-1.9f, 2.4f, 5.4f, cold, 26, 8, false); eye = new Vector3(0, 1.25f, 0); aim = new Vector3(0, 0.96f, 4); fov = 36; break;
            case "yard": case "hud":
                Yard(); Put("Props/wagon_box_100_9c4a2f", 5.4f, 9, TrackYaw); Put("Props/wagon_box_120_4c6b4a", 5.4f, 23, TrackYaw); Put("Props/wagon_hopper_120_9c4a2f", -5.2f, 14, TrackYaw); Put("Props/wagon_box_110_35586b", -5.2f, 30, TrackYaw); Put("Props/water_tower", -13, 46); Put("Props/signal_cabin", 14, 36, 180); Put("Props/gantry", 0, 42); Put("Props/wooden_military_crate", 1.9f, 9, 15); Put("Props/wooden_military_crate", 2.2f, 9.2f, 60, 0.62f); Put("Props/concrete_road_barrier_02", -1.6f, 15, 90); Put("Props/barrel_01", 2.9f, 11); 
                Man(SquadId.Police, WeaponId.Carbine, -2.9f, 11, 10, new MoveState { Velocity = new Vector3(0, 0, 3) }); Man(SquadId.Police, WeaponId.Pdw, 3.0f, 17, -5, new MoveState { Velocity = new Vector3(0, 0, 3) }); Man(SquadId.Rust, WeaponId.Battle, 0.3f, 27, 182, new MoveState { Aiming = true });
                if (name == "hud") { var gun = Put("Weapons/carbine", 0, 0); if (gun) { gun.transform.SetPositionAndRotation(new Vector3(0.19f, 1.455f, 0.47f), Quaternion.Euler(0, 177, 0)); } }
                Shader.SetGlobalVector("_DL_Weather", new Vector4(0.55f, 0, 0, 0)); sun.color = new Color(1, 0.94f, 0.86f); sun.intensity = 2.3f; sun.transform.rotation = Quaternion.Euler(38, 42, 0); fill.color = new Color(0.7f, 0.8f, 0.95f); fill.intensity = 0.7f; fill.transform.rotation = Quaternion.Euler(40, 220, 0); _view.ambientColor = new Color(0.42f, 0.46f, 0.52f);
                eye = new Vector3(0, 1.65f, 0); aim = new Vector3(0.1f, 1.6f, 10); fov = 56;
                if (name == "yard") { eye = new Vector3(-0.9f, 2.6f, -1.5f); aim = new Vector3(0.6f, 3.1f, 10); fov = 52; sun.color = new Color(1, 0.8f, 0.58f); sun.transform.rotation = Quaternion.Euler(20, 52, 0); sun.intensity = 3; } break;
        }
        cam.fieldOfView = fov; cam.aspect = (float)w / h; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));

        Texture2D Take() { _view.BeginStaticPreview(new UnityEngine.Rect(0, 0, w, h)); _view.Render(true, false); return _view.EndStaticPreview(); }
        // A primeira imagem às vezes sai sem luz: repete até ter.
        var shot = Take(); for (int i = 0; i < 6 && Dark(shot); i++) { Object.DestroyImmediate(shot); shot = Take(); }
        File.WriteAllBytes($"{dir}/{name}_cor.png", shot.EncodeToPNG()); string size = shot.width + "x" + shot.height; Object.DestroyImmediate(shot);

        // Distância: cada malha vira um cinza liso conforme a neblina linear do próprio material sem luz.
        var plain = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { hideFlags = HideFlags.HideAndDontSave }; plain.color = Color.black;
        foreach (var r in root.GetComponentsInChildren<Renderer>()) { var a = new Material[r.sharedMaterials.Length]; for (int i = 0; i < a.Length; i++) a[i] = plain; r.sharedMaterials = a; }
        cam.backgroundColor = Color.white; _view.BeginStaticPreview(new UnityEngine.Rect(0, 0, w, h)); bool fog = RenderSettings.fog; var fc = RenderSettings.fogColor; var fm = RenderSettings.fogMode; float fs = RenderSettings.fogStartDistance, fe = RenderSettings.fogEndDistance;
        Unsupported.SetOverrideLightingSettings(_view.camera.scene); RenderSettings.fog = true; RenderSettings.fogColor = Color.white; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 0; RenderSettings.fogEndDistance = 80; cam.Render(); Unsupported.RestoreOverrideLightingSettings(); shot = _view.EndStaticPreview();
        File.WriteAllBytes($"{dir}/{name}_longe.png", shot.EncodeToPNG()); Object.DestroyImmediate(shot); Object.DestroyImmediate(plain);
        var at = new StringBuilder(); foreach (var l in Lamps) if (l.name == "Lamp") { var p = cam.WorldToViewportPoint(l.transform.position); at.AppendFormat(CultureInfo.InvariantCulture, "{0:0.0000} {1:0.0000} {2:0.0} {3:0.00} {4:0.00} {5:0.00}\n", p.x, 1 - p.y, p.z, l.color.r, l.color.g, l.color.b); }
        File.WriteAllText($"{dir}/{name}_luz.txt", at.ToString()); Object.DestroyImmediate(root); return name + " " + size;
    }
    static bool Dark(Texture2D t) { var p = t.GetPixels32(); long n = 0; for (int i = 0; i < p.Length; i += 97) n += p[i].r + p[i].g + p[i].b; return n < p.Length / 97 * 20L; }
    const float TrackYaw = 0;
}
