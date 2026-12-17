using DetectiveGame.Data;
using SQLite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq; // Обязательно для работы .FirstOrDefault() и LINQ-запросов
using UnityEngine;
using UnityEngine.Networking;

public class DatabaseManager : MonoBehaviour
{
    private SQLiteConnection _db;

    public const string SummaryEventType = "dialogue_summary";

    private const int MaxRawMessagesInPrompt = 20;
    public const string RoleUser = "user";
    public const string RoleAssistant = "assistant";
    public const string RoleSystem = "system";

    private static readonly (int version, Action<SQLiteConnection> apply)[] Migrations =
    {
        (1, db =>
        {
            db.Execute("CREATE UNIQUE INDEX IF NOT EXISTS UX_Evidence_ItemKey ON Evidence_Item(ItemKey)");
            db.Execute("CREATE UNIQUE INDEX IF NOT EXISTS UX_SessionNpcState ON Session_NPC_State(SessionId, NPCId)");
        }),
        (2, db =>
        {
            db.Execute("CREATE UNIQUE INDEX IF NOT EXISTS UX_SessionEvidence ON SessionEvidence(SessionId, ItemKey)");
        }),
        (3, db =>
        {
            db.Execute("UPDATE Evidence_Item SET StartsInInventory = 1 WHERE ItemKey IN ('my_doc','order_hospital');");
        }),
    };

    void Awake()
    {
    #if UNITY_EDITOR
        string openPath = Path.Combine(Application.streamingAssetsPath, "DetectiveGame.db");
    #else
        string openPath = Path.Combine(Application.persistentDataPath, "DetectiveGame.db");
    #endif

        if (!File.Exists(openPath))
        {
            Debug.Log("Первый запуск! Копирую предустановленную БД из билда...");
            string sourcePath = Path.Combine(Application.streamingAssetsPath, "DetectiveGame.db");

            if (Application.platform == RuntimePlatform.Android)
            {
                var loadingRequest = UnityWebRequest.Get(sourcePath);
                loadingRequest.SendWebRequest();
                while (!loadingRequest.isDone) { }

                if (loadingRequest.result == UnityWebRequest.Result.Success)
                {
                    File.WriteAllBytes(openPath, loadingRequest.downloadHandler.data);
                }
                else
                {
                    Debug.LogWarning("Предустановленная БД не найдена в StreamingAssets. Создаю новую пустую базу.");
                }
            }
            else
            {
                if (File.Exists(sourcePath))
                {
                    File.Copy(sourcePath, openPath);
                }
                else
                {
                    Debug.LogWarning("Предустановленная БД не найдена в StreamingAssets. Создаю новую пустую базу.");
                }
            }

            Debug.Log("База данных успешно инициализирована по рабочему пути!");
        }

        _db = new SQLiteConnection(openPath);
        _db.CreateTable<CaseInfo>();
        _db.CreateTable<NPC_Profile>();
        _db.CreateTable<Fact_Dictionary>();
        _db.CreateTable<NPC_Fact_Knowledge>();
        _db.CreateTable<GameSession>();
        _db.CreateTable<Session_NPC_State>();
        _db.CreateTable<GameEventLog>();
        _db.CreateTable<DialogueLog>();
        _db.CreateTable<EvidenceItem>();
        _db.CreateTable<SessionEvidence>();
        RunMigrations(openPath);
    }
    public SQLiteConnection GetDatabaseConnection()
    {
        return _db;
    }
    public CaseInfo GetCaseInfo(int caseId) => _db.Find<CaseInfo>(caseId);
    public NPC_Profile GetNpcProfile(int NPCId)
    {
        return _db.Table<NPC_Profile>().FirstOrDefault(p => p.Id == NPCId);
    }

    public List<NPC_Profile> GetAllNpcs() =>
        _db.Table<NPC_Profile>().OrderBy(e => e.Id).ToList();
    public List<EvidenceItem> GetAllEvidence() =>
        _db.Table<EvidenceItem>().OrderBy(e => e.Id).ToList();

