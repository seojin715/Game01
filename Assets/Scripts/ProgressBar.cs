using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 맨 위에 노래 진행도를 가로 막대 하나로 보여 준다.
///
/// 옅은 바탕 막대 위로, 채워진 막대가 왼쪽부터 노래 재생 위치(SongClock.SongTime / Length)만큼 늘어난다.
/// 막대 가운데에는 지나온 비율이 작은 흰 퍼센트 숫자(예: 47%)로 보인다.
/// 준비 시간(시계가 음수)에는 비어 있고, 카운트다운 중에는 숨겼다가 끝나면 서서히 나타난다.
/// 카메라가 비추는 영역을 기준으로 매 프레임 자리를 잡아서, 격자가 커져 카메라가 물러나도 화면 맨 위에 남는다.
/// 막대는 이 컴포넌트가 붙은 오브젝트의 자식이 아닌 별도 오브젝트 아래에 만든다. (붙인 오브젝트의 크기를 따라가지 않게)
/// </summary>
public class ProgressBar : MonoBehaviour
{
    [Header("모양 (월드 단위)")]
    [Tooltip("막대 두께")]
    [Min(0.005f)] public float height = 0.06f;

    [Tooltip("화면 맨 위에서 막대까지 거리")]
    [Min(0f)] public float topMargin = 0.18f;

    [Tooltip("화면 왼쪽·오른쪽 끝에서 막대 끝까지 거리")]
    [Min(0f)] public float sideMargin = 0.5f;

    [Header("색과 빛")]
    public Color color = Color.white;

    [Tooltip("바탕 막대(아직 지나지 않은 부분)의 불투명도")]
    [Range(0f, 1f)] public float trackAlpha = 0.25f;

    [Tooltip("채워진 막대의 밝기. 1보다 크면 Bloom이 번져서 빛난다.")]
    [Range(1f, 6f)] public float glowIntensity = 1.5f;

    [Header("퍼센트 숫자")]
    [Tooltip("막대 가운데에 지나온 비율을 퍼센트 숫자로 보여 줄지")]
    public bool showPercent = true;

    [Tooltip("퍼센트 숫자 크기 (화면 높이 1080 기준)")]
    [Min(6)] public int percentSize = 22;

    [Tooltip("퍼센트 숫자 색 (막대 색과 따로 정한다)")]
    public Color percentColor = Color.white;

    [Tooltip("퍼센트 숫자의 불투명도")]
    [Range(0f, 1f)] public float percentAlpha = 0.8f;

    [Tooltip("퍼센트 숫자에 쓸 폰트. 비워 두면 GameScreens의 폰트를 쓰고, 그것도 없으면 유니티 기본 폰트를 쓴다.")]
    public Font percentFont;

    [Tooltip("카운트다운이 끝난 뒤 막대가 서서히 나타나는 시간 (초)")]
    [Min(0.01f)] public float fadeInTime = 0.3f;

    [Tooltip("그리는 순서. 격자와 장애물보다 높게 둔다.")]
    public int sortingOrder = 50;

    [Header("참조 (비워 두면 씬에서 찾는다)")]
    public SongClock clock;

    [Tooltip("비워 두면 Main Camera를 쓴다.")]
    public Camera targetCamera;

    static readonly int ColorProperty = Shader.PropertyToID("_Color");

    Transform root;
    SpriteRenderer track;      // 바탕 막대 (화면 폭 전체)
    SpriteRenderer fill;       // 채워진 막대 (지나온 만큼)
    LevelPlayer levelPlayer;   // 레벨의 끝나는 시간을 읽는다
    Material fillMaterial;     // 채워진 막대를 1보다 밝게 그리는 머티리얼
    float shown;               // 나타난 정도 (0~1)
    Text percentText;          // 퍼센트 숫자 (화면 맨 위에 그리는 UI 글자)
    Outline percentOutline;    // 숫자 테두리 (채워진 막대 위에서도, 빈 바탕 위에서도 읽히게)
    int shownPercent = -1;     // 지금 글자에 적힌 값 (바뀔 때만 글자를 새로 만든다)

    void Awake()
    {
        if (clock == null) clock = FindAnyObjectByType<SongClock>();

        root = new GameObject("ProgressBar").transform;
        track = ShapeSprites.CreateSquare("Track", root, color, sortingOrder);
        fill = ShapeSprites.CreateSquare("Fill", root, color, sortingOrder + 1);

        // 렌더러 색은 1을 넘을 수 없으므로, 채워진 막대의 밝기는 머티리얼 색에 넣는다.
        fillMaterial = SpriteMaterial.Create("ProgressBarFill");
        if (fillMaterial != null) fill.sharedMaterial = fillMaterial;

        track.enabled = false;
        fill.enabled = false;
        BuildPercentText();
    }

