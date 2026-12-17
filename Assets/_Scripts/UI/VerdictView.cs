using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VerdictView : MonoBehaviour
{
    [Header("UI Элементы экрана")]
    public TMP_Text TitleText;       // "ВЕРДИКТ ОТКЛОНЕН" или "ДЕЛО ЗАКРЫТО"
    public TMP_Text SubtitleText;    // "Следствие пошло по ложному следу"
    public TMP_Text AccusedNameText; // Имя персонажа
    public TMP_Text StatusText;      // "Арестован следователем"
    public TMP_Text DescriptionText; // Главная история
    public Image HeaderBanner;       // Фон шапки (красный/зеленый)

    [SerializeField] private Button newGameButton;

    public event Action NewGameClicked;

    private void Awake()
    {
        if (newGameButton != null)
            newGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
    }

    public void ShowVerdict(DetectiveGame.Data.NPC_Profile accusedNpc, bool isGuilty)
    {
        gameObject.SetActive(true);

        AccusedNameText.text = $"РАЗЫСКИВАЕМЫЙ: {accusedNpc.Name}";
        StatusText.text = "СТАТУС ЕГО ДЕЛА: Арестован следователем.";

        if (isGuilty)
        {
            TitleText.text = "ДЕЛО УСПЕШНО ЗАКРЫТО";
            SubtitleText.text = "Истинный преступник найден";
            HeaderBanner.color = new Color(0.1f, 0.5f, 0.2f);
            DescriptionText.text = accusedNpc.SuccessVerdictText;
        }
        else
        {
            TitleText.text = "ВЕРДИКТ ОТКЛОНЕН";
            SubtitleText.text = "Следствие пошло по ложному следу";
            HeaderBanner.color = new Color(0.5f, 0.1f, 0.1f);
            DescriptionText.text = accusedNpc.FailVerdictText;
        }
    }
}