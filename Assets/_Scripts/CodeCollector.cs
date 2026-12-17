#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;

public class CodeCollector
{
    [MenuItem("Вайбкодинг/Собрать код и SO из _Scripts")]
    public static void CollectAllScriptsAndSO()
    {
        string scriptsFolderPath = Path.Combine(Application.dataPath, "_Scripts");

        if (!Directory.Exists(scriptsFolderPath))
        {
            Debug.LogError("Папка Assets/_Scripts не найдена!");
            return;
        }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Вот скрипты и данные (ScriptableObjects) моего проекта на Unity:\n");

        // ==================== 1. СОБИРАЕМ C# СКРИПТЫ ====================
        string[] files = Directory.GetFiles(scriptsFolderPath, "*.cs", SearchOption.AllDirectories);
        int scriptCount = 0;

        foreach (string file in files)
        {
            if (file.EndsWith("CodeCollector.cs"))
                continue;

            string relativePath = "Assets" + file.Replace(Application.dataPath, "").Replace("\\", "/");

            sb.AppendLine($"// ==================== ФАЙЛ: {relativePath} ====================");
            sb.AppendLine(ReadFileSmart(file));
            sb.AppendLine("\n");
            scriptCount++;
        }

        // ==================== 2. СОБИРАЕМ SCRIPTABLE OBJECTS ====================
        sb.AppendLine("// ========================================================================");
        sb.AppendLine("// ==================== ДАННЫЕ SCRIPTABLE OBJECTS (SO) ====================");
        sb.AppendLine("// ========================================================================\n");

        string[] soGuids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets" });
        int soCount = 0;

        foreach (string guid in soGuids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            ScriptableObject so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
            if (so == null) continue;

            // Проверяем, откуда родом скрипт этого SO
            MonoScript monoScript = MonoScript.FromScriptableObject(so);
            if (monoScript == null) continue;

            string scriptPath = AssetDatabase.GetAssetPath(monoScript).Replace("\\", "/");

            // Берём ТОЛЬКО те SO, чьи C#-скрипты лежат в нашей папке Assets/_Scripts
            if (!scriptPath.StartsWith("Assets/")) continue;

            // Превращаем все поля Инспектора в читаемый JSON с нормальным русским языком
            string json = EditorJsonUtility.ToJson(so, true);

            sb.AppendLine($"// ==================== SO: {assetPath} (Тип: {so.GetType().Name}) ====================");
            sb.AppendLine(json);
            sb.AppendLine("\n");
            soCount++;
        }

        // Сохраняем всё в один файл
        string outputPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "AllMyCode.txt");
        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);

        Debug.Log($"Готово! Собрано скриптов: {scriptCount}, ScriptableObjects: {soCount}. Файл: {outputPath}");
        EditorUtility.RevealInFinder(outputPath);
    }

    private static string ReadFileSmart(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        try
        {
            var utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return utf8Strict.GetString(bytes);
        }
        catch
        {
            return Encoding.GetEncoding(1251).GetString(bytes);
        }
    }
}
#endif