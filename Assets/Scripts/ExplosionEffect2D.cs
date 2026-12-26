using UnityEngine;

/// <summary>
/// 폭발 스프라이트: 커지면서 투명해지다가 사라진다. 오브젝트 풀로 재사용된다.
/// </summary>
public class ExplosionEffect2D : MonoBehaviour
{
    public float duration = 0.6f;
    public AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    public bool scaleEase = true;
    public float scaleMultiplier = 1.1f;

    private float time;
    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private Vector3 initialScale;
    private bool initialized;
    private float sizeMultiplier = 1f;

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
        initialScale = transform.localScale;
        initialized = true;
    }

    private void OnEnable()
    {
        if (!initialized) return;
        time = 0f;
        sizeMultiplier = 1f;
        transform.localScale = initialScale;
        Apply(0f);
    }

    private void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration);
        Apply(t);

        if (time >= duration) Pool.Despawn(gameObject);
    }

    /// <summary>이번 폭발의 크기 배율 (풀에서 꺼낸 직후 호출)</summary>
    public void SetSizeMultiplier(float multiplier)
    {
        sizeMultiplier = multiplier;
        Apply(Mathf.Clamp01(time / duration));
    }

    private void Apply(float t)
    {
        float a = alphaCurve.Evaluate(t);
        for (int i = 0; i < renderers.Length; i++)
        {
            Color c = baseColors[i];
            c.a *= a;
            renderers[i].color = c;
        }

        if (scaleEase)
            transform.localScale = Vector3.Lerp(initialScale, initialScale * scaleMultiplier, Mathf.SmoothStep(0f, 1f, t)) * sizeMultiplier;
        else
            transform.localScale = initialScale * sizeMultiplier;
    }
}
