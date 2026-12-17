using System.Linq;
using System.Text;

namespace DialogueModule.Core
{
    public class PromptBuilder
    {
        private readonly DialoguePromptConfig _config;

        public PromptBuilder(DialoguePromptConfig config)
        {
            _config = config;
        }

        public string Build(DialogueContext context)
        {
            var sb = new StringBuilder();

            sb.AppendLine(_config.RoleDescription);
            sb.AppendLine(_config.JsonInstructionHeader);
            sb.AppendLine();

            sb.AppendLine("[ОБЩИЕ ПРАВИЛА]");
            int ruleIndex = 1;
            foreach (var rule in _config.GeneralRules.Where(r => r.Enabled))
            {
                sb.AppendLine($"{ruleIndex}. {rule.Text}");
                ruleIndex++;
            }
            sb.AppendLine();

            sb.AppendLine("[ВВОДНЫЕ ДАННЫЕ ПЕРСОНАЖА]");
            sb.AppendLine($"Имя: {context.CharacterName}. Базовая инструкция: {context.CharacterSystemPrompt}");

            if (context.TextStates.Count > 0)
            {
                string states = string.Join(", ", context.TextStates.Select(t => $"{t.Key}: \"{t.Value}\""));
                sb.AppendLine($"Текущее состояние: {states}");
            }

            if (context.Parameters.Count > 0)
            {
                sb.AppendLine("Параметры:");
                foreach (var param in context.Parameters)
                    sb.AppendLine($"- {param.DisplayName} ({param.Key}): {param.Value} из {param.MaxValue}");
            }
            sb.AppendLine();

            var rulesWithText = context.Parameters
                .Select(p => FindParameterDefinition(p.Key))
                .Where(d => d != null && !string.IsNullOrEmpty(d.ChangeRulesText))
                .ToList();

            if (rulesWithText.Count > 0)
            {
                sb.AppendLine("[ПРАВИЛА ИЗМЕНЕНИЯ ПАРАМЕТРОВ]");
                foreach (var def in rulesWithText)
                    sb.AppendLine($"- {def.Key}: {def.ChangeRulesText}");
                sb.AppendLine();
            }

            sb.AppendLine("Глобальные события:");
            sb.AppendLine(context.WorldEventsText);
            sb.AppendLine("Скрытые знания персонажа:");
            sb.AppendLine(context.KnownFactsText);
            sb.AppendLine();

            sb.AppendLine("[ИСТОРИЯ ДИАЛОГА]");
            sb.AppendLine(context.HistoryText);
            sb.AppendLine();

            foreach (var param in context.Parameters)
            {
                var definition = FindParameterDefinition(param.Key);
                string tierInstruction = definition?.ResolveTierInstruction(param.Value);
                if (!string.IsNullOrEmpty(tierInstruction))
                {
                    sb.AppendLine($"[Поведение в зависимости от \"{definition.DisplayName}\"]");
                    sb.AppendLine(tierInstruction);
                    sb.AppendLine();
                }
            }

            AppendJsonStructure(sb, context);

            return sb.ToString();
        }

        private ParameterDefinition FindParameterDefinition(string key)
        {
            return _config.ParameterDefinitions.FirstOrDefault(p => p.Key == key);
        }

        private void AppendJsonStructure(StringBuilder sb, DialogueContext context)
        {
            sb.AppendLine("Сгенерируй ответ строго по структуре:");
            sb.AppendLine("{");
            sb.AppendLine("  \"DialogueText\": \"реплика персонажа\",");

            sb.AppendLine("  \"TextStateUpdates\": [");
            for (int i = 0; i < context.TextStates.Count; i++)
            {
                string comma = i < context.TextStates.Count - 1 ? "," : "";
                sb.AppendLine($"    {{ \"Key\": \"{context.TextStates[i].Key}\", \"NewValue\": \"...\" }}{comma}");
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"ParameterDeltas\": [");
            for (int i = 0; i < context.Parameters.Count; i++)
            {
                string comma = i < context.Parameters.Count - 1 ? "," : "";
                sb.AppendLine($"    {{ \"Key\": \"{context.Parameters[i].Key}\", \"Delta\": 0 }}{comma}");
            }
            sb.AppendLine("  ]");

            sb.AppendLine("}");
        }
    }
}