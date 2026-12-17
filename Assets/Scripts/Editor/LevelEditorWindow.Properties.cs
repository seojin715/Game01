using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 레벨 에디터 오른쪽의 설정 칸.
/// 고른 장애물의 종류, 시간, 위치, 경고 시간 등을 바꾼다.
/// 위치(쪽과 줄, 바닥 포탄 칸)는 그 시간의 격자 그림에서 눌러서 고른다. 벽 이동이 있으면 그때의 격자 크기로 그린다.
/// 값이 0인 선택 항목은 게임에서 Level Player 인스펙터의 기본값을 쓴다.
/// </summary>
public partial class LevelEditorWindow
{
    const float PanelWidth = 300f;

    static readonly string[] SideKeys = { "left", "right", "top", "bottom" };
    static readonly string[] WallSideNames = { "왼쪽 벽", "오른쪽 벽", "위 벽", "아래 벽" };

    /// <summary>격자 범위 (칸 단위 벽 위치). 칸 x는 minX 이상 maxX 미만이다.</summary>
    struct GridRect
    {
        public int minX, maxX, minY, maxY;
        public int Columns => maxX - minX;
        public int RowCount => maxY - minY;
        public bool HasColumn(int x) => x >= minX && x < maxX;
        public bool HasRow(int y) => y >= minY && y < maxY;
    }

    /// <summary>씬의 Level Player와 Game Grid에서 읽은 기본값. 씬에 없으면 코드의 기본값을 쓴다.</summary>
    struct Defaults
    {
        public CannonSettings cannon;
        public LaserSettings laser;
        public FloorSettings floor;
        public HomingSettings homing;
        public SpikeSettings spike;
        public BoomerangSettings boomerang;
        public BurstSettings burst;
        public BlockSettings block;
        public DarkSettings dark;
        public float wallWarnTime, wallMoveTime;
        public int columns, rows, maxColumns, maxRows;
        public float leadIn;   // 노래 시작 전 준비 시간 (SongClock)
        public float captionTime;   // 안내 문구를 보여 주는 기본 시간 (GameScreens)
    }

    enum PickMode { SideLine, Laser, Cell, Preview }

    // 위치 정하는 방식 (target)
    static readonly string[] TargetKeys = { "", "random", "player" };
    static readonly string[] TargetLineNames = { "직접 고르기", "랜덤 위치", "플레이어 줄" };
    static readonly string[] TargetCellNames = { "직접 고르기", "랜덤 칸", "플레이어 칸" };

    // 랜덤·플레이어 줄일 때 어느 쪽에서 올지
    static readonly string[] TargetSideKeys = { "any", "row", "col", "left", "right", "top", "bottom" };
    static readonly string[] TargetSideNames = { "아무 쪽 (행·열 아무거나)", "행: 왼쪽·오른쪽 중", "열: 위·아래 중", "행: 왼쪽에서", "행: 오른쪽에서", "열: 위에서", "열: 아래에서" };

    // 발사기가 날아오는 쪽 (enterFrom)
    static readonly string[] EnterKeys = { "", "left", "right", "top", "bottom", "random" };
    static readonly string[] EnterNames = { "발사기 뒤쪽 (기본)", "왼쪽에서", "오른쪽에서", "위에서", "아래에서", "랜덤 (네 쪽 중)" };

    Defaults defaults;
    readonly List<ObstacleData> walls = new List<ObstacleData>();   // 벽 이동 이벤트 (시간 순)

    // 설정 칸에 무엇을 그릴지는 Layout 때 정해 두고 그 프레임 동안 바꾸지 않는다.
    // (같은 프레임 안에서 그리는 칸 수가 달라지면 유니티 GUI 배치가 어긋나기 때문)
    int panelMode;    // 0: 없음, 1: 하나, 2: 여러 개
    int panelIndex;
    bool panelHasAngle;   // 고른 것 중에 각도 레이저·포탄이 있는지 (반복 배치에 각도 이동을 보여 줄지)
    bool panelHasFloor;   // 고른 것 중에 바닥 포탄이 있는지 (반복 배치에 칸 이동을 보여 줄지)

    SongClock sceneClock;   // 씬의 노래 시계 (미리보기 중 재생 위치를 읽는다)

    /// <summary>OnGUI마다 처음에 부른다. 벽 이벤트와 씬 기본값을 새로 모은다.</summary>
    void PrepareFrame()
    {
        walls.Clear();
        foreach (var o in obstacles) if (o.type == "wall") walls.Add(o);
        walls.Sort((a, b) => a.time.CompareTo(b.time));

        var player = FindAnyObjectByType<LevelPlayer>();
        var grid = FindAnyObjectByType<GameGrid>();
        var clock = FindAnyObjectByType<SongClock>();
        var screens = FindAnyObjectByType<GameScreens>();
        sceneClock = clock;
        defaults = new Defaults
        {
            leadIn = clock != null ? clock.leadIn : 2f,
            captionTime = screens != null ? screens.captionTime : 3f,
            cannon = player != null ? player.cannon : new CannonSettings(),
            laser = player != null ? player.laser : new LaserSettings(),
            floor = player != null ? player.floor : new FloorSettings(),
            homing = player != null ? player.homing : new HomingSettings(),
            spike = player != null ? player.spike : new SpikeSettings(),
            boomerang = player != null ? player.boomerang : new BoomerangSettings(),
            burst = player != null ? player.burst : new BurstSettings(),
            block = player != null ? player.block : new BlockSettings(),
            dark = player != null ? player.dark : new DarkSettings(),
            wallWarnTime = grid != null ? grid.defaultWallWarnTime : 1f,
            wallMoveTime = grid != null ? grid.wallMoveTime : 0.5f,
            columns = grid != null ? grid.columns : 5,
            rows = grid != null ? grid.rows : 5,
            maxColumns = grid != null ? grid.maxColumns : 7,
            maxRows = grid != null ? grid.maxRows : 7,
        };

        if (Event.current.type == EventType.Layout)
        {
            selection.RemoveAll(i => i < 0 || i >= obstacles.Count);
            panelMode = selection.Count == 0 ? 0 : selection.Count == 1 ? 1 : 2;
            panelIndex = selection.Count > 0 ? selection[0] : -1;
            panelHasAngle = selection.Any(i => obstacles[i].IsAngled);
            panelHasFloor = selection.Any(i => obstacles[i].type == "floor" || obstacles[i].type == "burst");
        }
    }

    Defaults SceneDefaults() => defaults;

    /// <summary>
    /// 노래 시간 time일 때 격자 범위. 그 시간까지 도착한 벽 이동을 차례로 적용한다.
    /// (게임의 GameGrid와 같은 규칙: 움직인 벽의 반대쪽은 그대로, 그 방향 칸 수가 size가 된다)
    /// </summary>
    GridRect BoundsAt(float time)
    {
        var b = new GridRect { minX = 0, maxX = defaults.columns, minY = 0, maxY = defaults.rows };
        foreach (var w in walls)
        {
            if (w.time > time + 0.0001f) break;

            if (w.IsMultiWall)
            {
                foreach (var (moveSide, move) in w.WallMoves())
                {
                    int current = GridSideUtil.IsHorizontal(moveSide) ? b.Columns : b.RowCount;
                    MoveWall(ref b, moveSide, current + move);
                }
                continue;
            }

            if (GridSideUtil.TryParse(w.side, out var side)) MoveWall(ref b, side, w.size);
        }
        return b;
    }

    /// <summary>side 벽을 움직여 그 방향 칸 수를 size로 만든다. 범위를 벗어나면 움직이지 않는다.</summary>
    void MoveWall(ref GridRect b, GridSide side, int size)
    {
        int limit = GridSideUtil.IsHorizontal(side) ? defaults.maxColumns : defaults.maxRows;
        if (size < 1 || size > limit) return;

        switch (side)
        {
            case GridSide.Right: b.maxX = b.minX + size; break;
            case GridSide.Left: b.minX = b.maxX - size; break;
            case GridSide.Top: b.maxY = b.minY + size; break;
            default: b.minY = b.maxY - size; break;
        }
    }

