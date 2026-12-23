using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Id em texto, igual ao da versão web, do save e do arquivo de arte: o nome do enum com a inicial minúscula. "None" não existe em texto.</summary>
    public static class Names
    {
        private static class Table<T> where T : struct, Enum
        {
            public static readonly Dictionary<T, string> Text = new Dictionary<T, string>();
            public static readonly Dictionary<string, T> Value = new Dictionary<string, T>(StringComparer.Ordinal);
            static Table()
            {
                foreach (T v in Enum.GetValues(typeof(T)))
                {
                    string s = v.ToString();
                    if (s == "None") continue;
                    s = char.ToLowerInvariant(s[0]) + s.Substring(1);
                    Text[v] = s; Value[s] = v;
                }
            }
        }

        /// <summary>Nulo para None.</summary>
        public static string Of<T>(T id) where T : struct, Enum => Table<T>.Text.TryGetValue(id, out var s) ? s : null;
        public static bool TryParse<T>(string text, out T id) where T : struct, Enum { id = default; return text != null && Table<T>.Value.TryGetValue(text, out id); }
    }
}
