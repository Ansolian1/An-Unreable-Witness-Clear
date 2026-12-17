using System;
using UnityEngine;

public enum PlayerMode { Exploring, Dialogue, Menu }

public class PlayerModeController : MonoBehaviour
{
    public PlayerMode Mode { get; private set; } = PlayerMode.Exploring;
    public event Action<PlayerMode> Changed;

    void Start() => Apply();

    public void Set(PlayerMode mode)
    {
        if (Mode == mode) return;
        Mode = mode;
        Apply();
        Changed?.Invoke(mode);
    }

    private void Apply()
    {
        bool exploring = Mode == PlayerMode.Exploring;
        Cursor.lockState = exploring ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !exploring;
    }
}