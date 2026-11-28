using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비의 스테이지 한 칸: 이름, 웨이브 수, 등장 몬스터, 출전 버튼</summary>
public class UIStageSlot : UIElement
{
    [SerializeField] private TextMeshProUGUI nameText = null;
    [SerializeField] private TextMeshProUGUI infoText = null;
    [SerializeField] private TextMeshProUGUI monsterText = null;
    [SerializeField] private Button playButton = null;

    public void Set(StageData stage, Action<StageData> onSelect)
    {
        gameObject.SetActive(true);

        int waveCount = GlobalInfoStorage.GetInfoStorage<StageWaveInfoStorage>().GetListByStageId(stage.Id).Count;
        nameText.text = stage.Name;
        infoText.text = $"웨이브 {waveCount}";
        monsterText.text = GetMonsterNames(stage.Id);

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
