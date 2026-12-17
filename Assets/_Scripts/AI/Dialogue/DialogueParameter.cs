using System;

namespace DialogueModule.Core
{
    [Serializable]
    public class DialogueParameter
    {
        public string Key;
        public string DisplayName;
        public int Value;
        public int MinValue = 0;
        public int MaxValue = 100;

        public int Clamp(int newValue)
        {
            if (newValue < MinValue) return MinValue;
            if (newValue > MaxValue) return MaxValue;
            return newValue;
        }
    }
}