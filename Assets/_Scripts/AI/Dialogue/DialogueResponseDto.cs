using System.Collections.Generic;
using Newtonsoft.Json;

namespace DialogueModule.Core
{
    public class DialogueResponseDto
    {
        [JsonProperty("DialogueText")]
        public string DialogueText;

        [JsonProperty("TextStateUpdates")]
        public List<DialogueTextStateDelta> TextStateUpdates = new List<DialogueTextStateDelta>();

        [JsonProperty("ParameterDeltas")]
        public List<DialogueParameterDelta> ParameterDeltas = new List<DialogueParameterDelta>();
    }
}