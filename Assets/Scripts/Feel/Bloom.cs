using UnityEngine;

/// <summary>
/// 빛 번짐: 플레이 화면의 밝은 부분(탄, 폭발, 레이저, 엔진 불꽃)이 은은하게 번진다.
/// PC에서만 켠다. 폰과 웹에서는 화면을 여러 번 다시 그리는 값이 커서 쓰지 않는다.
/// 플레이 카메라에 붙으며(PlayfieldCamera), UI는 이 카메라가 그리지 않으므로 글자는 번지지 않는다.
/// </summary>
[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class Bloom : MonoBehaviour
{
    private const int Levels = 4;
    private const float Threshold = 0.74f, Knee = 0.22f, Intensity = 0.5f, Vignette = 0.32f;

    /// <summary>설정이나 테스트에서 끌 수 있게</summary>
    public static bool Allowed = true;

    private static readonly int ThresholdId = Shader.PropertyToID("_Threshold"), KneeId = Shader.PropertyToID("_Knee"),
        IntensityId = Shader.PropertyToID("_Intensity"), VignetteId = Shader.PropertyToID("_Vignette"), BloomTexId = Shader.PropertyToID("_BloomTex");

    private Material material;
    private readonly RenderTexture[] chain = new RenderTexture[Levels];

    /// <summary>이 기기에서 쓰는지 (PC 프로그램과 에디터의 PC 화면)</summary>
    public static bool Supported => !ScreenLayout.Handheld && !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;

    private void Awake()
    {
        Shader shader = Resources.Load<Shader>("FX/Bloom");
        if (shader == null || !shader.isSupported)
        {
            enabled = false;
            return;
        }
        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null || !Allowed || !Supported || source.height < 64)
        {
            Graphics.Blit(source, destination);
            return;
        }

        material.SetFloat(ThresholdId, Threshold);
        material.SetFloat(KneeId, Knee);
        material.SetFloat(IntensityId, Intensity);
        material.SetFloat(VignetteId, Vignette);

        int width = source.width / 2, height = source.height / 2, count = 0;
        RenderTexture from = source;
        for (int i = 0; i < Levels && width >= 8 && height >= 8; i++)
        {
            RenderTexture to = RenderTexture.GetTemporary(width, height, 0, source.format);
            to.filterMode = FilterMode.Bilinear;
            Graphics.Blit(from, to, material, i == 0 ? 0 : 1);
            chain[count++] = to;
            from = to;
            width /= 2;
            height /= 2;
        }
        for (int i = count - 2; i >= 0; i--) Graphics.Blit(chain[i + 1], chain[i], material, 2);

        material.SetTexture(BloomTexId, chain[0]);
        Graphics.Blit(source, destination, material, 3);
        for (int i = 0; i < count; i++)
        {
            RenderTexture.ReleaseTemporary(chain[i]);
            chain[i] = null;
        }
    }
}
