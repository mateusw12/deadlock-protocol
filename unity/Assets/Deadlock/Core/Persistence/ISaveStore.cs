using System;

namespace Deadlock.Core
{
    /// <summary>Onde ficam os textos gravados. Read devolve nulo quando não há nada; os dois podem lançar exceção.</summary>
    public interface ISaveStore { string Read(string key); void Write(string key, string json); }

    /// <summary>Disco cheio, arquivo travado ou pasta sem permissão nunca derrubam o jogo.</summary>
    internal static class Storage
    {
        public static string Read(ISaveStore store, string key) { try { return store?.Read(key); } catch (Exception) { return null; } }
        public static bool Write(ISaveStore store, string key, string json)
        {
            if (store == null) return false;
            try { store.Write(key, json); return true; } catch (Exception) { return false; }
        }
    }
}
