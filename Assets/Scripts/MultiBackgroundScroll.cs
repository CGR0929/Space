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
    }

    [Header("스크롤할 배경 목록")]
    public ScrollingBackground[] backgrounds;

    [Tooltip("텍스처가 흐르는 방향 (텍스처 UV 기준)")]
    public Vector2 scrollDirection = Vector2.right;

    private static readonly int MainTexST = Shader.PropertyToID("_MainTex_ST");
    private MaterialPropertyBlock block;
    private Vector4[] baseST;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        baseST = new Vector4[backgrounds != null ? backgrounds.Length : 0];
        for (int i = 0; i < baseST.Length; i++)
        {
            Material mat = backgrounds[i].renderer != null ? backgrounds[i].renderer.sharedMaterial : null;
            if (mat != null && mat.HasProperty(MainTexST))
                baseST[i] = mat.GetVector(MainTexST);
            else
                baseST[i] = new Vector4(1f, 1f, 0f, 0f);
        }
    }

    private void Update()
    {
        for (int i = 0; i < baseST.Length; i++)
        {
            ScrollingBackground bg = backgrounds[i];
            if (bg.renderer == null) continue;

            float offset = Mathf.Repeat(Time.time * bg.scrollSpeed, 1f);
            Vector4 st = baseST[i];
            st.z += scrollDirection.x * offset;
            st.w += scrollDirection.y * offset;

            bg.renderer.GetPropertyBlock(block);
            block.SetVector(MainTexST, st);
            bg.renderer.SetPropertyBlock(block);
        }
    }
}
