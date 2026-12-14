using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 첫 전투 안내. 첫 스테이지를 아직 깨지 않았고, 이 기기에서 본 적이 없으면 전투 시작 때 한 번 보여 준다.
/// 다시 보기: 일시정지 팝업의 "도움말". 본 기록은 기기에만 남긴다 (게임 진행 데이터가 아니라서 PlayerPrefs).
/// </summary>
public static class BattleTutorial
{
    private const string SeenKey = "ProjectB.Tutorial.Battle";

    public readonly struct Page
    {
        public readonly string Title;
        public readonly string Body;

        public Page(string title, string body)
        {
            Title = title;
            Body = body;
        }
    }

    public static readonly IReadOnlyList<Page> Pages = new[]
    {
        new Page("턴 진행",
            "아래 손패에서 카드를 1장 누르면 행동하고 내 턴이 끝납니다.\n그다음 몬스터들이 가까운 순서로 한 번씩 행동합니다."),
        new Page("행동력",
            "카드마다 필요한 <color=#4DA6FF>행동력</color>이 있습니다.\n행동력은 내 턴이 돌아올 때, 몬스터를 쓰러뜨릴 때 찹니다.\n쓸 카드가 마땅치 않으면 <b>대기</b>로 턴을 넘기세요. 맨 왼쪽 카드가 덱 뒤로 갑니다."),
        new Page("적의 다음 행동",
            "몬스터 발밑에 <b>다음 행동</b>이 보입니다.\n공격은 같은 줄로 날아옵니다.\n<b>점프</b>는 붙어서 하는 공격을, <b>숙이기</b>는 떨어져서 하는 공격을 피합니다."),
        new Page("덱",
            "덱의 카드 8장은 정해진 순서대로 손패에 들어옵니다.\n로비의 <b>덱</b> 탭에서 카드와 순서를, <b>상점</b>에서 새 카드를 얻을 수 있습니다."),
    };

    public static bool HasSeen
    {
        get => PlayerPrefs.GetInt(SeenKey, 0) == 1;
    }

    /// <summary>첫 스테이지이고 아직 못 깼고 안내를 본 적이 없을 때</summary>
    public static bool ShouldShow(StageData stage)
    {
        if (stage == null || HasSeen)
            return false;

        var stages = GlobalInfoStorage.GetAllStageData();
        return stages.Count > 0 && stages[0] == stage && GameManager.Instance.PlayerData.GetStageRecord(stage.Id) == null;
    }

    public static void MarkSeen()
    {
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
    }

    /// <summary>개발용: 다시 처음처럼</summary>
    public static void ResetSeen()
    {
        PlayerPrefs.DeleteKey(SeenKey);
        PlayerPrefs.Save();
    }
}
