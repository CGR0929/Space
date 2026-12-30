using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 주무기와 함께 알아서 싸우는 보조 무기 하나. 공격 간격마다 Fire를 부르고, 날아가는 것은 Move에서 움직인다.
/// 힘은 레벨(1~5)과 진화로 정해지고, 여기에 공격력·계열 세트·공격 속도 능력이 곱해진다.
/// 적의 탄은 지우지 않는다. 저절로 도는 무기가 탄을 지우면 피할 일이 없어져 탄막 게임이 되지 않는다.
/// </summary>
public abstract class SupportWeapon
{
    public AbilityId Id { get; private set; }
    protected Arsenal Owner { get; private set; }
    protected readonly List<AbilityShot> shots = new List<AbilityShot>();

    private float timer = 0.4f;

    public static SupportWeapon Create(AbilityId id, Arsenal owner)
    {
        SupportWeapon w = id switch
        {
            AbilityId.Drone => new DroneWeapon(),
            AbilityId.Saw => new SawWeapon(),
            AbilityId.Boomerang => new BoomerangWeapon(),
            AbilityId.Rocket => new RocketWeapon(),
            AbilityId.Meteor => new MeteorWeapon(),
            AbilityId.Mine => new MineWeapon(),
            AbilityId.Thunder => new ThunderWeapon(),
            AbilityId.Beam => new BeamWeapon(),
            AbilityId.Orbit => new OrbitWeapon(),
            AbilityId.Flak => new FlakWeapon(),
            AbilityId.Hole => new HoleWeapon(),
            _ => new FrostWeapon(),
        };
        w.Id = id;
        w.Owner = owner;
        return w;
    }

    /// <summary>그 단계(레벨 1~5 = 0~4, 진화 = 5)의 어림 화력. 카드에 "POWER +38%"처럼 적을 때 비교용</summary>
    public static float StrengthOf(AbilityId id, int rank) => Create(id, null).Strength(rank);
    protected abstract float Strength(int rank);

    protected bool Evolved => Abilities.IsEvolved(Id);
    /// <summary>표에서 읽을 자리: 레벨 1~5 = 0~4, 진화 = 5</summary>
    protected int Rank => Evolved ? 5 : Mathf.Max(0, Abilities.LevelOf(Id) - 1);
    /// <summary>MULTI SHOT으로 더 나가는 수</summary>
    protected static int Extra => Abilities.LevelOf(AbilityId.Multi) >= 5 ? 2 : Abilities.LevelOf(AbilityId.Multi) >= 3 ? 1 : 0;
    protected Vector2 Ship => Owner.transform.position;
    protected Sprite Art => AbilityArt.Instance.Shot(Id);

    /// <summary>공격 간격 (초, 공격 속도 능력을 곱하기 전)</summary>
    protected abstract float Cooldown { get; }
    protected abstract void Fire();
    protected virtual void Move(float dt) { }

    /// <summary>쏠 때가 됐는지: 조준하는 무기는 기체 앞쪽에 적이 있어야 쏨</summary>
    protected virtual bool HasTarget => Targets.AnyInSight;

    public void Tick(float dt, bool fighting)
    {
        timer -= dt * Abilities.Haste * (Arsenal.IsIdle ? Arsenal.IdleHaste : 1f);
        if (timer <= 0f && fighting && HasTarget)
        {
            timer = Cooldown;
            Fire();
        }
        Move(dt);
    }

    /// <summary>날아가던 것을 거둠</summary>
    public virtual void Clear()
    {
        foreach (AbilityShot s in shots) s.Despawn();
        shots.Clear();
    }

    /// <summary>무기를 완전히 치움 (기체가 사라질 때)</summary>
    public virtual void Remove() => Clear();

    protected void Strike(Enemy enemy, float damage) => Arsenal.Strike(enemy, damage * Abilities.PowerOf(Abilities.Get(Id).family), (int)Id);
    protected void Blast(Vector2 at, float radius, float damage) => Arsenal.Blast(at, radius, damage * Abilities.PowerOf(Abilities.Get(Id).family), (int)Id);

    protected AbilityShot Spawn(Sprite sprite, Vector2 at, int order = 3, Material material = null)
    {
        AbilityShot s = AbilityShot.Spawn(sprite, at, order, material);
        shots.Add(s);
        return s;
    }

    protected void Drop(int index)
    {
        shots[index].Despawn();
        shots.RemoveAt(index);
    }

