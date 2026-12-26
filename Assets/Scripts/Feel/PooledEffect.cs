using UnityEngine;

/// <summary>
/// 파티클 효과: 꺼내질 때 재생하고, 다 끝나면 풀로 돌아간다.
/// </summary>
public class PooledEffect : MonoBehaviour
{
    [Tooltip("이 시간이 지나면 풀로 반환 (초)")]
    public float lifetime = 1f;

    private ParticleSystem[] systems;
    private ParticleSystem.MinMaxGradient[] baseColors;
    private Vector3 baseScale;
    private float despawnTime;

    private void Awake()
    {
        systems = GetComponentsInChildren<ParticleSystem>(true);
        baseColors = new ParticleSystem.MinMaxGradient[systems.Length];
        for (int i = 0; i < systems.Length; i++) baseColors[i] = systems[i].main.startColor;
        baseScale = transform.localScale;
    }

    /// <summary>크기 배율과 (선택) 색을 정해 재생</summary>
    public void Play(float scale, Color? color)
    {
        transform.localScale = baseScale * scale;
        for (int i = 0; i < systems.Length; i++)
        {
            ParticleSystem ps = systems[i];
            if (color.HasValue)
            {
                var main = ps.main;
                main.startColor = color.Value;
            }
            ps.Clear(true);
            ps.Play(true);
        }
        despawnTime = Time.time + lifetime;
    }

    private void OnDisable()
    {
        // 다음에 꺼낼 때를 위해 원래 색으로
        if (systems == null) return;
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            main.startColor = baseColors[i];
        }
    }

    private void Update()
    {
        if (Time.time >= despawnTime) Pool.Despawn(gameObject);
    }
}
