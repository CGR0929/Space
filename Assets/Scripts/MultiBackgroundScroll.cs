using UnityEngine;

/// <summary>
/// 여러 배경 Quad의 텍스처를 스크롤한다 (속도를 다르게 해 원근감).
/// 머티리얼을 복제하지 않도록 MaterialPropertyBlock으로 텍스처 오프셋만 바꾼다.
/// </summary>
public class MultiBackgroundScroll : MonoBehaviour
{
    [System.Serializable]
    public class ScrollingBackground
    {
        public Renderer renderer;
        [Tooltip("스크롤 속도 (텍스처 비율/초)")]
        public float scrollSpeed = 0.1f;
        [Tooltip("라운드마다 다른 배경 그림 (비워두면 머티리얼의 그림)")]
        public Texture texture;
    }

    [Header("스크롤할 배경 목록")]
    public ScrollingBackground[] backgrounds;

    [Tooltip("텍스처가 흐르는 방향 (텍스처 UV 기준)")]
    public Vector2 scrollDirection = Vector2.right;

    /// <summary>흐르는 속도 배율 (라운드 시작·클리어 비행 연출에서 잠깐 빨라짐)</summary>
    public static float SpeedMultiplier { get; set; } = 1f;

    private static readonly int MainTexST = Shader.PropertyToID("_MainTex_ST");
    private static readonly int MainTex = Shader.PropertyToID("_MainTex");
    private MaterialPropertyBlock block;
    private Vector4[] baseST;
    private float[] offsets;
    private ParticleSystem[] stars;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => SpeedMultiplier = 1f;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        baseST = new Vector4[backgrounds != null ? backgrounds.Length : 0];
        offsets = new float[baseST.Length];
        stars = GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < baseST.Length; i++)
        {
            Material mat = backgrounds[i].renderer != null ? backgrounds[i].renderer.sharedMaterial : null;
            if (mat != null && mat.HasProperty(MainTexST))
                baseST[i] = mat.GetVector(MainTexST);
            else
                baseST[i] = new Vector4(1f, 1f, 0f, 0f);
        }
    }

    /// <summary>가장 뒤의 배경 그림을 바꿈 (무한 모드에서 우주를 옮길 때)</summary>
    public void SetTexture(Texture texture)
    {
        if (backgrounds.Length > 0) backgrounds[0].texture = texture;
    }

    private void Update()
    {
        for (int i = 0; i < baseST.Length; i++)
        {
            ScrollingBackground bg = backgrounds[i];
            if (bg.renderer == null) continue;

            offsets[i] = Mathf.Repeat(offsets[i] + Time.deltaTime * bg.scrollSpeed * SpeedMultiplier, 1f);
            Vector4 st = baseST[i];
            st.z += scrollDirection.x * offsets[i];
            st.w += scrollDirection.y * offsets[i];

            bg.renderer.GetPropertyBlock(block);
            block.SetVector(MainTexST, st);
            if (bg.texture != null) block.SetTexture(MainTex, bg.texture);
            bg.renderer.SetPropertyBlock(block);
        }

        foreach (ParticleSystem ps in stars)
        {
            var main = ps.main;
            if (main.simulationSpeed != SpeedMultiplier) main.simulationSpeed = SpeedMultiplier;
        }
    }
}
