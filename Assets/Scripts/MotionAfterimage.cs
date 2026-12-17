using UnityEngine;

/// <summary>
/// 잔상형 모션 블러의 강도. 피격 뒤 무적 동안 켜진다.
/// 포스터 촬영 도구(PosterCapture)도 따로 켜거나 화면을 멈출 수 있다.
///
/// 실제로 화면을 섞어 그리는 것은 AfterimageRendererFeature이고,
/// Renderer2D에 그 기능이 붙어 있어야 화면에 보인다. 이 클래스는 강도만 정한다.
/// </summary>
public static class MotionAfterimage
{
    static float strength;
    static float posterStrength;

    /// <summary>
    /// 지난 화면을 남기는 정도 (0 ~ 0.97, 초당 60프레임 기준).
    /// 0이면 꺼지고, 클수록 꼬리가 길어진다.
    /// </summary>
    public static float Strength
    {
        get => strength;
        set => strength = Mathf.Clamp(value, 0f, 0.97f);
    }

    /// <summary>포스터 촬영 도구가 켠 잔상 세기. 피격 잔상(Strength)과 둘 중 큰 값을 쓴다.</summary>
    public static float PosterStrength
    {
        get => posterStrength;
        set => posterStrength = Mathf.Clamp(value, 0f, 0.97f);
    }

    /// <summary>켜면 화면을 지금 모습(잔상 포함) 그대로 멈춘다. 새 화면을 섞지 않고 기억해 둔 화면만 보여 준다.</summary>
    public static bool Frozen;

    /// <summary>
    /// 이번 프레임에 지난 화면을 남길 비율.
    /// 프레임 속도가 달라도 1초 동안 남는 정도가 같도록 환산한다.
    /// </summary>
    public static float FramePersistence
    {
        get
        {
            if (Frozen) return 1f;   // 지난 화면만 남기면 화면이 그대로 멈춘다.

            float s = Mathf.Max(strength, posterStrength);
            if (s <= 0f) return 0f;
            return Mathf.Pow(s, Time.unscaledDeltaTime * 60f);
        }
    }

    // 지난 플레이에서 켜진 채로 멈췄어도 새 플레이는 꺼진 상태로 시작한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        strength = 0f;
        posterStrength = 0f;
        Frozen = false;
    }
}
