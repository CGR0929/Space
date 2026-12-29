using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 순위표 화면: 난이도별 상위 10명과 내 순위. 메인 메뉴와 결과 화면에서 연다.
/// 10위 밖이면 맨 아랫줄에 내 순위를 따로 보여 준다.
/// </summary>
public class RankingScreen : OverlayScreen
{
    [Tooltip("난이도 버튼 (EASY, NORMAL, HARD 순서)")]
    public Button[] tabs;
    [Tooltip("1~10위")]
    public RankRow[] rows;
    [Tooltip("10위 밖일 때 내 줄")]
    public RankRow myRow;
    public TMP_Text idText;
    public Button changeIdButton;
    public Button backButton;
    [Tooltip("선택되지 않은 난이도 버튼의 색")]
    public Color dimColor = new Color(0.42f, 0.42f, 0.5f, 1f);

    [Header("안내 글 (그림)")]
    public Image message;
    public Sprite loadingSprite;
    public Sprite emptySprite;
    public Sprite notReadySprite;
    public Sprite offlineSprite;

    /// <summary>지금 열려 있는 순위표 (없으면 null)</summary>
    public static RankingScreen Current { get; private set; }

    public DifficultyLevel Level { get; private set; }
    /// <summary>지금 보여 주는 순위 (불러오는 중이거나 실패했으면 null)</summary>
    public RankingService.Board Shown { get; private set; }

    private int request;

    public static void Open()
    {
        if (Current == null) Show<RankingScreen>("Ranking");
    }

    protected override void Awake()
    {
        base.Awake();
        Current = this;
        for (int i = 0; i < tabs.Length; i++)
        {
            var level = (DifficultyLevel)i;
            tabs[i].onClick.AddListener(() => Load(level));
        }
        changeIdButton.onClick.AddListener(() => IdEntry.Open(canSkip: false, () => Load(Level)));
        backButton.onClick.AddListener(Close);
        if (TryGetComponent(out MenuAutoSelect menu)) menu.firstSelected = tabs[(int)Difficulty.Current];
    }

    private void Start() => Load(Difficulty.Current);

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (OnTop && GameInput.BackPressed) Close();
    }

    public void Load(DifficultyLevel level)
    {
        Level = level;
        Shown = null;
        for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == (int)level ? Color.white : dimColor;
        idText.text = PlayerId.HasId ? PlayerId.Current : "-";
        foreach (RankRow row in rows) row.Clear();
        myRow.Clear();
        Say(loadingSprite);

        // 빨리 바꿔 누르면 늦게 온 이전 난이도의 답은 버림
        int mine = ++request;
        RankingService.Fetch(level, (result, board) =>
        {
            if (this == null || mine != request) return;
            if (result != RankingService.Result.Ok)
            {
                Say(result == RankingService.Result.NotReady ? notReadySprite : offlineSprite);
                return;
            }
            Fill(board);
        });
    }

    private void Fill(RankingService.Board board)
    {
        Shown = board;
        int count = Mathf.Min(rows.Length, board.top != null ? board.top.Length : 0);
        Say(count == 0 ? emptySprite : null);

        bool listed = false;
        for (int i = 0; i < count; i++)
        {
            bool me = PlayerId.HasId && board.top[i].id == PlayerId.Current;
            listed |= me;
            rows[i].Show(board.top[i], me, i * 0.035f);
        }
        if (!listed && board.HasMe) myRow.Show(board.me, true, count * 0.035f);
    }

    private void Say(Sprite sprite)
    {
        message.enabled = sprite != null;
        if (sprite == null) return;
        message.sprite = sprite;
        message.rectTransform.sizeDelta = sprite.rect.size * (Playfield.IsPortrait ? 1.5f : 1f);
    }
}
