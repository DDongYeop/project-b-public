using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 자동 전투 테스트 실행: Battle 씬을 열고 플레이 → BattleAutoTester가 끝까지 진행 후 플레이를 멈춘다.
/// 결과는 Temp/AutoTest/result.txt 와 스크린샷.
/// </summary>
public static class AutoBattleTestMenu
{
    private const string BattleScenePath = "Assets/Assets/Scene/Battle.unity";

    [MenuItem("Tools/Project B/Run Auto Battle Test")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
            EditorApplication.isPlaying = false;

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() is false)
            return;

        EditorSceneManager.OpenScene(BattleScenePath);
        SessionState.SetBool(BattleAutoTester.SessionKey, true);
        EditorApplication.EnterPlaymode();
    }
}
