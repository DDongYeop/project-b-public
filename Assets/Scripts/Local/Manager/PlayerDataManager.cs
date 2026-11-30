using System;
using Cysharp.Threading.Tasks;

/// <summary>
/// 플레이어 진행도(스테이지 클리어 기록) 조회·기록. 저장 방식은 IPlayerDataService가 맡는다.
/// 스테이지 잠금 규칙: Stage.csv 순서대로, 첫 스테이지는 항상 열려 있고 나머지는 바로 앞 스테이지를 깨야 열린다.
/// </summary>
public partial class PlayerDataManager : IManager
{
    private readonly IPlayerDataService service = new LocalPlayerDataService();

    public PlayerData Data { get; private set; } = new();
    public bool IsLoaded { get; private set; }

    /// <summary>기록이 바뀌었을 때 (클리어·초기화)</summary>
    public event Action OnChanged;

    public void Awake()
    {
    }

    public void Start()
    {
    }

    public void OnDestory()
    {
    }

    public async UniTask LoadAsync()
    {
        Data = await service.LoadAsync();
        if (EnsureStarterCards())
            SaveAsync().Forget();
        IsLoaded = true;
        OnChanged?.Invoke();
    }

    // ---------- 스테이지 ----------

    public StageRecord GetStageRecord(int stageId)
    {
        return Data.Stages.TryGetValue(stageId, out var record) ? record : null;
    }

    public bool IsStageCleared(int stageId) => GetStageRecord(stageId)?.ClearCount > 0;

    public bool IsStageUnlocked(StageData stage)
    {
        if (stage == null)
            return false;

        var stages = GlobalInfoStorage.GetAllStageData();
        for (int i = 0; i < stages.Count; i++)
        {
            if (stages[i].Id != stage.Id)
                continue;

            return i == 0 || IsStageCleared(stages[i - 1].Id);
        }

        return false;
    }

    public void RecordStageClear(StageData stage, int turn)
    {
        if (stage == null)
            return;

        if (Data.Stages.TryGetValue(stage.Id, out var record) is false)
        {
            record = new StageRecord { FirstClearTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
            Data.Stages.Add(stage.Id, record);
        }

        record.ClearCount++;
        if (record.BestTurn <= 0 || turn < record.BestTurn)
            record.BestTurn = turn;

        Log.Info(LogCategory.System, $"Stage clear saved: {stage.Name} (count {record.ClearCount}, best {record.BestTurn} turn)");
        SaveAsync().Forget();
        OnChanged?.Invoke();
    }

    // ---------- 저장 ----------

    public async UniTaskVoid SaveAsync()
    {
        try
        {
            await service.SaveAsync(Data);
        }
        catch (Exception e)
        {
            Log.Error(LogCategory.System, "저장에 실패했습니다.");
            Log.Exception(e);
        }
    }

    /// <summary>저장 데이터를 지우고 처음 상태로 (디버그·설정 화면용)</summary>
    public async UniTask ResetAsync()
    {
        await service.DeleteAsync();
        Data = new PlayerData();
        EnsureStarterCards();
        OnChanged?.Invoke();
    }
}
