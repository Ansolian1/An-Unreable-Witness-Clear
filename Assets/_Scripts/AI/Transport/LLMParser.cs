using UnityEngine;

public static class LLMParser
{
    public static string ExtractContent(string rawJsonText)
    {
        try
        {
            ORResponse responseObj = JsonUtility.FromJson<ORResponse>(rawJsonText);
            if (responseObj == null || responseObj.choices.Length == 0) return null;

            string content = responseObj.choices[0].message.content;
            int startIndex = content.IndexOf('{');
            int endIndex = content.LastIndexOf('}');

            if (startIndex != -1 && endIndex != -1 && endIndex > startIndex)
                content = content.Substring(startIndex, endIndex - startIndex + 1);

            return content;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"LLMParser: ошибка извлечения content: {e.Message}");
            return null;
        }
    }
}