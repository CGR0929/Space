using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 총알: 앞(transform.right)으로 날아가 적·보스에게 피해를 준다. 오브젝트 풀로 재사용된다.
/// 무기에 따라 적을 따라가거나(turnRate), 꿰뚫거나(pierce), 맞은 자리에서 폭발하고(splash) 파편을 흩뿌린다(fragments).
/// </summary>
public class PlayerBulletController2D : MonoBehaviour
{
    public float speed = 10f;
    [Tooltip("최대 생존 시간 (초). 화면 밖으로 나가면 그 전에 회수됨")]
    public float lifetime = 5f;
    [Tooltip("한 발의 피해 (쏠 때 무기 성능으로 바뀜)")]
    public float damage = 1f;
    [Tooltip("적을 맞혀도 사라지지 않고 꿰뚫고 지나감")]
    public bool pierce;
    [Tooltip("적을 따라 도는 속도 (도/초, 0이면 똑바로 날아감)")]
    public float turnRate;
    [Tooltip("맞은 자리의 불꽃 색")]
    public Color impactColor = new Color(1f, 0.85f, 0.5f);
    [Tooltip("폭발할 때 튀는 파편 (대포 IV 등급)")]
    public GameObject fragmentPrefab;

    private const float SplashDamage = 0.5f;     // 폭발에 휘말린 적이 받는 피해 비율
    private const float FragmentDamage = 0.06f;  // 파편 하나의 피해 비율

    private static readonly List<Collider2D> nearby = new List<Collider2D>();
    private float despawnTime;
    private float splashRadius;
    private Transform target;
    private float nextSearch;
    private Vector3 baseScale;
    private bool piercing;
    // 관통탄이 이미 맞힌 대상 (울퉁불퉁한 보스를 지나며 두 번 맞지 않게)
    private readonly List<Collider2D> pierced = new List<Collider2D>();
    private int fragments;
    private int extraPierce;    // 앞으로 더 꿰뚫을 수 있는 적의 수 (무한 모드의 PIERCE)

    private void Awake() => baseScale = transform.localScale;

    private void OnEnable()
    {
        transform.localScale = baseScale;
        piercing = pierce;
        pierced.Clear();
        fragments = extraPierce = 0;
        despawnTime = Time.time + lifetime;
        splashRadius = 0f;
        target = null;
        nextSearch = 0f;
    }

    /// <summary>무기 성능을 적용. late는 발사 시점부터 이미 지난 시간</summary>
    public void Launch(float shotDamage, float splash, float late = 0f, bool pierceAll = false, float size = 1f, int fragmentCount = 0, int morePierce = 0)
    {
        damage = shotDamage;
        splashRadius = splash;
        piercing = pierce || pierceAll;
        fragments = fragmentCount;
        extraPierce = morePierce;
        transform.localScale = baseScale * size;
        if (late > 0f) transform.position += transform.right * (speed * late);
    }

    private void Update()
    {
        if (turnRate > 0f && pierced.Count == 0) Steer();
        transform.position += transform.right * (speed * Time.deltaTime);
        if (Time.time >= despawnTime || Playfield.IsOutside(transform.position))
            Pool.Despawn(gameObject);
    }

    private void Steer()
    {
        if (target == null && Time.time >= nextSearch)
        {
            target = Enemy.Nearest(transform.position);
            nextSearch = Time.time + 0.1f;
        }
        if (target == null) return;

        Vector2 d = target.position - transform.position;
        // 지나친 적을 되돌아가 쫓지는 않음
        if (d.y < -0.5f) { target = null; return; }
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, 0f, angle), turnRate * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsTarget(other, out IDamageable hit) || pierced.Contains(other)) return;
        bool passes = piercing || extraPierce-- > 0;
        if (passes) pierced.Add(other);

        Arsenal.GunHit(hit, damage, transform.position);
        Effects.Impact(transform.position, impactColor);
        if (splashRadius > 0f) Explode(other);
        if (!passes) Pool.Despawn(gameObject);
    }

    private static bool IsTarget(Collider2D other, out IDamageable target)
    {
        target = null;
        return (other.CompareTag("Enemy") || other.CompareTag("Boss")) && other.TryGetComponent(out target) && target.IsAlive;
    }

    /// <summary>주변 적에게도 피해를 주는 폭발</summary>
    private void Explode(Collider2D direct)
    {
        Vector2 center = transform.position;
        Effects.Shockwave(center, splashRadius * 2.2f, new Color(1f, 0.6f, 0.25f, 0.9f), 0.28f);
        Effects.Glow(center, splashRadius * 1.6f, new Color(1f, 0.65f, 0.3f), 0.16f);
        Effects.Sparks(center, 0.55f);

        Physics2D.OverlapCircle(center, splashRadius, ContactFilter2D.noFilter, nearby);
        foreach (Collider2D c in nearby)
            if (c != direct && IsTarget(c, out IDamageable hit)) Arsenal.Strike(hit, damage * SplashDamage, Abilities.Gun);

        if (fragments <= 0 || fragmentPrefab == null) return;
        float offset = Random.Range(0f, 360f);
        for (int i = 0; i < fragments; i++)
        {
            GameObject go = Pool.Spawn(fragmentPrefab, center, Quaternion.Euler(0f, 0f, offset + 360f / fragments * i));
            if (go != null && go.TryGetComponent(out PlayerBulletController2D shard)) shard.Launch(damage * FragmentDamage, 0f);
        }
    }
}
