using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// 구글 시트 → CSV + C# 데이터 클래스 필드. Unity(SheetSyncMenu)와 GitHub Actions(Tools/SheetSync/Cli)가 같이 쓴다.
/// UnityEngine을 쓰지 않는다 (Actions에서 .NET으로 컴파일됨).
///
/// 시트 탭 형식 (kind = "table"):
///   1행: 컬럼 이름 (= C# 필드 이름)
///   2행: 타입   int · float · bool · string · byte · long · double · short · enum 이름(예: SkillType)
///               ref:탭이름 → int + [TableRef] (예: ref:Skill)      uid:타입 → [UID] (예: uid:StatType)
///               =기본값  → 칸이 비었을 때 값 (예: int=-1, float=1, float=-inf, DamageType=Normal)
///   3행: 설명 (C# 주석이 된다. 비워도 됨)
///   4행~: 데이터. CSV에는 1행 + 4행~만 들어간다.
/// kind = "keyvalue" (ProjectSetting처럼 Key,Value 형식)는 그대로 CSV로만 저장한다.
///
/// C# 필드는 클래스 파일 안의 구역에만 쓴다. 구역 밖(메서드·속성·enum·[Table])은 건드리지 않는다:
///     // &lt;sheet-sync tab="Card"&gt; ...
///     // &lt;/sheet-sync&gt;
/// 클래스 파일이 없으면 새로 만든다 (defaultClassDir/{클래스}.cs). 파일은 있는데 구역이 없으면 에러.
/// </summary>
public static class SheetSyncCore
{
    public const string RegionEnd = "// </sheet-sync>";

    [Serializable]
    public class Config
    {
        public string spreadsheetId;
        public string outputDir;
        public string defaultClassDir;  // 클래스 파일을 새로 만들 폴더
        public TableConfig[] tables;
    }

    [Serializable]
    public class TableConfig
    {
        public string sheet;
        public long gid;
        public string className;    // 비우면 {sheet}Data
        public string classFile;    // 비우면 defaultClassDir/{클래스}.cs
        public string kind;         // "table"(기본) 또는 "keyvalue"

        public bool IsKeyValue => kind == "keyvalue";
        public string ClassName => string.IsNullOrEmpty(className) ? sheet + "Data" : className;
        public string RegionStart => $"// <sheet-sync tab=\"{sheet}\">";

        public string GetClassFile(Config config)
            => string.IsNullOrEmpty(classFile) ? CombinePath(config.defaultClassDir, ClassName + ".cs") : classFile;
    }

    public class Result
    {
        /// <summary>저장소 기준 상대 경로 → 내용 (항상 이 내용으로 맞춘다)</summary>
        public readonly Dictionary<string, string> Files = new();

        /// <summary>없을 때만 만드는 파일 (새 클래스 파일의 .meta)</summary>
        public readonly Dictionary<string, string> CreateOnlyFiles = new();

        public readonly List<string> Errors = new();
    }

    public static string GetExportUrl(string spreadsheetId, long gid)
        => $"https://docs.google.com/spreadsheets/d/{spreadsheetId}/export?format=csv&gid={gid}";

