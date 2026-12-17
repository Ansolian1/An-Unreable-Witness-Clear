using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image _iconImage;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Button _button;

    public void Initialize(EvidenceSlotData data, Action<string> onClick)
    {
        _iconImage.sprite = data.Icon;
        _nameText.text = data.Name;
        _button.onClick.RemoveAllListeners();
        _button.onClick.AddListener(() => onClick(data.Key));
    }
}
