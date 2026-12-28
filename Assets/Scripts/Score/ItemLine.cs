using TMPro;
using UnityEngine;

/// <summary>
/// 아이템 회수선: 기체가 이 선보다 위로 올라가면 화면의 아이템과 점수 조각이 모두 기체로 모인다.
/// 떨어지는 아이템이 있을 때만 희미하게 보인다. (Resources/FX/ItemLine, ItemSpawner2D가 라운드마다 하나 만듦)
/// </summary>
public class ItemLine : MonoBehaviour
{
    [Tooltip("선의 높이 (플레이 영역 비율)")]
    public const float NormalizedHeight = 0.7f;

    public SpriteRenderer line;
    public TMP_Text label;
    public Color idleColor = new Color(0.45f, 0.8f, 1f, 0.3f);
    public Color activeColor = new Color(1f, 0.85f, 0.4f, 0.85f);

    public static float Height => Mathf.Lerp(Playfield.Bottom, Playfield.Top, NormalizedHeight);

    /// <summary>기체가 회수선 위에 있어 모두 모으는 중인지 (라운드를 깬 뒤에도 남은 것을 모두 모음)</summary>
    public static bool Collecting
    {
        get
        {
            PlayerHealth player = PlayerHealth.Current;
            return player != null && !GameFlow.InCutscene &&
                   (player.transform.position.y >= Height || GameManager.IsStageCleared || BossGameManager.IsBossDefeated);
        }
    }

    private float alpha;

    private void Start()
    {
        transform.position = new Vector3(Playfield.Bounds.center.x, Height, 0f);
        Apply(false);
    }

    private void Update()
    {
        bool collecting = Collecting;
        bool wanted = !GameManager.IsStageCleared && !BossGameManager.IsBossDefeated && !GameFlow.InCutscene &&
                      (SpecialItem.ActiveCount > 0 || collecting);
        alpha = Mathf.MoveTowards(alpha, wanted ? 1f : 0f, Time.deltaTime * 3f);
        Apply(collecting);
    }

    private void Apply(bool collecting)
    {
        Color c = collecting ? activeColor : idleColor;
        c.a *= alpha;
        if (line != null) line.color = c;
        if (label != null) label.color = c;
    }
}
