using System;
using UnityEngine;

/// <summary>레이저가 발사기의 원에서 나가는 모습</summary>
public enum LaserFireStyle
{
    [Tooltip("원에서 반대쪽 벽까지 아주 빠르게 뻗어 나간다. 판정도 뻗은 만큼만 한다.")]
    Shoot,

    [Tooltip("원부터 반대쪽 벽까지 한꺼번에 켜지며 굵게 터졌다가 제 두께로 돌아온다.")]
    Instant,
}

/// <summary>레이저의 모양과 타이밍 설정. LevelPlayer 인스펙터에서 조절한다.</summary>
[Serializable]
public class LaserSettings
{
    [Header("기본값 (레벨 데이터에 없을 때)")]
    [Tooltip("warnTime이 없거나 0일 때 쓰는 경고 시간 (초)")]
    [Min(0.05f)] public float defaultWarnTime = 0.9f;

    [Tooltip("holdTime이 없거나 0일 때 쓰는 발동 시간 (초)")]
    [Min(0.05f)] public float defaultHoldTime = 0.4f;

    [Header("모양")]
    [Tooltip("레이저 칸의 두께 (칸 대비). 1이면 칸 너비. 경고와 충돌 판정이 이 두께를 기준으로 한다.")]
    [Range(0.1f, 1f)] public float thickness = 1f;

    [Tooltip("충돌 판정 두께 (보이는 두께 대비). 약간 작게 둬서 억울한 피격을 줄인다.")]
    [Range(0.3f, 1f)] public float hitScale = 0.8f;

    [Tooltip("경고의 불투명도. 발동 직전에 이 값이 되고, 처음엔 그 절반에서 시작한다.")]
    [Range(0f, 1f)] public float warnAlpha = 0.3f;

    [Tooltip("warnLength가 없거나 0일 때 쓰는 경고 표시의 길이 (칸). 발사기 쪽 벽에서부터 이만큼만 보인다. 0이면 격자 끝까지. 레이저 자체의 길이와 판정은 그대로다.")]
    [Min(0f)] public float defaultWarnLength = 0f;

    [Header("발사기")]
    [Tooltip("발사기 날개(삼각형)의 길이 (칸 대비)")]
    [Range(0.2f, 1.5f)] public float launcherLength = 0.7f;

    [Tooltip("날개 테두리 두께 (날개 길이 대비)")]
    [Range(0.02f, 0.15f)] public float launcherThickness = 0.06f;

    [Tooltip("격자 가장자리에서 발사기 가운데(원이 생기는 곳)까지 거리 (칸 대비). 날개 길이의 절반보다 크게 둬야 날개 끝이 격자를 침범하지 않는다.")]
    [Min(0f)] public float launcherDistance = 0.5f;

    [Tooltip("닫혀 있을 때 두 날개 사이 틈 (칸 대비)")]
    [Range(0f, 0.5f)] public float closedGap = 0.06f;

    [Header("각도 레이저 (axis: angle)")]
    [Tooltip("격자 가운데에서 발사기까지 거리 (칸 대비). 5x5 격자의 모서리는 가운데에서 약 3.5칸이다. 너무 크면 위아래 발사기가 화면 밖으로 나간다. 격자가 커지면 커진 만큼 더 멀어진다.")]
    [Min(0f)] public float angleRadius = 4f;

    [Header("발사기 타이밍 (노래 시간, 초)")]
    [Tooltip("경고가 시작될 때 발사기가 화면 밖에서 제자리까지 오는 데 걸리는 시간")]
    [Min(0.01f)] public float enterTime = 0.35f;

    [Tooltip("날아오는 곡선. 1이면 일정한 속도로 서서히 오고, 클수록 처음에 빠르게 와서 자리 근처에서 오래 머문다.")]
    [Range(1f, 4f)] public float enterCurve = 1.5f;

    [Tooltip("발사 몇 초 전부터 원이 커지며 날개가 벌어지는지. 레벨의 time에 원 지름이 레이저 두께와 같아지며 발사한다.")]
    [Min(0.01f)] public float openTime = 0.3f;

    [Tooltip("원이 커질 때 커졌다 작아졌다 흔들리는 정도 (다 커진 지름 대비). 0이면 쭉 커진다. 시작과 발사 순간에는 흔들림이 0이라 time에 정확히 레이저 두께가 된다.")]
    [Range(0f, 0.5f)] public float openWobbleAmount = 0.15f;

    [Tooltip("원이 흔들리는 빠르기 (초당 횟수)")]
    [Min(0.1f)] public float openWobbleRate = 12f;

    [Tooltip("레이저가 꺼지고 날개가 닫힌 뒤, 발사기가 화면 밖으로 나가는 시간")]
    [Min(0.01f)] public float exitTime = 0.25f;

