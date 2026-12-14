/// <summary>
/// UI 프리팹의 Addressables 주소. (Assets/Assets 폴더가 Addressables에 등록되어 있음)
/// 프리팹은 메뉴 Tools > Project B > Build All Generated Assets 로 만든다.
/// </summary>
public static class UIKey
{
    private const string HUDRoot = "Assets/Assets/Prefab/HUD/";
    private const string UIRoot = "Assets/Assets/Prefab/UI/";

    public const string HUDBattle = HUDRoot + "HUD_Battle.prefab";

    public const string PanelLoading = UIRoot + "Panel_Loading.prefab";
    public const string PanelTitle = UIRoot + "Panel_Title.prefab";
    public const string PanelLobby = UIRoot + "Panel_Lobby.prefab";
    public const string PopupResult = UIRoot + "Popup_Result.prefab";
    public const string PopupPause = UIRoot + "Popup_Pause.prefab";
    public const string PopupMessage = UIRoot + "Popup_Message.prefab";
    public const string PopupCheat = UIRoot + "Popup_Cheat.prefab";     // 에디터·DEV·QA만
}
