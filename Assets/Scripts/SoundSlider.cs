using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BGM/효과음 볼륨 슬라이더. 열릴 때 저장 값을 보여주고, 닫힐 때 디스크에 저장한다.
/// </summary>
[RequireComponent(typeof(Slider))]
public class SoundSlider : MonoBehaviour
{
    public enum SoundType { BGM, SFX }
    public SoundType soundType;

    private Slider slider;

    private string Parameter => soundType == SoundType.BGM ? SettingsManager.BGM_PARAM : SettingsManager.SFX_PARAM;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void OnEnable()
    {
        // 다른 씬의 설정창에서 바꾼 값도 반영되도록 열릴 때마다 다시 읽음
        slider.SetValueWithoutNotify(SettingsManager.GetSavedVolume(Parameter));
        slider.onValueChanged.AddListener(OnValueChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnValueChanged);
        PlayerPrefs.Save();
    }

    private void OnValueChanged(float value)
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.SetAndStoreVolume(Parameter, value);
        else
            PlayerPrefs.SetFloat(Parameter, value);
    }
}
