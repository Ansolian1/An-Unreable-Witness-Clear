using System.Collections.Generic;
namespace DialogueModule.Core
{
    public class DialogueResult
    {
        public string DialogueText;
        public List<DialogueTextStateDelta> TextStateUpdates = new List<DialogueTextStateDelta>();
        public List<DialogueParameterDelta> ParameterDeltas = new List<DialogueParameterDelta>();
        public bool IsError;
        public string ErrorMessage;
    }
}