    /// <summary>쪽 설정(left, row, any 등)으로 고를 수 있는 벽 중 하나에라도 정해 둔 줄이 있는지</summary>
    static bool HasFixedLine(ObstacleData o, GridRect b)
    {
        switch (o.side)
        {
            case "left": case "right": case "row": return b.HasRow(o.line);
            case "top": case "bottom": case "col": return b.HasColumn(o.line);
            default: return b.HasRow(o.line) || b.HasColumn(o.line);
        }
    }

    /// <summary>그 시간의 격자에 장애물이 가리키는 줄이나 칸이 있는지. 없으면 게임에서 나오지 않는다.</summary>
    bool IsPlacementValid(ObstacleData o)
    {
        var b = BoundsAt(o.time);

        if (o.IsAngled) return true;   // 각도 레이저·포탄은 줄을 쓰지 않는다.

        // 쪽은 랜덤이고 줄을 정해 둔 장애물은, 고를 수 있는 쪽 중 하나에라도 그 줄이 있어야 나온다.
        if (o.target == "random" && o.fixLine && o.type != "floor" && o.type != "burst")
        {
            return HasFixedLine(o, b);
        }

        switch (o.type)
        {
            case "portal":
            case "dark":
            case "clear":
            case "text":
                return true;

            // 홀수/짝수 칸 모두에 나오는 바닥 포탄은 그때 있는 칸 모두에 나온다.
            case "floor" when o.FloorPattern != "":
                return true;

            // 자리를 나타날 때 정하는 장애물은 그때 있는 줄·칸에서 고르므로 늘 나온다.
            case var _ when !string.IsNullOrEmpty(o.target):
                return true;

            case "floor":
            case "burst":
                return o.cell != null && o.cell.Length >= 2 && b.HasColumn(o.cell[0]) && b.HasRow(o.cell[1]);

            case "laser":
                if (!LaserObstacle.TryParseAxis(o.axis, out bool row)) return false;
                return row ? b.HasRow(o.line) : b.HasColumn(o.line);

            case "wall":
            {
                if (o.IsMultiWall) return o.WallMoves().Count > 0;
                if (!GridSideUtil.TryParse(o.side, out var side)) return false;
                int limit = GridSideUtil.IsHorizontal(side) ? defaults.maxColumns : defaults.maxRows;
                return o.size >= 1 && o.size <= limit;
            }

            default:
            {
                if (!GridSideUtil.TryParse(o.side, out var side)) return false;
                return GridSideUtil.IsHorizontal(side) ? b.HasRow(o.line) : b.HasColumn(o.line);
            }
        }
    }

    static int RowIndexOf(string type) => Array.FindIndex(Rows, r => r.type == type);

    // ───────────────────────── 설정 칸 ─────────────────────────

