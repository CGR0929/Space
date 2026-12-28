using UnityEngine;

/// <summary>
/// 플레이어 이동. 키보드·게임패드는 부드럽게 가감속하고, 터치는 손가락이 움직인 만큼 바로 따라간다.
/// 플레이 영역 밖으로는 나가지 않는다.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("이동 속도")]
    public float moveSpeed = 7f;
    [Tooltip("저속 이동(Shift·LB) 중 속도 배율")]
    [Range(0.2f, 1f)] public float focusMultiplier = 0.45f;

    [Header("터치")]
    [Tooltip("손가락이 움직인 거리에 곱하는 값 (1이면 손가락과 똑같이)")]
    public float touchSensitivity = 1.25f;
    [Tooltip("손가락이 아무리 빨라도 넘지 않는 속도")]
    public float touchMaxSpeed = 24f;
    [Tooltip("저속 이동(두 손가락) 중 배율")]
    [Range(0.2f, 1f)] public float touchFocusMultiplier = 0.5f;

    [Header("이동 제한")]
    [Tooltip("플레이 영역 가장자리에서 떨어뜨릴 거리 (기체 크기의 절반 정도)")]
    public Vector2 edgePadding = new Vector2(0.45f, 0.6f);

    [Header("스무딩")]
    public float smoothTime = 0.06f;

    [Tooltip("스프라이트가 배경 뒤로 가지 않도록 고정하는 Z 값")]
    public float fixedZ = 0.5f;

    private Vector3 currentVelocity;
    private Vector3 velocityRef;
    private Vector2 pendingDrag;    // 속도 제한 때문에 아직 못 움직인 거리
    private Vector2 touchVelocity;

    /// <summary>현재 이동 속도 (기울기 연출 등에 사용)</summary>
    public Vector3 Velocity => currentVelocity + (Vector3)touchVelocity;

    /// <summary>저속으로 정밀하게 움직이는 중인지</summary>
    public bool Focused => !Locked && Time.timeScale > 0f && GameInput.FocusHeld;

    /// <summary>true면 입력을 받지 않는다 (자동 비행 연출 중)</summary>
    public bool Locked { get; set; }

    /// <summary>연출용: 플레이 영역 제한 없이 위치를 직접 정함 (bank면 좌우 이동에 맞춰 기울어짐)</summary>
    public void MoveTo(Vector2 position, bool bank = true)
    {
        float vx = bank && Time.deltaTime > 0f ? (position.x - transform.position.x) / Time.deltaTime : 0f;
        currentVelocity = new Vector3(Mathf.Clamp(vx, -moveSpeed, moveSpeed), 0f, 0f);
        velocityRef = Vector3.zero;
        touchVelocity = pendingDrag = Vector2.zero;
        transform.position = new Vector3(position.x, position.y, fixedZ);
    }

    private void Update()
    {
        if (Locked || Time.deltaTime <= 0f)
        {
            pendingDrag = Vector2.zero;
            return;
        }

        Vector2 input = GameInput.Move;
        Vector3 targetVelocity = new Vector3(input.x, input.y, 0f) * (Focused ? moveSpeed * focusMultiplier : moveSpeed);
        currentVelocity = Vector3.SmoothDamp(currentVelocity, targetVelocity, ref velocityRef, smoothTime);

        Vector2 position = transform.position + currentVelocity * Time.deltaTime;
        position = Playfield.Clamp(position, edgePadding);
        position = FollowFinger(position);
        transform.position = new Vector3(position.x, position.y, fixedZ);
    }

    /// <summary>손가락이 움직인 만큼 옮긴 위치. 벽에 닿으면 남은 거리는 버려서, 반대로 밀면 바로 떨어진다</summary>
    private Vector2 FollowFinger(Vector2 position)
    {
        Vector2 step = Vector2.zero;
        if (TouchControls.Dragging)
        {
            float gain = touchSensitivity * (Focused ? touchFocusMultiplier : 1f);
            pendingDrag += TouchControls.Drag * (Playfield.WorldPerPixel * gain);
            step = Vector2.ClampMagnitude(pendingDrag, touchMaxSpeed * Time.deltaTime);
            Vector2 target = Playfield.Clamp(position + step, edgePadding);
            pendingDrag = Playfield.Clamp(target + pendingDrag - step, edgePadding) - target;
            step = target - position;
        }
        else pendingDrag = Vector2.zero;

        // 기울기 연출용 속도는 손떨림에 흔들리지 않게 부드럽게
        Vector2 velocity = Vector2.ClampMagnitude(step / Time.deltaTime, moveSpeed);
        touchVelocity = Vector2.Lerp(touchVelocity, velocity, 1f - Mathf.Exp(-18f * Time.deltaTime));
        return position + step;
    }
}