    [Header("발사")]
    [Tooltip("Shoot: 원에서 반대쪽 벽까지 빠르게 뻗어 나감 / Instant: 한꺼번에 켜지며 굵게 터짐")]
    public LaserFireStyle fireStyle = LaserFireStyle.Shoot;

    [Tooltip("Shoot일 때, 원에서 반대쪽 벽까지 뻗어 나가는 시간")]
    [Min(0.01f)] public float shootTime = 0.06f;

    [Header("빛")]
    [Tooltip("보이는 레이저 두께 (위 두께 대비). 빛이 번지므로 칸보다 조금 가늘게 둔다. 발사기의 원도 이 두께까지 커진다.")]
    [Range(0.05f, 1f)] public float beamWidth = 0.6f;

    [Tooltip("레이저 밝기. 1보다 크면 Bloom이 번져서 빛난다. 발사기의 원도 커지면서 이 밝기까지 밝아진다.")]
    [Range(1f, 8f)] public float glowIntensity = 2.5f;

    [Header("발동 순간")]
    [Tooltip("Instant일 때, 가는 선에서 굵게 터졌다가 제 두께로 돌아오기까지 걸리는 시간 (초)")]
    [Min(0.01f)] public float spreadTime = 0.12f;

    [Tooltip("Instant일 때, 제 두께보다 굵어지는 정도. 1.3이면 30% 더 굵어졌다 돌아온다.")]
    [Range(1f, 2f)] public float overshoot = 1.3f;

    [Tooltip("발동 순간 레이저가 더 밝아지는 배율")]
    [Range(1f, 4f)] public float flashBoost = 2f;

    [Tooltip("발동 순간 밝아진 레이저가 원래 밝기로 돌아오는 시간 (초)")]
    [Min(0.01f)] public float flashTime = 0.15f;

    [Header("유지 중 떨림")]
    [Tooltip("켜져 있는 동안 굵기와 밝기가 떨리는 정도. 0.05면 ±5%")]
    [Range(0f, 0.3f)] public float flickerAmount = 0.05f;

    [Tooltip("떨리는 빠르기 (초당 횟수)")]
    [Min(0.1f)] public float flickerRate = 25f;

    [Header("소리")]
    [Tooltip("레이저가 켜지는 순간 나는 소리 (Assets/Audio/SFX). 비워 두면 소리가 나지 않는다.")]
    public AudioClip fireSound;

    [Tooltip("발사 소리 크기 (0~4). 1이 파일의 원래 크기이고, 1보다 크면 더 커진다. 여러 줄이 동시에 켜져도 한 번만 난다.")]
    [Range(0f, SoundEffects.MaxVolume)] public float fireVolume = 0.15f;

    [Tooltip("발사 소리를 레이저가 켜지는 순간보다 얼마나 일찍(-) 또는 늦게(+) 낼지 (노래 시간, 초). "
           + "소리가 서서히 커지는 파일이면 가장 큰 부분이 박자에 오도록 앞당긴다. 예: -0.1이면 0.1초 먼저")]
    [Range(-0.5f, 0.5f)] public float fireSoundOffset = -0.1f;

    [Tooltip("두꺼운 레이저가 켜지는 순간 나는 소리 (더 묵직한 소리). 비워 두면 두꺼운 레이저도 위의 발사 소리를 쓴다.")]
    public AudioClip thickFireSound;

    [Tooltip("두께가 이 값(칸)보다 크면 두꺼운 레이저 소리를 낸다. 1이면 1칸보다 두꺼운 레이저부터")]
    [Min(0f)] public float thickSoundAbove = 1f;

    [Tooltip("두꺼운 레이저 소리 크기 (0~4). 1이 파일의 원래 크기")]
    [Range(0f, SoundEffects.MaxVolume)] public float thickFireVolume = 0.3f;

    [Tooltip("두꺼운 레이저 소리를 켜지는 순간보다 얼마나 일찍(-) 또는 늦게(+)낼지 (노래 시간, 초)")]
    [Range(-0.5f, 0.5f)] public float thickFireSoundOffset = -0.1f;

    [Header("화면 흔들림")]
    [Tooltip("켜면 레이저가 켜지는 순간 화면이 살짝 흔들린다. (여러 줄이 동시에 켜져도 더해지지 않는다)")]
    public bool shakeOnActivate = true;

    [Tooltip("흔들리는 최대 거리 (칸 대비). 0.06이면 칸의 6%")]
    [Range(0f, 0.5f)] public float shakeAmount = 0.06f;

    [Tooltip("흔들림이 잦아들기까지 걸리는 시간 (실제 초)")]
    [Min(0.01f)] public float shakeDuration = 0.15f;

    [Header("움직임 (노래 시간, 초)")]
    [Tooltip("경고가 나타나는 시간")]
    [Min(0.01f)] public float appearTime = 0.1f;