    /// <summary>점에 닿은 적 (없으면 null)</summary>
    protected static Enemy Touching(Vector2 at, float radius)
    {
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = 0; i < all.Count; i++)
            if (all[i].Targetable && ((Vector2)all[i].transform.position - at).sqrMagnitude < Arsenal.Square(radius + all[i].Radius)) return all[i];
        return null;
    }

    /// <summary>닿은 적 모두에게, 같은 적은 gap초마다 한 번씩 피해</summary>
    protected bool Grind(AbilityShot shot, float radius, float damage, float gap)
    {
        bool touched = false;
        IReadOnlyList<Enemy> all = Enemy.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            Enemy e = all[i];
            if (!e.Targetable || ((Vector2)e.transform.position - shot.Position).sqrMagnitude > Arsenal.Square(radius + e.Radius)) continue;
            touched = true;
            if (shot.Hits.TryGetValue(e, out float next) && Time.time < next) continue;
            shot.Hits[e] = Time.time + gap;
            Effects.Impact(Vector2.Lerp(shot.Position, e.transform.position, 0.6f), new Color(1f, 0.9f, 0.6f));
            Strike(e, damage);
        }
        return touched;
    }

    protected static void Play(AudioClip clip, float volume) => BGMManager.Instance?.PlaySFX(clip, volume);

    /// <summary>터지는 효과 (여러 개가 한꺼번에 터져도 화면을 가리지 않게 옅게)</summary>
    protected static void Boom(Vector2 at, float radius, Color color)
    {
        Effects.Shockwave(at, radius * 2f, new Color(color.r, color.g, color.b, 0.7f), 0.28f);
        Effects.Glow(at, radius * 1.8f, new Color(color.r, color.g, color.b, 0.55f), 0.16f);
    }
}

// ═════════════ TECH ═════════════

/// <summary>호위 드론: 기체 옆을 따라다니며 가까운 적을 조준해 쏨</summary>
public class DroneWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 1, 2, 2, 3, 4 };
    private static readonly float[] damage = { 2.6f, 3.8f, 2.9f, 3.8f, 3.5f, 3.9f };
    private static readonly Vector2[] seats =
    {
        new Vector2(-1.05f, 0.1f), new Vector2(1.05f, 0.1f), new Vector2(-1.65f, -0.45f), new Vector2(1.65f, -0.45f), new Vector2(-2.2f, -1f), new Vector2(2.2f, -1f),
    };
    private const float Speed = 16f;
    private readonly List<AbilityShot> drones = new List<AbilityShot>();

    protected override float Strength(int rank) => count[rank] * damage[rank] / (rank == 5 ? 0.36f : 0.5f);
    protected override float Cooldown => Evolved ? 0.36f : 0.5f;

    protected override void Fire()
    {
        foreach (AbilityShot drone in drones)
        {
            Enemy target = Targets.NearestInSight(drone.Position);
            if (target == null) return;
            Vector2 way = ((Vector2)target.transform.position - drone.Position).normalized;
            AbilityShot s = Spawn(Evolved ? AbilityArt.Instance.evolvedDroneShot : AbilityArt.Instance.droneShot, drone.Position + way * 0.3f, 1);
            s.Velocity = way * Speed;
            s.Point(way);
        }
    }

    protected override void Move(float dt)
    {
        int want = Mathf.Min(seats.Length, count[Rank] + Extra);
        while (drones.Count < want) drones.Add(AbilityShot.Spawn(Art, Ship, 2));
        for (int i = 0; i < drones.Count; i++)
        {
            AbilityShot d = drones[i];
            d.Age += dt;
            Vector2 seat = Ship + seats[i] + Vector2.up * (0.08f * Mathf.Sin(d.Age * 3f + i * 1.7f));
            Vector2 p = Vector2.Distance(d.Position, seat) > 5f ? seat : Vector2.Lerp(d.Position, seat, 1f - Mathf.Exp(-11f * dt));
            d.Position = p;
            d.Color = Arsenal.IsIdle ? new Color(0.45f, 0.45f, 0.55f) : Color.white;
        }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Position += s.Velocity * dt;
            Enemy hit = Touching(s.Position, 0.14f);
            if (hit != null)
            {
                Effects.Impact(s.Position, new Color(1f, 0.85f, 0.4f));
                Strike(hit, damage[Rank]);
            }
            if (hit != null || Playfield.IsOutside(s.Position, 0.4f)) Drop(i);
        }
        if (Evolved) foreach (AbilityShot d in drones) d.Swap(Art);
    }

    public override void Remove()
    {
        base.Remove();
        foreach (AbilityShot d in drones) d.Despawn();
        drones.Clear();
    }
}

