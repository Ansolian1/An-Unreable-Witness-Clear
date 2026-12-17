using TMPro;
using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private PlayerModeController mode;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float distance = 3f;
    [SerializeField] private LayerMask mask = ~0;
    [SerializeField] private TMP_Text promptText;   // "[E] Поговорить", можно пустым

    private string _message;
    private float _messageUntil;

    public void ShowMessage(string text, float seconds = 2.5f)
    {
        _message = text;
        _messageUntil = Time.time + seconds;
    }

    void Update()
    {
        IInteractable target = null;

        if (mode.Mode == PlayerMode.Exploring)
        {
            var ray = new Ray(cameraTransform.position, cameraTransform.forward);
            if (Physics.Raycast(ray, out var hit, distance, mask, QueryTriggerInteraction.Ignore))
                target = hit.collider.GetComponentInParent<IInteractable>();
        }
        else
        {
            _messageUntil = 0f;   // открыли диалог/меню — сообщение не должно висеть поверх окна
        }

        if (promptText != null)
        {
            if (Time.time < _messageUntil) promptText.text = _message;
            else promptText.text = target != null ? $"[E] {target.Prompt}" : "";
        }

        if (target != null && input.InteractPressed)
            target.Interact(this);
    }
}