using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 메뉴 패널이 열리면 첫 버튼을 선택해 게임패드·키보드로 바로 조작할 수 있게 한다.
/// 패널이 닫히면 열기 전에 선택돼 있던 버튼으로 선택을 돌려준다.
/// </summary>
public class MenuAutoSelect : MonoBehaviour
{
    [Tooltip("처음 선택할 버튼 (비워두면 패널 안의 첫 번째 버튼)")]
    public Selectable firstSelected;

    private GameObject previousSelection;

    // 열려 있는 메뉴들 (마지막에 열린 메뉴가 입력 우선권을 가짐)
    private static readonly List<MenuAutoSelect> openMenus = new List<MenuAutoSelect>();

    private void OnEnable()
    {
        openMenus.Remove(this);
        openMenus.Add(this);

        EventSystem es = EventSystem.current;
        GameObject current = es != null ? es.currentSelectedGameObject : null;
        previousSelection = current != null && !current.transform.IsChildOf(transform) ? current : null;
        StartCoroutine(SelectNextFrame());
    }

    private void OnDisable()
    {
        openMenus.Remove(this);
        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject current = es.currentSelectedGameObject;
        bool selectionInside = current == null || current.transform.IsChildOf(transform);
        if (selectionInside && previousSelection != null && previousSelection.activeInHierarchy)
            Select(previousSelection);
    }

    private IEnumerator SelectNextFrame()
    {
        // 패널 활성화 직후에는 다른 스크립트가 버튼을 켜고 끌 수 있으므로 한 프레임 뒤에 선택
        yield return null;
        SelectFirst();
    }

    private void Update()
    {
        if (openMenus.Count == 0 || openMenus[openMenus.Count - 1] != this) return;
        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject current = es.currentSelectedGameObject;
        if ((current == null || !current.activeInHierarchy) && GameInput.NavigatePressed)
            SelectFirst();
    }

    public void SelectFirst()
    {
        Selectable target = firstSelected != null && firstSelected.isActiveAndEnabled && firstSelected.IsInteractable()
            ? firstSelected
            : FindFirstSelectable();
        if (target != null) Select(target.gameObject);
    }

    private Selectable FindFirstSelectable()
    {
        foreach (Selectable s in GetComponentsInChildren<Selectable>())
        {
            // 하위 패널(예: 설정창 안의 설명서 패널)에 속한 버튼은 건너뜀
            MenuAutoSelect owner = s.GetComponentInParent<MenuAutoSelect>();
            if (owner == this && s.IsInteractable()) return s;
        }
        return null;
    }

    private static void Select(GameObject go)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;
        UIButtonSound.SuppressSelectSound = true;
        es.SetSelectedGameObject(go);
        UIButtonSound.SuppressSelectSound = false;
    }
}
