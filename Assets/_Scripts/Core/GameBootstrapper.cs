using UnityEngine;

public class GameBootstrapper : MonoBehaviour
{
    [Header("Настройки сети")]
    public string modelName = "gpt-4o";
    [SerializeField] private int caseId = 1;

    [Header("Диалоговый модуль")]
    public DialogueModule.Core.DialoguePromptConfig promptConfig;

    [Header("Зависимости")]
    public MainUIView mainUiView;
    public VerdictView verdictView;
    public DatabaseManager dbManager;
    public SpriteRegistry spriteRegistry;
    public DialogueWindowController dialogueWindow;
    public EvidenceSceneController evidenceScene;
    public AccusationWindowController accusationWindow;

    private MainUIPresenter _presenter;
    private LLMClient _llmClient;
    private GameRulesController _gameRules;
    private LLMClient _summarizerClient;
    private DialogueSummarizer _summarizer;
    private bool _keyMissing;

    [SerializeField] ModelComparisonRunner comparisonRunner;
    [SerializeField] private FirstPersonController player;
    [SerializeField] private MainMenuController mainMenu;

    void Start()
    {
        if (!ApiKeyProvider.TryGet(out var apiKey))
        {
            _keyMissing = true;
            Debug.LogError($"API-ключ не найден. Задайте переменную {ApiKeyProvider.EnvVarName} " +
                           $"или положите ключ в файл: {ApiKeyProvider.FilePath}");
        }

        _llmClient = new LLMClient(apiKey, modelName);
        _summarizerClient = new LLMClient(apiKey, "gpt-4o-mini"); // отдельный клиент
        _summarizer = new DialogueSummarizer(_summarizerClient, dbManager);
        _gameRules = new GameRulesController(dbManager);
        _presenter = new MainUIPresenter(mainUiView, verdictView, dbManager, _llmClient,
            _gameRules, spriteRegistry, promptConfig, _summarizer);

        var last = dbManager.GetLastActiveSession();
        bool hasSave = last != null;
        int sessionId = hasSave ? last.SessionId : dbManager.CreateSession(caseId, "Игрок");
        _presenter.StartGame(sessionId);

        dialogueWindow.Init(_presenter);
        evidenceScene.Init(_presenter);
        accusationWindow.Init(_presenter);
        comparisonRunner.Init(_presenter, apiKey);

        _presenter.SessionStarted += player.ResetToStart;
        mainMenu.Init(_presenter, hasSave);
    }

    void OnGUI()
    {
        if (!_keyMissing || ApiKeyProvider.HasKey) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        style.normal.textColor = Color.red;
        GUI.Label(new Rect(10, 10, 1200, 80),
            $"API-ключ не найден. Положите его в файл:\n{ApiKeyProvider.FilePath}", style);
    }

    void OnDestroy()
    {
        if (_presenter != null && player != null) _presenter.SessionStarted -= player.ResetToStart;
        _presenter?.Dispose();
    }
}