using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 무한 모드의 기체에 붙는 무기고: 보조 무기를 움직이고, 보호막을 채우고, 레벨이 오르면 카드를 고르게 한다.
/// 능력이 피해에 주는 효과(치명타·부식·파편)도 여기 한곳에서 처리한다.
/// </summary>
public class Arsenal : MonoBehaviour
{
    public static Arsenal Current { get; private set; }

    /// <summary>보호막이 차 있는지와 다시 차기까지의 비율 (0~1)</summary>
    public bool ShieldReady { get; private set; }
    public float ShieldRatio => ShieldReady ? 1f : Abilities.Has(AbilityId.Shield) ? Mathf.Clamp01(shieldTimer / Abilities.ShieldTime) : 0f;
    /// <summary>카드를 고르는 중인지</summary>
    public bool Choosing { get; private set; }

    // 적을 쓰러뜨린 순간이 보이도록, 레벨이 오르고 카드가 뜨기까지의 틈 (초)
    private const float OpenDelay = 0.45f;
    // 카드를 고르고 돌아온 뒤 제 속도로 돌아오는 시간과 무적 시간 (초)
    private const float ResumeTime = 0.45f, ResumeShield = 1f;
    // 파편: 한꺼번에 만드는 수, 가장 짧은 간격, 화면에 있을 수 있는 수
    private const int ShardBurst = 3, MaxShards = 21;
    private const float ShardGap = 0.09f, ShardSpeed = 13f, ShardLife = 0.8f;

    private readonly Dictionary<AbilityId, SupportWeapon> supports = new Dictionary<AbilityId, SupportWeapon>();
    private readonly List<SupportWeapon> order = new List<SupportWeapon>();
    private readonly List<AbilityShot> shards = new List<AbilityShot>();
    private PlayerHealth health;
    private PlayerShooting shooting;
    private PlayerSpecialEnergy energy;
    private AbilityShot bubble;
    private float shieldTimer;
    private float pendingFor;
    private float shardPool, nextShard, nextCrit;

    // ───────────── 기체의 움직임 ─────────────

    // 이 거리(월드) 안에서만 맴돌면 가만히 있는 것으로 보고, 이만큼 이어지면(초) 자동 조준이 꺼짐
    private const float StillRange = 0.5f, IdleAfter = 1.5f;
    /// <summary>가만히 있는 동안 보조 무기가 쏘는 속도</summary>
    public const float IdleHaste = 0.3f;
    /// <summary>자동 조준이 닿는 폭: 기체에서 좌우로 이만큼 안에 있는 적만 노림 (월드 단위)</summary>
    public const float SightWidth = 1.8f;

    private Vector2 anchor;
    private float stillFor;
    private AbilityShot idleSign, field;

    /// <summary>한자리에 가만히 있어서 자동 조준이 꺼졌는지</summary>
    public static bool IsIdle => Current != null && Current.stillFor > IdleAfter;
    /// <summary>움직이는 중인지 (DRIFT)</summary>
    public static bool IsMoving => Current != null && Current.stillFor < 0.4f;

    // 탄을 스칠 때마다 쌓이고, 한동안 못 스치면 사라짐 (NERVE)
    private const int MaxNerve = 12;
    private const float NerveTime = 4f;
    private float nerve, nerveLeft;
    private int lastGraze;
    /// <summary>스치기로 쌓은 기세 (0~1)</summary>
    public static float NerveRatio => Current != null ? Current.nerve / MaxNerve : 0f;
    /// <summary>잃은 하트 수 (BERSERK)</summary>
    public static int LostHearts => Current != null ? Current.health.MaxHearts - Current.health.Hearts : 0;

