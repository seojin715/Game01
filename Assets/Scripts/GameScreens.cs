using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 메뉴(곡 선택), 이름 입력, 랭킹, 일시정지, 클리어, 게임오버 화면을 맡는다.
///
/// - 게임을 켜면 메뉴(레벨 / 랭킹)가 먼저 나온다. 레벨을 누르면 곡 목록이 나오고, 곡을 고르면 이름(학번 이름)을 넣는 화면이 나오고,
///   "기록하고 시작"이나 "게스트로 시작"을 고르면 씬을 다시 불러와서 그 곡으로 카운트다운부터 시작한다.
///   (다시 하기와 메뉴로 가기도 씬을 다시 불러온다. 그래야 슬로우, 반전, 잔상 같은 상태가 남지 않는다)
/// - 이름을 넣고 시작하면 클리어나 게임오버 때 어디까지 갔는지와 맞은 횟수(사용한 목숨)를 기록한다. (PlayRecords)
///   게스트는 기록하지 않는다. 다시 하기는 같은 이름으로 이어 간다.
/// - 메뉴의 "랭킹"에서 곡마다 순위표를 본다.
/// - 메뉴의 "튜토리얼"은 Tutorial Level을 바로(이름 입력 없이) 시작한다. 맞아도 목숨이 줄지 않고 기록하지 않는다.
/// - 레벨의 안내 문구(type text)를 화면 아래에 보여 준다. (레벨 에디터 미리보기에서도)
/// - 레벨에 끝나는 시간(endTime)이 있으면 노래 끝이 아니라 그 시간에 클리어가 뜬다.
/// - 메뉴에 있는 동안은 노래, 장애물, 하트를 꺼 둔다.
/// - 일시정지(Esc): 게임과 노래가 함께 멈춘다. 계속하기를 고르면 3, 2, 1을 센 뒤 이어 간다.
/// - 게임오버: 목숨이 모두 없어지면 게임과 노래가 느려지다가 멈추고(SlowMotion), 게임오버 화면이 뜬다.
/// - 클리어: 노래가 끝날 때까지 살아남으면 클리어 화면이 뜬다.
/// - 화면은 코드로 만든다. 검은 바탕에 한 가지 색 글자, 고른 칸은 색이 뒤집힌 상자로 보인다.
/// - 레벨 에디터 미리보기에서는 아무 화면도 띄우지 않는다.
///
/// 키보드(위아래 + Enter/Space)와 마우스(가리키기 + 클릭)로 고른다. 이름 입력 화면에서는 글자를 쳐야 해서 방향키와 Enter만 쓴다.
/// 다른 스크립트보다 먼저 실행해서, 메뉴일 때 노래와 장애물이 시작되기 전에 꺼 둔다.
/// </summary>
[DefaultExecutionOrder(-200)]
public class GameScreens : MonoBehaviour
{
    [Header("곡 목록")]
    [Tooltip("메뉴에 보여 줄 레벨 JSON (Assets/Levels). 위에서부터 차례로 보인다. 곡 이름은 레벨의 title이다.\n비워 두면 메뉴 없이 Level Player의 Level File로 바로 시작한다.")]
    public List<TextAsset> levels = new List<TextAsset>();

    [Header("글자")]
    [Tooltip("화면 글자에 쓸 폰트 파일 (.ttf, .otf). 비워 두면 유니티 기본 폰트를 써서 한글이 어색하게 보일 수 있다.")]
    public Font font;

    [Tooltip("메뉴 맨 위에 크게 보이는 게임 이름")]
    public string gameTitle = "GRID";

    [Tooltip("글자와 상자의 색")]
    public Color color = Color.white;

    [Tooltip("글자 크기 (화면 높이 1080 기준)")]
    [Min(10)] public int titleSize = 160;
    [Min(10)] public int headingSize = 96;
    [Min(10)] public int itemSize = 44;
    [Min(10)] public int hintSize = 26;

    [Tooltip("결과 줄(진행도, 사용한 목숨)과 순위표 글자 크기")]
    [Min(10)] public int detailSize = 34;

    [Tooltip("일시정지를 풀 때 세는 숫자 크기")]
    [Min(10)] public int countSize = 220;

    [Tooltip("고르는 칸 상자의 너비")]
    [Min(50f)] public float itemWidth = 560f;

    [Tooltip("고르는 칸 사이 간격 (글자 크기의 몇 배)")]
    [Min(1f)] public float itemSpacing = 1.9f;

    [Tooltip("아래쪽 안내 글자의 진하기")]
    [Range(0f, 1f)] public float hintAlpha = 0.5f;

    [Header("이름 입력")]
    [Tooltip("이름 칸 아래에 옅게 보이는 안내")]
    public string namePlaceholder = "학번과 이름을 입력해 주세요";

    [Tooltip("이름으로 넣을 수 있는 최대 글자 수")]
    [Min(1)] public int maxNameLength = 20;

    [Tooltip("이름 칸의 너비")]
    [Min(100f)] public float nameBoxWidth = 760f;

    [Header("랭킹")]
    [Tooltip("순위표에 보여 줄 줄 수")]
    [Range(1, 15)] public int recordRows = 10;

    [Header("메뉴 영상")]
    [Tooltip("첫 메뉴 가운데에서 소리 없이 반복해서 틀 플레이 영상 (Assets/Video의 mp4). 비워 두면 영상 없이 예전 배치로 보인다.")]
    public VideoClip menuVideo;

    [Tooltip("영상이 보이는 칸의 높이 (화면 높이 1080 기준). 너비는 잘라 낸 모양에 맞춰 정해진다.")]
    [Min(50f)] public float videoHeight = 480f;

    [Tooltip("영상 가운데에서 잘라 쓸 너비 비율 (1이면 전체). 양옆 빈 공간과 왼쪽 위 체력 표시를 잘라 낸다.")]
    [Range(0.2f, 1f)] public float videoCropWidth = 0.73f;

    [Tooltip("영상 가운데에서 잘라 쓸 높이 비율 (1이면 전체). 맨 위 진행도 막대를 잘라 낸다.")]
    [Range(0.2f, 1f)] public float videoCropHeight = 0.87f;

    [Tooltip("영상 둘레 테두리 두께. 0이면 테두리가 없다.")]
    [Min(0f)] public float videoBorder = 2f;

    [Tooltip("영상이 끝나고 처음으로 돌아갈 때 어두워졌다 밝아지는 시간 (초). 이어지는 곳이 튀어 보이지 않게 한다.")]
    [Min(0f)] public float videoLoopFade = 0.4f;

