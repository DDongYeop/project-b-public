using System.Collections.Generic;

/// <summary>효과음 주소 (Addressables). 파일은 SfxGenerator가 만든다 (Tools > Project B > Sound > Generate SFX).</summary>
public static class SoundKey
{
    private const string Root = "Assets/Assets/Sound/";

    public const string Click = Root + "Sfx_Click.wav";
    public const string Hit = Root + "Sfx_Hit.wav";
    public const string Crit = Root + "Sfx_Crit.wav";
    public const string Miss = Root + "Sfx_Miss.wav";
    public const string Evade = Root + "Sfx_Evade.wav";
    public const string Heal = Root + "Sfx_Heal.wav";
    public const string Death = Root + "Sfx_Death.wav";
    public const string Victory = Root + "Sfx_Victory.wav";
    public const string Defeat = Root + "Sfx_Defeat.wav";
    public const string Reward = Root + "Sfx_Reward.wav";
    public const string LevelUp = Root + "Sfx_LevelUp.wav";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Click, Hit, Crit, Miss, Evade, Heal, Death, Victory, Defeat, Reward, LevelUp,
    };
}
