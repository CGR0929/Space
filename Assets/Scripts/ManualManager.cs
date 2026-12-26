using UnityEngine;

/// <summary>
/// 설명서 패널을 열고 닫는다.
/// </summary>
public class ManualManager : MonoBehaviour
{
    public GameObject manualPanel;

    public bool IsOpen => manualPanel != null && manualPanel.activeSelf;

    private void Start()
    {
        if (manualPanel != null) manualPanel.SetActive(false);
    }

    public void OpenManual()
    {
        if (manualPanel != null) manualPanel.SetActive(true);
    }

    public void CloseManual()
    {
        if (manualPanel != null) manualPanel.SetActive(false);
    }
}
