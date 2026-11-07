// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Launcher.Services
{
    /// <summary>
    /// The engine's own JSON reader and writer. System.Web's JavaScriptSerializer cannot be referenced from the
    /// dotnet-SDK net48 build (MC1000 in the XAML compiler) and the engine carries no NuGet packages, so this is the
    /// one parser: it reads the whole definition (2.0), the content of a secondary window, and anything a script hands
    /// over as objects. Objects become case-insensitive Dictionary&lt;string,object&gt;, arrays List&lt;object&gt;,
    /// numbers double, and malformed input throws a FormatException that names the position - never an
    /// IndexOutOfRange from reading past the end.
    /// </summary>
    public static class MiniJson
    {
        private const int MaxDepth = 64;                       // runaway nesting, or a hostile file
        public const int MaxLength = 10 * 1024 * 1024;         // the same cap SecurityValidator puts on a definition file

        public static object Parse(string s)
        {
            if (s == null) throw new ArgumentNullException("s");
            if (s.Length > MaxLength) throw new FormatException("JSON is " + s.Length + " characters; the limit is " + MaxLength + ".");
            int i = 0;
            if (s.Length > 0 && s[0] == '﻿') i = 1;       // a BOM, tolerated
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON is empty.");
            var v = Val(s, ref i, 0);
            Ws(s, ref i);
            if (i < s.Length) throw new FormatException("Unexpected text after the JSON value at position " + i + ".");
            return v;
        }

        private static char At(string s, int i)
        {
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON at position " + i + ".");
            return s[i];
        }

        private static object Val(string s, ref int i, int depth)
        {
            if (depth > MaxDepth) throw new FormatException("JSON nesting deeper than " + MaxDepth + " at position " + i + ".");
            Ws(s, ref i);
            char c = At(s, i);
            if (c == '{') return Obj(s, ref i, depth);
            if (c == '[') return Arr(s, ref i, depth);
            if (c == '"') return Str(s, ref i);
            if (Literal(s, ref i, "true")) return true;
            if (Literal(s, ref i, "false")) return false;
            if (Literal(s, ref i, "null")) return null;
            if (c == '-' || (c >= '0' && c <= '9')) return Num(s, ref i);
            throw new FormatException("Unexpected character '" + c + "' at position " + i + ".");
        }

        private static bool Literal(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        private static Dictionary<string, object> Obj(string s, ref int i, int depth)
        {
            var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            i++; Ws(s, ref i);
            if (At(s, i) == '}') { i++; return d; }
            while (true)
            {
                Ws(s, ref i);
                if (At(s, i) != '"') throw new FormatException("Expected a quoted key at position " + i + ".");
                string k = Str(s, ref i);
                Ws(s, ref i);
                if (At(s, i) != ':') throw new FormatException("Expected ':' after key '" + k + "' at position " + i + ".");
                i++;
                d[k] = Val(s, ref i, depth + 1);
                Ws(s, ref i);
                char c = At(s, i);
                if (c == ',') { i++; continue; }
                if (c == '}') { i++; break; }
                throw new FormatException("Expected ',' or '}' at position " + i + ".");
            }
            return d;
        }

        private static List<object> Arr(string s, ref int i, int depth)
        {
            var a = new List<object>();
            i++; Ws(s, ref i);
            if (At(s, i) == ']') { i++; return a; }
            while (true)
            {
                a.Add(Val(s, ref i, depth + 1));
                Ws(s, ref i);
                char c = At(s, i);
                if (c == ',') { i++; continue; }
                if (c == ']') { i++; break; }
                throw new FormatException("Expected ',' or ']' at position " + i + ".");
            }
            return a;
        }

        private static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;
            while (At(s, i) != '"')
            {
                char c = s[i++];
                if (c == '\\')
                {
                    char e = At(s, i); i++;
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw new FormatException("Truncated \\u escape at position " + i + ".");
                            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            i++;
            return sb.ToString();
        }

        private static object Num(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "-+.eE0123456789".IndexOf(s[i]) >= 0) i++;
            double d;
            if (i == start || !double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                throw new FormatException("Not a number at position " + start + ".");
            return d;
        }

        private static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        // ── writing ──────────────────────────────────────────────────────────────────

        /// <summary>Dictionaries, lists, strings, numbers, booleans, dates (ISO 8601) and null; anything else as its
        /// string form. Keys are written as they are.</summary>
        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, 0);
            return sb.ToString();
        }

        private static void Write(StringBuilder sb, object v, int depth)
        {
            if (depth > MaxDepth) throw new InvalidOperationException("Object graph nested deeper than " + MaxDepth + ".");
            if (v == null) { sb.Append("null"); return; }
            if (v is string) { Quote(sb, (string)v); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is DateTime) { Quote(sb, ((DateTime)v).ToString("o", CultureInfo.InvariantCulture)); return; }
            if (v is IDictionary)
            {
                sb.Append('{'); bool first = true;
                foreach (DictionaryEntry e in (IDictionary)v)
                {
                    if (!first) sb.Append(','); first = false;
                    Quote(sb, e.Key == null ? "" : e.Key.ToString()); sb.Append(':'); Write(sb, e.Value, depth + 1);
                }
                sb.Append('}'); return;
            }
            if (v is IEnumerable)
            {
                sb.Append('['); bool first = true;
                foreach (var item in (IEnumerable)v) { if (!first) sb.Append(','); first = false; Write(sb, item, depth + 1); }
                sb.Append(']'); return;
            }
            if (v is IConvertible && !(v is Enum))
            {
                var code = Convert.GetTypeCode(v);
                if (code >= TypeCode.SByte && code <= TypeCode.Decimal)
                {
                    sb.Append(Convert.ToDouble(v, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture)); return;
                }
            }
            Quote(sb, v.ToString());
        }

        private static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
