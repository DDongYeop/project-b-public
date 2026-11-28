using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 모든 테이블 데이터의 단일 창구. 데이터는 전부 여기서 가져온다.
///
///   GlobalInfoStorage.Get&lt;SkillData&gt;(uid)                                  // UID로 하나
///   GlobalInfoStorage.GetAll&lt;EntityData&gt;()                                  // 전체
///   GlobalInfoStorage.GetAllBy&lt;EntitySkillData&gt;(nameof(EntitySkillData.EntityId), entityId) // 필드 값으로 (캐싱)
///   GlobalInfoStorage.Where&lt;SkillData&gt;(x => x.Cost &lt;= 1)                     // 조건
///
/// - 테이블은 처음 접근할 때 읽는다(lazy). 언제 어디서든 바로 쓸 수 있다 (GameManager 불필요).
/// - 기본 로더: 플레이 중이면 Addressables, 에디터(플레이 아님)면 Assets/Data/Table 폴더.
///   다른 곳에서 읽으려면 Initialize(로더)를 먼저 부른다 (테스트 등).
/// - 새 테이블: 클래스에 [Table("파일.csv")]만 붙이면 자동으로 포함된다.
/// </summary>
public static partial class GlobalInfoStorage
{
    private static readonly Dictionary<Type, IInfoStorage> storages = new();
    private static Func<string, CsvTable> loader;
    private static List<Type> infoTypes;

    /// <summary>[Table]이 붙은 모든 타입</summary>
    public static IReadOnlyList<Type> InfoTypes
    {
        get
        {
            infoTypes ??= typeof(GlobalInfoStorage).Assembly.GetTypes()
                .Where(t => t.IsClass && t.IsAbstract is false && t.GetCustomAttribute<TableAttribute>(false) != null)
                .OrderBy(t => t.Name)
                .ToList();
            return infoTypes;
        }
    }

    // ---------- 준비 ----------

    /// <summary>CSV를 읽는 방법을 지정한다. 읽어 둔 데이터는 비운다.</summary>
    public static void Initialize(Func<string, CsvTable> loadTable)
    {
        Clear();
        loader = loadTable;
    }

    public static void InitializeFromAddressables(string root = TableKey.Root) => Initialize(CreateAddressablesLoader(root));

    public static void InitializeFromDirectory(string directory) => Initialize(CreateDirectoryLoader(directory));

    /// <summary>테이블 하나를 지금 읽는다 (이미 읽었으면 아무것도 안 함). 로딩 화면 진행률용.</summary>
    public static void Load(Type infoType) => GetStorage(infoType);

    /// <summary>모든 테이블을 지금 읽는다.</summary>
    public static void LoadAll()
    {
        foreach (var type in InfoTypes)
            GetStorage(type);
    }

    /// <summary>읽어 둔 데이터를 비운다. 다음 접근 때 다시 읽는다 (CSV 수정 후 다시 불러오기).</summary>
    public static void Clear()
    {
        foreach (var storage in storages.Values)
            storage.Clear();
    }

    /// <summary>특정 테이블의 저장소를 직접 구현한 것으로 바꿔 끼운다.</summary>
    public static void Register<T>(IInfoStorage<T> storage) where T : class
    {
        storages[typeof(T)] = storage;
    }

    // ---------- 조회 ----------

    public static IInfoStorage<T> GetStorage<T>() where T : class, new() => (IInfoStorage<T>)GetStorage(typeof(T));

    /// <summary>
    /// 전용 저장소를 가져온다. UID·전체 말고 다른 조회(부모 Id로 찾기 등)는 전용 저장소의 함수로 한다.
    /// 예: GlobalInfoStorage.GetInfoStorage&lt;EntitySkillInfoStorage&gt;().GetListByEntityId(id)
    /// </summary>
    public static TStorage GetInfoStorage<TStorage>() where TStorage : class, IInfoStorage
    {
        var infoType = GetInfoType(typeof(TStorage));
        if (infoType == null)
            throw new ArgumentException($"{typeof(TStorage).Name}는 InfoStorage<T>를 상속하지 않습니다.");

        return GetStorage(infoType) as TStorage
               ?? throw new InvalidOperationException($"{infoType.Name}의 저장소가 {typeof(TStorage).Name}가 아닙니다 (Register로 바꿔 끼웠는지 확인).");
    }

    public static bool TryGet<T>(int uid, out T data) where T : class, new() => GetStorage<T>().TryGet(uid, out data);

    /// <summary>enum UID 테이블용 (예: StatDefinition의 StatType)</summary>
    public static bool TryGet<T>(Enum uid, out T data) where T : class, new() => GetStorage<T>().TryGet(Convert.ToInt32(uid), out data);

    public static T Get<T>(int uid) where T : class, new() => GetStorage<T>().Get(uid);

    public static IReadOnlyList<T> GetAll<T>() where T : class, new() => GetStorage<T>().GetAll();

    public static IReadOnlyList<T> GetAllBy<T>(string field, int value) where T : class, new() => GetStorage<T>().GetAllBy(field, value);

