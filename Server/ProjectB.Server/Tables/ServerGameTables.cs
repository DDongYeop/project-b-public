using System.Globalization;
using System.Reflection;
using System.Text;

namespace ProjectB.Server.Tables;

/// <summary>
/// 서버용 IGameTables: Unity와 같은 CSV(Assets/Data/Table, 빌드 시 출력 폴더 Tables/로 복사)를 읽는다.
/// 필드 이름 = 컬럼 이름. 빈 칸은 기본값 그대로 (Unity CsvMapper와 같은 규칙).
/// </summary>
public class ServerGameTables : IGameTables
{
    private readonly List<StageData> stages;
    private readonly List<CardData> cards;
    private readonly List<CardLevelData> cardLevels;
    private readonly List<ShopData> shopItems;
    private readonly Dictionary<int, StageData> stageById;
    private readonly Dictionary<int, CardData> cardById;
    private readonly Dictionary<int, SkillData> skillById;

    public ServerGameTables(string tableDirectory)
    {
        stages = CsvLoader.Load<StageData>(Path.Combine(tableDirectory, "Stage.csv"));
        cards = CsvLoader.Load<CardData>(Path.Combine(tableDirectory, "Card.csv"));
        cardLevels = CsvLoader.Load<CardLevelData>(Path.Combine(tableDirectory, "CardLevel.csv"));
        shopItems = CsvLoader.Load<ShopData>(Path.Combine(tableDirectory, "Shop.csv"));
        var skills = CsvLoader.Load<SkillData>(Path.Combine(tableDirectory, "Skill.csv"));

        stageById = stages.ToDictionary(x => x.Id);
        cardById = cards.ToDictionary(x => x.Id);
        skillById = skills.ToDictionary(x => x.Id);
    }

    public IReadOnlyList<StageData> Stages => stages;
    public IReadOnlyList<CardData> Cards => cards;
    public IReadOnlyList<ShopData> ShopItems => shopItems;

    public StageData GetStage(int stageId) => stageById.GetValueOrDefault(stageId);
    public CardData GetCard(int cardId) => cardById.GetValueOrDefault(cardId);
    public SkillData GetSkill(int skillId) => skillById.GetValueOrDefault(skillId);
    public ShopData GetShopItem(int itemId) => shopItems.FirstOrDefault(x => x.Id == itemId);

    public CardLevelData GetUpgradeCost(CardRarity rarity, int level)
        => cardLevels.FirstOrDefault(x => x.Rarity == rarity && x.Level == level);

    public int GetMaxLevel(CardRarity rarity)
    {
        int max = 1;
        foreach (var level in cardLevels)
        {
            if (level.Rarity == rarity && level.Level + 1 > max)
                max = level.Level + 1;
        }

        return max;
    }

    public string Summary => $"Stage {stages.Count}, Card {cards.Count}, CardLevel {cardLevels.Count}, Shop {shopItems.Count}, Skill {skillById.Count}";
}

/// <summary>간단한 CSV → 객체 (따옴표·빈 칸 지원, 지원 타입: int·long·short·byte·float·double·bool·string·enum)</summary>
public static class CsvLoader
{
    public static List<T> Load<T>(string path) where T : new()
    {
        var lines = SplitRecords(File.ReadAllText(path, Encoding.UTF8).TrimStart('﻿'));
        if (lines.Count == 0)
            return new List<T>();

        var header = ParseRecord(lines[0]);
        var fields = header.Select(name => typeof(T).GetField(name.Trim(), BindingFlags.Public | BindingFlags.Instance)).ToArray();
        var result = new List<T>();

        for (int row = 1; row < lines.Count; row++)
        {
            if (string.IsNullOrWhiteSpace(lines[row]))
                continue;

            var values = ParseRecord(lines[row]);
            var item = new T();
            for (int col = 0; col < fields.Length && col < values.Count; col++)
            {
                var field = fields[col];
                var raw = values[col];
                if (field == null || field.IsInitOnly || raw.Length == 0)
                    continue;

                if (TryConvert(raw, field.FieldType, out var value) is false)
                    throw new FormatException($"{Path.GetFileName(path)} line {row + 1}: \"{field.Name}\" value \"{raw}\" is not {field.FieldType.Name}");

                field.SetValue(item, value);
            }

            result.Add(item);
        }

        return result;
    }

    private static bool TryConvert(string raw, Type type, out object value)
    {
        var culture = CultureInfo.InvariantCulture;
        value = null;
        if (type == typeof(string)) { value = raw; return true; }
        if (type.IsEnum) { var ok = Enum.TryParse(type, raw, true, out var e); value = e; return ok; }
        if (type == typeof(bool))
        {
            switch (raw.ToLowerInvariant())
            {
                case "true": case "1": case "y": case "yes": value = true; return true;
                case "false": case "0": case "n": case "no": value = false; return true;
                default: return false;
            }
        }

        if (type == typeof(int) && int.TryParse(raw, NumberStyles.Integer, culture, out var i)) { value = i; return true; }
        if (type == typeof(long) && long.TryParse(raw, NumberStyles.Integer, culture, out var l)) { value = l; return true; }
        if (type == typeof(short) && short.TryParse(raw, NumberStyles.Integer, culture, out var s)) { value = s; return true; }
        if (type == typeof(byte) && byte.TryParse(raw, NumberStyles.Integer, culture, out var b)) { value = b; return true; }
        if (type == typeof(float) && float.TryParse(raw, NumberStyles.Float, culture, out var f)) { value = f; return true; }
        if (type == typeof(double) && double.TryParse(raw, NumberStyles.Float, culture, out var d)) { value = d; return true; }
        return false;
    }

    private static List<string> SplitRecords(string text)
    {
        var records = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        foreach (var c in text)
        {
            if (c == '"')
                inQuotes = !inQuotes;
            if ((c == '\n') && inQuotes is false)
            {
                records.Add(current.ToString().TrimEnd('\r'));
                current.Clear();
            }
            else
                current.Append(c);
        }

        if (current.Length > 0)
            records.Add(current.ToString().TrimEnd('\r'));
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
                if (c == '"' && i + 1 < record.Length && record[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else field.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { values.Add(field.ToString()); field.Clear(); }
            else field.Append(c);
        }

        values.Add(field.ToString());
        return values;
    }
}
