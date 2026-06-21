using System;
using System.Collections.Generic;

namespace Platformer.Core
{
    /// <summary>User-facing options, persisted with the save.</summary>
    [Serializable]
    public class GameSettings
    {
        public float masterVolume = 0.9f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public float lookSensitivity = 1f;
        public bool invertY = false;
    }

    /// <summary>
    /// The complete persisted game state. Kept flat and JsonUtility-friendly
    /// (no dictionaries/hashsets) so it serializes cleanly and is easy to migrate.
    /// Bump <see cref="version"/> when the shape changes and handle it in
    /// <see cref="SaveSystem"/> if needed.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;

        // Progress
        public int collectibleTotal = 0;
        public List<string> collectedIds = new List<string>();
        public string lastCheckpointId = "";
        public List<string> unlockedLevels = new List<string> { "playground" };

        // Options
        public GameSettings settings = new GameSettings();

        public bool HasCollected(string id) => !string.IsNullOrEmpty(id) && collectedIds.Contains(id);

        /// <summary>Reset run progress for a fresh game while keeping options/unlocks.</summary>
        public void ResetProgress()
        {
            collectibleTotal = 0;
            collectedIds.Clear();
            lastCheckpointId = "";
        }
    }
}
