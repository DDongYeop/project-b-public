using System;
using Cysharp.Threading.Tasks;

/// <summary>
/// 플레이어 데이터 창구. 조회는 여기서 바로, 변경은 IPlayerApi에 요청하고 응답의 최신 데이터를 반영한다.
/// 판정 규칙은 PlayerRules에 있다 (서버도 같은 규칙을 쓴다).
/// 지금은 LocalPlayerApi(로컬 저장). 서버가 생기면 api만 바꿔 끼운다.
/// </summary>
public partial class PlayerDataManager : IManager
{
    private readonly IGameTables tables = new GlobalGameTables();
    private IPlayerApi api;

    public PlayerData Data { get; private set; } = new();
    public bool IsLoaded { get; private set; }

    /// <summary>요청을 처리하는 중 (연타 방지)</summary>
    public bool IsBusy { get; private set; }

    /// <summary>데이터가 바뀌었을 때 (클리어·레벨업·덱·초기화)</summary>
    public event Action OnChanged;

    public void Awake()
    {
        if (ServerConfig.TryGetBaseUrl(out var url))
        {
            api = new ServerPlayerApi(url);
            Log.Info(LogCategory.System, $"플레이어 데이터: 서버 ({url})");
        }
        else
        {
            api = new LocalPlayerApi(new LocalPlayerDataService(), tables);
            Log.Info(LogCategory.System, "플레이어 데이터: 로컬 저장");
        }
    }

    public void Start()
    {
    }

    public void OnDestory()
    {
    }

    // ---------- 요청 ----------

    public async UniTask<ApiResponse> LoadAsync()
    {
        var response = await RequestAsync(() => api.LoadAsync(), allowWhileBusy: true);
        IsLoaded = response.IsSuccess;
        return response;
    }

    /// <summary>스테이지 클리어 기록 + 보상</summary>
    public async UniTask<ApiResponse<StageReward>> ClearStageAsync(StageData stage, int turn)
    {
        if (stage == null)
            return ApiResponse<StageReward>.Fail("스테이지가 없습니다");

        var response = await RequestAsync(() => api.ClearStageAsync(stage.Id, turn));
        if (response is ApiResponse<StageReward> typed)
        {
            if (typed.IsSuccess)
                Log.Info(LogCategory.System, $"Stage clear: {stage.Name} (turn {turn}, gold +{typed.Value.Gold}, cards {typed.Value.Cards.Count})");
            return typed;
        }

        return ApiResponse<StageReward>.Fail(response.Error);
    }

    /// <summary>상점 구매 (골드 → 카드)</summary>
    public async UniTask<ApiResponse<ShopPurchase>> BuyShopItemAsync(int itemId)
    {
        var response = await RequestAsync(() => api.BuyShopItemAsync(itemId));
        if (response is ApiResponse<ShopPurchase> typed)
        {
            if (typed.IsSuccess)
                Log.Info(LogCategory.System, $"Shop buy: {itemId} (gold -{typed.Value.SpentGold}, cards {typed.Value.Cards.Count})");
            return typed;
        }

        return ApiResponse<ShopPurchase>.Fail(response.Error);
    }

    public UniTask<ApiResponse> UpgradeCardAsync(int cardId) => RequestAsync(() => api.UpgradeCardAsync(cardId));

    /// <summary>덱 slotIndex 자리에 카드를 넣는다. 이미 덱에 있는 카드면 두 자리를 맞바꾼다.</summary>
    public UniTask<ApiResponse> SetDeckCardAsync(int slotIndex, int cardId) => RequestAsync(() => api.SetDeckCardAsync(slotIndex, cardId));

    /// <summary>저장 데이터를 지우고 처음 상태로 (개발용)</summary>
    public UniTask<ApiResponse> ResetAsync() => RequestAsync(() => api.ResetAsync(), allowWhileBusy: true);

    /// <summary>치트 (DEV·QA)</summary>
    public UniTask<ApiResponse> CheatAsync(CheatCommand command) => RequestAsync(() => api.CheatAsync(command));

    // ---------- 내부 ----------

    private async UniTask<ApiResponse> RequestAsync<T>(Func<UniTask<T>> request, bool allowWhileBusy = false) where T : ApiResponse
    {
        if (IsBusy && allowWhileBusy is false)
            return ApiResponse.Fail("처리 중입니다. 잠시 후 다시 시도하세요.", Data);

        IsBusy = true;
        T response;
        try
        {
            response = await request();
        }
        catch (Exception e)
        {
            Log.Exception(e);
            IsBusy = false;
            return ApiResponse.Fail("요청에 실패했습니다. 네트워크 상태를 확인하세요.", Data);
        }

        IsBusy = false;

        // 성공이든 실패든 API가 돌려준 최신 상태를 따른다 (서버 기준)
        if (response.Data != null)
        {
            Data = response.Data;
            OnChanged?.Invoke();
        }

        if (response.IsSuccess is false)
            Log.Warning(LogCategory.System, $"요청 실패: {response.Error}");

        return response;
    }
}
