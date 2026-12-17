using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 장애물들이 함께 쓰는 정보. LevelPlayer가 만들어서 넘겨준다.
/// </summary>
public class ObstacleContext
{
    public GameGrid grid;
    public HeartView heart;

    /// <summary>하트 이동. 하트를 밀어내는 장애물(직사각형 포탄)이 쓴다.</summary>
    public PlayerMover mover;

    /// <summary>레벨에 적힌 장애물 색 (obstacleColor)</summary>
    public Color color;

    /// <summary>지금 그려야 할 장애물 색. 무적 중 화면 반전이면 뒤집힌 색이다.</summary>
    public Color Color => ScreenInvert.Apply(color);

    /// <summary>장애물 오브젝트를 담아 둘 부모</summary>
    public Transform container;

    /// <summary>격자 밖은 그리지 않는 머티리얼. 벽 뒤에서 나오는 장애물(가시)이 벽 뒤 부분을 숨길 때 쓴다.</summary>
    public Material clippedMaterial;

    /// <summary>분열탄 조각을 그리는 머티리얼. 셰이더를 쓸 수 없으면 null이고, 그때는 꼭짓점 도형으로 그린다.</summary>
    public Material burstMaterial;

    /// <summary>카메라가 비추는 영역 (월드 좌표). 화면 밖 위치를 정할 때 쓴다.</summary>
    public Rect view;

    /// <summary>한 박 길이 (초). 박 단위로 움직임을 정하는 장애물(분열탄)만 쓴다.</summary>
    public float beatLength = 0.5f;

    /// <summary>레벨 전체 설정(launcherAtBase). 켜져 있으면 모든 발사기가 격자가 줄어도 처음 격자(5x5) 벽 바깥에 있다.</summary>
    public bool launcherAtBase;

    /// <summary>장애물이 하트에 닿았을 때 부른다.</summary>
    public Action<LevelObstacle> onPlayerHit;

    /// <summary>지금 나와 있는 장애물들. 유도탄이 단단한 장애물(직사각형 포탄, 솟은 바닥 포탄)에 부딪혔는지 볼 때 쓴다.</summary>
    public List<LevelObstacle> obstacles;

    /// <summary>묶음(group)마다 정해 둔, 발사기가 랜덤으로 날아오는 방향. 같은 묶음은 같은 방향에서 온다.</summary>
    public readonly Dictionary<int, Vector2> groupEnterDirections = new Dictionary<int, Vector2>();

    public float CellSize => grid != null ? grid.cellSize : 1f;
}

/// <summary>
/// 레벨에 놓인 장애물 하나.
///
/// 모든 움직임은 "노래 시간"을 받아서 그 순간의 모습을 계산한다. (Tick)
/// 프레임마다 조금씩 쌓아 가는 방식이 아니라서 슬로우가 걸리거나 프레임이 튀어도
/// 노래와 어긋나지 않는다.
///
/// LevelPlayer가 AppearTime에 Spawn을 부르고, EndTime이 지나면 Despawn을 부른다.
/// </summary>
public abstract class LevelObstacle
{
    public ObstacleData Data { get; }
    protected ObstacleContext Context { get; }

    /// <summary>화면에 나타나기 시작하는 노래 시간 (발사기 등장, 경고 등)</summary>
    public float AppearTime { get; protected set; }

    /// <summary>완전히 사라지는 노래 시간</summary>
    public float EndTime { get; protected set; }

    public bool IsSpawned { get; private set; }

    /// <summary>발사기가 있는 벽 쪽. 발사기가 없는 장애물은 null이고, 줄은 Data.line이다.</summary>
    public GridSide? LauncherSide { get; protected set; }

    /// <summary>발사기가 완전히 사라지는 노래 시간. 포탄은 더 날아가도 자리는 이때 빈다.</summary>
    public float LauncherEndTime { get; protected set; }

    /// <summary>자리를 정한 진짜 장애물. 나타날 때 자리를 정하는 장애물(TargetedObstacle)이 아니면 자기 자신이다.</summary>
    public virtual LevelObstacle Resolved => this;

    /// <summary>
    /// 다른 발사체를 막는 단단한 장애물(직사각형 포탄, 솟아 있는 바닥 포탄)이면 지금 차지한 영역(월드)을 돌려준다.
    /// 유도탄은 여기에 닿으면 터진다.
    /// </summary>
    public virtual bool TryGetSolidRect(out Rect rect)
    {
        rect = default;
        return false;
    }

    /// <summary>원(center, radius)이 사각형에 닿는지</summary>
    protected static bool CircleTouchesRect(Vector2 center, float radius, Rect rect)
    {
        Vector2 closest = new Vector2(Mathf.Clamp(center.x, rect.xMin, rect.xMax), Mathf.Clamp(center.y, rect.yMin, rect.yMax));
        return (center - closest).sqrMagnitude <= radius * radius;
    }

    protected LevelObstacle(ObstacleData data, ObstacleContext context)
    {
        Data = data;
        Context = context;
    }

    public void Spawn()
    {
        if (IsSpawned) return;
        IsSpawned = true;
        OnSpawn();
    }

    public void Despawn()
    {
        if (!IsSpawned) return;
        IsSpawned = false;
        OnDespawn();
    }

    /// <summary>노래 시간이 songTime일 때의 모습으로 맞추고 충돌을 판정한다.</summary>
    public abstract void Tick(float songTime, float previousSongTime);

    protected abstract void OnSpawn();
    protected abstract void OnDespawn();

