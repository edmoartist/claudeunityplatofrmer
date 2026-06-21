using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Platformer.Core;
using Platformer.Combat;
using TMPro;

namespace Platformer.UI
{
    public class UIManager : MonoBehaviour
    {
        private GameManager _gm;
        private Health _playerHealth;

        // HUD
        private GameObject _hud;
        private TextMeshProUGUI _livesText;
        private TextMeshProUGUI _starsText;
        private Image _healthFill;
        private Image _healthDamageFlash;
        private float _damageFlashAlpha;
        private float _displayedHealthNorm = 1f;
        private TextMeshProUGUI _livesIcon;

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
        private TextMeshProUGUI _volLabel, _sensLabel, _invertLabel;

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

        private void Update()
        {
            AnimateHealthBar();
            AnimateDamageFlash();
        }

        // ===================================================================
        //  Build
        // ===================================================================

        private void BuildHud()
        {
            var canvas = UIFactory.CreateCanvas("HUD Canvas", 0);
            _hud = canvas.gameObject;
            Transform root = canvas.transform;

            // Top-left container for lives
            var livesContainer = UIFactory.CreatePanel(root, new Color(0.06f, 0.07f, 0.1f, 0.7f), fullscreen: false);
            livesContainer.name = "LivesPanel";
            UIFactory.Place(livesContainer.rectTransform, new Vector2(0, 1), new Vector2(16, -12), new Vector2(160, 48));

            _livesIcon = UIFactory.CreateText(livesContainer.transform, "♥", 26f,
                TextAlignmentOptions.MidlineLeft, new Color(0.9f, 0.3f, 0.35f));
            UIFactory.Place(_livesIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 40));

            _livesText = UIFactory.CreateText(livesContainer.transform, "x3", 26f,
                TextAlignmentOptions.MidlineLeft, Color.white);
            UIFactory.Place(_livesText.rectTransform, new Vector2(0, 0.5f), new Vector2(42, 0), new Vector2(100, 40));

            // Top-right container for stars
            var starsContainer = UIFactory.CreatePanel(root, new Color(0.06f, 0.07f, 0.1f, 0.7f), fullscreen: false);
            starsContainer.name = "StarsPanel";
            UIFactory.Place(starsContainer.rectTransform, new Vector2(1, 1), new Vector2(-16, -12), new Vector2(160, 48));

            var starIcon = UIFactory.CreateText(starsContainer.transform, "★", 28f,
                TextAlignmentOptions.MidlineRight, new Color(1f, 0.85f, 0.25f));
            UIFactory.Place(starIcon.rectTransform, new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(30, 40));

            _starsText = UIFactory.CreateText(starsContainer.transform, "0", 26f,
                TextAlignmentOptions.MidlineRight, Color.white);
            UIFactory.Place(_starsText.rectTransform, new Vector2(1, 0.5f), new Vector2(-42, 0), new Vector2(100, 40));

            // Health bar — below lives
            UIFactory.CreateHealthBar(root, new Vector2(0, 1), new Vector2(16, -68),
                new Vector2(260, 22), out _healthFill, out _healthDamageFlash);
        }

        private GameObject BuildMenuRoot(string name, int sort, string title, out Transform column)
        {
            var canvas = UIFactory.CreateCanvas(name, sort);
            var dim = UIFactory.CreatePanel(canvas.transform, new Color(0.04f, 0.05f, 0.08f, 0.88f));

            // Title
            var t = UIFactory.CreateText(dim.transform, title, 72f,
                TextAlignmentOptions.Center, new Color(0.9f, 0.92f, 0.95f));
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(900, 100));
            t.fontStyle = FontStyles.Bold;

