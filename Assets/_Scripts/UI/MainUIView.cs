using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainUIView : MonoBehaviour
{
    [Header("Right Panel (Current NPC Info)")]
    [SerializeField] private TextMeshProUGUI activeNpcNameText;
    [SerializeField] private Image activeNpcPortrait;

    [Header("Middle Panel (Case Description)")]
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI titleText;

    [Header("Chat Prefabs & Containers")]
    [SerializeField] private Transform chatContentContainer;
    [SerializeField] private GameObject chatMessagePrefab;
    [SerializeField] private ScrollRect chatScrollRect;
    [SerializeField] private TMP_InputField playerInputField;
    [SerializeField] private Button sendButton;

    [Header("Inventory Setup")]
    public Transform InventoryGrid;
    public GameObject InventorySlotPrefab;

    public event Action<string> OnSendClicked;

    private void Start()
    {
        sendButton.onClick.AddListener(() => OnSendClicked?.Invoke(playerInputField.text));
    }

    public void SetCaseIntro(string title, string introDescription)
    {
        titleText.text = title;
        descriptionText.text = introDescription;
    }

    public void UpdateNpcHeader(int npcId, string npcName, string mood, int suspicion, Sprite portrait)
    {
        activeNpcNameText.text = $"{npcName}\n{mood}\nУровень подозрительности - {suspicion}";
        activeNpcPortrait.sprite = portrait;
        activeNpcPortrait.enabled = portrait != null;
    }

    public void ClearChat()
    {
        foreach (Transform child in chatContentContainer) Destroy(child.gameObject);
    }

    public void AddChatMessage(string senderName, string messageText)
    {
        GameObject newBubble = Instantiate(chatMessagePrefab, chatContentContainer);
        ChatMessageElement messageScript = newBubble.GetComponent<ChatMessageElement>();
        messageScript.Setup(senderName, messageText);
        StartCoroutine(ScrollToBottomCoroutine());
    }

    public void ClearInput()
    {
        playerInputField.text = "";
    }

    private IEnumerator ScrollToBottomCoroutine()
    {
        yield return null;
        yield return null;
        LayoutRebuilder.ForceRebuildLayoutImmediate(chatScrollRect.content);
        chatScrollRect.verticalNormalizedPosition = 0f;
    }

    public void DrawInventory(IReadOnlyList<EvidenceSlotData> items, Action<string> onSlotClicked)
    {
        foreach (Transform child in InventoryGrid)
            Destroy(child.gameObject);

        foreach (var item in items)
        {
            GameObject slotGo = Instantiate(InventorySlotPrefab, InventoryGrid);
            slotGo.GetComponent<InventorySlotUI>().Initialize(item, onSlotClicked);
        }
    }

    public void SetInputInteractable(bool interactable, string placeholderWhenDisabled = "NPC печатает...")
    {
        playerInputField.interactable = interactable;
        sendButton.interactable = interactable;

        var placeholder = playerInputField.placeholder as TMP_Text;
        if (placeholder != null)
            placeholder.text = interactable ? "Введите сообщение..." : placeholderWhenDisabled;
    }
}