/// <summary>톱날: 벽에 튕기며 적을 갈아 버림. 진화하면 더 많은 톱날이 화면을 휩씀</summary>
public class SawWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 1, 2, 2, 3, 4 };
    private static readonly float[] damage = { 2.3f, 3.1f, 2f, 2.6f, 2.4f, 3.2f };
    private const float Speed = 8.5f, Life = 4.2f, Gap = 0.22f, Reach = 0.42f;

    protected override float Strength(int rank) => count[rank] * damage[rank];
    protected override float Cooldown => 5f;

    protected override void Fire()
    {
        int n = count[Rank] + Extra;
        for (int i = 0; i < n; i++)
        {
            AbilityShot s = Spawn(Art, Ship + Vector2.up * 0.4f);
            s.Velocity = Quaternion.Euler(0f, 0f, (i - (n - 1) * 0.5f) * 32f + Random.Range(-8f, 8f)) * Vector2.up * Speed;
        }
        Play(ProceduralSfx.Dash, 0.18f);
    }

    protected override void Move(float dt)
    {
        Rect field = Playfield.Bounds;
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            // 적을 갈고 있을 때는 천천히 지나가 여러 번 맞힘
            bool grinding = Grind(s, Reach, damage[Rank], Gap);
            Vector2 p = s.Position + s.Velocity * (dt * (grinding ? 0.3f : 1f));
            Vector2 v = s.Velocity;
            bool bounced = false;
            if (p.x < field.xMin + 0.4f && v.x < 0f || p.x > field.xMax - 0.4f && v.x > 0f) { v.x = -v.x; bounced = true; }
            if (p.y < field.yMin + 0.4f && v.y < 0f || p.y > field.yMax - 0.4f && v.y > 0f) { v.y = -v.y; bounced = true; }
            if (bounced)
            {
                // 튕길 때마다 적 쪽으로 조금 꺾여서 헛돌지 않게
                Enemy next = Targets.RandomInSight();
                if (next != null) v = Vector2.Lerp(v.normalized, ((Vector2)next.transform.position - p).normalized, 0.5f).normalized * Speed;
            }
            s.Velocity = v;
            s.Position = p;
            s.Turn(-720f * dt);
            if (s.Age > Life) { Effects.Impact(p); Drop(i); }
        }
    }
}

/// <summary>부메랑: 던지면 돌아오면서 한 번 더 맞힘</summary>
public class BoomerangWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 1, 2, 2, 3, 4 };
    private static readonly float[] damage = { 3.8f, 5.2f, 4.2f, 5.5f, 5.4f, 5.6f };
    private const float OutTime = 0.62f, Reach = 0.6f;

    protected override float Strength(int rank) => count[rank] * damage[rank] * (rank == 5 ? 1.9f : 1f);
    protected override float Cooldown => Evolved ? 1.6f : 1.9f;

    protected override void Fire()
    {
        Enemy target = Targets.NearestInSight(Ship);
        Vector2 aim = target != null ? ((Vector2)target.transform.position - Ship).normalized : Vector2.up;
        // 표적을 지나서 돌아올 만큼 멀리 던짐
        float far = Mathf.Clamp(target != null ? Vector2.Distance(target.transform.position, Ship) + 1.8f : 0f, 6f, 13f);
        int n = count[Rank] + Extra;
        for (int i = 0; i < n; i++)
        {
            AbilityShot s = Spawn(Art, Ship);
            s.Velocity = Quaternion.Euler(0f, 0f, (i - (n - 1) * 0.5f) * 18f) * aim * far;
            if (Evolved) s.Size(1.35f);
        }
        Play(ProceduralSfx.Dash, 0.14f);
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            if (s.Mode == 0)
            {
                // 처음에 빠르고 끝에서 멈춤. Velocity는 끝까지 간 자리
                s.Position += s.Velocity * (Mathf.Clamp01(1f - s.Age / OutTime) * 2f / OutTime * dt);
                if (s.Age >= OutTime) { s.Mode = 1; s.Hits.Clear(); }
            }
            else
            {
                float speed = Mathf.Min(20f, (s.Age - OutTime) * 34f);
                s.Position = Vector2.MoveTowards(s.Position, Ship, speed * dt);
            }
            s.Turn(-1080f * dt);
            // 가는 길과 오는 길에 한 번씩 (진화하면 지나는 동안 계속)
            Grind(s, Evolved ? Reach * 1.4f : Reach, damage[Rank], Evolved ? 0.25f : 9f);
            if (s.Mode == 1 && (s.Position - Ship).sqrMagnitude < 0.2f || s.Age > 4f) Drop(i);
        }
    }
}

