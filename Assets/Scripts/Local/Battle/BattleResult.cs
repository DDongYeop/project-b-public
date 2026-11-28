/// <summary>결과 화면에 보여줄 전투 결과</summary>
public readonly struct BattleResult
{
    public readonly bool IsVictory;
    public readonly string StageName;
    public readonly int Turn;
    public readonly int ClearedWaves;
    public readonly int TotalWaves;
    public readonly float PlayerHP;
    public readonly float PlayerMaxHP;

    public BattleResult(bool isVictory, string stageName, int turn, int clearedWaves, int totalWaves, float playerHP, float playerMaxHP)
    {
        IsVictory = isVictory;
        StageName = stageName;
        Turn = turn;
        ClearedWaves = clearedWaves;
        TotalWaves = totalWaves;
        PlayerHP = playerHP;
        PlayerMaxHP = playerMaxHP;
    }
}
