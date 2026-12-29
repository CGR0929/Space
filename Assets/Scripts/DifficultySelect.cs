using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 난이도 선택·모드 선택 화면. 열리면 마지막에 고른 난이도(모드) 카드가 선택돼 있고,
/// 선택된 카드는 밝게, 나머지는 어둡게 보인다. 카드를 누르면 MainMenuManager가 게임을 시작한다.
/// </summary>
public class DifficultySelect : MonoBehaviour
{
    [Tooltip("난이도 카드 (EASY, NORMAL, HARD 순서)")]
    public Button[] cards;
    [Tooltip("선택되지 않은 카드의 색")]
    public Color dimColor = new Color(0.45f, 0.45f, 0.52f, 1f);
    public float fadeSpeed = 12f;
    [Tooltip("난이도 카드인지 (끄면 마지막에 본 카드를 기억)")]
    public bool byDifficulty = true;

    private Image[] images;
    private int highlighted;

    private void Awake()
    {
        images = new Image[cards.Length];
        for (int i = 0; i < cards.Length; i++)
            images[i] = cards[i] != null ? cards[i].GetComponent<Image>() : null;
    }

    private void OnEnable()
    {
        if (byDifficulty) highlighted = Mathf.Clamp((int)Difficulty.Current, 0, cards.Length - 1);
        // MenuAutoSelect가 다음 프레임에 이 카드를 선택한다
        if (TryGetComponent(out MenuAutoSelect menu)) menu.firstSelected = cards[highlighted];
        for (int i = 0; i < images.Length; i++)
            if (images[i] != null) images[i].color = i == highlighted ? Color.white : dimColor;
    }

    private void Update()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] != null && cards[i].gameObject == selected) highlighted = i;

        float k = 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime);
        for (int i = 0; i < images.Length; i++)
            if (images[i] != null)
                images[i].color = Color.Lerp(images[i].color, i == highlighted ? Color.white : dimColor, k);
    }
}
