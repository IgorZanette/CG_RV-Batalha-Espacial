using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Leitura de input pelo asset InputSystem_Actions (project-wide actions):
// teclado, mouse e gamepad, com remapeamento editando o asset.
public static class GameInput
{
    static InputAction move, fire, sprint, pause;
    static bool initialized;

    static void Init()
    {
        if (initialized) return;
        initialized = true;
        var actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogWarning("Project-wide Input Actions não configurado; usando teclado direto.");
            return;
        }
        move = actions.FindAction("Player/Move");
        fire = actions.FindAction("Player/Attack");
        sprint = actions.FindAction("Player/Sprint");
        pause = actions.FindAction("Player/Pause");
        actions.Enable();
    }

    public static Vector2 Move
    {
        get
        {
            Init();
            if (move != null) return Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            float y = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            return new Vector2(x, y).normalized;
        }
    }

    public static bool FireHeld
    {
        get
        {
            Init();
            if (fire == null) return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            if (!fire.IsPressed()) return false;
            // Clique sobre a UI (ex.: botão de pausa) não atira
            if (fire.activeControl != null && fire.activeControl.device is Pointer && IsPointerOverUI()) return false;
            return true;
        }
    }

    public static bool SprintHeld
    {
        get
        {
            Init();
            if (sprint != null) return sprint.IsPressed();
            return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        }
    }

    public static bool PausePressed
    {
        get
        {
            Init();
            if (pause != null) return pause.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }
    }

    static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        initialized = false;
        move = fire = sprint = pause = null;
    }
}
