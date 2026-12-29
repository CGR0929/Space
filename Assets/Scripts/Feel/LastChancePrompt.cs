using UnityEngine;

/// <summary>
/// 맞은 직후 필살기로 하트를 지킬 수 있는 짧은 틈(PlayerHealth.IsHitPending)에, 지금 눌러야 할 것을 기체 옆에 띄운다.
/// 키보드는 SPACE!, 패드는 A!, 터치는 번개 버튼. 쓰면 커지며 사라지고, 놓치면 회색으로 떨어지며 사라진다.
/// (Resources/FX/LastChance 프리팹, 씬마다 하나)
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class LastChancePrompt : MonoBehaviour
{
    public Sprite keyboard;
    public Sprite gamepad;
    public Sprite touch;
    [Tooltip("기체 중심과 그림 가장자리 사이의 거리 (월드 단위)")]
    public float gap = 0.62f;
    public float size = 0.8f;
    [Tooltip("틈이 끝난 뒤 사라지는 데 걸리는 시간 (초)")]
    public float fadeTime = 0.3f;

    private static LastChancePrompt instance;
    private static readonly Color Missed = new Color(0.5f, 0.52f, 0.6f);

    private SpriteRenderer picture;
    private PlayerHealth owner;
    private float time;
    private bool ended, saved;

    private void Awake()
    {
        picture = GetComponent<SpriteRenderer>();
        gameObject.SetActive(false);
    }

    /// <summary>처음 맞는 순간에 멈칫하지 않도록 미리 만들어 둠</summary>
    public static void Prewarm()
    {
        if (instance != null) return;
        LastChancePrompt prefab = Resources.Load<LastChancePrompt>("FX/LastChance");
        if (prefab != null) instance = Instantiate(prefab);
    }

    public static void Show(PlayerHealth player)
    {
        Prewarm();
        if (instance == null) return;
        instance.owner = player;
        instance.time = 0f;
        instance.ended = instance.saved = false;
        instance.picture.sprite = TouchControls.Active ? instance.touch : GameInput.UsingGamepad ? instance.gamepad : instance.keyboard;
        instance.gameObject.SetActive(true);
        instance.LateUpdate();
    }

    private void LateUpdate()
    {
        if (!ended && (owner == null || !owner.IsHitPending))
        {
            ended = true;
            saved = owner != null && owner.TryGetComponent(out PlayerShooting shooting) && shooting.IsLaserFiring;
            time = 0f;
        }

        if (!ended)
        {
            Follow(owner.transform.position);
            // 크게 나타나 제자리로 줄어든 뒤 빠르게 두근거림
            float pop = Mathf.Lerp(1.6f, 1f, Ease.OutCubic(Mathf.Clamp01(time / 0.08f)));
            transform.localScale = Vector3.one * (size * pop * (1f + 0.06f * Mathf.Sin(time * 45f)));
            picture.color = Color.white;
            time += Time.deltaTime;
            return;
        }

        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / fadeTime);
        Color c = saved ? Color.white : Missed;
        c.a = 1f - Ease.InQuad(t);
        picture.color = c;
        if (saved) transform.localScale = Vector3.one * (size * Mathf.Lerp(1f, 1.45f, Ease.OutCubic(t)));
        else transform.position += Vector3.down * (0.8f * Time.deltaTime);
        if (t >= 1f) gameObject.SetActive(false);
    }

    /// <summary>기체 옆, 플레이 영역에서 자리가 넓은 쪽에 놓음</summary>
    private void Follow(Vector3 ship)
    {
        float half = picture.sprite.bounds.extents.x * size;
        float side = ship.x > Playfield.Bounds.center.x ? -1f : 1f;
        transform.position = new Vector3(ship.x + side * (gap + half), ship.y, transform.position.z);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
