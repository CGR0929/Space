using UnityEngine;

/// <summary>
/// 필살기 레이저: 기체를 따라 위로 뻗어 닿는 적을 모두 처치하고, 경로의 적 총알을 지운다.
/// 보스에게는 정해진 피해만 준다.
/// </summary>
public class LaserBeam : MonoBehaviour
{
    public float duration = 0.9f;
    public float warmup = 0.1f;
    public float cooldown = 0.3f;
    [Tooltip("일반 적에게 주는 피해 (사실상 즉사)")]
    public int damage = 999;
    [Tooltip("보스에게 주는 피해")]
    public int bossDamage = 12;
    public bool scaleEase = true;
    public float scaleInMin = 0.85f;
    public float scaleOutMax = 1.05f;
    public AnimationCurve alphaIn = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    public AnimationCurve alphaOut = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("따라가기·탄 지우기")]
    [Tooltip("레이저가 따라갈 발사 위치 (PlayerShooting이 설정)")]
    public Transform follow;
    [Tooltip("적 총알을 지우는 폭의 절반 (월드 단위)")]
    public float bulletClearHalfWidth = 0.8f;

    private float time;
    private SpriteRenderer[] renderers;
    private Vector3 initialScale;
    private float followOffsetY;

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        initialScale = transform.localScale;
    }

    private void Start()
    {
        if (follow != null) followOffsetY = transform.position.y - follow.position.y;
        ScreenFlash.Flash(new Color(1f, 0.85f, 0.45f), 0.22f, 0.25f);
        CameraShake.Add(0.35f);
    }

    private void Update()
    {
        time += Time.deltaTime;
        float alpha = 1f;
        Vector3 scale = initialScale;

        if (time <= warmup)
        {
            float t = Mathf.Clamp01(time / warmup);
            alpha = alphaIn.Evaluate(t);
            if (scaleEase) scale = Vector3.Lerp(initialScale * scaleInMin, initialScale, Mathf.SmoothStep(0f, 1f, t));
        }
        else if (time >= duration - cooldown)
        {
            float t = Mathf.Clamp01((time - (duration - cooldown)) / cooldown);
            alpha = alphaOut.Evaluate(t);
            if (scaleEase) scale = Vector3.Lerp(initialScale, initialScale * scaleOutMax, Mathf.SmoothStep(0f, 1f, t));
        }
        else
        {
            // 유지되는 동안 굵기가 살짝 떨려 에너지가 흐르는 느낌
            scale.y *= 1f + 0.06f * Mathf.Sin(time * 45f);
            CameraShake.Add(0.5f * Time.deltaTime);
        }
        transform.localScale = scale;

        for (int i = 0; i < renderers.Length; i++)
        {
            Color c = renderers[i].color;
            c.a = alpha;
            renderers[i].color = c;
        }

        if (alpha > 0.4f && follow != null)
            EnemyBulletController2D.DespawnInStrip(follow.position.x, bulletClearHalfWidth, follow.position.y - 0.3f);

        if (time >= duration) Destroy(gameObject);
    }

    private void LateUpdate()
    {
        // 기체가 움직인 뒤에 따라가야 한 프레임 늦지 않음
        if (follow == null || !follow.gameObject.activeInHierarchy) return;
        Vector3 p = follow.position;
        transform.position = new Vector3(p.x, p.y + followOffsetY, transform.position.z);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Boss boss))
        {
            boss.TakeDamage(bossDamage);
            Effects.Impact(other.ClosestPoint(transform.position), new Color(1f, 0.85f, 0.4f));
            return;
        }

        if (other.CompareTag("Enemy") && other.TryGetComponent(out IDamageable target))
            target.TakeDamage(damage);
    }
}
