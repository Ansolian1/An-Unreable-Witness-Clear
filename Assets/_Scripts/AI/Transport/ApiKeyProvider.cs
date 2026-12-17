using System;
using System.IO;
using UnityEngine;

public static class ApiKeyProvider
{
    public const string EnvVarName = "DETECTIVE_API_KEY";
    public const string FileName = "api_key.txt";

    public static string Current { get; private set; } = "";
    public static bool HasKey => !string.IsNullOrWhiteSpace(Current);

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
    public static string BundledFilePath => Path.Combine(Application.streamingAssetsPath, FileName);

    public static bool TryGet(out string key)
    {
        key = Environment.GetEnvironmentVariable(EnvVarName);
        if (!string.IsNullOrWhiteSpace(key))
        {
            key = key.Trim();
            Current = key;
            return true;
        }

        if (TryReadFile(FilePath, out key)) { Current = key; return true; }
        if (TryReadFile(BundledFilePath, out key)) { Current = key; return true; }

        key = "";
        Current = "";
        return false;
    }

    public static bool Save(string key)
    {
        key = (key ?? "").Trim();
        if (key.Length == 0) return false;

        try
        {
            File.WriteAllText(FilePath, key);
            Current = key;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to save API key to {FilePath}: {e.Message}");
            return false;
        }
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