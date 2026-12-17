using System;
using UnityEngine;

namespace DialogueModule.Core
{
    [Serializable]
    public class ParameterTier
    {
        [Tooltip("Минимальное значение параметра, начиная с которого действует этот блок инструкции")]
        public int MinThreshold;

        [Tooltip("Текст инструкции поведения для этого диапазона значений")]
        [TextArea(3, 10)] public string InstructionText;
    }
}