// ═════════════ BLAST ═════════════

/// <summary>로켓: 가장 튼튼한 적을 쫓아가 터짐. 진화하면 터질 때 파편이 튐</summary>
public class RocketWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 1, 2, 2, 3, 5 };
    private static readonly float[] damage = { 7f, 10f, 7.5f, 10f, 9.5f, 10f };
    private static readonly float[] radius = { 1.1f, 1.2f, 1.3f, 1.4f, 1.5f, 1.7f };

    protected override float Strength(int rank) => count[rank] * damage[rank] * (0.6f + 0.4f * radius[rank]) * (rank == 5 ? 1.5f : 1f);
    protected override float Cooldown => 2.4f;

    protected override void Fire()
    {
        int n = count[Rank] + Extra;
        for (int i = 0; i < n; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            AbilityShot s = Spawn(Art, Ship + new Vector2(side * 0.4f, 0f));
            s.Velocity = Quaternion.Euler(0f, 0f, -side * (35f + 18f * (i / 2))) * Vector2.up * 4f;
            s.Point(s.Velocity);
            s.Target = i == 0 ? Targets.Toughest() : Targets.RandomInSight();
        }
        Play(ProceduralSfx.Shot(WeaponType.Homing), 0.22f);
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            if (s.Target == null || !s.Target.Targetable) s.Target = Targets.NearestInSight(s.Position);
            float speed = Mathf.Min(14f, 4f + 13f * s.Age);
            Vector2 way = s.Velocity.normalized;
            if (s.Target != null) way = Vector3.RotateTowards(way, ((Vector2)s.Target.transform.position - s.Position).normalized, (3f + 5f * s.Age) * dt, 0f);
            s.Velocity = way * speed;
            s.Position += s.Velocity * dt;
            s.Point(way);
            bool hit = Touching(s.Position, 0.12f) != null;
            if (hit || s.Age > 3f)
            {
                Boom(s.Position, radius[Rank], new Color(1f, 0.6f, 0.25f));
                Enemy near = Targets.Nearest(s.Position, 1.5f);
                Blast(s.Position, radius[Rank], damage[Rank]);
                if (Evolved) Owner.Shatter(damage[Rank] * 0.5f * Abilities.PowerOf(AbilityFamily.Blast), s.Position, near);
                Play(ProceduralSfx.Shot(WeaponType.Cannon), 0.14f);
            }
            if (hit || s.Age > 3f || Playfield.IsOutside(s.Position, 1.5f)) Drop(i);
        }
    }
}

/// <summary>운석: 적이 있는 자리에 떨어져 넓게 터짐</summary>
public class MeteorWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 1, 2, 2, 3, 5 };
    private static readonly float[] damage = { 11f, 15f, 12f, 16f, 16f, 19f };
    private static readonly float[] radius = { 1.35f, 1.5f, 1.6f, 1.75f, 1.9f, 2.3f };
    private const float Fall = 0.55f;
    private static readonly Vector2 from = new Vector2(2.6f, 7.5f);

    protected override float Strength(int rank) => count[rank] * damage[rank] * (0.6f + 0.4f * radius[rank]);
    protected override float Cooldown => 3.5f;

    protected override void Fire()
    {
        int n = count[Rank] + Extra;
        for (int i = 0; i < n; i++)
        {
            Enemy target = Targets.RandomInSight();
            if (target == null) return;
            AbilityShot s = Spawn(Art, (Vector2)target.transform.position + from, 5);
            s.Origin = target.transform.position;
            s.Target = target;
            s.Age = -0.13f * i;
            s.Color = Color.clear;
        }
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            if (s.Age < 0f) continue;
            if (s.Mode == 0)
            {
                s.Mode = 1;
                s.Color = Color.white;
                // 떨어질 자리를 먼저 보여 줌
                Effects.Shockwave(s.Origin, radius[Rank] * 1.6f, new Color(1f, 0.55f, 0.2f, 0.4f), Fall);
            }
            // 떨어지는 동안에도 표적을 조금 따라감
            if (s.Target != null && s.Target.Targetable) s.Origin = Vector2.Lerp(s.Origin, s.Target.transform.position, 1f - Mathf.Exp(-3f * dt));
            float k = Mathf.Clamp01(s.Age / Fall);
            s.Position = s.Origin + from * (1f - k * k);
            if (k < 1f) continue;
            Boom(s.Origin, radius[Rank], new Color(1f, 0.5f, 0.2f));
            Effects.Sparks(s.Origin, 0.8f);
            CameraShake.Add(Evolved ? 0.1f : 0.07f);
            Blast(s.Origin, radius[Rank], damage[Rank]);
            Play(ProceduralSfx.Shot(WeaponType.Cannon), 0.2f);
            Drop(i);
        }
    }
}

