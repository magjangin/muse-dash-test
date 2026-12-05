using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SignatureDumper
{
    public class TypeSignatureInfo
    {
        public string Namespace { get; set; }
        public string Name { get; set; }
        public string RawTypeName { get; set; }
        public string FullName { get; set; }
        public string Kind { get; set; } // class, struct, interface, enum, delegate
        public string AccessModifiers { get; set; }
        public string BaseType { get; set; }
        public List<string> Interfaces { get; set; } = new List<string>();
        public List<string> EnumMembers { get; set; } = new List<string>();
        public List<string> Fields { get; set; } = new List<string>();
        public List<string> Properties { get; set; } = new List<string>();
        public List<string> Events { get; set; } = new List<string>();
        public List<string> Constructors { get; set; } = new List<string>();
        public List<string> Methods { get; set; } = new List<string>();
    }

    public class SignatureDumperOptions
    {
        public string TargetAssemblyPath { get; set; }
        public string SearchDirectory { get; set; }
        public string OutputDirectory { get; set; } = AppDomain.CurrentDomain.BaseDirectory;
    }

    public class AssemblySignatureDumper
    {
        private readonly SignatureDumperOptions _options;

        public AssemblySignatureDumper(SignatureDumperOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public void Dump()
        {
            string assemblyPath = _options.TargetAssemblyPath;
            if (string.IsNullOrEmpty(assemblyPath) || !File.Exists(assemblyPath))
            {
                throw new FileNotFoundException($"Assembly not found: {assemblyPath}");
            }

            Console.WriteLine($"[SignatureDumper] Target Assembly: {assemblyPath}");
            string rawSearchDir = _options.SearchDirectory ?? Path.GetDirectoryName(assemblyPath);
            string searchDir = string.IsNullOrEmpty(rawSearchDir)
                ? rawSearchDir
                : Path.GetFullPath(rawSearchDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string melonLoaderRoot = string.IsNullOrEmpty(searchDir) ? null : Directory.GetParent(searchDir)?.FullName;

            ResolveEventHandler resolveHandler = (sender, args) =>
            {
                try
                {
                    var asmName = new AssemblyName(args.Name).Name + ".dll";
                    var candidatePaths = new List<string> { Path.Combine(searchDir, asmName) };

                    if (melonLoaderRoot != null)
                    {
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "net6", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "net472", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "net35", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "Dependencies", "SupportModules", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, asmName));
                    }

                    foreach (var path in candidatePaths)
                    {
                        if (File.Exists(path))
                        {
                            return Assembly.LoadFrom(path);
                        }
                    }
                }
                catch { }
                return null;
            };

            AppDomain.CurrentDomain.AssemblyResolve += resolveHandler;
            try
            {
                Assembly asm = Assembly.LoadFrom(assemblyPath);
                Type[] types;

                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                    Console.WriteLine($"[SignatureDumper] Warning: Loaded {types.Length} types with some unresolved dependencies.");
                    foreach (var loaderEx in ex.LoaderExceptions.Where(e => e != null).Select(e => e.Message).Distinct().Take(5))
                    {
                        Console.WriteLine($"[SignatureDumper]   LoaderException: {loaderEx}");
                    }
                }

                Console.WriteLine($"[SignatureDumper] Analyzing {types.Length} types...");

                List<TypeSignatureInfo> infos = new List<TypeSignatureInfo>(types.Length);

                foreach (var type in types.OrderBy(t => t.Namespace, StringComparer.Ordinal).ThenBy(t => t.Name, StringComparer.Ordinal))
                {
                    try
                    {
                        infos.Add(AnalyzeType(type));
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[SignatureDumper] Error analyzing type '{type.FullName}': {ex.Message}");
                    }
                }

                Directory.CreateDirectory(_options.OutputDirectory);
                WriteIndividualFiles(_options.OutputDirectory, infos);
                Console.WriteLine($"[SignatureDumper] Generated {infos.Count} individual C# files in folder: {_options.OutputDirectory}");
            }
            finally
            {
                AppDomain.CurrentDomain.AssemblyResolve -= resolveHandler;
            }
        }

        private TypeSignatureInfo AnalyzeType(Type type)
        {
            var info = new TypeSignatureInfo
            {
                Namespace = type.Namespace ?? "<global>",
                Name = SignatureFormatter.GetTypeName(type),
                RawTypeName = SignatureFormatter.GetFileBaseName(type),
                FullName = type.FullName ?? type.Name
            };

            if (type.IsPublic || type.IsNestedPublic) info.AccessModifiers = "public";
            else if (type.IsNestedPrivate) info.AccessModifiers = "private";
            else if (type.IsNestedFamily) info.AccessModifiers = "protected";
            else if (type.IsNestedAssembly || type.IsNotPublic) info.AccessModifiers = "internal";
            else if (type.IsNestedFamORAssem) info.AccessModifiers = "protected internal";
            else if (type.IsNestedFamANDAssem) info.AccessModifiers = "private protected";
            else info.AccessModifiers = "internal";

            if (type.IsEnum)
            {
                info.Kind = "enum";
                Type underlying = Enum.GetUnderlyingType(type);
                if (underlying != typeof(int))
                {
                    info.BaseType = SignatureFormatter.GetTypeName(underlying);
                }
                foreach (var name in Enum.GetNames(type))
                {
                    try
                    {
                        var val = Convert.ChangeType(Enum.Parse(type, name), underlying, CultureInfo.InvariantCulture);
                        info.EnumMembers.Add($"{name} = {Convert.ToString(val, CultureInfo.InvariantCulture)}");
                    }
                    catch
                    {
                        info.EnumMembers.Add(name);
                    }
                }
                return info;
            }

            if (type.IsInterface) info.Kind = "interface";
            else if (typeof(Delegate).IsAssignableFrom(type) && type != typeof(Delegate) && type != typeof(MulticastDelegate)) info.Kind = "delegate";
            else if (type.IsValueType) info.Kind = "struct";
            else info.Kind = "class";

            if (type.IsAbstract && type.IsSealed) info.AccessModifiers += " static";
            else if (type.IsAbstract && !type.IsInterface) info.AccessModifiers += " abstract";
            else if (type.IsSealed && !type.IsValueType && info.Kind != "delegate") info.AccessModifiers += " sealed";

            if (info.Kind != "delegate" && type.BaseType != null && type.BaseType != typeof(object) && type.BaseType != typeof(ValueType))
            {
                info.BaseType = SignatureFormatter.GetTypeName(type.BaseType);
            }

            if (info.Kind != "delegate")
            {
                foreach (var iface in type.GetInterfaces())
                {
                    info.Interfaces.Add(SignatureFormatter.GetTypeName(iface));
                }
            }

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            foreach (var field in type.GetFields(flags))
            {
                if (field.IsSpecialName) continue;
                try
                {
                    string mods = SignatureFormatter.GetFieldModifiers(field);
                    string fType = SignatureFormatter.GetTypeName(field.FieldType);
                    string val = "";
                    if (field.IsLiteral && !field.IsInitOnly)
                    {
                        try { val = $" = {SignatureFormatter.FormatLiteralValue(field.GetRawConstantValue())}"; } catch { }
                    }
                    info.Fields.Add($"{mods} {fType} {field.Name}{val};");
                }
                catch (Exception ex)
                {
                    info.Fields.Add($"// [SignatureDumper] 필드 생략 ({field.Name}): {ex.GetType().Name}");
                }
            }

            foreach (var prop in type.GetProperties(flags))
            {
                try
                {
                    string pType = SignatureFormatter.GetTypeName(prop.PropertyType);
                    var getMethod = prop.GetGetMethod(true);
                    var setMethod = prop.GetSetMethod(true);

                    string getAccess = getMethod != null ? SignatureFormatter.GetMethodAccess(getMethod) : null;
                    string setAccess = setMethod != null ? SignatureFormatter.GetMethodAccess(setMethod) : null;
                    string access = SignatureFormatter.PickBroaderAccess(getAccess, setAccess);
                    bool isStatic = (getMethod != null && getMethod.IsStatic) || (setMethod != null && setMethod.IsStatic);
                    string staticMod = isStatic ? " static" : "";

                    string getStr = getMethod != null ? (getAccess == access ? "get; " : $"{getAccess} get; ") : "";
                    string setStr = setMethod != null ? (setAccess == access ? "set; " : $"{setAccess} set; ") : "";

                    var indexParams = prop.GetIndexParameters();
                    string propDecl = indexParams.Length > 0
                        ? $"this[{string.Join(", ", indexParams.Select(SignatureFormatter.FormatParameter))}]"
                        : prop.Name;

                    info.Properties.Add($"{access}{staticMod} {pType} {propDecl} {{ {getStr}{setStr}}}");
                }
                catch (Exception ex)
                {
                    info.Properties.Add($"// [SignatureDumper] 프로퍼티 생략 ({prop.Name}): {ex.GetType().Name}");
                }
            }

            foreach (var ev in type.GetEvents(flags))
            {
                try
                {
                    string eType = SignatureFormatter.GetTypeName(ev.EventHandlerType);
                    var addMethod = ev.GetAddMethod(true) ?? ev.GetRemoveMethod(true);
                    string evAccess = addMethod != null ? SignatureFormatter.GetMethodAccess(addMethod) : "public";
                    string evStatic = addMethod != null && addMethod.IsStatic ? " static" : "";
                    info.Events.Add($"{evAccess}{evStatic} event {eType} {ev.Name};");
                }
                catch (Exception ex)
                {
                    info.Events.Add($"// [SignatureDumper] 이벤트 생략 ({ev.Name}): {ex.GetType().Name}");
                }
            }

            string ctorName = type.Name.Split('`')[0];
            foreach (var ctor in type.GetConstructors(flags))
            {
                try
                {
                    string paramsStr = string.Join(", ", ctor.GetParameters().Select(SignatureFormatter.FormatParameter));
                    if (ctor.IsStatic)
                    {
                        info.Constructors.Add($"static {ctorName}({paramsStr});");
                    }
                    else
                    {
                        string access = SignatureFormatter.GetMethodAccess(ctor);
                        info.Constructors.Add($"{access} {ctorName}({paramsStr});");
                    }
                }
                catch (Exception ex)
                {
                    info.Constructors.Add($"// [SignatureDumper] 생성자 생략: {ex.GetType().Name}");
                }
            }

            foreach (var method in type.GetMethods(flags))
            {
                if (method.IsSpecialName) continue;
                try
                {
                    string access = SignatureFormatter.GetMethodAccess(method);
                    string mods = SignatureFormatter.GetMethodModifiers(method);
                    string retType = SignatureFormatter.GetTypeName(method.ReturnType);
                    string paramsStr = string.Join(", ", method.GetParameters().Select(SignatureFormatter.FormatParameter));
                    string genArgs = method.IsGenericMethod ? $"<{string.Join(", ", method.GetGenericArguments().Select(t => t.Name))}>" : "";

                    info.Methods.Add($"{access}{mods} {retType} {method.Name}{genArgs}({paramsStr});");
                }
                catch (Exception ex)
                {
                    info.Methods.Add($"// [SignatureDumper] 메서드 생략 ({method.Name}): {ex.GetType().Name}");
                }
            }

            return info;
        }

        private void WriteIndividualFiles(string decompileDir, List<TypeSignatureInfo> infos)
        {
            var createdDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var info in infos)
            {
                string nsPath = info.Namespace == "<global>" || string.IsNullOrEmpty(info.Namespace) ? "Global" : info.Namespace.Replace('.', Path.DirectorySeparatorChar);
                string targetDir = Path.Combine(decompileDir, nsPath);
                if (createdDirs.Add(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                string safeBaseName = SignatureFormatter.SanitizeFileName(info.RawTypeName ?? info.Name);
                string filePath = Path.Combine(targetDir, safeBaseName + ".cs");
                if (!usedPaths.Add(filePath))
                {
                    int suffix = 2;
                    do
                    {
                        filePath = Path.Combine(targetDir, $"{safeBaseName}_{suffix}.cs");
                        suffix++;
                    }
                    while (!usedPaths.Add(filePath));
                }

                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    writer.WriteLine("using System;");
                    writer.WriteLine("using System.Collections.Generic;");
                    writer.WriteLine("using UnityEngine;");
                    writer.WriteLine();

                    string nsHeader = info.Namespace == "<global>" || string.IsNullOrEmpty(info.Namespace) ? "Global" : info.Namespace;
                    writer.WriteLine($"namespace {nsHeader}");
                    writer.WriteLine("{");

                    string baseClause = "";
                    var bases = new List<string>();
                    if (!string.IsNullOrEmpty(info.BaseType)) bases.Add(info.BaseType);
                    if (info.Interfaces != null && info.Interfaces.Count > 0) bases.AddRange(info.Interfaces);
                    if (bases.Count > 0) baseClause = $" : {string.Join(", ", bases)}";

                    writer.WriteLine($"    {info.AccessModifiers} {info.Kind} {info.Name}{baseClause}");
                    writer.WriteLine("    {");

                    if (info.Kind == "enum")
                    {
                        foreach (var member in info.EnumMembers)
                        {
                            writer.WriteLine($"        {member},");
                        }
                    }
                    else
                    {
                        if (info.Fields.Count > 0)
                        {
                            writer.WriteLine("        // Fields");
                            foreach (var field in info.Fields) writer.WriteLine($"        {field}");
                            writer.WriteLine();
                        }

                        if (info.Properties.Count > 0)
                        {
                            writer.WriteLine("        // Properties");
                            foreach (var prop in info.Properties) writer.WriteLine($"        {prop}");
                            writer.WriteLine();
                        }

                        if (info.Events.Count > 0)
                        {
                            writer.WriteLine("        // Events");
                            foreach (var ev in info.Events) writer.WriteLine($"        {ev}");
                            writer.WriteLine();
                        }

                        if (info.Constructors.Count > 0)
                        {
                            writer.WriteLine("        // Constructors");
                            foreach (var ctor in info.Constructors) writer.WriteLine($"        {ctor}");
                            writer.WriteLine();
                        }

                        if (info.Methods.Count > 0)
                        {
                            writer.WriteLine("        // Methods");
                            foreach (var method in info.Methods) writer.WriteLine($"        {method}");
                        }
                    }

                    writer.WriteLine("    }");
                    writer.WriteLine("}");
                }
            }
        }
    }
}
