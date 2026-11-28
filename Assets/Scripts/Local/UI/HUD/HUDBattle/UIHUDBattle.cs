using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 HUD: 스테이지 이름·일시정지, 턴·행동력, 손패 카드, 다음 카드, 대기 버튼, 캐릭터별 HP·다음 행동. (결과는 UIResultPopup)
/// 프리팹은 메뉴 Tools > Project B > Battle HUD > Build Prefab 으로 다시 만들 수 있다 (BattleHUDBuilder).
/// </summary>
public class UIHUDBattle : UIHUD
{
    [Header("Status")]
    [SerializeField] private TextMeshProUGUI turnText = null;
    [SerializeField] private TextMeshProUGUI energyText = null;
    [SerializeField] private RectTransform energyFill = null;

    [Header("Cards")]
    [SerializeField] private RectTransform cardContainer = null;
    [SerializeField] private UICardSlot cardSlotTemplate = null;
    [SerializeField] private TextMeshProUGUI nextCardText = null;
    [SerializeField] private Button waitButton = null;

    [Header("Entity Info")]
    [SerializeField] private RectTransform entityInfoLayer = null;
    [SerializeField] private UIEntityInfo entityInfoTemplate = null;
    [SerializeField] private Vector3 entityInfoWorldOffset = new(0f, -0.6f, 0f);

    [Header("Top")]
    [SerializeField] private TextMeshProUGUI stageNameText = null;
    [SerializeField] private Button pauseButton = null;

    private BattleController controller = null;
    private byte waveIndex = 0;

    private readonly List<UICardSlot> cardSlotList = new();
    private readonly Dictionary<EntityBaseFSM, UIEntityInfo> entityInfoDict = new();
    private readonly List<EntityBaseFSM> removeBuffer = new();

    private void Awake()
    {
        BindButton(waitButton, OnClickWait);
        BindButton(pauseButton, OnClickPause);
    }

