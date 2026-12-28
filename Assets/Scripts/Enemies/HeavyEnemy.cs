using UnityEngine;

/// <summary>
/// 중장갑형: 느리게 떠다니며 부채꼴로 쏜다. 단단한 대신 쓰러뜨리면 아이템(총 강화)을 떨어뜨린다.
/// </summary>
public class HeavyEnemy : Enemy
{
    [Header("부채꼴 사격")]
    public int fanCount = 5;
    [Tooltip("퍼지는 각도 (도)")]
    public float fanSpread = 56f;
    public float bulletSpeed = 3.6f;
    [Tooltip("쏘기 전에 포구가 빛나는 시간 (초)")]
    public float chargeTime = 0.35f;

    private float chargeTimer = -1f;
    private bool offsetFan;

    /// <summary>쏠 때가 되면 바로 쏘지 않고 포구를 먼저 빛냄</summary>
    protected override void Shoot()
    {
        if (firePoints == null || firePoints.Length == 0 || firePoints[0] == null) return;
        chargeTimer = chargeTime;
        Effects.Glow(firePoints[0].position, 1.5f, new Color(1f, 0.55f, 0.3f), chargeTime);
    }

    protected override void Tick()
    {
        base.Tick();
        if (chargeTimer < 0f) return;

        chargeTimer -= Time.deltaTime;
        if (chargeTimer >= 0f) return;

        // 5발과 4발을 번갈아 쏴서 같은 자리에 서 있으면 맞도록
        int count = offsetFan ? fanCount - 1 : fanCount;
        float spread = offsetFan ? fanSpread * (count - 1f) / (fanCount - 1f) : fanSpread;
        offsetFan = !offsetFan;
        BulletPatterns.Spread(bulletPrefab, firePoints[0].position, BulletPatterns.Down, count, spread, bulletSpeed);
    }

    // 덩치가 커서 부딪혀도 끄떡없음
    protected override void OnRammed() { }
}
