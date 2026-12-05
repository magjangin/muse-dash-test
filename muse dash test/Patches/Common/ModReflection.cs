using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace muse_dash_test
{
    /// <summary>
    /// IL2CPP 환경에서 C# 컴파일 타임 종속성을 완전히 제거하기 위해
    /// 동적 멤버 조회, 캐싱, 타입 변환 및 패턴 매칭 역매핑을 제공하는 고성능 리플렉션 유틸리티입니다.
    /// 게임 업데이트로 인한 변수명 변경이나 난독화 패턴 변형에 대해 강력한 내성(Resilience)을 제공합니다.
    /// </summary>
    public static class ModReflection
    {
        private readonly struct MemberCacheKey : IEquatable<MemberCacheKey>
        {
            public readonly Type Type;
            public readonly string MemberName;

            public MemberCacheKey(Type type, string memberName)
            {
                Type = type;
                MemberName = memberName;
            }

            public bool Equals(MemberCacheKey other) => Type == other.Type && string.Equals(MemberName, other.MemberName, StringComparison.Ordinal);
            public override bool Equals(object obj) => obj is MemberCacheKey other && Equals(other);
            public override int GetHashCode()
            {
                unchecked
                {
                    return ((Type != null ? Type.GetHashCode() : 0) * 397) ^ (MemberName != null ? StringComparer.Ordinal.GetHashCode(MemberName) : 0);
                }
            }
        }

        /// <summary>
        /// 리플렉션 탐색 부하를 최소화하기 위해 타겟 타입 및 멤버명을 기반으로 조회 완료된 MemberInfo를 캐싱합니다.
        /// 조회에 실패한 멤버도 null 상태로 캐싱하여 반복적인 실패 탐색 부하를 원천 차단합니다.
        /// </summary>
        private static readonly Dictionary<MemberCacheKey, MemberInfo> MemberCache = new Dictionary<MemberCacheKey, MemberInfo>();
        private static readonly Dictionary<MemberCacheKey, FieldInfo> BackingFieldCache = new Dictionary<MemberCacheKey, FieldInfo>();

        private static readonly MethodInfo Il2CppTryCastMethod = ResolveIl2CppTryCastMethod();
        private static readonly Dictionary<Type, MethodInfo> TryCastMethodCache = new Dictionary<Type, MethodInfo>();

        private static MethodInfo ResolveIl2CppTryCastMethod()
        {
            try
            {
                foreach (var method in typeof(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (string.Equals(method.Name, "TryCast", StringComparison.Ordinal)
                        && method.IsGenericMethodDefinition
                        && method.GetGenericArguments().Length == 1
                        && method.GetParameters().Length == 0)
                    {
                        return method;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[ModReflection] TryCast 메서드 해석 실패 (폴백 사용): {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Il2Cpp 객체 래퍼를 지정한 Il2Cpp 대상 타입으로 안전하게 제네릭 <c>TryCast&lt;T&gt;()</c> 변환합니다.
        /// 닫힌 제네릭 메서드(<c>TryCast&lt;T&gt;</c>)까지 타입별로 캐싱하고 실패 시 null을 반환합니다.
        /// </summary>
        public static object TryCastIl2Cpp(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase objBase, Type targetType, string logContext = "ModReflection")
        {
            if (objBase == null || targetType == null || Il2CppTryCastMethod == null) return null;
            try
            {
                MethodInfo generic;
                lock (CacheLock)
                {
                    if (!TryCastMethodCache.TryGetValue(targetType, out generic))
                    {
                        try
                        {
                            generic = Il2CppTryCastMethod.MakeGenericMethod(targetType);
                        }
                        catch
                        {
                            generic = null;
                        }
                        TryCastMethodCache[targetType] = generic;
                    }
                }
                if (generic == null) return null;
                return generic.Invoke(objBase, null);
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[{logContext}] TryCast<{targetType.Name}> 예외: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 특정 멤버의 부재 또는 예외로 인해 로그 파일이 스패밍되는 현상을 방지하기 위해
        /// 에러/경고가 출력된 고유 식별자 키들을 기록하고 중복 로그 출력을 억제합니다.
        /// </summary>
        private static readonly HashSet<MemberCacheKey> LoggedFailures = new HashSet<MemberCacheKey>();

        /// <summary>
        /// 캐시 딕셔너리 및 로그 기록 리스트에 안전하게 동시 접근(Thread-safe)하기 위한 크리티컬 섹션 락 객체입니다.
        /// </summary>
        private static readonly object CacheLock = new object();

        /// <summary>
        /// 캐싱 및 다각 패턴 조회를 지원하며, 특정 객체의 멤버(프로퍼티 또는 필드)로부터 값을 안전하게 읽어옵니다.
        /// </summary>
        /// <param name="target">값을 조회할 대상 인스턴스 객체</param>
        /// <param name="memberName">읽어올 프로퍼티 혹은 필드 명칭</param>
        /// <param name="silent">true로 설정할 경우, 멤버를 찾지 못하거나 읽기에 실패하더라도 로깅 경고를 발생시키지 않습니다.</param>
        /// <returns>조회된 값 객체. 대상이 null이거나 멤버 부재 시, 혹은 에러 발생 시 null을 반환합니다.</returns>
        public static object GetValue(object target, string memberName, bool silent = false)
        {
            if (target == null || string.IsNullOrEmpty(memberName)) return null;
            Type type = target.GetType();
            var key = new MemberCacheKey(type, memberName);
            MemberInfo member = GetCachedMember(key);

            if (member == null)
            {
                if (!silent && ShouldLogFailure(key))
                {
                    ModLogger.Warning($"[ModReflection] 업데이트 경고: 멤버 '{memberName}'을 '{type.FullName}'에서 찾을 수 없습니다. (이 경고는 1회만 표시됩니다)");
                }
                return null;
            }

            try
            {
                if (member is PropertyInfo prop)
                {
                    if (prop.CanRead) return prop.GetValue(target);
                    var backing = ResolveBackingField(type, memberName);
                    if (backing != null) return backing.GetValue(target);
                    if (!silent && ShouldLogFailure(key))
                    {
                        ModLogger.Warning($"[ModReflection] 업데이트 경고: 프로퍼티 '{memberName}'이 '{type.FullName}'에서 쓰기 전용이고 백킹 필드를 찾을 수 없습니다. (1회만 표시)");
                    }
                    return null;
                }
                if (member is FieldInfo field) return field.GetValue(target);
            }
            catch (Exception ex)
            {
                if (!silent && ShouldLogFailure(key))
                {
                    ModLogger.Error($"[ModReflection] '{memberName}' 값을 읽는 중 오류 발생: {ex.Message} (이 에러는 1회만 표시됩니다)");
                }
            }
            return null;
        }

        /// <summary>
        /// 캐싱 및 다각 패턴 조회를 지원하며, 특정 객체의 멤버(프로퍼티 또는 필드)에 안전하게 새로운 값을 주입합니다.
        /// 주입 시 대상 멤버의 타입에 맞춰 데이터 형식을 동적으로 변환(Convert)하여 세팅합니다.
        /// </summary>
        /// <param name="target">값을 설정할 대상 인스턴스 객체</param>
        /// <param name="memberName">수정하고자 하는 프로퍼티 혹은 필드 명칭</param>
        /// <param name="value">주입할 데이터 객체</param>
        /// <param name="silent">true로 설정할 경우, 멤버를 찾지 못하거나 설정 실패 시 로깅을 생략합니다.</param>
        /// <returns>성공적으로 값이 주입되었을 경우 true, 실패했을 경우 false를 반환합니다.</returns>
        public static bool SetValue(object target, string memberName, object value, bool silent = false)
        {
            if (target == null || string.IsNullOrEmpty(memberName)) return false;
            Type type = target.GetType();
            var key = new MemberCacheKey(type, memberName);
            MemberInfo member = GetCachedMember(key);

            if (member == null)
            {
                if (!silent && ShouldLogFailure(key))
                {
                    ModLogger.Warning($"[ModReflection] 업데이트 경고: 멤버 '{memberName}'을 '{type.FullName}'에서 찾을 수 없어 값을 주입할 수 없습니다. (이 경고는 1회만 표시됩니다)");
                }
                return false;
            }

            try
            {
                if (member is PropertyInfo prop)
                {
                    if (prop.CanWrite)
                    {
                        prop.SetValue(target, ConvertValue(value, prop.PropertyType));
                        return true;
                    }

                    // 읽기 전용 프로퍼티가 먼저 캐시된 경우 백킹 필드(_[name]_k__BackingField, m_[name] 등)로 폴백합니다.
                    var backing = ResolveBackingField(type, memberName);
                    if (backing != null && !backing.IsInitOnly && !backing.IsLiteral)
                    {
                        backing.SetValue(target, ConvertValue(value, backing.FieldType));
                        return true;
                    }

                    if (!silent && ShouldLogFailure(key))
                    {
                        ModLogger.Warning($"[ModReflection] 업데이트 경고: 프로퍼티 '{memberName}'이 '{type.FullName}'에서 읽기 전용이고 쓰기 가능한 백킹 필드를 찾을 수 없습니다. (1회만 표시)");
                    }
                    return false;
                }
                else if (member is FieldInfo field)
                {
                    if (field.IsLiteral || field.IsInitOnly)
                    {
                        if (!silent && ShouldLogFailure(key))
                        {
                            ModLogger.Warning($"[ModReflection] 업데이트 경고: 필드 '{memberName}'이 '{type.FullName}'에서 읽기 전용/상수라 값을 설정할 수 없습니다.");
                        }
                        return false;
                    }
                    field.SetValue(target, ConvertValue(value, field.FieldType));
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (!silent && ShouldLogFailure(key))
                {
                    ModLogger.Error($"[ModReflection] '{memberName}' 값 설정 중 오류 발생: {ex.Message} (이 에러는 1회만 표시됩니다)");
                }
            }
            return false;
        }

        /// <summary>
        /// 타입+멤버명으로 멤버를 조회하되, 결과(실패 시 null 포함)를 캐싱하여 반복 리플렉션을 방지합니다.
        /// 무거운 <see cref="ResolveMember"/> 호출은 락 바깥에서 수행합니다.
        /// </summary>
        private static MemberInfo GetCachedMember(in MemberCacheKey key)
        {
            lock (CacheLock)
            {
                if (MemberCache.TryGetValue(key, out var cached))
                {
                    return cached;
                }
            }

            MemberInfo member = ResolveMember(key.Type, key.MemberName);
            lock (CacheLock)
            {
                // 조회에 실패했더라도 null 값 그대로 캐싱하여 매 틱마다 리플렉션이 재실행되는 것을 방지합니다.
                MemberCache[key] = member;
            }
            return member;
        }

        /// <summary>
        /// 해당 키의 실패가 처음 기록되는 경우에만 true를 반환합니다. (로그 스패밍 억제)
        /// </summary>
        private static bool ShouldLogFailure(in MemberCacheKey key)
        {
            lock (CacheLock)
            {
                return LoggedFailures.Add(key);
            }
        }

        /// <summary>
        /// <see cref="GetValue"/> 결과를 int로 변환해 반환합니다. 멤버 부재 또는 변환 실패 시 fallback을 반환합니다.
        /// 게임 업데이트로 필드명이 바뀌어도 예외 대신 fallback으로 안전하게 degrade됩니다.
        /// </summary>
        public static int GetInt(object target, string memberName, int fallback = 0, bool silent = false)
        {
            object value = GetValue(target, memberName, silent);
            if (value == null) return fallback;
            try { return Convert.ToInt32(value, CultureInfo.InvariantCulture); }
            catch { return fallback; }
        }

        /// <summary>
        /// 'text' 멤버를 가질 수 없는 Unity 핵심 타입들의 FullName 접두사 목록.
        /// 이 타입들에 대한 'text' 조회를 즉시 차단해 불필요한 리플렉션 스캔을 막습니다.
        /// </summary>
        private static readonly string[] TextlessUnityTypePrefixes =
        {
            "UnityEngine.Transform",
            "UnityEngine.RectTransform",
            "UnityEngine.CanvasRenderer",
            "UnityEngine.MeshFilter",
            "UnityEngine.MeshRenderer",
            "UnityEngine.BoxCollider",
            "UnityEngine.CircleCollider",
            "UnityEngine.Rigidbody",
            "UnityEngine.Canvas",
            "UnityEngine.AudioSource",
            "UnityEngine.ParticleSystem",
            "UnityEngine.Animator",
            "UnityEngine.UI.Image",
            "UnityEngine.UI.Mask",
            "UnityEngine.Sprite",
            "UnityEngine.Camera",
            "UnityEngine.Shader",
            "UnityEngine.Material",
        };

        private static bool IsTextlessUnityType(string typeName)
        {
            if (typeName == null) return false;
            foreach (var prefix in TextlessUnityTypePrefixes)
            {
                if (typeName.StartsWith(prefix, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>
        /// 컴파일 타임 빌드 사양 차이 및 런타임 난독화 접두사를 극복하기 위해 다각적 패턴으로 멤버를 스캔하고 반환합니다.
        /// <para>- 패턴 1: 정확히 일치하는 프로퍼티 명칭</para>
        /// <para>- 패턴 2: 정확히 일치하는 필드 명칭</para>
        /// <para>- 패턴 3: C# 컴파일러 자동 생성 백킹 필드 패턴 (_[name]_k__BackingField)</para>
        /// <para>- 패턴 4: Unity/PeroTools 등에서 사용되는 m_ 접두사 패턴 (m_name, m_Name 등)</para>
        /// <para>- 패턴 5: 대소문자 구분을 무시한 폴백 완화 매칭</para>
        /// </summary>
        /// <param name="type">대상 클래스의 시스템 타입(Type)</param>
        /// <param name="memberName">스캔할 멤버의 영문 기준 명칭</param>
        /// <returns>검색에 성공한 PropertyInfo 또는 FieldInfo 인스턴스. 부재 시 null을 반환합니다.</returns>
        private static PropertyInfo SafeGetNonIndexedProperty(Type type, string name, BindingFlags flags)
        {
            try
            {
                var prop = type.GetProperty(name, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0) return prop;
            }
            catch (AmbiguousMatchException)
            {
            }

            // 파생 클래스의 new 프로퍼티·인덱서 모호성 또는 상위 private 프로퍼티 누락 시 상속 계층을 따라 선언을 탐색합니다.
            for (Type cur = type; cur != null; cur = cur.BaseType)
            {
                foreach (var p in cur.GetProperties(flags | BindingFlags.DeclaredOnly))
                {
                    if (string.Equals(p.Name, name, StringComparison.Ordinal) && p.GetIndexParameters().Length == 0)
                        return p;
                }
            }
            return null;
        }

        /// <summary>
        /// 파생 클래스의 <c>new</c> 필드 숨김으로 <see cref="AmbiguousMatchException"/>이 날 때
        /// 현재 타입부터 상속 계층을 따라 올라가며 가장 가까운 필드를 반환합니다.
        /// </summary>
        private static FieldInfo SafeGetField(Type type, string name, BindingFlags flags)
        {
            try
            {
                var f = type.GetField(name, flags);
                if (f != null) return f;
            }
            catch (AmbiguousMatchException)
            {
            }

            // 파생 클래스에서 숨겨졌거나 상위 클래스의 private 필드인 경우 계층을 따라 직접 탐색합니다.
            var declaredFlags = flags | BindingFlags.DeclaredOnly;
            for (Type cur = type; cur != null; cur = cur.BaseType)
            {
                var f = cur.GetField(name, declaredFlags);
                if (f != null) return f;
            }
            return null;
        }

        private static FieldInfo ResolveBackingField(Type type, string memberName)
        {
            if (type == null || string.IsNullOrEmpty(memberName)) return null;
            var key = new MemberCacheKey(type, memberName);
            lock (CacheLock)
            {
                if (BackingFieldCache.TryGetValue(key, out var cached))
                {
                    return cached;
                }
            }

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var field = SafeGetField(type, $"_{memberName}_k__BackingField", flags)
                ?? SafeGetField(type, $"<{memberName}>k__BackingField", flags)
                ?? SafeGetField(type, $"m_{memberName}", flags)
                ?? SafeGetField(type, $"m_{char.ToUpperInvariant(memberName[0])}{memberName.Substring(1)}", flags);

            lock (CacheLock)
            {
                BackingFieldCache[key] = field;
            }
            return field;
        }

        private static MemberInfo ResolveMember(Type type, string memberName)
        {
            if (type == null || string.IsNullOrEmpty(memberName)) return null;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            try
            {
                // 텍스트 속성을 가질 리 없는 대표적인 Unity 핵심 타입들에 대한 'text' 조회 초고속 바이패스 필터
                if (memberName == "text" && IsTextlessUnityType(type.FullName))
                {
                    return null;
                }

                // 패턴 1: 정확한 프로퍼티명
                var prop = SafeGetNonIndexedProperty(type, memberName, flags);
                if (prop != null) return prop;

                // 패턴 2: 정확한 필드명
                var field = SafeGetField(type, memberName, flags);
                if (field != null) return field;

                // 패턴 3: C# 컴파일러 백킹 필드 패턴 (_[name]_k__BackingField / <[name]>k__BackingField)
                string backingFieldName = $"_{memberName}_k__BackingField";
                field = SafeGetField(type, backingFieldName, flags)
                    ?? SafeGetField(type, $"<{memberName}>k__BackingField", flags);
                if (field != null) return field;

                // 패턴 4: Unity/PeroTools 등에서 많이 쓰이는 m_ 접두사 패턴 (필드 및 프로퍼티 자동 감지)
                string mPrefixName1 = $"m_{memberName}";
                field = SafeGetField(type, mPrefixName1, flags);
                if (field != null) return field;
                prop = SafeGetNonIndexedProperty(type, mPrefixName1, flags);
                if (prop != null) return prop;

                string mPrefixName2 = $"m_{char.ToUpperInvariant(memberName[0])}{memberName.Substring(1)}";
                field = SafeGetField(type, mPrefixName2, flags);
                if (field != null) return field;
                prop = SafeGetNonIndexedProperty(type, mPrefixName2, flags);
                if (prop != null) return prop;

                // 패턴 5: 대소문자 구분 없는 폴백 스캔 (상속 체인 포함해 private 베이스 멤버까지 탐색)
                BindingFlags declaredFlags = flags | BindingFlags.DeclaredOnly;
                for (Type cur = type; cur != null; cur = cur.BaseType)
                {
                    foreach (var p in cur.GetProperties(declaredFlags))
                    {
                        if (p.GetIndexParameters().Length == 0 && string.Equals(p.Name, memberName, StringComparison.OrdinalIgnoreCase))
                            return p;
                    }
                    foreach (var f in cur.GetFields(declaredFlags))
                    {
                        if (string.Equals(f.Name, memberName, StringComparison.OrdinalIgnoreCase))
                            return f;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[ModReflection] ResolveMember({type.FullName}.{memberName}) 예외: {ex.GetType().Name}: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// 입력된 데이터를 타겟 필드/프로퍼티의 지정된 C# 시스템 형식으로 동적으로 변환합니다.
        /// Nullable 언박싱, 이늄(Enum) 매핑, Convert.ChangeType을 차례대로 수행합니다.
        /// </summary>
        /// <param name="value">변환하고자 하는 입력 데이터 값</param>
        /// <param name="targetType">목표하고자 하는 C# 데이터 타입(Type)</param>
        /// <returns>지정 형식으로 최종 변환 완료된 인스턴스 객체</returns>
        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null) return null;
            Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (underlying.IsInstanceOfType(value)) return value;
            if (underlying == typeof(string)) return Convert.ToString(value, CultureInfo.InvariantCulture);
            if (underlying.IsEnum)
            {
                if (value is string enumName) return Enum.Parse(underlying, enumName, ignoreCase: true);
                object raw = Convert.ChangeType(value, Enum.GetUnderlyingType(underlying), CultureInfo.InvariantCulture);
                return Enum.ToObject(underlying, raw);
            }

            if (value is Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase objBase && typeof(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase).IsAssignableFrom(underlying))
            {
                var casted = TryCastIl2Cpp(objBase, underlying, "ModReflection");
                return casted ?? value;
            }

            return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
        }
    }
}