    [Header("튜토리얼과 안내 문구")]
    [Tooltip("메뉴의 튜토리얼 칸에서 시작할 레벨 JSON. 비워 두면 메뉴에 튜토리얼 칸이 없다. 튜토리얼에서는 맞아도 목숨이 줄지 않고 기록하지 않는다.")]
    public TextAsset tutorialLevel;

    [Tooltip("안내 문구(레벨의 type text) 글자 크기")]
    [Min(10)] public int captionSize = 40;

    [Tooltip("안내 문구 높이 (화면 가운데가 0, 화면 높이 1080 기준. 음수면 아래)")]
    public float captionY = -455f;

    [Tooltip("안내 문구를 보여 주는 기본 시간 (초). 레벨에서 보여 주는 시간을 적지 않았을 때 쓴다.")]
    [Min(0.1f)] public float captionTime = 3f;

    [Tooltip("안내 문구가 나타나고 사라지는 시간 (초)")]
    [Min(0.01f)] public float captionFade = 0.3f;

    [Header("배경")]
    [Tooltip("일시정지·클리어·게임오버 때 게임 화면 위에 까는 검은 막의 진하기 (메뉴는 항상 완전한 검정)")]
    [Range(0f, 1f)] public float overlayAlpha = 0.75f;

    [Header("키")]
    [Tooltip("플레이 중 일시정지 키. 일시정지 화면에서 누르면 계속하기와 같고, 레벨 목록·이름 입력·랭킹에서는 뒤로 가기다.")]
    public Key pauseKey = Key.Escape;

    [Header("타이밍 (실제 초)")]
    [Tooltip("화면이 나타나고 사라지는 시간")]
    [Min(0.01f)] public float fadeTime = 0.25f;

    [Tooltip("일시정지를 풀 때 세는 숫자 개수 (3이면 3, 2, 1)")]
    [Min(0)] public int resumeCount = 3;

    [Tooltip("일시정지를 풀 때 숫자 하나를 보여 주는 시간")]
    [Min(0.05f)] public float resumeStepTime = 0.6f;

    [Tooltip("노래가 끝난 뒤 클리어 화면이 뜨기까지 기다리는 시간")]
    [Min(0f)] public float clearDelay = 1f;

    [Tooltip("게임오버로 멈춘 뒤 게임오버 화면이 뜨기까지 기다리는 시간 (느려지는 시간은 SlowMotion의 Stop Duration)")]
    [Min(0f)] public float gameOverDelay = 0.3f;

    [Header("참조 (비워 두면 씬에서 찾는다)")]
    public LevelPlayer levelPlayer;
    public SongClock clock;
    public Countdown countdown;
    public SlowMotion slowMotion;
    public PlayerHealth health;
    public PlayerMover mover;

    enum State { Off, Menu, LevelSelect, NameEntry, Records, Playing, Paused, Resuming, GameOverStopping, GameOver, ClearWaiting, Cleared, Leaving }

