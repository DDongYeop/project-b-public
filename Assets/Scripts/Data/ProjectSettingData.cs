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

    // 카드 성장
    public float CardLevelPowerRate = 0.1f;     // 카드 레벨 1당 피해·회복 증가 (0.1 = +10%)

    // 전장 줄 (위아래)
    public int LaneCount = 3;               // 줄 수. 가운데 줄 = LaneCount / 2
    public float LaneSpacing = 3f;          // 줄 사이 간격 (월드 단위)

    // 난이도
    public float WaveClearHealRate = 0.3f;  // 웨이브를 깰 때마다 최대 HP의 이 비율만큼 회복
}
