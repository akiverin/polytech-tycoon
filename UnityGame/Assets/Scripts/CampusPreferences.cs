using System.Runtime.InteropServices;
using UnityEngine;

internal static class CampusPreferences
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void CampusBackupItchPreferences(string path);
#endif

    internal static void Save()
    {
        PlayerPrefs.Save();
#if UNITY_WEBGL && !UNITY_EDITOR
        CampusBackupItchPreferences(Application.persistentDataPath);
#endif
    }
}
