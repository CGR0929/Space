using UnityEngine;

/// <summary>
/// 플레이어 이동 (키보드·게임패드). 부드럽게 가감속하며 이동 범위 밖으로 나가지 않는다.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("이동 속도")]
    public float moveSpeed = 5f;

    [Header("이동 제한 범위")]
    public float minX = -8.5f;
    public float maxX = 8.5f;
    public float minY = -4.5f;
    public float maxY = 4.5f;

    [Header("스무딩")]
    public float smoothTime = 0.08f;

    [Tooltip("스프라이트가 배경 뒤로 가지 않도록 고정하는 Z 값")]
    public float fixedZ = 0.5f;

    private Vector3 currentVelocity;
    private Vector3 velocityRef;

    /// <summary>현재 이동 속도 (기울기 연출 등에 사용)</summary>
    public Vector3 Velocity => currentVelocity;

    private void Update()
    {
        Vector2 input = GameInput.Move;
        Vector3 targetVelocity = new Vector3(input.x, input.y, 0f) * moveSpeed;
        currentVelocity = Vector3.SmoothDamp(currentVelocity, targetVelocity, ref velocityRef, smoothTime);

        Vector3 position = transform.position + currentVelocity * Time.deltaTime;
        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);
        position.z = fixedZ;
        transform.position = position;
    }
}
