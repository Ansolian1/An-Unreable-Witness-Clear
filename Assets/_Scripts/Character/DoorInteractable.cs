using UnityEngine;

public class DoorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] string promptReady = "Выйти и назвать виновного";
    [SerializeField] string promptNotReady = "Уйти (оснований для обвинения пока нет)";

    public bool HasGrounds { get; set; }
    public string Prompt => HasGrounds ? promptReady : promptNotReady;

    public event System.Action Used;
    public void Interact(PlayerInteractor who) => Used?.Invoke();
}