    /// <summary>
    /// 노래 시간 time일 때, side 쪽 격자 가장자리(벽) 위에서 line번 줄의 한가운데 점.
    /// 발사체가 격자로 들어오는 곳이다. 벽이 움직이면 그 시간의 벽 위치를 쓴다.
    /// </summary>
    protected static Vector2 EdgePoint(GameGrid grid, GridSide side, int line, float time)
    {
        var bounds = grid.BoundsAt(time);

        if (GridSideUtil.IsHorizontal(side))
        {
            float laneY = grid.CellToWorld(0, line).y;
            float edgeX = grid.EdgeToWorldX(side == GridSide.Left ? bounds.minX : bounds.maxX);
            return new Vector2(edgeX, laneY);
        }

        float laneX = grid.CellToWorld(line, 0).x;
        float edgeY = grid.EdgeToWorldY(side == GridSide.Bottom ? bounds.minY : bounds.maxY);
        return new Vector2(laneX, edgeY);
    }

    /// <summary>
    /// 발사기 자리의 기준이 되는 벽 위의 점. 평소에는 그 시간의 벽(EdgePoint)이고,
    /// launcherAtBase면(장애물이나 레벨 전체 설정) 격자가 줄어도 처음 격자(5x5)의 벽에 둔다. 격자가 처음보다 크면 격자 안에 놓이지 않게 그때의 벽에 둔다.
    /// </summary>
    protected static Vector2 LauncherEdgePoint(ObstacleContext context, GridSide side, ObstacleData data)
    {
        var grid = context.grid;
        Vector2 point = EdgePoint(grid, side, data.line, data.time);
        if (!data.launcherAtBase && !context.launcherAtBase) return point;

        float baseEdge = grid.BaseBounds.Edge(side);
        switch (side)
        {
            case GridSide.Left: point.x = Mathf.Min(point.x, grid.EdgeToWorldX(baseEdge)); break;
            case GridSide.Right: point.x = Mathf.Max(point.x, grid.EdgeToWorldX(baseEdge)); break;
            case GridSide.Bottom: point.y = Mathf.Min(point.y, grid.EdgeToWorldY(baseEdge)); break;
            default: point.y = Mathf.Max(point.y, grid.EdgeToWorldY(baseEdge)); break;
        }
        return point;
    }

    /// <summary>
    /// 발사기가 날아오는(나갈 때도 같은) 화면 밖 방향. 레벨의 enterFrom(left, right, top, bottom)이 있으면 그쪽, random이면 네 쪽 중 무작위,
    /// 없으면 fallback(발사기 뒤쪽, 격자 바깥 방향)이다.
    /// </summary>
    protected Vector2 EnterDirection(ObstacleData data, Vector2 fallback)
    {
        switch (data.enterFrom == null ? "" : data.enterFrom.Trim().ToLowerInvariant())
        {
            case "left": return Vector2.left;
            case "right": return Vector2.right;
            case "top": return Vector2.up;
            case "bottom": return Vector2.down;
            case "random": return RandomEnterDirection(data.group);
            default: return fallback;
        }
    }

    /// <summary>네 쪽 중 무작위 방향. 묶음(group)이 있으면 처음 고른 방향을 묶음 전체가 함께 쓴다.</summary>
    Vector2 RandomEnterDirection(int group)
    {
        if (group != 0 && Context.groupEnterDirections.TryGetValue(group, out var shared)) return shared;

        Vector2[] directions = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        Vector2 picked = directions[UnityEngine.Random.Range(0, directions.Length)];
        if (group != 0) Context.groupEnterDirections[group] = picked;
        return picked;
    }

    /// <summary>start에서 dir(비스듬해도 된다) 쪽으로 가다가 화면 밖으로 size만큼 더 나간 점</summary>
    protected static Vector2 OutsideView(Rect view, Vector2 start, Vector2 dir, float size)
    {
        const float flat = 0.0001f;   // 이보다 작으면 그 방향으로는 움직이지 않는 것으로 본다.
        float distance = float.PositiveInfinity;
        if (dir.x > flat) distance = Mathf.Min(distance, (view.xMax + size - start.x) / dir.x);
        if (dir.x < -flat) distance = Mathf.Min(distance, (view.xMin - size - start.x) / dir.x);
        if (dir.y > flat) distance = Mathf.Min(distance, (view.yMax + size - start.y) / dir.y);
        if (dir.y < -flat) distance = Mathf.Min(distance, (view.yMin - size - start.y) / dir.y);
        return float.IsInfinity(distance) ? start : start + dir * distance;
    }

    /// <summary>점에서 선분까지의 거리. 빠르게 지나가는 발사체가 하트를 건너뛰지 않게 판정할 때 쓴다.</summary>
    protected static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lengthSquared = ab.sqrMagnitude;
        float t = lengthSquared <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared);
        return Vector2.Distance(point, a + ab * t);
    }

    /// <summary>반투명 경고 표시의 색. 무적 중 화면이 반전되면(흰 배경) 검은색으로 더 진하게 그린다.</summary>
    protected Color WarningColor(float alpha) => ScreenInvert.Warning(Context.color, alpha);

    /// <summary>색의 투명도에 alpha(0~1)를 곱한다. 등장과 소멸의 페이드에 쓴다.</summary>
    protected static Color WithAlpha(Color color, float alpha)
    {
        color.a *= Mathf.Clamp01(alpha);
        return color;
    }

    // 움직임을 부드럽게 하는 곡선들 (입력과 출력 모두 0~1)
    protected static float EaseOutCubic(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
    protected static float EaseInOut(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

    /// <summary>발사기가 날아오는 곡선. power가 1이면 일정한 속도, 클수록 처음에 빠르게 와서 끝에 천천히 멈춘다.</summary>
    protected static float EnterCurve(float x, float power) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), power);
}
