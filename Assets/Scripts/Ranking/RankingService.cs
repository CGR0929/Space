using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 온라인 순위표와 주고받기 (서버 코드는 저장소의 Server/api/endless.py).
/// 조작한 기록을 막기 위해 판을 시작할 때 서버에서 번호표를 받고, 웨이브를 넘길 때마다 진행을 알리고, 끝나면 그 번호표로 올린다.
/// 보내는 내용에는 모두 서명한다 (RankingKey). 번호표를 못 받은 판(시작할 때 인터넷이 없던 판)은 순위표에 올릴 수 없다.
/// 점수는 먼저 이 기기에 적어 두고 보낸다. 끝날 때 인터넷이 끊겨 못 보낸 점수는 다음에 순위표를 열거나 게임이 끝날 때 다시 보낸다.
/// 점수가 같으면 플레이 시간이 짧은 쪽이 위다.
/// 무한 모드의 점수만 올린다. 아이디 없이 한 게임의 점수는 끝난 뒤 순위표에서 아이디를 만들면 올린다.
/// </summary>
public class RankingService : MonoBehaviour
{
    private const string ServerUrl = "https://spaceweb-kappa.vercel.app/api/endless";
    private const int Timeout = 10;

    /// <summary>한 사람의 기록</summary>
    [Serializable]
    public class Entry
    {
        public string id;
        public int score;
        /// <summary>도달한 웨이브</summary>
        public int wave;
        /// <summary>플레이 시간 (초, 0이면 모름)</summary>
        public int time;
        /// <summary>순위 (0이면 기록 없음)</summary>
        public int place;
        /// <summary>내 줄인지 (욕설 아이디는 가려져 오므로 아이디로는 알 수 없음)</summary>
        public bool mine;
    }

    [Serializable]
    public class Board
    {
        public Entry[] top;
        public Entry me;
        public int total;

        public bool HasMe => me != null && me.place > 0;
    }

    /// <summary>서버에 알리는 내용</summary>
    [Serializable]
    private class Report
    {
        public string op;
        public int season = Endless.SeasonNumber;
        public string run = "";
        /// <summary>몇 번째로 알리는지 (예전 것을 다시 보내 속이지 못하게)</summary>
        public int n;
        public string id = "";
        public int wave, score, kills, hits, healed;
        /// <summary>번호표를 받은 뒤 이 기기의 시계로 지난 시간 (1/1000초)</summary>
        public int clock;
        /// <summary>실제로 싸운 시간 (1/1000초)</summary>
        public int played;
        /// <summary>FairPlay가 찾은 문제</summary>
        public string flag = "";
    }

    /// <summary>서명한 봉투: d는 Report를 적은 글, s는 그 서명</summary>
    [Serializable]
    private class Envelope
    {
        public string d, s;
        public static string Of(Report r)
        {
            string text = JsonUtility.ToJson(r);
            return JsonUtility.ToJson(new Envelope { d = text, s = RankingKey.Sign(text) });
        }
    }

    /// <summary>이 기기에 적어 둔, 아직 못 보낸 기록. 봉투째 적으므로 고치면 서명이 맞지 않는다</summary>
    [Serializable]
    private class Pending
    {
        public string id;
        public int score, played;
        public string body;

        /// <summary>점수가 더 높거나, 같은 점수를 더 빨리 냈는지</summary>
        public static bool Better(int score, int played, int otherScore, int otherPlayed) =>
            score > otherScore || score == otherScore && played < otherPlayed;
    }

    [Serializable]
    private class StartReply
    {
        public string run;
    }

    /// <summary>한 판의 번호표</summary>
    private class Ticket
    {
        public string run;
        public int n;
        public double since;
        public bool busy, again;
    }

    [Serializable]
    private class CheckReply
    {
        public string id;
        public bool taken;
    }

    public enum Result
    {
        Ok,
        /// <summary>서버는 있지만 순위 저장소가 아직 연결되지 않음</summary>
        NotReady,
        /// <summary>인터넷이 없거나 서버가 응답하지 않음</summary>
        Offline,
        /// <summary>서버가 받지 않은 값</summary>
        Refused,
        /// <summary>시작할 때 연결이 안 돼 번호표를 못 받은 판</summary>
        NoTicket,
    }

    /// <summary>순위표 주소. 테스트에서 바꾸며, 비우면 접속하지 않는다</summary>
    public static string Url
    {
        get => url ??= DefaultUrl();
        set => url = value;
    }
    private static string url;

