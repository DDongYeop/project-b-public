// 전역 네임스페이스: 공유 데이터 클래스(CardData.cs 등)가 GlobalInfoStorage를 이름 그대로 부른다.
using ProjectB.Server.Tables;

/// <summary>
/// 공유 데이터 클래스(CardData 등)가 부르는 GlobalInfoStorage를 서버 테이블로 연결하는 최소 구현.
/// (Unity의 GlobalInfoStorage는 Addressables를 써서 서버에서 컴파일할 수 없다)
/// </summary>
public static class GlobalInfoStorage
{
    public static ServerGameTables Tables { get; set; }

    public static StageData GetStageData(int uid) => Tables?.GetStage(uid);
    public static SkillData GetSkillData(int uid) => Tables?.GetSkill(uid);
}
