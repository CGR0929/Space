using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 버튼 피드백: 마우스를 올리거나 패드로 선택하면 커지고, 누르면 눌리는 애니메이션과 효과음을 낸다.
/// 마우스를 올리면 그 버튼이 "선택" 상태가 되어, 마우스와 게임패드의 강조 표시가 하나로 통일된다.
/// 씬이 로드될 때 UIAutoSetup이 모든 버튼에 자동으로 붙인다.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonSound : MonoBehaviour,
    IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [Header("애니메이션")]
    [Tooltip("선택(호버) 시 크기 배율")]
    public float selectedScale = 1.08f;
    [Tooltip("누르고 있을 때 크기 배율")]
    public float pressedScale = 0.94f;
    [Tooltip("클릭 순간 튀어오르는 정도")]
    public float punch = 0.12f;
    public float smoothSpeed = 16f;

    /// <summary>코드로 선택을 옮길 때(메뉴가 열릴 때 등) 호버음이 나지 않게 한다.</summary>
    public static bool SuppressSelectSound;

    private Vector3 baseScale = Vector3.one;
    private float currentScale = 1f;
    private float punchAmount;
    private bool selected;
    private bool pressed;
    private Selectable selectable;

    private void Awake()
    {
        baseScale = transform.localScale;
        selectable = GetComponent<Selectable>();
    }

    private void OnEnable()
    {
        currentScale = 1f;
        punchAmount = 0f;
        pressed = false;
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        transform.localScale = baseScale;
    }

    private bool Interactable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Interactable) return;
        EventSystem es = EventSystem.current;
        if (es != null && selectable != null)
            es.SetSelectedGameObject(gameObject); // OnSelect에서 호버음 재생
        else
            UIManager.Instance?.PlayHoverSound();
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        if (!SuppressSelectSound)
            UIManager.Instance?.PlayHoverSound();
    }

    public void OnDeselect(BaseEventData eventData) => selected = false;
    public void OnPointerDown(PointerEventData eventData) => pressed = Interactable;
    public void OnPointerUp(PointerEventData eventData) => pressed = false;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Click();
    }

    public void OnSubmit(BaseEventData eventData) => Click();

    private void Click()
    {
        if (!Interactable) return;
        punchAmount = punch;
        UIManager.Instance?.PlayClickSound();
    }

    private void Update()
    {
        float target = pressed ? pressedScale : (selected && Interactable ? selectedScale : 1f);
        float dt = Time.unscaledDeltaTime;

        currentScale = Mathf.Lerp(currentScale, target, 1f - Mathf.Exp(-smoothSpeed * dt));
        punchAmount = Mathf.MoveTowards(punchAmount, 0f, dt * 0.8f);

        transform.localScale = baseScale * (currentScale + punchAmount);
    }
}
