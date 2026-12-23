using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Deadlock.Core
{
    /// <summary>Objeto lido de um JSON. As leituras conferem o tipo e nunca falham.</summary>
    public sealed class JsonObject : Dictionary<string, object>
    {
        public JsonObject() : base(StringComparer.Ordinal) { }
        private object At(string key) => TryGetValue(key, out var v) ? v : null;
        public string Text(string key) => At(key) as string;
        public JsonObject Obj(string key) => At(key) as JsonObject;
        public List<object> List(string key) => At(key) as List<object>;
        public bool Is(string key) => At(key) is bool b && b;
        public bool Bool(string key, out bool value) { bool ok = At(key) is bool; value = ok && (bool)At(key); return ok; }
        /// <summary>Só número finito.</summary>
        public bool Number(string key, out double value) { value = 0; if (!(At(key) is double d) || double.IsNaN(d) || double.IsInfinity(d)) return false; value = d; return true; }
    }

    /// <summary>JSON mínimo: JsonObject, List&lt;object&gt;, string, double, bool e nulo.</summary>
    public static class Json
    {
        private const int MaxDepth = 64;

        /// <summary>Falso quando o texto não é um JSON inteiro e válido.</summary>
        public static bool TryParse(string text, out object value)
        {
            value = null;
            if (string.IsNullOrEmpty(text)) return false;
            var r = new Reader { S = text };
            if (!r.Value(out var v, 0)) return false;
            r.Space();
            if (r.I != text.Length) return false;
            value = v;
            return true;
        }
        /// <summary>Nulo quando o texto está corrompido ou não é um objeto.</summary>
        public static JsonObject ParseObject(string text) => TryParse(text, out var v) ? v as JsonObject : null;

        private struct Reader
        {
            public string S; public int I;

            public void Space() { while (I < S.Length && (S[I] == ' ' || S[I] == '\t' || S[I] == '\n' || S[I] == '\r')) I++; }
            private bool Eat(char c) { Space(); if (I >= S.Length || S[I] != c) return false; I++; return true; }
            private bool Word(string w) { if (string.CompareOrdinal(S, I, w, 0, w.Length) != 0) return false; I += w.Length; return true; }

            public bool Value(out object v, int depth)
            {
                v = null;
                Space();
                if (I >= S.Length || depth > MaxDepth) return false;
                switch (S[I])
                {
                    case '{':
                        I++;
                        var o = new JsonObject();
                        v = o;
                        if (Eat('}')) return true;
                        do
                        {
                            Space();
                            if (!Text(out var key) || !Eat(':') || !Value(out var item, depth + 1)) return false;
                            o[key] = item;
                        } while (Eat(','));
                        return Eat('}');
                    case '[':
                        I++;
                        var list = new List<object>();
                        v = list;
                        if (Eat(']')) return true;
                        do { if (!Value(out var item, depth + 1)) return false; list.Add(item); } while (Eat(','));
                        return Eat(']');
                    case '"': { bool ok = Text(out var s); v = s; return ok; }
                    case 't': v = true; return Word("true");
                    case 'f': v = false; return Word("false");
                    case 'n': return Word("null");
                    default: return Number(out v);
                }
            }

            private int Digits() { int from = I; while (I < S.Length && S[I] >= '0' && S[I] <= '9') I++; return I - from; }

            private bool Number(out object v)
            {
                v = null;
                int from = I;
                if (S[I] == '-') I++;
                int first = I, n = Digits();
                if (n == 0 || (n > 1 && S[first] == '0')) return false;
                if (I < S.Length && S[I] == '.') { I++; if (Digits() == 0) return false; }
                if (I < S.Length && (S[I] == 'e' || S[I] == 'E'))
                {
                    I++;
                    if (I < S.Length && (S[I] == '+' || S[I] == '-')) I++;
                    if (Digits() == 0) return false;
                }
                // Fora do alcance do double: o .NET devolve infinito e o Mono recusa; os dois viram "não é número finito".
                v = double.TryParse(S.Substring(from, I - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : double.PositiveInfinity;
                return true;
            }

            private bool Text(out string text)
            {
                text = null;
                if (I >= S.Length || S[I] != '"') return false;
                I++;
                var b = new StringBuilder();
                while (I < S.Length)
                {
                    char c = S[I++];
                    if (c == '"') { text = b.ToString(); return true; }
                    if (c < ' ') return false;
                    if (c != '\\') { b.Append(c); continue; }
                    if (I >= S.Length) return false;
                    c = S[I++];
                    switch (c)
                    {
                        case '"': case '\\': case '/': b.Append(c); break;
                        case 'b': b.Append('\b'); break;
                        case 'f': b.Append('\f'); break;
                        case 'n': b.Append('\n'); break;
                        case 'r': b.Append('\r'); break;
                        case 't': b.Append('\t'); break;
                        case 'u':
                            if (I + 4 > S.Length || !ushort.TryParse(S.Substring(I, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort u)) return false;
                            b.Append((char)u); I += 4; break;
                        default: return false;
                    }
                }
                return false;
            }
        }

        /// <summary>Aceita JsonObject (ou outro dicionário de texto), listas, texto, números, bool e nulo.</summary>
        public static string Write(object value) { var b = new StringBuilder(); Put(b, value); return b.ToString(); }

        private static void Put(StringBuilder b, object v)
        {
            switch (v)
            {
                case null: b.Append("null"); break;
                case bool x: b.Append(x ? "true" : "false"); break;
                case string s: Quote(b, s); break;
                case int n: b.Append(n.ToString(CultureInfo.InvariantCulture)); break;
                case float f: b.Append(float.IsNaN(f) || float.IsInfinity(f) ? "null" : f.ToString("R", CultureInfo.InvariantCulture)); break;
                case double d: b.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("R", CultureInfo.InvariantCulture)); break;
                case IDictionary<string, object> o:
                {
                    char sep = '{';
                    foreach (var kv in o) { b.Append(sep); Quote(b, kv.Key); b.Append(':'); Put(b, kv.Value); sep = ','; }
                    b.Append(o.Count == 0 ? "{}" : "}");
                    break;
                }
                case IEnumerable list:
                {
                    b.Append('[');
                    bool any = false;
                    foreach (var x in list) { if (any) b.Append(','); Put(b, x); any = true; }
                    b.Append(']');
                    break;
                }
                default: throw new ArgumentException("Tipo sem JSON: " + v.GetType().Name);
            }
        }

        private static void Quote(StringBuilder b, string s)
        {
            b.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else b.Append(c);
            }
            b.Append('"');
        }
    }
}
