using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// 폰·태블릿 조작. 화면 아무 곳이나 밀면 기체가 손가락이 움직인 만큼 따라가고(손가락이 기체를 가리지 않음),
/// 두 번째 손가락을 대고 있으면 저속 이동이 된다. 필살기와 일시정지는 화면의 TouchButton으로 누른다.
/// 다른 스크립트보다 먼저 실행되어, 읽은 값을 GameInput과 PlayerController가 같은 프레임에 쓴다.
/// </summary>
[DefaultExecutionOrder(-200)]
public class TouchControls : MonoBehaviour
{
    private struct Finger
    {
        public int id;
        public Vector2 position;
        public bool onButton;
        /// <summary>화면 해상도가 바뀌어 다음에 움직일 때부터 다시 재야 하는지</summary>
        public bool rebase;
    }

    /// <summary>지금 터치로 하고 있는지 (키보드나 패드를 쓰면 꺼짐). 터치용 버튼과 안내 글을 보일지 정한다</summary>
    public static bool Active { get; private set; }
    public static event Action ActiveChanged;

    /// <summary>기체를 끄는 손가락이 있는지</summary>
    public static bool Dragging { get; private set; }
    /// <summary>이번 프레임에 손가락이 움직인 거리 (화면 픽셀)</summary>
    public static Vector2 Drag { get; private set; }
    /// <summary>두 손가락을 대고 있는지 (저속 이동)</summary>
    public static bool FocusHeld { get; private set; }
    public static bool SpecialPressed { get; private set; }
    public static bool PausePressed { get; private set; }
    public static bool SkipPressed { get; private set; }
    /// <summary>버튼이 아닌 곳을 새로 눌렀는지 (스토리 넘기기)</summary>
    public static bool Tapped { get; private set; }

    // 화면에 닿아 있는 손가락들 (먼저 닿은 순서)
    private static readonly List<Finger> fingers = new List<Finger>();
    private static readonly List<int> touching = new List<int>();
    // 자리마다 이미 처리한 "뗌"의 시작 시각. 뗀 손가락의 기록은 그 자리에 새 손가락이 올 때까지 계속 남아 있어서,
    // 하나만 기억하면 다른 손가락을 뗄 때 예전에 뗀 버튼 누름을 새로 누른 것으로 잘못 본다
    private static double[] ended = Array.Empty<double>();
    private static Vector2 screenSize;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        fingers.Clear();
        ended = Array.Empty<double>();
        ActiveChanged = null;
        Active = Application.isMobilePlatform;
        ClearFrame();
        Dragging = FocusHeld = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject("TouchControls", typeof(TouchControls)));

    /// <summary>기체를 조종하는 중인지 (필살기·일시정지 버튼은 이때만 눌림)</summary>
    private static bool Playing =>
        Time.timeScale > 0f && !PauseManager.IsPaused && !GameFlow.InCutscene && !ScreenFader.IsBusy &&
        !GameOverManager.IsShowing && !ClearUIManager.IsShowing && WeaponSelect.Current == null && AbilitySelect.Current == null;

    private static void ClearFrame()
    {
        Drag = Vector2.zero;
        SpecialPressed = PausePressed = SkipPressed = Tapped = false;
    }

    private void Update()
    {
        ClearFrame();
        if (Active && OtherDeviceUsed()) SetActive(false);

        // 그리는 해상도가 바뀌면 같은 자리의 좌표도 달라지므로, 누르고 있던 손가락 때문에 기체가 튀지 않게 함
        if (screenSize != Playfield.ScreenSize)
        {
            screenSize = Playfield.ScreenSize;
            for (int i = 0; i < fingers.Count; i++)
            {
                Finger f = fingers[i];
                f.rebase = true;
                fingers[i] = f;
            }
        }

        Touchscreen screen = Touchscreen.current;
        if (screen == null) fingers.Clear();
        else
        {
            touching.Clear();
            if (ended.Length != screen.touches.Count) ended = new double[screen.touches.Count];
            for (int slot = 0; slot < ended.Length; slot++) Read(screen.touches[slot], slot);
            // 떼자마자 다시 대면 뗀 신호를 볼 새 없이 새 손가락으로 바뀌므로, 화면에 없는 손가락은 지움
            for (int i = fingers.Count - 1; i >= 0; i--)
                if (!touching.Contains(fingers[i].id)) fingers.RemoveAt(i);
        }

        int free = 0;
        foreach (Finger finger in fingers) if (!finger.onButton) free++;
        Dragging = free > 0;
        FocusHeld = free > 1;
    }

    private static void Read(TouchControl touch, int slot)
    {
        TouchPhase phase = touch.phase.ReadValue();
        if (phase == TouchPhase.None) return;

        int id = touch.touchId.ReadValue();
        Vector2 position = touch.position.ReadValue();
        int index = IndexOf(id);

        if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
        {
            double began = touch.startTime.ReadValue();
            bool handled = ended[slot] == began;
            ended[slot] = began;
            if (index >= 0) fingers.RemoveAt(index);
            // 한 프레임 안에 눌렀다 뗀 손가락도 놓치지 않음
            else if (!handled && phase == TouchPhase.Ended) Press(position);
            return;
        }

        touching.Add(id);
        if (index < 0)
        {
            fingers.Add(new Finger { id = id, position = position, onButton = Press(position) });
            return;
        }

        Finger finger = fingers[index];
        // 버튼이 아닌 곳을 가장 먼저 누른 손가락이 기체를 끔
        if (finger.rebase) finger.rebase = position == finger.position;
        else if (!finger.onButton && FirstFree() == index) Drag += position - finger.position;
        finger.position = position;
        fingers[index] = finger;
    }

    // 람다로 찾으면 손가락이 닿아 있는 내내 프레임마다 메모리를 새로 잡아서, 직접 훑음
    private static int IndexOf(int id)
    {
        for (int i = 0; i < fingers.Count; i++)
            if (fingers[i].id == id) return i;
        return -1;
    }

    /// <summary>버튼이 아닌 곳을 누르고 있는 첫 손가락</summary>
    private static int FirstFree()
    {
        for (int i = 0; i < fingers.Count; i++)
            if (!fingers[i].onButton) return i;
        return -1;
    }

    /// <summary>새로 닿은 손가락 처리. 버튼을 눌렀으면 true</summary>
    private static bool Press(Vector2 position)
    {
        SetActive(true);
        foreach (TouchButton button in TouchButton.All)
        {
            bool usable = button.kind == TouchButton.Kind.Skip ? StoryIntroManager.IsPlaying || EndingStoryManager.IsPlaying : Playing;
            if (!usable || !button.Contains(position)) continue;

            switch (button.kind)
            {
                case TouchButton.Kind.Special: SpecialPressed = true; break;
                case TouchButton.Kind.Pause: PausePressed = true; break;
                case TouchButton.Kind.Skip: SkipPressed = true; break;
            }
            button.Punch();
            return true;
        }
        Tapped = true;
        return false;
    }

    /// <summary>웹 페이지가 가려지면(홈으로 나가기, 탭 바꾸기, 화면 끄기) 페이지가 부름</summary>
    public void OnPageHidden()
    {
        fingers.Clear();
        PauseManager pause = FindAnyObjectByType<PauseManager>();
        if (pause != null) pause.AutoPause();
    }

    private static bool OtherDeviceUsed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        Gamepad pad = Gamepad.current;
        return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame ||
                               pad.dpad.IsActuated(0.5f) || pad.leftStick.IsActuated(0.5f));
    }

    private static void SetActive(bool active)
    {
        if (Active == active) return;
        Active = active;
        ActiveChanged?.Invoke();
    }
}