    [Tooltip("발동이 끝난 뒤 레이저가 가늘어지며 사라지는 시간. 이 동안 원도 작아지고 날개가 닫힌다.")]
    [Min(0.01f)] public float fadeOutTime = 0.15f;

    [Header("그리는 순서")]
    [Tooltip("격자 선(-10)보다 높게, 하트(10)보다 낮게")]
    public int warningSortingOrder = -5;

    [Tooltip("하트(10)보다 낮게 둬서 하트를 가리지 않는다.")]
    public int beamSortingOrder = 8;

    [Tooltip("발사기 가운데의 원")]
    public int coreSortingOrder = 7;

    [Tooltip("발사기 날개")]
    public int launcherSortingOrder = 6;
}

/// <summary>
/// 레이저 (laser).
/// 가로 또는 세로 한 줄에 warnTime 동안 반투명 경고가 보이다가, time에 발동해서 holdTime 동안 유지된다.
/// 발동 중에 그 줄 위에 하트가 있으면 피격이다. 같은 time에 여러 개를 놓으면 동시에 발동한다.
///
/// 발사기는 줄의 한쪽(side)에만 있다. 위아래 두 날개(속 빈 삼각형)가 닫힌 채 화면 밖에서 들어와 자리 잡고,
/// 발사 직전 가운데에 원이 생겨 커지면서 날개를 벌린다. 원 지름이 레이저 두께와 같아지는 순간(time) 원에서 레이저가 나간다.
/// 레이저가 꺼지면 원이 작아지며 날개가 닫히고, 발사기는 화면 밖으로 나간다.
///
/// 각도 레이저(axis: angle)는 줄 대신 격자를 둘러싼 원 위의 각도(angle)에 자리 잡고 격자 가운데를 비스듬히 쏜다.
/// tilt로 방향을 더 틀 수 있다. 경고는 격자 안에만 보이고, 레이저는 화면 밖까지 나간다.
///
/// 레이저는 1보다 밝게 그려서 Bloom으로 빛난다. 발사 중에는 경고 없이 레이저만 보인다.
/// 모든 모양은 노래 시간으로 계산하므로 슬로우에서도 같은 모습이다.
/// </summary>
public class LaserObstacle : LevelObstacle
{
    static readonly int ColorProperty = Shader.PropertyToID("_Color");

    readonly LaserSettings settings;

    readonly bool angled;           // true면 각도 레이저 (격자를 둘러싼 원 위에서 비스듬히)
    readonly Vector2 direction;     // 레이저가 나가는 방향 (발사기 쪽에서 격자 안쪽)
    readonly Vector2 across;        // 레이저와 수직인 방향 (날개가 벌어지는 방향)
    readonly Quaternion rotation;   // 오른쪽을 향하는 날개 그림을 레이저 방향으로 돌리는 회전

    readonly Vector2 origin;        // 발사기 가운데 = 원 = 레이저가 시작하는 곳
    readonly Vector2 offscreen;     // 발사기가 들어오기 전/나간 뒤의 자리
    readonly float beamLength;      // 원에서 반대쪽 벽까지 (각도 레이저는 화면 밖까지)
    readonly Vector2 warnCenter;    // 경고 막대의 한가운데
    readonly float warnLength;      // 경고 막대의 길이 (그 줄의 격자 부분. 각도 레이저는 격자 밖이 잘려서 보인다)
    readonly float beamThickness;   // 월드 단위 두께 (경고 두께, 판정 기준)
    readonly bool thickSound;       // 두꺼운 레이저라서 묵직한 발사 소리를 내는지
    readonly float warnAcrossMin = float.NegativeInfinity;   // 두꺼운 경고가 격자 밖으로 나가지 않게 자를 범위 (경고 가운데 줄에서 across 방향 거리)
    readonly float warnAcrossMax = float.PositiveInfinity;
    readonly float coreDiameter;    // 다 커진 원의 지름 = 보이는 레이저 두께
    readonly float wingLength;
    readonly float flickerSeed;     // 레이저마다 떨림이 조금씩 다르게

    readonly float warnStart;       // 경고 시작
    readonly float enterStart;      // 발사기가 들어오기 시작 (평소에는 경고 시작과 같다)
    readonly float enterTime;       // 발사기가 제자리까지 날아오는 시간 (레벨 값이 없으면 설정값)
    readonly float openStart;       // 원이 커지며 날개가 벌어지기 시작
    readonly float activeStart;     // = time
    readonly float activeEnd;       // = time + holdTime
    readonly float closeEnd;        // 레이저가 사라지고 날개가 다 닫힌 순간
    readonly float exitEnd;         // 발사기가 화면 밖으로 다 나간 순간

