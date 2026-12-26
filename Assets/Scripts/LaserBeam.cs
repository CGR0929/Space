using UnityEngine;

/// <summary>
/// 필살기 레이저: 잠깐 나타났다 사라지며 닿은 적을 모두 처치한다. 보스에게는 정해진 피해만 준다.
/// </summary>
public class LaserBeam : MonoBehaviour
{
    public float duration = 0.5f;
    public float warmup = 0.12f;
    public float cooldown = 0.18f;
    [Tooltip("일반 적에게 주는 피해 (사실상 즉사)")]
    public int damage = 999;
    [Tooltip("보스에게 주는 피해")]
    public int bossDamage = 12;
    public bool scaleEase = true;
    public float scaleInMin = 0.85f;
    public float scaleOutMax = 1.05f;
    public AnimationCurve alphaIn = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    public AnimationCurve alphaOut = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    private float time;
    private SpriteRenderer[] renderers;
    private Vector3 initialScale;

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        initialScale = transform.localScale;
    }

    private void Update()
    {
        time += Time.deltaTime;
        float alpha = 1f;

        if (time <= warmup)
        {
            float t = Mathf.Clamp01(time / warmup);
            alpha = alphaIn.Evaluate(t);
            if (scaleEase)
                transform.localScale = Vector3.Lerp(initialScale * scaleInMin, initialScale, Mathf.SmoothStep(0f, 1f, t));
        }
        else if (time >= duration - cooldown)
        {
            float t = Mathf.Clamp01((time - (duration - cooldown)) / cooldown);
            alpha = alphaOut.Evaluate(t);
            if (scaleEase)
                transform.localScale = Vector3.Lerp(initialScale, initialScale * scaleOutMax, Mathf.SmoothStep(0f, 1f, t));
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Color c = renderers[i].color;
            c.a = alpha;
            renderers[i].color = c;
        }

        if (time >= duration) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Boss boss))
        {
            boss.TakeDamage(bossDamage);
            return;
        }

        if (other.CompareTag("Enemy") && other.TryGetComponent(out IDamageable target))
            target.TakeDamage(damage);
    }
}
