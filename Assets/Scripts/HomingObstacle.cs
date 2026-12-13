using System;
using UnityEngine;

/// <summary>유도탄의 움직임과 모양 설정. LevelPlayer 인스펙터에서 조절한다.</summary>
[Serializable]
public class HomingSettings
{
    [Header("속도 (칸/초)")]
    [Tooltip("발사 순간 속도. 레벨 데이터에 speed가 있으면 그 값을 쓴다.")]
    [Min(0.1f)] public float startSpeed = 3f;

    [Tooltip("속도 증가량. 1초마다 이만큼 빨라진다. (칸/초²)")]
    [Min(0f)] public float acceleration = 6f;

    [Tooltip("최고 속도")]
    [Min(0.1f)] public float maxSpeed = 16f;

    [Header("방향 전환 (도/초)")]
    [Tooltip("발사 순간 1초에 꺾을 수 있는 최대 각도")]
    [Min(0f)] public float startTurnRate = 360f;

    [Tooltip("방향 전환 감소량. 1초마다 꺾을 수 있는 각도가 이만큼 줄어든다. (도/초²)")]
    [Min(0f)] public float turnRateDecay = 300f;

    [Tooltip("꺾을 수 있는 각도가 이 아래로는 줄지 않는다. 0이면 결국 직선으로만 간다.")]
    [Min(0f)] public float minTurnRate = 0f;

    [Header("유도탄 모양")]
    [Tooltip("유도탄 크기 (칸 대비)")]
    [Range(0.1f, 1f)] public float missileSize = 0.5f;

    [Tooltip("충돌 판정 크기 (보이는 크기 대비). 약간 작게 둬서 억울한 피격을 줄인다.")]
    [Range(0.3f, 1f)] public float hitScale = 0.7f;

    [Tooltip("켜면 직사각형 포탄이나 솟아 있는 바닥 포탄에 닿았을 때 그 자리에서 터진다.")]
    public bool explodeOnSolid = true;

    [Tooltip("유도탄이 나타날 때 커지면서 선명해지는 시간 (초)")]
    [Min(0f)] public float appearTime = 0.08f;

    [Tooltip("발사 뒤 이 시간이 지나면 화면 안이어도 터진다 (초). 안전장치.")]
    [Min(0.5f)] public float maxLifetime = 8f;

    [Header("터짐")]
    [Tooltip("터지는 모션 시간 (초)")]
    [Min(0.01f)] public float explosionTime = 0.3f;

    [Tooltip("터지면서 퍼지는 고리의 최종 크기 (유도탄 크기 대비)")]
    [Min(1f)] public float explosionScale = 2.5f;

    [Header("발사기")]
    [Tooltip("발사기 크기 (칸 대비)")]
    [Range(0.1f, 1.5f)] public float launcherSize = 0.6f;

    [Tooltip("발사기 테두리 두께 (크기 대비)")]
    [Range(0.02f, 0.3f)] public float launcherThickness = 0.09f;

    [Tooltip("격자 가장자리에서 발사기 중심까지 거리 (칸 대비)")]
    [Min(0f)] public float launcherDistance = 0.55f;

    [Tooltip("발사 몇 초 전에 발사기가 화면 밖에서 들어오기 시작하는지")]
    [Min(0.05f)] public float leadTime = 1f;

    [Tooltip("발사기가 화면 밖에서 제자리까지 오는 데 걸리는 시간")]
    [Min(0.01f)] public float enterTime = 0.35f;

    [Tooltip("날아오는 곡선. 1이면 일정한 속도로 서서히 오고, 클수록 처음에 빠르게 와서 자리 근처에서 오래 머문다.")]
    [Range(1f, 4f)] public float enterCurve = 1.5f;

    [Tooltip("발사 순간 발사기가 앞으로 튀어나가는 거리 (칸 대비)")]
    [Min(0f)] public float kickDistance = 0.25f;

    [Tooltip("앞으로 튀어나갔다가 돌아오는 시간")]
    [Min(0.01f)] public float kickTime = 0.18f;

    [Tooltip("발사 뒤 발사기가 남아 있는 시간")]
    [Min(0f)] public float stayTime = 0.3f;

    [Tooltip("발사기가 작아지며 사라지는 시간")]
    [Min(0.01f)] public float exitTime = 0.2f;

    [Header("유도 끔 (곧게 날아가는 유도탄)")]
    [Tooltip("발사 몇 초 전부터 발사기가 하트 쪽으로 돌기 시작하는지")]
    [Min(0f)] public float aimTime = 0.4f;