    GameObject root;
    SpriteRenderer warning;
    SpriteRenderer beam;
    SpriteRenderer core;            // 발사기 가운데의 원
    SpriteRenderer wingTop;
    SpriteRenderer wingBottom;
    Material beamMaterial;          // 레이저를 1보다 밝게 그리는 머티리얼 (레이저마다 하나)
    Material coreMaterial;          // 원을 1보다 밝게 그리는 머티리얼
    Material warningMaterial;       // 각도 레이저의 경고를 격자 안에만 그리는 머티리얼

    /// <summary>"row" 또는 "col"("column")을 읽는다. 가로줄이면 horizontal이 true.</summary>
    public static bool TryParseAxis(string text, out bool horizontal)
    {
        switch (text == null ? "" : text.Trim().ToLowerInvariant())
        {
            case "row": horizontal = true; return true;
            case "col":
            case "column": horizontal = false; return true;
            default: horizontal = true; return false;
        }
    }

    /// <summary>side를 적지 않았을 때 발사기 쪽. 가로줄은 왼쪽, 세로줄은 아래쪽.</summary>
    public static GridSide DefaultSide(bool horizontal) => horizontal ? GridSide.Left : GridSide.Bottom;

    /// <summary>
    /// 각도 레이저의 발사기 자리(origin)와 쏘는 방향(direction)을 구한다. (레벨 에디터의 그림도 같은 계산을 쓴다)
    /// angle은 시계처럼 0이 위, 90이 오른쪽이고, tilt는 target을 향한 방향에서 시계 방향으로 더 튼 각도다.
    /// </summary>
    public static void AngleRay(Vector2 ringCenter, Vector2 ringRadius, Vector2 target, float angle, float tilt, out Vector2 origin, out Vector2 direction)
    {
        float radians = angle * Mathf.Deg2Rad;
        origin = ringCenter + new Vector2(Mathf.Sin(radians) * ringRadius.x, Mathf.Cos(radians) * ringRadius.y);
        direction = Quaternion.Euler(0f, 0f, -tilt) * (target - origin).normalized;
    }

    /// <summary>
    /// 각도로 쏘는 장애물(각도 레이저, 각도 포탄)의 발사기 자리와 쏘는 방향, 그 시간의 격자 사각형(월드).
    /// 원의 가운데는 처음 격자의 가운데(화면 가운데)이고, 겨누는 곳은 data.time의 격자 가운데다.
    /// 격자가 처음보다 커졌으면 원도 커진 만큼 물러난다.
    /// </summary>
    public static void AngleShot(ObstacleContext context, ObstacleData data, float radiusCells, out Vector2 origin, out Vector2 direction, out Rect gridRect)
    {
        var grid = context.grid;
        var bounds = grid.BoundsAt(data.time);
        var start = grid.BaseBounds;
        Vector2 ringCenter = new Vector2(grid.EdgeToWorldX(start.Width * 0.5f), grid.EdgeToWorldY(start.Height * 0.5f));
        Vector2 target = new Vector2(grid.EdgeToWorldX((bounds.minX + bounds.maxX) * 0.5f), grid.EdgeToWorldY((bounds.minY + bounds.maxY) * 0.5f));

        float growX = Mathf.Max(0f, -bounds.minX, bounds.maxX - start.maxX);
        float growY = Mathf.Max(0f, -bounds.minY, bounds.maxY - start.maxY);
        Vector2 ringRadius = new Vector2(radiusCells + growX, radiusCells + growY) * context.CellSize;

        AngleRay(ringCenter, ringRadius, target, data.angle, data.tilt, out origin, out direction);
        gridRect = Rect.MinMaxRect(grid.EdgeToWorldX(bounds.minX), grid.EdgeToWorldY(bounds.minY), grid.EdgeToWorldX(bounds.maxX), grid.EdgeToWorldY(bounds.maxY));
    }

    /// <summary>start에서 dir 쪽으로 가서 사각형에 처음 닿을 때까지의 거리. 비껴가면 사각형 가운데와 가장 가까워지는 곳까지의 거리.</summary>
    public static float DistanceToRect(Rect rect, Vector2 start, Vector2 dir)
    {
        float enter = 0f, leave = float.PositiveInfinity;
        for (int axis = 0; axis < 2; axis++)
        {
            if (Mathf.Abs(dir[axis]) < 0.0001f)
            {
                if (start[axis] < rect.min[axis] || start[axis] > rect.max[axis]) leave = -1f;   // 이 방향으로는 닿지 않는다.
                continue;
            }
            float a = (rect.min[axis] - start[axis]) / dir[axis];
            float b = (rect.max[axis] - start[axis]) / dir[axis];
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            leave = Mathf.Min(leave, Mathf.Max(a, b));
        }
        return enter <= leave ? enter : Mathf.Max(0f, Vector2.Dot(rect.center - start, dir));
    }

