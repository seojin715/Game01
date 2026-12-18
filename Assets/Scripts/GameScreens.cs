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

    [Header("게임 이름 로고")]
    [Tooltip("켜면 게임 이름을 글자 대신 채운 블럭(칸)으로 그린다. 마우스가 가까운 블럭일수록 제자리에서 작아진다. 블럭 모양이 없는 글자가 있으면 보통 글자로 보인다.")]
    public bool gridLogo = true;

    [Tooltip("켜면 이름을 반으로 나눠(GRID면 GR과 ID) 메뉴 영상 왼쪽과 오른쪽에 크게 둔다. 끄거나 메뉴 영상이 없으면 메뉴 맨 위에 한 줄로 둔다.")]
    public bool logoBesideVideo = true;

    [Tooltip("영상 양옆에 둘 때 로고 칸 한 변의 크기 (화면 높이 1080 기준). 블럭 사이 틈도 같은 비율로 커진다.")]
    [Min(4f)] public float logoBesideCellSize = 48f;

    [Tooltip("영상 양옆에 둘 때 영상 테두리에서 로고까지 거리 (화면 높이 1080 기준)")]
    [Min(0f)] public float logoVideoGap = 80f;

    [Tooltip("맨 위에 둘 때 로고 칸 한 변의 크기 (화면 높이 1080 기준). 글자 하나는 가로 3칸, 세로 5칸이다.")]
    [Min(4f)] public float logoCellSize = 30f;

    [Tooltip("블럭 뒤로 번지는 빛의 진하기. 0이면 빛이 없다. (메뉴 글자는 게임 화면의 빛 번짐(Bloom)을 받지 않아서 따로 그린다)")]
    [Range(0f, 1f)] public float logoGlowAlpha = 0.35f;

    [Tooltip("빛이 블럭 밖으로 번지는 거리 (블럭 크기 대비). 0.6이면 블럭 크기의 60%만큼 바깥까지 옅어지며 번진다.")]
    [Range(0.05f, 2f)] public float logoGlowSpread = 0.6f;

    [Tooltip("블럭 사이 틈 (화면 높이 1080 기준). 0이면 블럭이 붙어서 한 덩어리로 보인다.")]
    [Min(0f)] public float logoBlockGap = 4f;

    [Tooltip("마우스가 이 거리 안에 들어온 블럭부터 작아진다 (블럭 가운데에서, 화면 높이 1080 기준).")]
    [Min(1f)] public float logoHoverRadius = 140f;

    [Tooltip("마우스가 블럭 가운데에 있을 때의 크기 (원래 크기 대비). 멀어질수록 1로 돌아간다.")]
    [Range(0.1f, 1f)] public float logoHoverMinScale = 0.55f;

    [Tooltip("블럭 크기가 목표 크기로 따라가는 빠르기. 클수록 바로 바뀌고, 작을수록 부드럽게 따라간다.")]
    [Min(0.1f)] public float logoHoverSpeed = 14f;

    [Tooltip("글자 사이 빈 칸 수")]
    [Range(0, 3)] public int logoLetterGap = 1;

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

    [Header("고른 칸 테두리")]
    [Tooltip("고른 칸 테두리 선의 두께 (화면 높이 1080 기준)")]
    [Min(1f)] public float frameThickness = 3f;

    [Tooltip("테두리 크기는 고르는 칸 상자(Item Width x 글자 크기의 1.6배)와 같다.\n고르면 위아래 선이 펼쳐지고 옆선이 이어져 네모가 다 그려지기까지 걸리는 시간 (초). 고르지 않게 되면 거꾸로 지워진다.")]
    [Min(0.01f)] public float frameDrawTime = 0.3f;

    [Tooltip("다 그리는 시간 중 위아래 선이 펼쳐지는 몫. 나머지 동안 옆선이 위아래에서 가운데로 이어진다.")]
    [Range(0.1f, 0.9f)] public float frameLineShare = 0.6f;

    [Tooltip("테두리 둘레로 번지는 빛의 진하기. 0이면 빛이 없다.")]
    [Range(0f, 1f)] public float frameGlowStrength = 0.15f;

    [Tooltip("빛이 선 밖으로 번지는 거리 (화면 높이 1080 기준)")]
    [Min(0.5f)] public float frameGlowSize = 8f;

    [Tooltip("고르지 않은 칸에도 늘 보이는 회색 네모 테두리의 진하기 (글자 색 대비). 0이면 보이지 않는다. 고르면 그 위로 밝은 테두리가 그려진다.")]
    [Range(0f, 1f)] public float idleFrameAlpha = 0.15f;

    [Tooltip("고른 칸(글자와 테두리)의 크기 (원래 크기 대비). 테두리가 그려지는 만큼 같이 커진다.")]
    [Range(1f, 1.5f)] public float selectedScale = 1.08f;

    [Header("버튼 누름")]
    [Tooltip("버튼을 누를 때 나는 소리 (Assets/Audio/SFX)")]
    public AudioClip buttonSound;
    [Tooltip("버튼 소리 크기")]
    [Range(0f, 1f)] public float buttonVolume = 0.5f;
    [Tooltip("누른 버튼이 쑥 들어갔다 튀어나오는 시간 (초)")]
    [Min(0.01f)] public float pressTime = 0.22f;
    [Tooltip("누른 순간 버튼이 가장 작아질 때의 크기 (1이면 안 작아짐)")]
    [Range(0.5f, 1f)] public float pressScale = 0.86f;
    [Tooltip("누른 순간 테두리 빛이 몇 배 더 밝아지는지")]
    [Min(0f)] public float pressGlowBoost = 4f;
    [Tooltip("누른 뒤 실제로 화면이 넘어가기까지 기다리는 시간 (초). 들어가는 모습이 보이게 한다.")]
    [Min(0f)] public float pressDelay = 0.1f;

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
    [Tooltip("순위표에 한 번에 보여 줄 줄 수. 기록이 더 많으면 ↑ ↓로 끝 줄을 넘어가거나 마우스 휠로 넘겨서 아래 순위를 본다.")]
    [Range(1, 15)] public int recordRows = 10;

    [Tooltip("마우스 휠 한 칸에 넘어가는 순위표 줄 수")]
    [Min(1)] public int recordScrollRows = 3;

    [Tooltip("순위표 오른쪽 스크롤 막대의 두께 (기록이 한 화면보다 많을 때만 보인다)")]
    [Min(1f)] public float recordScrollBarWidth = 4f;

    [Tooltip("줄 오른쪽 화살표를 눌러 자세히 보기(이동 횟수, 무적 포함 맞은 횟수)가 펼쳐지거나 접히는 시간 (초)")]
    [Min(0.01f)] public float recordExpandTime = 0.18f;

    [Tooltip("고른 줄 뒤에 깔리는 옅은 띠의 진하기")]
    [Range(0f, 1f)] public float recordBandAlpha = 0.025f;

    [Header("메뉴 영상")]
    [Tooltip("첫 메뉴 가운데에서 소리 없이 반복해서 틀 플레이 영상 (Assets/Video의 mp4). 비워 두면 영상 없이 예전 배치로 보인다.")]
    public VideoClip menuVideo;

    [Tooltip("영상이 보이는 칸의 높이 (화면 높이 1080 기준). 너비는 잘라 낸 모양에 맞춰 정해진다.")]
    [Min(50f)] public float videoHeight = 480f;

    [Tooltip("영상 가운데 높이 (화면 가운데가 0, 화면 높이 1080 기준). 올리면 아래 고르는 칸과의 사이가 넓어진다. 영상 양옆 로고도 이 높이에 맞춘다.")]
    public float menuVideoY = 100f;

    [Tooltip("메뉴 영상이 있을 때 첫 메뉴 고르는 칸(레벨, 튜토리얼, 랭킹) 묶음의 가운데 높이 (화면 높이 1080 기준). 올리면 아래 안내 글자와 멀어지고 영상과 가까워진다.")]
    public float menuButtonsY = -290f;

    [Tooltip("영상 가운데에서 잘라 쓸 너비 비율 (1이면 전체). 양옆 빈 공간과 왼쪽 위 체력 표시를 잘라 낸다.")]
    [Range(0.2f, 1f)] public float videoCropWidth = 0.73f;

    [Tooltip("영상 가운데에서 잘라 쓸 높이 비율 (1이면 전체). 맨 위 진행도 막대를 잘라 낸다.")]
    [Range(0.2f, 1f)] public float videoCropHeight = 0.87f;

    [Tooltip("영상 둘레 테두리 두께. 0이면 테두리가 없다.")]
    [Min(0f)] public float videoBorder = 2f;

    [Tooltip("영상 테두리의 진하기 (글자 색 대비). 버튼 테두리와 구분되게 옅게 둔다. 0이면 테두리가 없다.")]
    [Range(0f, 1f)] public float videoBorderAlpha = 0.25f;

    [Tooltip("영상이 끝나고 처음으로 돌아갈 때 어두워졌다 밝아지는 시간 (초). 이어지는 곳이 튀어 보이지 않게 한다.")]
    [Min(0f)] public float videoLoopFade = 0.4f;

    [Header("메뉴 아래 글자")]
    [Tooltip("첫 메뉴 왼쪽 아래에 보이는 글자 (예: 동아리 이름). 비워 두면 보이지 않는다.")]
    public string footerLeft = "SHIC 코딩 동아리";

    [Tooltip("첫 메뉴 오른쪽 아래에 보이는 글자 (만든 사람 이름). 여러 줄 가능. 비워 두면 보이지 않는다.")]
    [TextArea(1, 4)] public string footerRight = "";

    [Tooltip("메뉴 아래 글자 크기 (화면 높이 1080 기준)")]
    [Min(6)] public int footerSize = 24;

    [Tooltip("메뉴 아래 글자 진하기")]
    [Range(0f, 1f)] public float footerAlpha = 0.5f;

    [Tooltip("화면 모서리에서 글자까지 거리 (화면 높이 1080 기준. x는 옆, y는 아래)")]
    public Vector2 footerMargin = new Vector2(40f, 30f);

    [Header("클리어 연출")]
    [Tooltip("클리어 순간 게임 화면 위의 연출 (격자 물결, 하트 충격파)")]
    public ClearEffectSettings clearEffect = new ClearEffectSettings();

    [Tooltip("클리어 화면 제목을 글자 대신 빛나는 블럭 글자(CLEAR)로 그린다. 튜토리얼은 글자 제목(튜토리얼 완료) 그대로다.")]
    public bool clearBlockTitle = true;

    [Tooltip("블럭 CLEAR의 칸 크기 (화면 높이 1080 기준)")]
    [Min(4f)] public float clearTitleCellSize = 26f;

    [Tooltip("블럭이 하나씩 나타나는 간격 (초). 왼쪽 위부터 차례로 나타난다.")]
    [Min(0f)] public float clearRevealStep = 0.025f;

    [Tooltip("블럭 하나가 커졌다가 제 크기로 돌아오며 나타나는 시간 (초)")]
    [Min(0.01f)] public float clearRevealTime = 0.2f;

    [Tooltip("블럭이 처음 나타날 때 크기 (제 크기 대비)")]
    [Range(1f, 3f)] public float clearRevealScale = 1.6f;

    [Tooltip("클리어 화면이 뜬 뒤 맞은 횟수·남은 목숨 숫자가 올라가기 시작하기까지 기다리는 시간 (초)")]
    [Min(0f)] public float clearCountDelay = 0.4f;

    [Tooltip("숫자가 0부터 결과까지 올라가는 시간 (초). 처음엔 빠르고 끝에서 느려진다. 0이면 바로 결과를 보여 준다.")]
    [Min(0f)] public float clearCountTime = 0.9f;

    [Header("튜토리얼과 안내 문구")]
    [Tooltip("메뉴의 튜토리얼 칸에서 시작할 레벨 JSON. 비워 두면 메뉴에 튜토리얼 칸이 없다. 튜토리얼에서는 맞아도 목숨이 줄지 않고 기록하지 않는다.")]
    public TextAsset tutorialLevel;

    [Tooltip("안내 문구(레벨의 type text) 글자 크기")]
    [Min(10)] public int captionSize = 40;

    [Tooltip("안내 문구 높이 (화면 가운데가 0, 화면 높이 1080 기준. 음수면 아래)")]
    public float captionY = -390f;

    [Tooltip("안내 문구를 보여 주는 기본 시간 (초). 레벨에서 보여 주는 시간을 적지 않았을 때 쓴다.")]
    [Min(0.1f)] public float captionTime = 3f;

    [Tooltip("안내 문구가 나타나고 사라지는 시간 (초)")]
    [Min(0.01f)] public float captionFade = 0.3f;

    [Header("배경")]
    [Tooltip("일시정지·클리어·게임오버 때 게임 화면 위에 까는 검은 막의 진하기 (메뉴는 항상 완전한 검정)")]
    [Range(0f, 1f)] public float overlayAlpha = 0.9f;

    [Tooltip("무적 중 화면 반전(흰 배경)일 때 그 막의 진하기. 흰 배경은 빛 번짐 때문에 1보다 밝아서 더 진하게 깔아야 글자가 읽힌다.")]
    [Range(0f, 1f)] public float invertedOverlayAlpha = 0.97f;

    [Tooltip("일시정지·클리어·게임오버 화면의 아래 안내 글자 높이 (화면 높이 1080 기준). 체력 표시와 겹치지 않게 메뉴보다 조금 위에 둔다.")]
    public float overlayHintY = -420f;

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
    readonly List<RecordRowView> recordRowViews = new List<RecordRowView>();   // 순위표 줄마다 띠, 화살표, 자세히 보기
    List<PlayRecord> recordRanking = new List<PlayRecord>();   // 지금 보이는 순위표
    int recordCursor = -1;       // 키보드·마우스로 고른 순위 (0이 1등, -1이면 아래 "뒤로" 칸)
    int recordOpen = -1;         // 자세히 보기가 펼쳐진 순위 (-1이면 없음, 한 번에 한 줄만)
    int recordTop;               // 순위표 맨 위 줄에 보이는 순위 (0이면 1등부터). 넘기면 커진다.
    Image recordScrollTrack;     // 순위표 오른쪽 스크롤 막대 바탕
    Image recordScrollThumb;     // 지금 보이는 구간을 나타내는 막대
    float recordHeaderY;         // 순위표 머리글 높이
    float recordRowGap;          // 순위표 줄 간격
    int recordsEnteredFrame;     // 랭킹 화면에 들어온 프레임 (메뉴에서 누른 Enter가 넘어와 줄이 펼쳐지지 않게)

    /// <summary>순위표 한 줄의 띠(고른 줄 표시, 마우스 자리), 오른쪽 화살표, 펼치면 보이는 자세히 보기 글자</summary>
    class RecordRowView
    {
        public Image band;
        public Image arrow;
        public Text detail;
        public float open;   // 펼쳐진 정도 (0~1)
        public FrameLines frame = new FrameLines();   // 고른 줄의 빛나는 테두리 (버튼과 같은 모양)
        public float pressAnimTime = 99f;             // 눌러서 테두리가 번쩍인 뒤 지난 시간
    }
    Text recordsEmpty;           // 기록이 없을 때 안내
    CanvasGroup curtain;         // 다른 화면으로 넘어갈 때 덮는 검은 막
    Vector2 lastMouse;
    VideoPlayer menuVideoPlayer;     // 메뉴 영상 재생기
    RenderTexture menuVideoTexture;  // 영상이 그려지는 그림
    RawImage menuVideoImage;         // 메뉴 가운데에 영상을 보여 주는 칸
    float menuVideoWidth;            // 메뉴 영상 칸의 너비 (영상 양옆에 로고를 놓을 때 쓴다)
    readonly List<LogoBlock> logoBlocks = new List<LogoBlock>();   // 로고 블럭들 (마우스가 가까우면 작아진다)
    readonly List<LogoBlock> clearBlocks = new List<LogoBlock>();  // 클리어 화면의 블럭 CLEAR (하나씩 나타난다)
    bool pausedInCountdown;                                        // 시작 카운트다운 중에 일시정지했는지 (노래 대신 카운트다운을 멈춘다)
    float clearRevealTimer;                                        // 클리어 화면이 뜬 뒤 흐른 시간
    int clearHits = -1;                                            // 클리어 화면에 올라갈 맞은 횟수 (-1이면 숫자를 세지 않는다)
    int clearLives;                                                // 클리어 화면에 올라갈 남은 목숨
    ClearCelebration celebration;                                  // 클리어 순간 게임 화면 연출

    /// <summary>로고 블럭 하나: 그림, 제자리(로고 안 좌표), 지금 크기 비율</summary>
    class LogoBlock
    {
        public RectTransform rect;
        public Vector2 home;
        public float size;          // 원래 블럭 크기 (로고 안 좌표)
        public RectTransform glow;  // 블럭 뒤의 빛 (없으면 null)
        public float scale = 1f;
    }
    Text captionText;                // 안내 문구
    Outline captionOutline;          // 안내 문구 테두리 (배경이 밝거나 장애물 위에 겹쳐도 읽히게)
    LevelData captionLevel;          // 안내 문구를 모은 레벨 (바뀌면 다시 모은다)
    readonly List<ObstacleData> captions = new List<ObstacleData>();   // 안내 문구 (시간 순)

    /// <summary>
    /// 고른 칸의 네모 테두리. 위아래 선이 가운데에서 펼쳐지고, 이어서 네 귀퉁이에서 옆선이 자라 가운데에서 만난다.
    /// 선마다 뒤에 빛(glow)이 하나씩 붙는다.
    /// </summary>
    class FrameLines
    {
        public Image[] lines = new Image[6];   // 위, 아래, 왼쪽 위, 왼쪽 아래, 오른쪽 위, 오른쪽 아래
        public Image[] glows = new Image[6];
        public float progress;                 // 0 = 없음, 1 = 네모 완성
    }

    /// <summary>화면 하나: 바탕, 제목, 설명 줄, 고르는 칸들, 안내</summary>
    class Panel
    {
        public CanvasGroup group;
        public Text heading;
        public Text detail;
        public readonly List<Image> boxes = new List<Image>();
        public readonly List<Text> labels = new List<Text>();
        public readonly List<FrameLines> frames = new List<FrameLines>();   // 칸마다 고르면 그려지는 네모 테두리
        public int selected;
        public bool visible;
        public int pressed = -1;          // 눌러서 넘어가기를 기다리는 칸 (-1이면 없음)
        public float pressWait;           // 누른 뒤 지난 시간 (Press Delay까지)
        public int pressAnim = -1;        // 눌린 모습을 보여 주는 칸
        public float pressAnimTime = 99f; // 눌린 모습이 시작된 뒤 지난 시간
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
        recordCursor = -1;
        recordsEnteredFrame = Time.frameCount;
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

        // 시작 카운트다운 중이면 노래는 아직 안 흐르므로 세기만 멈춘다.
        pausedInCountdown = Countdown.IsActive;
        if (pausedInCountdown) Countdown.Paused = true;
        else clock.SetPaused(true);
        state = State.Paused;
        pausePanel.selected = 0;
        Show(pausePanel);
    }

    void StartResume()
    {
        Hide(pausePanel);
        state = State.Resuming;
        timer = 0f;
        // 카운트다운 중에 멈췄으면 3, 2, 1을 따로 세지 않고 카운트다운을 바로 이어 간다.
        if (resumeCount <= 0 || pausedInCountdown) FinishResume();
    }

    void FinishResume()
    {
        countText.enabled = false;
        if (pausedInCountdown) Countdown.Paused = false;
        else if (clock != null) clock.SetPaused(false);
        pausedInCountdown = false;
        state = State.Playing;
    }

    void OnGameOver()
    {
        if (state != State.Playing) return;
        state = State.GameOverStopping;
        timer = 0f;
        if (mover != null) mover.InputLocked = true;

        // 맞은 순간 노래가 어디까지 왔는지를 기록한다. (느려지기 전에)
        // 레벨에 끝나는 시간이 있으면 그 시간을 끝(100%)으로 잰다.
        float end = levelPlayer != null ? levelPlayer.EndOfPlay : (clock != null ? clock.Length : 0f);
        float progress = clock != null && end > 0f ? Mathf.Clamp01(clock.SongTime / end) : 0f;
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
        if (levelPlayer != null) levelPlayer.Finished = true;   // 노래가 더 흘러도 맞지 않게

        // 클리어 순간 연출: 하트 칸부터 격자 물결, 하트 충격파
        if (clearEffect != null && clearEffect.enabled)
        {
            celebration?.Dispose();
            celebration = new ClearCelebration(clearEffect, FindAnyObjectByType<GameGrid>(), mover != null ? mover.transform : null, Camera.main);
        }

        if (tutorialMode)
        {
            // 튜토리얼은 블럭 CLEAR 대신 글자 제목을 쓴다.
            foreach (var block in clearBlocks) block.rect.gameObject.SetActive(false);
            foreach (var block in clearBlocks) if (block.glow != null) block.glow.gameObject.SetActive(false);
            clearPanel.heading.enabled = true;
            clearPanel.heading.text = "튜토리얼 완료";
            clearPanel.detail.text = "이제 레벨에 도전해 보세요";
            return;
        }

        SaveRecord(true, 1f);
        // 맞은 횟수와 남은 목숨은 클리어 화면이 뜬 뒤 0부터 올라간다. (UpdateClearCount)
        clearHits = Hits();
        clearLives = health != null ? Mathf.Max(0, health.Lives) : 0;
        SetClearCount(0f);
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
            moves = mover != null ? mover.MoveCount : 0,
            allHits = health != null ? health.ContactCount : 0,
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
        recordRanking = ranking;
        recordOpen = -1;     // 곡을 바꾸면 펼친 줄은 접는다.
        recordTop = 0;       // 곡을 바꾸면 1등부터 보인다.
        recordCursor = Mathf.Min(recordCursor, ranking.Count - 1);
        ShowRecordCursor();
        FillRecordRows();
        recordsEmpty.enabled = ranking.Count == 0;
    }

    /// <summary>
    /// 순위표 줄 자리(recordRows개)에 recordTop번째 순위부터 차례로 채운다. 넘길 때마다 다시 부른다.
    /// 펼친 정도는 그 자리에 오는 순위에 맞춰 바로 정한다. (넘길 때 줄이 펼쳐졌다 접히는 움직임이 보이지 않게)
    /// </summary>
    void FillRecordRows()
    {
        var ranking = recordRanking;
        for (int i = 0; i < recordRowViews.Count; i++)
        {
            int rank = recordTop + i;
            recordRowViews[i].open = rank == recordOpen ? 1f : 0f;
            recordRowViews[i].frame.progress = rank == recordCursor ? 1f : 0f;   // 고른 줄 테두리는 넘겨도 그대로
            recordRowViews[i].pressAnimTime = 99f;
            if (rank >= ranking.Count) continue;
            var r = ranking[rank];
            // 예전 기록에는 이동 횟수와 무적 포함 맞은 횟수가 없다. (둘 다 0)
            recordRowViews[i].detail.text = r.moves == 0 && r.allHits == 0
                ? "이 판은 자세한 기록이 없습니다"
                : $"움직인 횟수  {r.moves}번        맞은 횟수 (무적 시간 포함)  {r.allHits}번";
        }
        for (int i = 0; i < recordCells.Count; i++)
        {
            var cells = recordCells[i];
            int rank = recordTop + i;
            bool has = rank < ranking.Count;
            foreach (var cell in cells) cell.enabled = has;
            if (!has) continue;

            var record = ranking[rank];
            cells[0].text = (rank + 1).ToString();
            cells[1].text = record.name;
            cells[2].text = record.cleared ? "클리어" : $"{Mathf.FloorToInt(record.progress * 100f)}%";
            cells[3].text = record.cleared ? record.hits.ToString() : "-";
        }
        UpdateRecordScrollBar();
    }

    /// <summary>맨 위에 보일 순위를 정한다. 넘칠 만큼 넘기지 않게 막고, 바뀌었으면 줄을 다시 채운다.</summary>
    void ScrollRecordsTo(int top)
    {
        int maxTop = Mathf.Max(0, recordRanking.Count - recordRowViews.Count);
        top = Mathf.Clamp(top, 0, maxTop);
        if (top == recordTop) return;
        recordTop = top;
        FillRecordRows();
    }

    /// <summary>고른 순위가 화면 밖이면 보이는 곳까지 넘긴다.</summary>
    void ShowRecordCursor()
    {
        if (recordCursor < 0) return;
        if (recordCursor < recordTop) ScrollRecordsTo(recordCursor);
        else if (recordCursor >= recordTop + recordRowViews.Count) ScrollRecordsTo(recordCursor - recordRowViews.Count + 1);
    }

    /// <summary>순위표 오른쪽 스크롤 막대: 전체 기록 중 지금 보이는 구간. 한 화면에 다 보이면 숨긴다.</summary>
    void UpdateRecordScrollBar()
    {
        if (recordScrollTrack == null) return;
        int slots = recordRowViews.Count;
        int count = recordRanking.Count;
        bool show = count > slots;
        recordScrollTrack.enabled = show;
        recordScrollThumb.enabled = show;
        if (!show) return;

        float trackHeight = recordScrollTrack.rectTransform.sizeDelta.y;
        float thumbHeight = Mathf.Max(trackHeight * slots / count, recordScrollBarWidth * 3f);
        float t = (float)recordTop / (count - slots);   // 0이면 맨 위, 1이면 맨 아래
        var trackPosition = recordScrollTrack.rectTransform.anchoredPosition;
        recordScrollThumb.rectTransform.sizeDelta = new Vector2(recordScrollBarWidth, thumbHeight);
        recordScrollThumb.rectTransform.anchoredPosition = new Vector2(trackPosition.x,
            trackPosition.y + (trackHeight - thumbHeight) * (0.5f - t));
    }

    /// <summary>
    /// 랭킹 화면의 고르기. ↑ ↓로 순위표 줄과 아래 "뒤로" 칸 사이를 오가고, 줄에서 Enter(또는 줄을 누르면) 자세히 보기를 펼치거나 접는다.
    /// "뒤로"를 정하면 true를 돌려준다.
    /// </summary>
    bool NavigateRecords()
    {
        if (WaitPress(recordsPanel, out int pressedItem)) return pressedItem >= 0;
        int rows = recordRanking.Count;   // 화면에 보이지 않는 순위까지 모두
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            bool up = keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame;
            bool down = keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame;
            // 줄 0..rows-1 다음이 "뒤로"(-1)이고, 끝에서 처음으로 돌아간다.
            if (up) recordCursor = recordCursor < 0 ? rows - 1 : recordCursor - 1;
            if (down) recordCursor = recordCursor < 0 ? (rows > 0 ? 0 : -1) : (recordCursor + 1 >= rows ? -1 : recordCursor + 1);
            if (up || down) ShowRecordCursor();   // 화면 밖 순위로 가면 그만큼 넘긴다.
        }

        // 마우스: 가리킨 줄이나 "뒤로" 칸을 고르고, 누르면 정한다.
        var mouse = Mouse.current;
        int hovered = -2;   // -2: 아무것도 안 가리킴, -1: 뒤로, 0~: 줄
        if (mouse != null)
        {
            // 휠로 순위표를 넘긴다. (위로 굴리면 위 순위)
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f) ScrollRecordsTo(recordTop - (int)Mathf.Sign(wheel) * recordScrollRows);

            Vector2 position = mouse.position.ReadValue();
            if (RectTransformUtility.RectangleContainsScreenPoint(recordsPanel.boxes[0].rectTransform, position, null)) hovered = -1;
            for (int i = 0; i < recordRowViews.Count && recordTop + i < rows; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(recordRowViews[i].band.rectTransform, position, null)) hovered = recordTop + i;
            }
            if (hovered > -2 && (position - lastMouse).sqrMagnitude > 0.01f) recordCursor = hovered;
            lastMouse = position;
        }

        recordsPanel.selected = recordCursor < 0 ? 0 : -1;   // 줄을 고르면 "뒤로" 칸 테두리는 지운다.
        PaintItems(recordsPanel);

        if (recordsPanel.group.alpha < 0.99f || Time.frameCount <= recordsEnteredFrame + 2) return false;
        bool confirm = keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && hovered > -2)
        {
            recordCursor = hovered;
            confirm = true;
        }
        if (!confirm) return false;
        if (recordCursor < 0)
        {
            StartPress(recordsPanel, 0);   // "뒤로"는 눌린 모습을 보여 준 뒤 넘어간다.
            return false;
        }

        recordOpen = recordOpen == recordCursor ? -1 : recordCursor;   // 한 번에 한 줄만 펼친다.
        ShowRecordCursor();
        int slot = recordCursor - recordTop;
        if (slot >= 0 && slot < recordRowViews.Count) recordRowViews[slot].pressAnimTime = 0f;
        PlayButtonSound();
        return false;
    }

    /// <summary>
    /// 순위표 줄을 위에서부터 다시 놓는다. 펼친 줄 아래에는 자세히 보기 한 줄만큼 자리가 생기고, 아래 줄들이 부드럽게 밀려난다.
    /// 고른 줄은 옅은 띠와 진한 화살표로 보이고, 화살표는 펼치면 위를 가리키도록 돈다.
    /// </summary>
    void UpdateRecordRows(float dt)
    {
        float step = dt / recordExpandTime;
        float y = recordHeaderY - recordRowGap;
        float detailHeight = recordRowGap * 0.85f;
        for (int i = 0; i < recordRowViews.Count; i++)
        {
            var view = recordRowViews[i];
            int rank = recordTop + i;   // 이 자리에 보이는 순위
            bool has = rank < recordRanking.Count;
            view.open = Mathf.MoveTowards(view.open, has && recordOpen == rank ? 1f : 0f, step);
            float open = Mathf.SmoothStep(0f, 1f, view.open);

            // 줄 글자와 띠, 화살표
            foreach (var cell in recordCells[i]) cell.rectTransform.anchoredPosition = new Vector2(cell.rectTransform.anchoredPosition.x, y);
            // 띠는 펼친 만큼 아래로 늘어나 원래 기록과 자세히 보기를 함께 덮는다.
            float bandHeight = recordRowGap * 0.92f + detailHeight * open;
            view.band.rectTransform.sizeDelta = new Vector2(view.band.rectTransform.sizeDelta.x, bandHeight);
            view.band.rectTransform.anchoredPosition = new Vector2(view.band.rectTransform.anchoredPosition.x, y + recordRowGap * 0.46f - bandHeight * 0.5f);
            view.arrow.rectTransform.anchoredPosition = new Vector2(view.arrow.rectTransform.anchoredPosition.x, y);
            view.arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-90f, 90f, open));   // 아래 → 위

            bool selected = has && recordCursor == rank;
            var bandColor = color;
            bandColor.a = selected || open > 0f ? recordBandAlpha : 0f;
            view.band.color = has ? bandColor : Color.clear;
            var arrowColor = color;
            arrowColor.a = selected || recordOpen == rank ? 1f : hintAlpha;
            view.arrow.color = arrowColor;
            view.arrow.enabled = has;

            // 고른 줄(마우스를 갖다 대거나 ↑ ↓로 고른 줄)은 버튼처럼 빛나는 테두리가 그려진다.
            view.frame.progress = Mathf.MoveTowards(view.frame.progress, selected ? 1f : 0f, dt / frameDrawTime);
            DrawFrame(view.frame, view.band.rectTransform.sizeDelta);
            view.pressAnimTime += dt;
            FlashFrame(view.frame, view.pressAnimTime);   // 눌러서 펼치거나 접으면 테두리가 번쩍인다.

            // 자세히 보기: 줄 바로 아래에 서서히 나타난다.
            view.detail.enabled = has && open > 0.01f;
            var detailColor = color;
            detailColor.a = 0.75f * open;
            view.detail.color = detailColor;
            view.detail.rectTransform.anchoredPosition = new Vector2(0f, y - detailHeight * 0.8f);

            y -= recordRowGap + detailHeight * open;
        }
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
                if (pausePressed || NavigateRecords()) EnterMenu();
                UpdateRecordRows(dt);
                break;
            }

            case State.Playing:
                // 레벨에 끝나는 시간이 있으면 그 시간에 클리어한다. (노래는 끝까지 계속 흐른다)
                if (clock != null && levelPlayer != null && levelPlayer.Level != null && levelPlayer.Level.endTime > 0f
                    && !clock.IsPaused && clock.SongTime >= levelPlayer.Level.endTime && (health == null || !health.IsDead))
                {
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

                // 시작 카운트다운 중이거나 노래가 흐르는 중이면 일시정지한다. (이미 멈춰 있으면(포스터 촬영) 하지 않는다)
                if (pausePressed && clock != null && (Countdown.IsActive || (clock.IsRunning && !clock.IsPaused))) Pause();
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
                if (timer >= clearDelay)
                {
                    state = State.Cleared;
                    clearPanel.selected = 0;
                    clearRevealTimer = 0f;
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
        UpdateOverlayDarkness();
        UpdateFrames(dt);
        UpdateLogoHover(dt);
        if (IsShown(clearPanel)) clearRevealTimer += dt;   // 클리어 화면이 뜬 뒤 흐른 시간 (블럭 CLEAR, 숫자 올라가기)
        UpdateClearReveal(dt);
        UpdateClearCount();
        celebration?.Update(Time.unscaledDeltaTime);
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
        if (IsShown(pausePanel) || IsShown(clearPanel) || IsShown(gameOverPanel)) return;   // 화면이 떠 있으면 그 안내와 겹치지 않게 숨긴다.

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

    /// <summary>게임 위에 까는 화면(일시정지·클리어·게임오버)의 검은 막을, 화면 반전 중에는 더 진하게 한다.</summary>
    void UpdateOverlayDarkness()
    {
        float alpha = ScreenInvert.IsInverted ? Mathf.Max(overlayAlpha, invertedOverlayAlpha) : overlayAlpha;
        foreach (var panel in new[] { pausePanel, clearPanel, gameOverPanel })
        {
            if (!IsShown(panel)) continue;
            var background = panel.group.GetComponent<Image>();
            if (background != null) background.color = new Color(0f, 0f, 0f, alpha);
        }
    }

    static bool IsShown(Panel panel) => panel != null && panel.group != null && panel.group.gameObject.activeSelf;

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
        if (WaitPress(panel, out int pressedItem)) return pressedItem;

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
        if (confirm) StartPress(panel, panel.selected);
        return -1;   // 정한 칸은 눌린 모습을 잠깐 보여 준 뒤(Press Delay) 돌려준다.
    }

    /// <summary>버튼을 누른다: 소리를 내고 눌린 모습을 시작하고, Press Delay 뒤에 정한 칸으로 넘긴다.</summary>
    void StartPress(Panel panel, int item)
    {
        panel.pressed = item;
        panel.pressWait = 0f;
        panel.pressAnim = item;
        panel.pressAnimTime = 0f;
        PlayButtonSound();
    }

    /// <summary>
    /// 눌러 둔 칸이 있으면 true(그동안 다른 입력은 받지 않는다). Press Delay가 지난 프레임에만 item에 그 칸을, 아니면 -1을 준다.
    /// </summary>
    bool WaitPress(Panel panel, out int item)
    {
        item = -1;
        if (panel.pressed < 0) return false;
        panel.pressWait += Time.unscaledDeltaTime;
        PaintItems(panel);
        if (panel.pressWait >= pressDelay)
        {
            item = panel.pressed;
            panel.pressed = -1;
        }
        return true;
    }

    // 버튼 소리는 씬을 다시 불러와도 끊기지 않고, 일시정지나 슬로우에도 원래 빠르기로 나게 따로 튼다.
    static AudioSource buttonSource;

    void PlayButtonSound()
    {
        if (buttonSound == null || buttonVolume <= 0f) return;
        if (buttonSource == null)
        {
            var go = new GameObject("ButtonSound");
            DontDestroyOnLoad(go);
            buttonSource = go.AddComponent<AudioSource>();
            buttonSource.playOnAwake = false;
            buttonSource.spatialBlend = 0f;
            buttonSource.ignoreListenerPause = true;
        }
        buttonSource.PlayOneShot(buttonSound, buttonVolume);
    }

    /// <summary>누른 뒤 크기 비율: 빠르게 Press Scale까지 들어갔다가 살짝 넘치며 1로 돌아온다.</summary>
    float PressScaleAt(float time)
    {
        float t = time / pressTime;
        if (t >= 1f) return 1f;
        const float down = 0.3f;   // 들어가는 데 쓰는 몫
        if (t < down) return Mathf.Lerp(1f, pressScale, Mathf.SmoothStep(0f, 1f, t / down));
        float u = (t - down) / (1f - down);
        float back = 1f - Mathf.Pow(1f - u, 3f);                        // 빠르게 돌아오다 느려짐
        float overshoot = Mathf.Sin(u * Mathf.PI) * (1f - pressScale) * 0.35f;   // 살짝 넘쳤다 돌아옴
        return Mathf.Lerp(pressScale, 1f, back) + overshoot;
    }

    /// <summary>누른 뒤 테두리 빛을 잠깐 더 밝힌다. (0 = 평소)</summary>
    void FlashFrame(FrameLines frame, float time)
    {
        float flash = Mathf.Clamp01(1f - time / pressTime);
        float alpha = frameGlowStrength * (1f + pressGlowBoost * flash * flash);
        foreach (var glow in frame.glows)
        {
            var c = glow.color;
            c.a = Mathf.Clamp01(alpha);
            glow.color = c;
        }
    }

    // ───────────── 화면 보이기 ─────────────

    void Show(Panel panel, bool instant = false)
    {
        if (current != null && current != panel) current.visible = false;
        current = panel;
        panel.visible = true;
        panel.pressed = -1;   // 전에 눌러 두고 넘어가지 못한 칸은 버린다.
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

    /// <summary>
    /// 보이는 화면의 테두리를 그린다. 고른 칸은 진행도가 1로, 나머지는 0으로 일정한 빠르기로 움직인다.
    /// 진행도 앞부분(Frame Line Share)에는 위아래 선이 가운데에서 양쪽으로 펼쳐지고, 뒷부분에는 옆선이 위아래 귀퉁이에서 가운데로 자라 만난다.
    /// 칸은 진행도만큼 살짝 커진다.
    /// </summary>
    void UpdateFrames(float dt)
    {
        float step = dt / frameDrawTime;
        foreach (var panel in allPanels)
        {
            if (!panel.group.gameObject.activeSelf) continue;
            panel.pressAnimTime += dt;
            for (int i = 0; i < panel.frames.Count; i++)
            {
                var frame = panel.frames[i];
                frame.progress = Mathf.MoveTowards(frame.progress, i == panel.selected ? 1f : 0f, step);
                float p = frame.progress;

                // 네모는 원래 고르는 칸 상자 크기다. (Item Width x 글자 크기의 1.6배)
                DrawFrame(frame, panel.boxes[i].rectTransform.sizeDelta);

                // 누른 칸은 쑥 들어갔다 튀어나오고 테두리 빛이 번쩍인다.
                float pressTimeNow = i == panel.pressAnim ? panel.pressAnimTime : 99f;
                FlashFrame(frame, pressTimeNow);

                // 글자와 테두리가 함께 살짝 커진다.
                float scale = Mathf.Lerp(1f, selectedScale, Mathf.SmoothStep(0f, 1f, p)) * PressScaleAt(pressTimeNow);
                panel.boxes[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }

    /// <summary>
    /// 테두리를 진행도(frame.progress)만큼 그린다. size는 네모 크기(테두리가 붙은 상자 기준)다.
    /// 앞부분에는 위아래 선이 가운데에서 양쪽으로 펼쳐지고, 뒷부분에는 옆선이 위아래 귀퉁이에서 가운데로 자라 만난다.
    /// </summary>
    void DrawFrame(FrameLines frame, Vector2 size)
    {
        float p = frame.progress;
        float spread = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / frameLineShare));                      // 위아래 선
        float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - frameLineShare) / (1f - frameLineShare)));  // 옆선
        float width = size.x;
        float half = size.y * 0.5f;
        float t = frameThickness;
        float side = half * grow;   // 옆선 하나의 길이 (위와 아래에서 하나씩 자라 가운데에서 만난다)

        // 위아래 선은 두께만큼 더 길게 해서 귀퉁이가 빈틈없이 이어지게 한다.
        PlaceFrameLine(frame, 0, new Vector2(0f, half), new Vector2((width + t) * spread, t));
        PlaceFrameLine(frame, 1, new Vector2(0f, -half), new Vector2((width + t) * spread, t));
        PlaceFrameLine(frame, 2, new Vector2(-width * 0.5f, half - side * 0.5f), new Vector2(t, side));
        PlaceFrameLine(frame, 3, new Vector2(-width * 0.5f, -half + side * 0.5f), new Vector2(t, side));
        PlaceFrameLine(frame, 4, new Vector2(width * 0.5f, half - side * 0.5f), new Vector2(t, side));
        PlaceFrameLine(frame, 5, new Vector2(width * 0.5f, -half + side * 0.5f), new Vector2(t, side));
    }

    /// <summary>테두리 선 하나와 그 빛을 놓는다. 길이가 거의 0이면 숨긴다.</summary>
    void PlaceFrameLine(FrameLines frame, int index, Vector2 position, Vector2 size)
    {
        bool visible = size.x > 0.5f && size.y > 0.5f;
        var line = frame.lines[index];
        var glow = frame.glows[index];
        line.enabled = visible;
        glow.enabled = visible && frameGlowStrength > 0f;
        if (!visible) return;

        line.rectTransform.anchoredPosition = position;
        line.rectTransform.sizeDelta = size;
        glow.rectTransform.anchoredPosition = position;
        glow.rectTransform.sizeDelta = size + Vector2.one * (frameGlowSize * 2f);
        glow.pixelsPerUnitMultiplier = FrameGlowBorder / frameGlowSize;   // 빛 그림의 번지는 부분이 Frame Glow Spread 길이가 되게
    }

    Image CreateFrameImage(Transform parent, string name, Sprite sprite, float alpha)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        var c = color;
        c.a *= alpha;
        image.color = c;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;   // 가운데만 늘어나고 가장자리의 번지는 부분은 그대로라 길쭉해도 빛 모양이 같다.
        }
        image.enabled = false;
        return image;
    }

    const float FrameGlowBorder = 32f;   // 빛 그림에서 번지는 부분의 픽셀 수
    Sprite frameGlowSprite;

    /// <summary>테두리 선 뒤에 깔 빛 그림. 가운데는 진하고 바깥으로 부드럽게 옅어진다. 9칸 나누기(Sliced)로 늘려 쓴다.</summary>
    Sprite FrameGlowSprite()
    {
        if (frameGlowSprite != null) return frameGlowSprite;

        int size = (int)FrameGlowBorder * 2 + 2;   // 번지는 부분 양쪽 + 가운데 늘어나는 2픽셀
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 가운데 2픽셀 칸 바깥으로 떨어진 거리 (0 = 가운데, 1 = 그림 끝)
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size * 0.5f) - 1f) / FrameGlowBorder;
                float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size * 0.5f) - 1f) / FrameGlowBorder;
                float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, (1f - t) * (1f - t)));
            }
        }
        texture.Apply();
        var border = new Vector4(FrameGlowBorder, FrameGlowBorder, FrameGlowBorder, FrameGlowBorder);
        frameGlowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        return frameGlowSprite;
    }

    void PaintItems(Panel panel)
    {
        for (int i = 0; i < panel.labels.Count; i++)
        {
            panel.boxes[i].color = Color.clear;   // 상자는 마우스로 가리키는 자리로만 쓰고 그리지 않는다.
            panel.labels[i].color = color;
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
        float menuItemsY = hasVideo ? menuButtonsY + (3 - menuItems.Count) * 25f : -40f;   // 칸이 2개면 조금 아래로
        menuPanel = CreatePanel(root, "Menu", 1f, gameTitle, titleSize, hasVideo ? 400f : 260f,
            menuItems, menuItemsY, "↑ ↓  고르기     Enter  선택");
        if (hasVideo) BuildMenuVideo(menuPanel.group.transform);
        BuildFooter(menuPanel.group.transform, footerLeft, false);
        BuildFooter(menuPanel.group.transform, footerRight, true);
        if (gridLogo && BuildMenuLogo(menuPanel.group.transform, menuPanel.heading.rectTransform.anchoredPosition))
        {
            menuPanel.heading.enabled = false;   // 칸으로 그린 로고가 글자 제목을 대신한다.
        }

        // 레벨 목록: 곡들 + 뒤로
        var names = new List<string>();
        foreach (var level in levels) names.Add(LevelTitle(level));
        names.Add("뒤로");
        levelPanel = CreatePanel(root, "LevelSelect", 1f, "레벨", headingSize, 330f, names, -40f, "↑ ↓  고르기     Enter  선택     Esc  뒤로");

        BuildNamePanel(root);
        BuildRecordsPanel(root);

        pausePanel = CreatePanel(root, "Pause", overlayAlpha, "일시정지", headingSize, 200f,
            new List<string> { "계속하기", "다시 시작", "메뉴로" }, -40f, "Esc  계속하기", overlayHintY);
        clearPanel = CreatePanel(root, "Clear", overlayAlpha, "클리어", headingSize, 260f,
            new List<string> { "다시 하기", "메뉴로" }, -120f, "↑ ↓  고르기     Enter  선택", overlayHintY);
        gameOverPanel = CreatePanel(root, "GameOver", overlayAlpha, "게임오버", headingSize, 260f,
            new List<string> { "다시 하기", "메뉴로" }, -120f, "↑ ↓  고르기     Enter  선택", overlayHintY);
        clearPanel.detail = CreateText(clearPanel.group.transform, "Detail", "", detailSize, new Vector2(0f, 110f), 1600f);
        if (clearBlockTitle)
        {
            // 블럭 CLEAR를 만들고, 로고 마우스 반응 목록에서는 빼서 따로 나타나게 한다.
            int before = logoBlocks.Count;
            if (BuildGridLogo(clearPanel.group.transform, "CLEAR", clearPanel.heading.rectTransform.anchoredPosition, clearTitleCellSize))
            {
                clearBlocks.AddRange(logoBlocks.GetRange(before, logoBlocks.Count - before));
                logoBlocks.RemoveRange(before, logoBlocks.Count - before);
                clearPanel.heading.enabled = false;
            }
        }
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

    /// <summary>첫 메뉴의 왼쪽 아래(동아리 이름) 또는 오른쪽 아래(만든 사람) 글자. 비어 있으면 만들지 않는다.</summary>
    void BuildFooter(Transform parent, string content, bool right)
    {
        if (string.IsNullOrWhiteSpace(content)) return;
        var text = CreateText(parent, right ? "FooterRight" : "FooterLeft", content.Trim(), footerSize, Vector2.zero, 800f);
        text.alignment = right ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
        var c = color;
        c.a = footerAlpha;
        text.color = c;

        // 화면 모서리에 붙인다. (글자 줄이 늘어나면 위로 자란다)
        var rect = text.rectTransform;
        var corner = new Vector2(right ? 1f : 0f, 0f);
        rect.anchorMin = corner;
        rect.anchorMax = corner;
        rect.pivot = corner;
        rect.anchoredPosition = new Vector2(right ? -footerMargin.x : footerMargin.x, footerMargin.y);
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
        menuVideoWidth = videoHeight * aspect;
        rect.anchoredPosition = new Vector2(0f, menuVideoY);

        if (videoBorder > 0f && videoBorderAlpha > 0f)
        {
            var borderColor = color;
            borderColor.a *= videoBorderAlpha;
            CreateBar(rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(videoBorder * 2f, videoBorder), borderColor);   // 위
            CreateBar(rect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(videoBorder * 2f, videoBorder), borderColor);   // 아래
            CreateBar(rect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(videoBorder, -videoBorder * 2f), borderColor);   // 왼쪽 (위아래 선과 겹치지 않게)
            CreateBar(rect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(videoBorder, -videoBorder * 2f), borderColor);   // 오른쪽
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
            new List<string> { "뒤로" }, -380f, levels.Count > 1 ? "↑ ↓  고르기     휠  넘기기     Enter  자세히 보기     ← →  곡 바꾸기     Esc  뒤로" : "↑ ↓  고르기     휠  넘기기     Enter  자세히 보기     Esc  뒤로");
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
        recordRowViews.Clear();
        recordHeaderY = headerY;
        recordRowGap = rowGap;
        for (int i = 0; i < recordRows; i++)
        {
            float y = headerY - rowGap * (i + 1);

            // 고른 줄 뒤의 옅은 띠 (글자보다 먼저 만들어 뒤에 그려진다). 마우스로 가리키는 자리로도 쓴다.
            var view = new RecordRowView();
            view.band = new GameObject($"Row{i}_Band", typeof(RectTransform)).AddComponent<Image>();
            view.band.transform.SetParent(parent, false);
            view.band.raycastTarget = false;
            view.band.rectTransform.sizeDelta = new Vector2(1640f, rowGap * 0.92f);
            view.band.rectTransform.anchoredPosition = new Vector2(80f, y);
            // 버튼과 같은 빛나는 테두리 (띠에 붙어서 띠가 늘어나면 함께 늘어난다). 빛을 먼저 만들어 선 뒤에 그려지게 한다.
            for (int k = 0; k < 6; k++) view.frame.glows[k] = CreateFrameImage(view.band.transform, "FrameGlow", FrameGlowSprite(), frameGlowStrength);
            for (int k = 0; k < 6; k++) view.frame.lines[k] = CreateFrameImage(view.band.transform, "FrameLine", null, 1f);

            var cells = new Text[4];
            for (int k = 0; k < 4; k++)
            {
                cells[k] = CreateText(parent, $"Row{i}_{k}", "", detailSize, new Vector2(columnX[k], y), columnWidth[k]);
                cells[k].supportRichText = false;
            }
            recordCells.Add(cells);

            // 오른쪽 화살표 (접혀 있으면 아래, 펼치면 위를 가리킨다)
            view.arrow = new GameObject($"Row{i}_Arrow", typeof(RectTransform)).AddComponent<Image>();
            view.arrow.transform.SetParent(parent, false);
            view.arrow.sprite = ShapeSprites.Triangle;
            view.arrow.raycastTarget = false;
            view.arrow.rectTransform.sizeDelta = Vector2.one * (detailSize * 0.55f);
            view.arrow.rectTransform.anchoredPosition = new Vector2(820f, y);

            // 펼치면 줄 아래에 보이는 자세히 보기
            view.detail = CreateText(parent, $"Row{i}_Detail", "", hintSize, new Vector2(0f, y), 1600f);
            view.detail.supportRichText = false;
            view.detail.enabled = false;
            recordRowViews.Add(view);
        }

        recordsEmpty = CreateText(parent, "Empty", "아직 기록이 없습니다", detailSize, new Vector2(0f, 60f), 1600f);

        // 오른쪽 스크롤 막대: 줄 자리 전체 높이의 옅은 바탕 위에, 지금 보이는 구간만큼 진한 막대 (화살표 오른쪽)
        float trackTop = headerY - rowGap * 0.5f;
        float trackBottom = headerY - rowGap * (recordRows + 0.5f);
        recordScrollTrack = new GameObject("ScrollTrack", typeof(RectTransform)).AddComponent<Image>();
        recordScrollTrack.transform.SetParent(parent, false);
        recordScrollTrack.raycastTarget = false;
        recordScrollTrack.rectTransform.sizeDelta = new Vector2(recordScrollBarWidth, trackTop - trackBottom);
        recordScrollTrack.rectTransform.anchoredPosition = new Vector2(880f, (trackTop + trackBottom) * 0.5f);
        var trackColor = color;
        trackColor.a = hintAlpha * 0.3f;
        recordScrollTrack.color = trackColor;
        recordScrollThumb = new GameObject("ScrollThumb", typeof(RectTransform)).AddComponent<Image>();
        recordScrollThumb.transform.SetParent(parent, false);
        recordScrollThumb.raycastTarget = false;
        var thumbColor = color;
        thumbColor.a = hintAlpha;
        recordScrollThumb.color = thumbColor;
        recordScrollTrack.enabled = false;
        recordScrollThumb.enabled = false;
    }

    Panel CreatePanel(Transform root, string name, float backgroundAlpha, string heading, int headingFontSize, float headingY,
                      List<string> items, float itemsCenterY, string hint, float hintY = -470f)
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

            // 늘 보이는 회색 네모 테두리 (고른 칸 테두리보다 먼저 만들어 아래에 그려진다)
            if (idleFrameAlpha > 0f)
            {
                var idleColor = color;
                idleColor.a *= idleFrameAlpha;
                var boxRect = box.rectTransform;
                float t = frameThickness;
                CreateBar(boxRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(t, t), idleColor);   // 위
                CreateBar(boxRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(t, t), idleColor);   // 아래
                CreateBar(boxRect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(t, -t), idleColor);  // 왼쪽 (위아래 선과 겹치지 않게 짧게)
                CreateBar(boxRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(t, -t), idleColor);  // 오른쪽
            }

            // 고른 칸 테두리 (처음엔 안 보이고, 고르면 그려진다). 빛을 먼저 만들어 선 뒤에 그려지게 한다.
            var frame = new FrameLines();
            for (int k = 0; k < 6; k++) frame.glows[k] = CreateFrameImage(box.transform, "FrameGlow", FrameGlowSprite(), frameGlowStrength);
            for (int k = 0; k < 6; k++) frame.lines[k] = CreateFrameImage(box.transform, "FrameLine", null, 1f);
            panel.frames.Add(frame);
        }

        var hintText = CreateText(parent, "Hint", hint, hintSize, new Vector2(0f, hintY), 1600f);
        var c = color;
        c.a = hintAlpha;
        hintText.color = c;

        background.SetActive(false);
        return panel;
    }

    /// <summary>parent의 한 변에 붙는 얇은 막대 (테두리 한 변)</summary>
    void CreateBar(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size) => CreateBar(parent, anchorMin, anchorMax, size, color);

    void CreateBar(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color barColor)
    {
        var bar = new GameObject("Border", typeof(RectTransform)).AddComponent<Image>();
        bar.transform.SetParent(parent, false);
        bar.color = barColor;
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

    // ───────────── 게임 이름 로고 ─────────────

    /// <summary>로고 글자 모양 (가로 3칸, 세로 5칸, 위에서부터). #이 채운 칸이다.</summary>
    static readonly Dictionary<char, string[]> LogoGlyphs = new Dictionary<char, string[]>
    {
        { 'G', new[] { "###", "#..", "#.#", "#.#", "###" } },
        { 'R', new[] { "###", "#.#", "##.", "#.#", "#.#" } },
        { 'I', new[] { "###", ".#.", ".#.", ".#.", "###" } },
        { 'D', new[] { "##.", "#.#", "#.#", "#.#", "##." } },
        { 'C', new[] { "###", "#..", "#..", "#..", "###" } },
        { 'L', new[] { "#..", "#..", "#..", "#..", "###" } },
        { 'E', new[] { "###", "#..", "###", "#..", "###" } },
        { 'A', new[] { "###", "#.#", "###", "#.#", "#.#" } },
    };

    /// <summary>
    /// 메뉴 로고를 놓는다. 영상 양옆이면 이름을 반으로 나눠 앞쪽 반은 영상 왼쪽, 뒤쪽 반은 오른쪽에 크게 둔다. (높이는 영상 가운데)
    /// 칸 모양이 없는 글자가 있으면 아무것도 그리지 않고 false를 돌려준다.
    /// </summary>
    bool BuildMenuLogo(Transform parent, Vector2 topPosition)
    {
        string title = (gameTitle ?? "").Trim();
        foreach (char c in title.ToUpperInvariant()) if (c != ' ' && !LogoGlyphs.ContainsKey(c)) return false;

        bool beside = logoBesideVideo && menuVideo != null && menuVideoWidth > 0f && title.Length >= 2;
        if (!beside) return BuildGridLogo(parent, title, topPosition, logoCellSize);

        string left = title.Substring(0, (title.Length + 1) / 2);
        string right = title.Substring(left.Length);
        float cell = logoBesideCellSize;

        // 로고 가운데 = 영상 끝 + 간격 + 로고 너비의 절반
        float OffsetFor(string part) => menuVideoWidth * 0.5f + logoVideoGap + LogoColumns(part) * cell * 0.5f;
        BuildGridLogo(parent, left, new Vector2(-OffsetFor(left), menuVideoY), cell);
        BuildGridLogo(parent, right, new Vector2(OffsetFor(right), menuVideoY), cell);
        return true;
    }

    /// <summary>로고 글자들이 차지하는 가로 칸 수 (글자마다 3칸 + 사이 빈 칸)</summary>
    int LogoColumns(string letters) => letters.Length * 3 + (letters.Length - 1) * logoLetterGap;

    /// <summary>
    /// 게임 이름을 채운 블럭으로 그린다. 글자 칸마다 정사각형 블럭 하나이고, 블럭 사이에는 작은 틈이 있다.
    /// 칸 모양이 없는 글자가 있으면 그리지 않고 false를 돌려준다. (그때는 보통 글자 제목이 보인다)
    /// </summary>
    bool BuildGridLogo(Transform parent, string title, Vector2 center, float cellSize)
    {
        const int Rows = 5;
        string letters = (title ?? "").Trim().ToUpperInvariant();
        if (letters.Length == 0) return false;
        foreach (char c in letters) if (c != ' ' && !LogoGlyphs.ContainsKey(c)) return false;

        int columns = LogoColumns(letters);
        var logo = new GameObject("Grid Logo", typeof(RectTransform)).GetComponent<RectTransform>();
        logo.SetParent(parent, false);
        logo.anchoredPosition = center;
        logo.sizeDelta = new Vector2(columns, Rows) * cellSize;

        // 틈은 칸 크기에 맞춰 같은 비율로 키운다. (Logo Block Gap은 맨 위 로고 칸 크기 기준)
        float blockSize = Mathf.Max(1f, cellSize - logoBlockGap * cellSize / Mathf.Max(1f, logoCellSize));
        for (int i = 0; i < letters.Length; i++)
        {
            if (letters[i] == ' ') continue;
            var glyph = LogoGlyphs[letters[i]];
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    if (glyph[y][x] != '#') continue;

                    // 칸 가운데 (로고 가운데가 0, y는 위가 +)
                    int column = i * (3 + logoLetterGap) + x;
                    var position = new Vector2((column + 0.5f - columns * 0.5f) * cellSize, (Rows * 0.5f - y - 0.5f) * cellSize);

                    // 블럭 뒤로 번지는 빛 (블럭보다 먼저 만들어서 뒤에 그려진다)
                    RectTransform glowRect = null;
                    if (logoGlowAlpha > 0f)
                    {
                        var glow = new GameObject("Glow", typeof(RectTransform)).AddComponent<Image>();
                        glow.transform.SetParent(logo, false);
                        glow.sprite = LogoGlowSprite();
                        var glowColor = color;
                        glowColor.a *= logoGlowAlpha;
                        glow.color = glowColor;
                        glow.raycastTarget = false;
                        glowRect = glow.rectTransform;
                        glowRect.sizeDelta = Vector2.one * GlowSize(blockSize);
                        glowRect.anchoredPosition = position;
                    }

                    var block = new GameObject("Block", typeof(RectTransform)).AddComponent<Image>();
                    block.transform.SetParent(logo, false);
                    block.color = color;
                    block.raycastTarget = false;
                    block.rectTransform.sizeDelta = Vector2.one * blockSize;
                    block.rectTransform.anchoredPosition = position;
                    logoBlocks.Add(new LogoBlock { rect = block.rectTransform, home = position, size = blockSize, glow = glowRect });
                }
            }
        }
        return true;
    }

    /// <summary>클리어 화면의 맞은 횟수·남은 목숨을 0부터 결과까지 빠르게 올린다. (처음엔 빠르고 끝에서 느려진다)</summary>
    void UpdateClearCount()
    {
        if (clearHits < 0 || !IsShown(clearPanel)) return;
        float p = clearCountTime > 0f ? Mathf.Clamp01((clearRevealTimer - clearCountDelay) / clearCountTime) : 1f;
        SetClearCount(1f - (1f - p) * (1f - p) * (1f - p));
    }

    /// <summary>결과 숫자를 결과의 amount(0~1)만큼으로 적는다.</summary>
    void SetClearCount(float amount)
    {
        int hits = Mathf.RoundToInt(clearHits * amount);
        int lives = Mathf.RoundToInt(clearLives * amount);
        clearPanel.detail.text = $"맞은 횟수  {hits}        남은 목숨  {lives}\n{RecordNote()}";
    }

    /// <summary>
    /// 클리어 화면의 블럭 CLEAR를 왼쪽 위 블럭부터 하나씩 나타나게 한다.
    /// 블럭마다 크게(Clear Reveal Scale) 나타나 제 크기로 줄어들며 선명해진다.
    /// </summary>
    void UpdateClearReveal(float dt)
    {
        if (clearBlocks.Count == 0 || !IsShown(clearPanel)) return;

        for (int i = 0; i < clearBlocks.Count; i++)
        {
            var block = clearBlocks[i];
            float p = Mathf.Clamp01((clearRevealTimer - i * clearRevealStep) / clearRevealTime);
            float eased = 1f - (1f - p) * (1f - p);   // 처음에 빠르게, 끝에서 천천히
            float scale = p <= 0f ? 0f : Mathf.Lerp(clearRevealScale, 1f, eased);

            block.rect.sizeDelta = Vector2.one * (block.size * scale);
            var image = block.rect.GetComponent<Image>();
            var c = color;
            c.a = p;
            image.color = c;
            if (block.glow != null)
            {
                block.glow.sizeDelta = Vector2.one * (GlowSize(block.size) * scale);
                var glowImage = block.glow.GetComponent<Image>();
                var g = color;
                g.a = logoGlowAlpha * p;
                glowImage.color = g;
            }
        }
    }

    /// <summary>
    /// 마우스가 가까운 로고 블럭일수록 제자리에서 작게 만든다. (가운데에 있으면 Logo Hover Min Scale, 반경 밖이면 원래 크기)
    /// 크기 비율은 부드럽게 따라가지만, 그릴 때는 화면 픽셀에 맞춰 네 변에서 똑같이 1픽셀씩 줄인다.
    /// 그래서 블럭 가운데가 늘 같은 자리에 있고, 크기가 바뀌어도 흔들리지 않는다.
    /// </summary>
    void UpdateLogoHover(float dt)
    {
        if (logoBlocks.Count == 0 || menuPanel == null || !menuPanel.group.gameObject.activeInHierarchy) return;

        var mouse = Mouse.current;
        Vector2 screen = mouse != null ? mouse.position.ReadValue() : new Vector2(-99999f, -99999f);
        float follow = 1f - Mathf.Exp(-logoHoverSpeed * dt);   // 프레임 속도와 상관없이 같은 빠르기로 따라간다.
        foreach (var block in logoBlocks)
        {
            var logo = (RectTransform)block.rect.parent;

            // 이 캔버스(Screen Space Overlay)는 월드 좌표가 곧 화면 픽셀이다.
            float pixelsPerUnit = Mathf.Max(0.0001f, logo.lossyScale.x);
            Vector2 center = logo.TransformPoint(block.home);
            float radius = logoHoverRadius * pixelsPerUnit;

            // 가까울수록 작아진다. 반경 끝에서는 부드럽게 원래 크기로 이어진다.
            float closeness = 1f - Mathf.Clamp01(Vector2.Distance(screen, center) / radius);
            float target = Mathf.Lerp(1f, logoHoverMinScale, closeness * closeness * (3f - 2f * closeness));
            block.scale = Mathf.Lerp(block.scale, target, follow);

            // 원래 블럭을 화면 픽셀 칸에 맞춘다. (왼쪽 아래 모서리가 픽셀 경계에 오게)
            int fullPixels = Mathf.Max(1, Mathf.RoundToInt(block.size * pixelsPerUnit));
            float left = Mathf.Round(center.x - fullPixels * 0.5f);
            float bottom = Mathf.Round(center.y - fullPixels * 0.5f);
            Vector2 snappedCenter = new Vector2(left, bottom) + Vector2.one * (fullPixels * 0.5f);

            // 네 변에서 똑같이 몇 픽셀씩 줄일지. 크기는 늘 2픽셀씩 바뀌므로 가운데가 움직이지 않는다.
            int shrink = Mathf.Clamp(Mathf.RoundToInt((1f - block.scale) * fullPixels * 0.5f), 0, (fullPixels - 1) / 2);
            float size = (fullPixels - shrink * 2) / pixelsPerUnit;

            block.rect.localScale = Vector3.one;
            block.rect.sizeDelta = new Vector2(size, size);
            block.rect.anchoredPosition = block.home + (snappedCenter - center) / pixelsPerUnit;

            // 빛도 블럭과 같이 작아진다. (빛은 흐릿해서 픽셀에 맞추지 않는다)
            if (block.glow != null) block.glow.sizeDelta = Vector2.one * GlowSize(size);
        }
    }

    /// <summary>블럭 크기에 맞춘 빛 그림 크기. 블럭 양쪽으로 번짐만큼 더 크다.</summary>
    float GlowSize(float blockSize) => blockSize * (1f + logoGlowSpread * 2f);

    Sprite logoGlowSprite;   // 블럭 뒤에 깔 빛 그림 (한 번 만들어 모든 블럭이 같이 쓴다)

    /// <summary>
    /// 블럭 뒤에 깔 빛 그림. 가운데 정사각형은 진하고, 바깥으로 갈수록 부드럽게 옅어진다.
    /// 그림 한 변을 (1 + 2 x 번짐)으로 보고, 가운데 1만큼이 블럭 자리다. 한 번만 만들어 돌려쓴다.
    /// </summary>
    Sprite LogoGlowSprite()
    {
        if (logoGlowSprite != null) return logoGlowSprite;

        const int Size = 64;
        float inner = 0.5f / (1f + logoGlowSpread * 2f);   // 그림 가운데에서 블럭 가장자리까지 (그림 한 변 대비)
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                // 블럭 사각형 바깥으로 얼마나 떨어졌는지 (0 = 블럭 가장자리, 1 = 그림 끝)
                float dx = Mathf.Max(0f, Mathf.Abs((x + 0.5f) / Size - 0.5f) - inner);
                float dy = Mathf.Max(0f, Mathf.Abs((y + 0.5f) / Size - 0.5f) - inner);
                float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Max(0.0001f, 0.5f - inner));
                float alpha = (1f - t) * (1f - t);   // 바깥으로 갈수록 부드럽게 옅어진다.
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        logoGlowSprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        return logoGlowSprite;
    }

    /// <summary>메뉴에 보일 곡 이름: 레벨의 title, 없으면 파일 이름</summary>
    static string LevelTitle(TextAsset level)
    {
        if (level == null) return "(비어 있음)";
        var data = LevelData.FromJson(level.text, out _);
        return data != null && !string.IsNullOrWhiteSpace(data.title) ? data.title : level.name;
    }
}
