using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

/// <summary>
/// 온라인 순위표와 주고받기 (서버 코드는 저장소의 Server/api/scores.py).
/// 점수는 먼저 이 기기에 적어 두고 보낸다. 인터넷이 끊겨 못 보낸 점수는 다음에 순위표를 열거나 게임이 끝날 때 다시 보낸다.
/// 연습 모드의 점수는 올리지 않고, 아이디 없이 한 게임의 점수는 끝난 뒤 순위표에서 아이디를 만들면 올린다.
/// </summary>
public class RankingService : MonoBehaviour
{
    private const string ServerUrl = "https://spaceweb-kappa.vercel.app/api/scores";
    private const int Timeout = 10;

    /// <summary>한 사람의 기록</summary>
    [Serializable]
    public class Entry
    {
        public string id;
        public int score;
        /// <summary>도달한 곳 (1~3 라운드, 4 보스, 5 클리어)</summary>
        public int stage;
        /// <summary>클리어 등급 S~D (클리어했을 때만)</summary>
        public string grade;
        /// <summary>순위 (0이면 기록 없음)</summary>
        public int place;
    }

    [Serializable]
    public class Board
    {
        public string level;
        public Entry[] top;
        public Entry me;
        public int total;

        public bool HasMe => me != null && me.place > 0;
    }

    [Serializable]
    private class Pending
    {
        public string id;
        public string level;
        public int score;
        public int stage;
        public string grade;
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
    // 아이디 없이 끝낸 마지막 게임 (난이도마다)
    private static readonly Dictionary<DifficultyLevel, Pending> unnamed = new Dictionary<DifficultyLevel, Pending>();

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

    private static string Key(DifficultyLevel level) => level.ToString().ToLowerInvariant();
    private static string PendingKey(DifficultyLevel level) => "RankPending_" + level;

    // ───────────── 점수 올리기 ─────────────

    /// <summary>이번 게임의 점수를 올림 (게임 오버·클리어·메뉴로 나갈 때). done에는 내 순위가 온다</summary>
    public static void SubmitRun(bool cleared, Action<Result, Board> done = null)
    {
        if (Practice.Active || ScoreKeeper.Score <= 0) return;

        DifficultyLevel level = Difficulty.Current;
        var run = new Pending
        {
            id = PlayerId.Current, level = Key(level), score = ScoreKeeper.Score,
            stage = cleared ? 5 : StageNumber(SceneManager.GetActiveScene().name), grade = cleared ? ScoreKeeper.Rank : "",
        };
        if (!PlayerId.HasId)
        {
            unnamed[level] = run;
            return;
        }
        Keep(level, run);
        Instance.StartCoroutine(Send(level, done));
    }

    /// <summary>보낼 점수로 적어 둠 (이미 적힌 같은 사람의 점수가 더 높으면 그대로)</summary>
    private static void Keep(DifficultyLevel level, Pending run)
    {
        Pending waiting = LoadPending(level);
        if (waiting == null || waiting.id != run.id || waiting.score < run.score)
        {
            PlayerPrefs.SetString(PendingKey(level), JsonUtility.ToJson(run));
            PlayerPrefs.Save();
        }
    }

    private static int StageNumber(string scene) => scene switch
    {
        "Stage1" => 1,
        "Stage2" => 2,
        "Stage3" => 3,
        "BossStage" => 4,
        _ => 0,
    };

    private static Pending LoadPending(DifficultyLevel level)
    {
        string json = PlayerPrefs.GetString(PendingKey(level), "");
        if (json == "") return null;
        try { return JsonUtility.FromJson<Pending>(json); }
        catch (ArgumentException) { return null; }
    }

    /// <summary>적어 둔 점수가 있으면 보냄. 받았거나 받을 수 없는 점수면 지우고, 연결이 안 되면 남겨 둠</summary>
    private static IEnumerator Send(DifficultyLevel level, Action<Result, Board> done)
    {
        string json = PlayerPrefs.GetString(PendingKey(level), "");
        if (json == "") yield break;

        Result result = Result.Offline;
        string reply = null;
        yield return Request(json, "", (r, text) => { result = r; reply = text; });

        // 보내는 사이에 더 높은 점수가 적혔으면 그건 지우지 않음
        if ((result == Result.Ok || result == Result.Refused) && PlayerPrefs.GetString(PendingKey(level), "") == json)
        {
            PlayerPrefs.DeleteKey(PendingKey(level));
            PlayerPrefs.Save();
        }
        done?.Invoke(result, result == Result.Ok ? JsonUtility.FromJson<Board>(reply) : null);
    }

    // ───────────── 읽기 ─────────────

    /// <summary>난이도의 순위표를 가져옴 (못 보낸 점수가 있으면 먼저 보냄)</summary>
    public static void Fetch(DifficultyLevel level, Action<Result, Board> done) => Instance.StartCoroutine(FetchRoutine(level, done));

    private static IEnumerator FetchRoutine(DifficultyLevel level, Action<Result, Board> done)
    {
        if (PlayerId.HasId && unnamed.Remove(level, out Pending run))
        {
            run.id = PlayerId.Current;
            Keep(level, run);
        }
        yield return Send(level, null);

        string query = "?level=" + Key(level) + (PlayerId.HasId ? "&id=" + PlayerId.Current : "");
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
        unnamed.Clear();
    }
}
