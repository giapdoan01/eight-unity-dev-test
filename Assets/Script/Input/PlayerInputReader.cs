using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string moveActionName = "Move";
    [SerializeField] private string attackActionName = "Attack";

    private InputAction moveAction;
    private InputAction attackAction;

    public Vector2 MoveInput => moveAction == null ? Vector2.zero : moveAction.ReadValue<Vector2>();
    public bool AttackPressed => attackAction != null && attackAction.WasPressedThisFrame();

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError("PlayerInputReader requires an InputActionAsset.", this);
            return;
        }

        InputActionMap actionMap = inputActions.FindActionMap(actionMapName, true);
        moveAction = actionMap.FindAction(moveActionName, true);
        attackAction = actionMap.FindAction(attackActionName, true);
    }

    private void OnEnable()
    {
        if (inputActions != null)
        {
            inputActions.FindActionMap(actionMapName).Enable();
        }
    }

    private void OnDisable()
    {
        if (inputActions != null)
        {
            inputActions.FindActionMap(actionMapName).Disable();
        }
    }
}