            // Subtitle line
            var line = UIFactory.CreatePanel(dim.transform, new Color(0.3f, 0.5f, 0.8f, 0.5f), fullscreen: false);
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(300, 2));

            column = dim.transform;
            return canvas.gameObject;
        }

        private Button AddColumnButton(Transform parent, string label, int index, UnityEngine.Events.UnityAction action)
        {
            var btn = UIFactory.CreateButton(parent, label, action);
            UIFactory.Place(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0, 100 - index * 76), new Vector2(340, 60));
            return btn;
        }

        private void BuildMainMenu()
        {
            _mainPanel = BuildMenuRoot("Main Menu", 10, "CLAUDE PLATFORMER", out Transform col);

            var subtitle = UIFactory.CreateText(col, "3D Platformer Prototype", 22f,
                TextAlignmentOptions.Center, new Color(0.6f, 0.65f, 0.7f));
            UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -200), new Vector2(600, 36));

            _mainFirst = AddColumnButton(col, "NEW GAME", 0, () => _gm.NewGame()).gameObject;
            _continueButton = AddColumnButton(col, "CONTINUE", 1, () => _gm.Continue());
            AddColumnButton(col, "SETTINGS", 2, () => OpenSettings(_mainPanel));
            AddColumnButton(col, "QUIT", 3, () => _gm.QuitGame());
            _continueButton.interactable = SaveSystem.HasSave;

            // Version text
            var ver = UIFactory.CreateText(col, "v0.4 — URP", 16f,
                TextAlignmentOptions.BottomRight, new Color(0.4f, 0.42f, 0.46f));
            UIFactory.Place(ver.rectTransform, new Vector2(1, 0), new Vector2(-20, 16), new Vector2(200, 30));
        }

        private void BuildPauseMenu()
        {
            _pausePanel = BuildMenuRoot("Pause Menu", 11, "PAUSED", out Transform col);
            _pauseFirst = AddColumnButton(col, "RESUME", 0, () => _gm.Resume()).gameObject;
            AddColumnButton(col, "SETTINGS", 1, () => OpenSettings(_pausePanel));
            AddColumnButton(col, "MAIN MENU", 2, () => _gm.ReturnToMenu());
            AddColumnButton(col, "QUIT", 3, () => _gm.QuitGame());
        }

        private void BuildGameOver()
        {
            _gameOverPanel = BuildMenuRoot("Game Over", 12, "GAME OVER", out Transform col);
            _gameOverFirst = AddColumnButton(col, "RETRY", 0, () => _gm.RetryFromGameOver()).gameObject;
            AddColumnButton(col, "MAIN MENU", 1, () => _gm.ReturnToMenu());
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

            AddColumnButton(col, "BACK", 4, CloseSettings);
            RefreshSettingsLabels();
        }

        private TextMeshProUGUI AddSettingRow(Transform parent, int index, string label,
            out Button minus, out Button plus)
        {
            float y = 100 - index * 76;

            var name = UIFactory.CreateText(parent, label, 24f,
                TextAlignmentOptions.MidlineLeft, new Color(0.8f, 0.82f, 0.85f));
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-340, y), new Vector2(340, 54));

            minus = UIFactory.CreateButton(parent, "<", null, fontSize: 24f);
            UIFactory.Place(minus.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(20, y), new Vector2(54, 54));

            var value = UIFactory.CreateText(parent, "", 24f,
                TextAlignmentOptions.Center, new Color(0.7f, 0.85f, 1f));
            UIFactory.Place(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(130, y), new Vector2(140, 54));

            plus = UIFactory.CreateButton(parent, ">", null, fontSize: 24f);
            UIFactory.Place(plus.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(240, y), new Vector2(54, 54));

            return value;
        }

        // ===================================================================
        //  HUD Animation
        // ===================================================================

        private void AnimateHealthBar()
        {
            if (_healthFill == null || _playerHealth == null) return;
            float target = _playerHealth.Normalized;
            _displayedHealthNorm = Mathf.Lerp(_displayedHealthNorm, target,
                1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            UIFactory.SetBarFill(_healthFill, _displayedHealthNorm);

            // Color shift: green → yellow → red
            Color barColor;
            if (_displayedHealthNorm > 0.5f)
                barColor = Color.Lerp(new Color(0.9f, 0.8f, 0.2f), new Color(0.3f, 0.85f, 0.35f),
                    (_displayedHealthNorm - 0.5f) * 2f);
            else
                barColor = Color.Lerp(new Color(0.85f, 0.2f, 0.25f), new Color(0.9f, 0.8f, 0.2f),
                    _displayedHealthNorm * 2f);
            _healthFill.color = barColor;
        }

        private void AnimateDamageFlash()
        {
            if (_healthDamageFlash == null) return;
            if (_damageFlashAlpha > 0.01f)
            {
                _damageFlashAlpha = Mathf.Lerp(_damageFlashAlpha, 0f,
                    1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
                var c = _healthDamageFlash.color;
                c.a = _damageFlashAlpha;
                _healthDamageFlash.color = c;
            }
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
            if (_invertLabel != null) _invertLabel.text = s.invertY ? "ON" : "OFF";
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
            if (_livesText != null) _livesText.text = $"x{lives}";
        }

        private void OnCollectiblesChanged(int count)
        {
            if (_starsText != null) _starsText.text = count.ToString();
        }

        private void OnHealthChanged(int current)
        {
            if (_healthDamageFlash != null && current < (_playerHealth != null ? _playerHealth.maxHealth : 3))
            {
                _damageFlashAlpha = 0.6f;
            }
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
