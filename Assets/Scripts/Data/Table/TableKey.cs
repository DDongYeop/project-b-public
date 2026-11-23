/// <summary>
/// CSV 테이블의 Addressables 주소. (Assets/Data 폴더가 Addressables에 등록되어 있음)
/// </summary>
public static class TableKey
{
    private const string Root = "Assets/Data/Table/";

    public const string ProjectSetting = Root + "ProjectSetting.csv";
    public const string Status = Root + "Status.csv";
    public const string Entity = Root + "Entity.csv";
    public const string EntityStat = Root + "EntityStat.csv";
    public const string Stage = Root + "Stage.csv";
    public const string StagePlatform = Root + "StagePlatform.csv";
    public const string StageWave = Root + "StageWave.csv";
    public const string StageWaveMonster = Root + "StageWaveMonster.csv";
}
