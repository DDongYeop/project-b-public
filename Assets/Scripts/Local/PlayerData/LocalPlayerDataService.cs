using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// persistentDataPath/save.json 에 JSON으로 저장한다.
/// - 쓰기: save.json.tmp에 먼저 쓰고 교체 → 저장 도중 앱이 꺼져도 파일이 깨지지 않는다.
/// - 읽기: 파일이 깨졌으면 save.corrupt.json으로 옮겨 두고 새 데이터로 시작한다.
/// </summary>
public class LocalPlayerDataService : IPlayerDataService
{
    public const string FileName = "save.json";

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
        ObjectCreationHandling = ObjectCreationHandling.Replace,
    };

    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
    private static string TempPath => SavePath + ".tmp";
    private static string CorruptPath => Path.Combine(Application.persistentDataPath, "save.corrupt.json");

    public UniTask<PlayerData> LoadAsync()
    {
        // 교체 도중 꺼졌다면 tmp만 남아 있을 수 있다
        if (File.Exists(SavePath) is false && File.Exists(TempPath))
            File.Move(TempPath, SavePath);

        if (File.Exists(SavePath) is false)
            return UniTask.FromResult(new PlayerData());

        try
        {
            var data = JsonConvert.DeserializeObject<PlayerData>(File.ReadAllText(SavePath), JsonSettings);
            if (data == null)
                throw new InvalidDataException("save.json is empty.");

            Migrate(data);
            return UniTask.FromResult(data);
        }
        catch (Exception e)
        {
            Log.Error(LogCategory.System, $"저장 데이터를 읽지 못해 새로 시작합니다. 깨진 파일은 {CorruptPath}에 보관합니다.");
            Log.Exception(e);
            File.Copy(SavePath, CorruptPath, true);
            return UniTask.FromResult(new PlayerData());
        }
    }

    public UniTask SaveAsync(PlayerData data)
    {
        data.Version = PlayerData.CurrentVersion;
        File.WriteAllText(TempPath, JsonConvert.SerializeObject(data, JsonSettings));

        if (File.Exists(SavePath))
            File.Delete(SavePath);
        File.Move(TempPath, SavePath);
        return UniTask.CompletedTask;
    }

    public UniTask DeleteAsync()
    {
        if (File.Exists(SavePath))
            File.Delete(SavePath);
        if (File.Exists(TempPath))
            File.Delete(TempPath);
        return UniTask.CompletedTask;
    }

    /// <summary>예전 버전 저장 데이터를 현재 구조로 바꾼다. 버전을 올릴 때 여기에 단계를 추가한다.</summary>
    private static void Migrate(PlayerData data)
    {
        data.Stages ??= new();

        // v1 → v2: 골드·카드·덱이 생겼다. 비어 있으면 PlayerDataManager가 시작 카드를 채운다.
        data.Cards ??= new();
        data.Deck ??= new();

        data.Version = PlayerData.CurrentVersion;
    }
}
