using System;
using System.IO;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Opções e última partida em arquivos JSON, um por chave. Grava em um temporário e troca: queda no meio não estraga o que havia.</summary>
    public sealed class DiskStore : ISaveStore
    {
        private readonly string _folder;
        public DiskStore(string folder) => _folder = folder;
        private string PathOf(string key) { foreach (char c in Path.GetInvalidFileNameChars()) key = key.Replace(c, '_'); return Path.Combine(_folder, key + ".json"); }

        public string Read(string key) { string p = PathOf(key); return File.Exists(p) ? File.ReadAllText(p) : null; }
        public void Write(string key, string json)
        {
            try { Directory.CreateDirectory(_folder); string p = PathOf(key), t = p + ".tmp"; File.WriteAllText(t, json); if (File.Exists(p)) File.Replace(t, p, null); else File.Move(t, p); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("Não gravou " + key + ": " + e.Message); throw; }
        }
    }
}
