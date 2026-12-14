using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 8비트풍 효과음을 코드로 합성해 WAV로 저장한다 (외부 에셋·생성 서비스 없이).
/// 메뉴 Tools > Project B > Sound > Generate SFX. 소리를 바꾸려면 아래 레시피를 고치고 다시 실행.
/// 파일 이름 = SoundKey의 주소 (Assets/Assets/Sound/Sfx_*.wav, Addressables 폴더에 포함됨).
/// </summary>
public static class SfxGenerator
{
    private const int SampleRate = 44100;

    private enum Wave { Square, Triangle, Sine, Noise }

    [MenuItem("Tools/Project B/Sound/Generate SFX")]
    public static void GenerateAll()
    {
        var recipes = new Dictionary<string, Func<float[]>>
        {
            { SoundKey.Click, () => Tone(Wave.Square, 0.05f, 900f, 900f, 0.25f, duty: 0.25f) },
            { SoundKey.Hit, () => Mix(Tone(Wave.Noise, 0.09f, 0f, 0f, 0.45f), Tone(Wave.Square, 0.12f, 220f, 70f, 0.35f)) },
            { SoundKey.Crit, () => Mix(Tone(Wave.Noise, 0.16f, 0f, 0f, 0.55f), Tone(Wave.Square, 0.22f, 520f, 90f, 0.4f)) },
            { SoundKey.Miss, () => Tone(Wave.Noise, 0.16f, 0f, 0f, 0.16f, attack: 0.06f) },
            { SoundKey.Evade, () => Tone(Wave.Sine, 0.13f, 300f, 950f, 0.4f) },
            { SoundKey.Heal, () => Sequence(0.07f, Wave.Triangle, 0.45f, Note.C5, Note.E5, Note.G5, Note.C6) },
            { SoundKey.Death, () => Tone(Wave.Square, 0.38f, 420f, 55f, 0.35f, vibrato: 18f) },
            { SoundKey.Victory, () => Concat(Sequence(0.09f, Wave.Square, 0.3f, Note.C5, Note.E5, Note.G5), Tone(Wave.Square, 0.45f, Note.C6, Note.C6, 0.3f, vibrato: 6f)) },
            { SoundKey.Defeat, () => Concat(Sequence(0.18f, Wave.Triangle, 0.45f, Note.G4, Note.E4), Tone(Wave.Triangle, 0.5f, Note.C4, Note.C4 * 0.94f, 0.45f)) },
            { SoundKey.Reward, () => Concat(Tone(Wave.Square, 0.07f, Note.B5, Note.B5, 0.28f, duty: 0.25f), Tone(Wave.Square, 0.28f, Note.E6, Note.E6, 0.28f, duty: 0.25f)) },
            { SoundKey.LevelUp, () => Sequence(0.06f, Wave.Square, 0.28f, Note.C5, Note.E5, Note.G5, Note.C6, Note.E6, Note.G6) },
        };

        foreach (var pair in recipes)
        {
            var path = pair.Key;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            WriteWav(path, pair.Value());
        }

        AssetDatabase.Refresh();
        Debug.Log($"[SfxGenerator] 효과음 {recipes.Count}개 생성: {Path.GetDirectoryName(SoundKey.Click)}");
    }

    // ---------- 음 ----------

    private static class Note
    {
        public const float C4 = 261.63f, E4 = 329.63f, G4 = 392.00f;
        public const float C5 = 523.25f, E5 = 659.25f, G5 = 783.99f, B5 = 987.77f;
        public const float C6 = 1046.50f, E6 = 1318.51f, G6 = 1567.98f;
    }

    /// <summary>한 음: 주파수를 startHz → endHz로 미끄러뜨리고, 짧게 올라갔다 끝까지 줄어든다</summary>
    private static float[] Tone(Wave wave, float seconds, float startHz, float endHz, float volume,
        float duty = 0.5f, float attack = 0.004f, float vibrato = 0f)
    {
        int count = Mathf.CeilToInt(seconds * SampleRate);
        var samples = new float[count];
        var random = new System.Random(count);   // 같은 레시피 = 같은 소리
        double phase = 0d;
        float held = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float hz = Mathf.Lerp(startHz, endHz, t);
            if (vibrato > 0f)
                hz *= 1f + 0.03f * Mathf.Sin(2f * Mathf.PI * vibrato * i / SampleRate);

            phase += hz / SampleRate;
            float p = (float)(phase - Math.Floor(phase));

            float value = wave switch
            {
                Wave.Square => p < duty ? 1f : -1f,
                Wave.Triangle => 4f * Mathf.Abs(p - 0.5f) - 1f,
                Wave.Sine => Mathf.Sin(2f * Mathf.PI * p),
                _ => i % 3 == 0 ? (held = (float)(random.NextDouble() * 2d - 1d)) : held,   // 살짝 거친 노이즈
            };

            float time = (float)i / SampleRate;
            float envelope = Mathf.Min(1f, time / attack) * Mathf.Pow(1f - t, 1.6f);
            samples[i] = value * envelope * volume;
        }

        return samples;
    }

    private static float[] Sequence(float noteSeconds, Wave wave, float volume, params float[] notes)
    {
        var parts = new List<float[]>();
        foreach (var hz in notes)
            parts.Add(Tone(wave, noteSeconds, hz, hz, volume, duty: 0.25f));
        return Concat(parts.ToArray());
    }

    private static float[] Concat(params float[][] parts)
    {
        var result = new List<float>();
        foreach (var part in parts)
            result.AddRange(part);
        return result.ToArray();
    }

    private static float[] Mix(params float[][] parts)
    {
        int length = 0;
        foreach (var part in parts)
            length = Mathf.Max(length, part.Length);

        var result = new float[length];
        foreach (var part in parts)
        {
            for (int i = 0; i < part.Length; i++)
                result[i] += part[i];
        }

        return result;
    }

    // ---------- WAV (16bit mono PCM) ----------

    private static void WriteWav(string path, float[] samples)
    {
        using var stream = new FileStream(path, FileMode.Create);
        using var writer = new BinaryWriter(stream);
        int dataSize = samples.Length * 2;

        writer.Write(new[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + dataSize);
        writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        writer.Write(16);
        writer.Write((short)1);             // PCM
        writer.Write((short)1);             // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);       // byte rate
        writer.Write((short)2);             // block align
        writer.Write((short)16);            // bits
        writer.Write(new[] { 'd', 'a', 't', 'a' });
        writer.Write(dataSize);
        foreach (var sample in samples)
            writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue));
    }
}
