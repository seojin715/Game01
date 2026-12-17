using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 목숨을 하트 아이콘으로 나란히 보여 준다. 잃은 목숨의 하트는 사라지지 않고 연하게 남는다.
/// 목숨이 많으면(Compact Above보다 많으면) 하트 하나와 남은 수(× 17)로 줄여 보여 준다. 자리는 화면 가운데 아래(기본) 또는 왼쪽 위.
/// 아이콘은 카메라 위치를 기준으로 잡아서 화면 비율이 바뀌어도 제자리에 남는다.
/// 아이콘은 이 컴포넌트가 붙은 오브젝트의 자식이 아닌 별도 오브젝트 아래에 만든다.
/// 그래서 플레이어에 붙여도 하트 크기나 늘어나는 모양을 따라가지 않는다.
/// </summary>
/// <summary>체력 아이콘을 놓는 화면 자리</summary>
public enum HealthAnchor { BottomCenter, TopLeft }

public class HealthDisplay : MonoBehaviour
{
    [Header("모양")]
    [Tooltip("HP 아이콘 이미지. 플레이어 하트와 같은 이미지를 쓴다.")]
    public Sprite sprite;

    [Tooltip("아이콘 개수. PlayerHealth가 있으면 그쪽 목숨 수로 맞춰진다.")]
    [Min(1)] public int iconCount = 3;

    [Tooltip("아이콘 하나의 크기 (월드 단위)")]
    [Min(0.01f)] public float iconSize = 0.5f;

    [Tooltip("아이콘 사이 간격 (아이콘 크기 대비)")]
    [Range(0f, 2f)] public float spacing = 0.35f;

    [Header("목숨이 많을 때")]
    [Tooltip("목숨이 이 수보다 많으면 하트를 늘어놓지 않고 하트 하나와 남은 수(× 17)로 보여 준다. 0이면 항상 늘어놓는다.")]
    [Min(0)] public int compactAbove = 8;

    [Tooltip("남은 수 글자 크기 (화면 높이 1080 기준)")]
    [Min(6)] public int countSize = 30;

    [Tooltip("하트와 남은 수 사이 거리 (아이콘 크기 대비)")]
    [Min(0f)] public float countGap = 0.4f;

    [Tooltip("× 와 숫자 사이 거리 (아이콘 크기 대비). 스페이스 한 칸보다 좁게 맞출 수 있다. 하트와 × 사이(Count Gap)와 같게 두면 간격이 고르다.")]
    [Min(0f)] public float numberGap = 0.4f;

    [Tooltip("남은 수 글자(× 15) 폰트. 비워 두면 GameScreens의 폰트를 쓰고, 그것도 없으면 유니티 기본 폰트를 쓴다. 플레이 중에 바꿔도 바로 반영된다.")]
    public Font countFont;

    [Header("위치")]
    [Tooltip("아이콘 줄을 놓는 자리. BottomCenter: 화면 아래 가운데 / TopLeft: 화면 왼쪽 위")]
    public HealthAnchor anchor = HealthAnchor.BottomCenter;

    [Tooltip("TopLeft일 때 화면 왼쪽 위 모서리에서 떨어진 거리 (월드 단위)")]
    public Vector2 margin = new Vector2(0.5f, 0.5f);

    [Tooltip("BottomCenter일 때 화면 맨 아래에서 아이콘 줄 아래 끝까지 거리 (월드 단위)")]
    [Min(0f)] public float bottomMargin = 0.3f;

    [Header("색과 빛")]
    [Tooltip("이미지 색에 곱해지는 색. 흰색이면 이미지 색 그대로 나온다.")]
    public Color tint = Color.white;

    [Range(1f, 8f)] public float glowIntensity = 2.5f;

    [Tooltip("잃은 목숨 하트의 불투명도. 0이면 완전히 사라진다.")]
    [Range(0f, 1f)] public float lostAlpha = 0.2f;

    [Tooltip("목숨을 잃었을 때 하트가 연해지는 데 걸리는 시간 (초, 슬로우와 무관)")]
    [Min(0f)] public float lostFadeTime = 0.25f;

    [Tooltip("그리는 순서. 격자와 하트보다 높게 둔다.")]
    public int sortingOrder = 50;

    [Header("카메라")]
    [Tooltip("비워 두면 Main Camera를 쓴다.")]
    public Camera targetCamera;

    static readonly int ColorProperty = Shader.PropertyToID("_Color");

