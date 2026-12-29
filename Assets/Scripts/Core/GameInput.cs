using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 게임 전체에서 쓰는 입력을 한곳에서 읽는다 (새 Input System, 키보드 + 게임패드 + 터치).
/// 프로젝트 액션(InputSystem_Actions)의 Player 맵을 사용하고,
/// 액션이 없을 때는 같은 바인딩으로 만든 기본 액션을 쓴다.
///
///   이동      : WASD / 방향키 / 왼쪽 스틱 / 십자키
///   필살기    : Space / A(South) / 오른쪽 트리거
///   저속 이동 : Shift / 왼쪽·오른쪽 범퍼 (누르고 있는 동안)
///   일시정지  : Esc / Start
///   뒤로      : Esc / B(East)
///   스토리 넘기기 : Space / Enter / 마우스 왼쪽 / A
///   스토리 건너뛰기 : Esc / Start
///   터치는 TouchControls가 읽는다 (기체를 끄는 거리는 PlayerController가 직접 씀)
/// </summary>
public static class GameInput
{
    private static InputAction move, special, focus, pause, back, advance, skip, navigate;
    private static bool ready;

    /// <summary>마지막으로 움직일 때 게임패드를 썼는지 (화면에 띄울 버튼 이름을 고를 때)</summary>
    public static bool UsingGamepad { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => ready = UsingGamepad = false;

    private static void Ensure()
    {
        if (ready) return;
        ready = true;

        InputActionAsset asset = InputSystem.actions;
        InputActionMap player = asset != null ? asset.FindActionMap("Player") : null;
        InputActionMap ui = asset != null ? asset.FindActionMap("UI") : null;

        move = player?.FindAction("Move");
        special = player?.FindAction("Special");
        focus = player?.FindAction("Focus");
        pause = player?.FindAction("Pause");
        back = player?.FindAction("Back");
        advance = player?.FindAction("Advance");
        skip = player?.FindAction("Skip");
        navigate = ui?.FindAction("Navigate");

        player?.Enable();
        ui?.Enable();

        if (move == null)
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.AddBinding("<Gamepad>/dpad");
            move.Enable();
        }
        if (navigate == null) navigate = move;

        focus ??= CreateButton("Focus", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder");
        special ??= CreateButton("Special", "<Keyboard>/space", "<Gamepad>/buttonSouth", "<Gamepad>/rightTrigger");
        pause ??= CreateButton("Pause", "<Keyboard>/escape", "<Gamepad>/start");
        back ??= CreateButton("Back", "<Keyboard>/escape", "<Gamepad>/buttonEast");
        advance ??= CreateButton("Advance", "<Keyboard>/space", "<Keyboard>/enter", "<Mouse>/leftButton", "<Gamepad>/buttonSouth");
        skip ??= CreateButton("Skip", "<Keyboard>/escape", "<Gamepad>/start");
    }

    private static InputAction CreateButton(string name, params string[] bindings)
    {
        var action = new InputAction(name, InputActionType.Button);
        foreach (string path in bindings)
            action.AddBinding(path);
        action.Enable();
        return action;
    }

    /// <summary>이동 입력 (-1~1, 대각선도 길이 1을 넘지 않음)</summary>
    public static Vector2 Move
    {
        get
        {
            Ensure();
            Vector2 value = move.ReadValue<Vector2>();
            if (value != Vector2.zero && move.activeControl != null) UsingGamepad = move.activeControl.device is Gamepad;
            return value.sqrMagnitude > 1f ? value.normalized : value;
        }
    }

    /// <summary>저속 이동 키를 누르고 있는지 (촘촘한 탄막을 빠져나갈 때)</summary>
    public static bool FocusHeld { get { Ensure(); return focus.IsPressed() || TouchControls.FocusHeld; } }

    public static bool SpecialPressed { get { Ensure(); return special.WasPressedThisFrame() || TouchControls.SpecialPressed; } }
    public static bool PausePressed { get { Ensure(); return pause.WasPressedThisFrame() || TouchControls.PausePressed; } }
    public static bool BackPressed { get { Ensure(); return back.WasPressedThisFrame(); } }
    public static bool AdvancePressed { get { Ensure(); return advance.WasPressedThisFrame() || TouchControls.Tapped; } }
    public static bool SkipPressed { get { Ensure(); return skip.WasPressedThisFrame() || TouchControls.SkipPressed; } }

    /// <summary>메뉴에서 방향 입력이 새로 들어왔는지 (선택된 버튼이 없을 때 첫 버튼을 고르는 데 사용)</summary>
    public static bool NavigatePressed
    {
        get
        {
            Ensure();
            return navigate.WasPressedThisFrame() || navigate.ReadValue<Vector2>().sqrMagnitude > 0.25f && navigate.WasPerformedThisFrame();
        }
    }
}