    [Tooltip("발사 몇 초 전에 방향을 고정하는지. 이때 하트가 있던 쪽으로 발사된다. (Aim Time보다 길면 Aim Time)")]
    [Min(0f)] public float aimLockTime = 0.12f;

    [Tooltip("발사 방향 선의 굵기 (칸 대비). 레벨 에디터에서 유도탄마다 켤 수 있다.")]
    [Range(0.01f, 0.5f)] public float aimLineWidth = 0.06f;

    [Tooltip("발사 방향 선의 진하기 (방향이 고정된 뒤). 고정되기 전에는 이것의 절반이다.")]
    [Range(0f, 1f)] public float aimLineAlpha = 0.35f;

    [Header("잔상 (이어진 꼬리)")]
    [Tooltip("켜면 유도탄 뒤로 하나로 이어진 꼬리가 생긴다. 뒤로 갈수록 가늘어지고 옅어진다.")]
    public bool enableTrail = true;

    [Tooltip("꼬리가 남아 있는 시간 (초). 길수록 꼬리가 길어진다.")]
    [Min(0.01f)] public float trailTime = 0.15f;

    [Tooltip("유도탄 쪽 꼬리 두께 (유도탄 크기 대비). 꼬리 끝은 뾰족하게 0이 된다.")]
    [Range(0f, 1.5f)] public float trailWidth = 0.55f;

    [Tooltip("유도탄 쪽 꼬리의 진하기. 꼬리 끝으로 갈수록 0이 된다.")]
    [Range(0f, 1f)] public float trailAlpha = 0.4f;

    [Tooltip("꼬리에 점을 찍는 최소 간격 (칸 대비). 작을수록 매끄럽다.")]
    [Min(0.001f)] public float trailVertexDistance = 0.02f;

    [Header("계산")]
    [Tooltip("움직임을 이 시간(초)보다 잘게 나눠 계산한다. 프레임이 튀어도 경로가 같아진다.")]
    [Range(0.002f, 0.05f)] public float stepTime = 1f / 120f;

    [Header("소리")]
    [Tooltip("유도탄을 쏘는 순간(time) 나는 소리")]
    public ObstacleSound sound = new ObstacleSound();

    [Tooltip("유도탄이 터지는 순간(하트에 맞거나 화면 밖으로 나갈 때) 나는 소리. 터지는 때를 미리 알 수 없어서 Offset을 앞당겨도 터지는 순간에 난다.")]
    public ObstacleSound explodeSound = new ObstacleSound();

    [Header("그리는 순서")]
    public int launcherSortingOrder = 5;
    public int aimLineSortingOrder = -4;
    public int trailSortingOrder = 19;
    public int missileSortingOrder = 20;
    public int explosionSortingOrder = 21;
}

/// <summary>
/// 유도탄 (homing).
/// 발사기(속 빈 삼각형)가 화면 밖에서 지정한 줄 옆으로 와서 자리 잡고, time에 유도탄(채운 삼각형)을 쏜다.
/// 유도탄은 하트를 따라가는데, 속도는 점점 빨라지고 꺾을 수 있는 각도는 점점 줄어서 결국 피할 수 있다.
/// 하트에 닿거나, 직사각형 포탄이나 솟아 있는 바닥 포탄에 닿거나, 화면 밖으로 나가면 터지는 모션과 함께 사라진다.
/// 날아가는 동안 뒤로 하나로 이어진 꼬리가 생긴다. (뒤로 갈수록 가늘어지고 옅어진다)
///
/// 유도를 끈 유도탄(straight)은 발사 전에 발사기가 하트 쪽으로 돌아 방향을 맞추고, 고정한 방향으로 곧게 쏜다.
/// 켜 두면(aimLine) 발사 전까지 그 방향으로 반투명한 선이 보인다.
///
/// 하트를 따라가므로 위치를 노래 시간만으로 정할 수 없다. 대신 노래 시간이 흐른 만큼만
/// 잘게 나눠 움직인다. 그래서 슬로우가 걸리면 같은 비율로 느려지고, 프레임이 튀어도 경로가 같다.
/// </summary>
public class HomingObstacle : LevelObstacle
{
    readonly HomingSettings settings;
    readonly float cell;