    /// <summary>side는 발사기가 있는 벽. 각도 레이저(axis: angle)는 벽이 아니라 원 위에 있으므로 null이다.</summary>
    public LaserObstacle(ObstacleData data, ObstacleContext context, LaserSettings settings, GridSide? side)
        : base(data, context)
    {
        this.settings = settings;
        angled = side == null;

        float cell = context.CellSize;
        var grid = context.grid;
        var bounds = grid.BoundsAt(data.time);
        // 두께는 레벨에서 레이저마다 정할 수 있다. (없으면 설정값) 줄 가운데를 중심으로 양쪽으로 퍼진다.
        float thicknessCells = data.thickness > 0f ? data.thickness : settings.thickness;
        beamThickness = thicknessCells * cell;
        thickSound = settings.thickFireSound != null && thicknessCells > settings.thickSoundAbove + 0.001f;
        float warnLimit = (data.warnLength > 0f ? data.warnLength : settings.defaultWarnLength) * cell;   // 경고 표시 길이. 0이면 격자 끝까지

        if (side is GridSide wall)
        {
            // 레이저가 켜지는 시간의 격자에 맞춘다. (벽이 움직여 격자가 줄거나 늘어도 그때 길이만큼)
            direction = GridSideUtil.InwardDirection(wall);
            Vector2 nearEdge = EdgePoint(grid, wall, data.line, data.time);   // 발사기 쪽 벽
            float gridLength = (GridSideUtil.IsHorizontal(wall) ? bounds.Width : bounds.Height) * cell;
            warnLength = warnLimit > 0f ? Mathf.Min(warnLimit, gridLength) : gridLength;
            warnCenter = nearEdge + direction * (warnLength * 0.5f);

            origin = LauncherEdgePoint(context, wall, data) - direction * (settings.launcherDistance * cell);
            beamLength = gridLength + Vector2.Distance(origin, nearEdge);
            flickerSeed = data.line * 1.7f + (GridSideUtil.IsHorizontal(wall) ? 0f : 0.9f);
        }
        else
        {
            // 격자를 둘러싼 원 위의 각도에서 격자 가운데를 쏜다.
            AngleShot(context, data, settings.angleRadius, out origin, out direction, out Rect gridRect);
            beamLength = Vector2.Distance(origin, OutsideView(context.view, origin, direction, beamThickness));

            // 경고 길이는 격자에 들어가는 곳부터 잰다. (막대는 발사기에서 시작하지만 격자 밖은 잘려서 안 보인다)
            warnLength = warnLimit > 0f ? Mathf.Min(beamLength, DistanceToRect(gridRect, origin, direction) + warnLimit) : beamLength;
            warnCenter = origin + direction * (warnLength * 0.5f);
            flickerSeed = data.angle * 0.17f;
        }

        across = new Vector2(-direction.y, direction.x);

        // 가로·세로 레이저의 경고는 두께가 격자보다 넓어도 격자 안까지만 보이게 자른다. (그 시간의 격자 기준)
        // 각도 레이저는 아래에서 격자 밖을 잘라 주는 머티리얼을 쓴다.
        if (!angled)
        {
            float a = Vector2.Dot(new Vector2(grid.EdgeToWorldX(bounds.minX), grid.EdgeToWorldY(bounds.minY)) - warnCenter, across);
            float b = Vector2.Dot(new Vector2(grid.EdgeToWorldX(bounds.maxX), grid.EdgeToWorldY(bounds.maxY)) - warnCenter, across);
            warnAcrossMin = Mathf.Min(a, b);
            warnAcrossMax = Mathf.Max(a, b);
        }
        rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        wingLength = settings.launcherLength * cell;
        offscreen = OutsideView(context.view, origin, EnterDirection(data, -direction), wingLength);

        coreDiameter = beamThickness * settings.beamWidth;

        float warnTime = data.warnTime > 0f ? data.warnTime : settings.defaultWarnTime;
        float holdTime = data.holdTime > 0f ? data.holdTime : settings.defaultHoldTime;

        warnStart = data.time - warnTime;
        // 차지(원이 커지며 날개가 벌어지는 시간). 레벨에 정해 두면 경고보다 길어도 그대로 쓴다.
        openStart = data.chargeTime > 0f
            ? data.time - data.chargeTime
            : Mathf.Max(warnStart, data.time - settings.openTime);

        // 날아오는 시간을 정해 두거나 차지가 경고보다 먼저 시작하면, 날개가 벌어지기 전에 도착하도록 필요한 만큼 일찍 들어온다.
        enterTime = data.enterTime > 0f ? data.enterTime : settings.enterTime;
        enterStart = data.enterTime > 0f || openStart < warnStart ? Mathf.Min(warnStart, openStart - enterTime) : warnStart;
        activeStart = data.time;
        activeEnd = data.time + holdTime;
        closeEnd = activeEnd + settings.fadeOutTime;
        exitEnd = closeEnd + settings.exitTime;

        AppearTime = enterStart;
        EndTime = exitEnd;
        LauncherSide = side;
        LauncherEndTime = exitEnd;
    }

