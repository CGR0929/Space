using UnityEngine;

/// <summary>
/// 편대형: 여러 대가 줄지어 S자를 그리며 위에서 아래로 훑고 지나간다. 부딪히면 하트를 잃는다.
/// 화면 아래로 빠져나가면 좌우가 바뀐 길로 다시 내려온다 (쓰러뜨릴 때까지 반복).
/// 정해진 높이를 지날 때마다 플레이어를 향해 쏘므로, 줄지어 오면서 탄도 줄지어 날아온다.
/// </summary>
public class SwarmEnemy : Enemy
{
    [Header("편대 비행")]
    [Tooltip("내려오는 속도 (월드 단위/초)")]
    public float diveSpeed = 3.3f;
    [Tooltip("좌우로 휘는 폭과, 한 번 내려오는 동안 휘는 횟수")]
    public float curveWidth = 3f;
    public float curves = 1.25f;
    [Tooltip("앞뒤 기체 사이의 시간 간격 (초)")]
    public float spacing = 0.3f;

    [Tooltip("내려오면서 쏘는 높이들 (플레이 영역 비율)")]
    public float[] fireHeights = { 0.84f, 0.6f };

    // 화면 위아래 바깥 여유 (이만큼 지나간 뒤 다시 위에서 나옴)
    private const float Margin = 1.2f;

    private float time;
    private float side = 1f;
    private float centerX = float.NaN;

    // 줄지어 오므로 되갚는 탄은 더 늦게, 적게
    protected override int RevengeShots => IsElite ? Endless.EliteRevenge : Endless.Revenge - 2;

    /// <summary>화면 안에 들어오기 전인지 (자리를 잡지 않으므로 첫 등장 때만 true)</summary>
    public override bool IsEntering => transform.position.y > Playfield.Top - 0.3f;

    /// <summary>편대에서 몇 번째인지와 휘는 방향 (EnemySpawner2D가 만들자마자 호출)</summary>
    public void Join(int index, float direction, float center)
    {
        time = -index * spacing;
        side = direction;
        centerX = center;
    }

    protected override void Start()
    {
        base.Start();
        diveSpeed *= Difficulty.Settings.enemyMove;
        if (float.IsNaN(centerX)) centerX = Playfield.Bounds.center.x;
        SetPosition(PathAt(time));
    }

    private float LoopTime => (Playfield.Bounds.height + Margin * 2f) / diveSpeed;

    /// <summary>시간 → 위치. 모두 같은 길을 시간차로 따라가므로 줄이 흐트러지지 않는다</summary>
    private Vector2 PathAt(float t)
    {
        float loop = Mathf.Max(0f, Mathf.Floor(t / LoopTime));
        float k = t / LoopTime - loop;                    // 0 = 화면 위, 1 = 화면 아래
        float direction = loop % 2f < 0.5f ? side : -side; // 다시 내려올 때는 반대로 휨
        float x = centerX + direction * curveWidth * Mathf.Sin(k * curves * Mathf.PI * 2f);
        float y = Mathf.LerpUnclamped(Playfield.Top + Margin, Playfield.Bottom - Margin, k);
        return new Vector2(Mathf.Clamp(x, Playfield.Left + 0.4f, Playfield.Right - 0.4f), y);
    }

    protected override void Tick()
    {
        float previousY = transform.position.y;
        time += Time.deltaTime;
        Vector2 position = PathAt(time);
        SetPosition(position);
        foreach (float height in fireHeights)
        {
            float y = Mathf.Lerp(Playfield.Bottom, Playfield.Top, height);
            if (previousY > y && position.y <= y) FireOnce();
        }
        if (Mathf.Repeat(time, LoopTime) > 0.05f) Face(position - PathAt(time - 0.05f));
    }
}
