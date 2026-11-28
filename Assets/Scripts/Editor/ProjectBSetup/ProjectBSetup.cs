using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 코드로 만드는 에셋을 한 번에 생성한다: SPUM 캐릭터 + 전투 HUD + 화면(로딩·타이틀·로비·결과·일시정지) + Battle 씬 캔버스 모바일 설정.
/// </summary>
public static class ProjectBSetup
{
    private const string BattleScenePath = "Assets/Assets/Scene/Battle.unity";

    /// <summary>모바일 세로 기준 해상도. 폭 기준으로 맞춘다(세로가 긴 폰에서도 카드 줄이 화면 폭에 맞음).</summary>
    private static readonly Vector2 ReferenceResolution = new(1080f, 1920f);

    [MenuItem("Tools/Project B/Build All Generated Assets")]
    public static void BuildAll()
    {
        SPUMUnitGenerator.GenerateAll();
        BattleHUDBuilder.BuildPrefab();
        ScreenUIBuilder.BuildAll();
        ConfigureCanvasScalers();
        AssetDatabase.Refresh();
    }

    /// <summary>
    /// Battle 씬의 UI 캔버스(UI_HUD/UI_Panel/UI_Popup)를 Scale With Screen Size(1080x1920, 폭 기준)로 맞춘다.
    /// Constant Pixel Size면 해상도가 큰 폰에서 HUD가 작아진다.
    /// </summary>
    [MenuItem("Tools/Project B/UI/Configure Canvas For Mobile")]
    public static void ConfigureCanvasScalers()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[ProjectBSetup] 플레이 중에는 씬을 바꿀 수 없습니다.");
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() is false)
            return;

        var scene = EditorSceneManager.OpenScene(BattleScenePath);
        int count = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0f;
                EditorUtility.SetDirty(scaler);
                count++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[ProjectBSetup] CanvasScaler {count}개를 {ReferenceResolution.x}x{ReferenceResolution.y} 폭 기준으로 설정");
    }
}
