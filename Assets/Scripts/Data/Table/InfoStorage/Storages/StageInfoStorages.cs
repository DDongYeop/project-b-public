using System.Collections.Generic;

// 스테이지 관련 전용 저장소.
// 사용: GlobalInfoStorage.GetInfoStorage<StageWaveMonsterInfoStorage>().GetListByWave(stageId, waveIndex)

/// <summary>StagePlatform.csv</summary>
public class StagePlatformInfoStorage : InfoStorage<StagePlatformData>
{
    public IReadOnlyList<StagePlatformData> GetListByStageId(int stageId) => GetAllBy(nameof(StagePlatformData.StageId), stageId);
}

/// <summary>StageWave.csv</summary>
public class StageWaveInfoStorage : InfoStorage<StageWaveData>
{
    public IReadOnlyList<StageWaveData> GetListByStageId(int stageId) => GetAllBy(nameof(StageWaveData.StageId), stageId);

    public bool HasWave(int stageId, byte waveIndex)
    {
        foreach (var wave in GetListByStageId(stageId))
        {
            if (wave.WaveIndex == waveIndex)
                return true;
        }

        return false;
    }
}

/// <summary>StageWaveMonster.csv</summary>
public class StageWaveMonsterInfoStorage : InfoStorage<StageWaveMonsterData>
{
    private readonly Dictionary<(int stageId, byte waveIndex), List<StageWaveMonsterData>> waveCache = new();

    /// <summary>한 웨이브의 몬스터 (캐싱)</summary>
    public IReadOnlyList<StageWaveMonsterData> GetListByWave(int stageId, byte waveIndex)
    {
        if (waveCache.TryGetValue((stageId, waveIndex), out var list) is false)
        {
            list = new List<StageWaveMonsterData>();
            foreach (var monster in GetAllBy(nameof(StageWaveMonsterData.StageId), stageId))
            {
                if (monster.WaveIndex == waveIndex)
                    list.Add(monster);
            }

            waveCache[(stageId, waveIndex)] = list;
        }

        return list;
    }

    public override void Clear()
    {
        base.Clear();
        waveCache.Clear();
    }
}
