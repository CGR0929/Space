using UnityEngine;

/// <summary>
/// 돌진형: 위에서 플레이어를 따라 좌우로 움직이다가, 멈춰서 번쩍이며 붉은 조준선을 보여준 뒤 그 방향으로 빠르게 내리꽂힌다.
/// 돌진하는 길 양옆으로 천천히 퍼지는 탄을 흘리고, 화면 아래로 빠져나가면 위에서 다시 나타난다.
/// </summary>
public class ChargerEnemy : Enemy
{
    [Header("돌진")]
    [Tooltip("플레이어를 따라 움직이는 시간 (초)")]
    public float trackTime = 1.3f;
    [Tooltip("돌진 전에 번쩍이며 경고하는 시간 (초). 난이도에 따라 달라짐")]
    public float warnTime = 0.65f;
    public float dashSpeed = 13f;
    [Tooltip("돌진할 수 있는 최대 각도 (바로 아래 기준, 도)")]
    public float maxDashAngle = 24f;
    [Tooltip("돌진하는 동안 탄을 흘리는 간격 (월드 거리)와 그 탄의 속도")]
    public float trailSpacing = 1.1f;
    public float trailSpeed = 1.7f;
    [Tooltip("조준선 (앞쪽으로 뻗는 얇은 띠)")]
    public SpriteRenderer aimLine;
    [Tooltip("조준선 두께 (월드 단위)")]
    public float aimWidth = 0.34f;

    private enum State { Track, Warn, Dash }

    private State state;
    private float timer;
    private Vector2 dashDirection = Vector2.down;
    private Vector2 warnPosition;
    private float hoverY;
    private float velocityX;
    private HitFlash flash;
    private float nextBlink;
    private float trailLeft;

    public override bool IsEntering => state != State.Track || base.IsEntering;

    protected override void Start()
    {
        base.Start();
        flash = GetComponent<HitFlash>();
        warnTime *= Mathf.Clamp(Difficulty.Settings.fireInterval, 0.75f, 1.4f);
        dashSpeed *= Difficulty.Settings.bulletSpeed;
        if (aimLine != null) aimLine.enabled = false;
        BeginTrack();
    }

    private void BeginTrack()
    {
        state = State.Track;
        timer = trackTime;
        hoverY = Mathf.Lerp(Playfield.Bottom, Playfield.Top, Random.Range(patrolHeight.x, patrolHeight.y));
        Face(Vector2.down);
    }

    protected override void Tick()
    {
        switch (state)
        {
            case State.Track: Track(); break;
            case State.Warn: Warn(); break;
            case State.Dash: Dash(); break;
        }
    }

    private void Track()
    {
        Vector2 position = transform.position;
        position.y = Mathf.MoveTowards(position.y, hoverY, 5.5f * Time.deltaTime);

        PlayerHealth target = Player;
        float targetX = target != null ? target.transform.position.x : position.x;
        targetX = Mathf.Clamp(targetX, Playfield.Left + edgePadding, Playfield.Right - edgePadding);
        position.x = Mathf.SmoothDamp(position.x, targetX, ref velocityX, 0.35f, moveSpeed);
        SetPosition(position);

        if (Mathf.Abs(position.y - hoverY) > 0.05f) return;
        timer -= Time.deltaTime;
        if (timer <= 0f && target != null) BeginWarn(target);
    }

    private void BeginWarn(PlayerHealth target)
    {
        state = State.Warn;
        timer = warnTime;
        nextBlink = 0f;
        warnPosition = transform.position;

        // 지금 플레이어가 있는 쪽으로 방향을 정하고, 돌진하는 동안에는 바꾸지 않음 (보고 피할 수 있게)
        Vector2 d = (Vector2)target.transform.position - warnPosition;
        float angle = Mathf.Clamp(Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg, -maxDashAngle, maxDashAngle);
        dashDirection = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), -Mathf.Cos(angle * Mathf.Deg2Rad));
        Face(dashDirection);
        ShowAimLine();
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Alarm, 0.5f);
    }

    private void Warn()
    {
        timer -= Time.deltaTime;
        float t = 1f - Mathf.Clamp01(timer / warnTime);

        // 살짝 물러나며 떨리고, 갈수록 빠르게 번쩍임
        Vector2 back = -dashDirection * (0.45f * Ease.OutCubic(t));
        Vector2 tremble = Random.insideUnitCircle * (0.05f * t);
        SetPosition(warnPosition + back + tremble);
        if (Time.time >= nextBlink)
        {
            if (flash != null) flash.Flash(0.85f);
            nextBlink = Time.time + Mathf.Lerp(0.2f, 0.09f, t);
        }
        if (aimLine != null)
        {
            Color c = aimLine.color;
            c.a = (0.25f + 0.45f * t) * (0.75f + 0.25f * Mathf.Sin(Time.time * 45f));
            aimLine.color = c;
        }

        if (timer > 0f) return;
        state = State.Dash;
        trailLeft = trailSpacing;
        if (aimLine != null) aimLine.enabled = false;
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Dash, 0.55f);
        Effects.Shockwave(transform.position, 1.8f, new Color(0.75f, 0.5f, 1f, 0.8f), 0.25f);
    }

    private void Dash()
    {
        Vector2 position = (Vector2)transform.position + dashDirection * (dashSpeed * Time.deltaTime);
        SetPosition(position);
        DropTrail(position);
        if (position.y > Playfield.Bottom - 2f) return;

        // 놓쳤으면 위에서 다시 시작
        SetPosition(new Vector2(Random.Range(Playfield.Left + 1f, Playfield.Right - 1f), Playfield.Top + 1.5f));
        velocityX = 0f;
        BeginTrack();
    }

    private void DropTrail(Vector2 position)
    {
        trailLeft -= dashSpeed * Time.deltaTime;
        if (trailLeft > 0f || bulletPrefab == null || position.y < Playfield.Bottom + 1f) return;
        trailLeft = trailSpacing / Mathf.Max(0.5f, Difficulty.Settings.bulletCount);
        float side = Mathf.Atan2(dashDirection.y, dashDirection.x) * Mathf.Rad2Deg;
        // 양옆 살짝 아래로
        BulletPatterns.Fire(bulletPrefab, position, side + 75f, trailSpeed);
        BulletPatterns.Fire(bulletPrefab, position, side - 75f, trailSpeed);
    }

    /// <summary>조준선을 기체 앞에서 화면 아래까지 늘림 (그림의 앞이 -x)</summary>
    private void ShowAimLine()
    {
        if (aimLine == null || aimLine.sprite == null) return;
        Vector3 scale = transform.lossyScale;
        Vector2 size = aimLine.sprite.bounds.size;
        const float length = 14f;
        aimLine.transform.localScale = new Vector3(length / (size.x * scale.x), aimWidth / (size.y * scale.y), 1f);
        aimLine.transform.localPosition = new Vector3(-(length * 0.5f + 0.7f) / scale.x, 0f, 0f);
        aimLine.enabled = true;
    }
}
