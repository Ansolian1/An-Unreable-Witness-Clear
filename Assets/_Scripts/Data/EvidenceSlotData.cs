using UnityEngine;

public readonly struct EvidenceSlotData
{
    public readonly string Key;
    public readonly string Name;
    public readonly string Description;
    public readonly Sprite Icon;

    public EvidenceSlotData(string key, string name, string description, Sprite icon)
    {
        Key = key; Name = name; Description = description; Icon = icon;
    }
}