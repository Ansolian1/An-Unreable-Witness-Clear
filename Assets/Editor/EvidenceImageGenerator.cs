//using UnityEngine;
//using UnityEditor;
//using UnityEngine.Networking;
//using System.Text;
//using System.Threading.Tasks;
//using System.IO;

//[CustomEditor(typeof(EvidenceSO))]
//public class EvidenceImageGenerator : Editor
//{
//    private const string API_KEY = "YOUR_API_KEY";
//    private const string API_URL = "https://api.proxyapi.ru/openai/v1/images/generations";

//    private const string MODEL_NAME = "gpt-image-1-mini";

//    private string _customPrompt = "Пиксель-арт 64x64, предмет: ";
//    private bool _isGenerating = false;

//    public override void OnInspectorGUI()
//    {
//        base.OnInspectorGUI();
//        EvidenceSO targetSO = (EvidenceSO)target;

//        EditorGUILayout.Space(10);
//        EditorGUILayout.LabelField("ИИ Генерация Иконки", EditorStyles.boldLabel);
//        if (GUILayout.Button("Подставить имя предмета")) _customPrompt = "Стиль инвентаря, пиксель арт, черный фон. Предмет: " + targetSO.LocalizedName;

//        _customPrompt = EditorGUILayout.TextArea(_customPrompt, GUILayout.Height(40));

//        // 3. Кнопка генерации
//        GUI.enabled = !_isGenerating; // Блокируем кнопку, пока идет запрос
//        if (GUILayout.Button(_isGenerating ? "Генерация... Ждите..." : "Сгенерировать иконку!", GUILayout.Height(30)))
//        {
//            GenerateImage(targetSO);
//        }
//        GUI.enabled = true;
//    }

//    private async void GenerateImage(EvidenceSO evidence)
//    {
//        _isGenerating = true;

//        string fileName = string.IsNullOrEmpty(evidence.ItemID) ? "NewItem" : evidence.ItemID;
//        string prompt = _customPrompt;

//        // Собираем JSON по стандарту OpenAI (Base64)
//        //string jsonPayload = $@"{{
//        //    ""model"": ""{MODEL_NAME}"",
//        //    ""prompt"": ""{prompt}"",
//        //    ""response_format"": ""b64_json"",
//        //    ""size"": ""1024x1024"",
//        //    ""n"": 1
//        //}}";
//        string jsonPayload = $@"{{
//            ""model"": ""{MODEL_NAME}"",
//            ""prompt"": ""{prompt}""
//        }}";
//        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
//        {
//            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
//            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
//            request.downloadHandler = new DownloadHandlerBuffer();
//            request.SetRequestHeader("Content-Type", "application/json");
//            request.SetRequestHeader("Authorization", "Bearer " + API_KEY);

//            // Отправляем запрос и ждем
//            var operation = request.SendWebRequest();
//            while (!operation.isDone) await Task.Yield();

//            if (request.result != UnityWebRequest.Result.Success)
//            {
//                Debug.LogError("Ошибка ИИ: " + request.downloadHandler.text);
//            }
//            else
//            {
//                // Парсим ответ (вытаскиваем огромную строку Base64)
//                string responseText = request.downloadHandler.text;
//                string base64 = ExtractBase64FromJson(responseText);

//                if (!string.IsNullOrEmpty(base64))
//                {
//                    SaveAndApplyImage(base64, evidence, fileName);
//                }
//            }
//        }

//        _isGenerating = false;
//        Repaint(); // Обновляем инспектор
//    }

//    private void SaveAndApplyImage(string base64, EvidenceSO evidence, string fileName)
//    {
//        byte[] imageBytes = System.Convert.FromBase64String(base64);

//        string directory = "Assets/_Sprites";
//        if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);

//        string path = $"{directory}/{fileName}.png";
//        File.WriteAllBytes(path, imageBytes);

//        AssetDatabase.Refresh();

//        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
//        if (importer != null)
//        {
//            importer.textureType = TextureImporterType.Sprite;
//            importer.spritePixelsPerUnit = 100;
//            EditorUtility.SetDirty(importer);
//            importer.SaveAndReimport();
//        }

//        Sprite generatedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
//        evidence.Icon = generatedSprite;
//        EditorUtility.SetDirty(evidence); // Сохраняем изменения в SO

//        Debug.Log($"<color=green>✓ Иконка для [{fileName}] успешно сгенерирована и сохранена!</color>");
//    }

//    private string ExtractBase64FromJson(string json)
//    {
//        string searchStr = "\"b64_json\": \"";
//        int startIndex = json.IndexOf(searchStr);
//        if (startIndex == -1) return null;

//        startIndex += searchStr.Length;
//        int endIndex = json.IndexOf("\"", startIndex);
//        return json.Substring(startIndex, endIndex - startIndex);
//    }
//}