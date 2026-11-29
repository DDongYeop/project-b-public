using Cysharp.Threading.Tasks;

/// <summary>
/// 플레이어 데이터 저장소. 지금은 로컬 파일(LocalPlayerDataService), 나중엔 서버 구현으로 바꾼다.
/// 서버를 고려해 비동기로 둔다.
/// </summary>
public interface IPlayerDataService
{
    UniTask<PlayerData> LoadAsync();

    UniTask SaveAsync(PlayerData data);

    /// <summary>저장 데이터를 지운다 (테스트·초기화용)</summary>
    UniTask DeleteAsync();
}