    readonly Vector2 inward;          // 발사 방향 (격자 안쪽)
    readonly Vector2 restPosition;
    readonly Vector2 offscreenPosition;
    readonly float fireTime;          // = time
    readonly float enterStart;
    readonly float enterTime;         // 발사기가 제자리까지 날아오는 시간 (레벨 값이 없으면 설정값)
    readonly float exitStart;
    readonly float aimStart;          // 발사기가 하트 쪽으로 돌기 시작 (유도 끔)
    readonly float aimLock;           // 방향을 고정하는 때 (유도 끔)
    readonly float startSpeedWorld;
    readonly float launcherWorldSize;
    readonly float missileWorldSize;

    GameObject root;
    SpriteRenderer launcher;
    SpriteRenderer missile;
    SpriteRenderer explosionRing;
    SpriteRenderer explosionFlash;
    SpriteRenderer aimLine;           // 발사 방향 선 (유도 끔 + aimLine)
    TrailRenderer trail;              // 이어진 꼬리
    bool trailStarted;                // 발사 순간 꼬리를 지웠는지 (발사기 자리에서 끌려오는 꼬리가 생기지 않게)
    Color trailColor;                 // 꼬리 색 (바뀔 때만 다시 만든다)
    static Material trailMaterial;    // 꼬리 머티리얼 (모든 유도탄이 함께 쓴다)

    // 유도를 끈 유도탄의 겨냥
    bool aimLocked;
    Vector2 lockedAim;

    // 유도탄 상태 (발사 뒤 노래 시간이 흐른 만큼 계산해 둔다)
    bool launched;
    bool exploded;
    float simulatedTime;    // 여기까지 계산했다는 노래 시간
    float age;              // 발사 뒤 지난 노래 시간
    Vector2 position;
    Vector2 direction;
    float explodeTime;
    Vector2 explodePosition;
    bool explodeSoundPending;   // 터지는 소리를 아직 내지 않았는지
    float tickStartTime;        // 이번 Tick 직전의 노래 시간

    public HomingObstacle(ObstacleData data, ObstacleContext context, HomingSettings settings, GridSide side)
        : base(data, context)
    {
        this.settings = settings;
        cell = context.CellSize;

        inward = GridSideUtil.InwardDirection(side);
        launcherWorldSize = settings.launcherSize * cell;
        missileWorldSize = settings.missileSize * cell;

        restPosition = LauncherEdgePoint(context.grid, side, data) - inward * (settings.launcherDistance * cell);
        offscreenPosition = OutsideView(context.view, restPosition, EnterDirection(data, -inward), launcherWorldSize);

        float startSpeedCells = data.speed > 0f ? data.speed : settings.startSpeed;
        startSpeedWorld = startSpeedCells * cell;

        // 유도탄은 time에 발사된다. (하트에 닿는 시점은 플레이어 움직임에 따라 달라지므로)
        fireTime = data.time;
        enterTime = data.enterTime > 0f ? data.enterTime : settings.enterTime;
        enterStart = fireTime - Mathf.Max(settings.leadTime, enterTime);
        exitStart = fireTime + settings.stayTime;
        aimStart = fireTime - settings.aimTime;
        aimLock = fireTime - Mathf.Min(settings.aimLockTime, settings.aimTime);

        AppearTime = enterStart;
        EndTime = float.MaxValue;   // 언제 터질지 모르므로, 터지면 그때 정한다.
        LauncherSide = side;
        LauncherEndTime = exitStart + settings.exitTime;
    }

    protected override void OnSpawn()
    {
        root = new GameObject($"Homing {Data.side} {Data.line} @{Data.time:0.##}");
        root.transform.SetParent(Context.container, false);

        launcher = ShapeSprites.CreateRenderer("Launcher", root.transform,
            ShapeSprites.TriangleOutline(settings.launcherThickness), Context.Color, settings.launcherSortingOrder);
        missile = ShapeSprites.CreateRenderer("Missile", root.transform,
            ShapeSprites.Triangle, Context.Color, settings.missileSortingOrder);
        explosionRing = ShapeSprites.CreateRenderer("ExplosionRing", root.transform,
            ShapeSprites.Ring(0.08f), Context.Color, settings.explosionSortingOrder);
        explosionFlash = ShapeSprites.CreateRenderer("ExplosionFlash", root.transform,
            ShapeSprites.Circle, Context.Color, settings.explosionSortingOrder);

        // 발사 방향 선은 반투명 경고처럼 빛나지 않는다. (이름이 Warning이면 어둠 기믹에서 빛으로 치지 않는다)
        aimLine = ShapeSprites.CreateRenderer("Warning", root.transform, ShapeSprites.Square, Context.Color, settings.aimLineSortingOrder);
        aimLine.enabled = false;

        if (settings.enableTrail) CreateTrail();

        // 발사기와 유도탄은 격자 안쪽을 가리킨다.
        launcher.transform.rotation = RotationOf(inward);
        missile.enabled = false;
        explosionRing.enabled = false;
        explosionFlash.enabled = false;
        aimLocked = false;
        trailStarted = false;
    }

