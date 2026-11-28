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

    public void Show(BattleResult result, Action onRetry, Action onLobby)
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
    }
}
