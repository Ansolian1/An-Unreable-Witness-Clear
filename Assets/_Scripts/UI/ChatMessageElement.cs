using UnityEngine;
using TMPro;

public class ChatMessageElement : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI messageText; // Ссылка на Text (TMP) внутри панельки

    public void Setup(string sender, string text)
    {
        // Настраиваем цвет имени и сам текст реплики
        if (sender == "Игрок")
        {
            messageText.text = $"<color=red><b>Игрок:</b></color> {text}";
        }
        else
        {
            messageText.text = $"<color=blue><b>{sender}:</b></color> {text}";
        }
    }
}
