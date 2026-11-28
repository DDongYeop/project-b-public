using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// IInfoStorage&lt;T&gt;의 기본 구현. 모든 [Table] 타입이 이걸 쓴다.
///  - CSV 한 줄 → T (CsvMapper: 필드 이름 = 컬럼 이름)
///  - UID(Id 또는 [UID] 필드) → 행
///  - GetAllBy(필드, 값) → 필드별 인덱스를 처음 쓸 때 만들어 캐싱
/// </summary>
public class InfoStorage<T> : IInfoStorage<T> where T : class, new()
{
    private static readonly IReadOnlyList<T> Empty = Array.Empty<T>();

    private readonly List<T> rows = new();
    private readonly List<int> lines = new();
    private readonly Dictionary<int, T> byUID = new();
    private readonly Dictionary<string, Dictionary<int, List<T>>> indexes = new();
    private readonly Func<T, int> getUID;

    public Type InfoType => typeof(T);
    public string FileName { get; }
    public bool IsLoaded { get; private set; }
    public int Count => rows.Count;

    public InfoStorage()
    {
        FileName = typeof(T).GetCustomAttribute<TableAttribute>(false)?.FileName;
        getUID = CreateUIDGetter();
    }

    public void Load(Func<string, CsvTable> loadTable)
    {
        Clear();
        IsLoaded = true;

        if (FileName == null)
        {
            Log.Error(LogCategory.Table, $"{typeof(T).Name}에 [Table] 속성이 없습니다.");
            return;
        }

        var csv = loadTable(FileName);
        if (csv == null)
        {
            Log.Error(LogCategory.Table, $"테이블을 찾을 수 없습니다: {FileName}");
            return;
        }

        foreach (var row in csv.Rows)
        {
            var data = row.To<T>();
            rows.Add(data);
            lines.Add(row.Line);

            if (getUID != null && byUID.TryAdd(getUID(data), data) is false)
                Log.Error(LogCategory.Table, $"{csv.Name} line {row.Line}: duplicate UID {getUID(data)}.");
        }
    }

    public virtual void Clear()
    {
        rows.Clear();
        lines.Clear();
        byUID.Clear();
        indexes.Clear();
        IsLoaded = false;
    }

    public bool ContainsUID(int uid) => byUID.ContainsKey(uid);
    public object GetRow(int index) => rows[index];
    public int GetLine(int index) => lines[index];

    public bool TryGet(int uid, out T data) => byUID.TryGetValue(uid, out data);
    public T Get(int uid) => byUID.TryGetValue(uid, out var data) ? data : null;
    public IReadOnlyList<T> GetAll() => rows;
    public T Find(Predicate<T> match) => rows.Find(match);
    public List<T> Where(Predicate<T> match) => rows.FindAll(match);

    public IReadOnlyList<T> GetAllBy(string field, int value)
    {
        if (indexes.TryGetValue(field, out var index) is false)
        {
            index = BuildIndex(field);
            indexes[field] = index;
        }

        return index.TryGetValue(value, out var list) ? list : Empty;
    }

    private Dictionary<int, List<T>> BuildIndex(string field)
    {
        var index = new Dictionary<int, List<T>>();
        var getter = CreateIntGetter(FindMember(field));
        if (getter == null)
        {
            Log.Error(LogCategory.Table, $"{typeof(T).Name}에 int/enum 필드 \"{field}\"가 없습니다.");
            return index;
        }

        foreach (var row in rows)
        {
            int key = getter(row);
            if (index.TryGetValue(key, out var list) is false)
            {
                list = new List<T>();
                index[key] = list;
            }

            list.Add(row);
        }

        return index;
    }

    // ---------- 리플렉션 ----------

    private static Func<T, int> CreateUIDGetter()
    {
        var members = typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance).Cast<MemberInfo>()
            .Concat(typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .ToList();
        var uid = members.FirstOrDefault(m => m.IsDefined(typeof(UIDAttribute))) ?? members.FirstOrDefault(m => m.Name == "Id");
        return CreateIntGetter(uid);
    }

    private static MemberInfo FindMember(string name)
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;
        return (MemberInfo)typeof(T).GetField(name, Flags) ?? typeof(T).GetProperty(name, Flags);
    }

    private static Func<T, int> CreateIntGetter(MemberInfo member)
    {
        Func<T, object> get = member switch
        {
            FieldInfo field when IsIntLike(field.FieldType) => row => field.GetValue(row),
            PropertyInfo property when IsIntLike(property.PropertyType) => row => property.GetValue(row),
            _ => null,
        };

        return get == null ? null : row => Convert.ToInt32(get(row));
    }

    private static bool IsIntLike(Type type)
    {
        return type.IsEnum || type == typeof(int) || type == typeof(short) || type == typeof(byte) || type == typeof(long);
    }
}
