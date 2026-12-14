using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>전투 결과: 클리어/패배, 진행 턴, 웨이브, 남은 HP + 다시하기/로비로</summary>
public class UIResultPopup : UIPopup
{
    private static readonly Color VictoryColor = new(0.96f, 0.72f, 0.28f);
    private static readonly Color DefeatColor = new(0.85f, 0.3f, 0.3f);

    [SerializeField] private Image titleBand = null;
    [SerializeField] private TextMeshProUGUI titleText = null;
    [SerializeField] private TextMeshProUGUI stageText = null;
    [SerializeField] private TextMeshProUGUI statsText = null;
    [SerializeField] private Button retryButton = null;
    [SerializeField] private Button lobbyButton = null;
    [SerializeField] private Button nextButton = null;
    [SerializeField] private TextMeshProUGUI rewardText = null;

    /// <param name="reward">클리어 보상 (패배면 null)</param>
    /// <param name="onNext">다음 스테이지로. null이면 버튼을 숨긴다 (패배·마지막 스테이지)</param>
    public void Show(BattleResult result, StageReward reward, Action onRetry, Action onLobby, Action onNext)
    {
        titleText.text = result.IsVictory ? "스테이지 클리어!" : "패배";
        titleBand.color = result.IsVictory ? VictoryColor : DefeatColor;
        stageText.text = result.StageName;
        statsText.text =
            $"진행 턴<pos=55%><b>{result.Turn}</b>\n" +
            $"웨이브<pos=55%><b>{result.ClearedWaves} / {result.TotalWaves}</b>\n" +
            $"남은 HP<pos=55%><b>{Mathf.CeilToInt(result.PlayerHP)} / {Mathf.CeilToInt(result.PlayerMaxHP)}</b>";

        BindButton(retryButton, () => onRetry?.Invoke());
        BindButton(lobbyButton, () => onLobby?.Invoke());

        if (rewardText != null)
            rewardText.text = FormatReward(reward);

        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(onNext != null);
            BindButton(nextButton, () => onNext?.Invoke());
        }
    }

    private static string FormatReward(StageReward reward)
    {
        if (reward == null)
            return "<color=#9AA0B4>보상 없음</color>";

        // 1줄: 골드 / 2줄~: 카드 (자동 줄바꿈)
        return $"<color=#F5B847>골드 +{reward.Gold}</color>\n" + FormatCards(reward.Cards);
    }

    private const char NoBreakSpace = '\u00A0';

    /// <summary>받은 카드 목록: "베기 ×2   찌르기 ×1 NEW" (상점 구매 결과에도 쓴다)</summary>
    public static string FormatCards(System.Collections.Generic.IReadOnlyList<RewardCard> cards)
    {
        var builder = new System.Text.StringBuilder();
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            var skill = GlobalInfoStorage.GetSkillData(card.CardId);
            if (i > 0)
                builder.Append("   ");
            // 이름 안에서 줄이 바뀌지 않게 (줄바꿈은 카드 사이에서만)
            var name = (skill?.Name ?? card.CardId.ToString()).Replace(' ', NoBreakSpace);
            builder.Append($"{name}{NoBreakSpace}×{card.Count}");
            if (card.IsNew)
                builder.Append($"{NoBreakSpace}<color=#7CDB8A>NEW</color>");
        }

        return builder.ToString();
    }
}
