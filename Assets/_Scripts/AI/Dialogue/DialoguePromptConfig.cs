using System.Collections.Generic;
using UnityEngine;

namespace DialogueModule.Core
{
    [CreateAssetMenu(menuName = "Dialogue Module/Prompt Config", fileName = "NewPromptConfig")]
    public class DialoguePromptConfig : ScriptableObject
    {
        [TextArea(2, 6)]
        public string RoleDescription =
            "Ты — бэкенд-система управления NPC. Проанализируй реплику пользователя на основе вводных данных и сгенерируй ответ.";

        [TextArea(2, 6)]
        public string JsonInstructionHeader =
            "Ответь СТРОГО в формате JSON. Запрещено использовать маркдаун-разметку, комментарии или любой текст вне JSON.";

        public List<PromptRule> GeneralRules = new List<PromptRule>();
        public List<ParameterDefinition> ParameterDefinitions = new List<ParameterDefinition>();
        public List<TextStateDefinition> TextStateDefinitions = new List<TextStateDefinition>();
    }
}