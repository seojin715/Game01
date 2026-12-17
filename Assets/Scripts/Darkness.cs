using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>어둠 기믹 설정. LevelPlayer 인스펙터에서 조절한다.</summary>
[Serializable]
public class DarkSettings
{
    [Tooltip("다시 밝아지는 데 걸리는 시간 (노래 시간, 초). Flicker Count가 0이면 어두워질 때도 이 시간을 쓴다.")]
    [Min(0.01f)] public float transitionTime = 0.6f;

    [Header("꺼질 때 깜빡임 (네온 불빛처럼)")]
    [Tooltip("완전히 꺼지기 전에 다시 켜지는 횟수 (Flicker Time 동안). 레벨에서 시간을 다르게 정하면 같은 빠르기로 깜빡이도록 횟수도 그만큼 늘거나 준다. 0이면 깜빡이지 않고 부드럽게 어두워진다.")]
    [Range(0, 12)] public int flickerCount = 4;

    [Tooltip("깜빡이기 시작해서 완전히 꺼지기까지 걸리는 시간 (노래 시간, 초). 레벨 데이터에 flickerTime이 있으면 그 값을 쓴다.")]
    [Min(0.05f)] public float flickerTime = 0.7f;

    [Tooltip("마지막으로 켜질 때의 밝기. 처음에는 거의 원래 밝기로 켜지고, 갈수록 이 밝기까지 약해진다.")]
    [Range(0f, 1f)] public float flickerEndBrightness = 0.6f;

    [Tooltip("깜빡일 때마다 완전히 꺼져 있는 최소 시간 (초). 길수록 확 꺼졌다 켜지는 느낌이 난다. 너무 짧으면 꺼진 것이 눈에 잘 안 보인다.")]
    [Range(0.01f, 0.3f)] public float flickerMinOffTime = 0.06f;

    [Tooltip("깜빡일 때마다 켜져 있는 최소 시간 (초). 너무 짧으면 켜진 것이 눈에 잘 안 보인다.")]
    [Range(0.01f, 0.3f)] public float flickerMinOnTime = 0.04f;

    [Tooltip("깜빡이는 간격과 밝기가 들쭉날쭉한 정도. 0이면 일정하게 깜빡이고, 1이면 네온이 꺼지듯 제멋대로 깜빡인다. 모양은 플레이할 때마다 새로 정해진다.")]
    [Range(0f, 1f)] public float flickerRandomness = 1f;

    [Tooltip("켜져 있는 동안 밝기가 지직거리며 흔들리는 정도. 0이면 흔들리지 않는다.")]
    [Range(0f, 1f)] public float flickerBuzz = 0.15f;

    [Header("빛")]
    [Tooltip("어두울 때 포탄과 발사기의 밝기. 1보다 크면 Bloom으로 빛난다.")]
    [Range(1f, 6f)] public float glowIntensity = 2.5f;

    [Tooltip("포탄과 발사기가 주변 격자 선을 비추는 거리 (칸 대비, 물체 가장자리에서부터)")]
    [Range(0f, 4f)] public float lightRadius = 0.8f;

    [Tooltip("하트가 주변 격자 선을 비추는 거리 (칸 대비, 하트 가운데에서부터)")]
    [Range(0f, 4f)] public float heartLightRadius = 1.2f;

