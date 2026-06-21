using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Platformer.Core;
using Platformer.Combat;

namespace Platformer.UI
{
    /// <summary>
    /// Builds and drives the entire front-end (HUD, main menu, pause, game over,
    /// settings) at runtime and keeps it in sync with <see cref="GameManager"/>
    /// purely through events. Menu navigation works with mouse, keyboard and
    /// gamepad via the EventSystem.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private GameManager _gm;
        private Health _playerHealth;

        // HUD
        private GameObject _hud;
        private Text _livesText;
        private Text _starsText;
        private Image _healthFill;

        // Menus
        private GameObject _mainPanel;
        private GameObject _pausePanel;
        private GameObject _gameOverPanel;
        private GameObject _settingsPanel;
        private Button _continueButton;
        private GameObject _settingsReturnPanel;

        // First-selected targets for controller navigation
        private GameObject _mainFirst, _pauseFirst, _gameOverFirst, _settingsFirst;

        // Settings labels
        private Text _volLabel, _sensLabel, _invertLabel;

        private void Start()
        {
            _gm = GameManager.Instance;
            if (_gm == null)
            {
                Debug.LogError("[UIManager] No GameManager present.");
                enabled = false;
                return;
            }

            if (_gm.Player != null) _playerHealth = _gm.Player.GetComponent<Health>();

            BuildHud();
            BuildMainMenu();
            BuildPauseMenu();
            BuildGameOver();
            BuildSettings();

            _gm.StateChanged += OnStateChanged;
            _gm.LivesChanged += OnLivesChanged;
            _gm.CollectiblesChanged += OnCollectiblesChanged;
            if (_playerHealth != null) _playerHealth.HealthChanged.AddListener(OnHealthChanged);

            // Sync to whatever state we are already in.
            OnLivesChanged(_gm.Lives);
            OnCollectiblesChanged(_gm.Collectibles);
            if (_playerHealth != null) OnHealthChanged(_playerHealth.Current);
            OnStateChanged(_gm.State);
        }

        private void OnDestroy()
        {
            if (_gm != null)
            {
                _gm.StateChanged -= OnStateChanged;
                _gm.LivesChanged -= OnLivesChanged;
                _gm.CollectiblesChanged -= OnCollectiblesChanged;
            }
            if (_playerHealth != null) _playerHealth.HealthChanged.RemoveListener(OnHealthChanged);
        }

        // ===================================================================
        //  Build
        // ===================================================================

        private void BuildHud()
        {
            var canvas = UIFactory.CreateCanvas("HUD Canvas", 0);
            _hud = canvas.gameObject;
            Transform root = canvas.transform;

            _livesText = UIFactory.CreateText(root, "Lives: 3", 30, TextAnchor.UpperLeft, Color.white);
            UIFactory.Place(_livesText.rectTransform, new Vector2(0, 1), new Vector2(24, -20), new Vector2(300, 40));

            _starsText = UIFactory.CreateText(root, "★ 0", 30, TextAnchor.UpperRight, new Color(1f, 0.9f, 0.3f));
            UIFactory.Place(_starsText.rectTransform, new Vector2(1, 1), new Vector2(-24, -20), new Vector2(300, 40));

            UIFactory.CreateBar(root, new Vector2(0, 1), new Vector2(24, -64), new Vector2(280, 26),
                new Color(0f, 0f, 0f, 0.5f), new Color(0.85f, 0.25f, 0.3f), out _healthFill);
        }

        private GameObject BuildMenuRoot(string name, int sort, string title, out Transform column)
        {
            var canvas = UIFactory.CreateCanvas(name, sort);
            var dim = UIFactory.CreatePanel(canvas.transform, new Color(0.05f, 0.06f, 0.09f, 0.85f));
            var t = UIFactory.CreateText(dim.transform, title, 64, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(900, 90));
            column = dim.transform;
            return canvas.gameObject;
        }

