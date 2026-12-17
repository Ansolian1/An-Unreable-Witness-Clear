using DetectiveGame.Data;
using DialogueModule.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MainUIPresenter
{
    private readonly MainUIView _view;
    private readonly VerdictView _verdictView;
    private readonly DatabaseManager _dbManager;
    private readonly LLMClient _llmClient;
    private readonly PromptBuilder _promptBuilder;
    private readonly DialoguePromptConfig _promptConfig;
    private readonly GameRulesController _gameRules;
    private readonly SpriteRegistry _sprites;
    private readonly DialogueSummarizer _summarizer;

    private int _currentSessionId = 1;
    private int _selectedNpcId = -1;
    private bool _sessionFinished;
    private int _currentCaseId;

    public event Action SessionStarted;
    public event Action SessionFinished;
    public event Action ProgressChanged;   // изменилось то, от чего зависят основания

    bool HasGrounds(int npcId) => _gameRules.HasGrounds(npcId, _currentSessionId);

    public MainUIPresenter(MainUIView view, VerdictView verdictView, DatabaseManager dbManager,
    LLMClient llmClient, GameRulesController gameRules, SpriteRegistry sprites,
    DialoguePromptConfig promptConfig, DialogueSummarizer summarizer)
    {
        _view = view; _verdictView = verdictView; _dbManager = dbManager;
        _llmClient = llmClient; _gameRules = gameRules; _sprites = sprites;
        _promptConfig = promptConfig;
        _promptBuilder = new PromptBuilder(_promptConfig);
        _summarizer = summarizer;

        _view.OnSendClicked += HandleSendMessage;
        _verdictView.NewGameClicked += HandleNewGame;
    }

    public void StartGame(int sessionId)
    {
        _currentSessionId = sessionId;
        var session = _dbManager.GetSession(sessionId);
        _currentCaseId = session != null ? session.CaseId : 1;
        _sessionFinished = session != null && session.IsFinished;
        _view.SetInputInteractable(!_sessionFinished);
        _selectedNpcId = -1;

        var npcStates = _dbManager.GetNpcStatesInSession(_currentSessionId);
        if (npcStates.Count > 0)
        {
            HandleNpcSelected(npcStates[0].NPCId);
        }

        var info = _dbManager.GetCaseInfo(_currentCaseId);
        if (info != null) _view.SetCaseIntro(info.Title, info.IntroDescription);

        _dbManager.GrantStartingEvidence(sessionId);
        RefreshInventory();
        SessionStarted?.Invoke();
    }

    public void Accuse(int npcId) => HandleArrest(npcId);
    public void NewGame() => HandleNewGame();

    public IReadOnlyList<SuspectInfo> GetSuspects() =>
    _dbManager.GetAllNpcs()
        .Select(p => new SuspectInfo(p.Id, p.Name, HasGrounds(p.Id)))
        .ToList();

    public void OpenDialogue(int npcId) => HandleNpcSelected(npcId);

    private void HandleNpcSelected(int npcId)
    {
        _selectedNpcId = npcId;
        var profile = _dbManager.GetNpcProfile(npcId);
        var state = _dbManager.GetNpcState(_currentSessionId, npcId);
        if (profile != null && state != null)
        {
            _view.UpdateNpcHeader(npcId, profile.Name, state.CurrentMood, state.SuspicionLevel, GetPortrait(profile));
            UpdateChatLog(npcId);
        }
    }

    private void HandleArrest(int accusedNpcId)
    {
        if (_sessionFinished) return;

        var accusedProfile = _dbManager.GetNpcProfile(accusedNpcId);
        if (accusedProfile == null)
        {
            Debug.LogWarning($"HandleArrest: NPC {accusedNpcId} не найден");
            return;
        }

        bool isGuilty = _dbManager.IsNpcGuilty(_currentCaseId, accusedNpcId);
        _sessionFinished = true;
        _dbManager.FinishSession(_currentSessionId, accusedNpcId, isGuilty);
        _view.SetInputInteractable(false);
        _verdictView.ShowVerdict(accusedProfile, isGuilty);
        SessionFinished?.Invoke();
    }

    private void HandlePresentItem(string itemKey)
    {
        if (_selectedNpcId == -1) return;
        if (_dbManager.HasEventOccurred(_currentSessionId, _selectedNpcId, itemKey)) return;
        var item = _dbManager.GetEvidenceByKey(itemKey);
        if (item == null)
        {
            Debug.LogWarning($"HandlePresentItem: улики '{itemKey}' нет в БД");
            return;
        }
        var profile = _dbManager.GetNpcProfile(_selectedNpcId);
        _dbManager.AddGameEvent(_currentSessionId, _selectedNpcId, item.ItemKey,
            $"Игрок официально показал настоящий, подлинный {item.Name}");
        _dbManager.AddSystemMessageToChat(_currentSessionId, _selectedNpcId,
            $"<color=yellow><i>Вы показали предмет [{item.Name}] персонажу {profile.Name}.</i></color>");
        UpdateChatLog(_selectedNpcId);
    }

    void RefreshInventory()
    {
        var items = _dbManager.GetInventory(_currentSessionId)
            .Select(e => new EvidenceSlotData(e.ItemKey, e.Name, e.PlayerDescription, _sprites.Get(e.SpriteKey)))
            .ToList();
        _view.DrawInventory(items, HandlePresentItem);
    }

    public bool CollectEvidence(string itemKey, out string itemName)
    {
        itemName = null;
        if (_sessionFinished) return false;
        if (!_dbManager.AddFoundEvidence(_currentSessionId, itemKey)) return false;
        itemName = _dbManager.GetEvidenceByKey(itemKey)?.Name ?? itemKey;
        RefreshInventory();
        return true;
    }

    public HashSet<string> GetFoundKeys() =>
        new HashSet<string>(_dbManager.GetFoundKeys(_currentSessionId));

    private async void HandleSendMessage(string text)
    {
        if (_selectedNpcId == -1 || string.IsNullOrWhiteSpace(text)) return;

        int npcId = _selectedNpcId;
        int sessionId = _currentSessionId;
        var profile = _dbManager.GetNpcProfile(npcId);
        var state = _dbManager.GetNpcState(_currentSessionId, npcId);

        DialogueContext context = BuildDialogueContext(profile, state);
        string systemPrompt = _promptBuilder.Build(context);

        _dbManager.AddPlayerMessageToChat(_currentSessionId, npcId, text);
        _view.ClearInput();
        UpdateChatLog(npcId);
        _view.SetInputInteractable(false);

        try
        {
            string rawJsonResponse = await _llmClient.SendRequestAsync(systemPrompt, text);
            string content = rawJsonResponse != null ? LLMParser.ExtractContent(rawJsonResponse) : null;
            DialogueResult result = content != null ? DialogueJsonParser.Parse(content) : null;

            if (_sessionFinished || sessionId != _currentSessionId) return;

            if (result == null || result.IsError)
            {
                Debug.LogWarning($"HandleSendMessage: ошибка диалога: {result?.ErrorMessage ?? "нет ответа"}");
                _dbManager.AddSystemMessageToChat(_currentSessionId, npcId,
                    "[Связь с собеседником прервана. Попробуйте повторить вопрос.]");
                if (_selectedNpcId == npcId) UpdateChatLog(npcId);
                return;
            }

            _dbManager.AddMessageToChatLog(_currentSessionId, npcId, profile.Name, result.DialogueText);
            ApplyDialogueResult(npcId, state, result);
            _dbManager.TouchSession(_currentSessionId);
            _ = _summarizer.TryCompactAsync(_currentSessionId, npcId, profile.Name);

            ProgressChanged?.Invoke();

            if (_selectedNpcId == npcId)
            {
                var updatedState = _dbManager.GetNpcState(_currentSessionId, npcId);
                _view.UpdateNpcHeader(npcId, profile.Name, updatedState.CurrentMood, updatedState.SuspicionLevel, GetPortrait(profile));
                UpdateChatLog(npcId);
            }
        }
        finally
        {
            if (!_sessionFinished) _view.SetInputInteractable(true);
        }
    }

    private DialogueContext BuildDialogueContext(NPC_Profile profile, Session_NPC_State state)
    {
        var context = new DialogueContext
        {
            CharacterName = profile.Name,
            CharacterSystemPrompt = profile.SystemPrompt,
            KnownFactsText = _dbManager.GetFacts(profile.Id),
            WorldEventsText = _dbManager.GetEvents(_currentSessionId, profile.Id),
            HistoryText = _dbManager.GetHistory(_currentSessionId, profile.Id)
        };

        context.TextStates.Add(new DialogueTextState { Key = "Mood", Value = state.CurrentMood });

        var suspicionDef = _promptConfig.ParameterDefinitions.FirstOrDefault(p => p.Key == "Suspicion");
        context.Parameters.Add(new DialogueParameter
        {
            Key = "Suspicion",
            DisplayName = suspicionDef?.DisplayName ?? "Suspicion",
            Value = state.SuspicionLevel,
            MinValue = suspicionDef?.MinValue ?? 0,
            MaxValue = suspicionDef?.MaxValue ?? 100
        });

        return context;
    }

    private void ApplyDialogueResult(int npcId, Session_NPC_State currentState, DialogueResult result)
    {
        string newMood = result.TextStateUpdates.FirstOrDefault(t => t.Key == "Mood")?.NewValue
                          ?? currentState.CurrentMood;
        int suspicionDelta = result.ParameterDeltas.FirstOrDefault(p => p.Key == "Suspicion")?.Delta ?? 0;
        _dbManager.UpdateNPCState(_currentSessionId, npcId, newMood, suspicionDelta);
    }

    private void UpdateChatLog(int npcId)
    {
        _view.ClearChat();
        var logs = _dbManager.GetChatLogs(_currentSessionId, npcId);
        foreach (var log in logs)
        {
            _view.AddChatMessage(log.SenderName, log.MessageText);
        }
    }

    private Sprite GetPortrait(NPC_Profile profile) => _sprites.Get(profile.PortraitId);

    private void HandleNewGame()
    {
        var old = _dbManager.GetSession(_currentSessionId);
        if (old != null && !old.IsFinished) _dbManager.DeleteSession(_currentSessionId);

        int newSessionId = _dbManager.CreateSession(_currentCaseId, "Игрок");
        _view.ClearChat();
        _verdictView.gameObject.SetActive(false);   // скрыть экран вердикта
        StartGame(newSessionId);
    }

    public void Dispose()
    {
        _view.OnSendClicked -= HandleSendMessage;
        _verdictView.NewGameClicked -= HandleNewGame;
    }

    public string BuildDebugSystemPrompt(out string npcName, out int suspicion)
    {
        npcName = null; suspicion = 0;
        if (_selectedNpcId == -1) return null;
        var profile = _dbManager.GetNpcProfile(_selectedNpcId);
        var state = _dbManager.GetNpcState(_currentSessionId, _selectedNpcId);
        npcName = profile.Name;
        suspicion = state.SuspicionLevel;
        return _promptBuilder.Build(BuildDialogueContext(profile, state));
    }
}