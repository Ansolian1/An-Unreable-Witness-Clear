using System.Linq;

public class GameRulesController
{
    private readonly DatabaseManager _dbManager;

    private const int MIN_PLAYER_MESSAGES_FOR_ACCUSATION = 3;

    public GameRulesController(DatabaseManager dbManager)
    {
        _dbManager = dbManager;
    }

    // true, если с этим NPC в сессии поговорили достаточно, чтобы его можно было обвинить
    public bool HasGrounds(int npcId, int sessionId) =>
    _dbManager.GetChatLogs(sessionId, npcId)
              .Count(l => l.Role == DatabaseManager.RoleUser) >= MIN_PLAYER_MESSAGES_FOR_ACCUSATION;
}