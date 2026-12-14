using System;
using Cysharp.Threading.Tasks;

/// <summary>
/// 서버 없이 같은 기기에서 처리하는 API: PlayerRules로 판정하고 IPlayerDataService(save.json)에 저장한다.
/// 서버가 생기면 ServerPlayerApi로 바꿔 끼운다 (규칙은 서버도 PlayerRules를 그대로 쓴다).
/// </summary>
public class LocalPlayerApi : IPlayerApi
{
    private readonly IPlayerDataService storage;
    private readonly IGameTables tables;
    private readonly Random random = new();
    private PlayerData data = new();

    public LocalPlayerApi(IPlayerDataService storage, IGameTables tables)
    {
        this.storage = storage;
        this.tables = tables;
    }

    public async UniTask<ApiResponse> LoadAsync()
    {
        data = await storage.LoadAsync();
        if (PlayerRules.EnsureStarterCards(data, tables))
            await SaveAsync();
        return ApiResponse.Success(data);
    }

    public async UniTask<ApiResponse<StageReward>> ClearStageAsync(int stageId, int turn)
    {
        var error = PlayerRules.ClearStage(data, tables, stageId, turn, random, Now, out var reward);
        if (error != null)
            return ApiResponse<StageReward>.Fail(error, data);

        await SaveAsync();
        return ApiResponse<StageReward>.Success(data, reward);
    }

    public UniTask<ApiResponse> UpgradeCardAsync(int cardId) => ApplyAsync(() => PlayerRules.UpgradeCard(data, tables, cardId));

    public UniTask<ApiResponse> SetDeckCardAsync(int slotIndex, int cardId) => ApplyAsync(() => PlayerRules.SetDeckCard(data, slotIndex, cardId));

    public async UniTask<ApiResponse<ShopPurchase>> BuyShopItemAsync(int itemId)
    {
        var error = PlayerRules.BuyShopItem(data, tables, itemId, random, out var purchase);
        if (error != null)
            return ApiResponse<ShopPurchase>.Fail(error, data);

        await SaveAsync();
        return ApiResponse<ShopPurchase>.Success(data, purchase);
    }

    public async UniTask<ApiResponse> ResetAsync()
    {
        await storage.DeleteAsync();
        data = new PlayerData();
        PlayerRules.EnsureStarterCards(data, tables);
        await SaveAsync();
        return ApiResponse.Success(data);
    }

    public UniTask<ApiResponse> CheatAsync(CheatCommand command)
    {
        if (Cheat.IsAvailable is false)
            return UniTask.FromResult(ApiResponse.Fail("치트를 쓸 수 없는 빌드입니다", data));

        return ApplyAsync(() => PlayerRules.ApplyCheat(data, tables, command, Now));
    }

    // ---------- 내부 ----------

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private async UniTask<ApiResponse> ApplyAsync(Func<string> rule)
    {
        var error = rule();
        if (error != null)
            return ApiResponse.Fail(error, data);

        await SaveAsync();
        return ApiResponse.Success(data);
    }

    private async UniTask SaveAsync()
    {
        try
        {
            await storage.SaveAsync(data);
        }
        catch (Exception e)
        {
            Log.Error(LogCategory.System, "저장에 실패했습니다.");
            Log.Exception(e);
        }
    }
}