    protected override void BindUIEvnet()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.Stage.OnBattleStarted += SetBattle;
        GameManager.Instance.Stage.OnWaveChanged += OnWaveChanged;
        GameManager.Instance.Stage.OnStageChanged += OnStageChanged;
        SetBattle(GameManager.Instance.Stage.CurrentBattle);
        OnStageChanged(GameManager.Instance.Stage.CurrentStageData);
    }

    protected override void UnBindUIEvnet()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.Stage.OnBattleStarted -= SetBattle;
        GameManager.Instance.Stage.OnWaveChanged -= OnWaveChanged;
        GameManager.Instance.Stage.OnStageChanged -= OnStageChanged;
    }

    private void SetBattle(BattleController battleController)
    {
        controller = battleController;
        ClearEntityInfo();
    }

    private void OnStageChanged(StageData stageData)
    {
        if (stageNameText != null)
            stageNameText.text = stageData != null ? stageData.Name : string.Empty;
    }

    private void OnWaveChanged(byte newWaveIndex)
    {
        waveIndex = newWaveIndex;
    }

    // 턴제라 값이 바뀌는 순간이 드물지만, 이동·피격이 여러 곳에서 일어나므로 매 프레임 단순하게 다시 그린다.
    private void LateUpdate()
    {
        if (controller == null || controller.Player == null)
            return;

        RefreshStatus();
        RefreshCards();
        RefreshEntityInfo();
    }

    private void RefreshStatus()
    {
        turnText.text = $"Wave {waveIndex + 1}   Turn {controller.Turn}";
        energyText.text = $"행동력 {controller.Energy} / {controller.MaxEnergy}";

        float ratio = controller.MaxEnergy > 0 ? (float)controller.Energy / controller.MaxEnergy : 0f;
        energyFill.anchorMax = new Vector2(ratio, 1f);

        waitButton.interactable = controller.Phase == BattlePhase.PlayerTurn;
    }

    private void RefreshCards()
    {
        var hand = controller.Deck.Hand;
        while (cardSlotList.Count < hand.Count)
        {
            var slot = Instantiate(cardSlotTemplate, cardContainer);
            slot.Initialize(cardSlotList.Count, OnClickCard);
            cardSlotList.Add(slot);
        }

        for (int i = 0; i < cardSlotList.Count; i++)
        {
            var card = i < hand.Count ? hand[i] : null;
            cardSlotList[i].SetCard(card, controller.CanPlayCard(i));
        }

        var nextCard = controller.Deck.NextCard;
        nextCardText.text = nextCard != null ? nextCard.Name : "-";
    }

    private void RefreshEntityInfo()
    {
        var worldCamera = Camera.main;
        if (worldCamera == null)
            return;

        // 사라진(죽었거나 해제된) 캐릭터의 표시 제거
        removeBuffer.Clear();
        foreach (var pair in entityInfoDict)
        {
            if (pair.Key == null || pair.Key.IsDead)
                removeBuffer.Add(pair.Key);
        }

        foreach (var entity in removeBuffer)
        {
            if (entityInfoDict.Remove(entity, out var info) && info != null)
                Destroy(info.gameObject);
        }

        float scale = GetEntityInfoScale(worldCamera);
        RefreshEntityInfo(Team.Player, worldCamera, scale);
        RefreshEntityInfo(Team.Enemy, worldCamera, scale);
    }

    /// <summary>블럭 한 칸의 화면 폭보다 정보 UI가 넓으면 그만큼 줄인다 (붙어 있는 캐릭터끼리 HP 바가 겹치지 않게).</summary>
    private float GetEntityInfoScale(Camera worldCamera)
    {
        // 블럭은 같은 간격이므로 플레이어 블럭과 이웃 블럭 하나로 한 칸 폭을 잰다.
        var context = controller.Context;
        int block = controller.Player.BlockIndex;
        if (context.TryGetBlockPosition(block, out var a) is false)
            return 1f;
        if (context.TryGetBlockPosition(block + 1, out var b) is false && context.TryGetBlockPosition(block - 1, out b) is false)
            return 1f;

        bool isValid = RectTransformUtility.ScreenPointToLocalPointInRectangle(entityInfoLayer, worldCamera.WorldToScreenPoint(a), null, out var localA)
            & RectTransformUtility.ScreenPointToLocalPointInRectangle(entityInfoLayer, worldCamera.WorldToScreenPoint(b), null, out var localB);
        if (isValid is false)
            return 1f;

        float blockWidth = Mathf.Abs(localB.x - localA.x);
        float infoWidth = ((RectTransform)entityInfoTemplate.transform).rect.width;
        return infoWidth > 0f ? Mathf.Clamp(blockWidth * 0.92f / infoWidth, 0.4f, 1f) : 1f;
    }

    private void RefreshEntityInfo(Team team, Camera worldCamera, float scale)
    {
        foreach (var entity in controller.Context.GetMembers(team))
        {
            if (entity == null || entity.IsDead)
                continue;

            if (entityInfoDict.TryGetValue(entity, out var info) is false)
            {
                info = Instantiate(entityInfoTemplate, entityInfoLayer);
                info.Bind(entity);
                entityInfoDict.Add(entity, info);
            }

            info.Refresh(entityInfoLayer, worldCamera, entityInfoWorldOffset, scale);
        }
    }

    private void ClearEntityInfo()
    {
        foreach (var info in entityInfoDict.Values)
        {
            if (info != null)
                Destroy(info.gameObject);
        }

        entityInfoDict.Clear();
    }

    private void OnClickCard(int handIndex)
    {
        controller?.PlayCard(handIndex).Forget();
    }

    private void OnClickWait()
    {
        controller?.Wait().Forget();
    }

    private void OnClickPause()
    {
        GameManager.Instance.Flow.Pause();
    }

#if UNITY_EDITOR
    /// <summary>에디터 미리보기용: 가짜 데이터로 화면을 채운다. (BattleHUDBuilder.RenderPreview)</summary>
    public void FillPreview()
    {
        turnText.text = "Wave 1   Turn 3";
        energyText.text = "행동력 4 / 10";
        energyFill.anchorMax = new Vector2(0.4f, 1f);
        nextCardText.text = "후퇴";

        var previewCards = new[]
        {
            (SkillType.Normal, "베기", 1, 1, true),
            (SkillType.Active, "강타", 2, 1, true),
            (SkillType.Move, "전진", 1, 0, true),
            (SkillType.Active, "밀쳐내기", 5, 1, false),
        };

        for (int i = 0; i < previewCards.Length; i++)
        {
            var (type, cardName, cost, range, playable) = previewCards[i];
            var data = new SkillData { Id = i, Name = cardName, SkillType = type, Cost = cost, Range = range };
            var slot = Instantiate(cardSlotTemplate, cardContainer);
            slot.SetCard(new Skill(data, null), playable);
        }

        var enemyInfo = Instantiate(entityInfoTemplate, entityInfoLayer);
        enemyInfo.gameObject.SetActive(true);
        enemyInfo.SetHP(18, 30);
        enemyInfo.SetIntent(true, "슬라임 몸통박치기", SkillType.Normal);
        ((RectTransform)enemyInfo.transform).anchoredPosition = new Vector2(220f, 0f);

        var playerInfo = Instantiate(entityInfoTemplate, entityInfoLayer);
        playerInfo.gameObject.SetActive(true);
        playerInfo.SetHP(87, 100);
        playerInfo.SetIntent(false, string.Empty, SkillType.None);
        ((RectTransform)playerInfo.transform).anchoredPosition = new Vector2(-220f, 0f);
    }
#endif
}