        private Button AddColumnButton(Transform parent, string label, int index, UnityEngine.Events.UnityAction action)
        {
            var btn = UIFactory.CreateButton(parent, label, action);
            UIFactory.Place(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0, 120 - index * 84), new Vector2(380, 68));
            return btn;
        }

        private void BuildMainMenu()
        {
            _mainPanel = BuildMenuRoot("Main Menu", 10, "CLAUDE PLATFORMER", out Transform col);
            _mainFirst = AddColumnButton(col, "New Game", 0, () => _gm.NewGame()).gameObject;
            _continueButton = AddColumnButton(col, "Continue", 1, () => _gm.Continue());
            AddColumnButton(col, "Settings", 2, () => OpenSettings(_mainPanel));
            AddColumnButton(col, "Quit", 3, () => _gm.QuitGame());
            _continueButton.interactable = SaveSystem.HasSave;
        }

        private void BuildPauseMenu()
        {
            _pausePanel = BuildMenuRoot("Pause Menu", 11, "PAUSED", out Transform col);
            _pauseFirst = AddColumnButton(col, "Resume", 0, () => _gm.Resume()).gameObject;
            AddColumnButton(col, "Settings", 1, () => OpenSettings(_pausePanel));
            AddColumnButton(col, "Main Menu", 2, () => _gm.ReturnToMenu());
            AddColumnButton(col, "Quit", 3, () => _gm.QuitGame());
        }

        private void BuildGameOver()
        {
            _gameOverPanel = BuildMenuRoot("Game Over", 12, "GAME OVER", out Transform col);
            _gameOverFirst = AddColumnButton(col, "Retry", 0, () => _gm.RetryFromGameOver()).gameObject;
            AddColumnButton(col, "Main Menu", 1, () => _gm.ReturnToMenu());
        }

        private void BuildSettings()
        {
            _settingsPanel = BuildMenuRoot("Settings", 13, "SETTINGS", out Transform col);

            _volLabel = AddSettingRow(col, 0, "Master Volume", out var volMinus, out var volPlus);
            volMinus.onClick.AddListener(() => AdjustVolume(-0.1f));
            volPlus.onClick.AddListener(() => AdjustVolume(+0.1f));
            _settingsFirst = volMinus.gameObject;

            _sensLabel = AddSettingRow(col, 1, "Look Sensitivity", out var sMinus, out var sPlus);
            sMinus.onClick.AddListener(() => AdjustSensitivity(-0.1f));
            sPlus.onClick.AddListener(() => AdjustSensitivity(+0.1f));

            _invertLabel = AddSettingRow(col, 2, "Invert Y", out var iMinus, out var iPlus);
            iMinus.onClick.AddListener(ToggleInvert);
            iPlus.onClick.AddListener(ToggleInvert);

            AddColumnButton(col, "Back", 4, CloseSettings);
            RefreshSettingsLabels();
        }

        private Text AddSettingRow(Transform parent, int index, string label, out Button minus, out Button plus)
        {
            float y = 120 - index * 84;
            var name = UIFactory.CreateText(parent, label, 26, TextAnchor.MiddleLeft, Color.white);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-360, y), new Vector2(360, 60));

            minus = UIFactory.CreateButton(parent, "-", null);
            UIFactory.Place(minus.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(20, y), new Vector2(64, 60));

            var value = UIFactory.CreateText(parent, "", 26, TextAnchor.MiddleCenter, new Color(0.8f, 0.9f, 1f));
            UIFactory.Place(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(140, y), new Vector2(160, 60));

            plus = UIFactory.CreateButton(parent, "+", null);
            UIFactory.Place(plus.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(260, y), new Vector2(64, 60));
            return value;
        }

        // ===================================================================
        //  Settings actions
        // ===================================================================

        private void AdjustVolume(float delta)
        {
            _gm.UpdateSettings(s => s.masterVolume = Mathf.Clamp01(s.masterVolume + delta));
            RefreshSettingsLabels();
        }

        private void AdjustSensitivity(float delta)
        {
            _gm.UpdateSettings(s => s.lookSensitivity = Mathf.Clamp(s.lookSensitivity + delta, 0.2f, 3f));
            RefreshSettingsLabels();
        }

        private void ToggleInvert()
        {
            _gm.UpdateSettings(s => s.invertY = !s.invertY);
            RefreshSettingsLabels();
        }

        private void RefreshSettingsLabels()
        {
            var s = _gm.Save.settings;
            if (_volLabel != null) _volLabel.text = $"{Mathf.RoundToInt(s.masterVolume * 100)}%";
            if (_sensLabel != null) _sensLabel.text = s.lookSensitivity.ToString("0.0");
            if (_invertLabel != null) _invertLabel.text = s.invertY ? "On" : "Off";
        }

        private void OpenSettings(GameObject returnPanel)
        {
            _settingsReturnPanel = returnPanel;
            SetActive(returnPanel, false);
            SetActive(_settingsPanel, true);
            RefreshSettingsLabels();
            Select(_settingsFirst);
        }

        private void CloseSettings()
        {
            SetActive(_settingsPanel, false);
            SetActive(_settingsReturnPanel, true);
            Select(_settingsReturnPanel == _mainPanel ? _mainFirst : _pauseFirst);
        }

        // ===================================================================
        //  Event handlers
        // ===================================================================

        private void OnStateChanged(GameState state)
        {
            SetActive(_settingsPanel, false);
            SetActive(_mainPanel, state == GameState.MainMenu);
            SetActive(_pausePanel, state == GameState.Paused);
            SetActive(_gameOverPanel, state == GameState.GameOver);
            SetActive(_hud, state == GameState.Playing || state == GameState.Paused);

            if (_continueButton != null) _continueButton.interactable = SaveSystem.HasSave;

            switch (state)
            {
                case GameState.MainMenu: Select(_mainFirst); break;
                case GameState.Paused: Select(_pauseFirst); break;
                case GameState.GameOver: Select(_gameOverFirst); break;
                default: Select(null); break;
            }
        }

        private void OnLivesChanged(int lives)
        {
            if (_livesText != null) _livesText.text = $"Lives: {lives}";
        }

        private void OnCollectiblesChanged(int count)
        {
            if (_starsText != null) _starsText.text = $"★ {count}";
        }

        private void OnHealthChanged(int current)
        {
            if (_healthFill != null && _playerHealth != null)
                UIFactory.SetBarFill(_healthFill, _playerHealth.Normalized);
        }

        // ===================================================================
        //  Helpers
        // ===================================================================

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        private static void Select(GameObject go)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(go);
        }
    }
}
