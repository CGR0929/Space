using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>난이도 선택 화면의 아이디 표시. 누르면 아이디를 바꾼다 (한 PC에서 돌아가며 할 때)</summary>
[RequireComponent(typeof(Button))]
public class PlayerIdButton : MonoBehaviour
{
    public TMP_Text label;

    private void Awake() => GetComponent<Button>().onClick.AddListener(() => IdEntry.Open(canSkip: false, null));

    private void OnEnable()
    {
        PlayerId.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => PlayerId.Changed -= Refresh;

    private void Refresh() => label.text = PlayerId.HasId
        ? $"ID  <color=#FFFFFF>{PlayerId.Current}</color>   <size=62%><color=#FFB02A>CHANGE</color></size>"
        : "NO ID   <size=62%><color=#FFB02A>CREATE</color></size>";
}
