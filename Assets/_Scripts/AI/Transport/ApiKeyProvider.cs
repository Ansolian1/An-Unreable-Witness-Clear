using System;
using System.IO;
using UnityEngine;

public static class ApiKeyProvider
{
    public const string EnvVarName = "DETECTIVE_API_KEY";
    public const string FileName = "api_key.txt";

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
    public static string BundledFilePath => Path.Combine(Application.streamingAssetsPath, FileName);

    public static bool TryGet(out string key)
    {
        key = Environment.GetEnvironmentVariable(EnvVarName);
        if (!string.IsNullOrWhiteSpace(key))
        {
            key = key.Trim();
            return true;
        }

        if (TryReadFile(FilePath, out key)) return true;
        if (TryReadFile(BundledFilePath, out key)) return true;

        key = "";
        return false;
    }

    private static bool TryReadFile(string path, out string key)
    {
        key = "";
        try
        {
            if (File.Exists(path))
            {
                key = File.ReadAllText(path).Trim();
                return key.Length > 0;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Не удалось прочитать {path}: {e.Message}");
        }
        return false;
    }
}