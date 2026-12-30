using System.Collections.Generic;
using Deadlock.Core;
using Deadlock.Render;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// Reflexo por sala: acha os maiores interiores da fase, fotografa cada um uma vez, no carregamento, e o piso liso e o metal dali refletem a sala em vez do céu.
    /// Fora das salas vale a sonda do céu (Weather). A luz do ponto entra no shader (Reflect.hlsl), então clima e canto escuro não pedem foto nova.
    /// </summary>
    internal sealed class Mirrors : MonoBehaviour
    {
        /// <summary>Malha da procura, m; quanto a caixa passa da parede e em quanto ela some depois disso.</summary>
        private const float Grid = 2.5f, Pad = 0.28f, Fade = 0.16f;
        // 64 px: com 128 o atlas do URP ia a 32 MB no Alto, e nos pisos do jogo, foscos, a foto sai igual.
        private const int Side = 64;

        private struct Spot { public Vector3 At, Min, Max; public float Worth; }
        private sealed class Room { public ReflectionProbe Probe; public bool Shot; public int Id = -1; public int[] Lamps; public float[] Power; public float Full; }

        private readonly List<Room> _rooms = new List<Room>(); private Stage _stage; private int _wait = -1, _quiet; private RenderPipelineAsset _pipe;

        public static Mirrors Create(Stage stage)
        {
            var go = new GameObject("Reflexos"); go.transform.SetParent(stage.transform, false); var m = go.AddComponent<Mirrors>(); m._stage = stage; int most = 0; foreach (var t in TierDef.All) most = Mathf.Max(most, t.Rooms);
            foreach (var s in Pick(Search(stage), most)) m.Add(s); return m;
        }

        private static int Allowed => RenderQuality.Reflections ? RenderQuality.Tier.Rooms : 0;
        /// <summary>Todas as salas do nível atual já têm foto.</summary>
        public bool Done { get { for (int i = 0; i < _rooms.Count && i < Allowed; i++) if (!_rooms[i].Shot) return false; return true; } }

        private void Add(Spot s)
        {
            var go = new GameObject("Sala " + _rooms.Count); go.transform.SetParent(transform, false); go.transform.position = s.At; var p = go.AddComponent<ReflectionProbe>(); p.enabled = false;
            p.mode = ReflectionProbeMode.Realtime; p.refreshMode = ReflectionProbeRefreshMode.ViaScripting; p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; p.clearFlags = ReflectionProbeClearFlags.Skybox; p.cullingMask = Stage.Solid; p.resolution = Side; p.hdr = true;
            p.importance = 1; p.boxProjection = true; p.nearClipPlane = 0.1f; p.farClipPlane = 80; p.shadowDistance = 30; p.blendDistance = Fade; var pad = new Vector3(Pad, Pad, Pad); p.center = (s.Min + s.Max) / 2 - s.At; p.size = s.Max - s.Min + pad * 2;
            var r = new Room { Probe = p }; var box = new Bounds((s.Min + s.Max) / 2, s.Max - s.Min + pad * 4); var on = new List<int>(); var power = new List<float>();
            for (int i = 0; i < _stage.Lamps.Length; i++) if (box.Contains(_stage.Lamps[i].transform.position)) { on.Add(i); power.Add(_stage.Lamps[i].intensity); r.Full += _stage.Lamps[i].intensity; }
            r.Lamps = on.ToArray(); r.Power = power.ToArray(); _rooms.Add(r);
        }

        // Uma sala por quadro. O nível gráfico pode subir no meio da partida: as que faltam são fotografadas aí, mas só depois de a troca assentar.
        // Foto pedida no quadro em que o URP e o GPU Resident Drawer são recriados disputa a placa com a troca. LateUpdate: a troca vem de menu ou Update e já é vista aqui.
        private void LateUpdate()
        {
            int n = Allowed; var pipe = GraphicsSettings.currentRenderPipeline;
            if (!ReferenceEquals(pipe, _pipe)) { _quiet = _pipe is null ? 2 : 10; _pipe = pipe; _wait = -1; } // a foto que estava no meio é refeita
            for (int i = 0; i < _rooms.Count; i++) if (_rooms[i].Probe.enabled != (i < n)) _rooms[i].Probe.enabled = i < n;
            if (_quiet > 0) { _quiet--; return; }
            if (_wait >= 0) { var w = _rooms[_wait]; if (w.Probe.enabled && !w.Probe.IsFinishedRendering(w.Id)) return; w.Shot = w.Probe.enabled; _wait = -1; }
            for (int i = 0; i < _rooms.Count && i < n; i++) if (!_rooms[i].Shot) { _rooms[i].Id = _rooms[i].Probe.RenderProbe(); _wait = i; return; }
        }

        /// <summary>Fase trocada ou saída do jogo no meio das fotos: cancela a pendente e solta a textura das sondas já, sem esperar o Destroy.</summary>
        private void OnDisable() { _wait = -1; foreach (var r in _rooms) { r.Shot = false; if (r.Probe != null) r.Probe.enabled = false; } }

        /// <summary>Lâmpada apagada a tiro: o reflexo da sala perde a parte dela, sem foto nova.</summary>
        public void Dim()
        {
            foreach (var r in _rooms) { if (r.Full <= 0) continue; float on = 0; for (int i = 0; i < r.Lamps.Length; i++) if (_stage.Lamps[r.Lamps[i]].enabled) on += r.Power[i]; float k = Mathf.Lerp(0.2f, 1, on / r.Full); if (Mathf.Abs(r.Probe.intensity - k) > 0.02f) r.Probe.intensity = k; }
        }

        // ---------------------------------------------------------------- procura

        private static readonly RaycastHit[] Hits = new RaycastHit[32];
        private static readonly IComparer<RaycastHit> ByFar = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        /// <summary>Pontos de piso com teto e quatro paredes à volta, cada um com a caixa da sala que se vê dele.</summary>
        private static List<Spot> Search(Stage stage)
        {
            var l = new List<Spot>(); Vector3 a = stage.Bounds.min, b = stage.Bounds.max; float top = b.y + 1;
            for (float x = a.x + Grid / 2; x < b.x; x += Grid) for (float z = a.z + Grid / 2; z < b.z; z += Grid)
            {
                int n = Physics.RaycastNonAlloc(new Vector3(x, top, z), Vector3.down, Hits, top - a.y + 1, Stage.Solid); System.Array.Sort(Hits, 0, n, ByFar);
                for (int i = 1; i < n; i++)
                {
                    var h = Hits[i]; if (h.normal.y < 0.99f || Hits[i - 1].point.y > h.point.y + 16 || Hits[i - 1].point.y < h.point.y + 2 || !(h.collider is BoxCollider c) || c.size.x * c.size.z < 5) continue;
                    float y = h.point.y; if (!Physics.Raycast(new Vector3(x, y + 0.1f, z), Vector3.up, out var roof, 16, Stage.Solid) || roof.distance < 1.9f) continue;
                    // Acima do móvel e da verga da porta, para o raio parar na parede.
                    var eye = new Vector3(x, y + Mathf.Clamp(roof.distance - 0.4f, 1.7f, 4.5f), z); if (!Reach(eye, Vector3.right, out float x1) || !Reach(eye, Vector3.left, out float x0) || !Reach(eye, Vector3.forward, out float z1) || !Reach(eye, Vector3.back, out float z0) || x0 + x1 < 2.4f || z0 + z1 < 2.4f) continue;
                    var s = new Spot { At = new Vector3(x, y, z), Min = new Vector3(x - x0, y, z - z0), Max = new Vector3(x + x1, y + 0.1f + roof.distance, z + z1), Worth = 1 };
                    l.Add(s);
                }
            }
            return l;
        }

        /// <summary>Distância até a parede: a do meio entre três raios paralelos, para coluna e fresta não valerem. Falso se o lado é aberto.</summary>
        private static bool Reach(Vector3 eye, Vector3 d, out float far)
        {
            var side = new Vector3(d.z, 0, d.x) * 0.8f; far = 0; float A(float k) => Physics.Raycast(eye + side * k, d, out var h, 32, Stage.Solid) ? h.distance : 1e3f; float p = A(-1), q = A(0), r = A(1);
            far = Mathf.Max(Mathf.Min(p, q), Mathf.Min(Mathf.Max(p, q), r)); return far < 33;
        }

        /// <summary>As caixas que mais cobrem piso ainda sem sala, da maior para a menor.</summary>
        private static List<Spot> Pick(List<Spot> all, int most)
        {
            var done = new List<Spot>(); int n = all.Count; var gain = new float[n]; var free = new bool[n]; for (int i = 0; i < n; i++) free[i] = true;
            bool In(in Spot room, Vector3 p) => p.x > room.Min.x && p.x < room.Max.x && p.z > room.Min.z && p.z < room.Max.z && Mathf.Abs(p.y - room.Min.y) < 0.6f;
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) if (In(all[i], all[k].At)) gain[i] += all[k].Worth;
            while (done.Count < most)
            {
                int best = -1; for (int i = 0; i < n; i++) if (gain[i] >= 3 && (best < 0 || gain[i] > gain[best])) best = i; if (best < 0) break;
                var s = all[best]; var mid = (s.Min + s.Max) / 2; float near = 1e9f; var at = s.At;
                for (int k = 0; k < n; k++)
                {
                    if (!In(s, all[k].At)) continue; if (free[k]) { free[k] = false; for (int i = 0; i < n; i++) if (In(all[i], all[k].At)) gain[i] -= all[k].Worth; }
                    var eye = all[k].At + Vector3.up * Mathf.Min(1.7f, (s.Max.y - s.Min.y) * 0.5f); float d = (new Vector3(mid.x, eye.y, mid.z) - eye).sqrMagnitude; if (d < near && !Physics.CheckSphere(eye, 0.3f, Stage.Solid)) { near = d; at = eye; }
                }
                if (near > 1e8f) at = s.At + Vector3.up * Mathf.Min(2.2f, (s.Max.y - s.Min.y) * 0.7f); s.At = at; done.Add(s);
            }
            Join(done); return done;
        }

        /// <summary>Duas salas ligadas por uma passagem: as caixas crescem uma para dentro da outra até se cruzarem em 1,5 m, para o reflexo passar aos poucos (Reflect.hlsl) e não numa linha.</summary>
        private static void Join(List<Spot> l)
        {
            for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++) for (int k = 0; k < 3; k += 2)
            {
                Spot a = l[i], b = l[j]; int o = 2 - k; float cross = Mathf.Min(a.Max[k], b.Max[k]) - Mathf.Max(a.Min[k], b.Min[k]), grow = 0.75f - Pad - cross / 2, from = Mathf.Max(a.Min[o], b.Min[o]), to = Mathf.Min(a.Max[o], b.Max[o]), y = Mathf.Max(a.Min.y, b.Min.y) + 1.2f;
                if (cross < -0.6f || grow < 0.05f || to - from < 1 || Mathf.Min(a.Max.y, b.Max.y) < y + 0.6f) continue;
                bool first = a.Max[k] < b.Max[k], open = false; float mid = first ? (a.Max[k] + b.Min[k]) / 2 : (b.Max[k] + a.Min[k]) / 2; var p = new Vector3(0, y, 0); var q = p; p[k] = mid - 0.8f; q[k] = mid + 0.8f;
                for (float t = from + 0.3f; t < to && !open; t += 0.4f) { p[o] = q[o] = t; open = !Physics.Linecast(p, q, Stage.Solid) && !Physics.Linecast(q, p, Stage.Solid); }
                if (!open) continue; if (first) { a.Max[k] += grow; b.Min[k] -= grow; } else { b.Max[k] += grow; a.Min[k] -= grow; } l[i] = a; l[j] = b;
            }
        }
    }
}
