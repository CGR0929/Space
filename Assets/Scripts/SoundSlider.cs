using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 슬라이더: BGM·효과음·음성 크기와 화면 흔들림. 열릴 때 저장 값을 보여주고, 닫힐 때 디스크에 저장한다.
/// </summary>
[RequireComponent(typeof(Slider))]
public class SoundSlider : MonoBehaviour
{
    public enum SoundType { BGM, SFX, Voice, Shake }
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
        slider.SetValueWithoutNotify(soundType switch
        {
            SoundType.Voice => Narrator.Volume,
            SoundType.Shake => CameraShake.Intensity,
            _ => SettingsManager.GetSavedVolume(Parameter),
        });
        slider.onValueChanged.AddListener(OnValueChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnValueChanged);
        PlayerPrefs.Save();
    }

    private void OnValueChanged(float value)
    {
        if (soundType == SoundType.Shake)
        {
            CameraShake.Intensity = value;
            return;
        }
        if (soundType == SoundType.Voice)
        {
            Narrator.Volume = value;
            Narrator.Say("special", cooldown: 0.5f);   // 바뀐 크기를 바로 들어볼 수 있게
            return;
        }
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.SetAndStoreVolume(Parameter, value);
        else
            PlayerPrefs.SetFloat(Parameter, value);
    }
}