/// <summary>기뢰: 적이 다니는 길목으로 날아가 있다가 다가오면 터짐</summary>
public class MineWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 2, 2, 3, 3, 5 };
    private static readonly float[] damage = { 11f, 8.5f, 11f, 9.5f, 11.5f, 9.2f };
    private static readonly float[] radius = { 1.3f, 1.4f, 1.55f, 1.7f, 1.85f, 2.05f };
    private const float FlyTime = 0.5f, Life = 9f, Trigger = 0.55f;
    private const int MaxMines = 12;

    protected override float Strength(int rank) => count[rank] * damage[rank] * (0.6f + 0.4f * radius[rank]) / (rank == 5 ? 2.3f : 2.8f);
    protected override float Cooldown => Evolved ? 2.3f : 2.8f;

    protected override void Fire()
    {
        int n = Mathf.Min(count[Rank] + Extra, MaxMines - shots.Count);
        for (int i = 0; i < n; i++)
        {
            Enemy target = Targets.RandomInSight();
            if (target == null) return;
            Vector2 goal = (Vector2)target.transform.position + Random.insideUnitCircle * 1.6f;
            goal.y = Mathf.Max(goal.y, Playfield.Bounds.center.y - 1.5f);
            AbilityShot s = Spawn(Art, Ship);
            s.Origin = Ship;
            s.Velocity = Playfield.Clamp(goal, Vector2.one * 0.6f);   // 여기서는 자리 잡을 곳
        }
        Play(ProceduralSfx.Gem, 0.12f);
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            float k = Mathf.Clamp01(s.Age / FlyTime);
            s.Position = Vector2.Lerp(s.Origin, s.Velocity, Ease.OutCubic(k));
            s.Turn(60f * dt);
            s.Size(k < 1f ? Mathf.Lerp(0.5f, 1f, k) : 1f + 0.06f * Mathf.Sin(s.Age * 9f));
            if (k < 1f) continue;
            if (Touching(s.Position, Trigger) == null && s.Age < Life) continue;
            Boom(s.Position, radius[Rank], new Color(1f, 0.42f, 0.32f));
            Effects.Sparks(s.Position, 0.6f);
            Blast(s.Position, radius[Rank], damage[Rank]);
            Play(ProceduralSfx.Shot(WeaponType.Cannon), 0.15f);
            Drop(i);
        }
    }
}

// ═════════════ ENERGY ═════════════

/// <summary>번개: 가까운 적에게 내리꽂힌 뒤 옆의 적으로 이어짐</summary>
public class ThunderWeapon : SupportWeapon
{
    private static readonly int[] chain = { 2, 3, 4, 5, 6, 9 };
    private static readonly float[] damage = { 4f, 4.8f, 5.4f, 6.2f, 7.4f, 8f };
    private const float Hop = 4.2f, Show = 0.2f;
    private readonly List<Enemy> struck = new List<Enemy>();

    protected override float Strength(int rank) => chain[rank] * damage[rank] / (rank == 5 ? 1.4f : 1.8f);
    protected override float Cooldown => Evolved ? 1.4f : 1.8f;

    protected override void Fire()
    {
        struck.Clear();
        Vector2 from = Ship + Vector2.up * 0.4f;
        int links = chain[Rank] + Extra * 2;
        Enemy next = Targets.RandomInSight();
        for (int i = 0; i < links; i++)
        {
            // 옆에 다른 적이 없으면 같은 적 둘 사이를 다시 오감 (보스 하나뿐이면 약해진 채 거듭 맞음)
            bool again = next == null;
            if (again) { struck.Clear(); next = Targets.Nearest(from, Hop); }
            if (next == null) break;
            Vector2 to = next.transform.position;
            Bolt(from, to);
            struck.Add(next);
            Strike(next, damage[Rank] * (again ? 0.5f : 1f));
            from = to;
            next = Targets.Nearest(from, Hop, struck);
        }
        Play(ProceduralSfx.Zap, 0.24f);
    }

