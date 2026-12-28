using System;
using UnityEngine;

/// <summary>보스 탄막 종류</summary>
public enum BossPatternType
{
    /// <summary>플레이어를 향해 쏘는 조준탄 (count발을 spread 각도로 벌려서)</summary>
    Aimed,
    /// <summary>아래쪽으로 부채꼴</summary>
    Fan,
    /// <summary>사방으로 퍼지는 원형</summary>
    Ring,
    /// <summary>쏠 때마다 각도가 돌아가는 나선 (count = 팔 개수)</summary>
    Spiral,
    /// <summary>좌우로 물결치며 내려오는 탄</summary>
    Sine,
    /// <summary>발사 위치(FirePoint)들에서 정면으로</summary>
    Volley,
    /// <summary>서로 반대로 도는 나선 두 겹이 휘며 꽃 모양을 그림 (count = 한 겹의 팔 개수)</summary>
    Flower,
    /// <summary>속도가 다른 원형을 겹쳐 한꺼번에 (repeat번)</summary>
    Layers,
    /// <summary>화면 위에서 내려오는 탄의 벽. 한 군데만 비어 있음 (count = 한 줄의 탄 수)</summary>
    Curtain,
}

/// <summary>
/// 탄막 하나의 설정. 같은 모양을 repeat번 반복하고, 끝나면 delayAfter만큼 쉰다.
/// </summary>
[Serializable]
public class BossPattern
{
    public BossPatternType type = BossPatternType.Aimed;
    [Tooltip("사용할 총알 (Boss의 bullets 배열 번호)")]
    public int bullet;
    [Tooltip("한 번에 쏘는 탄 수 (나선은 팔 개수)")]
    public int count = 3;
    [Tooltip("탄 사이 각도 합계 (조준·부채꼴·물결). 원형·나선은 무시")]
    public float spread = 30f;
    public float speed = 4f;
    [Tooltip("반복 횟수")]
    public int repeat = 1;
    [Tooltip("반복 사이 간격 (초)")]
    public float interval = 0.3f;
    [Tooltip("반복할 때마다 돌아가는 각도 (원형·나선)")]
    public float rotateStep = 0f;
    [Tooltip("날아가며 휘는 정도 (도/초, 원형·꽃)")]
    public float curve;
    [Tooltip("두 번째 겹에 쓸 총알 (꽃·겹친 원형, -1이면 같은 총알)")]
    public int secondBullet = -1;
    [Tooltip("물결 폭 (월드 단위, 물결탄)")]
    public float waveAmplitude = 0.8f;
    [Tooltip("물결 빠르기 (초당 왕복, 물결탄)")]
    public float waveFrequency = 1.2f;
    [Tooltip("패턴이 끝난 뒤 쉬는 시간 (초)")]
    public float delayAfter = 0.8f;

    public static BossPattern Make(BossPatternType type, int bullet, int count, float spread, float speed,
        int repeat, float interval, float delayAfter, float rotateStep = 0f)
    {
        return new BossPattern
        {
            type = type, bullet = bullet, count = count, spread = spread, speed = speed,
            repeat = repeat, interval = interval, delayAfter = delayAfter, rotateStep = rotateStep,
        };
    }
}

/// <summary>
/// 보스 페이즈(스펠카드): 체력 비율이 healthBelow 이하가 되면 시작해 patterns를 차례로 반복한다.
/// </summary>
[Serializable]
public class BossPhase
{
    [Tooltip("화면에 나오는 스펠카드 이름 (영문)")]
    public string name = "SPELL";
    [Tooltip("제한 시간 (초). 넘기면 보너스 없이 다음 페이즈로")]
    public float timeLimit = 45f;
    [Tooltip("맞거나 필살기를 쓰지 않고 깨면 받는 점수 (빨리 깰수록 많음)")]
    public int captureBonus = 3000;
    [Tooltip("체력 비율이 이 값 이하가 되면 이 페이즈 시작 (첫 페이즈는 1)")]
    [Range(0f, 1f)] public float healthBelow = 1f;
    [Tooltip("좌우로 움직이는 폭 (월드 단위, 0이면 제자리)")]
    public float moveAmplitude;
    [Tooltip("좌우 왕복 빠르기 (초당 라디안)")]
    public float moveSpeed = 0.8f;
    [Tooltip("탄 속도 배율")]
    public float speedMultiplier = 1f;
    public BossPattern[] patterns;
}