    public EvidenceItem GetEvidenceByKey(string key) =>
        _db.Table<EvidenceItem>().Where(e => e.ItemKey == key).FirstOrDefault();
    public Session_NPC_State GetNpcState(int CurrentSessionId, int NPCId)
    {
        return _db.Table<Session_NPC_State>().FirstOrDefault(s => s.SessionId == CurrentSessionId && s.NPCId == NPCId);
    }
    public bool IsNpcGuilty(int caseId, int npcId)
    {
        var info = GetCaseInfo(caseId);
        return info != null && info.GuiltyNpcId == npcId;
    }
    public List<Session_NPC_State> GetNpcStatesInSession(int CurrentSessionId)
    {
        return _db.Table<Session_NPC_State>().Where(s => s.SessionId == CurrentSessionId).ToList();
    }
    public bool HasEventOccurred(int CurrentSessionId, int NPCId, string ItemType)
    {
        var alreadyPresented = _db.Table<GameEventLog>()
                                 .FirstOrDefault(e => e.SessionId == CurrentSessionId
                                                   && e.TargetNpcId == NPCId
                                                   && e.EventType == ItemType);
        if (alreadyPresented != null)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
    private void InsertDialogue(int sessionId, int npcId, string sender, string text, string role)
    {
        _db.Insert(new DialogueLog
        {
            SessionId = sessionId,
            NpcId = npcId,
            SenderName = sender,
            MessageText = text,
            Role = role,
            Timestamp = Now()
        });
    }
    public void AddPlayerMessageToChat(int CurrentSessionId, int SelectedNpcId, string Text) =>
        InsertDialogue(CurrentSessionId, SelectedNpcId, "Игрок", Text, RoleUser);

    public void AddMessageToChatLog(int sessionId, int npcId, string senderName, string messageText) =>
        InsertDialogue(sessionId, npcId, senderName, messageText,
                       senderName == "Игрок" ? RoleUser : RoleAssistant);

    public void AddSystemMessageToChat(int CurrentSessionId, int SelectedNpcId, string Text) =>
        InsertDialogue(CurrentSessionId, SelectedNpcId, "Система", Text, RoleSystem);

    public List<DialogueLog> GetChatLogs(int CurrentSessionId, int SelectedNpcId)
    {
        return _db.Table<DialogueLog>()
                         .Where(l => l.SessionId == CurrentSessionId && l.NpcId == SelectedNpcId)
                         .ToList();
    }

    public string GetFacts(int SelectedNpcId)
    {
        var knowledgeIds = _db.Table<NPC_Fact_Knowledge>().Where(k => k.NPCId == SelectedNpcId).Select(k => k.FactId).ToList();
        var facts = _db.Table<Fact_Dictionary>().Where(f => knowledgeIds.Contains(f.Id)).ToList();
        return string.Join("\n", facts.Select(f => $"- [{f.FactKey}] {f.HiddenDescription}"));
    }

    public string GetEvents(int CurrentSessionId, int SelectedNpcId, int maxEvents = 30)
    {
        var events = _db.Table<GameEventLog>()
               .Where(e => e.SessionId == CurrentSessionId
                        && (e.TargetNpcId == 0 || e.TargetNpcId == SelectedNpcId)
                        && e.EventType != SummaryEventType)
               .OrderByDescending(e => e.EventId)
               .Take(maxEvents)
               .ToList();
        events.Reverse();
        return string.Join("\n", events.Select(e => $"- {e.Description}"));
    }

    public List<GameEventLog> GetSummaries(int sessionId, int npcId)
    {
        return _db.Table<GameEventLog>()
            .Where(e => e.SessionId == sessionId && e.TargetNpcId == npcId
                        && e.EventType == SummaryEventType)
            .OrderBy(e => e.EventId).ToList();
    }

    public string GetHistory(int CurrentSessionId, int SelectedNpcId)
    {
        var summaries = GetSummaries(CurrentSessionId, SelectedNpcId);
        int covered = summaries.Count > 0 ? summaries.Max(s => s.CoveredUpToLogId) : 0;

        var raw = _db.Table<DialogueLog>()
            .Where(l => l.SessionId == CurrentSessionId && l.NpcId == SelectedNpcId && l.LogId > covered)
            .OrderByDescending(l => l.LogId).Take(MaxRawMessagesInPrompt).ToList();
        raw.Reverse();

        if (summaries.Count == 0 && raw.Count == 0) return "Диалог только начинается.";

        var parts = new List<string>();
        if (summaries.Count > 0)
            parts.Add("Краткая запись более раннего разговора (по порядку):\n"
                      + string.Join("\n", summaries.Select(s => "- " + s.Description)));
        if (raw.Count > 0)
            parts.Add((summaries.Count > 0 ? "Последние реплики:\n" : "")
                      + string.Join("\n", raw.Select(l => $"{l.SenderName}: {l.MessageText}")));
        return string.Join("\n\n", parts);
    }
    public void AddGameEvent(int sessionId, int targetNpcId, string eventType, string desc, int coveredUpToLogId = 0)
    {
        var gameEvent = new GameEventLog
        {
            SessionId = sessionId,
            TargetNpcId = targetNpcId,
            EventType = eventType,
            Description = desc,
            CoveredUpToLogId = coveredUpToLogId,
            Timestamp = Now()
        };
        _db.Insert(gameEvent);
    }

    public void UpdateNPCState(int sessionId, int npcId, string newMood, int suspicionDelta)
    {
        var state = _db.Table<Session_NPC_State>()
                       .FirstOrDefault(s => s.SessionId == sessionId && s.NPCId == npcId);

        if (state == null)
        {
            Debug.LogWarning($"UpdateNPCState: состояние для SessionId={sessionId}, NPCId={npcId} не найдено. Обновление пропущено.");
            return;
        }

        state.CurrentMood = newMood;
        state.SuspicionLevel = ClampSuspicion(state.SuspicionLevel + suspicionDelta);
        _db.Update(state);
    }

    private int ClampSuspicion(int value)
    {
        if (value < 0) return 0;
        if (value > 100) return 100;
        return value;
    }

    private static string Now() =>
    System.DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);

