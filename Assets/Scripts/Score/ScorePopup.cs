using TMPro;
using UnityEngine;

/// <summary>적을 잡은 자리에서 떠오르며 사라지는 점수 (Resources/FX/ScorePopup, 풀에서 재사용)</summary>
[RequireComponent(typeof(TextMeshPro))]
public class ScorePopup : MonoBehaviour
{
    public float duration = 0.7f;
    [Tooltip("떠오르는 높이 (월드 단위)")]
    public float rise = 0.7f;
    [Tooltip("배율(×1~×4)에 따른 색")]
    public Color[] colors =
    {
        new Color(1f, 1f, 1f), new Color(1f, 0.95f, 0.5f), new Color(1f, 0.8f, 0.3f), new Color(0.6f, 0.95f, 1f),
    };

    private static GameObject prefab;

    private TextMeshPro label;
    private Vector3 origin;
    private float time;
    private float size;
    private float life;

    private static GameObject Prefab => prefab != null ? prefab : prefab = Resources.Load<GameObject>("FX/ScorePopup");

    public static void Prewarm(int count) => Pool.Prewarm(Prefab, count);

    public static void Show(Vector3 position, int value, int multiplier)
    {
        if (Prefab == null) return;
        // 화면 가장자리에서도 잘리지 않게
        Vector2 p = Playfield.Clamp(position + Vector3.up * 0.35f, new Vector2(0.7f, 0.6f));
        GameObject go = Pool.Spawn(prefab, new Vector3(p.x, p.y, prefab.transform.position.z), Quaternion.identity);
        if (go != null && go.TryGetComponent(out ScorePopup popup)) popup.Play(value, multiplier);
    }

    /// <summary>점수 대신 짧은 글을 띄움 (총 강화가 풀렸을 때 등). 점수보다 조금 오래 보임</summary>
    public static void ShowText(Vector3 position, string text, Color color, float size = 1.15f)
    {
        if (Prefab == null) return;
        Vector2 p = Playfield.Clamp(position + Vector3.up * 0.35f, new Vector2(1.5f, 0.6f));
        GameObject go = Pool.Spawn(prefab, new Vector3(p.x, p.y, prefab.transform.position.z), Quaternion.identity);
        if (go == null || !go.TryGetComponent(out ScorePopup popup)) return;
        popup.Begin(size, popup.duration * 1.7f);
        popup.label.SetText(text);
        popup.label.color = color;
        popup.Apply();
    }

    private void Awake() => label = GetComponent<TextMeshPro>();

    private void Begin(float scale, float seconds)
    {
        origin = transform.position;
        time = 0f;
        size = scale;
        life = seconds;
    }

    private void Play(int value, int multiplier)
    {
        Begin(value >= 1000 ? 1.7f : 1f + 0.12f * (multiplier - 1), duration);
        label.SetText("{0}", value);
        label.color = colors[Mathf.Clamp(multiplier - 1, 0, colors.Length - 1)];
        Apply();
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= life)
        {
            Pool.Despawn(gameObject);
            return;
        }
        Apply();
    }

    private void Apply()
    {
        float t = time / life;
        transform.position = origin + Vector3.up * (rise * Ease.OutCubic(t));
        transform.localScale = Vector3.one * (size * Ease.OutBack(Mathf.Clamp01(t * 4f)));
        label.alpha = 1f - Ease.InCubic(Mathf.Clamp01(t * 1.6f - 0.6f));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => prefab = null;
}
