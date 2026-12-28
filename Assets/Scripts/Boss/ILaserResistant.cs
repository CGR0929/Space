/// <summary>필살기 레이저 한 발에 쓰러지지 않고 나눠서 피해를 받는 큰 적 (보스, 중간 보스)</summary>
public interface ILaserResistant : IDamageable
{
    /// <summary>지금 레이저에 피해를 받는지 (등장·전환 중에는 false)</summary>
    bool TakesLaser { get; }
}
