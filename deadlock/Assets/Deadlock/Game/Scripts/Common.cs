using System;
using System.Collections.Generic;
using Deadlock.Characters;
using Deadlock.Core;
using Deadlock.UI;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>
    /// O que toda partida usa: modelos das armas, granadas e personagens, corpos já montados e as capas dos mapas. Lido uma vez na abertura e seguro até fechar o jogo,
    /// para o carregamento da partida cuidar só do mapa.
    /// </summary>
    public sealed class Common : MonoBehaviour
    {
        /// <summary>Corpos prontos por time já na abertura; partidas maiores completam a conta.</summary>
        private const int Ready = 5;

        public bool Done { get; private set; }
        private readonly List<ResourceRequest> _held = new List<ResourceRequest>();
        private readonly Dictionary<(SquadId, EnemyKind), Stack<CharacterRig>> _spare = new Dictionary<(SquadId, EnemyKind), Stack<CharacterRig>>();

        public static Common Create(Transform parent) { var go = new GameObject("Comum"); go.transform.SetParent(parent, false); return go.AddComponent<Common>(); }

        /// <summary>Um passo por quadro: fração pronta e a chave do texto do que está lendo.</summary>
        public IEnumerable<(float, string)> Load()
        {
            void Ask(string path) => _held.Add(Resources.LoadAsync<GameObject>(path)); void Look(string path) => _held.Add(Resources.LoadAsync<Texture2D>(path));
            foreach (var w in Weapons.All) { Ask("Art/WeaponsWorld/" + Names.Of(w.Id)); Ask("Art/Weapons/" + Names.Of(w.Id)); }
            foreach (var g in Grenades.All) Ask("Art/Items/grenades/" + Names.Of(g.Id)); Ask("Art/Items/gear/shield"); int arms = _held.Count;
            foreach (var squad in Squads.Ids) foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind))) Ask("Characters/" + CharacterRig.IdOf(squad, kind)); int bodies = _held.Count;
            foreach (var l in GameHost.I.Setup.Levels) Look("Game/Photos/" + l.Id + "_1");
            for (int i = 0; i < _held.Count; i++) while (!_held[i].isDone) yield return (0.7f * i / _held.Count, i < arms ? "boot.weapons" : i < bodies ? "boot.soldiers" : "boot.maps");
            float at = 0.7f; foreach (float k in Fill(Ready)) { at = 0.7f + 0.3f * k; yield return (at, "boot.soldiers"); }
            Done = true;
        }

        /// <summary>Completa `n` corpos por time na reserva, um por quadro. Conta só os que faltam.</summary>
        public IEnumerable<float> Fill(int n)
        {
            int made = 0, all = 0; foreach (var squad in Squads.Ids) all += Mathf.Max(0, n - Count((squad, EnemyKind.Scout)));
            foreach (var squad in Squads.Ids) { var k = (squad, EnemyKind.Scout); while (Count(k) < n) { var r = Make(k); if (r == null) break; Give(r, k); yield return ++made / (float)all; } }
        }
        private int Count((SquadId, EnemyKind) k) => _spare.TryGetValue(k, out var s) ? s.Count : 0;

        private CharacterRig Make((SquadId Squad, EnemyKind Kind) k) { var r = CharacterRig.Create(k.Squad, k.Kind, transform); if (r != null) r.Ground = Stage.Solid; return r; }

        public CharacterRig Take((SquadId, EnemyKind) k)
        {
            CharacterRig r; if (Count(k) > 0) { r = _spare[k].Pop(); r.gameObject.SetActive(true); r.Revive(); } else r = Make(k);
            if (r != null) r.SetShield(false); return r;
        }

        public void Give(CharacterRig r, (SquadId, EnemyKind) k)
        {
            if (r == null) return; r.Wear(null, k.Item2); r.gameObject.SetActive(false); if (!_spare.TryGetValue(k, out var s)) _spare[k] = s = new Stack<CharacterRig>(); s.Push(r);
        }
    }
}
