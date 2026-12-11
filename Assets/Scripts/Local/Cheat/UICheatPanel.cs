using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 왼쪽 "치트" 버튼 → 치트 목록. 에디터·DEV·QA 빌드에서만 뜬다 (Cheat.IsAvailable).
/// 자체 Canvas(정렬 순서 높음)로 모든 화면·팝업 위에 그린다.
/// </summary>
public class UICheatPanel : UIBase
{
    public override UIBaseType BaseType => UIBaseType.Popup;

    [SerializeField] private Button toggleButton = null;
    [SerializeField] private GameObject listRoot = null;
    [SerializeField] private Button winButton = null;
    [SerializeField] private Button godButton = null;
    [SerializeField] private TextMeshProUGUI godLabel = null;
    [SerializeField] private Button energyButton = null;
    [SerializeField] private Button clearStagesButton = null;
    [SerializeField] private Button goldButton = null;
    [SerializeField] private Button cardsButton = null;
    [SerializeField] private Button maxLevelButton = null;
    [SerializeField] private Button resetButton = null;
    [SerializeField] private TextMeshProUGUI messageText = null;

    private void Awake()
    {
        if (Cheat.IsAvailable is false)
        {
            gameObject.SetActive(false);
            return;
        }

        listRoot.SetActive(false);
        BindButton(toggleButton, () => listRoot.SetActive(listRoot.activeSelf is false));
        BindButton(winButton, OnWin);
        BindButton(godButton, OnGod);
        BindButton(energyButton, OnEnergy);
        BindButton(clearStagesButton, OnClearStages);
        BindButton(goldButton, OnGold);
        BindButton(cardsButton, OnCards);
        BindButton(maxLevelButton, OnMaxLevel);
        BindButton(resetButton, OnReset);
        RefreshGodLabel();
        SetMessage(string.Empty);
    }

    // ---------- 전투 ----------

    private void OnWin()
    {
        var battle = GameManager.Instance.Stage.CurrentBattle;
        if (battle == null || battle.Phase == BattlePhase.End)
        {
            SetMessage("전투 중에만 쓸 수 있습니다");
            return;
        }

        battle.CheatWin();
        Close("즉시 승리!");
    }

    private void OnGod()
    {
        Cheat.IsGodMode = Cheat.IsGodMode is false;
        RefreshGodLabel();
        SetMessage(Cheat.IsGodMode ? "무적 켜짐" : "무적 꺼짐");
    }

    private void OnEnergy()
    {
        var battle = GameManager.Instance.Stage.CurrentBattle;
        if (battle == null || battle.Phase == BattlePhase.End)
        {
            SetMessage("전투 중에만 쓸 수 있습니다");
            return;
        }

        battle.CheatFillEnergy();
        SetMessage("행동력 가득");
    }

    // ---------- 진행·재화 ----------

    private void OnClearStages() => RunCheat(CheatCommand.ClearAllStages, "모든 스테이지 클리어", refreshLobby: true);

    private void OnGold() => RunCheat(CheatCommand.AddGold, "골드 +1000");

    private void OnCards() => RunCheat(CheatCommand.AddAllCards, "모든 카드 +10장");

    private void OnMaxLevel() => RunCheat(CheatCommand.MaxAllCards, "모든 카드 획득 · 최대 레벨");

    private void RunCheat(CheatCommand command, string message, bool refreshLobby = false) => RunCheatAsync(command, message, refreshLobby).Forget();

    private async UniTaskVoid RunCheatAsync(CheatCommand command, string message, bool refreshLobby)
    {
        var response = await GameManager.Instance.PlayerData.CheatAsync(command);
        SetMessage(response.IsSuccess ? message : response.Error);
        if (response.IsSuccess && refreshLobby)
            RefreshLobby();
    }

    private void OnReset()
    {
        ResetAsync().Forget();
    }

    private async UniTaskVoid ResetAsync()
    {
        await GameManager.Instance.PlayerData.ResetAsync();
        Cheat.IsGodMode = false;
        RefreshGodLabel();
        RefreshLobby();
        SetMessage("저장 데이터 초기화");
    }

    // ---------- 공통 ----------

    /// <summary>로비에 있으면 다시 열어서 스테이지 잠금·목록을 갱신</summary>
    private static void RefreshLobby()
    {
        if (GameManager.Instance.Flow.Screen == GameScreen.Lobby)
            GameManager.Instance.Flow.GoLobby().Forget();
    }

    private void Close(string message)
    {
        listRoot.SetActive(false);
        SetMessage(message);
    }

    private void RefreshGodLabel()
    {
        if (godLabel != null)
            godLabel.text = Cheat.IsGodMode ? "무적: 켜짐" : "무적: 꺼짐";
    }

    private void SetMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;
    }
}
