using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 게임과 노래를 함께 잠깐 느리게 했다가 원래 속도로 되돌린다.
///
/// 게임 시간(Time.timeScale)과 노래 속도(pitch)를 항상 같은 값으로 바꾼다.
/// 노래 시계는 노래 속도대로 흐르므로, 느려진 동안에도 게임과 노래가 어긋나지 않는다.
/// 슬로우 진행 자체는 실제 시간으로 잰다. (느려진 시간으로 재면 슬로우가 길어지기 때문)
/// </summary>
public class SlowMotion : MonoBehaviour
{
    [Header("참조")]
    [Tooltip("비워 두면 씬에서 SongClock을 찾아 쓴다.")]
    public SongClock clock;

    [Header("슬로우")]
    [Tooltip("느려졌다가 원래 속도로 돌아오기까지 걸리는 시간 (실제 초)")]
    [Min(0.01f)] public float duration = 0.7f;

    [Tooltip("가장 느려졌을 때의 속도. 0.5면 절반 속도이고 노래 음도 그만큼 낮아진다.")]
    [Range(0.05f, 1f)] public float slowestSpeed = 0.3f;

    [Tooltip("시간(0~1)에 따른 느려짐 정도. 1이면 가장 느리고 0이면 원래 속도다.\n기본값은 빠르게 느려졌다가 천천히 돌아온다.")]
    public AnimationCurve slowOverTime = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.15f, 1f),
        new Keyframe(1f, 0f));

    [Header("게임오버")]
    [Tooltip("게임오버 때 게임과 노래가 느려지다가 완전히 멈추기까지 걸리는 시간 (실제 초)")]
    [Min(0.01f)] public float stopDuration = 1.5f;

    [Tooltip("시간(0~1)에 따른 느려짐 정도. 0이면 원래 속도, 1이면 멈춤.\n기본값은 피격 때처럼 빠르게 느려진 뒤 천천히 멈춘다.")]
    public AnimationCurve stopOverTime = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.15f, 0.7f),
        new Keyframe(1f, 1f));

    [Header("테스트")]
    [Tooltip("켜면 아래 키로 슬로우만 따로 걸어 볼 수 있다. 피격 때는 PlayerHealth가 자동으로 건다.")]
    public bool enableTestKey = true;

    public Key testKey = Key.T;

    /// <summary>슬로우가 진행 중인지</summary>
    public bool IsActive { get; private set; }

    /// <summary>지금 적용 중인 속도 (1이 원래 속도)</summary>
    public float CurrentSpeed { get; private set; } = 1f;

    /// <summary>게임오버로 느려지다가 완전히 멈췄는지</summary>
    public bool IsStopped { get; private set; }

    float elapsed;
    bool wasPaused;
    bool stopping;      // 게임오버로 느려지는 중
    float stopElapsed;

    void Awake()
    {
        if (clock == null) clock = FindAnyObjectByType<SongClock>();
    }

    /// <summary>슬로우를 건다. 진행 중에 다시 부르면 처음부터 다시 시작한다.</summary>
    public void Trigger()
    {
        elapsed = 0f;
        IsActive = true;
    }

    /// <summary>게임오버: 게임과 노래가 느려지다가 멈춘다. 다 멈추면 노래 시계를 일시정지한다.</summary>
    public void SlowToStop()
    {
        if (stopping || IsStopped) return;
        stopping = true;
        stopElapsed = 0f;
        IsActive = false;   // 피격 슬로우보다 먼저 적용한다.
    }

    void Update()
    {
        // 노래가 일시정지면 게임 시간도 멈춘다. 풀리면 멈추기 전 속도로 돌아가고, 슬로우도 멈췄던 데서 이어 간다.
        bool paused = clock != null && clock.IsPaused;
        if (paused)
        {
            Time.timeScale = 0f;
            wasPaused = true;
            return;
        }
        if (wasPaused)
        {
            wasPaused = false;
            Time.timeScale = CurrentSpeed * LevelPreview.Speed;
        }

        if (IsStopped) return;
        if (stopping)
        {
            stopElapsed += Time.unscaledDeltaTime;
            float s = stopElapsed / stopDuration;
            if (s >= 1f)
            {
                // 다 멈췄으면 노래도 그 자리에서 멈춰 둔다. (다음 프레임부터는 위의 일시정지가 게임 시간을 0으로 둔다)
                stopping = false;
                IsStopped = true;
                ApplySpeed(0f);
                if (clock != null) clock.SetPaused(true);
                return;
            }
            ApplySpeed(Mathf.Lerp(1f, 0f, Mathf.Clamp01(stopOverTime.Evaluate(s))));
            return;
        }

        if (enableTestKey)
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[testKey].wasPressedThisFrame) Trigger();
        }

        if (!IsActive)
        {
            // 레벨 에디터 미리보기에서 고른 속도를 바로 반영한다. (평소 게임은 건드리지 않는다)
            if (LevelPreview.Active) ApplySpeed(1f);
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        float t = elapsed / duration;

        if (t >= 1f)
        {
            IsActive = false;
            ApplySpeed(1f);
            return;
        }

        float amount = Mathf.Clamp01(slowOverTime.Evaluate(t));
        ApplySpeed(Mathf.Lerp(1f, slowestSpeed, amount));
    }

    /// <summary>게임 시간과 노래 속도를 같은 값으로 맞춘다. 미리보기 속도를 곱해서 슬로우와 함께 쓸 수 있다.</summary>
    void ApplySpeed(float speed)
    {
        CurrentSpeed = speed;
        SetGameSpeed(speed * LevelPreview.Speed);
    }

    void SetGameSpeed(float speed)
    {
        Time.timeScale = speed;
        if (clock != null) clock.SetSpeed(speed);
    }

    void OnDisable()
    {
        // 꺼지거나 플레이를 멈출 때 느린 상태로 남지 않게 되돌린다.
        IsActive = false;
        CurrentSpeed = 1f;
        SetGameSpeed(1f);
    }
}
