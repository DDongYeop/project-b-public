using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// 빌드 환경 define은 Build Profile(또는 Tools > Project B > Build Env 메뉴)에서 하나만 지정한다.
#if (DEV && QA) || (DEV && LIVE) || (QA && LIVE)
#error "DEV / QA / LIVE define은 하나만 지정해야 합니다."
#endif

#if !UNITY_EDITOR && !DEV && !QA && !LIVE
#warning "DEV / QA / LIVE define이 없습니다. LIVE로 취급되어 Info/Warning 로그가 제거됩니다."
#endif

public enum BuildEnv
{
    Dev,
    QA,
    Live,
}

/// <summary>로그 분류. 런타임에 Log.EnabledCategories로 켜고 끈다.</summary>
[Flags]
public enum LogCategory
{
    None = 0,
    System = 1 << 0,
    Table = 1 << 1,
    Resource = 1 << 2,
    UI = 1 << 3,
    Stage = 1 << 4,
    Battle = 1 << 5,

    All = ~0,
}

/// <summary>
/// 프로젝트 공용 로그. Debug.Log 대신 이것을 쓴다.
///
/// - Info / Warning : 에디터·DEV·QA 빌드에서만 존재한다. LIVE 빌드에서는 [Conditional]로
///                    호출 줄 자체가 컴파일에서 빠지므로 인자(문자열 보간 등) 계산·GC 할당도 없다.
/// - Error / Exception : 모든 빌드에 남는다 (라이브 이슈 추적·크래시 리포트용). 분류 필터도 무시한다.
///
/// 주의: Info / Warning 인자에 부수 효과가 있는 코드(상태를 바꾸는 함수 호출 등)를 넣지 말 것.
///       LIVE에서는 그 코드까지 사라져 QA와 동작이 달라진다.
/// </summary>
public static class Log
{
    private const string EditorDefine = "UNITY_EDITOR";
    private const string DevDefine = "DEV";
    private const string QADefine = "QA";

    public static BuildEnv Env =>
#if UNITY_EDITOR || DEV
        BuildEnv.Dev;
#elif QA
        BuildEnv.QA;
#else
        BuildEnv.Live;
#endif

    /// <summary>Info / Warning 출력할 분류. QA 디버그 메뉴 등에서 바꿀 수 있다.</summary>
    public static LogCategory EnabledCategories { get; set; } = LogCategory.All;

    public static bool IsEnabled(LogCategory category) => (EnabledCategories & category) != 0;

    public static void Enable(LogCategory category) => EnabledCategories |= category;

    public static void Disable(LogCategory category) => EnabledCategories &= ~category;

    [Conditional(EditorDefine), Conditional(DevDefine), Conditional(QADefine)]
    public static void Info(LogCategory category, string message, Object context = null)
    {
        if (IsEnabled(category))
            Debug.Log(Format(category, message), context);
    }

    [Conditional(EditorDefine), Conditional(DevDefine), Conditional(QADefine)]
    public static void Warning(LogCategory category, string message, Object context = null)
    {
        if (IsEnabled(category))
            Debug.LogWarning(Format(category, message), context);
    }

    public static void Error(LogCategory category, string message, Object context = null)
    {
        Debug.LogError(Format(category, message), context);
    }

    public static void Exception(Exception exception, Object context = null)
    {
        Debug.LogException(exception, context);
    }

    private static string Format(LogCategory category, string message) => $"[{category}] {message}";

#if !UNITY_EDITOR && !DEV && !QA
    /// <summary>
    /// LIVE: 우리 Info/Warning은 이미 제거됐지만, 엔진·서드파티가 남기는 Log/Warning의 스택 트레이스 수집 비용도 없앤다.
    /// (Player Settings에서 바꾸면 에디터 콘솔의 스택 트레이스까지 꺼지므로 런타임에 LIVE에서만 설정)
    /// </summary>
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ApplyLiveStackTrace()
    {
        UnityEngine.Application.SetStackTraceLogType(UnityEngine.LogType.Log, UnityEngine.StackTraceLogType.None);
        UnityEngine.Application.SetStackTraceLogType(UnityEngine.LogType.Warning, UnityEngine.StackTraceLogType.None);
    }
#endif
}
