using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 해상도 옵션 버튼. 마우스를 올리거나 패드로 선택하면 강조되고,
/// 클릭(또는 패드 확인)하면 해상도를 바꾼 뒤 드롭다운을 닫는다.
/// </summary>
public class ResolutionOptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image targetImage;
    [SerializeField] private Color hoverColor = new Color(1f, 0.902f, 0.502f);
    [SerializeField] private Color normalColor = Color.white;

    [SerializeField] private int width = 1920;
    [SerializeField] private int height = 1080;

    private bool hovered;
    private bool selected;

    private void Awake()
    {
        if (TryGetComponent(out Button button))
            button.onClick.AddListener(Apply);
    }

    private void OnEnable()
    {
        hovered = selected = false;
        Refresh();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; Refresh(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; Refresh(); }
    public void OnSelect(BaseEventData eventData) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData eventData) { selected = false; Refresh(); }

    private void Refresh()
    {
        if (targetImage != null)
            targetImage.color = hovered || selected ? hoverColor : normalColor;
    }

    private void Apply()
    {
        SettingsManager.ApplyResolution(width, height);

        DropdownToggle dropdown = GetComponentInParent<DropdownToggle>();
        if (dropdown != null) dropdown.Close();
    }
}