    public int CreateSession(int caseId, string playerName)
    {
        int sessionId = 0;
        _db.RunInTransaction(() =>
        {
            var session = new GameSession
            {
                PlayerName = playerName,
                CaseId = caseId,
                StartTime = Now(),
                LastPlayed = Now(),
                IsFinished = false
            };
            _db.Insert(session);
            sessionId = session.SessionId;

            // NPC_Profile пока без CaseId, берём всех. Когда добавим колонку, здесь будет фильтр.
            foreach (var npc in _db.Table<NPC_Profile>().ToList())
            {
                _db.Insert(new Session_NPC_State
                {
                    SessionId = sessionId,
                    NPCId = npc.Id,
                    CurrentMood = "Нейтральный",
                    SuspicionLevel = 0,
                    LearnedFactsJson = "{}"
                });
            }
        });
        return sessionId;
    }
    public GameSession GetSession(int id) => _db.Find<GameSession>(id);
    public GameSession GetLastActiveSession() =>
        _db.Table<GameSession>().Where(s => !s.IsFinished)
           .OrderByDescending(s => s.LastPlayed).ThenByDescending(s => s.SessionId)
           .FirstOrDefault();

    public List<GameSession> GetSessions() =>
        _db.Table<GameSession>().OrderByDescending(s => s.LastPlayed).ToList();

    public void TouchSession(int sessionId)
    {
        var s = _db.Find<GameSession>(sessionId);
        if (s == null) return;
        s.LastPlayed = Now();
        _db.Update(s);
    }

