using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using DialogueModule.Core;

public class DialoguePromptConfigWindow : EditorWindow
{
    private DialoguePromptConfig _config;
    private int _tab = 0;
    private readonly string[] _tabNames = { "Общее", "Правила", "Параметры", "Текст. состояния", "Предпросмотр" };

    private Vector2 _scrollMain;
    private Vector2 _scrollPreview;
    private string _previewText = "";

    private List<bool> _paramExpanded = new List<bool>();
    private Dictionary<string, int> _paramPreviewValues = new Dictionary<string, int>();

    private GUIStyle _taStyle;
    private GUIStyle TA => _taStyle ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };

    [MenuItem("Detective Tools/Редактор Промпт-конфига")]
    public static void ShowWindow()
    {
        GetWindow<DialoguePromptConfigWindow>("Prompt Config Editor");
    }

    private void OnGUI()
    {
        DrawHeader();

        if (_config == null)
        {
            EditorGUILayout.HelpBox("Выберите или создайте DialoguePromptConfig.", MessageType.Warning);
            return;
        }

        EditorGUILayout.Space(5);
        _tab = GUILayout.Toolbar(_tab, _tabNames, GUILayout.Height(28));
        EditorGUILayout.Space(5);

        Undo.RecordObject(_config, "Edit Prompt Config");

        switch (_tab)
        {
            case 0: DrawGeneralTab(); break;
            case 1: DrawRulesTab(); break;
            case 2: DrawParametersTab(); break;
            case 3: DrawTextStatesTab(); break;
            case 4: DrawPreviewTab(); break;
        }

        if (GUI.changed)
        {
            EditorUtility.SetDirty(_config);
        }
    }

    private void DrawHeader()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        var newConfig = (DialoguePromptConfig)EditorGUILayout.ObjectField(
            _config, typeof(DialoguePromptConfig), false, GUILayout.MinWidth(250));
        if (newConfig != _config)
        {
            _config = newConfig;
            _previewText = "";
        }

        if (GUILayout.Button("Создать новый", EditorStyles.toolbarButton, GUILayout.Width(110)))
        {
            CreateNewConfig();
        }

        GUI.backgroundColor = Color.green;
        if (GUILayout.Button("СОХРАНИТЬ", EditorStyles.toolbarButton, GUILayout.Width(100)))
        {
            if (_config != null)
            {
                EditorUtility.SetDirty(_config);
                AssetDatabase.SaveAssets();
                Debug.Log("<color=green>Prompt Config сохранён.</color>");
            }
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndHorizontal();
    }

    private void CreateNewConfig()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "Новый Prompt Config", "DialoguePromptConfig", "asset", "Выберите место сохранения");
        if (string.IsNullOrEmpty(path)) return;

        var asset = ScriptableObject.CreateInstance<DialoguePromptConfig>();
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        _config = asset;
    }

    // ===================== ОБЩЕЕ =====================

    private void DrawGeneralTab()
    {
        EditorGUILayout.LabelField("Role Description:", EditorStyles.boldLabel);
        _config.RoleDescription = EditorGUILayout.TextArea(_config.RoleDescription ?? "", TA, GUILayout.Height(60));

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField("JSON Instruction Header:", EditorStyles.boldLabel);
        _config.JsonInstructionHeader = EditorGUILayout.TextArea(_config.JsonInstructionHeader ?? "", TA, GUILayout.Height(60));
    }

    // ===================== ПРАВИЛА =====================

    private void DrawRulesTab()
    {
        _config.GeneralRules ??= new List<PromptRule>();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Всего правил: {_config.GeneralRules.Count}", EditorStyles.boldLabel);
        if (GUILayout.Button("+ Добавить правило", GUILayout.Width(160)))
        {
            _config.GeneralRules.Add(new PromptRule { Title = "Новое правило", Text = "", Enabled = true });
        }
        EditorGUILayout.EndHorizontal();

        _scrollMain = EditorGUILayout.BeginScrollView(_scrollMain);

        for (int i = 0; i < _config.GeneralRules.Count; i++)
        {
            var rule = _config.GeneralRules[i];
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = rule.Enabled ? Color.white : new Color(1f, 0.6f, 0.6f);
            rule.Enabled = EditorGUILayout.ToggleLeft($"#{i + 1}", rule.Enabled, EditorStyles.boldLabel, GUILayout.Width(50));
            GUI.backgroundColor = Color.white;

            rule.Title = EditorGUILayout.TextField(rule.Title);

            GUI.enabled = i > 0;
            if (GUILayout.Button("▲", GUILayout.Width(25))) SwapRules(i, i - 1);
            GUI.enabled = i < _config.GeneralRules.Count - 1;
            if (GUILayout.Button("▼", GUILayout.Width(25))) SwapRules(i, i + 1);
            GUI.enabled = true;

            GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("X", GUILayout.Width(25)))
            {
                _config.GeneralRules.RemoveAt(i);
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                GUIUtility.ExitGUI();
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            rule.Text = EditorGUILayout.TextArea(rule.Text ?? "", TA, GUILayout.Height(80));

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(3);
        }

        EditorGUILayout.EndScrollView();
    }

    private void SwapRules(int a, int b)
    {
        (_config.GeneralRules[a], _config.GeneralRules[b]) = (_config.GeneralRules[b], _config.GeneralRules[a]);
    }

    // ===================== ПАРАМЕТРЫ =====================

    private void DrawParametersTab()
    {
        _config.ParameterDefinitions ??= new List<ParameterDefinition>();

        while (_paramExpanded.Count < _config.ParameterDefinitions.Count) _paramExpanded.Add(true);
        while (_paramExpanded.Count > _config.ParameterDefinitions.Count) _paramExpanded.RemoveAt(_paramExpanded.Count - 1);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Параметров: {_config.ParameterDefinitions.Count}", EditorStyles.boldLabel);
        if (GUILayout.Button("+ Добавить параметр", GUILayout.Width(160)))
        {
            _config.ParameterDefinitions.Add(new ParameterDefinition
            {
                Key = "NewParam",
                DisplayName = "Новый параметр",
                DefaultValue = 0,
                MinValue = 0,
                MaxValue = 100,
                ChangeRulesText = "",
                Tiers = new List<ParameterTier>()
            });
            _paramExpanded.Add(true);
        }
        EditorGUILayout.EndHorizontal();

        _scrollMain = EditorGUILayout.BeginScrollView(_scrollMain);

        for (int i = 0; i < _config.ParameterDefinitions.Count; i++)
        {
            var p = _config.ParameterDefinitions[i];
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            _paramExpanded[i] = EditorGUILayout.Foldout(_paramExpanded[i], $"[{p.Key}] {p.DisplayName}", true);
            GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("Удалить параметр", GUILayout.Width(130)))
            {
                _config.ParameterDefinitions.RemoveAt(i);
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                GUIUtility.ExitGUI();
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            if (_paramExpanded[i])
            {
                EditorGUI.indentLevel++;

                p.Key = EditorGUILayout.TextField("Key:", p.Key);
                p.DisplayName = EditorGUILayout.TextField("DisplayName:", p.DisplayName);

                p.DefaultValue = EditorGUILayout.IntField("Default:", p.DefaultValue);
                p.MinValue = EditorGUILayout.IntField("Min:", p.MinValue);
                p.MaxValue = EditorGUILayout.IntField("Max:", p.MaxValue);

                EditorGUILayout.LabelField("Change Rules Text:");
                p.ChangeRulesText = EditorGUILayout.TextArea(p.ChangeRulesText ?? "", TA, GUILayout.Height(100));

                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Tiers (пороговые инструкции):", EditorStyles.boldLabel);

                p.Tiers ??= new List<ParameterTier>();
                p.Tiers = p.Tiers.OrderBy(t => t.MinThreshold).ToList();

                for (int t = 0; t < p.Tiers.Count; t++)
                {
                    var tier = p.Tiers[t];
                    EditorGUILayout.BeginVertical("helpbox");

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("MinThreshold:", GUILayout.Width(90));
                    tier.MinThreshold = EditorGUILayout.IntField(tier.MinThreshold, GUILayout.Width(60));
                    GUILayout.FlexibleSpace();
                    GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
                    if (GUILayout.Button("Удалить тир", GUILayout.Width(100)))
                    {
                        p.Tiers.RemoveAt(t);
                        GUI.backgroundColor = Color.white;
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        GUIUtility.ExitGUI();
                    }
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();

                    tier.InstructionText = EditorGUILayout.TextArea(tier.InstructionText ?? "", TA, GUILayout.Height(90));

                    EditorGUILayout.EndVertical();
                }

                if (GUILayout.Button("+ Добавить Tier"))
                {
                    p.Tiers.Add(new ParameterTier { MinThreshold = 0, InstructionText = "" });
                }

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(5);
        }

        EditorGUILayout.EndScrollView();
    }

    // ===================== ТЕКСТОВЫЕ СОСТОЯНИЯ =====================

    private void DrawTextStatesTab()
    {
        _config.TextStateDefinitions ??= new List<TextStateDefinition>();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Текстовых состояний: {_config.TextStateDefinitions.Count}", EditorStyles.boldLabel);
        if (GUILayout.Button("+ Добавить", GUILayout.Width(160)))
        {
            _config.TextStateDefinitions.Add(new TextStateDefinition { Key = "NewState", DisplayName = "Новое состояние", DefaultValue = "" });
        }
        EditorGUILayout.EndHorizontal();

        _scrollMain = EditorGUILayout.BeginScrollView(_scrollMain);

        for (int i = 0; i < _config.TextStateDefinitions.Count; i++)
        {
            var ts = _config.TextStateDefinitions[i];
            EditorGUILayout.BeginVertical("box");

            ts.Key = EditorGUILayout.TextField("Key:", ts.Key);
            ts.DisplayName = EditorGUILayout.TextField("DisplayName:", ts.DisplayName);
            ts.DefaultValue = EditorGUILayout.TextField("DefaultValue:", ts.DefaultValue);

            GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("Удалить", GUILayout.Width(100)))
            {
                _config.TextStateDefinitions.RemoveAt(i);
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndVertical();
                GUIUtility.ExitGUI();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(3);
        }

        EditorGUILayout.EndScrollView();
    }

    // ===================== ПРЕДПРОСМОТР =====================

    private void DrawPreviewTab()
    {
        EditorGUILayout.HelpBox("Сборка тестового промпта с демо-данными. Задай тестовые значения параметров ниже, чтобы проверить, какая инструкция Tier подтянется.", MessageType.Info);

        EditorGUILayout.LabelField("Тестовые значения параметров:", EditorStyles.boldLabel);
        foreach (var p in _config.ParameterDefinitions ?? new List<ParameterDefinition>())
        {
            if (!_paramPreviewValues.ContainsKey(p.Key))
                _paramPreviewValues[p.Key] = p.DefaultValue;

            _paramPreviewValues[p.Key] = EditorGUILayout.IntSlider(
                $"{p.DisplayName} ({p.Key}):", _paramPreviewValues[p.Key], p.MinValue, p.MaxValue);
        }

        EditorGUILayout.Space(5);
        if (GUILayout.Button("Собрать тестовый промпт", GUILayout.Height(30)))
        {
            _previewText = BuildDemoPrompt();
        }

        EditorGUILayout.Space(5);
        _scrollPreview = EditorGUILayout.BeginScrollView(_scrollPreview);
        EditorGUILayout.TextArea(_previewText, TA, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private string BuildDemoPrompt()
    {
        var context = new DialogueContext
        {
            CharacterName = "Демо-персонаж",
            CharacterSystemPrompt = "Ты — демо-персонаж для предпросмотра промпта. Характер: осторожный, немногословный.",
            KnownFactsText = "- demo_fact: Демонстрационный скрытый факт для предпросмотра.",
            WorldEventsText = "- Игрок официально показал демонстрационную улику.",
            HistoryText = "Игрок: Пример предыдущего вопроса.\nNPC: Пример предыдущего ответа."
        };

        foreach (var p in _config.ParameterDefinitions ?? new List<ParameterDefinition>())
        {
            int testValue = _paramPreviewValues.TryGetValue(p.Key, out var v) ? v : p.DefaultValue;

            context.Parameters.Add(new DialogueParameter
            {
                Key = p.Key,
                DisplayName = p.DisplayName,
                Value = testValue,
                MinValue = p.MinValue,
                MaxValue = p.MaxValue
            });
        }

        foreach (var ts in _config.TextStateDefinitions ?? new List<TextStateDefinition>())
        {
            context.TextStates.Add(new DialogueTextState { Key = ts.Key, Value = ts.DefaultValue });
        }

        var builder = new PromptBuilder(_config);
        return builder.Build(context);
    }
}