    /// <param name="repoRoot">저장소 루트 (클래스 파일을 읽는다)</param>
    /// <param name="download">탭 하나의 CSV 원문을 돌려준다. 실패하면 예외.</param>
    public static Result Build(Config config, string repoRoot, Func<TableConfig, string> download)
    {
        var result = new Result();
        var classFiles = new Dictionary<string, string>();  // 경로 → 고친 내용 (한 파일에 클래스가 여러 개일 수 있음)
        var classBySheet = new Dictionary<string, string>();
        foreach (var table in config.tables)
            classBySheet[table.sheet] = table.ClassName;

        foreach (var table in config.tables)
        {
            string text;
            try
            {
                text = Normalize(download(table));
            }
            catch (Exception e)
            {
                result.Errors.Add($"{table.sheet}: {e.Message}");
                continue;
            }

            var csvPath = CombinePath(config.outputDir, table.sheet + ".csv");
            if (table.IsKeyValue)
            {
                result.Files[csvPath] = text;
                continue;
            }

            var lines = SplitRecords(text);
            if (lines.Count < 3)
            {
                result.Errors.Add($"{table.sheet}: 1행 컬럼 이름, 2행 타입, 3행 설명이 있어야 합니다.");
                continue;
            }

            if (TryParseFields(table, lines, classBySheet, out var fields, out var fieldErrors) is false)
            {
                result.Errors.AddRange(fieldErrors);
                continue;
            }

            // CSV: 1행 + 4행~ (타입·설명 줄 제외)
            var csv = new StringBuilder();
            csv.Append(lines[0]).Append('\n');
            for (int i = 3; i < lines.Count; i++)
                csv.Append(lines[i]).Append('\n');
            result.Files[csvPath] = csv.ToString();

            // C#: 클래스 파일의 구역만 바꾼다 (파일이 없으면 새로 만든다)
            var classPath = table.GetClassFile(config);
            if (classFiles.TryGetValue(classPath, out var source) is false)
            {
                var fullPath = System.IO.Path.Combine(repoRoot, classPath);
                if (System.IO.File.Exists(fullPath))
                {
                    source = System.IO.File.ReadAllText(fullPath);
                }
                else
                {
                    source = CreateClassFile(table);
                    result.CreateOnlyFiles[classPath + ".meta"] = GenerateMeta(classPath);
                }
            }

            if (TryReplaceRegion(source, table, fields, out var updated, out var regionError) is false)
            {
                result.Errors.Add($"{table.sheet}: {classPath} — {regionError}");
                continue;
            }

            classFiles[classPath] = updated;
        }

        foreach (var pair in classFiles)
            result.Files[pair.Key] = pair.Value;

        return result;
    }

