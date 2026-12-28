using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 필살기 레이저. 충전 → 발사 → 유지 → 이탈 순서로 이어진다.
///   충전: 기체 앞에 빛이 모이고 기체가 살짝 물러남
///   발사: 총구에서 화면 위까지 뻗어 나가며 가늘었던 광선이 확 굵어짐
///   유지: 불길이 위로 흐르고 총구에서 불티가 튐
///   이탈: 가늘어지면서 광선 끝이 기체를 떠나 위로 빠져나감
/// 발사하는 순간 화면의 적 총알이 모두 점수 조각으로 바뀌고, 쏘는 동안 기체는 무적이다 (위기 탈출용 폭탄).
/// 광선이 실제로 닿은 곳의 적을 처치하고 적 총알을 지운다. 보스에게는 닿아 있는 동안 나눠서 피해를 준다.
/// </summary>
public class LaserBeam : MonoBehaviour
{
    [Header("시간 (초)")]
    public float chargeTime = 0.2f;
    [Tooltip("총구에서 화면 끝까지 뻗는 시간")]
    public float extendTime = 0.1f;
    public float holdTime = 0.75f;
    public float releaseTime = 0.32f;

    [Header("피해")]
    [Tooltip("일반 적에게 주는 피해 (사실상 즉사)")]
    public int damage = 999;
    [Tooltip("보스·중간 보스에게 한 번에 주는 피해와 간격(초), 레이저 한 발의 최대 합계")]
    public int bossTickDamage = 6;
    public float bossTickInterval = 0.2f;
    public int bossMaxDamage = 30;
    [Tooltip("적에게 닿는 폭의 절반 (월드 단위)")]
    public float hitHalfWidth = 0.5f;
    [Tooltip("적 총알을 지우는 폭의 절반 (월드 단위)")]
    public float bulletClearHalfWidth = 0.8f;

    [Header("모양")]
    [Tooltip("광선을 그리는 사각형 (Space/LaserBeam 셰이더)")]
    public MeshRenderer beam;
    public float quadWidth = 3.2f;
    [Tooltip("불길이 흐르는 속도 (월드 단위/초)")]
    public float flowSpeed = 15f;
    [Tooltip("총구에 맺히는 빛")]
    public SpriteRenderer core;
    public float coreSize = 1.5f;
    [Tooltip("충전할 때 모여드는 빛, 쏘는 동안 총구에서 튀는 불티")]
    public ParticleSystem chargeParticles;
    public ParticleSystem muzzleSparks;

    [Header("기체 반동 (월드 단위)")]
    public float chargePull = 0.1f;
    public float kickBack = 0.24f;
    public float holdBack = 0.1f;

    private const float QuadMargin = 0.4f;
    private const float HeadTaper = 1.6f;   // 끝이 둥글어지는 부분은 화면 밖에 있도록 더 길게 뻗음

    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int MarginId = Shader.PropertyToID("_Margin");
    private static readonly int HeadId = Shader.PropertyToID("_Head");
    private static readonly int TailId = Shader.PropertyToID("_Tail");
    private static readonly int TailTaperId = Shader.PropertyToID("_TailTaper");
    private static readonly int PowerId = Shader.PropertyToID("_Power");
    private static readonly int FlareId = Shader.PropertyToID("_Flare");
    private static readonly int FlowId = Shader.PropertyToID("_Flow");

    private static readonly List<Collider2D> hits = new List<Collider2D>();

    private enum Stage { Charge, Fire, Release }

    private Transform follow;
    private PlayerFeel feel;
    private MaterialPropertyBlock block;
    private Stage stage;
    private float time;          // 현재 단계가 시작된 뒤 흐른 시간
    private float flow;
    private float nextBossTick;
    private int bossDamageDealt;
    private float coreUnit = 1f;
    private ContactFilter2D hitFilter;

    /// <summary>쏘는 중인지 (이 동안 기본 사격을 멈춤). 광선이 기체를 떠나면 false</summary>
    public bool IsFiring => stage != Stage.Release;
    /// <summary>총구에서 광선 앞쪽 끝·뒤쪽 끝까지의 거리 (월드 단위)</summary>
    public float Head { get; private set; }
    public float Tail { get; private set; }