    SpriteRenderer[] icons;
    float[] iconAlpha;   // 아이콘마다 지금 불투명도 (연해지는 중간값)
    Text countText;      // 목숨이 많을 때 하트 옆에 보이는 × 
    Text numberText;     // × 오른쪽의 남은 수 (× 와 따로 두어 사이 간격을 Number Gap으로 정한다)
    int shownCount = -1; // 지금 글자에 적힌 수 (바뀔 때만 글자를 새로 만든다)
    Transform iconRoot;
    Material iconMaterial;
    Sprite builtSprite;
    int lives = int.MaxValue;
    bool warnedMissingSprite;

    void Awake()
    {
        Rebuild();
    }

    void LateUpdate()
    {
        // 이미지나 개수가 바뀌면 다시 만들고, 자리와 색은 매 프레임 맞춘다.
        // (이미지가 없을 때는 다시 만들어도 소용없으니 건너뛴다.)
        bool needsRebuild = sprite != builtSprite
                            || (sprite != null && (icons == null || icons.Length != iconCount));
        if (needsRebuild) Rebuild();

        if (iconMaterial != null) iconMaterial.SetColor(ColorProperty, SpriteMaterial.Glow(tint, glowIntensity));
        FadeIcons(false);
        PlaceIcons();
    }

    /// <summary>아이콘 개수를 목숨 수에 맞춘다.</summary>
    public void SetMaxLives(int maxLives)
    {
        iconCount = Mathf.Max(1, maxLives);
        Rebuild();
        SetLives(iconCount);
    }

    /// <summary>남은 목숨만큼은 진하게, 나머지는 연하게 보여 준다. (연해지는 것은 FadeIcons가 매 프레임 한다)</summary>
    public void SetLives(int remaining)
    {
        lives = remaining;
    }

    /// <summary>목숨이 많아서 하트 하나와 남은 수로 줄여 보여 주는지</summary>
    bool Compact => compactAbove > 0 && icons != null && icons.Length > compactAbove;

