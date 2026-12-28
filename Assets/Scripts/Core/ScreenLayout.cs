using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 캔버스 하나의 가로·세로 화면 배치. 씬에 놓인 그대로가 가로(PC) 배치이고,
/// 화면이 세로로 길면(폰) items에 적어 둔 세로 배치로 바꾼다. 터치로 할 때만, 또는 PC에서만 보이는 것도 여기서 켜고 끈다.
/// 다른 스크립트가 원래 위치·크기를 기억하기 전에 먼저 실행된다.
/// </summary>
[DefaultExecutionOrder(-150)]
[RequireComponent(typeof(CanvasScaler))]
public class ScreenLayout : MonoBehaviour
{
    [Flags]
    public enum Show
    {
        Always = 0,
        LandscapeOnly = 1,
        PortraitOnly = 2,
        TouchOnly = 4,
        KeyboardOnly = 8,
        /// <summary>PC 프로그램에서만 (웹·모바일에서는 숨김)</summary>
        DesktopOnly = 16,
    }

    [Serializable]
    public class Item
    {
        public RectTransform target;
        public Show show;

        [Header("세로 화면 배치")]
        public bool place;
        [Tooltip("세로 화면에서 옮겨 갈 부모 (비워두면 그대로)")]
        public RectTransform parent;
        public Vector2 anchorMin, anchorMax, pivot, position, size;
        [Tooltip("0이면 그대로")]
        public float scale;
        [Tooltip("0이면 그대로")]
        public float fontSize;
        public bool align;
        public TextAlignmentOptions alignment;
        public Sprite portraitSprite;
        public string portraitText;
        [Tooltip("그림을 늘리지 않고 원래 크기로 채움 (배경)")]
        public bool tiled;

        [Tooltip("화면 비율이 달라도 빈틈이 없게 비율을 지키며 키움 (배경 그림)")]
        public bool cover;

        [Header("터치로 할 때 (가로 화면)")]
        public Sprite touchSprite;
        [TextArea] public string touchText;

        [NonSerialized] internal Original original;
    }

    /// <summary>가로 화면(씬에 놓인 그대로)의 값</summary>
    internal class Original
    {
        public Transform parent;
        public int sibling;
        public Vector2 anchorMin, anchorMax, pivot, position, size;
        public Vector3 scale;
        public float fontSize;
        public TextAlignmentOptions alignment;
        public string text;
        public Sprite sprite;
        public Image.Type imageType;
        public float pixelsPerUnit;
        public Image image;
        public TMP_Text label;
    }

    [Tooltip("세로 화면의 기준 크기. 이 크기는 어떤 폰에서도 다 들어옴")]
    public Vector2 portraitSize = new Vector2(Playfield.PortraitWidth, Playfield.PortraitHeight);
    [Tooltip("가로 화면에서도 기준 크기가 다 들어오게 (가로로 아주 긴 화면에서 위아래가 잘리지 않음)")]
    public bool fitLandscape;
    [Tooltip("0보다 크면 플레이 영역의 폭이 항상 이만큼의 캔버스 단위가 되게 맞춤 (플레이 화면 위의 글)")]
    public float playfieldUnits;
    [Tooltip("0보다 크면 가로 화면 양옆 패널의 폭이 적어도 이만큼의 캔버스 단위가 되게 함 (4:3 화면에서 글이 넘치지 않음)")]
    public float panelUnits;
    public Item[] items = Array.Empty<Item>();

    /// <summary>웹이나 폰에서 실행 중인지 (해상도 설정·종료 버튼이 필요 없음). 테스트에서 바꿀 수 있음</summary>
    public static bool Handheld
    {
        get => handheld ??= Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
        set => handheld = value;
    }
    private static bool? handheld;

    private CanvasScaler scaler;
    private Vector2 landscapeSize;
    private float landscapeMatch;
    private bool? wasPortrait;

