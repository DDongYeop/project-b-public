using System.Collections.Concurrent;

namespace ProjectB.Server.Players;

/// <summary>
/// 플레이어 요청 처리: 불러오기 → PlayerRules로 판정 → 저장 → 최신 데이터 응답.
/// 같은 플레이어의 요청은 한 번에 하나씩 처리한다 (연타·동시 요청으로 재화가 두 번 바뀌는 것 방지).
/// 규칙은 Unity와 같은 PlayerRules.cs를 그대로 쓴다.
/// </summary>
public class PlayerService
{
    private readonly IPlayerStore store;
    private readonly IGameTables tables;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> locks = new();

    public PlayerService(IPlayerStore store, IGameTables tables)
    {
        this.store = store;
        this.tables = tables;
    }

    public Task<ApiResponse> GetAsync(string playerId)
        => RunAsync(playerId, _ => null);

    public async Task<ApiResponse<StageReward>> ClearStageAsync(string playerId, int stageId, int turn)
    {
        StageReward reward = null;
        var response = await RunAsync(playerId, data =>
            PlayerRules.ClearStage(data, tables, stageId, turn, Random.Shared, Now, out reward));

        return response.IsSuccess
            ? ApiResponse<StageReward>.Success(response.Data, reward)
            : ApiResponse<StageReward>.Fail(response.Error, response.Data);
    }

    public async Task<ApiResponse<ShopPurchase>> BuyShopItemAsync(string playerId, int itemId)
    {
        ShopPurchase purchase = null;
        var response = await RunAsync(playerId, data =>
            PlayerRules.BuyShopItem(data, tables, itemId, Random.Shared, out purchase));

        return response.IsSuccess
            ? ApiResponse<ShopPurchase>.Success(response.Data, purchase)
            : ApiResponse<ShopPurchase>.Fail(response.Error, response.Data);
    }

    public Task<ApiResponse> UpgradeCardAsync(string playerId, int cardId)
        => RunAsync(playerId, data => PlayerRules.UpgradeCard(data, tables, cardId));

    public Task<ApiResponse> SetDeckCardAsync(string playerId, int slotIndex, int cardId)
        => RunAsync(playerId, data => PlayerRules.SetDeckCard(data, slotIndex, cardId));

    public Task<ApiResponse> CheatAsync(string playerId, CheatCommand command)
        => RunAsync(playerId, data => PlayerRules.ApplyCheat(data, tables, command, Now));

    /// <summary>처음 상태로 (시작 카드만)</summary>
    public async Task<ApiResponse> ResetAsync(string playerId)
    {
        var gate = locks.GetOrAdd(playerId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            var data = new PlayerData();
            PlayerRules.EnsureStarterCards(data, tables);
            await store.SaveAsync(playerId, data);
            return ApiResponse.Success(data);
        }
        finally
        {
            gate.Release();
        }
    }

    // ---------- 내부 ----------

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    /// <param name="rule">데이터를 바꾸는 규칙. 실패면 에러 문구, 성공이면 null. 실패하면 저장하지 않는다.</param>
    private async Task<ApiResponse> RunAsync(string playerId, Func<PlayerData, string> rule)
    {
        var gate = locks.GetOrAdd(playerId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            var data = await store.LoadAsync(playerId) ?? new PlayerData();
            Migrate(data);

            var error = rule(data);
            if (error != null)
            {
                // 판정 실패: 바뀐 내용을 버리고 저장된 상태로 응답
                var saved = await store.LoadAsync(playerId) ?? data;
                Migrate(saved);
                return ApiResponse.Fail(error, saved);
            }

            await store.SaveAsync(playerId, data);
            return ApiResponse.Success(data);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>예전 형식 데이터 보정 + 시작 카드 (클라이언트 LocalPlayerDataService.Migrate와 같은 일)</summary>
    private bool Migrate(PlayerData data)
    {
        data.Stages ??= new();
        data.Cards ??= new();
        data.Deck ??= new();
        data.Version = PlayerData.CurrentVersion;
        return PlayerRules.EnsureStarterCards(data, tables);
    }
}
