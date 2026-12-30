using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 온라인 순위표와 주고받기 (서버 코드는 저장소의 Server/api/endless.py).
/// 점수는 먼저 이 기기에 적어 두고 보낸다. 인터넷이 끊겨 못 보낸 점수는 다음에 순위표를 열거나 게임이 끝날 때 다시 보낸다.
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
        /// <summary>순위 (0이면 기록 없음)</summary>
        public int place;
    }

    [Serializable]
    public class Board
    {
        public Entry[] top;
        public Entry me;
        public int total;

        public bool HasMe => me != null && me.place > 0;
    }

    [Serializable]
    private class Pending
    {
        public string id;
        public int score;
        public int wave;
        public string season = Endless.Season;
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
    private static Pending unnamed;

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

    // ───────────── 점수 올리기 ─────────────

    /// <summary>무한 모드였으면 이번 게임의 점수를 올림 (게임 오버, 메뉴로 나갈 때). done에는 내 순위가 온다</summary>
    public static void SubmitRun(Action<Result, Board> done = null)
    {
        if (!Endless.Active || ScoreKeeper.Score <= 0) return;
        var run = new Pending { id = PlayerId.Current, score = ScoreKeeper.Score, wave = Endless.Wave };
        if (!PlayerId.HasId)
        {
            if (unnamed == null || unnamed.score < run.score) unnamed = run;
            return;
        }
        Keep(run);
        Instance.StartCoroutine(Send(done));
    }

    /// <summary>보낼 점수로 적어 둠 (이미 적힌 같은 사람의 점수가 더 높으면 그대로)</summary>
    private static void Keep(Pending run)
    {
        Pending waiting = LoadPending();
        if (waiting == null || waiting.id != run.id || waiting.score < run.score)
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
        string json = PlayerPrefs.GetString(PendingKey, "");
        if (json == "") yield break;

        Result result = Result.Offline;
        string reply = null;
        yield return Request(json, "", (r, text) => { result = r; reply = text; });

        // 보내는 사이에 더 높은 점수가 적혔으면 그건 지우지 않음
        if ((result == Result.Ok || result == Result.Refused) && PlayerPrefs.GetString(PendingKey, "") == json)
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        }
        done?.Invoke(result, result == Result.Ok ? JsonUtility.FromJson<Board>(reply) : null);
    }

    // ───────────── 읽기 ─────────────

    /// <summary>순위표를 가져옴 (못 보낸 점수가 있으면 먼저 보냄)</summary>
    public static void Fetch(Action<Result, Board> done) => Instance.StartCoroutine(FetchRoutine(done));

    private static IEnumerator FetchRoutine(Action<Result, Board> done)
    {
        if (PlayerId.HasId && unnamed != null)
        {
            unnamed.id = PlayerId.Current;
            Keep(unnamed);
            unnamed = null;
        }
        yield return Send(null);

        string query = "?season=" + Endless.Season + (PlayerId.HasId ? "&id=" + PlayerId.Current : "");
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
        else if (request.responseCode == 400) done(Result.Refused, null);
        else done(Result.Offline, null);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        url = null;
        instance = null;
        unnamed = null;
        // 지난 순위표에 못 보낸 점수는 더 쓰지 않음 (난이도별 순위표, 무한 모드 1시즌)
        foreach (string old in new[] { "Easy", "Normal", "Hard", "Endless" }) PlayerPrefs.DeleteKey("RankPending_" + old);
    }
}
