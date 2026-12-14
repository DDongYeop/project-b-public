/// <summary>
/// 게임 서버 주소. 비어 있으면 서버 없이 LocalPlayerApi(로컬 저장)로 동작한다.
/// - 에디터: 메뉴 Tools > Project B > Server 로 로컬 서버(localhost:5080) 사용을 켜고 끈다.
/// - 빌드: 아래 상수 (서버를 배포하면 DEV·QA·LIVE 주소를 채운다).
/// </summary>
public static class ServerConfig
{
    public const string LocalServerUrl = "http://localhost:5080";

#if UNITY_EDITOR
    public const string UseLocalServerKey = "ProjectB.UseLocalServer";
#endif

    // 서버 주소 (Actions > Deploy Server 결과의 https://...run.app). 모바일은 http를 막으므로 반드시 https.
    // 지금은 운영 서버 없이 전부 dev 서버를 쓴다. live 서버를 따로 배포하면 LiveUrl만 바꾼다.
    private const string DevServerUrl = "https://projectb-server-dev-447765705478.asia-northeast3.run.app";
    private const string DevUrl = DevServerUrl;
    private const string QAUrl = DevServerUrl;
    private const string LiveUrl = DevServerUrl;

    public static bool TryGetBaseUrl(out string url)
    {
#if UNITY_EDITOR
        url = UnityEditor.EditorPrefs.GetBool(UseLocalServerKey, false) ? LocalServerUrl : string.Empty;
#elif DEV
        url = DevUrl;
#elif QA
        url = QAUrl;
#else
        url = LiveUrl;
#endif
        return string.IsNullOrEmpty(url) is false;
    }
}
