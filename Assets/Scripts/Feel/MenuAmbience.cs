using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴의 살아 있는 배경: 별이 반짝이고, 가끔 별똥별이 지나가고, 로고가 천천히 숨 쉬듯 커졌다 작아진다.
/// 배경 그림 바로 위(버튼과 로고 아래)에 놓인 빈 영역에 붙는다.
/// </summary>
public class MenuAmbience : MonoBehaviour
{
    public RectTransform logo;
    public Sprite twinkle, meteor;

    private const int StarCount = 26;
    private const float MeteorTime = 0.95f;

    private RectTransform area;
    private Image[] stars;
    private float[] starAge, starLife, starSize;
    private Image streak;
    private float streakAge = -1f, streakWait = 1.5f;
    private Vector2 streakFrom, streakTo;
    private Vector3 logoScale = Vector3.one, applied = Vector3.one;

    private void Start()
    {
        area = (RectTransform)transform;
        if (logo != null) logoScale = applied = logo.localScale;
        stars = new Image[StarCount];
        starAge = new float[StarCount];
        starLife = new float[StarCount];
        starSize = new float[StarCount];
        for (int i = 0; i < StarCount; i++)
        {
            stars[i] = Make("Twinkle", twinkle);
            Place(i);
            starAge[i] = Random.value * starLife[i];
        }
        streak = Make("Meteor", meteor);
        streak.rectTransform.sizeDelta = new Vector2(352f, 208f);
        streak.color = Color.clear;
    }

    private Image Make(string name, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)) { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private void Place(int i)
    {
        Rect rect = area.rect;
        stars[i].rectTransform.anchoredPosition = new Vector2(Random.Range(rect.xMin, rect.xMax), Random.Range(rect.yMin, rect.yMax));
        starAge[i] = 0f;
        starLife[i] = Random.Range(1.6f, 4.2f);
        starSize[i] = Random.Range(22f, 64f);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < StarCount; i++)
        {
            starAge[i] += dt;
            if (starAge[i] >= starLife[i]) Place(i);
            float glow = Mathf.Sin(starAge[i] / starLife[i] * Mathf.PI);
            stars[i].color = new Color(1f, 1f, 1f, glow * glow * 0.85f);
            stars[i].rectTransform.sizeDelta = Vector2.one * (starSize[i] * (0.6f + 0.4f * glow));
        }

        if (streakAge < 0f)
        {
            streakWait -= dt;
            if (streakWait <= 0f) Launch();
        }
        else
        {
            streakAge += dt;
            float t = streakAge / MeteorTime;
            streak.rectTransform.anchoredPosition = Vector2.LerpUnclamped(streakFrom, streakTo, t);
            streak.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(t * 6f, (1f - t) * 3f)));
            if (t >= 1f)
            {
                streakAge = -1f;
                streakWait = Random.Range(2.5f, 6f);
                streak.color = Color.clear;
            }
        }

        if (logo != null)
        {
            // 화면 배치(가로·세로 전환)가 로고 크기를 바꿨으면 그 크기를 기준으로 삼음
            if (logo.localScale != applied) logoScale = logo.localScale;
            applied = logoScale * (1f + 0.018f * Mathf.Sin(Time.unscaledTime * 1.6f));
            logo.localScale = applied;
        }
    }

    /// <summary>오른쪽 위에서 왼쪽 아래로 (그림의 꼬리 방향과 같게)</summary>
    private void Launch()
    {
        Rect rect = area.rect;
        streakFrom = new Vector2(Random.Range(rect.xMin + rect.width * 0.25f, rect.xMax), Random.Range(rect.center.y, rect.yMax));
        float length = Random.Range(520f, 900f);
        streakTo = streakFrom + new Vector2(-1f, -0.55f).normalized * length;
        streakAge = 0f;
    }
}
