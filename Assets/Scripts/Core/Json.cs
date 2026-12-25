using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace XHeroS.Core
{
    /// <summary>Minimal JSON tree. Reading never throws: a missing or wrongly typed value gives the fallback.</summary>
    public sealed class Json
    {
        enum Kind { Null, Bool, Number, String, Array, Object }
        Kind kind;
        bool flag;
        double number;
        string text;
        List<Json> items;
        List<KeyValuePair<string, Json>> fields;

        public static readonly Json Missing = new Json();

        public static Json Obj() { return new Json { kind = Kind.Object, fields = new List<KeyValuePair<string, Json>>() }; }
        public static Json Arr() { return new Json { kind = Kind.Array, items = new List<Json>() }; }
        public static Json Of(string v) { return v == null ? new Json() : new Json { kind = Kind.String, text = v }; }
        public static Json Of(double v) { return new Json { kind = Kind.Number, number = v }; }
        public static Json Of(bool v) { return new Json { kind = Kind.Bool, flag = v }; }
        public static Json Of(IEnumerable<int> v) { var a = Arr(); foreach (var x in v) a.Add(Of(x)); return a; }
        public static Json Of(IEnumerable<string> v) { var a = Arr(); foreach (var x in v) a.Add(Of(x)); return a; }

        public Json Set(string key, Json v) { fields.Add(new KeyValuePair<string, Json>(key, v)); return this; }
        public Json Set(string key, double v) { return Set(key, Of(v)); }
        public Json Set(string key, string v) { return Set(key, Of(v)); }
        public Json Set(string key, bool v) { return Set(key, Of(v)); }
        public Json Add(Json v) { items.Add(v); return this; }

        public bool IsObject { get { return kind == Kind.Object; } }
        public bool IsArray { get { return kind == Kind.Array; } }
        public IReadOnlyList<Json> Items { get { return items ?? (IReadOnlyList<Json>)Array.Empty<Json>(); } }
        public IReadOnlyList<KeyValuePair<string, Json>> Fields { get { return fields ?? (IReadOnlyList<KeyValuePair<string, Json>>)Array.Empty<KeyValuePair<string, Json>>(); } }
        public Json this[string key]
        {
            get
            {
                if (fields != null) for (int i = 0; i < fields.Count; i++) if (fields[i].Key == key) return fields[i].Value;
                return Missing;
            }
        }
        public double Num(double fallback = 0) { return kind == Kind.Number && !double.IsNaN(number) && !double.IsInfinity(number) ? number : fallback; }
        public int Int(int fallback = 0)
        {
            double d = Num(fallback);
            return d >= int.MaxValue ? int.MaxValue : d <= int.MinValue ? int.MinValue : (int)d;
        }
        public long Long(long fallback = 0)
        {
            double d = Num(fallback);
            return d >= 9e15 ? 9000000000000000L : d <= -9e15 ? -9000000000000000L : (long)d;
        }
        public string Str(string fallback = null) { return kind == Kind.String ? text : fallback; }
        public bool Bool(bool fallback = false) { return kind == Kind.Bool ? flag : fallback; }

        public override string ToString() { var sb = new StringBuilder(); Write(sb); return sb.ToString(); }

        void Write(StringBuilder sb)
        {
            switch (kind)
            {
                case Kind.Null: sb.Append("null"); break;
                case Kind.Bool: sb.Append(flag ? "true" : "false"); break;
                case Kind.Number: sb.Append(number.ToString("R", CultureInfo.InvariantCulture)); break;
                case Kind.String: WriteString(sb, text); break;
                case Kind.Array:
                    sb.Append('[');
                    for (int i = 0; i < items.Count; i++) { if (i > 0) sb.Append(','); items[i].Write(sb); }
                    sb.Append(']');
                    break;
                default:
                    sb.Append('{');
                    for (int i = 0; i < fields.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        WriteString(sb, fields[i].Key); sb.Append(':'); fields[i].Value.Write(sb);
                    }
                    sb.Append('}');
                    break;
            }
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        /// <summary>False when the text is not valid JSON; result is then Missing.</summary>
        public static bool TryParse(string s, out Json result)
        {
            result = Missing;
            if (string.IsNullOrEmpty(s)) return false;
            int i = 0;
            if (s[0] == '\uFEFF') i = 1;
            if (!Read(s, ref i, 0, out var v)) return false;
            Skip(s, ref i);
            if (i != s.Length) return false;
            result = v;
            return true;
        }

        static void Skip(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }

        static bool Read(string s, ref int i, int depth, out Json v)
        {
            v = null;
            if (depth > 64) return false;
            Skip(s, ref i);
            if (i >= s.Length) return false;
            char c = s[i];
            if (c == '{')
            {
                v = Obj(); i++; Skip(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return true; }
                while (true)
                {
                    Skip(s, ref i);
                    if (!ReadString(s, ref i, out var key)) return false;
                    Skip(s, ref i);
                    if (i >= s.Length || s[i++] != ':') return false;
                    if (!Read(s, ref i, depth + 1, out var item)) return false;
                    v.Set(key, item); Skip(s, ref i);
                    if (i >= s.Length) return false;
                    char d = s[i++];
                    if (d == '}') return true;
                    if (d != ',') return false;
                }
            }
            if (c == '[')
            {
                v = Arr(); i++; Skip(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return true; }
                while (true)
                {
                    if (!Read(s, ref i, depth + 1, out var item)) return false;
                    v.Add(item); Skip(s, ref i);
                    if (i >= s.Length) return false;
                    char d = s[i++];
                    if (d == ']') return true;
                    if (d != ',') return false;
                }
            }
            if (c == '"') { if (!ReadString(s, ref i, out var str)) return false; v = Of(str); return true; }
            if (Word(s, ref i, "true")) { v = Of(true); return true; }
            if (Word(s, ref i, "false")) { v = Of(false); return true; }
            if (Word(s, ref i, "null")) { v = new Json(); return true; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == start || !double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) return false;
            v = Of(n);
            return true;
        }

        static bool Word(string s, ref int i, string w)
        {
            if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false;
            i += w.Length; return true;
        }

        static bool ReadString(string s, ref int i, out string v)
        {
            v = null;
            if (i >= s.Length || s[i] != '"') return false;
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') { v = sb.ToString(); return true; }
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) return false;
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code)) return false;
                        sb.Append((char)code); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            return false;
        }
    }
}