    /// <summary>
    /// 퍼센트 숫자를 그릴 UI를 만든다. 일시정지 등 다른 화면(GameScreens, 순서 100)보다 아래에 그려져서 그 화면들에 가려진다.
    /// 화면 전체를 덮는 UI라 게임 화면 효과(반전, 빛 번짐)는 받지 않으므로, 반전 색은 매 프레임 직접 맞춘다.
    /// </summary>
    void BuildPercentText()
    {
        var canvasObject = new GameObject("ProgressPercent UI", typeof(RectTransform));
        canvasObject.transform.SetParent(root, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        var font = percentFont;
        if (font == null)
        {
            var screens = FindAnyObjectByType<GameScreens>();
            if (screens != null) font = screens.font;
        }
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        percentText = new GameObject("Percent", typeof(RectTransform)).AddComponent<Text>();
        percentText.transform.SetParent(canvasObject.transform, false);
        percentText.font = font;
        percentText.alignment = TextAnchor.MiddleCenter;   // 막대 가운데에 맞춘다.
        percentText.horizontalOverflow = HorizontalWrapMode.Overflow;
        percentText.verticalOverflow = VerticalWrapMode.Overflow;
        percentText.raycastTarget = false;
        percentOutline = percentText.gameObject.AddComponent<Outline>();
        percentOutline.effectDistance = new Vector2(1.5f, -1.5f);
        var rect = percentText.rectTransform;
        rect.anchorMin = Vector2.zero;   // 화면 왼쪽 아래 기준 픽셀 좌표로 놓는다.
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 50f);
        percentText.enabled = false;
    }

    /// <summary>퍼센트 숫자를 막대 가운데(월드 좌표 point)에 놓고 값을 적는다.</summary>
    void UpdatePercent(Camera cam, Vector3 point, float progress, float alpha)
    {
        if (percentText == null) return;
        percentText.enabled = showPercent && alpha > 0f;
        if (!percentText.enabled) return;

        int percent = Mathf.FloorToInt(progress * 100f);
        if (percent != shownPercent)
        {
            shownPercent = percent;
            percentText.text = percent + "%";
        }

        percentText.fontSize = Mathf.Max(1, Mathf.RoundToInt(percentSize * Screen.height / 1080f));   // 화면 높이에 맞춘다.
        Vector3 screen = cam.WorldToScreenPoint(point);
        percentText.rectTransform.anchoredPosition = new Vector2(Mathf.Round(screen.x), Mathf.Round(screen.y));
        Color c = ScreenInvert.Apply(percentColor);   // 무적 중 화면 반전이면 다른 흰 요소처럼 뒤집는다.
        percentText.color = new Color(c.r, c.g, c.b, percentColor.a * percentAlpha * alpha);
        // 테두리는 글자와 반대 밝기 (흰 글자면 검은 테두리, 반전 중 검은 글자면 흰 테두리)
        float back = (c.r + c.g + c.b) / 3f > 0.5f ? 0f : 1f;
        percentOutline.effectColor = new Color(back, back, back, 0.9f * alpha);
    }

    void LateUpdate()
    {
        var cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null || !cam.orthographic || clock == null)
        {
            track.enabled = false;
            fill.enabled = false;
            if (percentText != null) percentText.enabled = false;
            return;
        }

        // 카운트다운 중(노래를 불러오는 동안 포함)에는 숨기고, 끝나면 서서히 나타난다.
        bool show = clock.IsLoaded && !Countdown.IsActive;
        shown = show ? Mathf.Min(1f, shown + Time.unscaledDeltaTime / fadeInTime) : 0f;
        float alpha = Mathf.SmoothStep(0f, 1f, shown);

        // 지나온 비율. 준비 시간(음수)에는 0이다.
        // 레벨에 끝나는 시간이 있으면 그 시간에 막대가 꽉 찬다.
        if (levelPlayer == null) levelPlayer = FindAnyObjectByType<LevelPlayer>();
        float end = levelPlayer != null ? levelPlayer.EndOfPlay : clock.Length;
        float progress = end > 0f ? Mathf.Clamp01(clock.SongTime / end) : 0f;

        // 카메라가 비추는 영역의 맨 위에, 양옆 여백을 두고 놓는다.
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 center = cam.transform.position;
        float left = center.x - halfWidth + sideMargin;
        float width = Mathf.Max(0f, halfWidth * 2f - sideMargin * 2f);
        float y = center.y + halfHeight - topMargin - height * 0.5f;

        track.transform.position = new Vector3(left + width * 0.5f, y, 0f);
        track.transform.localScale = new Vector3(width, height, 1f);
        fill.transform.position = new Vector3(left + width * progress * 0.5f, y, 0f);
        fill.transform.localScale = new Vector3(width * progress, height, 1f);

        // 무적 중 화면 반전이면 다른 흰 요소처럼 색을 뒤집는다.
        Color c = ScreenInvert.Apply(color);
        // 바탕 막대는 배경색과 막대 색을 섞은 불투명한 색으로 그린다.
        // (반투명으로 그리면 반전 중 흰 배경이 빛 번짐으로 1보다 밝아져서 막대가 묻힌다)
        Color background = ScreenInvert.Apply(Color.black);
        Color trackColor = Color.Lerp(background, c, trackAlpha);
        track.color = new Color(trackColor.r, trackColor.g, trackColor.b, alpha);
        fill.color = new Color(c.r, c.g, c.b, alpha);
        track.enabled = alpha > 0f;
        fill.enabled = alpha > 0f && progress > 0f;
        track.sortingOrder = sortingOrder;
        fill.sortingOrder = sortingOrder + 1;

        if (fillMaterial != null) fillMaterial.SetColor(ColorProperty, SpriteMaterial.Glow(Color.white, glowIntensity));

        UpdatePercent(cam, new Vector3(left + width * 0.5f, y, 0f), progress, alpha);
    }

    void OnDestroy()
    {
        if (fillMaterial != null) Destroy(fillMaterial);
        if (root != null) Destroy(root.gameObject);
    }
}
