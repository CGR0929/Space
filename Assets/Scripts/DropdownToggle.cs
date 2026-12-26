using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 버튼으로 드롭다운 패널(해상도 옵션)을 열고 닫는다.
/// 열면 첫 옵션을 선택해 게임패드로도 바로 고를 수 있다.
/// </summary>
public class DropdownToggle : MonoBehaviour
{
    [SerializeField]
    [Tooltip("이 버튼으로 켜고 끌 오브젝트 (예: 해상도 옵션 패널)")]
    private GameObject dropdownPanel;

    /// <summary>버튼 OnClick에 연결</summary>
    public void ToggleDropdown()
    {
        if (dropdownPanel == null) return;

        if (dropdownPanel.activeSelf)
        {
            Close();
            return;
        }

        dropdownPanel.SetActive(true);
        Selectable first = dropdownPanel.GetComponentInChildren<Selectable>();
        if (first != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    public void Close()
    {
        if (dropdownPanel == null || !dropdownPanel.activeSelf) return;

        dropdownPanel.SetActive(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    private void OnDisable()
    {
        // 설정창을 닫았다 다시 열 때 드롭다운이 열린 채로 남지 않도록
        if (dropdownPanel != null) dropdownPanel.SetActive(false);
    }
}
