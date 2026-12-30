using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 순위표 화면: 무한 모드의 상위 10명과 내 순위 (점수가 같으면 플레이 시간이 짧은 사람이 위). 메인 메뉴와 무한 모드 결과 화면에서 연다.
/// 10위 밖이면 맨 아랫줄에 내 순위를 따로 보여 준다.
/// </summary>
public class RankingScreen : OverlayScreen
{
    [Tooltip("1~10위")]
    public RankRow[] rows;
    [Tooltip("10위 밖일 때 내 줄")]
    public RankRow myRow;
    public TMP_Text idText;
    [Tooltip("이 기기의 최고 점수, 웨이브와 플레이 시간")]
    public TMP_Text bestText;
    public TMP_Text bestWaveText;
    public Button changeIdButton;
    public Button backButton;

    [Header("안내 글 (그림)")]
    public Image message;
    public Sprite loadingSprite;
    public Sprite emptySprite;
    public Sprite notReadySprite;
    public Sprite offlineSprite;

    /// <summary>지금 열려 있는 순위표 (없으면 null)</summary>
    public static RankingScreen Current { get; private set; }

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
        changeIdButton.onClick.AddListener(() => IdEntry.Open(canSkip: false, Load));
        backButton.onClick.AddListener(Close);
        Playfield.LayoutChanged += FitMessage;
    }

    private void Start() => Load();

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Playfield.LayoutChanged -= FitMessage;
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (OnTop && GameInput.BackPressed) Close();
    }

    public void Load()
    {
        Shown = null;
        idText.text = PlayerId.HasId ? PlayerId.Current : "-";
        int best = ScoreKeeper.BestEndless;
        bestText.text = best > 0 ? best.ToString() : "-";
        int time = ScoreKeeper.BestEndlessTime;
        bestWaveText.text = best <= 0 ? "" : "WAVE " + Endless.BestWave + (time > 0 ? "\n<color=#9ECCF2>" + PlayTime.Text(time) + "</color>" : "");
        foreach (RankRow row in rows) row.Clear();
        myRow.Clear();
        Say(loadingSprite);

        // 아이디를 바꿔 다시 불러오면 늦게 온 이전 답은 버림
        int mine = ++request;
        RankingService.Fetch((result, board) =>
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
        FitMessage();
    }

    /// <summary>폰을 세로로 들었을 때는 글을 더 크게 (돌릴 때마다 다시 맞춤)</summary>
    private void FitMessage()
    {
        if (message.sprite != null) message.rectTransform.sizeDelta = message.sprite.rect.size * (Playfield.IsPortrait ? 1.5f : 1f);
    }
}