    public void FinishSession(int sessionId, int arrestedNpcId, bool isSolved)
    {
        var s = _db.Find<GameSession>(sessionId);
        if (s == null) return;
        s.IsFinished = true;
        s.ArrestedNpcId = arrestedNpcId;
        s.IsSolved = isSolved;
        s.LastPlayed = Now();
        _db.Update(s);
    }
    public void DeleteSession(int sessionId)
    {
        _db.RunInTransaction(() =>
        {
            _db.Execute("DELETE FROM DialogueLog WHERE SessionId = ?", sessionId);
            _db.Execute("DELETE FROM GameEventLog WHERE SessionId = ?", sessionId);
            _db.Execute("DELETE FROM Session_NPC_State WHERE SessionId = ?", sessionId);
            _db.Execute("DELETE FROM GameSession WHERE SessionId = ?", sessionId);
            _db.Execute("DELETE FROM SessionEvidence WHERE SessionId = ?", sessionId);
        });
    }
    public GameEventLog GetLatestSummary(int sessionId, int npcId)
    {
        return _db.Table<GameEventLog>()
            .Where(e => e.SessionId == sessionId && e.TargetNpcId == npcId && e.EventType == SummaryEventType)
            .OrderByDescending(e => e.EventId)
            .FirstOrDefault();
    }

    public List<DialogueLog> GetLogsAfter(int sessionId, int npcId, int afterLogId)
    {
        return _db.Table<DialogueLog>()
            .Where(l => l.SessionId == sessionId && l.NpcId == npcId && l.LogId > afterLogId)
            .OrderBy(l => l.LogId)
            .ToList();
    }
    private void RunMigrations(string dbPath)
    {
        int current = _db.ExecuteScalar<int>("PRAGMA user_version");
        int latest = Migrations.Max(m => m.version);

        if (current > latest)
        {
            Debug.LogWarning($"БД версии {current} новее кода ({latest}). Миграции пропущены.");
            return;
        }
        if (current == latest) return;

        // страховка: копия перед обновлением
        if (current > 0) File.Copy(dbPath, dbPath + ".bak", true);

        foreach (var m in Migrations.OrderBy(x => x.version))
        {
            if (m.version <= current) continue;
            try
            {
                _db.RunInTransaction(() =>
                {
                    m.apply(_db);
                    _db.Execute($"PRAGMA user_version = {m.version}");
                });
                Debug.Log($"Миграция БД {m.version} применена.");
            }
            catch (Exception e)
            {
                Debug.LogError($"Миграция {m.version} не удалась: {e.Message}");
                throw;
            }
        }
    }
    public bool AddFoundEvidence(int sessionId, string itemKey)
    {
        int rows = _db.Insert(new SessionEvidence
        {
            SessionId = sessionId,
            ItemKey = itemKey,
            FoundAt = Now()
        }, "OR IGNORE");
        return rows > 0;
    }

    public List<string> GetFoundKeys(int sessionId) =>
        _db.Query<SessionEvidence>(
            "SELECT * FROM SessionEvidence WHERE SessionId = ? ORDER BY Id", sessionId)
           .Select(e => e.ItemKey).ToList();

    public List<EvidenceItem> GetInventory(int sessionId) =>
        _db.Query<EvidenceItem>(
            "SELECT e.* FROM Evidence_Item e " +
            "JOIN SessionEvidence s ON s.ItemKey = e.ItemKey " +
            "WHERE s.SessionId = ? ORDER BY s.Id", sessionId);

    public void GrantStartingEvidence(int sessionId)
    {
        var items = _db.Query<EvidenceItem>(
            "SELECT * FROM Evidence_Item WHERE StartsInInventory = 1");
        foreach (var item in items)
            AddFoundEvidence(sessionId, item.ItemKey);
    }
    void OnDestroy()
    {
        _db?.Close();
    }

}