    // 씬을 다시 불러와도 남아 있어야 하는 값
    static int selectedLevel = -1;   // 고른 곡 번호 (-1이면 메뉴)
    static int menuCursor;           // 메뉴에서 마지막으로 가리킨 칸 (0 레벨, 1 랭킹)
    static int levelCursor;          // 레벨 목록에서 마지막으로 가리킨 곡
    static string playerName;        // 기록할 이름 (null이면 게스트)
    static bool tutorialMode;        // 튜토리얼을 하는 중인지

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        selectedLevel = -1;
        menuCursor = 0;
        levelCursor = 0;
        playerName = null;
        tutorialMode = false;
    }

    State state = State.Off;
    float timer;                 // 지금 상태가 된 뒤 흐른 시간 (실제 초)
    bool sawSongRunning;         // 노래 시계가 흐르는 것을 봤는지 (노래가 끝났는지 알려고)
    bool leaveToMenu;            // 나갈 때 메뉴로 갈지
    int pickedLevel;             // 이름 입력 화면으로 넘어온 곡
    int recordsLevel;            // 랭킹에서 보고 있는 곡

    // 이름 입력
    string typedName = "";
    bool confirmNextFrame;       // Enter를 눌렀으면 조합 중이던 글자가 확정된 다음 프레임에 정한다.
    bool nameFieldActive;        // 이름 칸(OnGUI 글자 입력칸)을 그리는 중인지
    GUIStyle nameStyle;          // 이름 칸 글자 모양

    Font usedFont;
    Panel menuPanel, levelPanel, namePanel, recordsPanel, pausePanel, clearPanel, gameOverPanel;
    Panel[] allPanels;
    Panel current;               // 지금 보이는(또는 나타나는) 화면
    Text countText;              // 일시정지를 풀 때 세는 숫자
    RectTransform nameBox;       // 이름 칸 테두리 (글자 입력칸을 이 자리에 그린다)
    Text nameHint;               // 이름 칸 아래 안내
    Text nameWarning;            // 이름이 비었을 때 안내
    readonly List<Text[]> recordCells = new List<Text[]>();   // 순위표 줄마다 [순위, 이름, 결과, 사용한 목숨]
    Text recordsEmpty;           // 기록이 없을 때 안내
    CanvasGroup curtain;         // 다른 화면으로 넘어갈 때 덮는 검은 막
    Vector2 lastMouse;
    VideoPlayer menuVideoPlayer;     // 메뉴 영상 재생기
    RenderTexture menuVideoTexture;  // 영상이 그려지는 그림
    RawImage menuVideoImage;         // 메뉴 가운데에 영상을 보여 주는 칸
    const float VideoY = 55f;        // 영상 가운데 높이 (화면 높이 1080 기준)
    Text captionText;                // 안내 문구
    Outline captionOutline;          // 안내 문구 테두리 (배경이 밝거나 장애물 위에 겹쳐도 읽히게)
    LevelData captionLevel;          // 안내 문구를 모은 레벨 (바뀌면 다시 모은다)
    readonly List<ObstacleData> captions = new List<ObstacleData>();   // 안내 문구 (시간 순)
    bool endingEarly;                // 끝나는 시간(endTime)에 끝나서 노래를 줄이는 중
    float endVolume;                 // 노래를 줄이기 시작할 때의 크기

    /// <summary>화면 하나: 바탕, 제목, 설명 줄, 고르는 칸들, 안내</summary>
    class Panel
    {
        public CanvasGroup group;
        public Text heading;
        public Text detail;
        public readonly List<Image> boxes = new List<Image>();
        public readonly List<Text> labels = new List<Text>();
        public int selected;
        public bool visible;
    }

    void Awake()
    {
        if (levelPlayer == null) levelPlayer = FindAnyObjectByType<LevelPlayer>();
        if (clock == null) clock = FindAnyObjectByType<SongClock>();
        if (countdown == null) countdown = FindAnyObjectByType<Countdown>();
        if (slowMotion == null) slowMotion = FindAnyObjectByType<SlowMotion>();
        if (health == null) health = FindAnyObjectByType<PlayerHealth>();
        if (mover == null) mover = FindAnyObjectByType<PlayerMover>();

        BuildUI();

        // 레벨 에디터 미리보기는 지금처럼 바로 시작한다. 화면은 띄우지 않고 안내 문구만 보여 준다.
        if (LevelPreview.Active)
        {
            state = State.Off;
            return;
        }

        // 튜토리얼: 이름 입력 없이 바로 시작하고, 맞아도 목숨이 줄지 않는다.
        if (tutorialMode && tutorialLevel != null)
        {
            if (levelPlayer != null) levelPlayer.levelFile = tutorialLevel;
            if (health != null) health.practice = true;
            playerName = null;
            EnterPlaying();
            return;
        }
        tutorialMode = false;

        // 곡 목록이 비어 있으면 메뉴 없이 Level Player의 레벨로 시작한다. (기록하지 않는다)
        if (levels.Count == 0)
        {
            Debug.LogWarning("GameScreens: Levels 목록이 비어 있어서 메뉴 없이 Level Player의 Level File로 시작합니다.", this);
            selectedLevel = -1;
            playerName = null;
            EnterPlaying();
            return;
        }

        if (selectedLevel >= 0 && selectedLevel < levels.Count && levels[selectedLevel] != null)
        {
            // 고른 곡으로 시작한다. (LevelPlayer가 Awake에서 읽기 전에 넣어 준다)
            if (levelPlayer != null) levelPlayer.levelFile = levels[selectedLevel];
            EnterPlaying();
        }
        else
        {
            selectedLevel = -1;
            EnterMenu(instant: true);
        }
    }

    void Start()
    {
        if (health != null) health.GameOver += OnGameOver;
    }

    void OnDestroy()
    {
        if (health != null) health.GameOver -= OnGameOver;
        StopTextInput();
        if (menuVideoTexture != null)
        {
            menuVideoTexture.Release();
            Destroy(menuVideoTexture);
        }
    }

    // ───────────── 상태 바꾸기 ─────────────

    void EnterMenu(bool instant = false)
    {
        state = State.Menu;
        playerName = null;

        // 메뉴에서는 노래, 장애물, 하트를 꺼 둔다. (모두 이 스크립트보다 늦게 Awake가 불린다)
        SetGameplayEnabled(false);

        menuPanel.selected = Mathf.Clamp(menuCursor, 0, menuPanel.labels.Count - 1);
        Show(menuPanel, instant);
    }

    void EnterLevelSelect()
    {
        state = State.LevelSelect;
        levelPanel.selected = Mathf.Clamp(levelCursor, 0, levelPanel.labels.Count - 1);
        Show(levelPanel);
    }

    void EnterNameEntry(int level)
    {
        state = State.NameEntry;
        pickedLevel = level;
        typedName = "";
        confirmNextFrame = false;
        nameWarning.enabled = false;
        nameHint.enabled = true;
        namePanel.detail.text = LevelTitle(levels[level]);
        namePanel.selected = 0;
        Show(namePanel);
        StartTextInput();
    }

    void EnterRecords(int level)
    {
        state = State.Records;
        recordsLevel = Mathf.Clamp(level, 0, levels.Count - 1);
        recordsPanel.selected = 0;
        FillRecords();
        Show(recordsPanel);
    }

    void EnterPlaying()
    {
        state = State.Playing;
        timer = 0f;
    }

    void Pause()
    {
        if (clock == null) return;
        clock.SetPaused(true);
        state = State.Paused;
        pausePanel.selected = 0;
        Show(pausePanel);
    }

    void StartResume()
    {
        Hide(pausePanel);
        state = State.Resuming;
        timer = 0f;
        if (resumeCount <= 0) FinishResume();
    }

    void FinishResume()
    {
        countText.enabled = false;
        if (clock != null) clock.SetPaused(false);
        state = State.Playing;
    }

    void OnGameOver()
    {
        if (state != State.Playing) return;
        state = State.GameOverStopping;
        timer = 0f;
        if (mover != null) mover.InputLocked = true;

        // 맞은 순간 노래가 어디까지 왔는지를 기록한다. (느려지기 전에)
        float progress = clock != null && clock.Length > 0f ? Mathf.Clamp01(clock.SongTime / clock.Length) : 0f;
        SaveRecord(false, progress);
        gameOverPanel.detail.text = $"진행도 {Mathf.FloorToInt(progress * 100f)}%\n{RecordNote()}";

        if (slowMotion != null) slowMotion.SlowToStop();
        else if (clock != null) clock.SetPaused(true);
    }

    void OnClear()
    {
        state = State.ClearWaiting;
        timer = 0f;
        if (mover != null) mover.InputLocked = true;

        if (tutorialMode)
        {
            clearPanel.heading.text = "튜토리얼 완료";
            clearPanel.detail.text = "이제 레벨에 도전해 보세요";
            return;
        }

        SaveRecord(true, 1f);
        clearPanel.detail.text = $"목숨 {Hits()}칸 사용\n{RecordNote()}";
    }

    /// <summary>검은 막을 덮은 뒤 씬을 다시 불러온다. toMenu면 메뉴로, 아니면 고른 곡(selectedLevel)으로 다시 시작한다.</summary>
    void Leave(bool toMenu)
    {
        leaveToMenu = toMenu;
        state = State.Leaving;
        timer = 0f;
        StopTextInput();
    }

    // ───────────── 기록 ─────────────

    /// <summary>이번 판에서 맞은 횟수 (사용한 목숨 칸 수)</summary>
    int Hits() => health != null ? Mathf.Max(0, health.maxLives - health.Lives) : 0;

    /// <summary>이름을 넣고 시작했으면 이번 판을 기록한다. 게스트면 기록하지 않는다.</summary>
    void SaveRecord(bool cleared, float progress)
    {
        if (string.IsNullOrEmpty(playerName) || selectedLevel < 0 || selectedLevel >= levels.Count || levels[selectedLevel] == null) return;

        var level = levels[selectedLevel];
        PlayRecords.Add(new PlayRecord
        {
            name = playerName,
            level = level.name,
            levelTitle = LevelTitle(level),
            cleared = cleared,
            progress = progress,
            hits = Hits(),
            maxLives = health != null ? health.maxLives : 0,
            date = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        });
    }

    string RecordNote() => string.IsNullOrEmpty(playerName) ? "게스트 · 기록하지 않음" : $"{playerName} · 기록 저장됨";

    /// <summary>랭킹 화면의 순위표를 지금 고른 곡의 기록으로 채운다.</summary>
    void FillRecords()
    {
        var level = levels[recordsLevel];
        string arrows = levels.Count > 1 ? "←  " + LevelTitle(level) + "  →" : LevelTitle(level);
        recordsPanel.detail.text = arrows;

        var ranking = level != null ? PlayRecords.Ranking(level.name) : new List<PlayRecord>();
        for (int i = 0; i < recordCells.Count; i++)
        {
            var cells = recordCells[i];
            bool has = i < ranking.Count;
            foreach (var cell in cells) cell.enabled = has;
            if (!has) continue;

            var record = ranking[i];
            cells[0].text = (i + 1).ToString();
            cells[1].text = record.name;
            cells[2].text = record.cleared ? "클리어" : $"{Mathf.FloorToInt(record.progress * 100f)}%";
            cells[3].text = record.cleared ? $"{record.hits}칸" : "-";
        }
        recordsEmpty.enabled = ranking.Count == 0;
    }

    // ───────────── 이름 입력 (한글 입력기 포함) ─────────────
    //
    // 한글은 입력기(IME)가 자모를 조합해서 글자를 만든다. 유니티의 운영체제 글자 입력칸(OnGUI의 GUI.TextField)은
    // 입력기를 그대로 지원하므로, 이름 칸 자리에 테두리 없는 입력칸을 겹쳐 그리고 쓴 글자를 읽어 온다.
    // 유니티는 평소 게임 중에는 입력기를 꺼 두므로(한/영을 눌러도 영어만 나옴), 이름을 쓰는 동안만 직접 켠다.

    void StartTextInput()
    {
        nameFieldActive = true;
        Input.imeCompositionMode = IMECompositionMode.On;
    }

    void StopTextInput()
    {
        if (!nameFieldActive) return;
        nameFieldActive = false;
        Input.imeCompositionMode = IMECompositionMode.Auto;   // 게임 중에는 다시 꺼 둔다.
    }

    void OnGUI()
    {
        if (!nameFieldActive || state != State.NameEntry || nameBox == null) return;

        // 창을 다시 눌렀을 때 등 입력기가 꺼지면 다시 켠다.
        if (Input.imeCompositionMode != IMECompositionMode.On) Input.imeCompositionMode = IMECompositionMode.On;

        // 이름 칸 테두리의 화면 위치 (OnGUI는 위쪽이 0이다)
        var corners = new Vector3[4];
        nameBox.GetWorldCorners(corners);
        var rect = new Rect(corners[0].x, Screen.height - corners[1].y, corners[2].x - corners[0].x, corners[1].y - corners[0].y);

        if (nameStyle == null)
        {
            nameStyle = new GUIStyle { font = usedFont, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
        }
        nameStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(itemSize * Screen.height / 1080f));   // 다른 글자처럼 화면 높이에 맞춘다.
        nameStyle.normal.textColor = color;
        nameStyle.focused.textColor = color;
        nameStyle.hover.textColor = color;
        GUI.skin.settings.cursorColor = color;
        GUI.skin.settings.selectionColor = new Color(color.r, color.g, color.b, 0.35f);

        // 화면이 나타나고 사라지는 정도에 맞춰 함께 옅어진다.
        GUI.color = new Color(1f, 1f, 1f, namePanel.group.alpha);

        GUI.SetNextControlName("PlayerName");
        string next = GUI.TextField(rect, typedName, maxNameLength, nameStyle);
        next = next.Replace("\n", "").Replace("\r", "").TrimStart();   // 맨 앞 띄어쓰기와 줄바꿈은 넣지 않는다.
        if (next != typedName)
        {
            typedName = next;
            nameWarning.enabled = false;
            nameHint.enabled = true;
        }

        // 항상 이 칸에 글자가 들어가게 한다.
        GUI.FocusControl("PlayerName");
        GUI.color = Color.white;
    }

    void UpdateNameEntry(bool backPressed)
    {
        var keyboard = Keyboard.current;

        int chosen = -1;
        if (confirmNextFrame)
        {
            confirmNextFrame = false;
            chosen = namePanel.selected;
        }
        else
        {
            chosen = Navigate(namePanel, letterKeys: false);

            // Enter는 조합 중이던 글자가 확정되어 들어온 다음 프레임에 처리한다.
            if (chosen >= 0 && keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                confirmNextFrame = true;
                chosen = -1;
            }
        }

        if (backPressed) chosen = 2;

        if (chosen == 0)
        {
            // 기록하고 시작: 이름이 있어야 한다.
            string name = typedName.Trim();
            if (name.Length == 0)
            {
                nameWarning.enabled = true;
                nameHint.enabled = false;
                return;
            }
            StartLevel(name);
        }
        else if (chosen == 1)
        {
            StartLevel(null);   // 게스트
        }
        else if (chosen == 2)
        {
            StopTextInput();
            EnterLevelSelect();   // 뒤로: 레벨 목록으로
        }
    }

    /// <summary>튜토리얼을 바로 시작한다. (이름 입력 없음, 기록 없음)</summary>
    void StartTutorial()
    {
        tutorialMode = true;
        playerName = null;
        selectedLevel = -1;
        Leave(false);
    }

    void StartLevel(string name)
    {
        tutorialMode = false;
        playerName = name;
        selectedLevel = pickedLevel;
        Leave(false);
    }

    // ───────────── 매 프레임 ─────────────

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        timer += dt;
        var keyboard = Keyboard.current;
        bool pausePressed = keyboard != null && pauseKey != Key.None && keyboard[pauseKey].wasPressedThisFrame;

        switch (state)
        {
            case State.Menu:
            {
                // 레벨 / (튜토리얼) / 랭킹
                int chosen = Navigate(menuPanel);
                menuCursor = menuPanel.selected;
                bool hasTutorial = tutorialLevel != null;
                if (chosen == 0) EnterLevelSelect();
                else if (hasTutorial && chosen == 1) StartTutorial();
                else if (chosen == (hasTutorial ? 2 : 1)) EnterRecords(levelCursor);
                break;
            }

            case State.LevelSelect:
            {
                // 곡들 다음 마지막 칸이 "뒤로"
                int chosen = Navigate(levelPanel);
                levelCursor = Mathf.Min(levelPanel.selected, levels.Count - 1);
                if (chosen >= 0 && chosen < levels.Count)
                {
                    if (levels[chosen] != null) EnterNameEntry(chosen);
                }
                else if (chosen == levels.Count || pausePressed)
                {
                    EnterMenu();
                }
                break;
            }

            case State.NameEntry:
                UpdateNameEntry(pausePressed);
                break;

            case State.Records:
            {
                // 곡이 여럿이면 좌우로 바꿔 본다.
                if (keyboard != null && levels.Count > 1)
                {
                    int move = 0;
                    if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) move = -1;
                    if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) move = 1;
                    if (move != 0)
                    {
                        recordsLevel = (recordsLevel + move + levels.Count) % levels.Count;
                        FillRecords();
                    }
                }
                int chosen = Navigate(recordsPanel);
                if (chosen >= 0 || pausePressed) EnterMenu();
                break;
            }

            case State.Playing:
                // 레벨에 끝나는 시간이 있으면 그 시간에 클리어한다. (노래는 서서히 줄인다)
                if (clock != null && levelPlayer != null && levelPlayer.Level != null && levelPlayer.Level.endTime > 0f
                    && !clock.IsPaused && clock.SongTime >= levelPlayer.Level.endTime && (health == null || !health.IsDead))
                {
                    endingEarly = true;
                    endVolume = clock.volume;
                    OnClear();
                    break;
                }

                // 노래 시계가 한 번 흐른 뒤 멈췄으면(일시정지가 아닌데) 노래가 끝난 것이다.
                if (clock != null)
                {
                    if (clock.IsRunning) sawSongRunning = true;
                    else if (sawSongRunning && !clock.IsPaused && (health == null || !health.IsDead))
                    {
                        OnClear();
                        break;
                    }
                }

                // 3, 2, 1 카운트다운 중이거나, 노래가 아직 안 흐르거나, 이미 멈춰 있으면(포스터 촬영) 일시정지하지 않는다.
                if (pausePressed && !Countdown.IsActive && clock != null && clock.IsRunning && !clock.IsPaused) Pause();
                break;

            case State.Paused:
            {
                if (pausePressed)
                {
                    StartResume();
                    break;
                }
                int chosen = Navigate(pausePanel);
                if (chosen == 0) StartResume();
                else if (chosen == 1) Leave(false);
                else if (chosen == 2) Leave(true);
                break;
            }

            case State.Resuming:
                if (pausePressed)
                {
                    // 세는 도중 다시 누르면 일시정지 화면으로 돌아간다.
                    countText.enabled = false;
                    state = State.Paused;
                    Show(pausePanel);
                    break;
                }
                UpdateResumeCount();
                break;

            case State.GameOverStopping:
                // SlowMotion이 다 멈출 때까지 기다린 뒤 조금 더 있다가 화면을 띄운다.
                if (slowMotion != null && !slowMotion.IsStopped) timer = 0f;
                if (timer >= gameOverDelay)
                {
                    state = State.GameOver;
                    gameOverPanel.selected = 0;
                    Show(gameOverPanel);
                }
                break;

            case State.GameOver:
            {
                int chosen = Navigate(gameOverPanel);
                if (chosen == 0) Leave(false);
                else if (chosen == 1) Leave(true);
                break;
            }

            case State.ClearWaiting:
                // 끝나는 시간에 끝났으면 클리어 화면이 뜰 때까지 노래를 서서히 줄이고, 뜨면 멈춘다.
                if (endingEarly && clock != null)
                {
                    clock.volume = Mathf.Lerp(endVolume, 0f, clearDelay > 0f ? timer / clearDelay : 1f);
                    if (timer >= clearDelay) clock.SetPaused(true);
                }
                if (timer >= clearDelay)
                {
                    state = State.Cleared;
                    clearPanel.selected = 0;
                    Show(clearPanel);
                }
                break;

            case State.Cleared:
            {
                int chosen = Navigate(clearPanel);
                if (chosen == 0) Leave(false);
                else if (chosen == 1) Leave(true);
                break;
            }

            case State.Leaving:
                // 검은 막이 다 덮이면 씬을 다시 불러온다.
                curtain.alpha = Mathf.Clamp01(timer / fadeTime);
                if (curtain.alpha >= 1f)
                {
                    if (leaveToMenu)
                    {
                        selectedLevel = -1;
                        playerName = null;
                        tutorialMode = false;
                    }
                    ReloadScene();
                }
                break;
        }

        FadePanels(dt);
        UpdateMenuVideo();
        UpdateCaption();
    }

    /// <summary>
    /// 레벨의 안내 문구(type text) 중 지금 노래 시간에 보여 줄 것을 화면 아래에 띄운다.
    /// 시간이 겹치면 나중에 나온 문구를 보여 주고, 나타날 때와 사라질 때 서서히 바뀐다.
    /// </summary>
    void UpdateCaption()
    {
        if (captionText == null) return;
        captionText.enabled = false;
        if (levelPlayer == null || clock == null || !clock.IsLoaded || Countdown.IsActive) return;

        // 레벨이 바뀌면(미리보기에서 고친 경우 포함) 안내 문구를 다시 모은다.
        var level = levelPlayer.Level;
        if (level != captionLevel)
        {
            captionLevel = level;
            captions.Clear();
            if (level != null)
            {
                foreach (var o in level.obstacles)
                {
                    if (o != null && o.type != null && o.type.Trim().ToLowerInvariant() == "text" && !string.IsNullOrEmpty(o.text)) captions.Add(o);
                }
                captions.Sort((a, b) => a.time.CompareTo(b.time));
            }
        }
        if (captions.Count == 0) return;

        float t = clock.SongTime;
        ObstacleData shown = null;
        float alpha = 0f;
        foreach (var c in captions)
        {
            if (c.time > t) break;
            float hold = c.holdTime > 0f ? c.holdTime : captionTime;
            if (t >= c.time + hold) continue;
            shown = c;
            alpha = Mathf.Clamp01(Mathf.Min(t - c.time, c.time + hold - t) / captionFade);
        }
        if (shown == null) return;

        // 무적 중에는 화면이 반전돼 흰 바탕이므로 글자를 검게, 테두리를 희게 한다.
        bool inverted = ScreenInvert.IsInverted;
        Color textColor = inverted ? Color.black : color;
        textColor.a = alpha;
        Color outlineColor = inverted ? Color.white : Color.black;
        outlineColor.a = alpha * 0.8f;

        captionText.enabled = true;
        captionText.text = shown.text;
        captionText.color = textColor;
        captionOutline.effectColor = outlineColor;
    }

    /// <summary>일시정지를 풀기 전 3, 2, 1. 숫자마다 나타났다가 옅어진다.</summary>
    void UpdateResumeCount()
    {
        int step = Mathf.FloorToInt(timer / resumeStepTime);
        if (step >= resumeCount)
        {
            FinishResume();
            return;
        }

        float local = timer / resumeStepTime - step;
        countText.enabled = true;
        countText.text = (resumeCount - step).ToString();

        // 무적 중에는 화면이 반전돼 흰 바탕이므로 숫자를 검게 그린다.
        Color c = ScreenInvert.IsInverted ? Color.black : color;
        c.a = 1f - Mathf.SmoothStep(0f, 1f, local) * 0.7f;
        countText.color = c;
    }

    /// <summary>
    /// 위아래 키와 마우스로 칸을 고른다. Enter/Space나 클릭으로 정하면 그 칸 번호를, 아니면 -1을 돌려준다.
    /// letterKeys가 false면 W/S와 Space를 쓰지 않는다. (이름 입력 중에는 글자이기 때문)
    /// 화면이 다 나타나기 전에는 정하지 않는다. (다른 화면에서 누른 키가 이어지지 않게)
    /// </summary>
    int Navigate(Panel panel, bool letterKeys = true)
    {
        int count = panel.labels.Count;
        if (count == 0) return -1;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.upArrowKey.wasPressedThisFrame || (letterKeys && keyboard.wKey.wasPressedThisFrame)) panel.selected = (panel.selected + count - 1) % count;
            if (keyboard.downArrowKey.wasPressedThisFrame || (letterKeys && keyboard.sKey.wasPressedThisFrame)) panel.selected = (panel.selected + 1) % count;
        }

        // 마우스를 움직이면 가리킨 칸을 고르고, 누르면 정한다.
        var mouse = Mouse.current;
        int hovered = -1;
        if (mouse != null)
        {
            Vector2 position = mouse.position.ReadValue();
            for (int i = 0; i < count; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(panel.boxes[i].rectTransform, position, null)) hovered = i;
            }
            if (hovered >= 0 && (position - lastMouse).sqrMagnitude > 0.01f) panel.selected = hovered;
            lastMouse = position;
        }

        PaintItems(panel);

        if (panel.group.alpha < 0.99f) return -1;
        bool confirm = keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                                            || (letterKeys && keyboard.spaceKey.wasPressedThisFrame));
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && hovered >= 0)
        {
            panel.selected = hovered;
            confirm = true;
        }
        return confirm ? panel.selected : -1;
    }

    // ───────────── 화면 보이기 ─────────────

    void Show(Panel panel, bool instant = false)
    {
        if (current != null && current != panel) current.visible = false;
        current = panel;
        panel.visible = true;
        panel.group.gameObject.SetActive(true);
        if (instant) panel.group.alpha = 1f;
        PaintItems(panel);
    }

    void Hide(Panel panel)
    {
        panel.visible = false;
    }

    /// <summary>화면마다 보이는 정도를 목표 쪽으로 서서히 옮긴다. 다 사라진 화면은 꺼 둔다.</summary>
    void FadePanels(float dt)
    {
        float step = dt / fadeTime;
        foreach (var panel in allPanels)
        {
            bool show = panel.visible;
            panel.group.alpha = Mathf.MoveTowards(panel.group.alpha, show ? 1f : 0f, step);
            if (!show && panel.group.alpha <= 0f) panel.group.gameObject.SetActive(false);
        }
    }

    void PaintItems(Panel panel)
    {
        for (int i = 0; i < panel.labels.Count; i++)
        {
            bool on = i == panel.selected;
            panel.boxes[i].color = on ? color : Color.clear;
            panel.labels[i].color = on ? Color.black : color;
        }
    }

    // ───────────── 씬 다시 불러오기 ─────────────

    void ReloadScene()
    {
        // 남아 있을 수 있는 전역 상태를 되돌린다. (각 스크립트도 꺼질 때 되돌리지만 한 번 더 확실히)
        Time.timeScale = 1f;
        ScreenInvert.IsInverted = false;
        MotionAfterimage.Strength = 0f;
        Darkness.Begin(0f);
        Darkness.Apply();

        var scene = SceneManager.GetActiveScene();
        if (scene.buildIndex < 0)
        {
            Debug.LogError("GameScreens: 이 씬이 Build Profiles의 씬 목록에 없어서 다시 불러올 수 없습니다. File > Build Profiles에서 씬을 추가해 주세요.", this);
            return;
        }
        SceneManager.LoadScene(scene.buildIndex);
    }

    /// <summary>메뉴에 있는 동안 노래, 장애물, 하트를 끄거나 켠다.</summary>
    void SetGameplayEnabled(bool on)
    {
        if (levelPlayer != null) levelPlayer.enabled = on;
        if (clock != null) clock.enabled = on;
        if (countdown != null) countdown.enabled = on;
        if (slowMotion != null) slowMotion.enabled = on;
        if (health != null) health.enabled = on;
        if (mover != null) mover.enabled = on;
    }

    // ───────────── 화면 만들기 ─────────────

    void BuildUI()
    {
        usedFont = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 화면 맨 위에 그려지는 UI. 게임 화면 효과(반전, 잔상, 빛 번짐)는 받지 않는다.
        var canvasObject = new GameObject("Screens UI", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;   // 화면 높이에 맞춘다.
        var root = canvasObject.transform;

        // 안내 문구 (게임 화면 위, 다른 화면들보다 아래)
        captionText = CreateText(root, "Caption", "", captionSize, new Vector2(0f, captionY), 1800f);
        captionText.supportRichText = false;
        captionOutline = captionText.gameObject.AddComponent<Outline>();
        captionOutline.effectDistance = new Vector2(2f, -2f);
        captionText.enabled = false;

        // 메뉴: 완전한 검은 바탕 + 게임 이름 + 레벨 / 랭킹. 영상이 있으면 게임 이름은 위로, 고르는 칸은 아래로 비켜 가운데에 영상을 둔다.
        bool hasVideo = menuVideo != null;
        var menuItems = new List<string> { "레벨" };
        if (tutorialLevel != null) menuItems.Add("튜토리얼");
        menuItems.Add("랭킹");
        float menuItemsY = hasVideo ? (menuItems.Count >= 3 ? -335f : -310f) : -40f;
        menuPanel = CreatePanel(root, "Menu", 1f, gameTitle, titleSize, hasVideo ? 400f : 260f,
            menuItems, menuItemsY, "↑ ↓  고르기     Enter  선택");
        if (hasVideo) BuildMenuVideo(menuPanel.group.transform);

        // 레벨 목록: 곡들 + 뒤로
        var names = new List<string>();
        foreach (var level in levels) names.Add(LevelTitle(level));
        names.Add("뒤로");
        levelPanel = CreatePanel(root, "LevelSelect", 1f, "레벨", headingSize, 330f, names, -40f, "↑ ↓  고르기     Enter  선택     Esc  뒤로");

        BuildNamePanel(root);
        BuildRecordsPanel(root);

        pausePanel = CreatePanel(root, "Pause", overlayAlpha, "일시정지", headingSize, 200f,
            new List<string> { "계속하기", "다시 시작", "메뉴로" }, -40f, "Esc  계속하기");
        clearPanel = CreatePanel(root, "Clear", overlayAlpha, "클리어", headingSize, 260f,
            new List<string> { "다시 하기", "메뉴로" }, -120f, "↑ ↓  고르기     Enter  선택");
        gameOverPanel = CreatePanel(root, "GameOver", overlayAlpha, "게임오버", headingSize, 260f,
            new List<string> { "다시 하기", "메뉴로" }, -120f, "↑ ↓  고르기     Enter  선택");
        clearPanel.detail = CreateText(clearPanel.group.transform, "Detail", "", detailSize, new Vector2(0f, 110f), 1600f);
        gameOverPanel.detail = CreateText(gameOverPanel.group.transform, "Detail", "", detailSize, new Vector2(0f, 110f), 1600f);

        allPanels = new[] { menuPanel, levelPanel, namePanel, recordsPanel, pausePanel, clearPanel, gameOverPanel };

        // 일시정지를 풀 때 세는 숫자 (바탕 없이 게임 화면 위에)
        countText = CreateText(root, "Count", "", countSize, Vector2.zero, 600f);
        countText.enabled = false;

        // 다른 화면으로 넘어갈 때 덮는 검은 막 (맨 위)
        var curtainObject = CreateFullScreen(root, "Curtain", Color.black);
        curtain = curtainObject.AddComponent<CanvasGroup>();
        curtain.alpha = 0f;
    }

    /// <summary>메뉴 가운데의 영상 칸. 영상의 가운데만 잘라(위 진행도 막대와 양옆 빈 공간 빼고) 보여 준다.</summary>
    void BuildMenuVideo(Transform parent)
    {
        int width = (int)menuVideo.width;
        int height = (int)menuVideo.height;
        if (width <= 0 || height <= 0)
        {
            width = 1920;
            height = 1080;
        }

        // 영상이 그려질 그림. 첫 장면이 나오기 전에는 검게 둔다.
        menuVideoTexture = new RenderTexture(width, height, 0);
        menuVideoTexture.Create();
        var previous = RenderTexture.active;
        RenderTexture.active = menuVideoTexture;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = previous;

        menuVideoPlayer = gameObject.AddComponent<VideoPlayer>();
        menuVideoPlayer.playOnAwake = false;
        menuVideoPlayer.clip = menuVideo;
        menuVideoPlayer.isLooping = true;
        menuVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
        menuVideoPlayer.targetTexture = menuVideoTexture;
        menuVideoPlayer.audioOutputMode = VideoAudioOutputMode.None;   // 소리 없이
        menuVideoPlayer.skipOnDrop = true;

        menuVideoImage = new GameObject("MenuVideo", typeof(RectTransform)).AddComponent<RawImage>();
        menuVideoImage.transform.SetParent(parent, false);
        menuVideoImage.texture = menuVideoTexture;
        menuVideoImage.raycastTarget = false;
        // 가운데를 잘라 쓴다. 칸의 너비는 잘라 낸 부분의 가로세로 비율에 맞춘다. (찌그러지지 않게)
        float w = videoCropWidth;
        float h = videoCropHeight;
        menuVideoImage.uvRect = new Rect((1f - w) * 0.5f, (1f - h) * 0.5f, w, h);
        float aspect = (w * width) / (h * height);

        var rect = menuVideoImage.rectTransform;
        rect.sizeDelta = new Vector2(videoHeight * aspect, videoHeight);
        rect.anchoredPosition = new Vector2(0f, VideoY);

        if (videoBorder > 0f)
        {
            CreateBar(rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(videoBorder * 2f, videoBorder));   // 위
            CreateBar(rect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(videoBorder * 2f, videoBorder));   // 아래
            CreateBar(rect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(videoBorder, videoBorder * 2f));   // 왼쪽
            CreateBar(rect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(videoBorder, videoBorder * 2f));   // 오른쪽
        }
    }

    /// <summary>메뉴가 보이는 동안만 영상을 틀고, 끝과 처음 사이에는 잠깐 어두워졌다 밝아진다.</summary>
    void UpdateMenuVideo()
    {
        if (menuVideoPlayer == null) return;

        bool want = menuPanel.group.gameObject.activeSelf;
        if (want && !menuVideoPlayer.isPlaying) menuVideoPlayer.Play();
        else if (!want && menuVideoPlayer.isPlaying) menuVideoPlayer.Pause();

        float brightness = 1f;
        double length = menuVideo.length;
        if (videoLoopFade > 0f && length > videoLoopFade * 2f && menuVideoPlayer.isPrepared)
        {
            double t = menuVideoPlayer.time;
            brightness = Mathf.Clamp01((float)System.Math.Min(t, length - t) / videoLoopFade);
        }
        menuVideoImage.color = new Color(brightness, brightness, brightness, 1f);
    }

    /// <summary>이름 입력: 곡 이름, 이름 칸(테두리), 기록하고 시작 / 게스트로 시작 / 뒤로</summary>
    void BuildNamePanel(Transform root)
    {
        namePanel = CreatePanel(root, "NameEntry", 1f, "이름 입력", headingSize, 330f,
            new List<string> { "기록하고 시작", "게스트로 시작", "뒤로" }, -120f, "글자 입력     ↑ ↓  고르기     Enter  선택     Esc  뒤로");
        var parent = namePanel.group.transform;

        namePanel.detail = CreateText(parent, "Song", "", detailSize, new Vector2(0f, 230f), 1600f);
        var c = color;
        c.a = 0.7f;
        namePanel.detail.color = c;

        // 이름 칸: 속 빈 사각형 테두리 + 글자
        float height = itemSize * 1.8f;
        var box = new GameObject("NameBox", typeof(RectTransform)).GetComponent<RectTransform>();
        nameBox = box;
        box.SetParent(parent, false);
        box.sizeDelta = new Vector2(nameBoxWidth, height);
        box.anchoredPosition = new Vector2(0f, 110f);
        float border = 3f;
        CreateBar(box, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, border));   // 위
        CreateBar(box, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, border));   // 아래
        CreateBar(box, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(border, 0f));   // 왼쪽
        CreateBar(box, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(border, 0f));   // 오른쪽

        // 글자는 OnGUI의 글자 입력칸이 이 테두리 안에 그린다. 아래에 옅은 안내를 둔다.
        nameHint = CreateText(parent, "Hint", namePlaceholder, hintSize, new Vector2(0f, 40f), 1600f);
        var hintColor = color;
        hintColor.a = hintAlpha;
        nameHint.color = hintColor;

        nameWarning = CreateText(parent, "Warning", "기록하려면 이름을 입력해 주세요", hintSize, new Vector2(0f, 40f), 1600f);
        nameWarning.enabled = false;
    }

    /// <summary>랭킹: 곡 이름(좌우로 바꾸기), 순위표, 뒤로</summary>
    void BuildRecordsPanel(Transform root)
    {
        recordsPanel = CreatePanel(root, "Records", 1f, "랭킹", headingSize, 400f,
            new List<string> { "뒤로" }, -380f, levels.Count > 1 ? "← →  곡 바꾸기     Enter · Esc  뒤로" : "Enter · Esc  뒤로");
        var parent = recordsPanel.group.transform;
        recordsPanel.detail = CreateText(parent, "Song", "", detailSize, new Vector2(0f, 310f), 1600f);

        // 열 위치: 순위, 이름, 결과, 사용한 목숨
        float[] columnX = { -560f, -160f, 300f, 560f };
        float[] columnWidth = { 120f, 640f, 260f, 260f };
        float rowGap = detailSize * 1.5f;
        float headerY = 230f;

        string[] headers = { "순위", "이름", "결과", "사용한 목숨" };
        for (int k = 0; k < headers.Length; k++)
        {
            var header = CreateText(parent, "Header", headers[k], hintSize, new Vector2(columnX[k], headerY), columnWidth[k]);
            var c = color;
            c.a = hintAlpha;
            header.color = c;
        }

        recordCells.Clear();
        for (int i = 0; i < recordRows; i++)
        {
            var cells = new Text[4];
            float y = headerY - rowGap * (i + 1);
            for (int k = 0; k < 4; k++)
            {
                cells[k] = CreateText(parent, $"Row{i}_{k}", "", detailSize, new Vector2(columnX[k], y), columnWidth[k]);
                cells[k].supportRichText = false;
            }
            recordCells.Add(cells);
        }

        recordsEmpty = CreateText(parent, "Empty", "아직 기록이 없습니다", detailSize, new Vector2(0f, 60f), 1600f);
    }

    Panel CreatePanel(Transform root, string name, float backgroundAlpha, string heading, int headingFontSize, float headingY,
                      List<string> items, float itemsCenterY, string hint)
    {
        var panel = new Panel();
        var background = CreateFullScreen(root, name, new Color(0f, 0f, 0f, backgroundAlpha));
        panel.group = background.AddComponent<CanvasGroup>();
        panel.group.alpha = 0f;
        var parent = background.transform;

        panel.heading = CreateText(parent, "Heading", heading, headingFontSize, new Vector2(0f, headingY), 1600f);

        // 고르는 칸: itemsCenterY를 가운데로 위에서부터 차례로
        float gap = itemSize * itemSpacing;
        float top = itemsCenterY + (items.Count - 1) * gap * 0.5f;
        for (int i = 0; i < items.Count; i++)
        {
            var position = new Vector2(0f, top - i * gap);
            var box = new GameObject("Item" + i, typeof(RectTransform)).AddComponent<Image>();
            box.transform.SetParent(parent, false);
            box.rectTransform.sizeDelta = new Vector2(itemWidth, itemSize * 1.6f);
            box.rectTransform.anchoredPosition = position;
            panel.boxes.Add(box);
            panel.labels.Add(CreateText(box.transform, "Label", items[i], itemSize, Vector2.zero, itemWidth));
        }

        var hintText = CreateText(parent, "Hint", hint, hintSize, new Vector2(0f, -470f), 1600f);
        var c = color;
        c.a = hintAlpha;
        hintText.color = c;

        background.SetActive(false);
        return panel;
    }

    /// <summary>parent의 한 변에 붙는 얇은 막대 (테두리 한 변)</summary>
    void CreateBar(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
    {
        var bar = new GameObject("Border", typeof(RectTransform)).AddComponent<Image>();
        bar.transform.SetParent(parent, false);
        bar.color = color;
        bar.raycastTarget = false;
        var rect = bar.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    GameObject CreateFullScreen(Transform parent, string name, Color fill)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = fill;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image.gameObject;
    }

    Text CreateText(Transform parent, string name, string content, int size, Vector2 position, float width)
    {
        var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = usedFont;
        text.fontSize = size;
        text.text = content;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var rect = text.rectTransform;
        rect.sizeDelta = new Vector2(width, size * 1.4f);
        rect.anchoredPosition = position;
        return text;
    }

    /// <summary>메뉴에 보일 곡 이름: 레벨의 title, 없으면 파일 이름</summary>
    static string LevelTitle(TextAsset level)
    {
        if (level == null) return "(비어 있음)";
        var data = LevelData.FromJson(level.text, out _);
        return data != null && !string.IsNullOrWhiteSpace(data.title) ? data.title : level.name;
    }
}