    private static RankingService instance;
    private const string PendingKey = "RankPending_Endless" + Endless.Season;
    // 아이디 없이 끝낸 게임 중 가장 높은 점수
    private static Report unnamed;
    private static Ticket ticket;
    // 번호표는 이 웨이브까지만 받을 수 있음 (서버의 LATE_START)
    private const int LateStart = 3;

    private static RankingService Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new GameObject("RankingService").AddComponent<RankingService>();
                DontDestroyOnLoad(instance.gameObject);
            }
            return instance;
        }
    }

    private static string DefaultUrl()
    {
        // 자동 테스트가 실제 순위표에 점수를 올리지 않게
        if (Application.isBatchMode) return Environment.GetEnvironmentVariable("RANKING_URL") ?? "";
        // 이 PC에서 띄운 웹 빌드는 주소 뒤에 ?ranking=... 을 붙여 시험용 서버로 바꿀 수 있음
        if (Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out Uri page) && page.IsLoopback)
        {
            int at = page.Query.IndexOf("ranking=", StringComparison.Ordinal);
            if (at >= 0) return Uri.UnescapeDataString(page.Query.Substring(at + 8).Split('&')[0]);
        }
        return ServerUrl;
    }

    // ───────────── 한 판의 진행 ─────────────

    /// <summary>무한 모드를 시작함: 서버에서 이 판의 번호표를 받음</summary>
    public static void BeginRun()
    {
        ticket = null;
        if (string.IsNullOrEmpty(Url) || !RankingKey.Ready) return;
        Instance.StartCoroutine(Begin(ticket = new Ticket()));
    }

    private static IEnumerator Begin(Ticket mine)
    {
        while (ticket == mine && Endless.Active && Endless.Wave <= LateStart)
        {
            Result result = Result.Offline;
            string reply = null;
            yield return Request(Envelope.Of(new Report { op = "start", wave = Endless.Wave, played = PlayTime.Milliseconds }), "", (r, text) => { result = r; reply = text; });
            if (result == Result.Ok)
            {
                mine.since = Time.realtimeSinceStartupAsDouble;
                mine.run = JsonUtility.FromJson<StartReply>(reply).run;
                yield break;
            }
            if (result != Result.Offline) yield break;
            yield return new WaitForSecondsRealtime(4f);
        }
    }

    /// <summary>번호표를 받은 판인지</summary>
    public static bool HasTicket => ticket != null && !string.IsNullOrEmpty(ticket.run);

    /// <summary>웨이브를 넘김: 지금까지의 진행을 알림 (앞의 것을 보내는 중이면 끝난 뒤 이어서)</summary>
    public static void Mark()
    {
        if (!HasTicket) return;
        if (ticket.busy) ticket.again = true;
        else Instance.StartCoroutine(SendMark(ticket));
    }

    private static IEnumerator SendMark(Ticket mine)
    {
        mine.busy = true;
        do
        {
            mine.again = false;
            yield return Request(Envelope.Of(Progress("mark")), "", (_, _) => { });
        }
        while (mine.again && ticket == mine);
        mine.busy = false;
    }

    private static Report Progress(string op)
    {
        GameManager game = GameManager.instance;
        PlayerHealth player = game != null ? game.Player : null;
        return new Report
        {
            op = op, run = ticket.run, n = ++ticket.n, id = PlayerId.Current,
            wave = Endless.Wave, score = ScoreKeeper.Score, hits = ScoreKeeper.Hits,
            kills = game != null ? game.KilledEnemies : 0, healed = player != null ? player.Healed : 0,
            clock = (int)((Time.realtimeSinceStartupAsDouble - ticket.since) * 1000), played = PlayTime.Milliseconds, flag = FairPlay.Reason,
        };
    }

    // ───────────── 점수 올리기 ─────────────

    /// <summary>무한 모드였으면 이번 게임의 점수를 올림 (게임 오버, 메뉴로 나갈 때). done에는 내 순위가 온다</summary>
    public static void SubmitRun(Action<Result, Board> done = null)
    {
        if (!Endless.Active || ScoreKeeper.Score <= 0 && !FairPlay.Flagged) return;
        if (!HasTicket)
        {
            done?.Invoke(Result.NoTicket, null);
            return;
        }
        Report run = Progress("end");
        ticket = null;   // 번호표 하나로 한 번만
        if (!PlayerId.HasId)
        {
            if (unnamed == null || Pending.Better(run.score, run.played, unnamed.score, unnamed.played)) unnamed = run;
            return;
        }
        Keep(run);
        Instance.StartCoroutine(Send(done));
    }

    /// <summary>보낼 점수로 적어 둠 (이미 적힌 같은 사람의 점수가 더 높으면 그대로)</summary>
    private static void Keep(Report report)
    {
        var run = new Pending { id = report.id, score = report.score, played = report.played, body = Envelope.Of(report) };
        Pending waiting = LoadPending();
        if (waiting == null || waiting.id != run.id || Pending.Better(run.score, run.played, waiting.score, waiting.played))
        {
            PlayerPrefs.SetString(PendingKey, JsonUtility.ToJson(run));
            PlayerPrefs.Save();
        }
    }

    private static Pending LoadPending()
    {
        string json = PlayerPrefs.GetString(PendingKey, "");
        if (json == "") return null;
        try { return JsonUtility.FromJson<Pending>(json); }
        catch (ArgumentException) { return null; }
    }

    /// <summary>적어 둔 점수가 있으면 보냄. 받았거나 받을 수 없는 점수면 지우고, 연결이 안 되면 남겨 둠</summary>
    private static IEnumerator Send(Action<Result, Board> done)
    {
        Pending waiting = LoadPending();
        if (waiting == null) yield break;
        string json = PlayerPrefs.GetString(PendingKey, "");

        Result result = Result.Offline;
        string reply = null;
        yield return Request(waiting.body ?? "{}", "", (r, text) => { result = r; reply = text; });

        // 보내는 사이에 더 높은 점수가 적혔으면 그건 지우지 않음
        if ((result == Result.Ok || result == Result.Refused) && PlayerPrefs.GetString(PendingKey, "") == json)
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        }
        done?.Invoke(result, result == Result.Ok ? JsonUtility.FromJson<Board>(reply) : null);
    }

    // ───────────── 읽기 ─────────────

    /// <summary>그 시즌의 순위표를 가져옴 (못 보낸 점수가 있으면 먼저 보냄)</summary>
    public static void Fetch(int season, Action<Result, Board> done) => Instance.StartCoroutine(FetchRoutine(season, done));

    private static IEnumerator FetchRoutine(int season, Action<Result, Board> done)
    {
        if (PlayerId.HasId && unnamed != null)
        {
            unnamed.id = PlayerId.Current;
            Keep(unnamed);
            unnamed = null;
        }
        yield return Send(null);

        string query = "?season=" + season + (PlayerId.HasId ? "&id=" + PlayerId.Current : "");
        yield return Request(null, query, (result, text) =>
        {
            Board board = result == Result.Ok ? JsonUtility.FromJson<Board>(text) : null;
            done(result, board);
        });
    }

    /// <summary>이미 순위표에 있는 아이디인지. 확인하지 못했으면 taken은 false</summary>
    public static void Check(string id, Action<Result, bool> done) =>
        Instance.StartCoroutine(Request(null, "?check=" + id, (result, text) =>
            done(result, result == Result.Ok && JsonUtility.FromJson<CheckReply>(text).taken)));

    private static IEnumerator Request(string body, string query, Action<Result, string> done)
    {
        if (string.IsNullOrEmpty(Url))
        {
            yield return null;
            done(Result.Offline, null);
            yield break;
        }

        using UnityWebRequest request = body == null ? UnityWebRequest.Get(Url + query) : new UnityWebRequest(Url, UnityWebRequest.kHttpVerbPOST);
        if (body != null)
        {
            // text/plain이면 브라우저가 미리 묻는 요청(preflight) 없이 바로 보냄
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "text/plain" };
            request.downloadHandler = new DownloadHandlerBuffer();
        }
        request.timeout = Timeout;
        yield return request.SendWebRequest();

        string text = request.downloadHandler.text;
        if (request.result == UnityWebRequest.Result.Success && text.StartsWith("{")) done(Result.Ok, text);
        else if (request.responseCode == 503) done(Result.NotReady, null);
        else if (request.responseCode == 400 || request.responseCode == 403) done(Result.Refused, null);
        else done(Result.Offline, null);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        url = null;
        instance = null;
        unnamed = null;
        ticket = null;
        // 지난 순위표에 못 보낸 점수는 더 쓰지 않음 (난이도별 순위표, 무한 모드의 지난 시즌)
        foreach (string old in new[] { "Easy", "Normal", "Hard", "Endless", "Endless2" }) PlayerPrefs.DeleteKey("RankPending_" + old);
    }
}
