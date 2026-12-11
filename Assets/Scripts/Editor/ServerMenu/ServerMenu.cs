using UnityEditor;
using UnityEngine;

/// <summary>
/// 게임 서버 메뉴: Tools > Project B > Server
/// 로컬 서버 실행: 터미널에서  dotnet run --project Server/ProjectB.Server  (자세한 내용: Server/README.md)
/// </summary>
public static class ServerMenu
{
    private const string UseLocalServerMenu = "Tools/Project B/Server/Use Local Server (localhost:5080)";

    [MenuItem(UseLocalServerMenu)]
    private static void ToggleLocalServer()
    {
        bool use = !EditorPrefs.GetBool(ServerConfig.UseLocalServerKey, false);
        EditorPrefs.SetBool(ServerConfig.UseLocalServerKey, use);
        Debug.Log(use
            ? $"[Server] 로컬 서버 사용: {ServerConfig.LocalServerUrl} (다음 플레이부터 적용. 서버를 먼저 실행하세요)"
            : "[Server] 서버 끔: 로컬 저장(save.json) 사용");
    }

    [MenuItem(UseLocalServerMenu, true)]
    private static bool ToggleLocalServerValidate()
    {
        Menu.SetChecked(UseLocalServerMenu, EditorPrefs.GetBool(ServerConfig.UseLocalServerKey, false));
        return Application.isPlaying is false;
    }

    [MenuItem("Tools/Project B/Server/Check Local Server")]
    private static void CheckLocalServer()
    {
        using var request = UnityEngine.Networking.UnityWebRequest.Get(ServerConfig.LocalServerUrl + "/health");
        request.timeout = 3;
        var operation = request.SendWebRequest();
        while (operation.isDone is false)
            System.Threading.Thread.Sleep(10);

        var ok = request.result == UnityEngine.Networking.UnityWebRequest.Result.Success;
        EditorUtility.DisplayDialog("로컬 서버", ok ? $"연결됨\n{request.downloadHandler.text}" : $"연결 안 됨 ({request.error})\n\n터미널에서 서버를 실행하세요:\ndotnet run --project Server/ProjectB.Server", "확인");
    }
}
