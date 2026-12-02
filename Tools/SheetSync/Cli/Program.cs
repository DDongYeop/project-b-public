using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;

// 사용: dotnet run --project Tools/SheetSync/Cli -- [저장소 경로] [--input-dir 폴더]
//   --input-dir: 시트 대신 폴더의 {탭}.csv를 읽는다 (테스트용)
// 종료 코드: 0 성공 / 1 실패 (이때는 아무 파일도 바꾸지 않는다)

string repoRoot = Directory.GetCurrentDirectory();
string inputDir = null;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--input-dir" && i + 1 < args.Length)
        inputDir = args[++i];
    else
        repoRoot = args[i];
}

var configPath = Path.Combine(repoRoot, "Tools/SheetSync/config.json");
var config = JsonSerializer.Deserialize<SheetSyncCore.Config>(File.ReadAllText(configPath), new JsonSerializerOptions { IncludeFields = true });

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
var result = SheetSyncCore.Build(config, repoRoot, table =>
{
    if (inputDir != null)
        return File.ReadAllText(Path.Combine(inputDir, table.sheet + ".csv"));

    using var response = http.GetAsync(SheetSyncCore.GetExportUrl(config.spreadsheetId, table.gid)).GetAwaiter().GetResult();
    if (response.IsSuccessStatusCode is false)
    {
        var code = (int)response.StatusCode;
        throw new Exception($"{code} {response.ReasonPhrase}" + (code is 401 or 403 ? " — 시트 공유를 '링크가 있는 모든 사용자 · 뷰어'로 설정하세요." : string.Empty));
    }

    var mediaType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
    var text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    if (mediaType.Contains("html") || text.TrimStart().StartsWith("<"))
        throw new Exception("CSV 대신 웹페이지가 왔습니다. 시트 공유 설정을 확인하세요.");
    return text;
});

if (result.Errors.Count > 0)
{
    foreach (var error in result.Errors)
        Console.Error.WriteLine($"✗ {error}");
    Console.Error.WriteLine($"실패 {result.Errors.Count}개 — 아무 파일도 바꾸지 않았습니다.");
    return 1;
}

var changed = SheetSyncCore.Apply(config, result, repoRoot);
foreach (var path in changed)
    Console.WriteLine($"바뀜: {path}");
Console.WriteLine($"완료: 바뀐 파일 {changed.Count}개");
return 0;
