using System;
using UnityEngine;

public class NpcActor : MonoBehaviour, IInteractable
{
    [SerializeField] private int npcId;
    [SerializeField] private string prompt = "Поговорить";

    public int NpcId => npcId;
    public string Prompt => prompt;
    public event Action<int> DialogueRequested;

    public void Interact(PlayerInteractor who) => DialogueRequested?.Invoke(npcId);
}