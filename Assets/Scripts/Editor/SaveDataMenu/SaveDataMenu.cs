using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// <summary>저장 데이터 디버그 메뉴: Tools > Project B > Save</summary>
public static class SaveDataMenu
{
    [MenuItem("Tools/Project B/Save/Open Save Folder")]
    private static void OpenFolder()
    {
        EditorUtility.RevealInFinder(LocalPlayerDataService.SavePath);
    }

    [MenuItem("Tools/Project B/Save/Delete Save")]
    private static void DeleteSave()
    {
        if (EditorUtility.DisplayDialog("저장 데이터 삭제", "스테이지 기록·골드·카드·덱을 모두 지웁니다.", "삭제", "취소") is false)
            return;

        if (Application.isPlaying && GameManager.Instance != null)
            GameManager.Instance.PlayerData.ResetAsync().Forget();
        else
            new LocalPlayerDataService().DeleteAsync().Forget();

        Debug.Log($"[SaveDataMenu] Deleted {LocalPlayerDataService.SavePath}");
    }

    /// <summary>모든 스테이지를 1회 클리어한 상태로 (잠금 해제 확인용). 플레이 중에만 동작한다.</summary>
    [MenuItem("Tools/Project B/Save/Clear All Stages (Play Mode)")]
    private static void ClearAllStages()
    {
        var playerData = GameManager.Instance.PlayerData;
        foreach (var stage in GlobalInfoStorage.GetAllStageData())
        {
            if (playerData.IsStageCleared(stage.Id) is false)
                playerData.RecordStageClear(stage, 99);
        }
    }

    [MenuItem("Tools/Project B/Save/Add 1000 Gold (Play Mode)")]
    private static void AddGold() => GameManager.Instance.PlayerData.DebugAddGold(1000);

    [MenuItem("Tools/Project B/Save/Add 10 Of Every Card (Play Mode)")]
    private static void AddCards() => GameManager.Instance.PlayerData.DebugAddAllCards(10);

    [MenuItem("Tools/Project B/Save/Clear All Stages (Play Mode)", true)]
    [MenuItem("Tools/Project B/Save/Add 1000 Gold (Play Mode)", true)]
    [MenuItem("Tools/Project B/Save/Add 10 Of Every Card (Play Mode)", true)]
    private static bool PlayModeValidate() => Application.isPlaying && GameManager.Instance != null && GameManager.Instance.PlayerData.IsLoaded;
}
