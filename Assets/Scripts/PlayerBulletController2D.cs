using UnityEngine;

/// <summary>
/// 플레이어 총알: 앞(transform.right)으로 날아가 적·보스에게 피해를 준다. 오브젝트 풀로 재사용된다.
/// </summary>
public class PlayerBulletController2D : MonoBehaviour
{
    public float speed = 10f;
    [Tooltip("최대 생존 시간 (초). 화면 밖으로 나가면 그 전에 회수됨")]
    public float lifetime = 5f;
    public int damage = 1;

    [Tooltip("명중 시 생성할 효과 (선택)")]
    public GameObject hitEffect;

    private float despawnTime;

    private void OnEnable()
    {
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {
        transform.position += transform.right * (speed * Time.deltaTime);

        if (Time.time >= despawnTime || Playfield.IsOutside(transform.position))
            Pool.Despawn(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy") && !other.CompareTag("Boss")) return;
        if (!other.TryGetComponent(out IDamageable target) || !target.IsAlive) return;

        target.TakeDamage(damage);
        if (hitEffect != null) Pool.Spawn(hitEffect, transform.position, Quaternion.identity);
        else Effects.Impact(transform.position);
        Pool.Despawn(gameObject);
    }
}
