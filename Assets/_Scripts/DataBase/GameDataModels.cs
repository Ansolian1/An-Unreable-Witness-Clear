using SQLite;

namespace DetectiveGame.Data
{
    [Table("Case_Info")]
    public class CaseInfo
    {
        [PrimaryKey] public int Id { get; set; }
        public string Title { get; set; }
        public string IntroDescription { get; set; }
        public string CrimeSceneDescription { get; set; }
        public int GuiltyNpcId { get; set; }
    }
    [Table("Evidence_Item")]
    public class EvidenceItem
    {
        [PrimaryKey] public int Id { get; set; }
        public string ItemKey { get; set; }
        public string Name { get; set; }
        public string PlayerDescription { get; set; }
        [Column("ImagePath")] public string SpriteKey { get; set; }
        public int? LinkedFactId { get; set; }
        public bool StartsInInventory { get; set; }
    }
    public class NPC_Profile
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public string Name { get; set; }
        public string SystemPrompt { get; set; }
        public string SuccessVerdictText { get; set; }
        public string FailVerdictText { get; set; }
        public string PortraitId { get; set; }
    }

    public class Fact_Dictionary
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public string FactKey { get; set; }
        public string HiddenDescription { get; set; }
    }

    public class NPC_Fact_Knowledge
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public int NPCId { get; set; }
        public int FactId { get; set; }
        public bool WillLieAboutIt { get; set; }

        // Задел на будущее: порог Suspicion для раскрытия ИМЕННО этого факта.
        // Сейчас не используется в PromptBuilder — эксперименты показали,
        // что глобального suspicion_instruction + упоминание улики достаточно.
        // Поле держим, чтобы не переделывать схему, если понадобится позже.
        public int RevealThreshold { get; set; } = 100;
    }

    public class GameSession
    {
        [PrimaryKey, AutoIncrement] public int SessionId { get; set; }
        public string PlayerName { get; set; }
        public string StartTime { get; set; }
        public int CaseId { get; set; }
        public string LastPlayed { get; set; }   // ISO "o"
        public bool IsFinished { get; set; }
        public int ArrestedNpcId { get; set; }
        public bool IsSolved { get; set; }
    }
    public class SessionEvidence
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public int SessionId { get; set; }
        public string ItemKey { get; set; }
        public string FoundAt { get; set; }   // ISO "o"
    }
    public class Session_NPC_State
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public int SessionId { get; set; }
        public int NPCId { get; set; }
        public string CurrentMood { get; set; }
        public int SuspicionLevel { get; set; }
        public string LearnedFactsJson { get; set; }

        // UNIQUE(SessionId, NPCId) создаётся отдельным CreateIndex
        // в DatabaseManager.Init() — SQLite-net не даёт composite UNIQUE
        // через атрибуты на уровне полей.
    }

    public class GameEventLog
    {
        [PrimaryKey, AutoIncrement] public int EventId { get; set; }
        public int SessionId { get; set; }
        public int TargetNpcId { get; set; }
        public string EventType { get; set; }
        public string Description { get; set; }
        public string Timestamp { get; set; }
        public int CoveredUpToLogId { get; set; }
    }

    public class DialogueLog
    {
        [PrimaryKey, AutoIncrement] public int LogId { get; set; }
        public int SessionId { get; set; }
        public int NpcId { get; set; }
        public string SenderName { get; set; }
        public string MessageText { get; set; }

        // "user" или "assistant" — нужно для сборки messages[] под LLM API
        // напрямую, без парсинга SenderName текстом.
        public string Role { get; set; }
        public string Timestamp { get; set; }
    }
}