    /// <summary>두 점을 잇는 번개 한 줄기 (긴 줄기는 나눠서 꺾이게)</summary>
    private void Bolt(Vector2 from, Vector2 to)
    {
        float length = (to - from).magnitude;
        if (length < 0.05f) { Effects.Glow(to, 1.3f, new Color(0.6f, 0.9f, 1f, 0.8f), Show); return; }
        int parts = Mathf.Clamp(Mathf.CeilToInt(length / 1.6f), 1, 5);
        Vector2 side = new Vector2(from.y - to.y, to.x - from.x) / length, a = from;
        for (int i = 1; i <= parts; i++)
        {
            Vector2 b = Vector2.Lerp(from, to, i / (float)parts);
            if (i < parts) b += side * Random.Range(-0.35f, 0.35f);
            AbilityShot s = Spawn(Art, (a + b) * 0.5f, 6, AbilityArt.Instance.additive);
            s.Point(b - a);
            s.Origin = new Vector2((b - a).magnitude / s.SpriteSize.x * 1.08f, 1f);
            s.Size(s.Origin.x, 1f);
            a = b;
        }
        Effects.Impact(to, new Color(0.6f, 0.9f, 1f));
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            float k = s.Age / Show;
            s.Color = new Color(1f, 1f, 1f, 1f - k * k);
            s.Size(s.Origin.x, Mathf.Lerp(1.25f, 0.4f, k));
            if (k >= 1f) Drop(i);
        }
    }
}

/// <summary>위성 광선: 위에서 내려온 빛기둥이 튼튼한 적을 따라다니며 지짐</summary>
public class BeamWeapon : SupportWeapon
{
    private static readonly float[] duration = { 1.7f, 1.8f, 2f, 2.2f, 2.4f, 3.2f };
    private static readonly float[] perSecond = { 9f, 12f, 15f, 18.5f, 24f, 36f };
    private static readonly float[] width = { 0.45f, 0.5f, 0.58f, 0.66f, 0.75f, 1.15f };
    private const float Beat = 0.1f;

    private AbilityShot column, end;
    private Enemy target;
    private float left, x, bottom, beat, age;

    protected override float Strength(int rank) => duration[rank] * perSecond[rank];
    protected override float Cooldown => 5f;

    protected override void Fire()
    {
        target = Targets.Toughest();
        if (target == null) return;
        x = target.transform.position.x;
        bottom = Playfield.Top;
        left = duration[Rank] * (1f + 0.2f * Extra);
        beat = age = 0f;
        if (column == null) column = AbilityShot.Spawn(Art, Vector2.zero, 4, AbilityArt.Instance.additive);
        if (end == null) end = AbilityShot.Spawn(Evolved ? AbilityArt.Instance.evolvedBeamEnd : AbilityArt.Instance.beamEnd, Vector2.zero, 4, AbilityArt.Instance.additive);
        Play(ProceduralSfx.Shot(WeaponType.Lance), 0.22f);
    }

    protected override void Move(float dt)
    {
        if (left <= 0f) return;
        left -= dt;
        age += dt;
        if (target == null || !target.Targetable) target = Targets.NearestInSight(new Vector2(x, bottom));
        if (target != null)
        {
            Vector2 p = target.transform.position;
            x = Mathf.MoveTowards(x, p.x, (Evolved ? 6f : 4f) * dt);
            bottom = Mathf.MoveTowards(bottom, p.y - target.Radius * 0.6f, 40f * dt);
        }
        if (left <= 0f || target == null && age > 0.3f) { Clear(); return; }

        float w = width[Rank], shown = w * Mathf.Clamp01(age * 8f) * Mathf.Clamp01(left * 6f) * (1f + 0.1f * Mathf.Sin(age * 50f));
        float top = Playfield.Top + 0.5f;
        column.Position = new Vector2(x, (top + bottom) * 0.5f);
        column.Size(shown / column.SpriteSize.x * 1.7f, (top - bottom) / column.SpriteSize.y);
        column.Color = new Color(1f, 1f, 1f, 0.75f);
        end.Position = new Vector2(x, bottom);
        end.Size(shown * 2.6f / end.SpriteSize.x);
        end.Turn(260f * dt);

        beat -= dt;
        if (beat > 0f) return;
        beat += Beat;
        var all = Enemy.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            Enemy e = all[i];
            if (!e.Targetable) continue;
            Vector2 p = e.transform.position;
            if (Mathf.Abs(p.x - x) < w * 0.5f + e.Radius && p.y > bottom - e.Radius) Strike(e, perSecond[Rank] * Beat);
        }
    }

    public override void Clear()
    {
        base.Clear();
        left = 0f;
        if (column != null) column.Despawn();
        if (end != null) end.Despawn();
        column = end = null;
    }
}

