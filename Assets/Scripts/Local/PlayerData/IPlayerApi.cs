using Cysharp.Threading.Tasks;

/// <summary>
/// 플레이어 데이터 API. 클라이언트는 "요청"만 하고, 결정(보상·레벨업·덱 검사)은 API 쪽이 한다.
/// 지금은 LocalPlayerApi(같은 기기에서 PlayerRules 실행 + 로컬 저장),
/// 나중에는 ServerPlayerApi(서버가 PlayerRules 실행 + DB 저장)로 바꿔 끼운다.
/// 모든 응답은 최신 PlayerData 전체를 담는다 → 클라이언트는 받은 그대로 반영한다.
/// </summary>
public interface IPlayerApi
{
    /// <summary>로그인 + 데이터 불러오기 (처음이면 시작 카드 지급)</summary>
    UniTask<ApiResponse> LoadAsync();

    /// <summary>스테이지 클리어 기록 + 보상</summary>
    UniTask<ApiResponse<StageReward>> ClearStageAsync(int stageId, int turn);

    UniTask<ApiResponse> UpgradeCardAsync(int cardId);

    UniTask<ApiResponse> SetDeckCardAsync(int slotIndex, int cardId);

    /// <summary>상점 상품 구매 (골드 → 카드)</summary>
    UniTask<ApiResponse<ShopPurchase>> BuyShopItemAsync(int itemId);

    /// <summary>저장 데이터 초기화 (개발용)</summary>
    UniTask<ApiResponse> ResetAsync();

    /// <summary>치트 (DEV·QA 전용)</summary>
    UniTask<ApiResponse> CheatAsync(CheatCommand command);
}

