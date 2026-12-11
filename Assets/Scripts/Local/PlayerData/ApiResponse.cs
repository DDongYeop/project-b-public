// 클라이언트와 서버가 같이 쓰는 API 응답 형식 (서버 Server/ 가 이 파일을 그대로 컴파일한다). UnityEngine 쓰지 말 것.

public enum CheatCommand
{
    AddGold,
    AddAllCards,
    MaxAllCards,
    ClearAllStages,
}

public class ApiResponse
{
    public bool IsSuccess;

    /// <summary>실패 이유 (사용자에게 보여 줄 문구)</summary>
    public string Error;

    /// <summary>처리 후 최신 플레이어 데이터. 실패해도 들어 있을 수 있다 (서버 기준 상태).</summary>
    public PlayerData Data;

    public static ApiResponse Success(PlayerData data) => new() { IsSuccess = true, Data = data };
    public static ApiResponse Fail(string error, PlayerData data = null) => new() { IsSuccess = false, Error = error, Data = data };
}

public class ApiResponse<T> : ApiResponse
{
    public T Value;

    public static ApiResponse<T> Success(PlayerData data, T value) => new() { IsSuccess = true, Data = data, Value = value };
    public new static ApiResponse<T> Fail(string error, PlayerData data = null) => new() { IsSuccess = false, Error = error, Data = data };
}
