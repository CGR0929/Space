using UnityEngine;

/// <summary>
/// 화면 맨 아래에서 보스의 가로 위치를 알려주는 표시. 아래쪽 탄에 눈을 두고 있어도 보스가 어디 있는지 알 수 있다.
/// (Resources/FX/EnemyMarker)
/// </summary>
public class EnemyMarker : MonoBehaviour
{
    public SpriteRenderer sprite;
    [Tooltip("바닥에서 띄우는 높이 (월드 단위)")]
    public float height = 0.2f;

    private Transform target;
    private float alpha;

    public static void Follow(Transform target)
    {
        GameObject prefab = Resources.Load<GameObject>("FX/EnemyMarker");
        if (prefab == null) return;
        Instantiate(prefab).GetComponent<EnemyMarker>().target = target;
    }

    private void LateUpdate()
    {
        bool alive = target != null && target.gameObject.activeInHierarchy &&
                     (!target.TryGetComponent(out IDamageable body) || body.IsAlive);
        alpha = Mathf.MoveTowards(alpha, alive && target.position.y < Playfield.Top + 0.5f ? 1f : 0f, Time.deltaTime * 4f);
        if (!alive && alpha <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        if (alive)
            transform.position = new Vector3(Mathf.Clamp(target.position.x, Playfield.Left + 0.3f, Playfield.Right - 0.3f), Playfield.Bottom + height, 0f);
        Color c = sprite.color;
        c.a = alpha * (0.65f + 0.2f * Mathf.Sin(Time.time * 6f));
        sprite.color = c;
    }
}