    /// <summary>
    /// duration초 동안 깜빡이다 꺼지는 모양을 무작위로 하나 만든다.
    ///
    /// 네온이 꺼질 때처럼 세 가지를 섞는다: 파르르 짧게 깜빡임, 되살아나서 잠깐 버팀, 한동안 꺼져 있다가 살짝 켜짐.
    /// 처음에는 버티는 일이 많고, 갈수록 꺼져 있는 일이 많고 밝기도 약해진다. 마지막에는 길게 꺼졌다가 희미하게 한 번 켜지고 끝난다.
    /// </summary>
    public NeonFlicker CreateFlicker(float duration)
    {
        // 시간이 길어져도 느리게 껌뻑이지 않고 같은 빠르기로 깜빡이도록 횟수를 시간에 맞춘다.
        int count = Mathf.Max(1, Mathf.RoundToInt(flickerCount * duration / flickerTime));
        var flickers = new System.Collections.Generic.List<(float off, float on, float brightness)>();
        float total = 0f;

        for (int i = 0; i < count; i++)
        {
            float progress = count > 1 ? (float)i / (count - 1) : 1f;
            float strength = Mathf.Lerp(1f, flickerEndBrightness, progress * progress);

            float off, on, brightness;   // 꺼진 길이, 켜진 길이 (서로의 비율), 켜졌을 때 밝기
            float roll = Random.value;
            if (i == count - 1)
            {
                off = Random.Range(1.2f, 2.2f);
                on = Random.Range(0.25f, 0.5f);
                brightness = strength * Random.Range(0.7f, 1f);
            }
            else if (roll < Mathf.Lerp(0.4f, 0.1f, progress))
            {
                off = Random.Range(0.2f, 0.5f);   // 되살아나서 잠깐 버틴다.
                on = Random.Range(1.2f, 2.8f);
                brightness = strength * Random.Range(0.9f, 1f);
            }
            else if (roll > Mathf.Lerp(0.95f, 0.7f, progress))
            {
                off = Random.Range(0.9f, 1.8f);   // 한동안 꺼져 있다가 살짝 켜진다.
                on = Random.Range(0.25f, 0.5f);
                brightness = strength * Random.Range(0.75f, 1f);
            }
            else
            {
                off = Random.Range(0.15f, 0.45f);   // 파르르 짧게 깜빡인다.
                on = Random.Range(0.25f, 0.6f);
                brightness = strength * Random.Range(0.75f, 1f);
            }

            off = Mathf.Lerp(0.5f, off, flickerRandomness);
            on = Mathf.Lerp(0.5f, on, flickerRandomness);
            flickers.Add((off, on, Mathf.Lerp(strength, brightness, flickerRandomness)));
            total += off + on;
        }

        // 꺼질 때와 켜질 때의 최소 시간을 먼저 떼어 주고, 남은 시간을 위에서 정한 비율로 나눈다.
        // 최소 시간이 전체의 3/4을 넘으면 함께 줄여서, 들쭉날쭉해질 여유를 남긴다.
        float fit = Mathf.Min(1f, duration * 0.75f / (count * (flickerMinOffTime + flickerMinOnTime)));
        float minOff = flickerMinOffTime * fit;
        float minOn = flickerMinOnTime * fit;
        float perLength = (duration - (minOff + minOn) * count) / total;

        var pattern = new NeonFlicker(duration, flickerBuzz);
        foreach (var (off, on, brightness) in flickers)
        {
            pattern.Add(minOff + off * perLength, 1f);   // 늘 완전히 꺼진다.
            pattern.Add(minOn + on * perLength, 1f - brightness);
        }
        return pattern;
    }
}

/// <summary>
/// 네온 불빛이 깜빡이다 꺼지는 모양 하나. (DarkSettings.CreateFlicker가 만든다)
/// 만들 때 한 번만 무작위로 정해 두고, 그 뒤로는 노래 시간만으로 밝기를 계산한다. 그래서 슬로우가 걸려도 어긋나지 않는다.
/// </summary>
public class NeonFlicker
{
    const float FadeOut = 0.006f;   // 꺼질 때 빛이 남는 시간 (초). 길면 다 꺼지기 전에 다시 켜져서 덜 꺼진 것처럼 보인다.
    const float FadeIn = 0.004f;
    const float BuzzRate = 30f;     // 켜져 있는 동안 지직거리는 빠르기

    readonly System.Collections.Generic.List<(float length, float darkness)> steps
        = new System.Collections.Generic.List<(float, float)>();
    readonly float duration;
    readonly float buzz;
    readonly float seed = Random.value * 100f;

    public NeonFlicker(float duration, float buzz)
    {
        this.duration = duration;
        this.buzz = buzz;
    }

    /// <summary>구간 하나를 뒤에 붙인다. (length초 동안 darkness만큼 어둡다)</summary>
    public void Add(float length, float darkness) => steps.Add((length, darkness));