    public static T Find<T>(Predicate<T> match) where T : class, new() => GetStorage<T>().Find(match);

    public static List<T> Where<T>(Predicate<T> match) where T : class, new() => GetStorage<T>().Where(match);

    // ---------- 검사 ----------

    /// <summary>
    /// 모든 테이블 검사: [TableRef]가 가리키는 UID가 있는지, ITableValidatable 행 검사.
    /// 문제 목록을 돌려준다 (없으면 빈 목록).
    /// </summary>
    public static List<string> Validate()
    {
        var errors = new List<string>();
        foreach (var type in InfoTypes)
        {
            var storage = GetStorage(type);
            var refs = GetRefMembers(type);

            for (int i = 0; i < storage.Count; i++)
            {
                var row = storage.GetRow(i);
                var where = $"{storage.FileName} line {storage.GetLine(i)}";

                foreach (var (name, getValue, target) in refs)
                {
                    int uid = Convert.ToInt32(getValue(row));
                    if (GetStorage(target).ContainsUID(uid) is false)
                        errors.Add($"{where}: {name} {uid} is not in {target.Name}");
                }

                if (row is ITableValidatable validatable && validatable.Validate() is string error)
                    errors.Add($"{where}: {error}");
            }
        }

        return errors;
    }

    // ---------- 내부 ----------

    private static IInfoStorage GetStorage(Type type)
    {
        if (storages.TryGetValue(type, out var storage) is false)
        {
            // 전용 저장소(InfoStorage<T>를 상속한 클래스)가 있으면 그걸, 없으면 기본 InfoStorage<T>
            var storageType = FindCustomStorageType(type) ?? typeof(InfoStorage<>).MakeGenericType(type);
            storage = (IInfoStorage)Activator.CreateInstance(storageType);
            storages[type] = storage;
        }

        if (storage.IsLoaded is false)
            storage.Load(loader ??= CreateDefaultLoader());

        return storage;
    }

    private static Dictionary<Type, Type> customStorageTypes;

    /// <summary>dataType용 전용 저장소 클래스 (InfoStorage&lt;dataType&gt;을 상속한 구체 클래스). 없으면 null.</summary>
    private static Type FindCustomStorageType(Type dataType)
    {
        if (customStorageTypes == null)
        {
            customStorageTypes = new Dictionary<Type, Type>();
            foreach (var candidate in typeof(GlobalInfoStorage).Assembly.GetTypes())
            {
                if (candidate.IsClass is false || candidate.IsAbstract || candidate.IsGenericTypeDefinition)
                    continue;

                var infoType = GetInfoType(candidate);
                if (infoType != null && candidate != typeof(InfoStorage<>).MakeGenericType(infoType))
                    customStorageTypes[infoType] = candidate;
            }
        }

        return customStorageTypes.TryGetValue(dataType, out var storageType) ? storageType : null;
    }

    /// <summary>storageType이 InfoStorage&lt;T&gt;를 상속하면 T, 아니면 null</summary>
    private static Type GetInfoType(Type storageType)
    {
        for (var type = storageType; type != null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(InfoStorage<>))
                return type.GetGenericArguments()[0];
        }

        return null;
    }

    private static Func<string, CsvTable> CreateDefaultLoader()
    {
        return Application.isPlaying
            ? CreateAddressablesLoader(TableKey.Root)
            : CreateDirectoryLoader(Path.Combine(Path.GetDirectoryName(Application.dataPath), TableKey.Root));
    }

    private static Func<string, CsvTable> CreateAddressablesLoader(string root)
    {
        return fileName =>
        {
            var handle = Addressables.LoadAssetAsync<TextAsset>(root + fileName);
            var textAsset = handle.WaitForCompletion();
            var table = handle.Status == AsyncOperationStatus.Succeeded && textAsset != null
                ? CsvTable.Parse(Path.GetFileNameWithoutExtension(fileName), textAsset.text)
                : null;
            Addressables.Release(handle);
            return table;
        };
    }

    private static Func<string, CsvTable> CreateDirectoryLoader(string directory)
    {
        return fileName =>
        {
            var path = Path.Combine(directory, fileName);
            return File.Exists(path) ? CsvTable.Parse(Path.GetFileNameWithoutExtension(fileName), File.ReadAllText(path)) : null;
        };
    }

    private static List<(string name, Func<object, object> getValue, Type target)> GetRefMembers(Type type)
    {
        var result = new List<(string, Func<object, object>, Type)>();
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;

        foreach (var field in type.GetFields(Flags))
        {
            if (field.GetCustomAttribute<TableRefAttribute>() is { } attribute)
                result.Add((field.Name, field.GetValue, attribute.Target));
        }

        foreach (var property in type.GetProperties(Flags))
        {
            if (property.GetCustomAttribute<TableRefAttribute>() is { } attribute)
                result.Add((property.Name, property.GetValue, attribute.Target));
        }

        return result;
    }
}
