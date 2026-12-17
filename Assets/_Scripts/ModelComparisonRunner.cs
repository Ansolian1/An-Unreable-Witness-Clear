using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ModelComparisonRunner : MonoBehaviour
{
    [Serializable]
    public class ModelEntry
    {
        public string model;
        public double rubPer1MInput;    // из прайса ProxyAPI; 0 = стоимость не считать
        public double rubPer1MOutput;
    }

    [Serializable] class UsageDto { public int prompt_tokens; public int completion_tokens; }
    [Serializable] class UsageEnvelope { public UsageDto usage; }

    class Row
    {
        public string Model, Content, Error;
        public int Index, In, Out;
        public double Seconds, Cost;
    }

    [SerializeField] List<ModelEntry> models = new();
    [SerializeField, TextArea(2, 4)] string playerMessage = "";
    [SerializeField, Min(1)] int repeats = 1;

    MainUIPresenter _presenter;
    string _apiKey;
    bool _running;

    public void Init(MainUIPresenter presenter, string apiKey)
    {
        _presenter = presenter;
        _apiKey = apiKey;
    }

    public async void Run()
    {
        if (_running) return;
        if (_presenter == null) { Debug.LogWarning("Только в Play Mode."); return; }

        string prompt = _presenter.BuildDebugSystemPrompt(out string npcName, out int suspicion);
        if (prompt == null || string.IsNullOrWhiteSpace(playerMessage))
        {
            Debug.LogWarning("Откройте диалог с NPC и заполните тестовую реплику.");
            return;
        }

        _running = true;
        try
        {
            var all = await Task.WhenAll(models.Select(m => RunModel(m, prompt)));
            string report = BuildReport(npcName, suspicion, prompt, all.SelectMany(x => x).ToList());
            Debug.Log(report);
            Save(report);
        }
        catch (Exception e) { Debug.LogException(e); }
        finally { _running = false; }
    }

    async Task<List<Row>> RunModel(ModelEntry m, string prompt)
    {
        var client = new LLMClient(_apiKey, m.model);
        var rows = new List<Row>();
        for (int i = 1; i <= repeats; i++)
        {
            var row = new Row { Model = m.model, Index = i };
            var sw = Stopwatch.StartNew();
            string raw = await client.SendRequestAsync(prompt, playerMessage);
            row.Seconds = sw.Elapsed.TotalSeconds;

            if (raw == null) row.Error = "нет ответа (причина в Console)";
            else
            {
                row.Content = LLMParser.ExtractContent(raw);
                var u = JsonUtility.FromJson<UsageEnvelope>(raw)?.usage;
                if (u != null) { row.In = u.prompt_tokens; row.Out = u.completion_tokens; }
                row.Cost = row.In / 1e6 * m.rubPer1MInput + row.Out / 1e6 * m.rubPer1MOutput;
            }
            rows.Add(row);
        }
        return rows;
    }

    string BuildReport(string npc, int suspicion, string prompt, List<Row> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Сравнение моделей {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"NPC: {npc}, Suspicion: {suspicion}, повторов: {repeats}");
        sb.AppendLine($"Реплика игрока: {playerMessage}\n");

        foreach (var g in rows.GroupBy(r => r.Model))
        {
            sb.AppendLine($"## {g.Key}");
            foreach (var r in g)
            {
                sb.AppendLine($"### Прогон {r.Index}");
                if (r.Error != null) { sb.AppendLine($"ОШИБКА: {r.Error}\n"); continue; }
                sb.AppendLine($"{r.Seconds:F1} с | вход {r.In} / выход {r.Out} | {r.Cost:F3} ₽");
                sb.AppendLine(r.Content + "\n");
            }
            var ok = g.Where(r => r.Error == null).ToList();
            if (ok.Count > 0)
                sb.AppendLine($"Среднее: {ok.Average(r => r.Cost):F3} ₽, {ok.Average(r => r.Seconds):F1} с\n");
        }
        sb.AppendLine("---\n## Системный промпт\n```\n" + prompt + "\n```");
        return sb.ToString();
    }

    void Save(string report)
    {
        string dir = Path.Combine(Application.dataPath, "..", "Docs", "ModelComparison");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss}.md");
        File.WriteAllText(path, report, new UTF8Encoding(false));
        Debug.Log($"Отчёт сохранён: {path}");
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(ModelComparisonRunner))]
public class ModelComparisonRunnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUI.enabled = Application.isPlaying;
        if (GUILayout.Button("Отправить на все модели"))
            ((ModelComparisonRunner)target).Run();
        GUI.enabled = true;
    }
}
#endif