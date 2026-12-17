using System;
using UnityEngine;

public class EvidencePickup : MonoBehaviour, IInteractable
{
    [SerializeField] string itemKey;
    [SerializeField] string prompt = "Осмотреть";

    public string ItemKey => itemKey;
    public string Prompt => prompt;
    public event Action<EvidencePickup, PlayerInteractor> Collected;

    public void Interact(PlayerInteractor who) => Collected?.Invoke(this, who);
}