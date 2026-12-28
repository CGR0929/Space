/// <summary>
/// 총알·레이저에 맞아 피해를 받을 수 있는 대상 (적, 보스, 플레이어)
/// </summary>
public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(float damage);
}
