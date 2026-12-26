using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적·보스 총알. 기본은 발사 방향(transform의 -right)으로 날아가고,
/// Launch()로 방향과 속도를 직접 정할 수도 있다 (보스 탄막). 오브젝트 풀로 재사용된다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EnemyBulletController2D : MonoBehaviour
{
    [Header("총알 속도 및 데미지")]
    public float speed = 10f;
    [Tooltip("최대 생존 시간 (초). 화면 밖으로 나가면 그 전에 회수됨")]
    public float lifetime = 5f;
    public int damage = 1;

    // 화면에 있는 적 총알 목록 (보스 처치·페이즈 전환 때 한 번에 지우기 위함)
    private static readonly List<EnemyBulletController2D> activeBullets = new List<EnemyBulletController2D>();

    public static int ActiveCount => activeBullets.Count;

    private Vector2 velocity;
    private float despawnTime;

    private void OnEnable()
    {
        activeBullets.Add(this);
        velocity = -transform.right * speed;
        despawnTime = Time.time + lifetime;
    }

    private void OnDisable()
    {
        activeBullets.Remove(this);
    }

    /// <summary>방향과 속도를 지정해 발사 (총알 그림도 진행 방향을 향하도록 회전)</summary>
    public void Launch(Vector2 direction, float launchSpeed)
    {
        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
        velocity = direction * launchSpeed;

        // 총알 그림은 왼쪽(-right)이 앞쪽
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 180f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>화면에 남은 적 총알을 모두 회수</summary>
    public static void DespawnAll()
    {
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (bullet != null) Pool.Despawn(bullet.gameObject);
        }
    }

    /// <summary>세로 띠(가운데 x, 반폭, 아래 끝 y) 안의 적 총알을 회수 (레이저가 탄을 지움)</summary>
    public static int DespawnInStrip(float centerX, float halfWidth, float minY)
    {
        int count = 0;
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (bullet == null) continue;
            Vector3 p = bullet.transform.position;
            if (Mathf.Abs(p.x - centerX) <= halfWidth && p.y >= minY)
            {
                Effects.Impact(p, new Color(1f, 0.85f, 0.4f));
                Pool.Despawn(bullet.gameObject);
                count++;
            }
        }
        return count;
    }

    private void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);

        if (Time.time >= despawnTime || Playfield.IsOutside(transform.position, 1.5f))
            Pool.Despawn(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out PlayerHealth player))
            player.TakeDamage(damage);

        Pool.Despawn(gameObject);
    }
}
