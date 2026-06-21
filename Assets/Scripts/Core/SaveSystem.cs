using System;
using System.IO;
using UnityEngine;

namespace Platformer.Core
{
    /// <summary>
    /// Backend persistence: writes <see cref="SaveData"/> to a JSON file under
    /// <see cref="Application.persistentDataPath"/>. Fails safe — a missing or
    /// corrupt file yields a fresh <see cref="SaveData"/> rather than throwing.
    ///
    /// Swapping this for cloud/Steam/console storage later only requires changing
    /// the read/write bodies; the rest of the game talks to <see cref="SaveData"/>.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "save.json";

        private static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave => File.Exists(Path);

        public static void Save(SaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(Path, json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Failed to save: {e.Message}");
            }
        }

        public static SaveData Load()
        {
            if (!HasSave) return new SaveData();
            try
            {
                string json = File.ReadAllText(Path);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                return Migrate(data ?? new SaveData());
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Save unreadable, starting fresh: {e.Message}");
                return new SaveData();
            }
        }

        public static void Delete()
        {
            try
            {
                if (HasSave) File.Delete(Path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Failed to delete save: {e.Message}");
            }
        }

        /// <summary>Hook for forward-compatible schema migrations.</summary>
        private static SaveData Migrate(SaveData data)
        {
            // Defensive: ensure collections exist even on partial/old files.
            data.collectedIds ??= new System.Collections.Generic.List<string>();
            data.unlockedLevels ??= new System.Collections.Generic.List<string> { "playground" };
            data.settings ??= new GameSettings();
            return data;
        }
    }
}
