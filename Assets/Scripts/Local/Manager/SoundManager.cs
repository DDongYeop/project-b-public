using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 효과음 재생. 로딩 때 SoundKey.All을 불러 두고, AudioSource 몇 개를 돌려 쓴다 (같은 소리가 겹쳐도 끊기지 않게).
/// 전투 소리는 BattleEvents를 듣고 낸다 (판정 코드는 소리를 모른다).
/// 켜고 끄기: IsOn (기기에 저장).
/// </summary>
public class SoundManager : IManager
{
    private const int SourceCount = 8;
    private const string SoundOnKey = "ProjectB.SoundOn";

    /// <summary>같은 소리를 이 시간(초) 안에 또 내지 않는다 (광역 공격으로 여러 명이 맞을 때)</summary>
    private const float SameSoundInterval = 0.05f;

    private readonly Dictionary<string, AudioClip> clips = new();
    private readonly Dictionary<string, float> lastPlayTime = new();
    private readonly List<AsyncOperationHandle<AudioClip>> handles = new();
    private readonly List<AudioSource> sources = new();
    private int nextSource = 0;

    public bool IsOn { get; private set; } = true;

    public void Awake()
    {
        IsOn = PlayerPrefs.GetInt(SoundOnKey, 1) == 1;

        var root = new GameObject("Sound").transform;
        root.SetParent(GameManager.Instance.transform, false);
        for (int i = 0; i < SourceCount; i++)
        {
            var source = root.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            sources.Add(source);
        }

        BattleEvents.Damaged += OnDamaged;
        BattleEvents.Evaded += OnEvaded;
        BattleEvents.Healed += OnHealed;
        BattleEvents.Died += OnDied;
    }

    public void Start()
    {
    }

    public void OnDestory()
    {
        BattleEvents.Damaged -= OnDamaged;
        BattleEvents.Evaded -= OnEvaded;
        BattleEvents.Healed -= OnHealed;
        BattleEvents.Died -= OnDied;

        foreach (var handle in handles)
        {
            if (handle.IsValid())
                GameManager.Instance.Resource.Release(handle);
        }

        handles.Clear();
        clips.Clear();
    }

    /// <summary>모든 효과음을 불러 둔다 (로딩 화면). 없는 파일은 경고만 남기고 넘어간다.</summary>
    public async UniTask LoadAsync()
    {
        foreach (var key in SoundKey.All)
        {
            if (clips.ContainsKey(key))
                continue;

            try
            {
                var (clip, handle) = await GameManager.Instance.Resource.LoadAsync<AudioClip>(key);
                handles.Add(handle);
                if (clip != null)
                    clips[key] = clip;
            }
            catch (System.Exception e)
            {
                Log.Warning(LogCategory.Resource, $"효과음을 불러오지 못했습니다: {key} ({e.Message})");
            }
        }
    }

    public void SetOn(bool isOn)
    {
        IsOn = isOn;
        PlayerPrefs.SetInt(SoundOnKey, isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <param name="pitchJitter">음높이를 ±이만큼 흔든다 (반복음이 덜 지루하게)</param>
    public void Play(string key, float volume = 1f, float pitchJitter = 0f)
    {
        if (IsOn is false || clips.TryGetValue(key, out var clip) is false)
            return;

        float now = Time.unscaledTime;
        if (lastPlayTime.TryGetValue(key, out float last) && now - last < SameSoundInterval)
            return;
        lastPlayTime[key] = now;

        var source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Count;
        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.PlayOneShot(clip, volume);
    }

    // ---------- 전투 ----------

    private void OnDamaged(EntityBaseFSM target, EntityBaseFSM attacker, DamageResult result)
    {
        if (result.IsMiss)
            Play(SoundKey.Miss, 0.8f, 0.1f);
        else if (result.IsCritical)
            Play(SoundKey.Crit, 1f, 0.05f);
        else
            Play(SoundKey.Hit, 0.9f, 0.12f);
    }

    private void OnEvaded(EntityBaseFSM target, EvadeType evade) => Play(SoundKey.Evade, 0.9f, 0.05f);

    private void OnHealed(EntityBaseFSM target, float amount) => Play(SoundKey.Heal, 0.8f);

    private void OnDied(EntityBaseFSM target) => Play(SoundKey.Death, 0.8f, 0.08f);
}

/// <summary>어디서나 짧게: GameSound.Play(SoundKey.Click)</summary>
public static class GameSound
{
    public static void Play(string key, float volume = 1f)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.Sound.Play(key, volume);
    }
}
