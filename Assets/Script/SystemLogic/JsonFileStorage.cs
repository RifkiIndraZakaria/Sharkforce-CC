using System;
using System.IO;
using UnityEngine;

public static class JsonFileStorage
{
    public static bool TryWriteJson<T>(string path, T data, string label)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);
            Debug.Log($"{Capitalize(label)} disimpan: {path}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileStorage] Gagal menyimpan {label}: {e.Message}");
            return false;
        }
    }

    public static bool TryReadJson<T>(string path, string label, out T data) where T : class
    {
        data = null;

        try
        {
            string json = File.ReadAllText(path);
            data = JsonUtility.FromJson<T>(json);

            if (data != null)
                return true;

            Debug.LogWarning($"[JsonFileStorage] File {label} rusak atau format tidak valid.");
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileStorage] Gagal memuat {label}: {e.Message}");
            return false;
        }
    }

    public static void DeleteFileIfExists(string path, string label)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileStorage] Gagal menghapus {label}: {e.Message}");
        }
    }

    private static string Capitalize(string label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return "Data";

        return char.ToUpperInvariant(label[0]) + label.Substring(1);
    }
}
