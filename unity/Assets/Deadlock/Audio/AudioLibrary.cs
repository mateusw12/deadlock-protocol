using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deadlock.Audio
{
    /// <summary>Um som: variações do mesmo id, sorteadas sem repetir a anterior.</summary>
    public sealed class SoundSet
    {
        private readonly AudioClip[] _clips;
        private int _last = -1;
        public readonly string Id;
        public SoundSet(string id, AudioClip[] clips) { Id = id; _clips = clips; }
        public int Count => _clips.Length;

        public AudioClip Next()
        {
            int n = _clips.Length;
            if (n == 0) return null;
            if (n == 1) return _clips[0];
            int i = UnityEngine.Random.Range(0, _last < 0 ? n : n - 1);
            if (_last >= 0 && i >= _last) i++;
            _last = i;
            return _clips[i];
        }
    }

    /// <summary>Índice dos clipes, montado pelo Editor em Audio/Resources/Audio/AudioLibrary.asset.</summary>
    public sealed class AudioLibrary : ScriptableObject
    {
        public const string ResourcePath = "Audio/AudioLibrary";

        [Serializable] public struct Entry { public string Id; public AudioClip[] Clips; }
        public Entry[] Entries = Array.Empty<Entry>();

        private Dictionary<string, SoundSet> _sets;

        /// <summary>Nulo (com um aviso) quando o id não existe.</summary>
        public SoundSet Get(string id)
        {
            if (_sets == null)
            {
                _sets = new Dictionary<string, SoundSet>(Entries.Length);
                foreach (var e in Entries) _sets[e.Id] = new SoundSet(e.Id, e.Clips);
            }
            if (_sets.TryGetValue(id, out var s)) return s;
            Debug.LogWarning($"Som ausente: {id}");
            _sets[id] = null;
            return null;
        }
    }
}