    // 쓰러진 적의 폭발: 조금 뒤에 터져서 차례로 번짐 (CHAIN BLAST)
    private struct Burst { public Vector2 at; public float damage, radius, time; }
    private readonly List<Burst> bursts = new List<Burst>();
    private int repairKills;
    /// <summary>하트를 되찾기까지 모은 처치의 비율 (REPAIR)</summary>
    public static float RepairRatio => Current != null && Abilities.RepairKills > 0 ? Mathf.Clamp01(Current.repairKills / (float)Abilities.RepairKills) : 0f;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        shooting = GetComponent<PlayerShooting>();
        energy = GetComponent<PlayerSpecialEnergy>();
        AbilityShot.Prewarm(64);
    }

    private void OnEnable()
    {
        Current = this;
        Abilities.Changed += Refresh;
        shooting.WeaponSwitched += OnGunSwitched;
        Abilities.SetGun(shooting.Weapon);
        Refresh();
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        Abilities.Changed -= Refresh;
        shooting.WeaponSwitched -= OnGunSwitched;
        Clear();
        foreach (SupportWeapon w in order) w.Remove();
        if (bubble != null) bubble.Despawn();
        if (idleSign != null) idleSign.Despawn();
        if (field != null) field.Despawn();
        bubble = idleSign = field = null;
    }

    private void OnGunSwitched(WeaponType type) => Abilities.SetGun(type);

    /// <summary>새로 얻은 보조 무기를 꺼냄</summary>
    private void Refresh()
    {
        foreach (AbilityId id in Abilities.Weapons)
        {
            if (supports.ContainsKey(id)) continue;
            SupportWeapon w = SupportWeapon.Create(id, this);
            supports.Add(id, w);
            order.Add(w);
        }
        if (Abilities.Has(AbilityId.Shield) && !ShieldReady && shieldTimer <= 0f) RaiseShield();
    }

    /// <summary>싸우는 중인지 (보조 무기가 쏘고, 카드가 뜰 수 있는 때)</summary>
    private bool Fighting => health.IsAlive && !GameFlow.InCutscene && !GameManager.IsStageCleared && !ScreenFader.IsBusy;

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        float dt = Time.deltaTime;
        bool fighting = Fighting;
        if (GameManager.IsStageCleared) Clear();
        TickMotion(dt, fighting);
        foreach (SupportWeapon w in order) w.Tick(dt, fighting);
        MoveShards(dt);
        TickBursts();
        TickNerve(dt);
        TickShield(dt, fighting);
        TickField(dt);

        pendingFor = Abilities.Pending > 0 ? pendingFor + dt : 0f;
        if (pendingFor > OpenDelay && fighting && CanOpen) StartCoroutine(LevelUp());
    }

    /// <summary>날아가던 것을 모두 거둠 (보스를 넘긴 뒤)</summary>
    private void Clear()
    {
        foreach (SupportWeapon w in order) w.Clear();
        foreach (AbilityShot s in shards) s.Despawn();
        shards.Clear();
        shardPool = 0f;
        bursts.Clear();
    }

    /// <summary>한자리에 머문 시간을 재고, 자동 조준이 꺼지면 기체 위에 움직이라는 표시를 띄움</summary>
    private void TickMotion(float dt, bool fighting)
    {
        Vector2 now = transform.position;
        if (!fighting || (now - anchor).sqrMagnitude > StillRange * StillRange)
        {
            anchor = now;
            stillFor = 0f;
        }
        else stillFor += dt;

        bool show = IsIdle && order.Count > 0 && AbilityArt.Instance.idleSign != null;
        if (show && idleSign == null) idleSign = AbilityShot.Spawn(AbilityArt.Instance.idleSign, now, 7);
        if (idleSign == null) return;
        if (!show)
        {
            idleSign.Despawn();
            idleSign = null;
            return;
        }
        idleSign.Age += dt;
        idleSign.Position = now + new Vector2(0.12f * Mathf.Sin(idleSign.Age * 7f), 1.05f);
        idleSign.Color = new Color(1f, 1f, 1f, Mathf.Clamp01(idleSign.Age * 5f) * (0.75f + 0.25f * Mathf.Sin(idleSign.Age * 9f)));
    }

    /// <summary>SLOW FIELD의 범위를 옅은 고리로 보여 줌 (탄을 느리게 하는 일은 EnemyBulletController2D가 함)</summary>
    private void TickField(float dt)
    {
        bool show = Abilities.Has(AbilityId.Slow) && AbilityArt.Instance.slowField != null;
        if (show && field == null) field = AbilityShot.Spawn(AbilityArt.Instance.slowField, transform.position, -1);
        if (field == null) return;
        field.Age += dt;
        field.Position = transform.position;
        field.Turn(14f * dt);
        field.Size(Abilities.SlowReach * 2f / field.SpriteSize.x);
        field.Color = new Color(1f, 1f, 1f, 0.3f + 0.08f * Mathf.Sin(field.Age * 2.4f));
    }

    private void TickNerve(float dt)
    {
        if (!Abilities.Has(AbilityId.Nerve)) { lastGraze = ScoreKeeper.Graze; return; }
        int gained = ScoreKeeper.Graze - lastGraze;
        lastGraze = ScoreKeeper.Graze;
        if (gained > 0)
        {
            nerve = Mathf.Min(MaxNerve, nerve + gained);
            nerveLeft = NerveTime;
            return;
        }
        nerveLeft -= dt;
        if (nerveLeft <= 0f) nerve = Mathf.Max(0f, nerve - 6f * dt);
    }

    private void TickBursts()
    {
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            Burst b = bursts[i];
            if (Time.time < b.time) continue;
            bursts.RemoveAt(i);
            Effects.Shockwave(b.at, b.radius * 2f, new Color(1f, 0.6f, 0.25f, 0.8f), 0.28f);
            Effects.Glow(b.at, b.radius * 1.8f, new Color(1f, 0.6f, 0.25f, 0.6f), 0.16f);
            Blast(b.at, b.radius, b.damage, (int)AbilityId.Chain);
        }
    }

    /// <summary>적을 쓰러뜨림: 폭발을 예약하고, 하트를 되찾을 처치를 셈</summary>
    public static void OnKill(Enemy enemy)
    {
        Arsenal a = Current;
        if (a == null) return;
        if (Abilities.ChainShare > 0f && a.bursts.Count < 12)
            a.bursts.Add(new Burst { at = enemy.transform.position, damage = enemy.maxHealth * Abilities.ChainShare, radius = 1.5f + enemy.Radius * 0.5f, time = Time.time + 0.1f });

        if (Abilities.RepairKills == 0 || !a.health.CanGainHeart) return;
        if (++a.repairKills < Abilities.RepairKills) return;
        a.repairKills = 0;
        if (!a.health.GainHeart()) return;
        Effects.Shockwave(a.transform.position, 3f, new Color(0.5f, 1f, 0.6f, 0.9f), 0.4f);
        SpellHud.Message("REPAIRED!", "LIFE +1", new Color(0.55f, 1f, 0.65f));
        BGMManager.Instance?.PlaySFX(ProceduralSfx.HeartUp, 0.55f);
    }

    // ───────────── 카드 고르기 ─────────────

    private bool CanOpen => !Choosing && !health.IsHitPending && !shooting.IsLaserFiring && !PauseManager.IsPaused && WeaponSelect.Current == null &&
                            !(Endless.IsBossWave(Endless.Wave) && Enemy.AliveCount == 0);   // 보스를 막 잡았으면 보상 화면에서 함께

    /// <summary>싸움을 멈추고 카드를 고르게 함. 쌓인 레벨만큼 이어서 고른다</summary>
    private IEnumerator LevelUp()
    {
        Choosing = true;
        float speed = Time.timeScale;
        Time.timeScale = 0f;
        while (Abilities.Pending > 0)
        {
            Abilities.TakePending();
            yield return Choose(false);
        }
        health.Protect(ResumeShield);
        pendingFor = 0f;

        // 손을 다시 올릴 틈이 있게 천천히 돌아옴. 그사이 다른 것이 시간을 멈추거나 바꾸면 맡김
        float set = 0f;
        for (float t = 0f; t < ResumeTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            if (!Mathf.Approximately(Time.timeScale, set)) break;
            Time.timeScale = set = speed * Mathf.Lerp(0.15f, 1f, Ease.InQuad(t / ResumeTime));
            yield return null;
        }
        if (Mathf.Approximately(Time.timeScale, set)) Time.timeScale = speed;
        Choosing = false;   // 느려진 속도를 원래 속도로 여기지 않도록, 다 돌아온 뒤에야 다음 카드를 엶
    }

    /// <summary>보스를 잡은 보상: 보라색 이상의 카드 한 장. 남은 레벨업도 여기서 마저 고른다</summary>
    public IEnumerator Reward()
    {
        Choosing = true;
        yield return Choose(true);
        while (Abilities.Pending > 0)
        {
            Abilities.TakePending();
            yield return Choose(false);
        }
        Choosing = false;
    }

    private IEnumerator Choose(bool reward)
    {
        yield return AbilitySelect.Choose(() => Abilities.Offer(3, reward, health.CanGainHeart, !shooting.IsSpecialReady), reward, Take);
    }

    /// <summary>고른 카드를 적용</summary>
    public void Take(AbilityCard card)
    {
        Abilities.Apply(card);
        switch (card.kind)
        {
            case AbilityCardKind.Heart: health.GainHeart(); break;
            case AbilityCardKind.Charge: energy.GainEnergy(); break;
            case AbilityCardKind.Bounty: ScoreKeeper.AddBonus(Abilities.BountyValue(card.gain)); break;
            case AbilityCardKind.Evolve:
                Effects.Shockwave(transform.position, 7f, new Color(1f, 0.85f, 0.4f, 0.9f), 0.6f);
                CameraShake.Add(0.35f);
                break;
        }
    }

    // ───────────── 피해 주기 ─────────────

    /// <summary>적에게 피해를 줌. 무한 모드에서는 치명타와 부식이 함께 걸린다. source는 무기 번호 (AbilityId 또는 Abilities.Gun)</summary>
    public static void Strike(IDamageable target, float damage, int source)
    {
        if (Current == null || !(target is Enemy enemy))
        {
            target.TakeDamage(damage);
            return;
        }
        if (!enemy.IsAlive) return;
        float crit = Abilities.CritChance;
        if (crit > 0f && Random.value < crit)
        {
            damage *= Abilities.CritPower;
            if (Time.time >= Current.nextCrit)
            {
                Current.nextCrit = Time.time + 0.07f;
                Effects.Glow(enemy.transform.position, 1.1f, new Color(1f, 0.82f, 0.25f, 0.85f), 0.14f);
            }
        }
        float acid = Abilities.AcidRate;
        if (acid > 0f) enemy.Corrode(acid);
        if (enemy.Targetable) Abilities.Dealt[source] += Mathf.Min(damage, enemy.Health);
        enemy.TakeDamage(damage);
        if (enemy.Targetable && enemy.Health < enemy.maxHealth * enemy.FinishShare * Abilities.FinishRatio) Finish(enemy);
    }

    /// <summary>FINISHER: 얼마 남지 않은 적을 바로 쓰러뜨림</summary>
    private static void Finish(Enemy enemy)
    {
        Abilities.Dealt[(int)AbilityId.Finisher] += enemy.Health;
        Effects.Glow(enemy.transform.position, 1.6f, new Color(1f, 0.25f, 0.3f, 0.9f), 0.18f);
        enemy.TakeDamage(enemy.Health + 1f);
    }

    /// <summary>주무기 총알이 맞음: 피해를 주고, SPLIT이 있으면 파편을 튀김</summary>
    public static void GunHit(IDamageable target, float damage, Vector2 at)
    {
        Strike(target, damage, Abilities.Gun);
        if (Current != null) Current.Shatter(damage * Abilities.SplitShare, at, target as Enemy);
    }

    /// <summary>파편이 될 피해를 모았다가, 너무 잦지 않게 몇 조각으로 나눠 튀김</summary>
    public void Shatter(float damage, Vector2 at, Enemy from)
    {
        if (damage <= 0f) return;
        shardPool += damage;
        if (Time.time < nextShard || shards.Count > MaxShards - ShardBurst) return;
        nextShard = Time.time + ShardGap;
        float angle = Random.Range(0f, 360f);
        for (int i = 0; i < ShardBurst; i++)
        {
            Vector2 way = Quaternion.Euler(0f, 0f, angle + i * 360f / ShardBurst) * Vector2.up;
            AbilityShot shard = AbilityShot.Spawn(AbilityArt.Instance.shard, at + way * 0.2f, 3);
            Enemy other = Targets.Random(from, at, 6f);
            // 다른 적이 없으면 절반의 피해로 같은 적에게 되돌아감
            shard.Target = other != null ? other : from;
            shard.Power = shardPool / ShardBurst * (other != null ? 1f : 0.5f);
            shard.Velocity = way * ShardSpeed;
            shard.Point(way);
            shards.Add(shard);
        }
        shardPool = 0f;
    }

    private void MoveShards(float dt)
    {
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shards[i];
            s.Age += dt;
            bool aimed = s.Target != null && s.Target.Targetable;
            if (aimed) s.Velocity = Vector2.MoveTowards(s.Velocity, ((Vector2)s.Target.transform.position - s.Position).normalized * ShardSpeed, 95f * dt);
            s.Position += s.Velocity * dt;
            s.Point(s.Velocity);
            bool hit = aimed && s.Age > 0.1f && ((Vector2)s.Target.transform.position - s.Position).sqrMagnitude < Square(s.Target.Radius + 0.15f);
            if (hit)
            {
                Effects.Impact(s.Position, new Color(1f, 0.75f, 0.4f));
                Strike(s.Target, s.Power, (int)AbilityId.Split);
            }
            if (!hit && s.Age < ShardLife && !Playfield.IsOutside(s.Position, 0.3f)) continue;
            s.Despawn();
            shards.RemoveAt(i);
        }
    }

    /// <summary>둥근 범위 안의 모든 적에게 피해</summary>
    public static void Blast(Vector2 at, float radius, float damage, int source)
    {
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = all.Count - 1; i >= 0; i--)
            if (all[i].Targetable && ((Vector2)all[i].transform.position - at).sqrMagnitude < Square(radius + all[i].Radius)) Strike(all[i], damage, source);
    }

    public static float Square(float x) => x * x;

    // ───────────── 보호막 ─────────────

    /// <summary>맞았을 때: 보호막이 있으면 대신 깨지고 true</summary>
    public static bool AbsorbHit()
    {
        if (Current == null || !Current.ShieldReady) return false;
        Current.BreakShield();
        return true;
    }

    private void RaiseShield()
    {
        ShieldReady = true;
        shieldTimer = 0f;
        Effects.Shockwave(transform.position, 2f, new Color(0.45f, 0.85f, 1f, 0.7f), 0.35f);
    }

    private void BreakShield()
    {
        ShieldReady = false;
        shieldTimer = 0.001f;
        Effects.Shockwave(transform.position, 3.4f, new Color(0.45f, 0.85f, 1f, 0.95f), 0.4f);
        Effects.Glow(transform.position, 2.6f, new Color(0.45f, 0.85f, 1f, 0.8f), 0.25f);
        CameraShake.Add(0.2f);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.ShieldBreak, 0.6f);
    }

    private void TickShield(float dt, bool fighting)
    {
        if (!Abilities.Has(AbilityId.Shield)) return;
        if (!ShieldReady && fighting)
        {
            shieldTimer += dt;
            if (shieldTimer >= Abilities.ShieldTime)
            {
                RaiseShield();
                BGMManager.Instance?.PlaySFX(ProceduralSfx.HeartUp, 0.3f);
            }
        }
        if (ShieldReady != (bubble != null))
        {
            if (ShieldReady) bubble = AbilityShot.Spawn(AbilityArt.Instance.bubble, transform.position, 1);
            else { bubble.Despawn(); bubble = null; }
        }
        if (bubble == null) return;
        bubble.Age += dt;
        bubble.Position = transform.position;
        bubble.Size(1f + 0.04f * Mathf.Sin(bubble.Age * 4f));
        bubble.Color = new Color(1f, 1f, 1f, 0.6f + 0.2f * Mathf.Sin(bubble.Age * 4f));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;
}

