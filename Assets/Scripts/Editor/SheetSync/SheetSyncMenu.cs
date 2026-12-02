using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 구글 시트 → CSV 가져오기. 메뉴 Tools > Project B > Table.
/// 설정: Tools/SheetSync/config.json (시트 ID, 탭 이름·gid → Assets/Data/Table/{탭 이름}.csv)
/// 시트는 "링크가 있는 사람은 보기 가능"이어야 한다 (CSV 내보내기 주소로 읽는다).
/// 같은 설정을 GitHub Actions(Tools/SheetSync/pull.sh)도 쓴다.
/// </summary>
public static class SheetSyncMenu
{
    private const string ConfigPath = "Tools/SheetSync/config.json";
    private const int TimeoutSeconds = 30;

    [Serializable]
    private class Config
    {
        public string spreadsheetId;
        public string outputDir;
        public Table[] tables;
    }

    [Serializable]
    private class Table
    {
        public string sheet;
        public long gid;
    }

    [MenuItem("Tools/Project B/Table/Pull From Google Sheets", priority = 0)]
    public static void Pull()
    {
        if (TryLoadConfig(out var config) is false)
            return;

        var changed = new List<string>();
        var errors = new List<string>();
        try
        {
            for (int i = 0; i < config.tables.Length; i++)
            {
                var table = config.tables[i];
                if (EditorUtility.DisplayCancelableProgressBar("구글 시트 가져오기", table.sheet, (float)i / config.tables.Length))
                {
                    errors.Add("취소됨");
                    break;
                }

                if (TryDownload(config.spreadsheetId, table.gid, out var csv, out var error) is false)
                {
                    errors.Add($"{table.sheet}: {error}");
                    continue;
                }

                var path = Path.Combine(GetProjectRoot(), config.outputDir, table.sheet + ".csv");
                var old = File.Exists(path) ? File.ReadAllText(path) : null;
                if (old == csv)
                    continue;

                File.WriteAllText(path, csv, new UTF8Encoding(false));
                changed.Add(table.sheet);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (changed.Count > 0)
            AssetDatabase.Refresh();

        var validationErrors = Validate(config);
        Report(changed, errors, validationErrors);
    }

    [MenuItem("Tools/Project B/Table/Open Google Sheet", priority = 1)]
    public static void OpenSheet()
    {
        if (TryLoadConfig(out var config))
            Application.OpenURL($"https://docs.google.com/spreadsheets/d/{config.spreadsheetId}/edit");
    }

    // ---------- 내부 ----------

    private static bool TryDownload(string spreadsheetId, long gid, out string csv, out string error)
    {
        csv = null;
        var url = $"https://docs.google.com/spreadsheets/d/{spreadsheetId}/export?format=csv&gid={gid}";
        using var request = UnityWebRequest.Get(url);
        request.timeout = TimeoutSeconds;
        var operation = request.SendWebRequest();
        while (operation.isDone is false)
            System.Threading.Thread.Sleep(20);

        if (request.result != UnityWebRequest.Result.Success)
        {
            error = $"{request.responseCode} {request.error}";
            return false;
        }

        var text = request.downloadHandler.text ?? string.Empty;
        var contentType = request.GetResponseHeader("Content-Type") ?? string.Empty;
        if (contentType.Contains("text/html") || text.TrimStart().StartsWith("<"))
        {
            error = "CSV 대신 웹페이지가 왔습니다. 시트 공유가 '링크가 있는 사람은 보기 가능'인지 확인하세요.";
            return false;
        }

        csv = Normalize(text);
        error = null;
        return true;
    }

    /// <summary>BOM 제거, 줄바꿈 LF, 끝에 줄바꿈 하나 (git diff가 깔끔하도록)</summary>
    private static string Normalize(string text)
    {
        if (text.Length > 0 && text[0] == '﻿')
            text = text.Substring(1);

        text = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n');
        return text + "\n";
    }

    private static List<string> Validate(Config config)
    {
        // 플레이 중: 게임이 쓰는 로더(Addressables)를 그대로 두고 다시 읽는다. 검사 결과는 TableManager가 Console에 남긴다.
        if (Application.isPlaying)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.Table.Reload();
            return new List<string>();
        }

        GlobalInfoStorage.InitializeFromDirectory(Path.Combine(GetProjectRoot(), config.outputDir));
        GlobalInfoStorage.LoadAll();
        return GlobalInfoStorage.Validate();
    }

    private static void Report(List<string> changed, List<string> errors, List<string> validationErrors)
    {
        var builder = new StringBuilder();
        builder.AppendLine(changed.Count > 0 ? $"바뀐 테이블 {changed.Count}개: {string.Join(", ", changed)}" : "바뀐 테이블 없음");

        if (errors.Count > 0)
        {
            builder.AppendLine($"\n가져오기 실패 {errors.Count}개:");
            foreach (var error in errors)
                builder.AppendLine($" - {error}");
        }

        builder.AppendLine(validationErrors.Count > 0 ? $"\n테이블 검사 에러 {validationErrors.Count}개 (Console 참고)" : "\n테이블 검사 통과");
        foreach (var error in validationErrors)
            Debug.LogError($"[SheetSync] {error}");

        var message = builder.ToString();
        if (errors.Count > 0 || validationErrors.Count > 0)
            Debug.LogWarning($"[SheetSync] {message}");
        else
            Debug.Log($"[SheetSync] {message}");

        EditorUtility.DisplayDialog("구글 시트 가져오기", message, "확인");
    }

    private static bool TryLoadConfig(out Config config)
    {
        config = null;
        var path = Path.Combine(GetProjectRoot(), ConfigPath);
        if (File.Exists(path) is false)
        {
            EditorUtility.DisplayDialog("구글 시트 가져오기", $"설정 파일이 없습니다: {ConfigPath}", "확인");
            return false;
        }

        config = JsonUtility.FromJson<Config>(File.ReadAllText(path));
        if (config == null || string.IsNullOrEmpty(config.spreadsheetId) || config.tables == null || config.tables.Length == 0)
        {
            EditorUtility.DisplayDialog("구글 시트 가져오기", $"설정 파일 형식이 잘못됐습니다: {ConfigPath}", "확인");
            return false;
        }

        return true;
    }

    private static string GetProjectRoot() => Path.GetDirectoryName(Application.dataPath);
}
