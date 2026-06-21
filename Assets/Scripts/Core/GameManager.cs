using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Platformer.Player;
using Platformer.CameraRig;
using Platformer.Combat;
using Platformer.Audio;

namespace Platformer.Core
{
    /// <summary>
    /// Central orchestrator: owns the game-flow state machine, the loaded
    /// <see cref="SaveData"/>, run progress (collectibles, lives, checkpoint) and
    /// the player/camera lifecycle. Everything else stays decoupled by listening
    /// to its events rather than calling it back.
    ///
    /// The whole experience runs in a single bootstrapped scene; menu/pause/game
    /// flow is driven by <see cref="GameState"/> instead of scene loads, which
    /// keeps the prototype asset-free and easy to reason about. It is structured
    /// so it can be split into real scenes later without changing the API.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Run settings")]
        public int startingLives = 3;
        public float respawnDelay = 1.1f;

        // --- State ---------------------------------------------------------
        public GameState State { get; private set; } = GameState.Boot;
        public SaveData Save { get; private set; }
        public PlayerController Player { get; private set; }
        public int Lives { get; private set; }
        public int Collectibles => Save != null ? Save.collectibleTotal : 0;

        // --- Events (UI / FX subscribe to these) ---------------------------
        public event Action<GameState> StateChanged;
        public event Action<int> LivesChanged;
        public event Action<int> CollectiblesChanged;
        /// <summary>Raised on New Game so collectibles/world objects reset themselves.</summary>
        public event Action SessionReset;

        // --- Checkpoint registry (id -> world placement) -------------------
        private readonly Dictionary<string, (Vector3 pos, Vector3 facing)> _checkpoints =
            new Dictionary<string, (Vector3, Vector3)>();
        private Vector3 _spawnPoint;
        private Vector3 _spawnFacing = Vector3.forward;
        private string _activeCheckpointId = "";

        private OrbitCamera _camera;
        private Health _playerHealth;
        private Coroutine _respawnRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>Wire up references (called by the bootstrap) then boot to the menu.</summary>
        public void Configure(PlayerController player, OrbitCamera camera, Vector3 spawnPoint)
        {
            Player = player;
            _camera = camera;
            _spawnPoint = spawnPoint;

            _playerHealth = player.GetComponent<Health>();
            if (_playerHealth != null) _playerHealth.Died.AddListener(OnPlayerDied);

            Save = SaveSystem.Load();
            ApplySettings();
            SetState(GameState.MainMenu);
            FreezePlayer();
        }

        private void Update()
        {
            if (State != GameState.Playing && State != GameState.Paused) return;
            if (PausePressed()) TogglePause();
        }

        private static bool PausePressed()
        {
            // Read the binding directly so this is independent of player-update order
            // and works while the player's control is disabled (e.g. while paused).
            try { return Input.GetButtonDown("Pause"); }
            catch { return Input.GetKeyDown(KeyCode.Escape); }
        }

        // ===================================================================
        //  Flow
        // ===================================================================

        public void NewGame()
        {
            Save.ResetProgress();
            SaveSystem.Save(Save);
            SessionReset?.Invoke();
            _activeCheckpointId = "";
            StartPlaying(_spawnPoint, _spawnFacing);
        }

        public void Continue()
        {
            // Resolve the saved checkpoint to a world placement if we know it.
            Vector3 pos = _spawnPoint, facing = _spawnFacing;
            if (!string.IsNullOrEmpty(Save.lastCheckpointId) &&
                _checkpoints.TryGetValue(Save.lastCheckpointId, out var cp))
            {
                pos = cp.pos;
                facing = cp.facing;
                _activeCheckpointId = Save.lastCheckpointId;
            }
            CollectiblesChanged?.Invoke(Save.collectibleTotal);
            StartPlaying(pos, facing);
        }