    /// <summary>발사 위치에 붙여 쏘기 시작 (PlayerShooting이 만들자마자 호출)</summary>
    public void Begin(Transform firePoint)
    {
        follow = firePoint;
        feel = firePoint.GetComponentInParent<PlayerFeel>();
        block = new MaterialPropertyBlock();
        flow = Random.Range(0f, 8f);
        hitFilter = new ContactFilter2D { useTriggers = true };
        hitFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        if (core.sprite != null) coreUnit = 1f / core.sprite.bounds.size.x;

        beam.enabled = false;
        core.transform.localScale = Vector3.zero;
        chargeParticles.Play();
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Laser, 0.8f);
    }

    private void OnDestroy()
    {
        if (feel != null) feel.Recoil = 0f;
    }

    // 기체가 움직인 뒤에 따라가야 한 프레임 늦지 않음
    private void LateUpdate()
    {
        if (block == null) return;
        time += Time.deltaTime;
        flow += Time.deltaTime * flowSpeed;

        // 기체가 쓰러지면 바로 끊김
        if (stage != Stage.Release && (follow == null || !follow.gameObject.activeInHierarchy)) SetStage(Stage.Release);

        if (stage != Stage.Release)
        {
            float recoil = feel != null ? feel.Recoil : 0f;
            transform.position = follow.position - transform.right * recoil;
        }

        switch (stage)
        {
            case Stage.Charge: UpdateCharge(); break;
            case Stage.Fire: UpdateFire(); break;
            case Stage.Release: UpdateRelease(); break;
        }
    }

    private void SetStage(Stage next)
    {
        stage = next;
        time = 0f;
        if (next == Stage.Fire)
        {
            beam.enabled = true;
            muzzleSparks.Play();
            ScreenFlash.Flash(new Color(1f, 0.75f, 0.4f), 0.035f, 0.14f);
            CameraShake.Add(0.4f);
            Effects.Shockwave(transform.position, 3.2f, new Color(1f, 0.75f, 0.35f, 0.9f), 0.35f);
            Effects.Shockwave(transform.position, 14f, new Color(1f, 0.85f, 0.5f, 0.55f), 0.5f);
            EnemyBulletController2D.ConvertAll();
        }
        else if (next == Stage.Release)
        {
            muzzleSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void UpdateCharge()
    {
        float t = Mathf.Clamp01(time / chargeTime);
        SetCore(Mathf.Lerp(0.15f, 0.8f, Ease.InQuad(t)) * (1f + 0.15f * Mathf.Sin(time * 90f)), 1f);
        SetRecoil(chargePull * Ease.OutQuad(t));
        if (t >= 1f) SetStage(Stage.Fire);
    }

    private void UpdateFire()
    {
        // 앞쪽 끝이 화면 위까지 뻗음
        float reach = Playfield.Top - transform.position.y + HeadTaper;
        Head = reach * Mathf.Clamp01(time / extendTime);

        // 가늘게 출발해 뻗는 동안 확 굵어졌다가 자리를 잡고, 그 뒤로는 살짝 일렁임
        float swell = Mathf.Clamp01(time / 0.26f);
        float power = Mathf.Lerp(0.3f, 1f, Ease.OutCubic(swell)) + 0.28f * Mathf.Sin(swell * Mathf.PI);
        power += (0.04f * Mathf.Sin(time * 37f) + 0.03f * Mathf.Sin(time * 23f)) * swell;

        Draw(power, flare: 1f + 0.5f * (1f - swell) + 0.15f * Mathf.Sin(time * 31f), tailTaper: 26f);
        SetCore(Mathf.Lerp(1.5f, 1f, swell) + 0.08f * Mathf.Sin(time * 41f), 1f);

        // 쏘는 순간 크게 밀렸다가 버티는 자세로
        float settle = Ease.OutCubic(Mathf.Clamp01(time / 0.3f));
        SetRecoil(Mathf.Lerp(kickBack, holdBack, settle) * Mathf.Clamp01(time / 0.03f + 0.4f) + 0.015f * Mathf.Sin(time * 70f));
        CameraShake.Add(0.9f * Time.deltaTime);

        Hit(reach);
        if (time >= extendTime + holdTime) SetStage(Stage.Release);
    }

    private void UpdateRelease()
    {
        float t = Mathf.Clamp01(time / releaseTime);
        float reach = Playfield.Top - transform.position.y + HeadTaper;
        Head = Mathf.Min(Head + Time.deltaTime * reach / extendTime, reach);
        Tail = Head * Ease.InQuad(t);

        Draw(Mathf.Lerp(1f, 0.3f, Ease.InQuad(t)), flare: 1f - Mathf.Clamp01(t * 4f), tailTaper: Mathf.Lerp(26f, 260f, Mathf.Clamp01(t * 3f)));
        SetCore(Mathf.Lerp(1f, 0f, Ease.OutQuad(Mathf.Clamp01(t * 1.8f))), 1f);
        SetRecoil(holdBack * (1f - Ease.InOutSine(t)));

        if (t < 1f)
        {
            Hit(reach);
            return;
        }

        beam.enabled = false;
        if (muzzleSparks.particleCount == 0 || time > releaseTime + 0.6f) Destroy(gameObject);
    }

    private void Draw(float power, float flare, float tailTaper)
    {
        float length = Head + QuadMargin;
        Transform quad = beam.transform;
        quad.localPosition = new Vector3(length * 0.5f - QuadMargin, 0f, 0f);
        quad.localScale = new Vector3(length, quadWidth, 1f);

        block.SetVector(SizeId, new Vector4(length, quadWidth, 0f, 0f));
        block.SetFloat(MarginId, QuadMargin);
        block.SetFloat(HeadId, Head);
        block.SetFloat(TailId, Tail);
        block.SetFloat(TailTaperId, tailTaper);
        block.SetFloat(PowerId, power);
        block.SetFloat(FlareId, flare);
        block.SetFloat(FlowId, flow);
        beam.SetPropertyBlock(block);
    }

    private void SetCore(float size, float alpha)
    {
        float s = Mathf.Max(0f, size) * coreSize * coreUnit;
        core.transform.localScale = new Vector3(s, s, 1f);
        Color c = core.color;
        c.a = alpha;
        core.color = c;
    }

    private void SetRecoil(float amount)
    {
        if (feel != null) feel.Recoil = amount;
    }

    /// <summary>광선이 지금 닿아 있는 구간(Tail~Head)의 적과 총알 처리</summary>
    private void Hit(float reach)
    {
        Vector2 origin = transform.position;
        float from = Tail, to = Mathf.Min(Head, reach);
        if (to - from < 0.1f) return;

        // 기체 바로 앞 총알까지 지우도록 조금 아래부터
        float clearFrom = stage == Stage.Release ? origin.y + from : origin.y - 1f;
        EnemyBulletController2D.DespawnInStrip(origin.x, bulletClearHalfWidth, clearFrom, origin.y + to);

        Vector2 center = origin + Vector2.up * ((from + to) * 0.5f);
        Physics2D.OverlapBox(center, new Vector2(hitHalfWidth * 2f, to - from), 0f, hitFilter, hits);
        foreach (Collider2D other in hits)
        {
            if (other.TryGetComponent(out ILaserResistant boss)) HitBoss(boss, other, origin);
            else if (other.CompareTag("Enemy") && other.TryGetComponent(out IDamageable target) && target.IsAlive)
                target.TakeDamage(damage);
        }
    }

    private void HitBoss(ILaserResistant boss, Collider2D hull, Vector2 origin)
    {
        if (Time.time < nextBossTick || bossDamageDealt >= bossMaxDamage) return;
        if (!boss.TakesLaser) return;

        nextBossTick = Time.time + bossTickInterval;
        bossDamageDealt += bossTickDamage;
        Vector2 contact = hull.ClosestPoint(origin);
        boss.TakeDamage(bossTickDamage);
        for (int side = -1; side <= 1; side += 2)
            Effects.Impact(contact + new Vector2(side * Random.Range(0.35f, 0.65f), Random.Range(0f, 0.5f)), new Color(1f, 0.85f, 0.4f));
    }
}