/// <summary>서리 파동: 기체에서 퍼져 나가며 적을 얼림. 진화하면 더 오래 얼리고 크게 부숨</summary>
public class FrostWeapon : SupportWeapon
{
    private static readonly float[] damage = { 5.5f, 8f, 10f, 13f, 17f, 30f };
    private static readonly float[] reach = { 10f, 10.5f, 11f, 12f, 13f, 15f };
    private static readonly float[] freeze = { 0.8f, 1f, 1.2f, 1.5f, 1.8f, 2.4f };
    private const float Spread = 0.55f;

    private readonly List<Enemy> touched = new List<Enemy>();
    private Vector2 center;
    private float age = 9f;

    protected override float Strength(int rank) => damage[rank] / (rank == 5 ? 4f : 4.6f);
    protected override float Cooldown => Evolved ? 4f : 4.6f;

    protected override void Fire()
    {
        center = Ship;
        age = 0f;
        touched.Clear();
        Effects.Shockwave(center, reach[Rank] * 2f, new Color(0.55f, 0.9f, 1f, 0.6f), Spread);
        Effects.Glow(center, 3f, new Color(0.55f, 0.9f, 1f, 0.5f), 0.3f);
        Play(ProceduralSfx.Freeze, 0.3f);
    }

    protected override void Move(float dt)
    {
        if (age < Spread)
        {
            age += dt;
            float r = reach[Rank] * Ease.OutCubic(Mathf.Clamp01(age / Spread));
            var all = Enemy.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Enemy e = all[i];
                if (!e.Targetable || touched.Contains(e) || ((Vector2)e.transform.position - center).sqrMagnitude > Arsenal.Square(r + e.Radius)) continue;
                touched.Add(e);
                if (e.Freeze(freeze[Rank]))
                {
                    AbilityShot ice = Spawn(AbilityArt.Instance.ice, e.transform.position, 1);
                    ice.Target = e;
                    ice.Size(e.Radius * 2.5f / ice.SpriteSize.x);
                }
                Strike(e, damage[Rank] * (1f + 0.25f * Extra));
            }
        }
        // 얼음은 얼어 있는 적을 덮고 있다가 녹으며 깨짐
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            if (s.Target != null && s.Target.IsAlive && s.Target.IsFrozen) { s.Position = s.Target.transform.position; continue; }
            Effects.Impact(s.Position, new Color(0.7f, 0.95f, 1f));
            Drop(i);
        }
    }
}

// ═════════════ 자리 잡기가 중요한 무기 ═════════════

/// <summary>고리 칼날: 기체를 돌면서 바깥으로 퍼졌다가 돌아옴. 가까이 붙을수록 많이 벰. 진화하면 고리가 훨씬 커짐</summary>
public class OrbitWeapon : SupportWeapon
{
    private static readonly int[] count = { 3, 3, 4, 5, 6, 8 };
    private static readonly float[] damage = { 3f, 4.2f, 4.4f, 4.8f, 5.6f, 6.4f };
    private static readonly float[] reach = { 4.6f, 4.9f, 5.2f, 5.5f, 5.8f, 6.8f };
    private const float Life = 2.4f, Spin = 250f, Hit = 0.42f;

    protected override float Strength(int rank) => count[rank] * damage[rank] * (0.4f + 0.12f * reach[rank]);
    protected override float Cooldown => 3.4f;
    protected override bool HasTarget => Targets.Any;

    protected override void Fire()
    {
        int n = count[Rank] + Extra;
        for (int i = 0; i < n; i++)
        {
            AbilityShot s = Spawn(Art, Ship, 2);
            s.Power = i * 360f / n;     // 고리에서의 각도
        }
        Play(ProceduralSfx.Dash, 0.16f);
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            float k = s.Age / Life;
            if (k >= 1f) { Drop(i); continue; }
            s.Power += Spin * dt;
            float r = reach[Rank] * Mathf.Sin(k * Mathf.PI);
            float a = s.Power * Mathf.Deg2Rad;
            s.Position = Ship + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            s.Turn(900f * dt);
            Grind(s, Hit, damage[Rank], 0.3f);
        }
    }
}

/// <summary>산탄포: 기체 앞으로 짧고 넓게 퍼부음. 멀리 가지 못하므로 다가가야 함. 진화하면 불길이 적을 꿰뚫음</summary>
public class FlakWeapon : SupportWeapon
{
    private static readonly int[] count = { 6, 7, 8, 10, 12, 17 };
    private static readonly float[] damage = { 2.2f, 2.8f, 3.3f, 3.6f, 4f, 4.2f };
    private static readonly float[] reach = { 6.2f, 6.4f, 6.8f, 7.2f, 7.6f, 8.6f };
    private const float Fan = 46f, Speed = 17f, Hit = 0.16f;

