using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour
{
    private InputAction _move, _look, _jump, _interact, _cancel;

    public Vector2 Move => _move.ReadValue<Vector2>();
    public Vector2 Look => _look.ReadValue<Vector2>();
    public bool JumpPressed => _jump.WasPressedThisFrame();
    public bool InteractPressed => _interact.WasPressedThisFrame();
    public bool CancelPressed => _cancel.WasPressedThisFrame();

    void Awake()
    {
        _move = new InputAction("Move", InputActionType.Value);
        _move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        _look = new InputAction("Look", binding: "<Mouse>/delta");
        _jump = new InputAction("Jump", binding: "<Keyboard>/space");
        _interact = new InputAction("Interact", binding: "<Keyboard>/e");
        _cancel = new InputAction("Cancel", binding: "<Keyboard>/escape");
    }

    void OnEnable() { _move.Enable(); _look.Enable(); _jump.Enable(); _interact.Enable(); _cancel.Enable(); }
    void OnDisable() { _move.Disable(); _look.Disable(); _jump.Disable(); _interact.Disable(); _cancel.Disable(); }
}