using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SignatureDumper
{
    internal static class SignatureFormatter
    {
        private static readonly HashSet<char> InvalidFileNameCharSet = BuildInvalidFileNameCharSet();

        private static HashSet<char> BuildInvalidFileNameCharSet()
        {
            var set = new HashSet<char>(System.IO.Path.GetInvalidFileNameChars());
            foreach (char extra in new[] { '<', '>', ':', '*', '?', '"', '|', '/', '\\' })
            {
                set.Add(extra);
            }
            return set;
        }

        internal static string FormatParameter(ParameterInfo p)
        {
            string prefix = "";
            if (p.ParameterType.IsByRef)
            {
                if (p.IsOut && !p.IsIn) prefix = "out ";
                else if (p.IsIn && !p.IsOut) prefix = "in ";
                else prefix = "ref ";
            }
            else if (p.IsOut)
            {
                prefix = "[Out] ";
            }
            else
            {
                try
                {
                    if (p.GetCustomAttributes(typeof(ParamArrayAttribute), false).Any()) prefix = "params ";
                }
                catch { }
            }

            string typeName = GetTypeName(p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType);
            string def = "";

            try
            {
                if (p.HasDefaultValue)
                {
                    object rawDefault = p.DefaultValue;
                    if (!(rawDefault is DBNull) && !(rawDefault is Missing))
                    {
                        def = $" = {FormatLiteralValue(rawDefault)}";
                    }
                }
            }
            catch { }

            return $"{prefix}{typeName} {p.Name}{def}";
        }

        internal static string FormatLiteralValue(object value)
        {
            if (value == null) return "null";
            if (value is string s) return $"\"{EscapeStringLiteral(s)}\"";
            if (value is char c) return $"'{EscapeCharLiteral(c)}'";
            if (value is bool b) return b ? "true" : "false";
            if (value is float f)
            {
                if (float.IsNaN(f)) return "float.NaN";
                if (float.IsPositiveInfinity(f)) return "float.PositiveInfinity";
                if (float.IsNegativeInfinity(f)) return "float.NegativeInfinity";
                return f.ToString(CultureInfo.InvariantCulture) + "f";
            }
            if (value is double d)
            {
                if (double.IsNaN(d)) return "double.NaN";
                if (double.IsPositiveInfinity(d)) return "double.PositiveInfinity";
                if (double.IsNegativeInfinity(d)) return "double.NegativeInfinity";
                return d.ToString(CultureInfo.InvariantCulture);
            }
            if (value is IFormattable formattable) return formattable.ToString(null, CultureInfo.InvariantCulture);
            return value.ToString();
        }

        private static string EscapeCharLiteral(char c)
        {
            switch (c)
            {
                case '\\': return "\\\\";
                case '\'': return "\\'";
                case '\0': return "\\0";
                case '\n': return "\\n";
                case '\r': return "\\r";
                case '\t': return "\\t";
                default: return char.IsControl(c) ? $"\\u{(int)c:X4}" : c.ToString();
            }
        }

        private static string EscapeStringLiteral(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\0': sb.Append("\\0"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (char.IsControl(c)) sb.Append($"\\u{(int)c:X4}");
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        internal static string GetFieldModifiers(FieldInfo f)
        {
            string access = f.IsPublic ? "public"
                : (f.IsPrivate ? "private"
                : (f.IsFamily ? "protected"
                : (f.IsFamilyOrAssembly ? "protected internal"
                : (f.IsFamilyAndAssembly ? "private protected"
                : "internal"))));
            if (f.IsLiteral) return $"{access} const";
            if (f.IsStatic && f.IsInitOnly) return $"{access} static readonly";
            if (f.IsStatic) return $"{access} static";
            if (f.IsInitOnly) return $"{access} readonly";
            return access;
        }

        internal static string GetFileBaseName(Type type)
        {
            if (type.DeclaringType == null) return type.Name;

            var parts = new Stack<string>();
            for (Type cur = type; cur != null; cur = cur.DeclaringType)
            {
                parts.Push(cur.Name);
            }
            return string.Join(".", parts);
        }

        internal static string PickBroaderAccess(string first, string second)
        {
            if (string.IsNullOrEmpty(first)) return string.IsNullOrEmpty(second) ? "public" : second;
            if (string.IsNullOrEmpty(second)) return first;
            return AccessRank(first) >= AccessRank(second) ? first : second;
        }

        private static int AccessRank(string access)
        {
            switch (access)
            {
                case "public": return 5;
                case "protected internal": return 4;
                case "internal": return 3;
                case "protected": return 2;
                case "private protected": return 1;
                default: return 0;
            }
        }

        internal static string GetMethodAccess(MethodBase m)
        {
            if (m.IsPublic) return "public";
            if (m.IsPrivate) return "private";
            if (m.IsFamily) return "protected";
            if (m.IsAssembly) return "internal";
            if (m.IsFamilyOrAssembly) return "protected internal";
            if (m.IsFamilyAndAssembly) return "private protected";
            return "internal";
        }

        internal static string GetMethodModifiers(MethodBase m)
        {
            var parts = new List<string>();
            if (m.IsStatic) parts.Add("static");
            if (m.IsAbstract) parts.Add("abstract");
            else if (m.IsVirtual && !m.IsFinal) parts.Add("virtual");
            return parts.Count > 0 ? " " + string.Join(" ", parts) : "";
        }

        internal static string GetTypeName(Type t)
        {
            if (t == null) return "void";
            if (t == typeof(void)) return "void";
            if (t.IsByRef) return GetTypeName(t.GetElementType());
            if (t.IsPointer) return GetTypeName(t.GetElementType()) + "*";

            // 중첩·혼합 배열(int[][,] 등)은 바깥 차수부터 대괄호가 붙어야 올바른 C# 표기입니다.
            if (t.IsArray)
            {
                var brackets = new List<string>();
                Type elem = t;
                while (elem != null && elem.IsArray)
                {
                    brackets.Add($"[{new string(',', elem.GetArrayRank() - 1)}]");
                    elem = elem.GetElementType();
                }
                return GetTypeName(elem) + string.Concat(brackets);
            }

            if (t.IsGenericParameter) return t.Name;

            if (Nullable.GetUnderlyingType(t) is Type underlying)
            {
                return $"{GetTypeName(underlying)}?";
            }
            if (t == typeof(int)) return "int";
            if (t == typeof(long)) return "long";
            if (t == typeof(short)) return "short";
            if (t == typeof(byte)) return "byte";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(float)) return "float";
            if (t == typeof(double)) return "double";
            if (t == typeof(string)) return "string";
            if (t == typeof(object)) return "object";

            if (t.IsNested && t.DeclaringType != null)
            {
                return FormatNestedTypeName(t);
            }

            if (t.IsGenericType)
            {
                string genericName = t.Name.Split('`')[0];
                var typeArgs = string.Join(", ", t.GetGenericArguments().Select(GetTypeName));
                return $"{genericName}<{typeArgs}>";
            }

            return t.Name;
        }

        private static string FormatNestedTypeName(Type t)
        {
            var chain = new Stack<Type>();
            for (Type cur = t; cur != null; cur = cur.DeclaringType)
            {
                chain.Push(cur);
            }

            Type[] allArgs = t.IsGenericType ? t.GetGenericArguments() : Type.EmptyTypes;
            int argOffset = 0;
            var parts = new List<string>(chain.Count);

            while (chain.Count > 0)
            {
                Type part = chain.Pop();
                int backtickIdx = part.Name.IndexOf('`');
                if (backtickIdx >= 0 && int.TryParse(part.Name.Substring(backtickIdx + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int arity) && arity > 0)
                {
                    string baseName = part.Name.Substring(0, backtickIdx);
                    int take = Math.Min(arity, Math.Max(0, allArgs.Length - argOffset));
                    if (take > 0)
                    {
                        var slice = new string[take];
                        for (int i = 0; i < take; i++)
                        {
                            slice[i] = GetTypeName(allArgs[argOffset + i]);
                        }
                        argOffset += take;
                        parts.Add($"{baseName}<{string.Join(", ", slice)}>");
                    }
                    else
                    {
                        parts.Add(baseName);
                    }
                }
                else
                {
                    parts.Add(part.Name);
                }
            }

            return string.Join(".", parts);
        }

        internal static string SanitizeFileName(string fileName)
        {
            var sb = new StringBuilder(fileName.Length);
            foreach (char c in fileName)
            {
                sb.Append(InvalidFileNameCharSet.Contains(c) ? '_' : c);
            }
            return sb.ToString();
        }
    }
}
