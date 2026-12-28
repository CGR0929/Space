using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 기체 연출: 좌우 이동 시 기울기(뱅킹), 제자리 둥실거림, 발사할 때 총구 섬광, 피격 무적 중 깜빡임.
/// 그림은 자식 오브젝트(visual)에 있어서 판정·발사 위치에는 영향을 주지 않는다.
/// </summary>
public class PlayerFeel : MonoBehaviour
{
    [Tooltip("기체 그림이 있는 자식 오브젝트")]
    public Transform visual;

    [Header("기울기")]
    [Tooltip("최대 기울기 (도)")]
    public float maxBankAngle = 9f;
    [Tooltip("최대로 기울었을 때 기체 폭이 줄어드는 비율")]
    public float bankSqueeze = 0.2f;
    public float bankResponse = 12f;

    [Header("둥실거림")]
    [Tooltip("앞뒤로 움직이는 폭 (월드 단위)")]
    public float bobAmount = 0.035f;
    public float bobSpeed = 2.6f;

    [Header("총구 섬광")]
    public Sprite glowSprite;
    public Material additiveMaterial;
    public Color muzzleColor = new Color(0.55f, 0.85f, 1f, 0.9f);
    [Tooltip("섬광 크기 (월드 단위)")]
    public float muzzleSize = 0.6f;
    public float muzzleTime = 0.07f;

    /// <summary>기체 그림이 뒤로 밀린 거리 (월드 단위, 레이저 반동)</summary>
    public float Recoil { get; set; }

    private PlayerController controller;
    private PlayerShooting shooting;
    private PlayerHealth health;
    private SpriteRenderer body;
    private float bank;
    private Vector3 visualBaseScale;
    private readonly Dictionary<Transform, Muzzle> muzzles = new Dictionary<Transform, Muzzle>();
    private readonly List<Muzzle> muzzleList = new List<Muzzle>();

    private class Muzzle
    {
        public SpriteRenderer renderer;
        public float timer;
    }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        shooting = GetComponent<PlayerShooting>();
        health = GetComponent<PlayerHealth>();
        if (visual != null)
        {
            visualBaseScale = visual.localScale;
            body = visual.GetComponent<SpriteRenderer>();
        }
    }

    private void OnEnable()
    {
        if (shooting != null) shooting.Fired += OnFired;
    }

    private void OnDisable()
    {
        if (shooting != null) shooting.Fired -= OnFired;
    }

    private void Update()
    {
        if (visual != null && controller != null)
        {
            float target = controller.moveSpeed > 0f ? Mathf.Clamp(controller.Velocity.x / controller.moveSpeed, -1f, 1f) : 0f;
            bank = Mathf.Lerp(bank, target, 1f - Mathf.Exp(-bankResponse * Time.deltaTime));

            // 오른쪽으로 갈 때 시계 방향으로 살짝 기울고 폭이 좁아짐 (몸체가 옆으로 도는 느낌)
            visual.localRotation = Quaternion.Euler(0f, 0f, -bank * maxBankAngle);
            float squeeze = 1f - Mathf.Abs(bank) * bankSqueeze;
            visual.localScale = new Vector3(visualBaseScale.x, visualBaseScale.y * squeeze, visualBaseScale.z);

            float scale = Mathf.Max(0.0001f, transform.lossyScale.x);
            float bob = (Mathf.Sin(Time.time * bobSpeed) * bobAmount - Recoil) / scale;
            visual.localPosition = new Vector3(bob, 0f, 0f); // 로컬 x = 기체 앞쪽
        }

        if (body != null && health != null)
        {
            // 무적: 처음엔 붉게, 그 뒤 빠르게 깜빡이다 원래대로
            float ratio = health.InvincibleRatio;
            Color tint = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), Mathf.InverseLerp(0.8f, 1f, ratio));
            tint.a = ratio > 0f && Mathf.Sin(Time.time * 38f) < 0f ? 0.25f : 1f;
            body.color = tint;
        }

        for (int i = 0; i < muzzleList.Count; i++)
        {
            Muzzle m = muzzleList[i];
            if (m.timer <= 0f) continue;
            m.timer -= Time.deltaTime;
            float k = Mathf.Clamp01(m.timer / muzzleTime);
            SetMuzzle(m, k);
        }
    }

    private void OnFired(Transform point)
    {
        if (glowSprite == null) return;
        if (!muzzles.TryGetValue(point, out Muzzle m))
        {
            m = CreateMuzzle(point);
            muzzles.Add(point, m);
            muzzleList.Add(m);
        }
        m.timer = muzzleTime;
        SetMuzzle(m, 1f);
    }

    private Muzzle CreateMuzzle(Transform point)
    {
        var go = new GameObject("Muzzle");
        go.transform.SetParent(point, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite;
        if (additiveMaterial != null) sr.sharedMaterial = additiveMaterial;
        sr.sortingOrder = 6;
        return new Muzzle { renderer = sr };
    }

    private void SetMuzzle(Muzzle m, float k)
    {
        Transform t = m.renderer.transform;
        float parentScale = Mathf.Max(0.0001f, t.parent.lossyScale.x);
        // 앞쪽으로 길쭉한 섬광
        float size = muzzleSize * Mathf.Lerp(0.4f, 1f, k) / parentScale;
        t.localScale = new Vector3(size * 1.4f, size, 1f);
        Color c = shooting != null ? shooting.Spec.color : muzzleColor;
        c.a = muzzleColor.a;
        c.a *= k;
        m.renderer.color = c;
        m.renderer.enabled = k > 0f;
    }
}