    protected override void OnSpawn()
    {
        root = new GameObject($"Laser {Data.axis} {(angled ? Data.angle : Data.line)} @{Data.time:0.##}");
        root.transform.SetParent(Context.container, false);

        var square = ShapeSprites.Square;
        var wing = ShapeSprites.LaserWingOutline(settings.launcherThickness);
        warning = ShapeSprites.CreateRenderer("Warning", root.transform, square, Context.Color, settings.warningSortingOrder);
        beam = ShapeSprites.CreateRenderer("Beam", root.transform, square, Context.Color, settings.beamSortingOrder);
        core = ShapeSprites.CreateRenderer("Core", root.transform, ShapeSprites.Circle, Context.Color, settings.coreSortingOrder);
        wingTop = ShapeSprites.CreateRenderer("WingTop", root.transform, wing, Context.Color, settings.launcherSortingOrder);
        wingBottom = ShapeSprites.CreateRenderer("WingBottom", root.transform, wing, Context.Color, settings.launcherSortingOrder);

        // 날개 그림은 안쪽 변이 아래에 붙어 있으므로, 아래 날개는 위아래로 뒤집는다.
        wingTop.transform.rotation = rotation;
        wingBottom.transform.rotation = rotation;
        wingBottom.flipY = true;

        // 렌더러 색은 1을 넘을 수 없으므로, 레이저와 원의 밝기는 머티리얼 색에 넣는다.
        beamMaterial = SpriteMaterial.Create("LaserBeam");
        if (beamMaterial != null) beam.sharedMaterial = beamMaterial;
        coreMaterial = SpriteMaterial.Create("LaserCore");
        if (coreMaterial != null) core.sharedMaterial = coreMaterial;

        // 비스듬한 경고는 격자 밖으로 삐져나오므로 격자 안에 있는 부분만 그린다.
        if (angled)
        {
            warningMaterial = SpriteMaterial.CreateClipped("LaserWarning");
            if (warningMaterial != null) warning.sharedMaterial = warningMaterial;
        }

        warning.transform.position = warnCenter;
        warning.transform.rotation = rotation;
        warning.transform.localScale = BarScale(warnLength, 0f);
        beam.transform.rotation = rotation;
        beam.enabled = false;
        core.enabled = false;
    }

    protected override void OnDespawn()
    {
        if (beamMaterial != null) UnityEngine.Object.Destroy(beamMaterial);
        if (coreMaterial != null) UnityEngine.Object.Destroy(coreMaterial);
        if (warningMaterial != null) UnityEngine.Object.Destroy(warningMaterial);
        beamMaterial = null;
        coreMaterial = null;
        warningMaterial = null;

        if (root != null) UnityEngine.Object.Destroy(root);
        root = null;
    }

    public override void Tick(float songTime, float previousSongTime)
    {
        if (root == null) return;

        // 켜지는 순간을 지나는 프레임에 화면을 살짝 흔든다.
        // 소리 낼 때(켜지는 순간 + 소리 시작 조절)를 지나는 프레임에 발사 소리를 낸다.
        // 두꺼운 레이저는 따로 정한 묵직한 소리를 낸다.
        float soundTime = activeStart + (thickSound ? settings.thickFireSoundOffset : settings.fireSoundOffset);
        if (previousSongTime < soundTime && songTime >= soundTime && songTime < activeEnd)
        {
            if (thickSound) SoundEffects.Play(settings.thickFireSound, settings.thickFireVolume);
            else SoundEffects.Play(settings.fireSound, settings.fireVolume);
        }

        if (settings.shakeOnActivate && previousSongTime < activeStart && songTime >= activeStart && songTime < activeEnd)
        {
            CameraShake.Request(settings.shakeAmount * Context.CellSize, settings.shakeDuration);
        }

        UpdateWarning(songTime);
        UpdateBeam(songTime);
        UpdateLauncher(songTime);
        CheckHit(songTime);
    }

    /// <summary>경고: 그 줄의 격자 부분에 나타나서 발동 직전까지 조금씩 진해지고, 발동하면 사라진다.</summary>
    void UpdateWarning(float t)
    {
        bool visible = t < activeStart;
        warning.enabled = visible;
        if (!visible) return;

        float appear = EaseOutCubic((t - warnStart) / settings.appearTime);
        float progress = Mathf.Clamp01((t - warnStart) / (activeStart - warnStart));
        float alpha = settings.warnAlpha * Mathf.Lerp(0.5f, 1f, progress) * appear;

        // 나타날 때 두께가 살짝 커지면서 선명해진다. 격자 밖으로 나가는 부분은 잘라 낸다.
        float half = beamThickness * Mathf.Lerp(0.6f, 1f, appear) * 0.5f;
        float low = Mathf.Max(-half, warnAcrossMin);
        float high = Mathf.Min(half, warnAcrossMax);
        if (high <= low)
        {
            warning.enabled = false;
            return;
        }
        warning.transform.position = warnCenter + across * ((low + high) * 0.5f);
        warning.transform.localScale = BarScale(warnLength, high - low);
        warning.color = WarningColor(alpha);
    }

