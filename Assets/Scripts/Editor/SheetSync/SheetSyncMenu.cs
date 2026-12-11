using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 구글 시트 → CSV + C# 데이터 클래스. 메뉴 Tools > Project B > Table.
/// 실제 변환은 SheetSyncCore (GitHub Actions도 같은 코드를 쓴다). 설정: Tools/SheetSync/config.json
/// 시트는 "링크가 있는 사람은 보기 가능"이어야 한다 (CSV 내보내기 주소로 읽는다).
/// 생성 코드가 바뀌면 컴파일이 끝난 뒤 테이블 검사를 한다.
/// </summary>
public static class SheetSyncMenu
{
    private const string ConfigPath = "Tools/SheetSync/config.json";
    private const string PendingValidationKey = "ProjectB.SheetSync.PendingValidation";
    private const int TimeoutSeconds = 30;

    [MenuItem("Tools/Project B/Table/Pull From Google Sheets", priority = 0)]
    public static void Pull()
    {
        if (TryLoadConfig(out var config) is false)
            return;

        SheetSyncCore.Result result;
        try
        {
            int index = 0;
            result = SheetSyncCore.Build(config, GetProjectRoot(), table =>
            {
                EditorUtility.DisplayProgressBar("구글 시트 가져오기", table.sheet, (float)index++ / config.tables.Length);
                return Download(config.spreadsheetId, table.gid);
            });
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (result.Errors.Count > 0)
        {
            foreach (var error in result.Errors)
                Debug.LogError($"[SheetSync] {error}");
            EditorUtility.DisplayDialog("구글 시트 가져오기", $"실패 {result.Errors.Count}개 — 아무 파일도 바꾸지 않았습니다.\n\n{string.Join("\n", result.Errors)}", "확인");
            return;
        }

        var changed = SheetSyncCore.Apply(config, result, GetProjectRoot());
        Debug.Log($"[SheetSync] 바뀐 파일 {changed.Count}개{(changed.Count > 0 ? ":\n" + string.Join("\n", changed) : string.Empty)}");

        bool codeChanged = changed.Exists(path => path.Contains(".cs"));
        if (codeChanged)
        {
            // 생성 코드가 바뀌었으면 컴파일 후 검사 (AfterReload)
            SessionState.SetString(PendingValidationKey, string.Join("\n", changed));
            AssetDatabase.Refresh();
            return;
        }

        if (changed.Count > 0)
            AssetDatabase.Refresh();

        ValidateAndReport(changed);
    }

    [MenuItem("Tools/Project B/Table/Open Google Sheet", priority = 1)]
    public static void OpenSheet()
    {
        if (TryLoadConfig(out var config))
            Application.OpenURL($"https://docs.google.com/spreadsheets/d/{config.spreadsheetId}/edit");
    }

    [DidReloadScripts]
    private static void AfterReload()
    {
        // 키가 없어도 빈 문자열("")이 올 수 있다 → 빈 값이면 검사할 게 없다
        var pending = SessionState.GetString(PendingValidationKey, string.Empty);
        if (string.IsNullOrEmpty(pending))
            return;

        SessionState.EraseString(PendingValidationKey);
        // 리로드 직후에는 에디터가 바쁘다. 다음 프레임에 검사.
        EditorApplication.delayCall += () => ValidateAndReport(new List<string>(pending.Split('\n')));
    }

    // ---------- 내부 ----------

    private static string Download(string spreadsheetId, long gid)
    {
        using var request = UnityWebRequest.Get(SheetSyncCore.GetExportUrl(spreadsheetId, gid));
        request.timeout = TimeoutSeconds;
        var operation = request.SendWebRequest();
        while (operation.isDone is false)
            System.Threading.Thread.Sleep(20);

        if (request.result != UnityWebRequest.Result.Success)
        {
            var hint = request.responseCode is 401 or 403 ? " — 시트 공유를 '링크가 있는 모든 사용자 · 뷰어'로 설정하세요." : string.Empty;
            throw new Exception($"{request.responseCode} {request.error}{hint}");
        }

        var text = request.downloadHandler.text ?? string.Empty;
        var contentType = request.GetResponseHeader("Content-Type") ?? string.Empty;
        if (contentType.Contains("text/html") || text.TrimStart().StartsWith("<"))
            throw new Exception("CSV 대신 웹페이지가 왔습니다. 시트 공유 설정을 확인하세요.");

        return text;
    }

    private static void ValidateAndReport(List<string> changed)
    {
        var validationErrors = new List<string>();
        if (Application.isPlaying)
        {
            // 플레이 중: 게임이 쓰는 로더를 그대로 두고 다시 읽는다. 검사 결과는 TableManager가 Console에 남긴다.
            if (GameManager.Instance != null)
                GameManager.Instance.Table.Reload();
        }
        else if (TryLoadConfig(out var config))
        {
            GlobalInfoStorage.InitializeFromDirectory(Path.Combine(GetProjectRoot(), config.outputDir));
            GlobalInfoStorage.LoadAll();
            validationErrors = GlobalInfoStorage.Validate();
        }

        var builder = new StringBuilder();
        builder.AppendLine(changed.Count > 0 ? $"바뀐 파일 {changed.Count}개:\n{string.Join("\n", changed)}" : "바뀐 파일 없음");
        builder.AppendLine(validationErrors.Count > 0 ? $"\n테이블 검사 에러 {validationErrors.Count}개 (Console 참고)" : "\n테이블 검사 통과");
        foreach (var error in validationErrors)
            Debug.LogError($"[SheetSync] {error}");

        EditorUtility.DisplayDialog("구글 시트 가져오기", builder.ToString(), "확인");
    }

    private static bool TryLoadConfig(out SheetSyncCore.Config config)
    {
        config = null;
        var path = Path.Combine(GetProjectRoot(), ConfigPath);
        if (File.Exists(path) is false)
        {
            EditorUtility.DisplayDialog("구글 시트 가져오기", $"설정 파일이 없습니다: {ConfigPath}", "확인");
            return false;
        }

        config = JsonUtility.FromJson<SheetSyncCore.Config>(File.ReadAllText(path));
        if (config == null || string.IsNullOrEmpty(config.spreadsheetId) || config.tables == null || config.tables.Length == 0)
        {
            EditorUtility.DisplayDialog("구글 시트 가져오기", $"설정 파일 형식이 잘못됐습니다: {ConfigPath}", "확인");
            return false;
        }

        return true;
    }

    private static string GetProjectRoot() => Path.GetDirectoryName(Application.dataPath);
}
