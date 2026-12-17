using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class DialogueSummarizer
{
    // Всегда оставляем последние KeepRecent реплик "живыми".
    // Сжимаем, когда несжатых реплик накопилось KeepRecent + CompactBatch.
    private const int KeepRecent = 6;
    private const int CompactBatch = 6;

    private const string SystemPrompt =
        "Ты — модуль сжатия памяти для игры-детектива. Тебе дан фрагмент диалога игрока с персонажем. \n" +
        "Составь краткую запись именно об ЭТОМ фрагменте: 2–4 предложения, от третьего лица.\n" +
        "ПРАВИЛА:\n" +
        "- Если персонаж в чём-то признался, пиши «ПРИЗНАЛ:» и конкретно что именно, без смягчений и добавлений.\n" +
        "- Если игрок показал улику, пиши «Игрок показал улику:» и как персонаж отреагировал.\n" +
        "- Названные места, имена, время и суммы сохраняй дословно.\n" +
        "- Слово «отрицал» используй, только если персонаж прямо сказал «нет» или «не делал». Если он ушёл от ответа, переспросил или попросил уточнить, пиши «уклонился».\n" +
        "- Ничего не выдумывай и не делай выводов о виновности.\n" +
        "Верни ответ строго в формате JSON: {\"summary\": \"текст сводки\"}";

    [Serializable] private class SummaryDto { public string summary; }

    private readonly LLMClient _client;
    private readonly DatabaseManager _db;
    private readonly HashSet<int> _busyNpcs = new HashSet<int>();

    public DialogueSummarizer(LLMClient client, DatabaseManager db)
    {
        _client = client;
        _db = db;
    }

    public async Task TryCompactAsync(int sessionId, int npcId, string npcName)
    {
        if (!_busyNpcs.Add(npcId)) return; // сжатие для этого NPC уже идёт

        try
        {
            var prev = _db.GetLatestSummary(sessionId, npcId);
            int covered = prev != null ? prev.CoveredUpToLogId : 0;

            var pending = _db.GetLogsAfter(sessionId, npcId, covered);
            if (pending.Count < KeepRecent + CompactBatch) return;

            var toCompress = pending.Take(pending.Count - KeepRecent).ToList();
            int newCovered = toCompress[toCompress.Count - 1].LogId;

            string lines = string.Join("\n", toCompress
                .Where(l => !l.MessageText.StartsWith("[Связь с собеседником прервана"))
                .Select(l => $"{l.SenderName}: {l.MessageText}"));

            string userMessage =
                $"Персонаж: {npcName}\n\n" +
                $"Предыдущая сводка:\n{(prev != null ? prev.Description : "нет")}\n\n" +
                $"Новые реплики:\n{lines}";

            string raw = await _client.SendRequestAsync(SystemPrompt, userMessage);
            string content = raw != null ? LLMParser.ExtractContent(raw) : null;
            string summary = ParseSummary(content);

            if (string.IsNullOrWhiteSpace(summary))
            {
                Debug.LogWarning("[Summarizer] Не удалось получить сводку, диалог идёт без сжатия.");
                return;
            }
            Debug.Log($"[Summarizer] NPC {npcId}: сжато до LogId {newCovered}. {summary}");
            _db.AddGameEvent(sessionId, npcId, DatabaseManager.SummaryEventType, summary.Trim(), newCovered);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Summarizer] Исключение: {e.Message}");
        }
        finally
        {
            _busyNpcs.Remove(npcId);
        }
    }

    private static string ParseSummary(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        try { return JsonUtility.FromJson<SummaryDto>(content)?.summary; }
        catch { return null; }
    }
}