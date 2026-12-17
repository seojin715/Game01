using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>클리어 순간 연출(격자 물결, 하트 충격파) 설정. GameScreens 인스펙터에서 조절한다.</summary>
[Serializable]
public class ClearEffectSettings
{
    [Tooltip("클리어 순간 연출을 켤지")]
    public bool enabled = true;

    [Header("격자 물결")]
    [Tooltip("물결이 몇 번 퍼지는지")]
    [Range(0, 5)] public int waveCount = 2;

    [Tooltip("물결 사이 간격 (초)")]
    [Min(0.05f)] public float waveInterval = 0.45f;

    [Tooltip("하트 칸에서 한 칸 멀어질 때마다 늦게 켜지는 시간 (초). 작을수록 빨리 퍼진다.")]
    [Min(0f)] public float waveCellDelay = 0.06f;

    [Tooltip("칸이 켜지는 데 걸리는 시간 (초)")]
    [Min(0.01f)] public float waveRiseTime = 0.08f;

    [Tooltip("켜진 칸이 꺼지는 데 걸리는 시간 (초)")]
    [Min(0.01f)] public float waveFadeTime = 0.5f;

    [Tooltip("켜진 칸의 진하기")]
    [Range(0f, 1f)] public float waveAlpha = 0.45f;

    [Tooltip("켜진 칸의 밝기. 1보다 크면 Bloom으로 빛난다.")]
    [Range(1f, 8f)] public float waveGlow = 2.5f;

    [Tooltip("켜진 칸 크기 (칸 대비)")]
    [Range(0.1f, 1f)] public float waveCellScale = 0.86f;

    [Header("하트 충격파")]
    [Tooltip("하트에서 빛 고리가 화면 밖까지 퍼지는 시간 (초). 0이면 고리가 없다.")]
    [Min(0f)] public float ringTime = 0.8f;

    [Tooltip("빛 고리 두께 (지름 대비)")]
    [Range(0.005f, 0.2f)] public float ringThickness = 0.025f;

    [Tooltip("빛 고리 밝기. 1보다 크면 Bloom으로 빛난다.")]
    [Range(1f, 8f)] public float ringGlow = 3f;

    [Tooltip("카메라 흔들림 크기 (월드 단위). 0이면 흔들리지 않는다.")]
    [Min(0f)] public float shakeAmplitude = 0.15f;

    [Tooltip("카메라 흔들림 시간 (초)")]
    [Min(0f)] public float shakeTime = 0.4f;

    [Header("그리는 순서")]
    [Tooltip("켜진 칸. 격자 선(-10)보다 높고 하트(10)보다 낮게")]
    public int waveSortingOrder = 0;

    [Tooltip("빛 고리. 하트(10)보다 높게")]
    public int ringSortingOrder = 30;
}

/// <summary>
/// 클리어 순간 게임 화면 위의 연출.
/// 하트가 있는 칸부터 바깥으로 칸들이 차례로 환하게 켜졌다 꺼지는 물결이 퍼지고,
/// 동시에 하트에서 빛 고리가 화면 밖까지 퍼지며 카메라가 한 번 흔들린다.
/// 실제 시간(Time.unscaledDeltaTime)으로 움직여서 슬로우나 노래 멈춤과 무관하다.
/// </summary>
public class ClearCelebration
{
    static readonly int ColorProperty = Shader.PropertyToID("_Color");

    class Cell
    {
        public SpriteRenderer renderer;
        public float distance;   // 하트 칸에서 떨어진 거리 (칸)
    }

    readonly ClearEffectSettings settings;
    readonly List<Cell> cells = new List<Cell>();
    readonly GameObject root;
    readonly Material waveMaterial;
    readonly Material ringMaterial;
    readonly SpriteRenderer ring;
    readonly float ringMaxSize;   // 빛 고리가 화면을 다 덮는 지름 (월드)
    readonly float duration;      // 연출 전체 길이 (초)
    float time;

    public bool Finished => time >= duration;

