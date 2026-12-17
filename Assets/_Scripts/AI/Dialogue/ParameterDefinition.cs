using System;
using System.Collections.Generic;
using UnityEngine;

namespace DialogueModule.Core
{
    [Serializable]
    public class ParameterDefinition
    {
        [Tooltip("Программный идентификатор, например Suspicion, Trust, Fear")]
        public string Key;

        [Tooltip("Отображаемое имя для UI/отладки")]
        public string DisplayName;

        public int DefaultValue = 0;
        public int MinValue = 0;
        public int MaxValue = 100;

        [Tooltip("Объясняет модели, за что отвечает этот параметр и как его менять")]
        [TextArea(3, 10)] public string ChangeRulesText;

        [Tooltip("Текстовые инструкции поведения в зависимости от текущего значения")]
        public List<ParameterTier> Tiers = new List<ParameterTier>();

        public int Clamp(int value)
        {
            if (value < MinValue) return MinValue;
            if (value > MaxValue) return MaxValue;
            return value;
        }

        public string ResolveTierInstruction(int currentValue)
        {
            ParameterTier best = null;
            foreach (var tier in Tiers)
            {
                if (currentValue >= tier.MinThreshold && (best == null || tier.MinThreshold > best.MinThreshold))
                    best = tier;
            }
            return best?.InstructionText;
        }
    }
}