    /// <summary>
    /// Build 결과를 디스크에 쓴다 (내용이 같으면 건드리지 않는다). 에러가 하나라도 있으면 아무것도 쓰지 않는다.
    /// </summary>
    /// <returns>바뀐(만든) 파일의 상대 경로</returns>
    public static List<string> Apply(Config config, Result result, string repoRoot)
    {
        var changed = new List<string>();
        if (result.Errors.Count > 0)
            return changed;

        foreach (var pair in result.Files)
        {
            var fullPath = System.IO.Path.Combine(repoRoot, pair.Key);
            if (System.IO.File.Exists(fullPath) && System.IO.File.ReadAllText(fullPath) == pair.Value)
                continue;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath));
            System.IO.File.WriteAllText(fullPath, pair.Value, new UTF8Encoding(false));
            changed.Add(pair.Key);
        }

        foreach (var pair in result.CreateOnlyFiles)
        {
            var fullPath = System.IO.Path.Combine(repoRoot, pair.Key);
            if (System.IO.File.Exists(fullPath))
                continue;

            System.IO.File.WriteAllText(fullPath, pair.Value, new UTF8Encoding(false));
            changed.Add(pair.Key);
        }

        return changed;
    }

    // ---------- 필드 ----------

    private class Field
    {
        public string Name;
        public string Type;
        public string Default;
        public string RefClass;
        public bool IsUid;
        public string Description;
    }

    private static readonly Dictionary<string, string> Primitives = new()
    {
        { "int", "int" }, { "float", "float" }, { "bool", "bool" }, { "string", "string" },
        { "byte", "byte" }, { "long", "long" }, { "double", "double" }, { "short", "short" },
    };

    private static bool TryParseFields(TableConfig table, List<string> lines, Dictionary<string, string> classBySheet, out List<Field> fields, out List<string> errors)
    {
        var names = ParseRecord(lines[0]);
        var types = ParseRecord(lines[1]);
        var descriptions = ParseRecord(lines[2]);
        fields = new List<Field>();
        errors = new List<string>();

        for (int i = 0; i < names.Count; i++)
        {
            var name = names[i].Trim();
            if (name.Length == 0)
                continue;

            if (IsIdentifier(name) is false)
            {
                errors.Add($"{table.sheet}: 컬럼 이름 \"{name}\"은 C# 이름으로 쓸 수 없습니다.");
                continue;
            }

            var typeText = i < types.Count ? types[i].Trim() : string.Empty;
            if (TryParseField(name, typeText, classBySheet, out var field, out var error) is false)
            {
                errors.Add($"{table.sheet}: {name} — {error}");
                continue;
            }

            field.Description = i < descriptions.Count ? descriptions[i].Trim() : string.Empty;
            fields.Add(field);
        }

        // 타입을 절반 넘게 못 읽었으면 2행이 아예 타입 줄이 아닌 것 (데이터가 바로 시작됨) → 한 줄로 알린다
        if (errors.Count > 0 && errors.Count * 2 >= names.Count)
        {
            errors.Clear();
            errors.Add($"{table.sheet}: 2행이 타입 줄이 아닙니다 (데이터처럼 보임: \"{lines[1]}\"). 시트에 2행 타입·3행 설명 줄을 넣어 주세요.");
        }

        return errors.Count == 0;
    }

    private static bool TryParseField(string name, string typeText, Dictionary<string, string> classBySheet, out Field field, out string error)
    {
        field = new Field { Name = name };
        error = null;

        if (typeText.Length == 0)
        {
            error = "2행 타입이 비어 있습니다.";
            return false;
        }

        string defaultText = null;
        int equals = typeText.IndexOf('=');
        if (equals >= 0)
        {
            defaultText = typeText.Substring(equals + 1).Trim();
            typeText = typeText.Substring(0, equals).Trim();
        }

        if (typeText.StartsWith("ref:"))
        {
            var sheet = typeText.Substring(4).Trim();
            if (classBySheet.TryGetValue(sheet, out var refClass) is false)
            {
                error = $"ref:{sheet} — config.json에 없는 탭입니다.";
                return false;
            }

            field.Type = "int";
            field.RefClass = refClass;
        }
        else if (typeText.StartsWith("uid:"))
        {
            field.IsUid = true;
            typeText = typeText.Substring(4).Trim();
        }

        if (field.Type == null)
        {
            if (Primitives.TryGetValue(typeText, out var primitive))
                field.Type = primitive;
            else if (IsIdentifier(typeText) && char.IsUpper(typeText[0]))
                field.Type = typeText;  // enum
            else
            {
                error = $"알 수 없는 타입 \"{typeText}\" (2행이 타입 줄인지 확인하세요)";
                return false;
            }
        }

        return TryFormatDefault(field.Type, defaultText, out field.Default, out error);
    }

    private static bool TryFormatDefault(string type, string text, out string code, out string error)
    {
        code = null;
        error = null;

        if (text == null)
        {
            if (type == "string")
                code = "string.Empty";
            return true;
        }

        switch (type)
        {
            case "string":
                code = "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
                return true;
            case "bool":
                if (text is "true" or "false")
                {
                    code = text;
                    return true;
                }
                break;
            case "float":
            case "double":
                var suffix = type == "float" ? "f" : string.Empty;
                if (text is "inf" or "+inf")
                    code = type + ".PositiveInfinity";
                else if (text == "-inf")
                    code = type + ".NegativeInfinity";
                else if (Regex.IsMatch(text, @"^-?\d+(\.\d+)?$"))
                    code = text + suffix;
                if (code != null)
                    return true;
                break;
            case "int":
            case "long":
            case "short":
            case "byte":
                if (Regex.IsMatch(text, @"^-?\d+$"))
                {
                    code = text;
                    return true;
                }
                break;
            default:
                if (IsIdentifier(text))
                {
                    code = type + "." + text;  // enum 값
                    return true;
                }
                break;
        }

        error = $"기본값 \"{text}\"이 {type} 형식이 아닙니다.";
        return false;
    }

    // ---------- 코드 ----------

    /// <summary>구역 시작 줄 ~ 끝 줄 사이를 필드로 바꾼다. 들여쓰기는 시작 줄을 따른다.</summary>
    private static bool TryReplaceRegion(string source, TableConfig table, List<Field> fields, out string updated, out string error)
    {
        updated = null;
        error = null;
        var newline = source.Contains("\r\n") ? "\r\n" : "\n";
        var lines = new List<string>(source.Replace("\r\n", "\n").Split('\n'));

        int start = lines.FindIndex(line => line.Trim().StartsWith(table.RegionStart));
        if (start < 0)
        {
            error = $"구역 \"{table.RegionStart}\"이 없습니다. 클래스 안에 시작 줄과 \"{RegionEnd}\" 줄을 넣어 주세요.";
            return false;
        }

        int end = lines.FindIndex(start + 1, line => line.Trim() == RegionEnd);
        if (end < 0)
        {
            error = $"\"{RegionEnd}\" 줄이 없습니다.";
            return false;
        }

        var indent = lines[start].Substring(0, lines[start].Length - lines[start].TrimStart().Length);
        lines.RemoveRange(start + 1, end - start - 1);
        lines.InsertRange(start + 1, GenerateFieldLines(fields, indent));
        updated = string.Join(newline, lines);
        return true;
    }

    private static List<string> GenerateFieldLines(List<Field> fields, string indent)
    {
        var lines = new List<string>();
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            if (i > 0)
                lines.Add(string.Empty);

            if (field.Description.Length > 0)
                lines.Add($"{indent}/// <summary>{EscapeXml(field.Description)}</summary>");

            var line = new StringBuilder(indent);
            if (field.IsUid)
                line.Append("[UID] ");
            if (field.RefClass != null)
                line.Append($"[TableRef(typeof({field.RefClass}))] ");
            line.Append($"public {field.Type} {field.Name}");
            if (field.Default != null)
                line.Append(" = ").Append(field.Default);
            line.Append(';');
            lines.Add(line.ToString());
        }

        return lines;
    }

    /// <summary>새 탭용 클래스 파일 (구역만 있는 빈 클래스. 필드는 TryReplaceRegion이 채운다)</summary>
    private static string CreateClassFile(TableConfig table)
    {
        return $"/// <summary>{table.sheet} 탭 한 줄. 필드는 구글 시트에서 자동 생성 (sheet-sync 구역). 메서드·속성은 구역 밖에 쓴다.</summary>\n" +
               $"[Table(\"{table.sheet}.csv\")]\n" +
               $"public class {table.ClassName}\n" +
               "{\n" +
               $"    {table.RegionStart} 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것\n" +
               $"    {RegionEnd}\n" +
               "}\n";
    }

    /// <summary>경로로 정한 고정 GUID (어느 PC·Actions에서 만들어도 같은 .meta)</summary>
    private static string GenerateMeta(string path)
    {
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(Encoding.UTF8.GetBytes("project-b/sheet-sync/" + path));
        var guid = new StringBuilder();
        foreach (var b in hash)
            guid.Append(b.ToString("x2"));

        return "fileFormatVersion: 2\n" +
               $"guid: {guid}\n" +
               "MonoImporter:\n" +
               "  externalObjects: {}\n" +
               "  serializedVersion: 2\n" +
               "  defaultReferences: []\n" +
               "  executionOrder: 0\n" +
               "  icon: {instanceID: 0}\n" +
               "  userData: \n" +
               "  assetBundleName: \n" +
               "  assetBundleVariant: \n";
    }

    // ---------- CSV ----------

    /// <summary>BOM 제거, 줄바꿈 LF, 끝 줄바꿈 하나</summary>
    public static string Normalize(string text)
    {
        if (text.Length > 0 && text[0] == '﻿')
            text = text.Substring(1);

        text = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n');
        return text + "\n";
    }

    /// <summary>레코드(줄) 단위로 자른다. 따옴표 안의 줄바꿈은 같은 레코드로 둔다.</summary>
    private static List<string> SplitRecords(string text)
    {
        var records = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        foreach (var c in text)
        {
            if (c == '"')
                inQuotes = !inQuotes;

            if (c == '\n' && inQuotes is false)
            {
                records.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
            records.Add(current.ToString());
        return records;
    }

    private static List<string> ParseRecord(string record)
    {
        var values = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < record.Length; i++)
        {
            char c = record[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < record.Length && record[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                    inQuotes = false;
                else
                    field.Append(c);
            }
            else if (c == '"')
                inQuotes = true;
            else if (c == ',')
            {
                values.Add(field.ToString());
                field.Clear();
            }
            else
                field.Append(c);
        }

        values.Add(field.ToString());
        return values;
    }

    // ---------- 기타 ----------

    private static bool IsIdentifier(string text) => Regex.IsMatch(text, @"^[A-Za-z_][A-Za-z0-9_]*$");

    private static string EscapeXml(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string CombinePath(string directory, string file) => directory.TrimEnd('/') + "/" + file;
}
