using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class LLMClient
{
    private readonly string _apiKey;
    private readonly string _modelName;
    private const string API_URL = "https://api.proxyapi.ru/v1/chat/completions";
    private const int TIMEOUT_SECONDS = 40;

    public LLMClient(string apiKey, string modelName)
    {
        _apiKey = apiKey;
        _modelName = modelName;
    }

    public async Task<string> SendRequestAsync(string systemPrompt, string userMessage)
    {
        ORRequest requestData = new ORRequest
        {
            model = _modelName,
            messages = new ORMessage[]
            {
                new ORMessage { role = "system", content = systemPrompt },
                new ORMessage { role = "user", content = userMessage }
            },
            response_format = new ORResponseFormat { type = "json_object" }
        };

        string jsonData = JsonUtility.ToJson(requestData);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);

        try
        {
            using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                string key = string.IsNullOrWhiteSpace(ApiKeyProvider.Current) ? _apiKey : ApiKeyProvider.Current;
                request.SetRequestHeader("Authorization", "Bearer " + key);
                request.timeout = TIMEOUT_SECONDS;

                var asyncOperation = request.SendWebRequest();
                while (!asyncOperation.isDone) { await Task.Yield(); }

                if (request.result == UnityWebRequest.Result.ConnectionError ||
                    request.result == UnityWebRequest.Result.ProtocolError ||
                    request.result == UnityWebRequest.Result.DataProcessingError)
                {
                    Debug.LogError($"LLMClient: ошибка API ({request.result}): {request.error}. Подробности: {request.downloadHandler.text}");
                    return null;
                }
                return request.downloadHandler.text;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"LLMClient: исключение при запросе: {e.Message}");
            return null;
        }
    }
}