using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// 첫 줄을 헤더로 사용하는 CSV 테이블.
/// 빈 줄과 '#'으로 시작하는 줄은 무시하고, 큰따옴표로 감싼 필드(쉼표/줄바꿈 포함)를 지원한다.
/// </summary>
public class CsvTable
{
    public readonly string Name;
    public readonly List<CsvRow> Rows = new();

    private readonly Dictionary<string, int> columnIndex = new(StringComparer.OrdinalIgnoreCase);

    private CsvTable(string name)
    {
        Name = name;
    }

    public static CsvTable Parse(string name, string text)
    {
        var table = new CsvTable(name);
        if (string.IsNullOrEmpty(text))
            return table;

        var records = SplitRecords(text);
        if (records.Count == 0)
            return table;

        var header = records[0].Fields;
        for (int i = 0; i < header.Count; i++)
            table.columnIndex[header[i].Trim()] = i;

        for (int i = 1; i < records.Count; i++)
            table.Rows.Add(new CsvRow(table, records[i].Fields, records[i].Line));

        return table;
    }

    internal bool TryGetColumn(string column, out int index) => columnIndex.TryGetValue(column, out index);

    private readonly struct Record
    {
        public readonly List<string> Fields;
        public readonly int Line;

        public Record(List<string> fields, int line)
        {
            Fields = fields;
            Line = line;
        }
    }

    private static List<Record> SplitRecords(string text)
    {
        var records = new List<Record>();
        var fields = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        int line = 1;
        int recordLine = 1;

        int start = text.Length > 0 && text[0] == '﻿' ? 1 : 0; // UTF-8 BOM (Excel)
        for (int i = start; i < text.Length; i++)
        {
            char c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    if (c == '\n')
                        line++;
                    field.Append(c);
                }
                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    EndRecord();
                    line++;
                    recordLine = line;
                    break;
                default:
                    field.Append(c);
                    break;
            }
        }

        EndRecord();
        return records;

        void EndRecord()
        {
            fields.Add(field.ToString());
            field.Clear();

            bool isEmpty = fields.TrueForAll(string.IsNullOrWhiteSpace);
            bool isComment = fields[0].TrimStart().StartsWith("#");
            if (isEmpty is false && isComment is false)
                records.Add(new Record(new List<string>(fields), recordLine));

            fields.Clear();
        }
    }
}

public readonly struct CsvRow
{
    private readonly CsvTable table;
    private readonly List<string> fields;
    public readonly int Line;

    public CsvRow(CsvTable table, List<string> fields, int line)
    {
        this.table = table;
        this.fields = fields;
        Line = line;
    }

    public string TableName => table.Name;

    /// <summary>컬럼이 있으면 값(앞뒤 공백 제거)을 꺼낸다. 없어도 에러를 남기지 않는다.</summary>
    public bool TryGetValue(string column, out string value)
    {
        if (string.IsNullOrEmpty(column) || table.TryGetColumn(column, out var index) is false)
        {
            value = string.Empty;
            return false;
        }

        value = index < fields.Count ? fields[index].Trim() : string.Empty;
        return true;
    }

    /// <summary>이 행을 T로 변환한다. 필드 이름과 같은 컬럼을 자동으로 채운다 (CsvMapper).</summary>
    public T To<T>() where T : new() => CsvMapper.Map<T>(this);

    public string GetString(string column)
    {
        if (table.TryGetColumn(column, out var index) is false)
        {
            Log.Error(LogCategory.Table, $"{table.Name}: column \"{column}\" not found.");
            return string.Empty;
        }

        return index < fields.Count ? fields[index].Trim() : string.Empty;
    }

    public int GetInt(string column, int defaultValue = 0)
    {
        var value = GetString(column);
        if (string.IsNullOrEmpty(value))
            return defaultValue;

        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
            return result;

        LogParseError(column, value, "int");
        return defaultValue;
    }

    public float GetFloat(string column, float defaultValue = 0f)
    {
        var value = GetString(column);
        if (string.IsNullOrEmpty(value))
            return defaultValue;

        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
            return result;

        LogParseError(column, value, "float");
        return defaultValue;
    }

    public T GetEnum<T>(string column, T defaultValue = default) where T : struct, Enum
    {
        var value = GetString(column);
        if (string.IsNullOrEmpty(value))
            return defaultValue;

        if (Enum.TryParse<T>(value, true, out var result))
            return result;

        LogParseError(column, value, typeof(T).Name);
        return defaultValue;
    }

    private void LogParseError(string column, string value, string typeName)
    {
        Log.Error(LogCategory.Table, $"{table.Name} line {Line}: \"{column}\" value \"{value}\" is not {typeName}.");
    }
}
