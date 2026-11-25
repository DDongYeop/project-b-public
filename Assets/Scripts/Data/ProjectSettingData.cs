public class ProjectSettingData
{
    public int DefaultStageId = 0;
    public int DefaultPlayerEntityId = 0;
    public string HUDWaveIconAddress = string.Empty;

    // 전투 (행동력·카드)
    public int WaveEnergy = 5;      // 웨이브 시작마다 충전
    public int KillEnergy = 1;      // 몬스터 처치마다 충전
    public int TurnEnergy = 1;      // 내 턴이 돌아올 때마다 충전 (웨이브 첫 턴은 WaveEnergy만)
    public int MaxEnergy = 10;
    public int HandSize = 4;        // 손패 장수
}
