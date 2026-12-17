using System.Collections.Generic;

namespace DialogueModule.Core
{
    public class DialogueContext
    {
        public string CharacterName;
        public string CharacterSystemPrompt;
        public List<DialogueTextState> TextStates = new List<DialogueTextState>();
        public List<DialogueParameter> Parameters = new List<DialogueParameter>();
        public string KnownFactsText;
        public string WorldEventsText;
        public string HistoryText;
    }    
}