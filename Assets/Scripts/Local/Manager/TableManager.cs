using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 테이블 준비. 실제 로드는 로딩 화면(FlowManager)에서 LoadAsync로 하고, 다 읽은 뒤 검사(참조 UID, 잘못된 enum 등) 결과를 Console에 알린다.
/// 데이터 조회는 여기가 아니라 GlobalInfoStorage에서 한다.
/// </summary>
public class TableManager : IManager
{
    public void Awake()
    {
        GlobalInfoStorage.InitializeFromAddressables();
    }

    public void OnDestory()
    {
        GlobalInfoStorage.Clear();
    }

    public void Start()
    {
    }

    /// <summary>모든 테이블을 한 장씩 읽는다. onProgress: 0~1</summary>
    public async UniTask LoadAsync(Action<float> onProgress = null)
    {
        var types = GlobalInfoStorage.InfoTypes;
        for (int i = 0; i < types.Count; i++)
        {
            GlobalInfoStorage.Load(types[i]);
            onProgress?.Invoke((i + 1f) / types.Count);
            await UniTask.Yield();
        }

        foreach (var error in GlobalInfoStorage.Validate())
            Log.Error(LogCategory.Table, error);
    }

    /// <summary>CSV를 고친 뒤 다시 읽고 검사한다.</summary>
    public void Reload()
    {
        GlobalInfoStorage.Clear();
        LoadAsync().Forget();
    }
}