    /// <summary>남은 수를 그릴 UI 글자를 만든다. (화면 전체 UI라 게임 화면 반전은 받지 않으므로 색은 직접 뒤집는다)</summary>
    void BuildCountText()
    {
        var canvasObject = new GameObject("HealthCount UI", typeof(RectTransform));
        canvasObject.transform.SetParent(iconRoot, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;   // 일시정지 등 다른 화면(100)에 가려진다.

        var font = countFont;
        if (font == null)
        {
            var screens = FindAnyObjectByType<GameScreens>();
            if (screens != null) font = screens.font;
        }
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        countText = CreateCountLabel("Count", canvasObject.transform, font);
        countText.text = "×";
        numberText = CreateCountLabel("Number", canvasObject.transform, font);
    }

    static Text CreateCountLabel(string name, Transform parent, Font font)
    {
        var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;   // 화면 왼쪽 아래 기준 픽셀 좌표로 놓는다.
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(300f, 80f);
        text.enabled = false;
        return text;
    }

    /// <summary>아이콘 불투명도를 남은 목숨에 맞춰 옮긴다. instant면 바로 맞춘다.</summary>
    void FadeIcons(bool instant)
    {
        if (icons == null) return;
        if (iconAlpha == null || iconAlpha.Length != icons.Length) iconAlpha = new float[icons.Length];

        float step = instant || lostFadeTime <= 0f ? 1f : Time.unscaledDeltaTime / lostFadeTime;
        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] == null) continue;
            // 줄여 보여 줄 때는 첫 하트만 쓴다. (목숨이 다 없어지면 연하게)
            float target = Compact ? (i == 0 ? (lives > 0 ? 1f : lostAlpha) : 0f) : (i < lives ? 1f : lostAlpha);
            iconAlpha[i] = Mathf.MoveTowards(iconAlpha[i], target, step);
            icons[i].enabled = iconAlpha[i] > 0f;
            icons[i].color = new Color(1f, 1f, 1f, iconAlpha[i]);
        }
    }

    /// <summary>아이콘 오브젝트를 다시 만든다.</summary>
    void Rebuild()
    {
        if (iconMaterial == null) iconMaterial = SpriteMaterial.Create("HealthIconMaterial");

        // 아이콘을 담을 오브젝트. 어디에도 붙이지 않아서 크기가 항상 1이다.
        if (iconRoot == null) iconRoot = new GameObject("HealthIcons").transform;

        if (icons != null)
        {
            foreach (var icon in icons)
            {
                if (icon != null) Destroy(icon.gameObject);
            }
        }

        builtSprite = sprite;

        if (sprite == null)
        {
            icons = new SpriteRenderer[0];
            if (!warnedMissingSprite)
            {
                Debug.LogWarning("HealthDisplay: HP 아이콘 이미지가 없습니다. Sprite 칸에 이미지를 넣어 주세요.", this);
                warnedMissingSprite = true;
            }
            return;
        }
        warnedMissingSprite = false;

        icons = new SpriteRenderer[iconCount];
        for (int i = 0; i < iconCount; i++)
        {
            var go = new GameObject($"HealthIcon_{i}");
            go.transform.SetParent(iconRoot, false);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = iconMaterial;
            renderer.sortingOrder = sortingOrder;
            icons[i] = renderer;
        }

        SetLives(Mathf.Min(lives, iconCount));   // 다시 만들어도 남은 목숨 수를 유지한다.
        iconAlpha = null;
        FadeIcons(true);
        PlaceIcons();
    }

    /// <summary>카메라가 비추는 영역의 아래 가운데(또는 왼쪽 위)에 아이콘을 가로로 늘어놓는다.</summary>
    void PlaceIcons()
    {
        if (icons == null || icons.Length == 0 || sprite == null) return;

        var cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null || !cam.orthographic) return;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 cameraCenter = cam.transform.position;

        float step = iconSize * (1f + spacing);
        float rowWidth = iconSize + step * (icons.Length - 1);   // 첫 아이콘 왼쪽 끝부터 마지막 아이콘 오른쪽 끝까지

        // 목숨이 많으면 하트 하나 + 남은 수. 줄의 너비는 하트와 글자를 합친 너비다.
        bool compact = Compact;
        float worldPerPixel = halfHeight * 2f / Mathf.Max(1, Screen.height);
        float gapWorld = iconSize * countGap;
        if (countText == null) BuildCountText();
        countText.enabled = compact;
        numberText.enabled = compact;
        float numberGapWorld = iconSize * numberGap;
        if (compact)
        {
            int remaining = Mathf.Clamp(lives, 0, icons.Length);
            if (remaining != shownCount)
            {
                shownCount = remaining;
                numberText.text = remaining.ToString();
            }
            int size = Mathf.Max(1, Mathf.RoundToInt(countSize * Screen.height / 1080f));   // 화면 높이에 맞춘다.
            foreach (var text in new[] { countText, numberText })
            {
                if (countFont != null && text.font != countFont) text.font = countFont;   // 플레이 중에 폰트를 바꿔도 반영한다.
                text.fontSize = size;
            }
            rowWidth = iconSize + gapWorld + countText.preferredWidth * worldPerPixel + numberGapWorld + numberText.preferredWidth * worldPerPixel;
        }

        // 첫 아이콘의 왼쪽 끝(left)과 줄의 위쪽 끝(top)
        float left, top;
        if (anchor == HealthAnchor.BottomCenter)
        {
            // 아래 가운데: 줄 전체가 화면 가운데에 오고, 맨 아래에서 여백만큼 띄운다.
            left = cameraCenter.x - rowWidth * 0.5f;
            top = cameraCenter.y - halfHeight + bottomMargin + iconSize;
        }
        else
        {
            // 왼쪽 위 모서리에서 여백만큼 들어온 자리가 첫 아이콘의 바깥쪽 끝이다.
            left = cameraCenter.x - halfWidth + margin.x;
            top = cameraCenter.y + halfHeight - margin.y;
        }

        var scale = SpriteMaterial.FitScale(sprite, iconSize);

        // 남은 수 글자는 첫 하트 오른쪽에 하트 가운데 높이로 붙인다. 반전 중에는 다른 흰 요소처럼 뒤집는다.
        if (compact)
        {
            float crossLeft = left + iconSize + gapWorld;
            float numberLeft = crossLeft + countText.preferredWidth * worldPerPixel + numberGapWorld;
            float y = top - iconSize * 0.5f;
            Vector3 crossPoint = cam.WorldToScreenPoint(new Vector3(crossLeft, y, 0f));
            Vector3 numberPoint = cam.WorldToScreenPoint(new Vector3(numberLeft, y, 0f));
            countText.rectTransform.anchoredPosition = new Vector2(Mathf.Round(crossPoint.x), Mathf.Round(crossPoint.y));
            numberText.rectTransform.anchoredPosition = new Vector2(Mathf.Round(numberPoint.x), Mathf.Round(numberPoint.y));
            countText.color = ScreenInvert.Apply(Color.white);
            numberText.color = countText.color;
        }

        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] == null) continue;

            icons[i].transform.position = new Vector3(left + iconSize * 0.5f + i * step, top - iconSize * 0.5f, 0f);
            icons[i].transform.localScale = scale;
            icons[i].sortingOrder = sortingOrder;
        }
    }

    void OnDestroy()
    {
        if (iconMaterial != null) Destroy(iconMaterial);
        if (iconRoot != null) Destroy(iconRoot.gameObject);   // 남은 수 글자도 이 아래에 있어서 같이 지워진다.
    }
}