    /// <summary>깜빡이기 시작한 뒤 elapsed초가 지났을 때 어두운 정도 (0~1)</summary>
    public float DarknessAt(float elapsed)
    {
        if (elapsed < 0f) return 0f;

        float from = 0f;        // 바로 앞 구간의 어두운 정도
        float to = 1f;          // 다 지나면 꺼진 채로 끝난다.
        float start = duration;
        float passed = 0f;
        foreach (var (length, darkness) in steps)
        {
            float stepStart = passed;
            passed += length;
            if (elapsed < passed)
            {
                to = darkness;
                start = stepStart;
                break;
            }
            from = darkness;
        }

        // 켜져 있는 동안 밝기가 조금씩 흔들린다. (지직거림)
        to += (1f - to) * buzz * Mathf.PerlinNoise(elapsed * BuzzRate, seed);

        // 꺼질 때는 빛이 아주 잠깐 남고, 켜질 때는 거의 바로 켜진다.
        float fade = 1f - Mathf.Exp(-(elapsed - start) / (to > from ? FadeOut : FadeIn));
        return Mathf.Clamp01(Mathf.Lerp(from, to, fade));
    }
}

/// <summary>
/// 어둠 기믹의 상태와 빛 목록. 격자 선 셰이더(ProjectZ/DarkGridLine)에 전역 값으로 넘긴다.
///
/// LevelPlayer가 매 프레임 Begin으로 어두운 정도를 정하고, 포탄·발사기·하트 자리에 빛을 더한 뒤 Apply로 넘긴다.
/// 어두우면 격자 선은 빛이 닿는 곳만 보인다.
/// </summary>
public static class Darkness
{
    /// <summary>한 번에 넘길 수 있는 빛 개수. 셰이더의 MAX_DARK_LIGHTS와 같아야 한다.</summary>
    public const int MaxLights = 64;

    /// <summary>지금 어두운 정도 (0 = 보통, 1 = 완전히 어두움)</summary>
    public static float Level { get; private set; }

    static readonly Vector4[] lightA = new Vector4[MaxLights];   // 시작 x, y, 반지름, 세기
    static readonly Vector4[] lightB = new Vector4[MaxLights];   // 끝 x, y
    static int count;

    static readonly int DarknessId = Shader.PropertyToID("_Darkness");
    static readonly int CountId = Shader.PropertyToID("_DarkLightCount");
    static readonly int LightAId = Shader.PropertyToID("_DarkLightA");
    static readonly int LightBId = Shader.PropertyToID("_DarkLightB");

    /// <summary>이번 프레임의 어두운 정도를 정하고 빛 목록을 비운다.</summary>
    public static void Begin(float level)
    {
        Level = Mathf.Clamp01(level);
        count = 0;
    }

    /// <summary>점 하나에서 radius(월드 단위)까지 비추는 빛</summary>
    public static void AddPoint(Vector2 position, float radius, float intensity) => AddSegment(position, position, radius, intensity);

    /// <summary>선분 전체에서 radius까지 비추는 빛 (레이저처럼 긴 것)</summary>
    public static void AddSegment(Vector2 from, Vector2 to, float radius, float intensity)
    {
        if (count >= MaxLights || intensity <= 0f || radius <= 0f) return;
        lightA[count] = new Vector4(from.x, from.y, radius, Mathf.Clamp01(intensity));
        lightB[count] = new Vector4(to.x, to.y, 0f, 0f);
        count++;
    }

    /// <summary>모은 빛과 어두운 정도를 셰이더에 넘긴다.</summary>
    public static void Apply()
    {
        Shader.SetGlobalFloat(DarknessId, Level);
        Shader.SetGlobalFloat(CountId, count);
        Shader.SetGlobalVectorArray(LightAId, lightA);
        Shader.SetGlobalVectorArray(LightBId, lightB);
    }

    // 지난 플레이에서 어두운 채로 멈췄어도 새 플레이는 밝게 시작한다. (전역 셰이더 값은 플레이가 끝나도 남는다)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        Begin(0f);
        Apply();
    }
}