    /// <summary>
    /// 레이저: 원에서 나가서(Shoot는 뻗어 나가고, Instant는 굵게 터지며) 번쩍이고, 유지 중엔 떨리고,
    /// 끝나면 가늘어지며 사라진다.
    /// </summary>
    void UpdateBeam(float t)
    {
        bool visible = t >= activeStart && t < closeEnd;
        beam.enabled = visible;
        if (!visible) return;

        float widthScale;    // 제 두께 대비 굵기
        float alpha = 1f;

        if (t < activeEnd)
        {
            widthScale = settings.fireStyle == LaserFireStyle.Instant
                ? SpreadCurve((t - activeStart) / settings.spreadTime)
                : 1f;
            widthScale *= FlickerScale(t);
        }
        else
        {
            float fade = Mathf.Clamp01((t - activeEnd) / settings.fadeOutTime);
            widthScale = 1f - EaseInOut(fade);
            alpha = 1f - fade;
        }

        // 원에서 지금 닿은 곳까지 막대를 놓는다.
        float reach = ReachAt(t);
        beam.transform.position = origin + direction * (reach * 0.5f);
        beam.transform.localScale = BarScale(reach, coreDiameter * widthScale);
        beam.color = WithAlpha(Context.Color, alpha);

        // 1보다 밝게 그려서 Bloom이 번지게 한다. (화면 반전 중에는 검은색이라 빛나지 않는다)
        if (beamMaterial != null)
        {
            beamMaterial.SetColor(ColorProperty, SpriteMaterial.Glow(Color.white, settings.glowIntensity * BrightnessAt(t)));
        }
    }

    /// <summary>
    /// 발사기: 닫힌 채 화면 밖에서 들어옴 → 발사 직전 원이 커지며 날개가 벌어짐 → time에 원 지름 = 레이저 두께 →
    /// 레이저가 꺼지면 원이 작아지며 날개가 닫힘 → 화면 밖으로 나감
    /// </summary>
    void UpdateLauncher(float t)
    {
        // 들어오고 나가기
        float enter = EnterCurve((t - enterStart) / enterTime, settings.enterCurve);
        float exit = Mathf.Clamp01((t - closeEnd) / settings.exitTime);
        float exitEased = exit * exit * exit;   // 처음엔 천천히, 나중엔 빠르게 나간다.
        Vector2 position = t < closeEnd
            ? Vector2.Lerp(offscreen, origin, enter)
            : Vector2.Lerp(origin, offscreen, exitEased);
        float alpha = enter * (1f - exit);

        // 원 크기와 날개 사이 거리
        float open = OpenAt(t);
        float coreScale = t >= activeStart && t < activeEnd ? FlickerScale(t) : 1f;
        float coreSize = coreDiameter * open * coreScale;
        float gap = Mathf.Max(settings.closedGap * Context.CellSize * 0.5f, coreSize * 0.5f);

        // 날개 그림의 안쪽 변은 상자 가장자리에 있으므로, 상자 가운데를 (틈 + 길이 절반)만큼 바깥에 둔다.
        Vector2 wingOffset = across * (gap + wingLength * 0.5f);
        PlaceWing(wingTop, position + wingOffset, alpha);
        PlaceWing(wingBottom, position - wingOffset, alpha);

        core.enabled = coreSize > 0.001f && alpha > 0f;
        if (core.enabled)
        {
            core.transform.position = position;
            core.transform.localScale = Vector3.one * coreSize;
            core.color = WithAlpha(Context.Color, alpha);

            // 커지면서 레이저 밝기까지 밝아지고, 발동 중에는 레이저와 같이 번쩍이고 떨린다.
            if (coreMaterial != null)
            {
                float glow = Mathf.Lerp(1f, settings.glowIntensity, open) * BrightnessAt(t);
                coreMaterial.SetColor(ColorProperty, SpriteMaterial.Glow(Color.white, glow));
            }
        }
    }

    void PlaceWing(SpriteRenderer wing, Vector2 position, float alpha)
    {
        wing.enabled = alpha > 0f;
        wing.transform.position = position;
        wing.transform.localScale = Vector3.one * wingLength;
        wing.color = WithAlpha(Context.Color, alpha);
    }

