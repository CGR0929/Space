using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 아이디 입력 화면. 화면의 글자판을 마우스·손가락·패드로 누르거나 키보드로 바로 친다.
/// (한글 입력 상태여도 자판 위치로 읽어서 영문으로 들어가고, 폰의 글자판을 띄우지 않는다.)
/// 이미 순위표에 있는 아이디면 한 번 알려 주고, 한 번 더 확인하면 그대로 쓴다. 폰과 PC에서 같은 아이디를 쓸 수 있게.
/// </summary>
public class IdEntry : OverlayScreen
{
    public TMP_Text entryText;
    [Tooltip("글자판 버튼 (버튼 이름의 마지막 글자가 입력될 글자)")]
    public Button[] keys;
    public Button eraseButton;
    public Button okButton;
    [Tooltip("아이디 없이 하기 (처음 정할 때)")]
    public Button skipButton;
    [Tooltip("그만두기 (바꿀 때)")]
    public Button backButton;

    [Header("안내 글 (그림)")]
    public Image message;
    public Sprite guideSprite;
    public Sprite shortSprite;
    public Sprite checkingSprite;
    public Sprite takenSprite;

    private static readonly Color Calm = new Color(0.75f, 0.9f, 1f), Warn = new Color(1f, 0.72f, 0.3f);

    /// <summary>지금 열려 있는 입력 화면 (없으면 null)</summary>
    public static IdEntry Current { get; private set; }

    /// <summary>지금까지 친 글자</summary>
    public string Typed { get; private set; } = "";

    private Action done;
    private string warnedId;
    private bool checking;
    private bool typedKey;

    /// <summary>입력 화면을 띄움. 아이디를 정하거나 건너뛰면 onDone, 그만두면 아무것도 부르지 않음</summary>
    public static void Open(bool canSkip, Action onDone)
    {
        IdEntry screen = Show<IdEntry>("IdEntry");
        if (screen == null) { onDone?.Invoke(); return; }
        screen.done = onDone;
        screen.skipButton.gameObject.SetActive(canSkip);
        screen.backButton.gameObject.SetActive(!canSkip);
    }

    protected override void Awake()
    {
        base.Awake();
        Current = this;
        foreach (Button key in keys)
        {
            char c = key.name[key.name.Length - 1];
            key.onClick.AddListener(() => Type(c));
        }
        eraseButton.onClick.AddListener(Erase);
        okButton.onClick.AddListener(Confirm);
        skipButton.onClick.AddListener(Skip);
        backButton.onClick.AddListener(Close);
        Typed = PlayerId.Current;
        Say(guideSprite, Calm);
        Playfield.LayoutChanged += FitMessage;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Playfield.LayoutChanged -= FitMessage;
        if (Current == this) Current = null;
    }

    public void Type(char c)
    {
        if (checking || Typed.Length >= PlayerId.MaxLength || !PlayerId.IsAllowed(c)) return;
        Typed += c;
        Changed();
    }

    public void Erase()
    {
        if (checking || Typed.Length == 0) return;
        Typed = Typed.Substring(0, Typed.Length - 1);
        Changed();
    }

    private void Changed()
    {
        warnedId = null;
        Say(guideSprite, Calm);
    }

    public void Confirm()
    {
        if (checking) return;
        if (!PlayerId.IsValid(Typed))
        {
            Say(shortSprite, Warn);
            return;
        }
        // 쓰던 아이디거나, 겹친다고 알려 준 뒤에도 다시 눌렀으면 그대로 씀
        if (Typed == PlayerId.Current || Typed == warnedId)
        {
            Finish();
            return;
        }

        checking = true;
        Say(checkingSprite, Calm);
        RankingService.Check(Typed, (_, taken) =>
        {
            if (this == null || !checking) return;
            checking = false;
            if (!taken)
            {
                Finish();
                return;
            }
            warnedId = Typed;
            Say(takenSprite, Warn);
        });
    }

    private void Finish()
    {
        PlayerId.Current = Typed;
        Close();
        done?.Invoke();
    }

    private void Skip()
    {
        if (checking) return;
        PlayerId.Skipped = true;
        Close();
        done?.Invoke();
    }

    private void Say(Sprite sprite, Color color)
    {
        message.sprite = sprite;
        message.color = color;
        FitMessage();
    }

    /// <summary>폰을 세로로 들었을 때는 글을 더 크게 (돌릴 때마다 다시 맞춤)</summary>
    private void FitMessage()
    {
        if (message.sprite != null) message.rectTransform.sizeDelta = message.sprite.rect.size * (Playfield.IsPortrait ? 1.5f : 1f);
    }

    private void Update()
    {
        string cursor = Mathf.Repeat(Time.unscaledTime, 0.9f) < 0.5f && Typed.Length < PlayerId.MaxLength ? "_" : "<alpha=#00>_";
        entryText.text = Typed.Length < PlayerId.MaxLength ? Typed + cursor : Typed;

        if (!OnTop) return;
        if (GameInput.BackPressed)
        {
            checking = false;
            Close();
            return;
        }
        ReadKeyboard();
    }

    private void ReadKeyboard()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.anyKey.wasPressedThisFrame) return;

        for (Key key = Key.A; key <= Key.Z; key++)
            if (keyboard[key].wasPressedThisFrame) Press((char)('A' + (key - Key.A)));
        for (Key key = Key.Digit1; key <= Key.Digit0; key++)
            if (keyboard[key].wasPressedThisFrame) Press((char)('0' + (key - Key.Digit1 + 1) % 10));
        for (Key key = Key.Numpad0; key <= Key.Numpad9; key++)
            if (keyboard[key].wasPressedThisFrame) Press((char)('0' + (key - Key.Numpad0)));
        if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            Erase();
            typedKey = true;
        }
    }

    private void Press(char c)
    {
        Type(c);
        typedKey = true;
    }

    private void LateUpdate()
    {
        // 키보드로 치는 동안에는 OK를 골라 둠: 다 치고 Enter를 누르면 바로 정해지고, W·A·S·D로 선택이 돌아다니지 않음
        if (!typedKey || EventSystem.current == null) return;
        typedKey = false;
        UIButtonSound.SuppressSelectSound = true;
        EventSystem.current.SetSelectedGameObject(okButton.gameObject);
        UIButtonSound.SuppressSelectSound = false;
    }
}