/// <summary>
/// 보조 무기가 노릴 적을 고르는 방법. 자동 조준은 기체 앞쪽(좌우 SightWidth 안)에 있는 적만 노리므로,
/// 가만히 서서 화면 전체를 잡을 수 없고 적 아래로 움직여야 한다.
/// </summary>
public static class Targets
{
    /// <summary>자동 조준이 닿는 자리에 있는지</summary>
    public static bool InSight(Enemy e)
    {
        if (Arsenal.Current == null) return true;
        return Mathf.Abs(e.transform.position.x - Arsenal.Current.transform.position.x) < Arsenal.SightWidth + e.Radius * 0.5f;
    }

    /// <summary>자동 조준이 닿는 적 가운데 from에서 가장 가까운 적</summary>
    public static Enemy NearestInSight(Vector2 from)
    {
        Enemy best = null;
        float bestDistance = float.MaxValue;
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = 0; i < all.Count; i++)
        {
            Enemy e = all[i];
            if (!e.Targetable || !InSight(e)) continue;
            float d = ((Vector2)e.transform.position - from).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = e; }
        }
        return best;
    }

    /// <summary>자동 조준이 닿는 아무 적</summary>
    public static Enemy RandomInSight()
    {
        Enemy picked = null;
        int seen = 0;
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = 0; i < all.Count; i++)
            if (all[i].Targetable && InSight(all[i]) && UnityEngine.Random.Range(0, ++seen) == 0) picked = all[i];
        return picked;
    }

    /// <summary>자동 조준이 닿는 적이 있는지</summary>
    public static bool AnyInSight
    {
        get
        {
            IReadOnlyList<Enemy> all = Enemy.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Targetable && InSight(all[i])) return true;
            return false;
        }
    }

    /// <summary>가장 가까운 적 (없으면 null)</summary>
    public static Enemy Nearest(Vector2 from, float reach = 99f, ICollection<Enemy> except = null)
    {
        Enemy best = null;
        float bestDistance = reach * reach;
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = 0; i < all.Count; i++)
        {
            Enemy e = all[i];
            if (!e.Targetable || except != null && except.Contains(e)) continue;
            float d = ((Vector2)e.transform.position - from).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = e; }
        }
        return best;
    }

    /// <summary>자동 조준이 닿는 가장 튼튼한 적</summary>
    public static Enemy Toughest()
    {
        Enemy best = null;
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = 0; i < all.Count; i++)
            if (all[i].Targetable && InSight(all[i]) && (best == null || all[i].Health > best.Health)) best = all[i];
        return best;
    }

    /// <summary>아무 적이나 (from에서 reach 안, except 제외)</summary>
    public static Enemy Random(Enemy except = null, Vector2 from = default, float reach = 99f)
    {
        Enemy picked = null;
        int seen = 0;
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = 0; i < all.Count; i++)
        {
            Enemy e = all[i];
            if (e == except || !e.Targetable || ((Vector2)e.transform.position - from).sqrMagnitude > reach * reach) continue;
            if (UnityEngine.Random.Range(0, ++seen) == 0) picked = e;
        }
        return picked;
    }

    public static bool Any
    {
        get
        {
            IReadOnlyList<Enemy> all = Enemy.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Targetable) return true;
            return false;
        }
    }
}
