using System;
using UnityEngine;

namespace DialogueModule.Core
{
    [Serializable]
    public class PromptRule
    {
        public string Title;
        [TextArea(3, 12)] public string Text;
        public bool Enabled = true;
    }
}