    /// <summary>
    /// 노래 시간 t일 때 발사기가 벌어진 정도 (0 = 닫힘, 1 = 원 지름이 레이저 두께).
    /// 벌어지는 동안은 커졌다 작아졌다 불안정하게 흔들리며 커진다. 흔들림은 시작과 발사 순간에 0이다.
    /// </summary>
    float OpenAt(float t)
    {
        if (t < openStart) return 0f;
        if (t < activeStart)
        {
            float progress = Mathf.Clamp01((t - openStart) / Mathf.Max(0.001f, activeStart - openStart));
            float envelope = Mathf.Sin(progress * Mathf.PI);   // 가운데쯤에서 가장 크게 흔들린다.
            float phase = (t - openStart) * settings.openWobbleRate * Mathf.PI * 2f + flickerSeed;
            float wobble = 0.6f * Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 1.61f + 2.1f);   // 단조롭지 않게 두 사인파를 섞는다.
            return Mathf.Max(0f, EaseInOut(progress) + settings.openWobbleAmount * envelope * wobble);
        }
        if (t < activeEnd) return 1f;
        return 1f - EaseInOut((t - activeEnd) / settings.fadeOutTime);
    }

    /// <summary>원에서 레이저 끝까지의 길이. Shoot면 time부터 빠르게 뻗어 나가고, Instant면 처음부터 끝까지 다 켜져 있다.</summary>
    float ReachAt(float t)
    {
        if (t < activeStart) return 0f;
        if (settings.fireStyle == LaserFireStyle.Instant) return beamLength;
        return beamLength * EaseOutCubic((t - activeStart) / settings.shootTime);
    }

    /// <summary>발동 중 밝기 배율: 발동 순간 번쩍였다가 원래 밝기로 돌아오고, 유지 중엔 떨린다.</summary>
    float BrightnessAt(float t)
    {
        if (t < activeStart || t >= activeEnd) return 1f;

        float flash = 1f - Mathf.Clamp01((t - activeStart) / settings.flashTime);
        return Mathf.Lerp(1f, settings.flashBoost, flash * flash) * FlickerScale(t);
    }

    /// <summary>0~1 진행에 따라 0.3에서 시작해 overshoot까지 굵어졌다가 1로 돌아오는 굵기 (Instant)</summary>
    float SpreadCurve(float x)
    {
        if (x >= 1f) return 1f;

        const float peakAt = 0.35f;   // 진행의 35% 지점에서 가장 굵다.
        return x < peakAt
            ? Mathf.Lerp(0.3f, settings.overshoot, EaseOutCubic(x / peakAt))
            : Mathf.Lerp(settings.overshoot, 1f, EaseInOut((x - peakAt) / (1f - peakAt)));
    }

    /// <summary>유지 중 떨림 배율 (1 ± flickerAmount). 노래 시간으로 정하므로 슬로우에서도 같은 모습이다.</summary>
    float FlickerScale(float t) => 1f + settings.flickerAmount * Flicker(t);

    /// <summary>-1 ~ 1 사이로 빠르게 불규칙하게 떨리는 값. 사인파 두 개를 섞어 단조롭지 않게 한다.</summary>
    float Flicker(float t)
    {
        float phase = t * settings.flickerRate * Mathf.PI * 2f + flickerSeed;
        return 0.6f * Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 1.73f + 1.3f);
    }

    /// <summary>발동 중에 하트가 레이저(원에서 지금 닿은 곳까지) 위에 있으면 피격을 알린다.</summary>
    void CheckHit(float t)
    {
        bool active = t >= activeStart && t < activeEnd;
        bool onBeam = active && Context.heart != null && IsTouching(Context.heart.transform.position, Context.heart.HitRadius, ReachAt(t));

        // 레이저 위에 있는 동안 계속 알린다. 무적 중에는 PlayerHealth가 무시하므로,
        // 무적이 끝났는데도 아직 레이저 위에 있으면 다시 맞는다.
        if (onBeam) Context.onPlayerHit?.Invoke(this);
    }

    /// <summary>하트(원)가 레이저(직사각형)의 판정 영역에 닿는지. 판정 두께는 보이는 떨림과 상관없이 고정이다.</summary>
    bool IsTouching(Vector2 heartPosition, float heartRadius, float reach)
    {
        Vector2 offset = heartPosition - origin;
        float along = Vector2.Dot(offset, direction);   // 원에서 레이저 방향으로 간 거리
        float side = Vector2.Dot(offset, across);       // 레이저와 수직 방향 거리

        float halfHitThickness = beamThickness * 0.5f * settings.hitScale;
        return Mathf.Abs(side) <= halfHitThickness + heartRadius
            && along >= -heartRadius
            && along <= reach + heartRadius;
    }

    /// <summary>막대(정사각형 그림)의 크기. 막대는 레이저 방향으로 돌려 두므로 가로가 길이, 세로가 두께다.</summary>
    static Vector3 BarScale(float length, float thickness) => new Vector3(length, thickness, 1f);
}
