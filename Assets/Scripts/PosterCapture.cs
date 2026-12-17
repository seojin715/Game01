using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 포스터용 게임 장면을 찍는 도구. 빈 오브젝트에 붙여서 쓴다.
///
/// - 잔상 키: 화면 반전 없이 잔상 모션 블러만 켜고 끈다. (피격 때 켜지는 것과 같은 효과)
/// - 멈춤 키: 게임과 노래를 멈추고 화면도 지금 모습(잔상 포함) 그대로 둔다. 다시 누르면 멈춘 시간부터 이어 간다.
/// - 찍기 키: 지금 화면을 PNG로 저장한다. 크기는 Game 창 해상도와 같다.
/// - 빛 키: 장애물(포탄·발사기)과 격자 선을 1보다 밝게 그려 Bloom으로 빛나게 한다.
///
/// 잔상은 지난 화면을 기억해 섞는 방식이라, 해상도를 키워서 다시 그리는 superSize 캡처를 쓰면 잔상이 사라진다.
/// 그래서 크게 찍으려면 Game 창 해상도 자체를 포스터 크기로 맞춘다.
/// </summary>
public class PosterCapture : MonoBehaviour
{
    [Header("잔상 (모션 블러)")]
    [Tooltip("시작할 때부터 잔상을 켜 둘지")]
    public bool afterimageOnStart = true;

    [Tooltip("잔상 세기 (0 ~ 0.97). 클수록 꼬리가 길다. 피격 때 잔상이 더 세면 그쪽을 쓴다.")]
    [Range(0f, 0.97f)] public float afterimageStrength = 0.85f;

    [Header("빛 (Bloom)")]
    [Tooltip("시작할 때부터 장애물과 격자를 빛나게 할지")]
    public bool glowOnStart = true;

    [Tooltip("장애물(포탄, 발사기, 레이저 등) 밝기. 1이면 보통, 클수록 Bloom으로 더 번지며 빛난다. 반투명 경고는 빛나지 않는다.")]
    [Range(1f, 6f)] public float obstacleGlow = 2f;

    [Tooltip("격자 선 밝기. 1이면 보통, 클수록 더 빛난다.")]
    [Range(1f, 6f)] public float gridGlow = 1.6f;

    [Header("키")]
    [Tooltip("잔상 켜기/끄기")]
    public Key afterimageKey = Key.B;

    [Tooltip("게임과 노래 멈추기/이어 가기. 멈춘 동안 화면은 잔상째 그대로 있고, 다시 누르면 멈춘 시간부터 이어 간다.")]
    public Key freezeKey = Key.F;

    [Tooltip("지금 화면을 PNG로 저장")]
    public Key captureKey = Key.P;

    [Tooltip("장애물·격자 빛 켜기/끄기")]
    public Key glowKey = Key.G;

    [Header("참조")]
    [Tooltip("비워 두면 씬에서 SongClock을 찾아 쓴다. 멈출 때 노래와 시계를 같이 멈춘다.")]
    public SongClock clock;

    [Header("저장")]
    [Tooltip("사진을 저장할 폴더. 프로젝트 폴더(Assets 옆) 기준이고 git에는 올리지 않는다. 빌드한 게임에서는 persistentDataPath 안에 만든다.")]
    public string folder = "PosterShots";

    [Tooltip("파일 이름 앞부분. 뒤에 날짜와 시간이 붙는다.")]
    public string filePrefix = "poster";

    bool afterimageOn;
    bool glowOn;

    /// <summary>지금 장애물에 더할 밝기 (1이면 보통). LevelPlayer가 읽는다.</summary>
    public static float ObstacleGlow { get; private set; } = 1f;

    /// <summary>지금 격자 선에 더할 밝기 (1이면 보통). GridView가 읽는다.</summary>
    public static float GridGlow { get; private set; } = 1f;

    // 지난 플레이에서 켜진 채로 멈췄어도 새 플레이는 보통 밝기로 시작한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        ObstacleGlow = 1f;
        GridGlow = 1f;
    }

    void Start()
    {
        afterimageOn = afterimageOnStart;
        glowOn = glowOnStart;
        if (clock == null) clock = FindAnyObjectByType<SongClock>();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (Pressed(keyboard, afterimageKey))
            {
                afterimageOn = !afterimageOn;
                Debug.Log($"PosterCapture: 잔상 {(afterimageOn ? "켬" : "끔")}");
            }

            if (Pressed(keyboard, freezeKey)) SetFrozen(!MotionAfterimage.Frozen);

            if (Pressed(keyboard, captureKey)) Capture();

            if (Pressed(keyboard, glowKey))
            {
                glowOn = !glowOn;
                Debug.Log($"PosterCapture: 빛 {(glowOn ? "켬" : "끔")}");
            }
        }

        // 매 프레임 넣어 준다. (인스펙터에서 세기를 바꾸면 바로 반영)
        MotionAfterimage.PosterStrength = afterimageOn ? afterimageStrength : 0f;
        ObstacleGlow = glowOn ? obstacleGlow : 1f;
        GridGlow = glowOn ? gridGlow : 1f;
    }

    /// <summary>
    /// 게임을 멈추거나 이어 간다. 노래와 시계를 멈추면(SongClock) 게임 시간도 같이 멈추고(SlowMotion),
    /// 화면은 잔상째 그대로 둔다. 멈춘 화면에 같은 화면을 계속 섞으면 꼬리가 지워지기 때문이다.
    /// </summary>
    void SetFrozen(bool frozen)
    {
        MotionAfterimage.Frozen = frozen;
        if (clock != null) clock.SetPaused(frozen);
        Debug.Log(frozen
            ? $"PosterCapture: 멈춤 (노래 {(clock != null ? clock.SongTime : 0f):0.00}초)"
            : "PosterCapture: 이어 감");
    }

    static bool Pressed(Keyboard keyboard, Key key) => key != Key.None && keyboard[key].wasPressedThisFrame;

    /// <summary>지금 화면을 PNG로 저장한다. 실제 파일은 이번 프레임이 다 그려진 뒤에 써진다.</summary>
    void Capture()
    {
        string root = Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "..")) : Application.persistentDataPath;
        string dir = Path.Combine(root, string.IsNullOrWhiteSpace(folder) ? "PosterShots" : folder);
        Directory.CreateDirectory(dir);

        string path = Path.Combine(dir, $"{filePrefix}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        ScreenCapture.CaptureScreenshot(path);   // superSize는 쓰지 않는다. (잔상이 사라짐)
        Debug.Log($"PosterCapture: {Screen.width}x{Screen.height} 사진 저장 → {path}");
    }

    void OnDisable()
    {
        // 도구를 끄거나 플레이를 멈추면 잔상, 빛, 멈춤을 풀어 둔다.
        MotionAfterimage.PosterStrength = 0f;
        ObstacleGlow = 1f;
        GridGlow = 1f;
        if (MotionAfterimage.Frozen) SetFrozen(false);
    }
}
