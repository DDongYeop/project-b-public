using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

/// <summary>CSV 컬럼 이름이 필드 이름과 다를 때 지정한다.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class CsvColumnAttribute : Attribute
{
    public readonly string Name;
    public CsvColumnAttribute(string name) => Name = name;
}

/// <summary>같은 이름의 컬럼이 있어도 자동으로 채우지 않는다.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class CsvIgnoreAttribute : Attribute
{
}

/// <summary>
/// CSV 행 → 데이터 객체 자동 변환.
/// 데이터 클래스의 public 필드(또는 set 가능한 프로퍼티)와 이름이 같은 컬럼을 찾아, 필드 타입에 맞게 변환해서 넣는다.
///  - 지원 타입: int, long, short, byte, float, double, bool, string, enum (Nullable 포함)
///  - 빈 칸이거나 컬럼이 없으면 필드 기본값(초기화 값)을 그대로 둔다.
///  - 클래스에 없는 컬럼(외래 키, 설명 등)은 무시한다.
///  - readonly 필드, List 같은 지원하지 않는 타입은 건드리지 않는다.
/// 그래서 CSV에 컬럼을 추가할 때 데이터 클래스에 같은 이름의 필드만 추가하면 된다.
/// </summary>
public static class CsvMapper
{
    private class Member
    {
        public string Column;
        public Type ValueType;
        public Action<object, object> Setter;
    }

    private static readonly Dictionary<Type, List<Member>> memberCache = new();

    public static T Map<T>(CsvRow row) where T : new()
    {
        object target = new T(); // 구조체도 박싱된 상태로 채운 뒤 꺼낸다
        Fill(target, row);
        return (T)target;
    }

    public static List<T> MapAll<T>(CsvTable table) where T : new()
    {
        var list = new List<T>(table.Rows.Count);
        foreach (var row in table.Rows)
            list.Add(Map<T>(row));
        return list;
    }

    /// <summary>
    /// Key,Value 두 컬럼짜리 설정 테이블(ProjectSetting.csv) → 객체. Key가 필드 이름이다.
    /// </summary>
    public static T MapKeyValue<T>(CsvTable table, string keyColumn = "Key", string valueColumn = "Value") where T : new()
    {
        object target = new T();
        var members = GetMembers(typeof(T));

        foreach (var row in table.Rows)
        {
            row.TryGetValue(keyColumn, out var key);
            var member = members.Find(m => string.Equals(m.Column, key, StringComparison.OrdinalIgnoreCase));
            if (member == null)
            {
                Log.Warning(LogCategory.Table, $"{table.Name} line {row.Line}: unknown key \"{key}\" ({typeof(T).Name}에 같은 이름의 필드 없음)");
                continue;
            }

            if (row.TryGetValue(valueColumn, out var raw) && raw.Length > 0)
                SetValue(target, member, raw, table.Name, row.Line);
        }

        return (T)target;
    }

    private static void Fill(object target, CsvRow row)
    {
        foreach (var member in GetMembers(target.GetType()))
        {
            if (row.TryGetValue(member.Column, out var raw) && raw.Length > 0)
                SetValue(target, member, raw, row.TableName, row.Line);
        }
    }

    private static void SetValue(object target, Member member, string raw, string tableName, int line)
    {
        if (TryConvert(raw, member.ValueType, out var value))
            member.Setter(target, value);
        else
            Log.Error(LogCategory.Table, $"{tableName} line {line}: \"{member.Column}\" value \"{raw}\" is not {member.ValueType.Name}.");
    }

    private static List<Member> GetMembers(Type type)
    {
        if (memberCache.TryGetValue(type, out var cached))
            return cached;

        var members = new List<Member>();
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;

        foreach (var field in type.GetFields(Flags))
        {
            if (field.IsInitOnly || field.IsDefined(typeof(CsvIgnoreAttribute)) || IsSupported(field.FieldType) is false)
                continue;

            members.Add(new Member
            {
                Column = field.GetCustomAttribute<CsvColumnAttribute>()?.Name ?? field.Name,
                ValueType = field.FieldType,
                Setter = field.SetValue,
            });
        }

        foreach (var property in type.GetProperties(Flags))
        {
            if (property.CanWrite is false || property.GetIndexParameters().Length > 0
                || property.IsDefined(typeof(CsvIgnoreAttribute)) || IsSupported(property.PropertyType) is false)
                continue;

            members.Add(new Member
            {
                Column = property.GetCustomAttribute<CsvColumnAttribute>()?.Name ?? property.Name,
                ValueType = property.PropertyType,
                Setter = property.SetValue,
            });
        }

        memberCache[type] = members;
        return members;
    }

    private static bool IsSupported(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsEnum || type == typeof(string) || type == typeof(bool)
            || type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
            || type == typeof(float) || type == typeof(double);
    }

    private static bool TryConvert(string raw, Type type, out object value)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        var culture = CultureInfo.InvariantCulture;
        value = null;

        if (type == typeof(string))
        {
            value = raw;
            return true;
        }

        if (type.IsEnum)
        {
            if (Enum.TryParse(type, raw, true, out var enumValue) && Enum.IsDefined(type, enumValue))
            {
                value = enumValue;
                return true;
            }
            return false;
        }

        if (type == typeof(bool))
        {
            switch (raw.ToLowerInvariant())
            {
                case "true": case "1": case "y": case "yes": value = true; return true;
                case "false": case "0": case "n": case "no": value = false; return true;
                default: return false;
            }
        }

        bool ok = false;
        if (type == typeof(int)) { ok = int.TryParse(raw, NumberStyles.Integer, culture, out var v); value = v; }
        else if (type == typeof(long)) { ok = long.TryParse(raw, NumberStyles.Integer, culture, out var v); value = v; }
        else if (type == typeof(short)) { ok = short.TryParse(raw, NumberStyles.Integer, culture, out var v); value = v; }
        else if (type == typeof(byte)) { ok = byte.TryParse(raw, NumberStyles.Integer, culture, out var v); value = v; }
        else if (type == typeof(float)) { ok = float.TryParse(raw, NumberStyles.Float, culture, out var v); value = v; }
        else if (type == typeof(double)) { ok = double.TryParse(raw, NumberStyles.Float, culture, out var v); value = v; }
        return ok;
    }
}