    void DrawPropertiesPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(PanelWidth));
        propertiesScroll = EditorGUILayout.BeginScrollView(propertiesScroll);

        if (panelMode == 1 && panelIndex >= 0 && panelIndex < obstacles.Count) DrawObstacle(panelIndex);
        else if (panelMode == 2) DrawManySelected();
        else DrawNothingSelected();

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    void DrawNothingSelected()
    {
        EditorGUILayout.LabelField("고른 장애물 없음", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "· 타임라인 빈 곳을 더블클릭하면 그 줄의 장애물이 추가됩니다.\n" +
            "· 줄 이름 옆 + 버튼은 주황 커서 시간에 추가합니다.\n" +
            "· 장애물을 누르면 여기에서 시간과 위치를 바꿀 수 있습니다.\n" +
            "· 같은 종류를 추가하면 바로 앞 장애물의 값을 이어받습니다.",
            MessageType.Info);

        EditorGUILayout.LabelField("장애물 수", obstacles.Count.ToString());
        EditorGUILayout.LabelField("곡 길이", $"{SongLength:0.0}초");

        int invalid = obstacles.Count(o => !IsPlacementValid(o));
        EditorGUILayout.HelpBox(invalid > 0
                ? $"{invalid}개는 그 시간의 격자에 줄이나 칸이 없어서 게임에서 나오지 않습니다. (빨간 테두리, ! 표시)"
                : "모든 장애물이 그 시간의 격자 안에 있습니다.",
            invalid > 0 ? MessageType.Warning : MessageType.None);
    }

    void DrawManySelected()
    {
        EditorGUILayout.LabelField($"{selection.Count}개 고름", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("끌면 함께 옮겨집니다. Ctrl+C로 복사하고, 주황 커서를 옮긴 뒤 Ctrl+V로 같은 간격 그대로 붙여 넣을 수 있습니다.", MessageType.Info);
        DrawCommonFields();
        DrawRepeatSection();
        DrawGroupButtons();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("복사")) CopySelection();
        if (GUILayout.Button("삭제"))
        {
            DeleteSelection();
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndHorizontal();
    }

    // 여러 개를 함께 고칠 때 바꾸지 않는 필드 (시간은 하나씩 정하고, 묶음은 묶기 버튼으로 정한다)
    static readonly HashSet<string> SharedEditSkip = new HashSet<string> { "time", "group" };

    // 값이 서로 다른 칸을 알려 줄 때 쓰는 이름
    static readonly Dictionary<string, string> FieldNames = new Dictionary<string, string>
    {
        { "side", "쪽" }, { "line", "줄" }, { "speed", "속도" }, { "axis", "레이저 방향" }, { "cell", "칸" },
        { "warnTime", "경고 시간" }, { "holdTime", "유지 시간" }, { "blockTime", "막는 시간" }, { "range", "사거리" },
        { "size", "벽 칸 수" }, { "moveTime", "이동 시간" }, { "enabled", "켜기/끄기" }, { "target", "위치 정하기" },
        { "enterFrom", "발사기 날아오는 쪽" }, { "enterTime", "발사기 날아오는 시간" }, { "leaveTime", "발사기 사라지는 시간" },
        { "length", "길이" }, { "thickness", "두께" }, { "chargeTime", "차지 시간" }, { "warnLength", "경고 길이" },
        { "angle", "각도" }, { "tilt", "기울기" }, { "straight", "유도" }, { "aimLine", "발사 방향 선" },
        { "returns", "되돌아가기" }, { "flickerTime", "깜빡이는 시간" }, { "fixLine", "줄 직접 정하기" },
        { "allowOverlap", "발사기 겹쳐도 됨" }, { "pattern", "나오는 칸" }, { "launcherAtBase", "발사기 처음 격자 자리" },
        { "moveLeft", "왼쪽 벽" }, { "moveRight", "오른쪽 벽" }, { "moveTop", "위쪽 벽" }, { "moveBottom", "아래쪽 벽" },
    };

    /// <summary>
    /// 같은 종류를 여러 개 골랐을 때, 첫 번째 것의 값으로 설정 칸을 보여 주고 고친 칸만 고른 것 모두에 똑같이 넣는다.
    /// 고치지 않은 칸은 저마다의 값 그대로 둔다. (시간과 묶음은 함께 고치지 않는다)
    /// </summary>
    void DrawCommonFields()
    {
        var picked = selection.Where(i => i >= 0 && i < obstacles.Count).Select(i => obstacles[i]).ToList();
        if (picked.Count < 2) return;

        GUILayout.Space(6f);
        if (picked.Any(o => o.type != picked[0].type))
        {
            EditorGUILayout.HelpBox("종류가 다른 장애물이 섞여 있어서 설정을 함께 고칠 수 없습니다. 같은 종류만 고르면 공통 설정을 한 번에 고칠 수 있습니다.", MessageType.None);
            return;
        }

        EditorGUILayout.LabelField($"{RowLabel(picked[0].type)} {picked.Count}개 함께 고치기", EditorStyles.boldLabel);

        // 고른 것끼리 값이 다른 칸을 알려 준다. (보이는 값은 첫 번째 것)
        var mixed = ObstacleFields()
            .Where(f => !SharedEditSkip.Contains(f.Name) && picked.Any(o => !SameValue(f.GetValue(o), f.GetValue(picked[0]))))
            .Select(f => FieldNames.TryGetValue(f.Name, out string name) ? name : f.Name)
            .ToList();
        EditorGUILayout.HelpBox(mixed.Count == 0
                ? "고친 칸은 고른 것 모두에 똑같이 들어갑니다."
                : $"값이 서로 다른 칸: {string.Join(", ", mixed)}\n보이는 값은 첫 번째 것입니다. 고친 칸만 모두에 똑같이 들어가고, 고치지 않은 칸은 저마다의 값 그대로입니다.",
            MessageType.None);

        // 첫 번째 것의 복사본으로 칸을 그리고, 그리는 동안 바뀐 필드만 골라 모두에 넣는다.
        // (칸에 따라 그리기를 중간에 끝내는 경우도 있어서 finally에서 넣는다)
        var proxy = Clone(picked[0]);
        var before = Clone(proxy);
        try
        {
            DrawObstacleFields(proxy);
        }
        finally
        {
            ApplyChangedFields(before, proxy, picked);
        }
    }

    /// <summary>before와 after에서 달라진 필드만 targets 모두에 똑같이 넣는다.</summary>
    static void ApplyChangedFields(ObstacleData before, ObstacleData after, List<ObstacleData> targets)
    {
        foreach (var field in ObstacleFields())
        {
            if (SharedEditSkip.Contains(field.Name)) continue;
            object value = field.GetValue(after);
            if (SameValue(field.GetValue(before), value)) continue;

            foreach (var target in targets)
            {
                field.SetValue(target, value is int[] cells ? (int[])cells.Clone() : value);   // 칸 배열은 따로 복사한다.
            }
        }
    }

    static IEnumerable<System.Reflection.FieldInfo> ObstacleFields() =>
        typeof(ObstacleData).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

    static bool SameValue(object a, object b)
    {
        if (a is int[] x && b is int[] y) return x.SequenceEqual(y);
        if (a is string sa && b is string sb) return sa == sb;
        if (a == null || b == null) return (a == null || a as string == "") && (b == null || b as string == "");
        return a.Equals(b);
    }

    static string RowLabel(string type)
    {
        foreach (var row in Rows) if (row.type == type) return row.label;
        return type;
    }

    void DrawObstacle(int index)
    {
        var o = obstacles[index];
        int row = RowIndexOf(o.type);

        EditorGUILayout.LabelField("장애물", EditorStyles.boldLabel);

        // 종류를 바꾸면 시간만 남기고 그 종류의 모양으로 새로 만든다.
        EditorGUI.BeginChangeCheck();
        int newRow = EditorGUILayout.Popup("종류", Mathf.Max(0, row), Rows.Select(r => r.label).ToArray());
        if (EditorGUI.EndChangeCheck() && newRow != row)
        {
            RecordUndo("종류 바꾸기");
            obstacles[index] = CreateObstacle(Rows[newRow].type, o.time);
            GUIUtility.ExitGUI();
        }

        DrawTimeField(o);
        if (o.group != 0) DrawGroupButtons();
        GUILayout.Space(6f);

        DrawObstacleFields(o);

        DrawRepeatSection();

        GUILayout.Space(8f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("복사")) CopySelection();
        if (GUILayout.Button("삭제"))
        {
            DeleteSelection();
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>종류에 맞는 설정 칸들 (시간과 종류는 빼고). 하나를 고를 때와 같은 종류 여러 개를 함께 고칠 때 쓴다.</summary>
    void DrawObstacleFields(ObstacleData o)
    {
        switch (o.type)
        {
            case "cannon":
                DrawShotDirection(o);
                EditOptional("속도 (칸/초)", o.speed, defaults.cannon.speed, v => o.speed = v);
                break;

            case "homing":
                DrawPlacement(o, PickMode.SideLine);
                EditOptional("처음 속도 (칸/초)", o.speed, defaults.homing.startSpeed, v => o.speed = v);

                // 유도를 끄면 쏘는 순간만 하트 쪽을 겨냥하고 곧게 날아간다.
                EditorGUI.BeginChangeCheck();
                bool homingOn = EditorGUILayout.Toggle(new GUIContent("유도", "끄면 쏘는 순간 하트가 있는 쪽으로 겨냥하고, 그 뒤로는 따라가지 않고 곧게 날아갑니다."), !o.straight);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("유도 켜기/끄기");
                    o.straight = !homingOn;
                }

                // 유도를 끈 유도탄은 발사 전에 발사 방향을 선으로 보여 줄 수 있다.
                if (o.straight)
                {
                    EditorGUI.BeginChangeCheck();
                    bool aimLine = EditorGUILayout.Toggle(new GUIContent("발사 방향 선", "켜면 발사기가 하트 쪽으로 도는 동안 발사될 방향이 반투명한 선으로 보입니다."), o.aimLine);
                    if (EditorGUI.EndChangeCheck())
                    {
                        RecordUndo("발사 방향 선 켜기/끄기");
                        o.aimLine = aimLine;
                    }
                }
                break;

            case "block":
                DrawPlacement(o, PickMode.SideLine);
                EditOptional("속도 (칸/초)", o.speed, defaults.block.speed, v => o.speed = v);
                EditOptional("길이 (칸)", o.length, defaults.block.length, v => o.length = v);
                EditOptional("두께 (칸)", o.thickness, defaults.block.thickness, v => o.thickness = v);

                // 지나가지 않고 정한 칸까지 나왔다가 나온 포탈로 되돌아가기
                EditorGUI.BeginChangeCheck();
                bool returns = EditorGUILayout.Toggle(new GUIContent("되돌아가기", "켜면 격자를 지나가지 않고, 아래 칸 수까지 나왔다가 멈춘 뒤 나온 포탈로 되돌아갑니다."), o.returns);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("되돌아가기 켜기/끄기");
                    o.returns = returns;
                }
                if (o.returns)
                {
                    EditOptional("나오는 칸 수", o.range, defaults.block.returnRange, v => o.range = v);
                    EditOptional("멈춰 있는 시간 (초)", o.holdTime, defaults.block.returnHoldTime, v => o.holdTime = v);
                }
                break;

            case "boomerang":
                DrawPlacement(o, PickMode.SideLine);
                EditOptional("발사 속도 (칸/초)", o.speed, defaults.boomerang.speed, v => o.speed = v);
                EditOptional("사거리 (칸)", o.range, defaults.boomerang.defaultRange, v => o.range = v);
                break;

            case "spike":
                DrawPlacement(o, PickMode.SideLine);
                EditOptional("경고 시간 (초)", o.warnTime, defaults.spike.defaultWarnTime, v => o.warnTime = v);
                EditOptional("유지 시간 (초)", o.holdTime, defaults.spike.defaultHoldTime, v => o.holdTime = v);
                break;

            case "laser":
                DrawShotDirection(o);
                EditOptional("경고 시간 (초)", o.warnTime, defaults.laser.defaultWarnTime, v => o.warnTime = v);
                EditOptional("경고 길이 (칸)", o.warnLength, defaults.laser.defaultWarnLength, v => o.warnLength = v);
                EditorGUILayout.LabelField(" ", "발사기 쪽 벽부터 보이는 칸 수. 기본 0은 격자 끝까지", EditorStyles.miniLabel);
                EditOptional("유지 시간 (초)", o.holdTime, defaults.laser.defaultHoldTime, v => o.holdTime = v);
                EditOptional("차지 시간 (초)", o.chargeTime, defaults.laser.openTime, v => o.chargeTime = v);
                EditOptional("두께 (칸)", o.thickness, defaults.laser.thickness, v => o.thickness = v);
                EditorGUILayout.LabelField(" ", "1이면 한 줄. 3이면 양옆 줄까지 덮는다", EditorStyles.miniLabel);
                break;

            case "floor":
                DrawFloorPattern(o);
                if (o.FloorPattern == "") DrawPlacement(o, PickMode.Cell);
                EditOptional("경고 시간 (초)", o.warnTime, defaults.floor.defaultWarnTime, v => o.warnTime = v);
                EditOptional("막는 시간 (초)", o.blockTime, defaults.floor.defaultBlockTime, v => o.blockTime = v);
                break;

            case "burst":
                DrawPlacement(o, PickMode.Cell);
                DrawBurstSide(o);
                EditOptional("조각 속도 (칸/초)", o.speed, defaults.burst.shardSpeed, v => o.speed = v);
                break;

            case "wall":
                DrawWallFields(o);
                break;

            case "portal":
                EditorGUI.BeginChangeCheck();
                bool enabled = EditorGUILayout.Toggle("켜기", o.enabled);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("텔레포트 켜기/끄기");
                    o.enabled = enabled;
                }
                EditorGUILayout.HelpBox(o.enabled
                    ? "이 시간부터 상하좌우 벽이 반대편과 이어집니다. 다음에 끄는 이벤트까지 유지됩니다."
                    : "이 시간부터 텔레포트가 꺼집니다.", MessageType.None);
                break;

            case "dark":
                EditorGUI.BeginChangeCheck();
                bool dark = EditorGUILayout.Toggle("어둡게", o.enabled);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("어둠 켜기/끄기");
                    o.enabled = dark;
                }
                if (o.enabled) EditOptional("깜빡이는 시간 (초)", o.flickerTime, defaults.dark.flickerTime, v => o.flickerTime = v);
                EditorGUILayout.HelpBox(o.enabled
                    ? "이 시간부터 불빛이 깜빡이다 꺼지며 맵이 어두워집니다. 포탄과 발사기가 더 밝게 빛나고, 포탄·발사기·하트 주변의 격자 선만 보입니다. 다음에 끄는 이벤트까지 유지됩니다."
                    : "이 시간부터 다시 밝아집니다.", MessageType.None);
                break;

            case "text":
                EditorGUILayout.LabelField("보여 줄 글자");
                EditorGUI.BeginChangeCheck();
                string caption = EditorGUILayout.TextArea(o.text ?? "", GUILayout.MinHeight(40f));
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("안내 문구 바꾸기");
                    o.text = caption;
                }
                EditOptional("보여 주는 시간 (초)", o.holdTime, defaults.captionTime, v => o.holdTime = v);
                EditorGUILayout.HelpBox("이 시간부터 화면 아래에 글자가 나타났다가 사라집니다. 튜토리얼 안내용이고, 미리보기에서도 보입니다. 기본 시간은 Game Screens의 Caption Time입니다.", MessageType.None);
                break;

            case "clear":
                EditorGUILayout.HelpBox(
                    "이 시간에 화면에 나와 있는 장애물, 발사기, 경고가 한꺼번에 사라집니다. 발사기만 나와 있고 아직 쏘지 않은 것도 사라져서 쏘지 않습니다.\n" +
                    "이 시간 뒤에 나타나는 장애물은 평소처럼 나오고, 벽 이동·텔레포트·어둠은 그대로입니다.", MessageType.None);
                break;

            default:
                EditorGUILayout.HelpBox($"알 수 없는 종류 '{o.type}'입니다. 게임에서는 건너뜁니다.", MessageType.Warning);
                break;
        }

        if (!IsPlacementValid(o))
        {
            EditorGUILayout.HelpBox("그 시간의 격자에 이 줄이나 칸이 없어서 게임에서 나오지 않습니다. 벽 이동으로 격자가 줄어든 때인지 확인해 주세요.", MessageType.Warning);
        }
    }

    /// <summary>
    /// 반복 배치: 고른 장애물을 간격(박 또는 초)마다 정한 개수만큼 더 놓는다.
    /// 줄 이동을 정하면 반복할 때마다 줄(바닥 포탄은 칸)도 옮긴다.
    /// </summary>
    void DrawRepeatSection()
    {
        GUILayout.Space(10f);
        EditorGUILayout.LabelField("반복 배치", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        repeatInterval = Mathf.Max(0.001f, EditorGUILayout.FloatField(new GUIContent("간격", "다음 것까지의 간격. 0.5박이면 반 박마다."), repeatInterval));
        repeatInBeats = EditorGUILayout.Popup(repeatInBeats ? 0 : 1, new[] { "박", "초" }, GUILayout.Width(44f)) == 0;
        EditorGUILayout.EndHorizontal();

        repeatCount = EditorGUILayout.IntSlider(new GUIContent("더 놓을 개수", "고른 것 말고 새로 놓을 개수"), repeatCount, 1, 64);
        repeatLineStep = EditorGUILayout.IntField(new GUIContent("줄 이동 (한 번에)", "반복할 때마다 줄 번호를 이만큼 옮긴다. 0이면 같은 줄. 벽 이동·텔레포트·어둠은 옮기지 않는다."), repeatLineStep);
        if (panelHasAngle)
        {
            repeatAngleStep = EditorGUILayout.FloatField(new GUIContent("각도 이동 (각도 레이저·포탄)", "반복할 때마다 발사기를 원을 따라 이만큼(도) 옮긴다. +면 시계 방향, -면 반시계 방향. 30이면 12개에 한 바퀴."), repeatAngleStep);
        }
        if (panelHasFloor)
        {
            repeatCellStep = EditorGUILayout.Vector2IntField(new GUIContent("칸 이동 (바닥 포탄)", "반복할 때마다 바닥 포탄 칸을 이만큼 옮긴다."), repeatCellStep);
        }

        float seconds = repeatInBeats ? repeatInterval * BeatLength : repeatInterval;
        EditorGUILayout.LabelField(" ", $"{seconds:0.###}초 간격으로 {repeatCount}번 더", EditorStyles.miniLabel);

        if (GUILayout.Button("반복 배치"))
        {
            RepeatSelection();
            GUIUtility.ExitGUI();
        }
    }

    /// <summary>분열탄이 화면 밖 어느 쪽에서 날아올지 고른다. 랜덤·플레이어 칸이면 행, 열, 아무 쪽도 고를 수 있다.</summary>
    void DrawBurstSide(ObstacleData o)
    {
        bool fixedPlace = string.IsNullOrEmpty(o.target);
        string[] keys = fixedPlace ? SideKeys : TargetSideKeys;
        string[] names = fixedPlace ? new[] { "왼쪽에서", "오른쪽에서", "위에서", "아래에서" } : TargetSideNames;

        EditorGUI.BeginChangeCheck();
        int picked = EditorGUILayout.Popup("날아오는 쪽", Mathf.Max(0, Array.IndexOf(keys, o.side)), names);
        if (EditorGUI.EndChangeCheck() || (fixedPlace && Array.IndexOf(keys, o.side) < 0))
        {
            RecordUndo("날아오는 쪽 바꾸기");
            o.side = keys[picked];
        }
    }

    /// <summary>
    /// 위치 정하기: 직접 고르기(격자 그림), 랜덤, 플레이어 줄(바닥 포탄은 칸) 중에서 고른다.
    /// 랜덤·플레이어 줄이면 어느 쪽에서 올지만 고르고, 실제 자리는 게임에서 나타나는 순간 정해진다.
    /// 발사기가 있는 장애물은 발사기가 날아오는 쪽도 고른다.
    /// </summary>
    static readonly string[] FloorPatternKeys = { "", "odd", "even" };
    static readonly string[] FloorPatternNames = { "한 칸", "홀수 칸 모두", "짝수 칸 모두" };

    /// <summary>바닥 포탄이 나올 칸: 한 칸, 또는 체스판 무늬로 홀수 칸·짝수 칸 모두</summary>
    void DrawFloorPattern(ObstacleData o)
    {
        int current = Mathf.Max(0, Array.IndexOf(FloorPatternKeys, o.FloorPattern));
        EditorGUI.BeginChangeCheck();
        int picked = EditorGUILayout.Popup("나오는 칸", current, FloorPatternNames);
        if (EditorGUI.EndChangeCheck() && picked != current)
        {
            RecordUndo("바닥 포탄 나오는 칸 바꾸기");
            o.pattern = FloorPatternKeys[picked];
            if (o.pattern != "") o.target = "";   // 홀수/짝수 칸 모두면 자리를 따로 고르지 않는다.
            GUIUtility.ExitGUI();
        }

        if (o.FloorPattern == "") return;

        // 그 시간의 격자를 체스판 무늬로 작게 보여 준다. (■ 나오는 칸)
        var b = BoundsAt(o.time);
        int parity = o.FloorPattern == "odd" ? 1 : 0;
        var lines = new System.Text.StringBuilder();
        for (int y = b.maxY - 1; y >= b.minY; y--)
        {
            for (int x = b.minX; x < b.maxX; x++) lines.Append(((x + y) & 1) == parity ? "■ " : "□ ");
            if (y > b.minY) lines.Append('\n');
        }
        EditorGUILayout.HelpBox("칸 [x, y]에서 x+y가 " + (parity == 1 ? "홀수" : "짝수") + "인 칸 모두에서 한꺼번에 튀어나옵니다. "
            + "(가운데 칸은 짝수) 그 시간의 격자에 있는 칸 모두가 대상이고, 소리는 한 번만 납니다.\n" + lines, MessageType.None);
    }

    void DrawPlacement(ObstacleData o, PickMode mode)
    {
        bool isCell = mode == PickMode.Cell;
        int targetIndex = Mathf.Max(0, Array.IndexOf(TargetKeys, o.target ?? ""));

        EditorGUI.BeginChangeCheck();
        int newTarget = EditorGUILayout.Popup("위치 정하기", targetIndex, isCell ? TargetCellNames : TargetLineNames);
        if (EditorGUI.EndChangeCheck() && newTarget != targetIndex)
        {
            RecordUndo("위치 정하기 바꾸기");
            o.target = TargetKeys[newTarget];

            // 직접 고르기로 돌아오면, 무작위용 쪽(row, col, any)을 실제 벽 쪽으로 바꿔 둔다.
            if (o.target == "" && !isCell && !GridSideUtil.TryParse(o.side, out _))
            {
                o.side = o.side == "col" ? "bottom" : "left";
                if (mode == PickMode.Laser) o.axis = o.side == "bottom" ? "col" : "row";
            }
            if (o.target != "" && !isCell && string.IsNullOrEmpty(o.side)) o.side = "any";
            GUIUtility.ExitGUI();   // 아래에 그릴 칸이 달라진다.
        }

        if (string.IsNullOrEmpty(o.target))
        {
            DrawGridPicker(o, mode);
        }
        else
        {
            if (!isCell)
            {
                int sideIndex = Mathf.Max(0, Array.IndexOf(TargetSideKeys, o.side ?? "any"));
                EditorGUI.BeginChangeCheck();
                int newSide = EditorGUILayout.Popup("어느 쪽에서", sideIndex, TargetSideNames);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("쪽 바꾸기");
                    o.side = TargetSideKeys[newSide];
                }

                // 쪽만 랜덤으로 두고 줄은 정해 둘 수 있다.
                if (o.target == "random") DrawFixedLine(o);
            }

            // 랜덤 자리와 하트 줄의 발사기는 기본으로 다른 발사기와 겹치지 않는다. 켜면 겹쳐도 된다. (발사기가 있는 장애물만)
            bool hasLauncher = o.type == "cannon" || o.type == "homing" || o.type == "boomerang" || o.type == "laser";
            if (hasLauncher)
            {
                string tooltip = o.target == "player"
                    ? "끄면(기본) 하트가 있는 줄에 발사기가 이미 있거나 그동안 나올 예정일 때, 겹치지 않는 무작위 자리로 옮깁니다. 빈자리가 없으면 이 장애물은 나오지 않습니다. 켜면 겹쳐도 하트 줄로 나옵니다."
                    : "끄면(기본) 발사기가 이미 있거나 그동안 나올 자리를 피하고, 빈자리가 없으면 이 장애물은 나오지 않습니다. 레이저는 다른 레이저가 있는 줄(반대쪽 벽 포함)도 피합니다. 켜면 겹쳐도 나옵니다.";
                var label = new GUIContent("발사기 겹쳐도 됨", tooltip);
                EditorGUI.BeginChangeCheck();
                bool allowOverlap = EditorGUILayout.Toggle(label, o.allowOverlap);
                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo("발사기 겹쳐도 됨 바꾸기");
                    o.allowOverlap = allowOverlap;
                }
            }

            string where = o.target == "player"
                ? (isCell ? "하트가 있는 칸" : hasLauncher && !o.allowOverlap ? "하트가 있는 줄(발사기가 차 있으면 빈 무작위 자리)" : "하트가 있는 줄")
                : (isCell ? "무작위 칸" : o.fixLine ? $"무작위 쪽의 {o.line}번 줄" : "무작위 줄");
            EditorGUILayout.HelpBox($"장애물이 나타나는 순간 {where}로 정해집니다. 플레이할 때마다 달라질 수 있습니다.", MessageType.None);
        }

        DrawLauncherEnter(o);
    }

    /// <summary>발사기가 날아오는 쪽과 시간, 자리 기준을 고른다.</summary>
    void DrawLauncherEnter(ObstacleData o)
    {
        // 발사기가 있는 장애물만 날아오는 쪽을 고른다. (가시와 바닥 포탄은 발사기가 없다)
        if (o.type == "cannon" || o.type == "homing" || o.type == "boomerang" || o.type == "laser")
        {
            int enterIndex = Mathf.Max(0, Array.IndexOf(EnterKeys, o.enterFrom ?? ""));
            EditorGUI.BeginChangeCheck();
            int newEnter = EditorGUILayout.Popup(new GUIContent("발사기 날아오는 쪽", "발사기가 화면 밖 어느 쪽에서 날아와 자리 잡는지. 나갈 때도 그쪽으로 나간다."), enterIndex, EnterNames);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("발사기 날아오는 쪽 바꾸기");
                o.enterFrom = EnterKeys[newEnter];
            }

            float defaultEnterTime = o.type == "cannon" ? defaults.cannon.enterTime
                : o.type == "homing" ? defaults.homing.enterTime
                : o.type == "boomerang" ? defaults.boomerang.enterTime
                : defaults.laser.enterTime;
            EditOptional("발사기 날아오는 시간 (초)", o.enterTime, defaultEnterTime, v => o.enterTime = v);

            // 일반 포탄은 쏜 뒤 발사기가 사라지기까지의 시간도 장애물마다 정할 수 있다. (짧게 하면 빨리 비켜 준다)
            if (o.type == "cannon")
            {
                var cannonDefaults = defaults.cannon;
                EditOptional("발사기 사라지는 시간 (초)", o.leaveTime, cannonDefaults.stayTime + cannonDefaults.blinkTime + cannonDefaults.exitTime, v => o.leaveTime = v);
            }

            if (o.IsAngled) return;   // 각도 레이저·포탄은 벽에 붙지 않으므로 아래 설정이 없다.

            var atBaseLabel = new GUIContent("발사기 처음 격자 자리", "켜면 격자가 줄어도 발사기가 처음 격자(5x5)의 벽 바깥에 있습니다. 시간은 그대로 그때의 벽에 닿는 순간입니다.");

            // 레벨 전체 설정이 켜져 있으면 모든 발사기가 이미 처음 자리라서, 켜진 채로 잠가 둔다.
            if (level.launcherAtBase)
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.Toggle(new GUIContent(atBaseLabel.text + " (레벨 전체)", "맨 위의 '발사기 처음 격자 자리'가 켜져 있어 모든 발사기가 처음 격자 자리에 있습니다."), true);
                return;
            }

            EditorGUI.BeginChangeCheck();
            bool atBase = EditorGUILayout.Toggle(atBaseLabel, o.launcherAtBase);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("발사기 자리 바꾸기");
                o.launcherAtBase = atBase;
            }
        }
    }

    // ───────────────────────── 각도 레이저·포탄 ─────────────────────────

    /// <summary>레이저나 일반 포탄을 가로·세로 줄로 쏠지, 격자를 둘러싼 원 위에서 비스듬히 쏠지 고르고 자리를 정한다.</summary>
    void DrawShotDirection(ObstacleData o)
    {
        bool isLaser = o.type == "laser";
        EditorGUI.BeginChangeCheck();
        int kind = EditorGUILayout.Popup(new GUIContent("쏘는 방향", "각도: 격자를 둘러싼 원 위에 발사기를 두고 격자 가운데를 비스듬히 쏩니다."), o.IsAngled ? 1 : 0,
            new[] { new GUIContent("가로·세로 줄"), new GUIContent("각도 (격자 가운데로)") });
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo(isLaser ? "레이저 쏘는 방향 바꾸기" : "포탄 쏘는 방향 바꾸기");
            if (isLaser)
            {
                o.axis = kind == 1 ? "angle" : "row";
                o.side = kind == 1 ? "" : "left";
            }
            else
            {
                o.side = kind == 1 ? ObstacleData.AngleSide : "left";   // 일반 포탄은 side로 구분한다.
            }
            o.target = "";
            o.launcherAtBase = false;
            GUIUtility.ExitGUI();   // 아래에 그릴 칸이 달라진다.
        }

        if (!o.IsAngled)
        {
            DrawPlacement(o, isLaser ? PickMode.Laser : PickMode.SideLine);
            return;
        }

        DrawAnglePicker(o);

        EditorGUI.BeginChangeCheck();
        float angle = EditorGUILayout.FloatField(new GUIContent("발사기 각도 (도)", "시계처럼 0이 위, 90이 오른쪽, 180이 아래, 270이 왼쪽입니다."), o.angle);
        float tilt = EditorGUILayout.Slider(new GUIContent("기울기 (도)", "격자 가운데를 향한 방향에서 더 트는 정도입니다. +면 시계 방향, -면 반시계 방향. 0이면 가운데를 지납니다."), o.tilt, -45f, 45f);
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo("각도 바꾸기");
            o.angle = NormalizeAngle(angle);
            o.tilt = (float)Math.Round(tilt, 1);
        }

        DrawLauncherEnter(o);
    }

    /// <summary>각도를 0 이상 360 미만으로 맞춘다. (-30이면 330)</summary>
    static float NormalizeAngle(float angle)
    {
        float rounded = (float)Math.Round(Mathf.Repeat(angle, 360f), 3);
        return rounded >= 360f ? 0f : rounded;
    }

    /// <summary>격자와 발사기가 서는 원, 레이저나 포탄이 지나갈 길을 그린다. 원 둘레를 누르거나 끌면 15도 단위로 자리를 고른다.</summary>
    void DrawAnglePicker(ObstacleData o)
    {
        const float AngleStep = 15f;
        var e = Event.current;
        var b = BoundsAt(o.time);

        // 칸 단위 계산은 게임(LaserObstacle.AngleShot)과 같다. 원점은 처음 격자의 가운데다.
        bool isLaser = o.type == "laser";
        float ringRadius = isLaser ? defaults.laser.angleRadius : defaults.cannon.angleRadius;
        float baseX = defaults.columns * 0.5f, baseY = defaults.rows * 0.5f;
        float growX = Mathf.Max(0f, -b.minX, b.maxX - defaults.columns);
        float growY = Mathf.Max(0f, -b.minY, b.maxY - defaults.rows);
        Vector2 radius = new Vector2(ringRadius + growX, ringRadius + growY);
        Vector2 target = new Vector2((b.minX + b.maxX) * 0.5f - baseX, (b.minY + b.maxY) * 0.5f - baseY);
        LaserObstacle.AngleRay(Vector2.zero, radius, target, o.angle, o.tilt, out Vector2 origin, out Vector2 direction);

        EditorGUILayout.LabelField("위치 (원 둘레를 누르거나 끄세요)", EditorStyles.miniBoldLabel);
        float half = Mathf.Max(radius.x, radius.y, 1f) + 0.6f;   // 그림 가운데에서 끝까지 (칸)
        float size = Mathf.Min(PanelWidth - 60f, 230f);
        Rect area = GUILayoutUtility.GetRect(size, size, GUILayout.ExpandWidth(false));
        area.x += Mathf.Max(0f, (PanelWidth - 24f - size) * 0.5f);   // 가운데로
        float unit = size * 0.5f / half;
        Vector2 ToPicture(Vector2 p) => area.center + new Vector2(p.x, -p.y) * unit;

        if (e.type == EventType.Repaint)
        {
            // 격자 칸
            for (int gy = b.minY; gy < b.maxY; gy++)
            {
                for (int gx = b.minX; gx < b.maxX; gx++)
                {
                    Vector2 corner = ToPicture(new Vector2(gx - baseX, gy + 1 - baseY));   // 칸의 왼쪽 위
                    EditorGUI.DrawRect(new Rect(corner.x + 1f, corner.y + 1f, unit - 2f, unit - 2f), new Color(0.24f, 0.24f, 0.24f));
                }
            }

            // 고를 수 있는 자리 (15도마다 점)
            for (float a = 0f; a < 360f; a += AngleStep)
            {
                LaserObstacle.AngleRay(Vector2.zero, radius, target, a, 0f, out Vector2 dot, out _);
                DrawDot(ToPicture(dot), 3f, Color.gray);
            }

            // 레이저(포탄)가 지나갈 길과 발사기. 길은 원의 반대쪽에서 멈춰 그림 밖으로 나가지 않게 한다.
            Color color = TypeColor(o.type);
            float length = 2f * Mathf.Min(radius.x, radius.y) * Mathf.Max(0.1f, Mathf.Cos(o.tilt * Mathf.Deg2Rad));
            var oldColor = Handles.color;
            Handles.color = new Color(color.r, color.g, color.b, 0.5f);
            float pathWidth = isLaser ? defaults.laser.thickness * defaults.laser.beamWidth : defaults.cannon.ballSize;
            Handles.DrawAAPolyLine(unit * pathWidth, ToPicture(origin), ToPicture(origin + direction * length));
            Handles.color = oldColor;
            DrawDot(ToPicture(origin), 10f, color);
        }

        // 이 그림에서 누르기 시작했을 때만 끌기를 받는다. (타임라인에서 끌어온 마우스에는 반응하지 않게)
        int control = GUIUtility.GetControlID("LaserAnglePicker".GetHashCode(), FocusType.Passive);
        if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition)) GUIUtility.hotControl = control;
        bool dragging = GUIUtility.hotControl == control;
        if (dragging && e.type == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            e.Use();
        }
        else if (dragging && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
        {
            Vector2 offset = e.mousePosition - area.center;
            float picked = Mathf.Atan2(offset.x / radius.x, -offset.y / radius.y) * Mathf.Rad2Deg;   // 위가 0도, 시계 방향
            picked = NormalizeAngle(Mathf.Round(picked / AngleStep) * AngleStep);
            if (picked != o.angle)
            {
                RecordUndo("각도 고르기");
                o.angle = picked;
            }
            GUI.FocusControl(null);
            e.Use();
        }
    }

    static void DrawDot(Vector2 center, float size, Color color) =>
        EditorGUI.DrawRect(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), color);

    /// <summary>시간 칸과 배치 단위만큼 앞뒤로 옮기는 버튼. 아래에 몇 번째 박인지와 그 종류에서 time의 뜻을 보여 준다.</summary>
    void DrawTimeField(ObstacleData o)
    {
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.BeginHorizontal();
        float time = EditorGUILayout.FloatField(new GUIContent("시간 (초)", TimeMeaning(o.type)), o.time);
        float step = SnapStep > 0f ? SnapStep : 0.01f;
        if (GUILayout.Button(new GUIContent("◀", "배치 단위만큼 앞으로"), EditorStyles.miniButtonLeft, GUILayout.Width(24f))) time = Snap(o.time - step);
        if (GUILayout.Button(new GUIContent("▶", "배치 단위만큼 뒤로"), EditorStyles.miniButtonRight, GUILayout.Width(24f))) time = Snap(o.time + step);
        EditorGUILayout.EndHorizontal();
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo("시간 바꾸기");
            o.time = ClampTime(RoundTime(time));
        }

        EditorGUILayout.LabelField(" ", $"{BeatAt(o.time) + 1f:0.##}번째 박 · {TimeMeaning(o.type)}", EditorStyles.miniLabel);
    }

    static string TimeMeaning(string type)
    {
        switch (type)
        {
            case "cannon": return "포탄이 격자에 닿는 순간";
            case "homing": return "유도탄이 발사되는 순간";
            case "boomerang": return "부메랑이 처음 격자에 닿는 순간";
            case "block": return "직사각형 앞면이 격자에 닿는 순간";
            case "spike": return "가시가 다 튀어나온 순간";
            case "laser": return "레이저가 켜지는 순간";
            case "floor": return "바닥 포탄이 튀어나오는 순간";
            case "burst": return "네 조각으로 갈라지는 순간";
            case "wall": return "벽이 도착하는 순간";
            case "portal": return "텔레포트가 켜지거나 꺼지는 순간";
            case "dark": return "어두워지거나 밝아지기 시작하는 순간";
            case "clear": return "나와 있는 것이 모두 사라지는 순간";
            case "text": return "글자가 나타나는 순간";
            default: return "";
        }
    }

    /// <summary>0이면 기본값을 쓰는 선택 값. 옆에 지금 쓰일 기본값을 보여 준다.</summary>
    void EditOptional(string label, float value, float defaultValue, Action<float> apply)
    {
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.BeginHorizontal();
        float v = EditorGUILayout.FloatField(new GUIContent(label, "0이면 Level Player 인스펙터의 기본값을 씁니다."), value);
        GUILayout.Label(value > 0f ? "" : $"기본 {defaultValue:0.##}", EditorStyles.miniLabel, GUILayout.Width(52f));
        EditorGUILayout.EndHorizontal();
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo(label + " 바꾸기");
            apply(Mathf.Max(0f, (float)Math.Round(v, 4)));
        }
    }

    void DrawWallFields(ObstacleData o)
    {
        // 벽 하나만 움직일지, 여러 개를 한 번에 움직일지 고른다.
        EditorGUI.BeginChangeCheck();
        bool multi = EditorGUILayout.Toggle(new GUIContent("여러 벽 한 번에", "켜면 네 벽을 각각 몇 칸씩 움직일지 한 번에 정합니다."), o.IsMultiWall);
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo("벽 이동 방식 바꾸기");
            o.side = multi ? ObstacleData.MultiWallSide : "right";
            o.moveLeft = o.moveRight = o.moveTop = o.moveBottom = 0;
            if (!multi) o.size = Mathf.Clamp(defaults.columns, 1, defaults.maxColumns);
            GUIUtility.ExitGUI();   // 아래에 그릴 칸이 달라진다.
        }

        if (multi) DrawMultiWallMoves(o);
        else DrawSingleWallMove(o);

        EditOptional("경고 시간 (초)", o.warnTime, defaults.wallWarnTime, v => o.warnTime = v);
        EditOptional("이동 시간 (초)", o.moveTime, defaults.wallMoveTime, v => o.moveTime = v);

        var b = BoundsAt(o.time);
        EditorGUILayout.LabelField("움직인 뒤 격자", $"가로 {b.Columns}칸 × 세로 {b.RowCount}칸");
        DrawGridPicker(o, PickMode.Preview);
    }

    /// <summary>랜덤 위치에서 줄 번호만 정해 두기. 왼쪽·오른쪽 벽이면 가로줄(0이 아래), 위·아래 벽이면 세로줄(0이 왼쪽)이다.</summary>
    void DrawFixedLine(ObstacleData o)
    {
        var label = new GUIContent("줄 직접 정하기", "켜면 쪽만 무작위로 고르고 줄은 아래 번호로 정합니다. 왼쪽·오른쪽 벽이면 가로줄(0이 아래), 위·아래 벽이면 세로줄(0이 왼쪽)입니다.");
        var b = BoundsAt(o.time);
        int first = Mathf.Min(b.minX, b.minY);
        int last = Mathf.Max(first, Mathf.Max(b.maxX, b.maxY) - 1);

        EditorGUI.BeginChangeCheck();
        bool fixLine = EditorGUILayout.Toggle(label, o.fixLine);
        int line = fixLine ? EditorGUILayout.IntSlider("줄 번호", Mathf.Clamp(o.line, first, last), first, last) : o.line;
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo("줄 직접 정하기 바꾸기");
            o.fixLine = fixLine;
            o.line = line;
        }
    }

    /// <summary>벽 하나: 어느 벽을 움직여 그 방향 칸 수를 몇으로 만들지</summary>
    void DrawSingleWallMove(ObstacleData o)
    {
        int sideIndex = Mathf.Max(0, Array.IndexOf(SideKeys, o.side));

        EditorGUI.BeginChangeCheck();
        int newSide = EditorGUILayout.Popup("움직일 벽", sideIndex, WallSideNames);
        bool horizontal = newSide < 2;
        int limit = horizontal ? defaults.maxColumns : defaults.maxRows;
        int size = EditorGUILayout.IntSlider(horizontal ? "움직인 뒤 가로 칸 수" : "움직인 뒤 세로 칸 수", Mathf.Clamp(o.size, 1, limit), 1, limit);
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo("벽 이동 바꾸기");
            o.side = SideKeys[newSide];
            o.size = size;
        }
    }

    /// <summary>여러 벽: 네 벽을 각각 몇 칸 움직일지. +면 늘어나고 -면 줄어든다.</summary>
    void DrawMultiWallMoves(ObstacleData o)
    {
        EditorGUILayout.LabelField("+는 바깥으로(칸이 늘어남), -는 안쪽으로(칸이 줄어듦), 0은 그대로", EditorStyles.miniLabel);

        int columns = defaults.maxColumns - 1;
        int rows = defaults.maxRows - 1;

        EditorGUI.BeginChangeCheck();
        int left = EditorGUILayout.IntSlider("왼쪽 벽", o.moveLeft, -columns, columns);
        int right = EditorGUILayout.IntSlider("오른쪽 벽", o.moveRight, -columns, columns);
        int top = EditorGUILayout.IntSlider("위쪽 벽", o.moveTop, -rows, rows);
        int bottom = EditorGUILayout.IntSlider("아래쪽 벽", o.moveBottom, -rows, rows);
        if (EditorGUI.EndChangeCheck())
        {
            RecordUndo("벽 이동 바꾸기");
            o.moveLeft = left;
            o.moveRight = right;
            o.moveTop = top;
            o.moveBottom = bottom;
        }
    }

    // ───────────────────────── 격자 그림 ─────────────────────────

    /// <summary>
    /// 그 시간의 격자를 그리고, 눌러서 위치를 고른다.
    /// SideLine: 바깥 칸(벽 바로 밖)을 눌러 발사기·가시의 쪽과 줄을 고른다.
    /// Laser: 바깥 칸을 눌러 줄과 발사기 쪽을 고른다. (왼쪽/오른쪽이면 가로줄, 위/아래면 세로줄)
    /// Cell: 안쪽 칸을 눌러 바닥 포탄 칸을 고른다.
    /// Preview: 보여 주기만 한다. (벽 이동)
    /// </summary>
    void DrawGridPicker(ObstacleData o, PickMode mode)
    {
        var e = Event.current;
        var b = BoundsAt(o.time);
        int columns = Mathf.Max(1, b.Columns);
        int rowCount = Mathf.Max(1, b.RowCount);
        float cell = Mathf.Floor(Mathf.Min(30f, (PanelWidth - 40f) / (columns + 2), 230f / (rowCount + 2)));

        string caption = mode == PickMode.Cell ? "위치 (칸을 누르세요)" : mode == PickMode.Preview ? "" : "위치 (바깥 칸을 누르세요)";
        if (caption != "") EditorGUILayout.LabelField(caption, EditorStyles.miniBoldLabel);

        Rect area = GUILayoutUtility.GetRect((columns + 2) * cell, (rowCount + 2) * cell, GUILayout.ExpandWidth(false));
        area.x += Mathf.Max(0f, (PanelWidth - 24f - area.width) * 0.5f);   // 가운데로

        // 칸 좌표 (gx, gy)의 그림 위치. 바깥 칸은 minX - 1, maxX, minY - 1, maxY다.
        Rect CellRect(int gx, int gy) => new Rect(area.x + (gx - b.minX + 1) * cell + 1f, area.y + (b.maxY - gy) * cell + 1f, cell - 2f, cell - 2f);

        // 지금 고른 바깥 칸
        bool hasSide = GridSideUtil.TryParse(o.side, out var side);
        if (mode == PickMode.Laser && !hasSide && LaserObstacle.TryParseAxis(o.axis, out bool laserRow))
        {
            side = LaserObstacle.DefaultSide(laserRow);
            hasSide = true;
        }

        Color color = TypeColor(o.type);
        bool showSlots = mode == PickMode.SideLine || mode == PickMode.Laser;

        if (e.type == EventType.Repaint)
        {
            for (int gy = b.minY - 1; gy <= b.maxY; gy++)
            {
                for (int gx = b.minX - 1; gx <= b.maxX; gx++)
                {
                    bool insideX = b.HasColumn(gx), insideY = b.HasRow(gy);
                    bool inside = insideX && insideY;
                    bool slot = insideX != insideY;   // 바깥 칸 (모서리는 뺀다)
                    if (!inside && !(slot && showSlots)) continue;

                    Rect r = CellRect(gx, gy);
                    Color fill = inside ? new Color(0.24f, 0.24f, 0.24f) : new Color(0.17f, 0.17f, 0.17f);

                    if (inside && IsHighlightedCell(o, mode, b, side, hasSide, gx, gy)) fill = Color.Lerp(fill, color, 0.45f);
                    if (slot && hasSide && IsSelectedSlot(o, side, b, gx, gy)) fill = color;

                    EditorGUI.DrawRect(r, fill);

                    if (slot)
                    {
                        // 바깥 칸에는 줄 번호를 적는다.
                        int line = insideY ? gy : gx;
                        GUI.Label(r, line.ToString(), CenteredMini(slot && hasSide && IsSelectedSlot(o, side, b, gx, gy) ? Color.black : Color.gray));
                    }
                    else if (mode == PickMode.Cell)
                    {
                        GUI.Label(r, $"{gx},{gy}", CenteredMini(new Color(1f, 1f, 1f, 0.35f)));
                    }
                }
            }

            // 벽 이동 미리보기: 움직인 벽을 굵게 칠한다.
            if (mode == PickMode.Preview && GridSideUtil.TryParse(o.side, out var wallSide))
            {
                Rect inner = new Rect(area.x + cell, area.y + cell, columns * cell, rowCount * cell);
                const float t = 3f;
                Rect bar = wallSide == GridSide.Left ? new Rect(inner.x - t, inner.y, t, inner.height)
                    : wallSide == GridSide.Right ? new Rect(inner.xMax, inner.y, t, inner.height)
                    : wallSide == GridSide.Top ? new Rect(inner.x, inner.y - t, inner.width, t)
                    : new Rect(inner.x, inner.yMax, inner.width, t);
                EditorGUI.DrawRect(bar, color);
            }
        }

        // 눌러서 고르기
        if (mode != PickMode.Preview && e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition))
        {
            int gx = Mathf.FloorToInt((e.mousePosition.x - area.x) / cell) + b.minX - 1;
            int gy = b.maxY - Mathf.FloorToInt((e.mousePosition.y - area.y) / cell);
            bool insideX = b.HasColumn(gx), insideY = b.HasRow(gy);

            if (mode == PickMode.Cell && insideX && insideY)
            {
                RecordUndo("칸 고르기");
                o.cell = new[] { gx, gy };
                e.Use();
            }
            else if (showSlots && insideX != insideY)
            {
                GridSide picked = insideY ? (gx < b.minX ? GridSide.Left : GridSide.Right) : (gy < b.minY ? GridSide.Bottom : GridSide.Top);
                RecordUndo("위치 고르기");
                o.side = SideKeys[(int)picked];
                o.line = insideY ? gy : gx;
                if (mode == PickMode.Laser) o.axis = GridSideUtil.IsHorizontal(picked) ? "row" : "col";
                e.Use();
            }
            GUI.FocusControl(null);
        }

        EditorGUILayout.LabelField(PlacementText(o, mode, side, hasSide), EditorStyles.centeredGreyMiniLabel);
        GUILayout.Space(4f);
    }

    static Color TypeColor(string type)
    {
        int i = RowIndexOf(type);
        return i >= 0 ? Rows[i].color : Color.white;
    }

    /// <summary>고른 바깥 칸인지</summary>
    static bool IsSelectedSlot(ObstacleData o, GridSide side, GridRect b, int gx, int gy)
    {
        switch (side)
        {
            case GridSide.Left: return gx == b.minX - 1 && gy == o.line;
            case GridSide.Right: return gx == b.maxX && gy == o.line;
            case GridSide.Bottom: return gy == b.minY - 1 && gx == o.line;
            default: return gy == b.maxY && gx == o.line;
        }
    }

    /// <summary>
    /// 장애물이 지나가거나 닿는 안쪽 칸을 옅게 칠한다.
    /// 일반 포탄·레이저: 그 줄 전체, 부메랑: 되돌아오는 칸까지, 가시: 벽 옆 첫 칸, 바닥 포탄: 고른 칸
    /// </summary>
    bool IsHighlightedCell(ObstacleData o, PickMode mode, GridRect b, GridSide side, bool hasSide, int gx, int gy)
    {
        if (mode == PickMode.Cell) return o.cell != null && o.cell.Length >= 2 && o.cell[0] == gx && o.cell[1] == gy;
        if (!hasSide || mode == PickMode.Preview) return false;

        bool horizontal = GridSideUtil.IsHorizontal(side);
        if ((horizontal ? gy : gx) != o.line) return false;

        // 벽에서 몇 번째 칸인지 (1부터)
        int depth = side == GridSide.Left ? gx - b.minX + 1
            : side == GridSide.Right ? b.maxX - gx
            : side == GridSide.Bottom ? gy - b.minY + 1
            : b.maxY - gy;

        switch (o.type)
        {
            case "spike": return depth == 1;
            case "boomerang": return depth <= Mathf.CeilToInt(o.range > 0f ? o.range : defaults.boomerang.defaultRange);
            case "homing": return false;
            default: return true;
        }
    }

    static string PlacementText(ObstacleData o, PickMode mode, GridSide side, bool hasSide)
    {
        if (mode == PickMode.Preview) return "";
        if (mode == PickMode.Cell) return o.cell != null && o.cell.Length >= 2 ? $"칸 [{o.cell[0]}, {o.cell[1]}]" : "칸을 골라 주세요";
        if (!hasSide) return "바깥 칸을 골라 주세요";

        string sideName = side == GridSide.Left ? "왼쪽" : side == GridSide.Right ? "오른쪽" : side == GridSide.Top ? "위" : "아래";
        string lineName = GridSideUtil.IsHorizontal(side) ? $"가로줄 {o.line}" : $"세로줄 {o.line}";
        return mode == PickMode.Laser ? $"{lineName} · 발사기 {sideName}" : $"{sideName} 벽 · {lineName}";
    }

    static readonly Dictionary<Color, GUIStyle> centeredStyles = new Dictionary<Color, GUIStyle>();

    static GUIStyle CenteredMini(Color color)
    {
        if (!centeredStyles.TryGetValue(color, out var style))
        {
            style = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0) };
            style.normal.textColor = color;
            centeredStyles[color] = style;
        }
        return style;
    }
}