    /// <summary>유도탄을 따라다니며 지나간 길을 띠로 그리는 꼬리를 만든다.</summary>
    void CreateTrail()
    {
        if (trailMaterial == null)
        {
            trailMaterial = SpriteMaterial.Create("HomingTrail");
            if (trailMaterial != null) trailMaterial.mainTexture = Texture2D.whiteTexture;
        }

        var go = new GameObject("MissileTrail");
        go.transform.SetParent(root.transform, false);
        trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.alignment = LineAlignment.View;        // 2D 카메라를 정면으로 바라보게
        trail.textureMode = LineTextureMode.Stretch;
        trail.numCornerVertices = 4;                 // 꺾이는 곳을 둥글게
        trail.numCapVertices = 4;                    // 끝을 둥글게
        trail.autodestruct = false;
        trail.generateLightingData = false;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.sortingOrder = settings.trailSortingOrder;
        trail.time = settings.trailTime;
        trail.minVertexDistance = settings.trailVertexDistance * cell;
        trail.startWidth = missileWorldSize * settings.trailWidth;
        trail.endWidth = 0f;
        trail.emitting = false;
        trailColor = new Color(-1f, -1f, -1f, -1f);   // 처음에 꼭 색을 넣게
    }

    protected override void OnDespawn()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        root = null;
    }

    public override void Tick(float songTime, float previousSongTime)
    {
        if (root == null) return;

        settings.sound.PlayAt(fireTime, songTime, previousSongTime);
        tickStartTime = previousSongTime;
        UpdateLauncher(songTime);
        UpdateAimLine(songTime);
        Simulate(songTime);
        PlayExplodeSound(songTime);
        UpdateMissile(songTime);
        UpdateTrail(songTime);
        UpdateExplosion(songTime);
    }

    /// <summary>
    /// 발사기가 가리키는 방향. 유도를 켠 유도탄은 늘 격자 안쪽이다.
    /// 유도를 끈 유도탄은 aimStart부터 하트 쪽으로 서서히 돌고, aimLock에 그때 하트가 있던 쪽으로 고정한다.
    /// </summary>
    Vector2 AimDirection(float t)
    {
        if (!Data.straight || t < aimStart) return inward;
        if (aimLocked) return lockedAim;

        Vector2 toHeart = inward;
        if (Context.heart != null)
        {
            Vector2 d = (Vector2)Context.heart.transform.position - restPosition;
            if (d.sqrMagnitude > 0.0001f) toHeart = d.normalized;
        }

        if (t >= aimLock)
        {
            aimLocked = true;
            lockedAim = toHeart;
            return lockedAim;
        }

        float p = Mathf.SmoothStep(0f, 1f, (t - aimStart) / Mathf.Max(0.0001f, aimLock - aimStart));
        return ((Vector2)Vector3.Slerp(inward, toHeart, p)).normalized;
    }

    /// <summary>발사 방향 선: 발사기가 돌기 시작할 때 나타나 방향을 따라가고, 고정되면 진해지며, 발사하면 사라진다.</summary>
    void UpdateAimLine(float t)
    {
        bool visible = Data.straight && Data.aimLine && t >= aimStart && t < fireTime;
        aimLine.enabled = visible;
        if (!visible) return;

        Vector2 dir = AimDirection(t);
        Vector2 start = launcher.transform.position;
        float length = Context.view.width + Context.view.height;   // 화면 끝까지 넉넉히
        float appear = Mathf.Clamp01((t - aimStart) / 0.1f);
        float alpha = settings.aimLineAlpha * (aimLocked ? 1f : 0.5f) * appear;

        aimLine.transform.position = start + dir * (length * 0.5f);
        aimLine.transform.rotation = RotationOf(dir);
        aimLine.transform.localScale = new Vector3(length, settings.aimLineWidth * cell, 1f);
        aimLine.color = WarningColor(alpha);
    }

    /// <summary>이어진 꼬리: 날아가는 동안 유도탄을 따라 그려지고, 터지면 더 그리지 않아 남은 꼬리가 흐려지며 사라진다.</summary>
    void UpdateTrail(float t)
    {
        if (trail == null) return;

        if (launched && !trailStarted)
        {
            trail.transform.position = position;
            trail.Clear();   // 발사기 자리에서 끌려오는 꼬리가 생기지 않게 한 번 지운다.
            trailStarted = true;
        }

        bool flying = launched && !exploded;
        trail.emitting = flying;
        if (flying) trail.transform.position = position;

        // 화면 반전 중에는 색이 바뀌므로, 색이 달라질 때만 그라디언트를 다시 만든다.
        Color color = Context.Color;
        if (color == trailColor) return;
        trailColor = color;

        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(color.a * settings.trailAlpha, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
    }

    /// <summary>발사기: 화면 밖에서 들어옴 → 발사 순간 앞으로 튀어나갔다 돌아옴 → 작아지며 사라짐</summary>
    void UpdateLauncher(float t)
    {
        float enter = EnterCurve((t - enterStart) / enterTime, settings.enterCurve);
        Vector2 pos = Vector2.Lerp(offscreenPosition, restPosition, enter);
        float scale = Mathf.Lerp(0.6f, 1f, enter);
        float alpha = enter;

        // 유도를 끈 유도탄은 발사 전에 하트 쪽으로 돌아 방향을 맞춘다.
        Vector2 aim = AimDirection(t);
        launcher.transform.rotation = RotationOf(aim);

        // 발사 순간 쏘는 방향으로 튀어나간다. (빠르게 나갔다가 천천히 돌아온다)
        if (t >= fireTime && t < fireTime + settings.kickTime)
        {
            float k = (t - fireTime) / settings.kickTime;
            float kick = k < 0.25f ? EaseOutCubic(k / 0.25f) : 1f - EaseInOut((k - 0.25f) / 0.75f);
            pos += aim * (settings.kickDistance * cell * kick);
        }

        if (t >= exitStart)
        {
            float exit = Mathf.Clamp01((t - exitStart) / settings.exitTime);
            alpha *= 1f - exit;
            scale *= Mathf.Lerp(1f, 0.5f, exit);
        }

        launcher.enabled = alpha > 0f;
        launcher.transform.position = pos;
        launcher.transform.localScale = Vector3.one * (launcherWorldSize * scale);
        launcher.color = WithAlpha(Context.Color, alpha);
    }

    /// <summary>지난번에 계산한 시간부터 지금 노래 시간까지 잘게 나눠 유도탄을 움직인다.</summary>
    void Simulate(float t)
    {
        if (!launched)
        {
            if (t < fireTime) return;

            launched = true;
            simulatedTime = fireTime;
            position = restPosition;
            direction = inward;
            age = 0f;

            // 유도를 끈 유도탄은 발사기가 맞춰 둔 방향으로 쏘고, 그 뒤로는 곧게 날아간다.
            if (Data.straight) direction = AimDirection(t);
        }

        while (!exploded && simulatedTime < t)
        {
            float dt = Mathf.Min(settings.stepTime, t - simulatedTime);
            Step(dt);
            simulatedTime += dt;
        }
    }

    /// <summary>한 조각 시간만큼: 하트 쪽으로 꺾고, 빨라지고, 움직이고, 판정한다.</summary>
    void Step(float dt)
    {
        age += dt;

        float speed = Mathf.Min(settings.maxSpeed * cell, startSpeedWorld + settings.acceleration * cell * age);
        float turnRate = Mathf.Max(settings.minTurnRate, settings.startTurnRate - settings.turnRateDecay * age);

        // 하트 쪽으로 꺾되, 이번 조각에서 꺾을 수 있는 각도까지만 꺾는다. (유도를 껐으면 꺾지 않는다)
        if (Context.heart != null && !Data.straight)
        {
            Vector2 toHeart = (Vector2)Context.heart.transform.position - position;
            if (toHeart.sqrMagnitude > 0.0001f)
            {
                float wanted = Vector2.SignedAngle(direction, toHeart);
                float turn = Mathf.Clamp(wanted, -turnRate * dt, turnRate * dt);
                direction = (Quaternion.Euler(0f, 0f, turn) * direction).normalized;
            }
        }

        Vector2 from = position;
        position += direction * (speed * dt);

        // 하트에 닿으면 피격을 알리고 그 자리에서 터진다.
        if (Context.heart != null)
        {
            float hitDistance = Context.heart.HitRadius + missileWorldSize * 0.5f * settings.hitScale;
            if (DistanceToSegment(Context.heart.transform.position, from, position) <= hitDistance)
            {
                Context.onPlayerHit?.Invoke(this);
                Explode(simulatedTime + dt, position);
                return;
            }
        }

        // 직사각형 포탄이나 솟아 있는 바닥 포탄에 닿으면 그 자리에서 터진다.
        if (settings.explodeOnSolid && TouchesSolid(position, missileWorldSize * 0.5f * settings.hitScale))
        {
            Explode(simulatedTime + dt, position);
            return;
        }

        // 화면 밖으로 나가면 화면 가장자리에서 터진다. (터지는 모션이 보이게)
        if (!Context.view.Contains(position))
        {
            Vector2 edge = new Vector2(
                Mathf.Clamp(position.x, Context.view.xMin, Context.view.xMax),
                Mathf.Clamp(position.y, Context.view.yMin, Context.view.yMax));
            Explode(simulatedTime + dt, edge);
            return;
        }

        if (age >= settings.maxLifetime) Explode(simulatedTime + dt, position);
    }

    /// <summary>원(유도탄)이 지금 나와 있는 단단한 장애물에 닿는지</summary>
    bool TouchesSolid(Vector2 center, float radius)
    {
        if (Context.obstacles == null) return false;
        foreach (var obstacle in Context.obstacles)
        {
            if (obstacle.Resolved.TryGetSolidRect(out Rect rect) && CircleTouchesRect(center, radius, rect)) return true;
        }
        return false;
    }

    void Explode(float time, Vector2 at)
    {
        exploded = true;
        explodeTime = time;
        explodePosition = at;

        // 미리보기에서 시간을 옮겨 지난 폭발을 다시 계산할 때는 소리를 내지 않는다.
        explodeSoundPending = time > tickStartTime;

        // 터지는 모션과 발사기 퇴장이 모두 끝나면 지워도 된다.
        EndTime = Mathf.Max(time + settings.explosionTime, exitStart + settings.exitTime);
    }

    /// <summary>터진 프레임에 바로 소리를 낸다. Offset이 0보다 크면 그만큼 뒤에 낸다.</summary>
    void PlayExplodeSound(float t)
    {
        if (!explodeSoundPending) return;

        float delay = settings.explodeSound.offset;
        if (delay > 0f && t < explodeTime + delay) return;

        explodeSoundPending = false;
        SoundEffects.Play(settings.explodeSound.clip, settings.explodeSound.volume);
    }

    /// <summary>유도탄: 진행 방향으로 회전한 채 움직인다. 나타날 때 커지면서 선명해진다.</summary>
    void UpdateMissile(float t)
    {
        bool visible = launched && !exploded;
        missile.enabled = visible;
        if (!visible) return;

        float appear = settings.appearTime > 0f ? Mathf.Clamp01((t - fireTime) / settings.appearTime) : 1f;
        missile.transform.position = position;
        missile.transform.rotation = RotationOf(direction);
        missile.transform.localScale = Vector3.one * (missileWorldSize * Mathf.Lerp(0.5f, 1f, appear));
        missile.color = WithAlpha(Context.Color, appear);
    }

    /// <summary>터짐: 고리가 퍼지며 옅어지고, 가운데 번쩍임이 빠르게 줄어든다.</summary>
    void UpdateExplosion(float t)
    {
        bool visible = exploded && t < explodeTime + settings.explosionTime;
        explosionRing.enabled = visible;
        explosionFlash.enabled = visible;
        if (!visible) return;

        float k = Mathf.Clamp01((t - explodeTime) / settings.explosionTime);

        explosionRing.transform.position = explodePosition;
        explosionRing.transform.localScale = Vector3.one * (missileWorldSize * Mathf.Lerp(1f, settings.explosionScale, EaseOutCubic(k)));
        explosionRing.color = WithAlpha(Context.Color, 1f - k);

        explosionFlash.transform.position = explodePosition;
        explosionFlash.transform.localScale = Vector3.one * (missileWorldSize * Mathf.Lerp(1f, 0.2f, EaseOutCubic(k)));
        explosionFlash.color = WithAlpha(Context.Color, 1f - EaseOutCubic(k));
    }

    /// <summary>오른쪽을 가리키는 삼각형을 dir 방향으로 돌리는 회전</summary>
    static Quaternion RotationOf(Vector2 dir) => Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
}
