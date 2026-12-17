using System.Collections.Generic;
using Newtonsoft.Json;

namespace DialogueModule.Core
{
    public static class DialogueJsonParser
    {
        public static DialogueResult Parse(string contentJson)
        {
            if (string.IsNullOrEmpty(contentJson))
            {
                return new DialogueResult { IsError = true, ErrorMessage = "Пустое содержимое ответа." };
            }

            try
            {
                var dto = JsonConvert.DeserializeObject<DialogueResponseDto>(contentJson);
                if (dto == null)
                {
                    return new DialogueResult { IsError = true, ErrorMessage = "Не удалось распарсить DialogueResponseDto." };
                }

                return new DialogueResult
                {
                    DialogueText = dto.DialogueText,
                    TextStateUpdates = dto.TextStateUpdates ?? new List<DialogueTextStateDelta>(),
                    ParameterDeltas = dto.ParameterDeltas ?? new List<DialogueParameterDelta>(),
                    IsError = false
                };
            }
            catch (JsonException e)
            {
                return new DialogueResult { IsError = true, ErrorMessage = e.Message };
            }
        }
    }
}