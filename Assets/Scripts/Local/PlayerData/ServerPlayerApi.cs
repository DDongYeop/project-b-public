using System;
using System.Text;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 게임 서버(Server/ProjectB.Server)에 요청하는 API. 판정·저장은 서버가 하고 최신 PlayerData를 돌려준다.
/// 로그인: 게스트(이 기기의 고유 ID) → 토큰을 PlayerPrefs에 저장. 토큰이 만료되면(401) 다시 로그인해 한 번 재시도.
/// 네트워크 오류는 예외 → PlayerDataManager가 "요청 실패"로 처리한다.
/// </summary>
public class ServerPlayerApi : IPlayerApi
{
    private const string DeviceIdKey = "ProjectB.DeviceId";
    private const string TokenKeyPrefix = "ProjectB.ServerToken.";
    private const int TimeoutSeconds = 10;

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Converters = { new StringEnumConverter() },
        NullValueHandling = NullValueHandling.Ignore,
    };

    private readonly string baseUrl;
    private string token;

    public ServerPlayerApi(string baseUrl)
    {
        this.baseUrl = baseUrl.TrimEnd('/');
        token = PlayerPrefs.GetString(TokenKey, string.Empty);
    }

    public string BaseUrl => baseUrl;

    // 서버 주소마다 토큰을 따로 둔다 (로컬 서버 ↔ 운영 서버를 오가도 섞이지 않게)
    private string TokenKey => TokenKeyPrefix + baseUrl;

    public async UniTask<ApiResponse> LoadAsync()
    {
        await EnsureLoginAsync();
        return await SendAsync<ApiResponse>("GET", "/player", null);
    }

    public UniTask<ApiResponse<StageReward>> ClearStageAsync(int stageId, int turn)
        => SendAsync<ApiResponse<StageReward>>("POST", "/player/stage-clear", new { StageId = stageId, Turn = turn });

    public UniTask<ApiResponse> UpgradeCardAsync(int cardId)
        => SendAsync<ApiResponse>("POST", "/player/cards/upgrade", new { CardId = cardId });

    public UniTask<ApiResponse> SetDeckCardAsync(int slotIndex, int cardId)
        => SendAsync<ApiResponse>("POST", "/player/deck", new { SlotIndex = slotIndex, CardId = cardId });

    public UniTask<ApiResponse<ShopPurchase>> BuyShopItemAsync(int itemId)
        => SendAsync<ApiResponse<ShopPurchase>>("POST", "/player/shop/buy", new { ItemId = itemId });

    public UniTask<ApiResponse> ResetAsync()
        => SendAsync<ApiResponse>("POST", "/player/reset", null);

    public UniTask<ApiResponse> CheatAsync(CheatCommand command)
        => SendAsync<ApiResponse>("POST", "/player/cheat", new { Command = command });

    // ---------- 내부 ----------

    private async UniTask EnsureLoginAsync(bool force = false)
    {
        if (force is false && string.IsNullOrEmpty(token) is false)
            return;

        var (code, text) = await RawSendAsync("POST", "/auth/guest", new { DeviceId = GetDeviceId() }, authorize: false);
        if (code != 200)
            throw new Exception($"로그인 실패 (HTTP {code}) {text}");

        var login = JsonConvert.DeserializeObject<GuestLogin>(text, JsonSettings);
        token = login?.Token ?? throw new Exception("로그인 응답에 토큰이 없습니다");
        PlayerPrefs.SetString(TokenKey, token);
        PlayerPrefs.Save();
        Log.Info(LogCategory.System, $"서버 로그인: {login.PlayerId} ({baseUrl})");
    }

    private async UniTask<T> SendAsync<T>(string method, string path, object body) where T : ApiResponse
    {
        await EnsureLoginAsync();
        var (code, text) = await RawSendAsync(method, path, body, authorize: true);
        if (code == 401)
        {
            // 토큰 만료·서버 키 변경 → 다시 로그인하고 한 번만 재시도
            await EnsureLoginAsync(force: true);
            (code, text) = await RawSendAsync(method, path, body, authorize: true);
        }

        if (code == 403)
            return (T)CreateFail<T>("서버에서 허용하지 않는 요청입니다 (개발 서버에서만 가능)");
        if (code != 200)
            throw new Exception($"{method} {path} 실패 (HTTP {code}) {text}");

        return JsonConvert.DeserializeObject<T>(text, JsonSettings) ?? throw new Exception($"{path} 응답을 읽을 수 없습니다");
    }

    private async UniTask<(long code, string text)> RawSendAsync(string method, string path, object body, bool authorize)
    {
        using var request = new UnityWebRequest(baseUrl + path, method);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = TimeoutSeconds;
        if (body != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body, JsonSettings)));
            request.SetRequestHeader("Content-Type", "application/json");
        }

        if (authorize)
            request.SetRequestHeader("Authorization", "Bearer " + token);

        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException)
        {
            // HTTP 오류 코드(401 등)도 예외로 오므로 코드로 판단한다
        }

        if (request.result is UnityWebRequest.Result.ConnectionError or UnityWebRequest.Result.DataProcessingError)
            throw new Exception($"서버에 연결할 수 없습니다 ({baseUrl}): {request.error}");

        return (request.responseCode, request.downloadHandler.text);
    }

    private static ApiResponse CreateFail<T>(string error) where T : ApiResponse
    {
        var response = (ApiResponse)Activator.CreateInstance(typeof(T));
        response.IsSuccess = false;
        response.Error = error;
        return response;
    }

    private static string GetDeviceId()
    {
        var id = PlayerPrefs.GetString(DeviceIdKey, string.Empty);
        if (string.IsNullOrEmpty(id))
        {
            id = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(DeviceIdKey, id);
            PlayerPrefs.Save();
        }

        return id;
    }

    private class GuestLogin
    {
        public string Token;
        public string PlayerId;
    }
}