    public ClearCelebration(ClearEffectSettings settings, GameGrid grid, Transform heart, Camera cam)
    {
        this.settings = settings;
        root = new GameObject("Clear Celebration");

        Vector2 center = heart != null ? (Vector2)heart.position : (grid != null ? (Vector2)grid.transform.position : Vector2.zero);

        // 격자 물결: 그 순간 격자에 있는 칸마다 정사각형 하나 (처음엔 꺼져 있다)
        float maxDistance = 0f;
        if (grid != null && settings.waveCount > 0)
        {
            waveMaterial = SpriteMaterial.Create("ClearWave");
            var b = grid.CurrentBounds;
            float cellWorld = grid.cellSize;
            for (int y = Mathf.CeilToInt(b.minY - 0.01f); y < Mathf.FloorToInt(b.maxY + 0.01f); y++)
            {
                for (int x = Mathf.CeilToInt(b.minX - 0.01f); x < Mathf.FloorToInt(b.maxX + 0.01f); x++)
                {
                    var position = new Vector2(grid.EdgeToWorldX(x + 0.5f), grid.EdgeToWorldY(y + 0.5f));
                    var renderer = ShapeSprites.CreateSquare("WaveCell", root.transform, Color.clear, settings.waveSortingOrder);
                    if (waveMaterial != null) renderer.sharedMaterial = waveMaterial;
                    renderer.transform.position = position;
                    renderer.transform.localScale = Vector3.one * (cellWorld * settings.waveCellScale);
                    renderer.enabled = false;

                    float distance = Vector2.Distance(position, center) / cellWorld;
                    maxDistance = Mathf.Max(maxDistance, distance);
                    cells.Add(new Cell { renderer = renderer, distance = distance });
                }
            }
        }

        // 하트 충격파: 하트 자리의 빛 고리
        if (settings.ringTime > 0f)
        {
            ringMaterial = SpriteMaterial.Create("ClearRing");
            ring = ShapeSprites.CreateRenderer("Ring", root.transform, ShapeSprites.Ring(settings.ringThickness), Color.clear, settings.ringSortingOrder);
            if (ringMaterial != null) ring.sharedMaterial = ringMaterial;
            ring.transform.position = center;
            ring.enabled = false;

            // 화면 네 귀퉁이 중 가장 먼 곳까지 덮는 지름
            float halfHeight = cam != null && cam.orthographic ? cam.orthographicSize : 6f;
            float halfWidth = halfHeight * (cam != null ? cam.aspect : 16f / 9f);
            Vector2 camCenter = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            float far = Mathf.Abs(center.x - camCenter.x) + halfWidth + Mathf.Abs(center.y - camCenter.y) + halfHeight;
            ringMaxSize = far * 2f;
        }

        CameraShake.Request(settings.shakeAmplitude, settings.shakeTime);

        float waveEnd = settings.waveCount > 0
            ? (settings.waveCount - 1) * settings.waveInterval + maxDistance * settings.waveCellDelay + settings.waveRiseTime + settings.waveFadeTime
            : 0f;
        duration = Mathf.Max(waveEnd, settings.ringTime);
    }

    /// <summary>실제 시간 dt만큼 연출을 진행한다. 다 끝나면 오브젝트를 지운다.</summary>
    public void Update(float dt)
    {
        if (root == null) return;
        time += dt;

        // 반전 중(흰 배경)이면 다른 흰 요소처럼 검게 그린다.
        Color color = ScreenInvert.Apply(Color.white);

        // 칸마다 물결들 중 가장 밝은 값을 쓴다.
        foreach (var cell in cells)
        {
            float brightness = 0f;
            for (int k = 0; k < settings.waveCount; k++)
            {
                float t = time - k * settings.waveInterval - cell.distance * settings.waveCellDelay;
                if (t < 0f) continue;
                float b = t < settings.waveRiseTime
                    ? t / settings.waveRiseTime
                    : 1f - Mathf.Clamp01((t - settings.waveRiseTime) / settings.waveFadeTime);
                brightness = Mathf.Max(brightness, b);
            }
            cell.renderer.enabled = brightness > 0f;
            cell.renderer.color = new Color(color.r, color.g, color.b, brightness * settings.waveAlpha);
        }
        if (waveMaterial != null) waveMaterial.SetColor(ColorProperty, SpriteMaterial.Glow(Color.white, settings.waveGlow));

        // 빛 고리: 처음에 빠르게 퍼지고 끝으로 갈수록 느려지며 옅어진다.
        if (ring != null)
        {
            float p = Mathf.Clamp01(time / settings.ringTime);
            float eased = 1f - (1f - p) * (1f - p) * (1f - p);
            ring.enabled = p < 1f;
            ring.transform.localScale = Vector3.one * Mathf.Max(0.01f, ringMaxSize * eased);
            ring.color = new Color(color.r, color.g, color.b, 1f - p);
            if (ringMaterial != null) ringMaterial.SetColor(ColorProperty, SpriteMaterial.Glow(Color.white, settings.ringGlow));
        }

        if (Finished) Dispose();
    }

    /// <summary>만든 오브젝트와 머티리얼을 지운다.</summary>
    public void Dispose()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        if (waveMaterial != null) UnityEngine.Object.Destroy(waveMaterial);
        if (ringMaterial != null) UnityEngine.Object.Destroy(ringMaterial);
    }
}