    protected override float Strength(int rank) => count[rank] * damage[rank] * (rank == 5 ? 1.5f : 1f);
    protected override float Cooldown => Evolved ? 1.3f : 1.7f;

    protected override void Fire()
    {
        int n = count[Rank] + Extra * 2;
        for (int i = 0; i < n; i++)
        {
            float angle = Fan * (i / (n - 1f) - 0.5f) + Random.Range(-2.5f, 2.5f);
            Vector2 way = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
            AbilityShot s = Spawn(Art, Ship + way * 0.45f, 2);
            s.Velocity = way * (Speed * Random.Range(0.85f, 1.1f));
            s.Point(way);
        }
        Effects.Glow(Ship + Vector2.up * 0.7f, 1.8f, new Color(1f, 0.7f, 0.3f, 0.8f), 0.12f);
        CameraShake.Add(0.05f);
        Play(ProceduralSfx.Shot(WeaponType.Cannon), 0.2f);
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            Vector2 step = s.Velocity * dt;
            s.Position += step;
            s.Power += step.magnitude;      // 날아온 거리
            float left = 1f - s.Power / reach[Rank];
            if (left <= 0f || Playfield.IsOutside(s.Position, 0.4f)) { Drop(i); continue; }
            s.Color = new Color(1f, 1f, 1f, Mathf.Clamp01(left * 4f));
            if (Evolved) { Grind(s, Hit * 1.6f, damage[Rank], 9f); continue; }
            Enemy hit = Touching(s.Position, Hit);
            if (hit == null) continue;
            Effects.Impact(s.Position, new Color(1f, 0.7f, 0.3f));
            Strike(hit, damage[Rank]);
            Drop(i);
        }
    }
}

/// <summary>블랙홀: 기체 앞으로 곧게 날아가 멈춘 자리에서 둘레의 적을 갈아 버림. 겨누지 않으므로 자리를 잘 잡아야 함</summary>
public class HoleWeapon : SupportWeapon
{
    private static readonly int[] count = { 1, 1, 1, 2, 2, 2 };
    private static readonly float[] perSecond = { 8f, 11f, 15f, 11.5f, 15f, 25f };
    private static readonly float[] radius = { 1.25f, 1.4f, 1.55f, 1.65f, 1.8f, 2.4f };
    private const float Fly = 0.6f, Hold = 2.4f, Beat = 0.12f, Ahead = 6f;

    protected override float Strength(int rank) => count[rank] * perSecond[rank] * (0.5f + 0.5f * radius[rank]) * (rank == 5 ? 1.25f : 1f);
    protected override float Cooldown => 5.2f;

    protected override void Fire()
    {
        int n = count[Rank] + (Extra >= 2 ? 1 : 0);
        for (int i = 0; i < n; i++)
        {
            AbilityShot s = Spawn(Art, Ship, 1);
            s.Origin = Ship;
            s.Velocity = Playfield.Clamp(Ship + new Vector2((i - (n - 1) * 0.5f) * 3f, Ahead), Vector2.one * 0.8f);    // 멈출 자리
        }
        Play(ProceduralSfx.Freeze, 0.22f);
    }

    protected override void Move(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            AbilityShot s = shots[i];
            s.Age += dt;
            float fly = Mathf.Clamp01(s.Age / Fly), left = Fly + Hold - s.Age;
            s.Position = Vector2.Lerp(s.Origin, s.Velocity, Ease.OutCubic(fly));
            float open = Mathf.Lerp(0.25f, 1f, fly) * Mathf.Clamp01(left * 5f);
            s.Size(radius[Rank] * 2f * open * (1f + 0.05f * Mathf.Sin(s.Age * 16f)) / s.SpriteSize.x);
            s.Turn(-300f * dt);
            if (left <= 0f)
            {
                if (Evolved)
                {
                    Boom(s.Position, radius[Rank] * 1.4f, new Color(0.75f, 0.45f, 1f));
                    Blast(s.Position, radius[Rank] * 1.4f, perSecond[Rank]);
                }
                Drop(i);
                continue;
            }
            s.Power -= dt;
            if (s.Power > 0f) continue;
            s.Power += Beat;
            Blast(s.Position, radius[Rank] * open, perSecond[Rank] * Beat);
        }
    }
}
