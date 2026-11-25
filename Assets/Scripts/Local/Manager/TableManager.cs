using UnityEngine;

/// <summary>
/// 게임 시작 때 테이블을 준비한다: Addressables에서 전부 읽고 검사(참조 UID, 잘못된 enum 등)한 뒤 Console에 알린다.
/// 데이터 조회는 여기가 아니라 GlobalInfoStorage에서 한다.
/// </summary>
public class TableManager : IManager
{
    public void Awake()
    {
        GlobalInfoStorage.InitializeFromAddressables();
        GlobalInfoStorage.LoadAll();

        foreach (var error in GlobalInfoStorage.Validate())
            Debug.LogError($"[CSV] {error}");
    }

    public void OnDestory()
    {
        GlobalInfoStorage.Clear();
    }

    public void Start()
    {
    }

    /// <summary>CSV를 고친 뒤 다시 읽고 검사한다.</summary>
    public void Reload()
    {
        GlobalInfoStorage.Clear();
        Awake();
    }
}
