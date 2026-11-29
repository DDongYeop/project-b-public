using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비의 스테이지 한 칸: 이름, 웨이브 수·클리어 기록, 등장 몬스터, 출전 버튼 (잠기면 흐리게 + "잠김")</summary>
public class UIStageSlot : UIElement
{
    private const float LockedAlpha = 0.45f;
    private const string PlayLabel = "출전";
    private const string LockedLabel = "잠김";
    private const string ClearedColorTag = "<color=#7CDB8A>";

    [SerializeField] private TextMeshProUGUI nameText = null;
    [SerializeField] private TextMeshProUGUI infoText = null;
    [SerializeField] private TextMeshProUGUI monsterText = null;
    [SerializeField] private Button playButton = null;
    [SerializeField] private TextMeshProUGUI playButtonLabel = null;
    [SerializeField] private CanvasGroup canvasGroup = null;

    public void Set(StageData stage, StageRecord record, bool isUnlocked, Action<StageData> onSelect)
    {
        gameObject.SetActive(true);

        int waveCount = GlobalInfoStorage.GetInfoStorage<StageWaveInfoStorage>().GetListByStageId(stage.Id).Count;
        nameText.text = stage.Name;
        infoText.text = record != null && record.ClearCount > 0
            ? $"웨이브 {waveCount}   {ClearedColorTag}클리어 · 최고 {record.BestTurn}턴</color>"
            : $"웨이브 {waveCount}";
        monsterText.text = isUnlocked ? GetMonsterNames(stage.Id) : "이전 스테이지를 클리어하면 열립니다";

        playButton.interactable = isUnlocked;
        if (playButtonLabel != null)
            playButtonLabel.text = isUnlocked ? PlayLabel : LockedLabel;
        if (canvasGroup != null)
            canvasGroup.alpha = isUnlocked ? 1f : LockedAlpha;

        BindButton(playButton, () => onSelect?.Invoke(stage));
    }

    /// <summary>등장 몬스터 이름 (중복 제거, 등장 순서)</summary>
    private static string GetMonsterNames(int stageId)
    {
        var names = new List<string>();
        foreach (var monster in GlobalInfoStorage.GetAllStageWaveMonsterData())
        {
            if (monster.StageId != stageId)
                continue;

            var entity = GlobalInfoStorage.GetEntityData(monster.EntityId);
            if (entity != null && names.Contains(entity.Name) is false)
                names.Add(entity.Name);
        }

        return names.Count > 0 ? string.Join(" · ", names) : "-";
    }
}
