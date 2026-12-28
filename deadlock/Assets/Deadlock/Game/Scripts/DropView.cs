using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Characters;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Armas no chão: o modelo leve dos personagens, deitado, com uma queda curta. Os objetos sem acessório são reaproveitados.</summary>
    public sealed class DropView : MonoBehaviour
    {
        private const float Gravity = 9.8f;
        private sealed class Shown { public Transform T; public WeaponId Id; public bool Plain; public float Lift, Height, Speed; public bool Seen; }

        private Simulation _sim; private readonly Dictionary<int, Shown> _live = new Dictionary<int, Shown>(); private readonly Dictionary<WeaponId, Stack<Shown>> _spare = new Dictionary<WeaponId, Stack<Shown>>(); private readonly List<int> _gone = new List<int>();

        public static DropView Create(Transform parent, Simulation sim) { var go = new GameObject("Armas no chão"); go.transform.SetParent(parent, false); var v = go.AddComponent<DropView>(); v._sim = sim; return v; }

        /// <summary>Deitada de lado; o modelo vem no sistema do glTFast, como na mão dos personagens.</summary>
        private static readonly Quaternion Lying = Quaternion.Euler(0, 0, 90) * new Quaternion(0, 1, 0, 0);

        private Shown Take(WeaponId id, AttachmentId[] kit)
        {
            bool plain = kit == null || kit.Length == 0; if (plain && _spare.TryGetValue(id, out var s) && s.Count > 0) { var old = s.Pop(); old.T.gameObject.SetActive(true); return old; }
            var prefab = ArtLibrary.WeaponWorld(Names.Of(id)); if (prefab == null) return null;
            var root = new GameObject(prefab.name).transform; root.SetParent(transform, false);
            var model = Instantiate(prefab, root).transform; GunParts.Fit(model.gameObject, id, kit); model.SetLocalPositionAndRotation(Vector3.zero, Lying);
            // Quanto subir para o lado de baixo encostar no chão.
            float low = 0; var at = root.position.y; foreach (var r in model.GetComponentsInChildren<Renderer>()) low = Mathf.Min(low, r.bounds.min.y - at);
            return new Shown { T = root, Id = id, Plain = plain, Lift = -low };
        }

        public void Tick(float dt)
        {
            foreach (var kv in _live) kv.Value.Seen = false;
            var items = _sim.Drops.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var g = items[i];
                if (!_live.TryGetValue(g.Uid, out var s))
                {
                    s = Take(g.Def.Id, g.Def.Kit); if (s == null) continue; _live[g.Uid] = s;
                    s.Height = Mathf.Max(0, g.From - g.P.Y); s.Speed = 0; s.T.SetPositionAndRotation(Map.P(g.P) + Vector3.up * (s.Lift + s.Height), Quaternion.Euler(0, Map.Yaw(g.Yaw) + g.Uid * 67 % 90 - 45, 0));
                }
                s.Seen = true;
                if (s.Height > 0) { s.Speed += Gravity * dt; s.Height = Mathf.Max(0, s.Height - s.Speed * dt); }
                s.T.position = Map.P(g.P) + Vector3.up * (s.Lift + s.Height);
            }
            _gone.Clear(); foreach (var kv in _live) if (!kv.Value.Seen) _gone.Add(kv.Key);
            foreach (int id in _gone) { var s = _live[id]; _live.Remove(id); if (!s.Plain) { Destroy(s.T.gameObject); continue; } s.T.gameObject.SetActive(false); if (!_spare.TryGetValue(s.Id, out var pool)) _spare[s.Id] = pool = new Stack<Shown>(); pool.Push(s); }
        }
    }
}
