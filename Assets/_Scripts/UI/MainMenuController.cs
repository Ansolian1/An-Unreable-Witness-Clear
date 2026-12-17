using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenuController : MonoBehaviour
{
    [SerializeField] PlayerInputReader input;
    [SerializeField] PlayerModeController mode;
    [SerializeField] GameObject root;            // панель меню
    [SerializeField] Button continueButton;
    [SerializeField] Button newGameButton;
    [SerializeField] Button quitButton;
    [SerializeField] TMP_Text newGameLabel;      // текст на кнопке «Новая игра»

    const string NewGameText = "Новая игра";
    const string ConfirmText = "Удалить прогресс? Нажмите ещё раз";

    MainUIPresenter _presenter;
    ApiKeyMenuUI _apiKeyMenu;
    bool _hasProgress;
    bool _confirming;
    PlayerMode _prevMode;

    public void Init(MainUIPresenter presenter, bool hasSave)
    {
        _presenter = presenter;
        continueButton.onClick.AddListener(Close);
        newGameButton.onClick.AddListener(OnNewGame);
        quitButton.onClick.AddListener(Quit);
        if (_apiKeyMenu == null)
        {
            _apiKeyMenu = gameObject.AddComponent<ApiKeyMenuUI>();
            _apiKeyMenu.Initialize(root.transform, OnApiKeyAvailabilityChanged);
        }
        Open(hasSave);
        _prevMode = mode.Mode;
    }

    void Open(bool hasProgress)
    {
        _hasProgress = hasProgress;
        _confirming = false;
        newGameLabel.text = NewGameText;
        bool hasKey = _apiKeyMenu == null || _apiKeyMenu.HasKey;
        continueButton.interactable = hasProgress && hasKey;
        newGameButton.interactable = hasKey;
        root.SetActive(true);
        mode.Set(PlayerMode.Menu);
    }

    void OnApiKeyAvailabilityChanged(bool hasKey)
    {
        if (continueButton != null) continueButton.interactable = _hasProgress && hasKey;
        if (newGameButton != null) newGameButton.interactable = hasKey;
    }

    void Close()
    {
        root.SetActive(false);
        mode.Set(PlayerMode.Exploring);
    }

    void OnNewGame()
    {
        if (_apiKeyMenu != null && !_apiKeyMenu.HasKey) return;
        if (_hasProgress && !_confirming)
        {
            _confirming = true;
            newGameLabel.text = ConfirmText;
            return;
        }
        _presenter.NewGame();
        Close();
    }

    void Quit()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        if (_presenter == null) return;

        if (input.CancelPressed)
        {
            if (root.activeSelf)
            {
                if (_hasProgress) Close();
            }
            // Открываем паузу только если режим был Exploring и в прошлом кадре:
            // иначе Escape, закрывший диалог или окно обвинения, сразу открыл бы и меню.
            else if (_prevMode == PlayerMode.Exploring && mode.Mode == PlayerMode.Exploring)
                Open(true);
        }
        _prevMode = mode.Mode;
    }
}