        private void StartPlaying(Vector3 pos, Vector3 facing)
        {
            Lives = startingLives;
            UnfreezePlayer();
            Player.Teleport(pos, facing);
            _playerHealth?.Revive();

            SetState(GameState.Playing);
            LivesChanged?.Invoke(Lives);
            CollectiblesChanged?.Invoke(Save.collectibleTotal);
            SetCursor(locked: true);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            if (Player != null) Player.Input.Enabled = false;
            if (_camera != null) _camera.LookEnabled = false;
            SetState(GameState.Paused);
            SetCursor(locked: false);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            if (Player != null) Player.Input.Enabled = true;
            if (_camera != null) _camera.LookEnabled = true;
            SetState(GameState.Playing);
            SetCursor(locked: true);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            if (_respawnRoutine != null) { StopCoroutine(_respawnRoutine); _respawnRoutine = null; }
            FreezePlayer();
            SetState(GameState.MainMenu);
            SetCursor(locked: false);
        }

        public void RetryFromGameOver()
        {
            Vector3 pos = _spawnPoint, facing = _spawnFacing;
            if (_checkpoints.TryGetValue(_activeCheckpointId, out var cp)) { pos = cp.pos; facing = cp.facing; }
            StartPlaying(pos, facing);
        }

        // ===================================================================
        //  Death / respawn
        // ===================================================================

        private void OnPlayerDied()
        {
            if (State != GameState.Playing) return;
            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives);

            if (Lives <= 0) GameOver();
            else _respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }

        private IEnumerator RespawnAfterDelay()
        {
            if (Player != null) Player.Input.Enabled = false;
            yield return new WaitForSeconds(respawnDelay);

            Vector3 pos = _spawnPoint, facing = _spawnFacing;
            if (_checkpoints.TryGetValue(_activeCheckpointId, out var cp)) { pos = cp.pos; facing = cp.facing; }

            Player.Teleport(pos, facing);
            _playerHealth?.Revive();
            if (Player != null) Player.Input.Enabled = true;
            _respawnRoutine = null;
        }

        private void GameOver()
        {
            FreezePlayer();
            SetState(GameState.GameOver);
            SetCursor(locked: false);
        }

        // ===================================================================
        //  Progress
        // ===================================================================

        /// <summary>Returns true if the item was newly collected.</summary>
        public bool CollectItem(string id, int value)
        {
            if (Save.HasCollected(id)) return false;
            if (!string.IsNullOrEmpty(id)) Save.collectedIds.Add(id);
            Save.collectibleTotal += value;
            CollectiblesChanged?.Invoke(Save.collectibleTotal);
            SaveSystem.Save(Save);
            return true;
        }

        public bool IsCollected(string id) => Save != null && Save.HasCollected(id);

        public void RegisterCheckpointLocation(string id, Vector3 pos, Vector3 facing)
        {
            _checkpoints[id] = (pos, facing);
        }

        public void ActivateCheckpoint(string id, Vector3 pos, Vector3 facing)
        {
            _checkpoints[id] = (pos, facing);
            if (_activeCheckpointId == id) return;
            _activeCheckpointId = id;
            Save.lastCheckpointId = id;
            SaveSystem.Save(Save);
        }

        public void SetSpawn(Vector3 pos, Vector3 facing)
        {
            _spawnPoint = pos;
            _spawnFacing = facing;
        }

        // ===================================================================
        //  Settings
        // ===================================================================

        public void ApplySettings()
        {
            var s = Save.settings;
            AudioManager.Instance?.ApplyVolumes(s.masterVolume, s.musicVolume, s.sfxVolume);
            if (_camera != null) _camera.ApplySettings(s.lookSensitivity, s.invertY);
        }

        public void UpdateSettings(Action<GameSettings> mutate)
        {
            mutate(Save.settings);
            ApplySettings();
            SaveSystem.Save(Save);
        }

        // ===================================================================
        //  Helpers
        // ===================================================================

        private void SetState(GameState next)
        {
            State = next;
            StateChanged?.Invoke(next);
        }

        private void FreezePlayer()
        {
            if (Player == null) return;
            Player.Input.Enabled = false;
            Player.enabled = false;
            if (_camera != null) _camera.LookEnabled = false;
        }

        private void UnfreezePlayer()
        {
            if (Player == null) return;
            Player.enabled = true;
            Player.Input.Enabled = true;
            if (_camera != null) _camera.LookEnabled = true;
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void QuitGame()
        {
            SaveSystem.Save(Save);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