    private void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        landscapeSize = scaler.referenceResolution;
        landscapeMatch = scaler.matchWidthOrHeight;
        foreach (Item item in items) Remember(item);
    }

    private void OnEnable()
    {
        Playfield.LayoutChanged += Apply;
        TouchControls.ActiveChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Playfield.LayoutChanged -= Apply;
        TouchControls.ActiveChanged -= Apply;
    }

    private static void Remember(Item item)
    {
        RectTransform t = item.target;
        if (t == null) return;
        var o = new Original
        {
            parent = t.parent, sibling = t.GetSiblingIndex(),
            anchorMin = t.anchorMin, anchorMax = t.anchorMax, pivot = t.pivot, position = t.anchoredPosition, size = t.sizeDelta,
            scale = t.localScale,
            image = t.GetComponent<Image>(), label = t.GetComponent<TMP_Text>(),
        };
        if (o.image != null)
        {
            o.sprite = o.image.sprite;
            o.imageType = o.image.type;
            o.pixelsPerUnit = o.image.pixelsPerUnitMultiplier;
        }
        if (o.label != null)
        {
            o.fontSize = o.label.fontSize;
            o.alignment = o.label.alignment;
            o.text = o.label.text;
        }
        item.original = o;
    }

    private void Apply()
    {
        bool portrait = Playfield.IsPortrait;
        ApplyScaler(portrait);
        // 방향이 그대로면 움직이는 연출 중인 것들을 건드리지 않음
        bool turned = wasPortrait != portrait;
        wasPortrait = portrait;
        Refresh(portrait, turned);
    }

    /// <summary>움직이는 연출이 끝난 뒤, 그사이 화면이 돌아갔을 수 있으니 모두 제자리에 다시 놓음</summary>
    public static void Settle(Component inside)
    {
        ScreenLayout layout = inside.GetComponentInParent<ScreenLayout>(true);
        if (layout != null && layout.wasPortrait != null) layout.Refresh(Playfield.IsPortrait, true);
    }

    private void Refresh(bool portrait, bool turned)
    {

        foreach (Item item in items)
        {
            if (item.original == null || item.target == null) continue;
            if (turned) Place(item, portrait);
            Dress(item, portrait);
            if (item.cover) Cover(item.target);
            if (item.show != Show.Always)
            {
                bool visible = IsVisible(item.show, portrait);
                if (item.target.gameObject.activeSelf != visible) item.target.gameObject.SetActive(visible);
            }
        }
    }

    private void ApplyScaler(bool portrait)
    {
        if (playfieldUnits > 0f)
        {
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referenceResolution = new Vector2(playfieldUnits / Playfield.Viewport.width, landscapeSize.y);
            return;
        }
        scaler.screenMatchMode = portrait || fitLandscape ? CanvasScaler.ScreenMatchMode.Expand : CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = landscapeMatch;
        scaler.referenceResolution = portrait ? portraitSize : landscapeSize;
        if (!portrait && panelUnits > 0f)
        {
            Vector2 screen = Playfield.ScreenSize;
            float panel = screen.x * Playfield.Viewport.xMin / screen.y; // 화면 높이를 1로 본 패널의 폭
            scaler.referenceResolution = new Vector2(landscapeSize.x, Mathf.Max(landscapeSize.y, panelUnits / panel));
        }
    }

    private void Cover(RectTransform t)
    {
        Vector2 screen = Playfield.ScreenSize, reference = scaler.referenceResolution;
        Vector2 canvas = screen / Mathf.Min(screen.x / reference.x, screen.y / reference.y);
        t.localScale = Vector3.one * Mathf.Max(1f, canvas.x / t.sizeDelta.x, canvas.y / t.sizeDelta.y);
    }

    private static void Place(Item item, bool portrait)
    {
        RectTransform t = item.target;
        Original o = item.original;

        if (item.parent != null)
        {
            t.SetParent(portrait ? item.parent : o.parent, false);
            if (!portrait) t.SetSiblingIndex(o.sibling);
        }
        if (item.place)
        {
            t.pivot = portrait ? item.pivot : o.pivot;
            t.anchorMin = portrait ? item.anchorMin : o.anchorMin;
            t.anchorMax = portrait ? item.anchorMax : o.anchorMax;
            t.sizeDelta = portrait ? item.size : o.size;
            t.anchoredPosition = portrait ? item.position : o.position;
        }
        if (item.scale > 0f) t.localScale = portrait ? Vector3.one * item.scale : o.scale;
        if (o.label != null)
        {
            if (item.fontSize > 0f) o.label.fontSize = portrait ? item.fontSize : o.fontSize;
            if (item.align) o.label.alignment = portrait ? item.alignment : o.alignment;
        }
    }

    private static void Dress(Item item, bool portrait)
    {
        Original o = item.original;
        bool touch = TouchControls.Active;
        if (o.image != null && (item.portraitSprite != null || item.touchSprite != null))
        {
            Sprite sprite = portrait && item.portraitSprite != null ? item.portraitSprite : !portrait && touch && item.touchSprite != null ? item.touchSprite : o.sprite;
            if (o.image.sprite != sprite) o.image.sprite = sprite;
            if (item.tiled)
            {
                o.image.type = portrait ? Image.Type.Tiled : o.imageType;
                o.image.pixelsPerUnitMultiplier = portrait ? 0.25f : o.pixelsPerUnit; // 1도트 = 캔버스 4단위
            }
        }
        bool hasPortraitText = !string.IsNullOrEmpty(item.portraitText), hasTouchText = !string.IsNullOrEmpty(item.touchText);
        if (o.label != null && (hasPortraitText || hasTouchText))
            o.label.text = portrait && hasPortraitText ? item.portraitText : touch && hasTouchText ? item.touchText : o.text;
    }

    private static bool IsVisible(Show show, bool portrait) =>
        !((show & Show.LandscapeOnly) != 0 && portrait) &&
        !((show & Show.PortraitOnly) != 0 && !portrait) &&
        !((show & Show.TouchOnly) != 0 && !TouchControls.Active) &&
        !((show & Show.KeyboardOnly) != 0 && TouchControls.Active) &&
        !((show & Show.DesktopOnly) != 0 && Handheld);
}
