using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보조 무기의 탄·칼날·번개·얼음 같은 그림 하나 (Resources/FX/AbilityShot, 오브젝트 풀로 재사용).
/// 물리 충돌체를 쓰지 않는다. 움직임과 맞았는지는 쏜 무기가 정한다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AbilityShot : MonoBehaviour
{
    private static GameObject prefab;
    private static Material normal;

    private SpriteRenderer body;
    private Transform self;

    /// <summary>무기가 마음대로 쓰는 값</summary>
    public Vector2 Velocity, Origin;
    public float Age, Power;
    public int Mode;
    public Enemy Target;
    /// <summary>이미 맞힌 적과 다시 맞힐 수 있는 시각</summary>
    public readonly Dictionary<Enemy, float> Hits = new Dictionary<Enemy, float>();

    public Vector2 Position
    {
        get => self.position;
        set => self.position = new Vector3(value.x, value.y, 0f);
    }

    public Color Color { set => body.color = value; }

    /// <summary>그림이 오른쪽(+x)을 앞으로 볼 때 그 방향을 향하게</summary>
    public void Point(Vector2 direction) => self.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    public void Turn(float degrees) => self.Rotate(0f, 0f, degrees);
    public void Size(float x, float y) => self.localScale = new Vector3(x, y, 1f);
    public void Size(float s) => Size(s, s);

    /// <summary>그림의 원래 크기 (월드 단위)</summary>
    public Vector2 SpriteSize => body.sprite != null ? (Vector2)body.sprite.bounds.size : Vector2.one;

    private void Awake()
    {
        self = transform;
        body = GetComponent<SpriteRenderer>();
        if (normal == null) normal = body.sharedMaterial;
    }

    public static AbilityShot Spawn(Sprite sprite, Vector2 position, int order, Material material = null)
    {
        if (prefab == null) prefab = Resources.Load<GameObject>("FX/AbilityShot");
        AbilityShot shot = Pool.Spawn(prefab, position, Quaternion.identity).GetComponent<AbilityShot>();
        shot.body.sprite = sprite;
        shot.body.color = Color.white;
        shot.body.sortingOrder = order;
        shot.body.sharedMaterial = material != null ? material : normal;
        shot.Velocity = shot.Origin = Vector2.zero;
        shot.Age = shot.Power = 0f;
        shot.Mode = 0;
        shot.Target = null;
        shot.Hits.Clear();
        shot.Size(1f);
        return shot;
    }

    /// <summary>그림만 바꿈 (진화했을 때)</summary>
    public void Swap(Sprite sprite)
    {
        if (body.sprite != sprite) body.sprite = sprite;
    }

    public void Despawn()
    {
        if (this != null) Pool.Despawn(gameObject);   // 씬이 바뀌며 먼저 사라졌을 수 있음
    }

    public static void Prewarm(int count) => Pool.Prewarm(prefab != null ? prefab : prefab = Resources.Load<GameObject>("FX/AbilityShot"), count);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { prefab = null; normal = null; }
}
