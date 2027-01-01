using UnityEngine;

/// <summary>
/// 격납고에서 고른 기체를 플레이어에게 입힌다: 그림, 맞는 범위, 그리고 가디언의 방어막.
/// 방어막은 탄을 한 번 막고 깨지며, 싸우는 동안 정해진 시간이 지나면 다시 생긴다.
/// </summary>
public class ShipLoadout : MonoBehaviour
{
    private static ShipLoadout current;

    private SpriteRenderer bubble;
    private PlayerHealth health;
    private bool ready;
    private float timer;

    /// <summary>방어막이 지금 켜져 있는지</summary>
    public static bool BarrierReady => current != null && current.ready;

    /// <summary>플레이어가 만들어질 때 한 번 (PlayerHealth.Awake)</summary>
    public static void Apply(GameObject player)
    {
        HangarArt art = HangarArt.Instance;
        Transform visual = player.transform.Find("Visual");
        SpriteRenderer body = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
        Sprite sprite = art != null ? art.Ship(Hangar.Ship) : null;
        if (body != null && sprite != null) body.sprite = sprite;
        if (player.TryGetComponent(out CircleCollider2D circle)) circle.radius *= Hangar.Hitbox;

        // 엔진 불꽃의 색도 기체에 맞춤
        Color flame = Hangar.Ship == ShipId.Striker ? new Color(1f, 0.55f, 0.25f, 0.9f) : Hangar.Ship == ShipId.Phantom ? new Color(0.74f, 0.52f, 1f, 0.9f) : Color.clear;
        if (flame.a > 0f)
        {
            foreach (ParticleSystem engine in player.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!engine.name.StartsWith("Engine")) continue;
                ParticleSystem.MainModule main = engine.main;
                main.startColor = flame;
            }
        }

        if (!Hangar.HasBarrier) return;
        ShipLoadout loadout = player.AddComponent<ShipLoadout>();
        loadout.health = player.GetComponent<PlayerHealth>();
        if (art == null || art.barrier == null || body == null) return;

        var go = new GameObject("Barrier");
        go.transform.SetParent(player.transform, false);
        float parent = Mathf.Max(0.01f, player.transform.lossyScale.x);
        go.transform.localScale = Vector3.one / parent;
        loadout.bubble = go.AddComponent<SpriteRenderer>();
        loadout.bubble.sprite = art.barrier;
        loadout.bubble.sortingLayerID = body.sortingLayerID;
        loadout.bubble.sortingOrder = body.sortingOrder + 2;
    }

    /// <summary>방어막이 있으면 대신 맞고 깨짐</summary>
    public static bool AbsorbHit()
    {
        if (!BarrierReady) return false;
        current.Break();
        return true;
    }

    private void OnEnable()
    {
        current = this;
        ready = true;
    }

    private void OnDisable()
    {
        if (current == this) current = null;
    }

    private void Update()
    {
        bool fighting = health != null && health.IsAlive && !GameManager.IsStageCleared && !BossGameManager.IsBossDefeated && !GameFlow.InCutscene;
        if (!ready && fighting)
        {
            timer += Time.deltaTime;
            if (timer >= Hangar.BarrierTime) Raise();
        }
        if (bubble == null) return;
        bubble.enabled = ready;
        if (!ready) return;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
        bubble.color = new Color(0.55f, 0.9f, 1f, 0.45f + 0.2f * pulse);
        bubble.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 25f);
    }

    private void Raise()
    {
        ready = true;
        timer = 0f;
        Effects.Shockwave(transform.position, 2f, new Color(0.45f, 0.85f, 1f, 0.7f), 0.35f);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.HeartUp, 0.3f);
    }

    private void Break()
    {
        ready = false;
        timer = 0f;
        Effects.Shockwave(transform.position, 3.4f, new Color(0.45f, 0.85f, 1f, 0.95f), 0.4f);
        Effects.Glow(transform.position, 2.6f, new Color(0.45f, 0.85f, 1f, 0.8f), 0.25f);
        CameraShake.Add(0.2f);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.ShieldBreak, 0.6f);
        ScorePopup.ShowText(transform.position + Vector3.up * 0.7f, "BARRIER", new Color(0.55f, 0.9f, 1f));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => current = null;
}
