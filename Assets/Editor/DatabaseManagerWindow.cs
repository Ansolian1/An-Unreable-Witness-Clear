using DetectiveGame.Data;
using SQLite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class DatabaseManagerWindow : EditorWindow
{
    private string _dbPath => Path.Combine(Application.streamingAssetsPath, "DetectiveGame.db");
    //string _dbPath = Path.Combine(Application.persistentDataPath, "DetectiveGame.db");

    private int _currentTab = 0;
    private string[] _tabNames = { "Профили NPC", "Словарь Фактов", "Тест-стенд (Сессии)" };

    private SQLiteConnection _dbConnection;
    private List<NPC_Profile> _npcList = new List<NPC_Profile>();
    private List<Fact_Dictionary> _factsList = new List<Fact_Dictionary>();
    private List<NPC_Fact_Knowledge> _currentNpcKnowledge = new List<NPC_Fact_Knowledge>();
    private List<GameSession> _sessionsList = new List<GameSession>();

    private Session_NPC_State _currentEditedState = null;
    private List<GameEventLog> _currentEventLog = new List<GameEventLog>();
    private List<DialogueLog> _currentDialogueLog = new List<DialogueLog>();

    private string _newEventType = "Улика";
    private string _newEventDescription = "";

    private Vector2 _scrollEvents;
    private Vector2 _scrollDialogue;
    private Vector2 _scrollPositionList;
    private Vector2 _scrollPositionPrompt;
    
    private int _selectedIndexNPC = -1;
    private int _selectedIndexFact = -1;
    private int _selectedSessionIndex = -1;

    private string _newDialogueSender = "Игрок";
    private string _newDialogueRole = "user";
    private string _newDialogueText = "";


    [MenuItem("Detective Tools/Управление БД (CRUD)")]
    public static void ShowWindow()
    {
        GetWindow<DatabaseManagerWindow>("Управление БД");
    }

    private void OnEnable()
    {
        ConnectToDatabase();
        LoadData();
    }

    private void OnDisable()
    {
        if (_dbConnection != null)
        {
            _dbConnection.Close();
            _dbConnection = null;
        }
    }

    private static string Now() => DateTime.UtcNow.ToString("o");
    private void ConnectToDatabase()
    {
        if (!Directory.Exists(Application.streamingAssetsPath))
        {
            Directory.CreateDirectory(Application.streamingAssetsPath);
        }

        // Создаем подключение
        _dbConnection = new SQLiteConnection(_dbPath);

        // Магия SQLite-net: Если таблицы нет, она создастся автоматически!
        _dbConnection.CreateTable<NPC_Profile>();
        _dbConnection.CreateTable<Fact_Dictionary>();
        _dbConnection.CreateTable<NPC_Fact_Knowledge>();
        _dbConnection.CreateTable<GameSession>();
        _dbConnection.CreateTable<Session_NPC_State>();
        _dbConnection.CreateTable<GameEventLog>();
        _dbConnection.CreateTable<DialogueLog>();
        _dbConnection.CreateTable<SessionEvidence>();
    }

    private void LoadData()
    {
        if (_dbConnection == null) return;
        // SELECT * FROM NPC_Profile
        _npcList = _dbConnection.Table<NPC_Profile>().ToList();
        _factsList = _dbConnection.Table<Fact_Dictionary>().ToList();
        RefreshNpcKnowledgeList();

        if (_selectedIndexNPC >= _npcList.Count) _selectedIndexNPC = -1;
        if (_selectedIndexFact >= _factsList.Count) _selectedIndexFact = -1;

        _sessionsList = _dbConnection.Table<GameSession>().ToList();
        if (_selectedSessionIndex >= _sessionsList.Count) _selectedSessionIndex = -1;
        RefreshSessionData();
    }
    private void RefreshNpcKnowledgeList()
    {
        if (_selectedIndexNPC >= 0 && _selectedIndexNPC < _npcList.Count)
        {
            int currentNpcId = _npcList[_selectedIndexNPC].Id;
            // SELECT * FROM NPC_Fact_Knowledge WHERE NPCId = currentNpcId
            _currentNpcKnowledge = _dbConnection.Table<NPC_Fact_Knowledge>()
                                                .Where(k => k.NPCId == currentNpcId).ToList();
        }
    }

    private void AddNewNpc()
    {
        var newNpc = new NPC_Profile
        {
            Name = "Новый персонаж",
            SystemPrompt = "Ты - персонаж игры..."
        };

        _dbConnection.Insert(newNpc); // INSERT
        LoadData(); // Перезагружаем список
        _selectedIndexNPC = _npcList.Count - 1; // Выделяем нового

        Debug.Log("<color=green>Новый NPC добавлен в БД!</color>");
    }

    private void SaveCurrentNpc()
    {
        if (_selectedIndexNPC >= 0 && _selectedIndexNPC < _npcList.Count)
        {
            var npc = _npcList[_selectedIndexNPC];
            _dbConnection.Update(npc); // UPDATE
            Debug.Log($"<color=green>Профиль [{npc.Name}] успешно сохранен в БД!</color>");
            LoadData(); // Обновляем UI
        }
    }

    private void DeleteCurrentNpc()
    {
        if (_selectedIndexNPC >= 0 && _selectedIndexNPC < _npcList.Count)
        {
            var npc = _npcList[_selectedIndexNPC];
            _dbConnection.Delete<NPC_Profile>(npc.Id); // DELETE
            Debug.Log($"<color=red>Профиль [{npc.Name}] удален из БД!</color>");
            _selectedIndexNPC = -1;
            LoadData(); // Обновляем UI
        }
    }

    private void AddNewFact()
    {
        var newFact = new Fact_Dictionary
        {
            FactKey = "Пуговица",
            HiddenDescription = "Пуговица от медицинской формы, найдена в палате убитого"
        };

        _dbConnection.Insert(newFact); // INSERT
        LoadData(); // Перезагружаем список
        _selectedIndexFact = _factsList.Count - 1; // Выделяем нового

        Debug.Log("<color=green>Новый факт добавлен в БД!</color>");
    }

    private void SaveCurrentFact()
    {
        if (_selectedIndexFact >= 0 && _selectedIndexFact < _factsList.Count)
        {
            var fact = _factsList[_selectedIndexFact];
            fact.FactKey = fact.FactKey?.Trim();
            _dbConnection.Update(fact); // UPDATE
            Debug.Log($"<color=green>Профиль [{fact.FactKey}] успешно сохранен в БД!</color>");
            LoadData(); // Обновляем UI
        }
    }

    private void DeleteCurrentFact()
    {
        if (_selectedIndexFact >= 0 && _selectedIndexFact < _factsList.Count)
        {
            var fact= _factsList[_selectedIndexFact];
            _dbConnection.Delete<Fact_Dictionary>(fact.Id); // DELETE
            Debug.Log($"<color=red>Профиль [{fact.FactKey}] удален из БД!</color>");
            _selectedIndexFact = -1;
            LoadData(); // Обновляем UI
        }
    }
    private void AddDialogueLogEntry()
    {
        if (_selectedSessionIndex < 0 || _selectedIndexNPC < 0) return;
        if (string.IsNullOrWhiteSpace(_newDialogueText)) return;

        var newEntry = new DialogueLog
        {
            SessionId = _sessionsList[_selectedSessionIndex].SessionId,
            NpcId = _npcList[_selectedIndexNPC].Id,
            SenderName = _newDialogueSender,
            MessageText = _newDialogueText,
            Role = _newDialogueRole,
            Timestamp = Now()
        };
        _dbConnection.Insert(newEntry);
        _newDialogueText = "";
        RefreshSessionData();
    }
    private void RefreshSessionData()
    {
        _currentEventLog.Clear();
        _currentDialogueLog.Clear();
        _currentEditedState = null;

        if (_selectedSessionIndex < 0 || _selectedSessionIndex >= _sessionsList.Count) return;
        if (_selectedIndexNPC < 0 || _selectedIndexNPC >= _npcList.Count) return;

        int sessionId = _sessionsList[_selectedSessionIndex].SessionId;
        int npcId = _npcList[_selectedIndexNPC].Id;

        _currentEditedState = _dbConnection.Table<Session_NPC_State>()
            .Where(s => s.SessionId == sessionId && s.NPCId == npcId)
            .FirstOrDefault();

        _currentEventLog = _dbConnection.Table<GameEventLog>()
            .Where(e => e.SessionId == sessionId && e.TargetNpcId == npcId)
            .ToList();

        _currentDialogueLog = _dbConnection.Table<DialogueLog>()
            .Where(d => d.SessionId == sessionId && d.NpcId == npcId)
            .ToList();
    }

    private void CreateTestSession()
    {
        var session = new GameSession { PlayerName = "DEBUG_TESTER", StartTime = Now() };
        _dbConnection.Insert(session);
        LoadData();
        _selectedSessionIndex = _sessionsList.Count - 1;
        RefreshSessionData();
        Debug.Log("<color=green>Тестовая сессия создана!</color>");
    }

    private void DeleteSession()
    {
        if (_selectedSessionIndex < 0) return;
        var session = _sessionsList[_selectedSessionIndex];

        foreach (var s in _dbConnection.Table<Session_NPC_State>().Where(x => x.SessionId == session.SessionId).ToList())
            _dbConnection.Delete<Session_NPC_State>(s.Id);

        foreach (var e in _dbConnection.Table<GameEventLog>().Where(x => x.SessionId == session.SessionId).ToList())
            _dbConnection.Delete<GameEventLog>(e.EventId);

        foreach (var d in _dbConnection.Table<DialogueLog>().Where(x => x.SessionId == session.SessionId).ToList())
            _dbConnection.Delete<DialogueLog>(d.LogId);

        _dbConnection.Execute("DELETE FROM SessionEvidence WHERE SessionId = ?", session.SessionId);

        _dbConnection.Delete<GameSession>(session.SessionId);

        _selectedSessionIndex = -1;
        LoadData();
        Debug.Log("<color=red>Сессия и все связанные данные удалены!</color>");
    }

    private void EnsureStateExists()
    {
        if (_currentEditedState != null) return;
        if (_selectedSessionIndex < 0 || _selectedIndexNPC < 0) return;

        int sessionId = _sessionsList[_selectedSessionIndex].SessionId;
        int npcId = _npcList[_selectedIndexNPC].Id;

        var newState = new Session_NPC_State
        {
            SessionId = sessionId,
            NPCId = npcId,
            CurrentMood = "Нейтральный",
            SuspicionLevel = 0,
            LearnedFactsJson = "[]"
        };
        _dbConnection.Insert(newState);
        RefreshSessionData();
    }

    private void SaveCurrentState()
    {
        if (_currentEditedState == null) return;
        _dbConnection.Update(_currentEditedState);
        Debug.Log("<color=green>Состояние NPC сохранено!</color>");
    }

    private void DeleteCurrentState()
    {
        if (_currentEditedState == null) return;
        _dbConnection.Delete<Session_NPC_State>(_currentEditedState.Id);
        RefreshSessionData();
        Debug.Log("<color=yellow>Состояние сброшено (запись удалена).</color>");
    }

    private void AddEventLogEntry()
    {
        if (_selectedSessionIndex < 0 || _selectedIndexNPC < 0) return;
        if (string.IsNullOrWhiteSpace(_newEventDescription)) return;

        var newEvent = new GameEventLog
        {
            SessionId = _sessionsList[_selectedSessionIndex].SessionId,
            TargetNpcId = _npcList[_selectedIndexNPC].Id,
            EventType = _newEventType,
            Description = _newEventDescription,
            Timestamp = Now()
        };
        _dbConnection.Insert(newEvent);
        _newEventDescription = "";
        RefreshSessionData();
    }

    private void DeleteEventLogEntry(GameEventLog ev)
    {
        _dbConnection.Delete<GameEventLog>(ev.EventId);
        RefreshSessionData();
    }

    private void ClearDialogueHistory()
    {
        foreach (var entry in _currentDialogueLog)
            _dbConnection.Delete<DialogueLog>(entry.LogId);
        RefreshSessionData();
        Debug.Log("<color=yellow>История диалога очищена.</color>");
    }

    private void DeleteDialogueEntry(DialogueLog entry)
    {
        _dbConnection.Delete<DialogueLog>(entry.LogId);
        RefreshSessionData();
    }

    // ===================================
    // ОТРИСОВКА ИНТЕРФЕЙСА ОТРЕДАКТОРА
    // ===================================

    private void OnGUI()
    {
        if (_npcList == null)
        {
            _npcList = new List<NPC_Profile>();
            LoadData();
        }
        GUILayout.Label("База Данных: Управление контентом", EditorStyles.boldLabel);

        // --- МАГИЯ ВКЛАДОК ---
        _currentTab = GUILayout.Toolbar(_currentTab, _tabNames, GUILayout.Height(30));
        EditorGUILayout.Space();

        switch (_currentTab)
        {
            case 0:
                DrawNpcTab(); // Твой старый код для NPC
                break;
            case 1:
                DrawFactsTab(); // Твоя будущая менюшка для Фактов
                break;
            case 2:
                DrawTestBenchTab();
                break;
        }
        DrawResetButton();
    }

    private void DrawNpcTab()
    {
        GUILayout.Label("База Данных: Таблица NPC_Profile", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox($"Путь БД: {_dbPath}\nВсе изменения применяются в реальном времени.", MessageType.Info);

        // Верхний Тулбар
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("ОБНОВИТЬ", EditorStyles.toolbarButton, GUILayout.Width(100))) LoadData();
        if (GUILayout.Button("+ ДОБАВИТЬ NPC", EditorStyles.toolbarButton)) AddNewNpc();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        // Сетка окна
        EditorGUILayout.BeginHorizontal();

        // --- ЛЕВАЯ КОЛОНКА (СПИСОК ИМЕН) ---
        EditorGUILayout.BeginVertical("box", GUILayout.Width(250));
        _scrollPositionList = EditorGUILayout.BeginScrollView(_scrollPositionList);

        for (int i = 0; i < _npcList.Count; i++)
        {
            GUI.backgroundColor = (_selectedIndexNPC == i) ? Color.cyan : Color.white;
            if (GUILayout.Button($"[{_npcList[i].Id}] {_npcList[i].Name}", EditorStyles.miniButtonLeft, GUILayout.Height(25)))
            {
                _selectedIndexNPC = i;
                RefreshNpcKnowledgeList();
                GUI.FocusControl(null);
            }
            GUI.backgroundColor = Color.white;
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        // --- ПРАВАЯ КОЛОНКА (ДАННЫЕ ВЫБРАННОГО NPC) ---
        EditorGUILayout.BeginVertical("box");
        if (_selectedIndexNPC >= 0 && _selectedIndexNPC < _npcList.Count)
        {
            NPC_Profile selectedNpc = _npcList[_selectedIndexNPC];

            EditorGUILayout.LabelField("ID: " + selectedNpc.Id, EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // Поле имени
            selectedNpc.Name = EditorGUILayout.TextField("Имя (Name):", selectedNpc.Name);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Системный Промпт (SystemPrompt):");

            // Большое поле для промпта (с прокруткой)
            _scrollPositionPrompt = EditorGUILayout.BeginScrollView(_scrollPositionPrompt, GUILayout.Height(150));

            GUIStyle textAreaStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            selectedNpc.SystemPrompt = EditorGUILayout.TextArea(selectedNpc.SystemPrompt, textAreaStyle, GUILayout.ExpandHeight(true));

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(15);

            // ===============================================
            // НОВЫЙ БЛОК: НАСТРОЙКИ ВЕРДИКТА (ФИНАЛ ИГРЫ)
            // ===============================================
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("⚖️ Настройки Вердикта (Окно финала)", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);
            EditorGUILayout.Space(10);

            // Текст ПОБЕДЫ
            EditorGUILayout.LabelField("Текст при УСПЕШНОМ обвинении (Дело закрыто):");
            // Опять же, используем ?? "" для защиты от Null-ошибок Unity
            selectedNpc.SuccessVerdictText = EditorGUILayout.TextArea(selectedNpc.SuccessVerdictText ?? "", textAreaStyle, GUILayout.Height(60));

            EditorGUILayout.Space(5);

            // Текст ПОРАЖЕНИЯ
            EditorGUILayout.LabelField("Текст при ОШИБОЧНОМ обвинении (Ложный след):");
            selectedNpc.FailVerdictText = EditorGUILayout.TextArea(selectedNpc.FailVerdictText ?? "", textAreaStyle, GUILayout.Height(60));

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(20);
            EditorGUILayout.Space(15);

            // === МАТРИЦА ЗНАНИЙ (NPC_Fact_Knowledge) ===
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("🧠 Матрица знаний (Стартовые установки)", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            if (_factsList.Count == 0)
            {
                EditorGUILayout.HelpBox("Словарь фактов пуст. Сначала добавьте факты во второй вкладке.", MessageType.Warning);
            }
            else
            {
                foreach (var fact in _factsList)
                {
                    // Ищем, есть ли запись в связующей таблице для этого NPC и этого Факта
                    var knowledgeRecord = _currentNpcKnowledge.Find(k => k.FactId == fact.Id);
                    bool knowsFact = knowledgeRecord != null;
                    bool willLie = knowsFact && knowledgeRecord.WillLieAboutIt;

                    EditorGUILayout.BeginHorizontal();

                    // Название факта
                    EditorGUILayout.LabelField($"[{fact.Id}] {fact.FactKey}", GUILayout.Width(150));

                    // Галочка 1: "Знает ли об этом?"
                    EditorGUI.BeginChangeCheck();
                    bool newKnowsFact = EditorGUILayout.ToggleLeft("Известно NPC", knowsFact, GUILayout.Width(100));
                    if (EditorGUI.EndChangeCheck())
                    {
                        if (newKnowsFact)
                        {
                            // Включили галочку -> Создаем связь (INSERT)
                            _dbConnection.Insert(new NPC_Fact_Knowledge { NPCId = selectedNpc.Id, FactId = fact.Id, WillLieAboutIt = false });
                        }
                        else
                        {
                            // Выключили галочку -> Удаляем связь (DELETE)
                            _dbConnection.Delete<NPC_Fact_Knowledge>(knowledgeRecord.Id);
                        }
                        RefreshNpcKnowledgeList(); // Мгновенно обновляем UI
                    }

                    // Галочка 2: "Будет ли врать?" (показываем только если знает)
                    if (knowsFact)
                    {
                        GUI.color = willLie ? new Color(1f, 0.4f, 0.4f) :
                        Color.white; // Подкрашиваем ложь красным
                        EditorGUI.BeginChangeCheck();
                        bool newWillLie = EditorGUILayout.ToggleLeft("Будет врать?", willLie, GUILayout.Width(100));
                        if (EditorGUI.EndChangeCheck())
                        {
                            // Поменяли настройку лжи -> Обновляем запись (UPDATE)
                            knowledgeRecord.WillLieAboutIt = newWillLie;
                            _dbConnection.Update(knowledgeRecord);
                            RefreshNpcKnowledgeList();
                        }
                        GUI.color = Color.white;
                    }

                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.EndVertical();






            // Кнопки управления записью
            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("СОХРАНИТЬ ИЗМЕНЕНИЯ", GUILayout.Height(40))) SaveCurrentNpc();

            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("УДАЛИТЬ", GUILayout.Height(40), GUILayout.Width(100)))
            {
                if (EditorUtility.DisplayDialog("Удаление", $"Точно удалить {selectedNpc.Name}?", "Да", "Отмена"))
                {
                    DeleteCurrentNpc();
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("Выберите персонажа слева для редактирования...", EditorStyles.centeredGreyMiniLabel);
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    private void DrawFactsTab()
    {
        GUILayout.Label("База Данных: Таблица Fact_Dictionary", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox($"Путь БД: {_dbPath}\nВсе изменения применяются в реальном времени.", MessageType.Info);

        // Верхний Тулбар
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("ОБНОВИТЬ", EditorStyles.toolbarButton, GUILayout.Width(100))) LoadData();
        if (GUILayout.Button("+ ДОБАВИТЬ ФАКТ", EditorStyles.toolbarButton)) AddNewFact();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical("box", GUILayout.Width(250));
        _scrollPositionList = EditorGUILayout.BeginScrollView(_scrollPositionList);

        for (int i = 0; i < _factsList.Count; i++)
        {
            GUI.backgroundColor = (_selectedIndexFact == i) ? Color.cyan : Color.white;
            if (GUILayout.Button($"[{_factsList[i].Id}] {_factsList[i].FactKey}", EditorStyles.miniButtonLeft, GUILayout.Height(25)))
            {
                _selectedIndexFact = i;
                GUI.FocusControl(null);
            }
            GUI.backgroundColor = Color.white;
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        // --- ПРАВАЯ КОЛОНКА (ДАННЫЕ ВЫБРАННОГО NPC) ---
        EditorGUILayout.BeginVertical("box");
        if (_selectedIndexFact >= 0 && _selectedIndexFact < _factsList.Count)
        {
            Fact_Dictionary selectedFact = _factsList[_selectedIndexFact];

            EditorGUILayout.LabelField("ID: " + selectedFact.Id, EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // Поле имени
            selectedFact.FactKey = EditorGUILayout.TextField("Название (FactKey):", selectedFact.FactKey);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Скрытое описание (Hidden Description):");

            // Большое поле для промпта (с прокруткой)
            _scrollPositionPrompt = EditorGUILayout.BeginScrollView(_scrollPositionPrompt, GUILayout.Height(150));

            GUIStyle textAreaStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            selectedFact.HiddenDescription = EditorGUILayout.TextArea(selectedFact.HiddenDescription, textAreaStyle, GUILayout.ExpandHeight(true));

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(20);

            // Кнопки управления записью
            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("СОХРАНИТЬ ИЗМЕНЕНИЯ", GUILayout.Height(40))) SaveCurrentFact();

            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("УДАЛИТЬ", GUILayout.Height(40), GUILayout.Width(100)))
            {
                if (EditorUtility.DisplayDialog("Удаление", $"Точно удалить {selectedFact.FactKey}?", "Да", "Отмена"))
                {
                    DeleteCurrentFact();
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("Выберите персонажа слева для редактирования...", EditorStyles.centeredGreyMiniLabel);
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    private void DrawTestBenchTab()
    {
        GUILayout.Label("Тест-стенд: ручное управление динамикой сессии", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Выставляй Suspicion/Mood, добавляй World Events (предъявленные улики) и правь историю диалога без прохождения игры заново.", MessageType.Info);

        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("ОБНОВИТЬ", EditorStyles.toolbarButton, GUILayout.Width(100))) LoadData();
        if (GUILayout.Button("+ НОВАЯ ТЕСТ-СЕССИЯ", EditorStyles.toolbarButton)) CreateTestSession();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Сессия:", GUILayout.Width(60));

        string[] sessionLabels = _sessionsList.Count > 0
            ? _sessionsList.Select(s => $"[{s.SessionId}] {s.PlayerName} ({s.StartTime:HH:mm:ss})").ToArray()
            : new[] { "Нет сессий" };

        int newSessionIndex = EditorGUILayout.Popup(Mathf.Max(_selectedSessionIndex, 0), sessionLabels);
        if (_sessionsList.Count > 0 && newSessionIndex != _selectedSessionIndex)
        {
            _selectedSessionIndex = newSessionIndex;
            RefreshSessionData();
        }

        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (_sessionsList.Count > 0 && GUILayout.Button("Удалить сессию", GUILayout.Width(120)))
        {
            if (EditorUtility.DisplayDialog("Удаление сессии", "Удалить сессию и ВСЕ связанные данные?", "Да", "Отмена"))
                DeleteSession();
        }
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();

        if (_selectedSessionIndex < 0 || _selectedSessionIndex >= _sessionsList.Count)
        {
            EditorGUILayout.HelpBox("Создайте или выберите тестовую сессию.", MessageType.Warning);
            return;
        }

        EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.BeginVertical("box", GUILayout.Width(250));
        GUILayout.Label("NPC:", EditorStyles.boldLabel);
        _scrollPositionList = EditorGUILayout.BeginScrollView(_scrollPositionList);
        for (int i = 0; i < _npcList.Count; i++)
        {
            GUI.backgroundColor = (_selectedIndexNPC == i) ? Color.cyan : Color.white;
            if (GUILayout.Button($"[{_npcList[i].Id}] {_npcList[i].Name}", EditorStyles.miniButtonLeft, GUILayout.Height(25)))
            {
                _selectedIndexNPC = i;
                RefreshSessionData();
                GUI.FocusControl(null);
            }
            GUI.backgroundColor = Color.white;
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        EditorGUILayout.BeginVertical("box");
        if (_selectedIndexNPC < 0 || _selectedIndexNPC >= _npcList.Count)
        {
            GUILayout.Label("Выберите NPC слева...", EditorStyles.centeredGreyMiniLabel);
        }
        else
        {
            DrawStateBlock();
            EditorGUILayout.Space(15);
            DrawEventLogBlock();
            EditorGUILayout.Space(15);
            DrawDialogueHistoryBlock();
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    private void DrawStateBlock()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("📊 Session_NPC_State", EditorStyles.boldLabel);

        if (_currentEditedState == null)
        {
            EditorGUILayout.HelpBox("Записи состояния для этого NPC в этой сессии ещё нет.", MessageType.Info);
            if (GUILayout.Button("Создать запись вручную", GUILayout.Height(25))) EnsureStateExists();
        }
        else
        {
            _currentEditedState.CurrentMood = EditorGUILayout.TextField("Mood:", _currentEditedState.CurrentMood);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Suspicion:", GUILayout.Width(180));
            _currentEditedState.SuspicionLevel = EditorGUILayout.IntSlider(_currentEditedState.SuspicionLevel, 0, 100);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("LearnedFactsJson:");
            GUIStyle ta = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            _currentEditedState.LearnedFactsJson = EditorGUILayout.TextArea(_currentEditedState.LearnedFactsJson ?? "", ta, GUILayout.Height(50));

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("Сохранить", GUILayout.Height(30))) SaveCurrentState();
            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("Удалить (сброс)", GUILayout.Height(30), GUILayout.Width(150))) DeleteCurrentState();
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();
    }

    private void DrawEventLogBlock()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("🌍 GameEventLog (World Events)", EditorStyles.boldLabel);

        _scrollEvents = EditorGUILayout.BeginScrollView(_scrollEvents, GUILayout.Height(100));
        foreach (var ev in _currentEventLog)
        {
            EditorGUILayout.BeginHorizontal("helpbox");
            EditorGUILayout.LabelField($"[{ev.EventType}] {ev.Description}", EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("X", GUILayout.Width(22))) { DeleteEventLogEntry(ev); GUIUtility.ExitGUI(); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        _newEventType = EditorGUILayout.TextField(_newEventType, GUILayout.Width(100));
        _newEventDescription = EditorGUILayout.TextField(_newEventDescription);
        if (GUILayout.Button("+ Добавить", GUILayout.Width(90))) AddEventLogEntry();
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Шаблон: предъявлена пуговица"))
        {
            _newEventType = "Улика";
            _newEventDescription = "Игрок официально показал синюю пуговицу, оторванную от халата, найденную у сейфа";
            AddEventLogEntry();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawDialogueHistoryBlock()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("💬 DialogueLog (история)", EditorStyles.boldLabel);

        _scrollDialogue = EditorGUILayout.BeginScrollView(_scrollDialogue, GUILayout.Height(120));
        foreach (var entry in _currentDialogueLog)
        {
            EditorGUILayout.BeginHorizontal("helpbox");
            EditorGUILayout.LabelField($"[{entry.Role}] {entry.SenderName}: {entry.MessageText}", EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("X", GUILayout.Width(22))) { DeleteDialogueEntry(entry); GUIUtility.ExitGUI(); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Добавить реплику вручную:");

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Роль:", GUILayout.Width(40));
        int roleIndex = _newDialogueRole == "assistant" ? 1 : 0;
        int newRoleIndex = GUILayout.Toolbar(roleIndex, new[] { "user (Игрок)", "assistant (NPC)" });
        _newDialogueRole = newRoleIndex == 1 ? "assistant" : "user";
        _newDialogueSender = newRoleIndex == 1 ? _npcList[_selectedIndexNPC].Name : "Игрок";
        EditorGUILayout.EndHorizontal();

        _newDialogueText = EditorGUILayout.TextField("Текст:", _newDialogueText);

        if (GUILayout.Button("+ Добавить реплику", GUILayout.Height(25))) AddDialogueLogEntry();

        EditorGUILayout.Space(5);
        if (GUILayout.Button("Шаблон: 3 отрицания подряд (тест anchoring Tier 80+)"))
        {
            int sid = _sessionsList[_selectedSessionIndex].SessionId;
            int nid = _npcList[_selectedIndexNPC].Id;
            string npcName = _npcList[_selectedIndexNPC].Name;

            void Add(string sender, string text, string role) =>
                _dbConnection.Insert(new DialogueLog
                {
                    SessionId = sid,
                    NpcId = nid,
                    SenderName = sender,
                    MessageText = text,
                    Role = role,
                    Timestamp = Now()
                });

            Add("Игрок", "Вы причастны к пропаже?", "user");
            Add(npcName, "Это абсурд! Я не имею к этому отношения!", "assistant");
            Add("Игрок", "У нас есть улики против вас.", "user");
            Add(npcName, "Это просто совпадение! Я ничего не делал!", "assistant");
            RefreshSessionData();
        }

        GUI.backgroundColor = new Color(1f, 0.6f, 0.2f);
        if (GUILayout.Button("Очистить всю историю", GUILayout.Height(25))) ClearDialogueHistory();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();
    }

    private static void DrawResetButton()
    {
        EditorGUILayout.Space(20);
        GUI.backgroundColor = new Color(1f, 0.8f, 0.2f); // Желтая кнопка
        if (GUILayout.Button("ОЧИСТИТЬ СТАРУЮ БД (СБРОС СЕЙВОВ ИГРОКА)", GUILayout.Height(30)))
        {
            string playerDbPath = Path.Combine(Application.persistentDataPath, "DetectiveGame.db");
            if (File.Exists(playerDbPath))
            {
                File.Delete(playerDbPath);
                Debug.Log("<color=yellow>Локальная копия игрока удалена! При следующем запуске игры скопируется свежая версия из Редактора.</color>");
            }
            else
            {
                Debug.Log("Локальной копии пока нет, всё чисто.");
            }
        }
        GUI.backgroundColor = Color.white;
    }
}