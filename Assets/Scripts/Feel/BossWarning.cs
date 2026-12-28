using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 보스 스테이지 시작 시 WARNING 띠를 경고음과 함께 깜빡여 보여준다 (보스가 내려오는 동안).
/// </summary>
public class BossWarning : MonoBehaviour
{
    public CanvasGroup group;
    [Tooltip("위아래로 펼쳐지는 띠")]
    public RectTransform band;
    public TMP_Text title;
    [Tooltip("깜빡이는 시간 (초)")]
    public float duration = 2.6f;
    [Range(0f, 1f)] public float sirenVolume = 0.45f;

    private IEnumerator Start()
    {
        if (group == null || band == null) yield break;

        group.alpha = 0f;
        band.localScale = new Vector3(1f, 0f, 1f);

        // 스토리·ROUND 연출이 끝나고 게임이 시작될 때
        while (StoryIntroManager.IsPlaying || RoundIntroManager.IsPlaying)
            yield return null;

        BGMManager.Instance?.PlaySFX(ProceduralSfx.Siren, sirenVolume);
        Narrator.Say("boss", interrupt: true);
        CameraShake.Add(0.3f);

        yield return Tween.Run(0.25f, t =>
        {
            float e = Ease.OutCubic(t);
            band.localScale = new Vector3(1f, e, 1f);
            group.alpha = e;
        });

        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            if (title != null) title.alpha = Mathf.Sin(time * Mathf.PI * 2f * 2.5f) > -0.3f ? 1f : 0.25f;
            yield return null;
        }

        yield return Tween.Run(0.3f, t =>
        {
            float e = Ease.InCubic(t);
            band.localScale = new Vector3(1f, 1f - e, 1f);
            group.alpha = 1f - e;
        });

        gameObject.SetActive(false);
    }
}
