using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Commands;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys;
using COM3D2.VoiceShortcutManagerRE.Plugin.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Windows.Speech;
using UILocalization = COM3D2.VoiceShortcutManagerRE.Plugin.UI.Localization;

namespace COM3D2.VoiceShortcutManagerRE.Plugin
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class VoiceShortcutManagerREPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "COM3D2.VoiceShortcutManagerRE.Plugin";
        public const string PluginName = "COM3D2.VoiceShortcutManagerRE.Plugin";
        public const string PluginVersion = "1.0.0";

        private const float RebuildDebounceSeconds = 0.15f;
        private const float ContextWatcherIntervalSeconds = 1.0f;

        public static ManualLogSource Log { get; private set; }

        private PluginSettings _settings;
        private ConfigStore _configStore;
        private VymBridge _vymBridge;
        private YotogiCommandHandler _yotogiHandler;
        private ClothingCommandHandler _clothingHandler;
        private FaceAndSystemCommandHandler _faceSystemHandler;
        private ShapeKeyManager _shapeKeyManager;
        private SceneContext _sceneContext;
        private VoiceCommandRegistry _registry;
        private SpeechRecognitionEngine _speechEngine;
        private CommandRegistrar _commandRegistrar;
        private GearMenuController _gearMenuController;
        private CommandManagerUI _commandManagerUI;
        private NumpadUI _numpadUI;
        private Harmony _harmony;

        private bool _micDesiredActive;
        private bool _gearMenuInitialized;

        // Debounced / coalesced rebuild state
        private bool _rebuildPending;
        private bool _rebuildNeedsGearRefresh;
        private float _rebuildPendingAt;

        // Lightweight context watcher state (~1.0s)
        private float _nextContextCheckAt;
        private int _lastWatchedMaidCount = -1;
        private int _lastWatchedManCount = -1;
        private bool _lastWatchedYotogiPlaying;

        private void Awake()
        {
            Log = Logger;

            _settings = new PluginSettings(Config);
            UILocalization.SetLanguage(_settings.UILanguage.Value);

            _configStore = new ConfigStore(Logger);
            TryAutoImportLegacyConfigOnFirstLaunch();
            _configStore.LoadAll();

            _vymBridge = new VymBridge(Logger, _settings);
            _yotogiHandler = new YotogiCommandHandler(Logger);
            _clothingHandler = new ClothingCommandHandler(Logger, _settings, _yotogiHandler, _vymBridge);
            _faceSystemHandler = new FaceAndSystemCommandHandler(Logger, _settings, _vymBridge);

            _shapeKeyManager = new ShapeKeyManager(
                Logger,
                _configStore.ConfigDirectory,
                () => _clothingHandler.GetTargetMaids());
            _shapeKeyManager.BodyAnimationUpdateInterval = _settings.GetBodyAnimationUpdateInterval();
            _shapeKeyManager.ResetOverridesOnSceneChange = _settings.ResetShapeKeysOnSceneChange.Value;

            _sceneContext = new SceneContext();
            _registry = new VoiceCommandRegistry();
            _speechEngine = new SpeechRecognitionEngine(Logger);
            _commandRegistrar = new CommandRegistrar(
                Logger,
                _settings,
                _configStore,
                _sceneContext,
                _yotogiHandler,
                _clothingHandler,
                _faceSystemHandler,
                _vymBridge,
                _shapeKeyManager,
                this);

            _numpadUI = new NumpadUI(_settings, OnNumpadVisibilityChanged);
            _commandManagerUI = new CommandManagerUI(
                Logger,
                _settings,
                _configStore,
                _sceneContext,
                _registry,
                _speechEngine,
                _shapeKeyManager,
                ToggleMic,
                ReloadAllFromDisk,
                ToggleNumpad,
                () => _numpadUI != null && _numpadUI.IsVisible);

            _gearMenuController = new GearMenuController(
                Logger,
                _settings,
                _configStore,
                ToggleManagerUI,
                ToggleMic,
                ToggleNumpad,
                ExecuteShortcutFromGearMenu);

            _harmony = new Harmony(PluginGuid);
            _shapeKeyManager.ApplyHarmonyPatches(_harmony);
            _yotogiHandler.ApplyHarmonyPatches(_harmony);
            InputLockPatches.ApplyHarmonyPatches(_harmony, Logger);

            SceneManager.sceneLoaded += OnSceneLoaded;
            Config.SettingChanged += OnConfigSettingChanged;
            _configStore.ConfigMutated += OnConfigStoreMutated;
            _yotogiHandler.CommandsChanged += OnYotogiCommandsChanged;
            _speechEngine.PhraseRecognized += OnSpeechPhraseRecognized;
            _speechEngine.StateChanged += OnSpeechStateChanged;

            _micDesiredActive = _settings.MicEnabled.Value && _settings.MicActivateOnStart.Value;

            Logger.LogInfo(PluginName + " " + PluginVersion + " initialized.");
        }

        private void Start()
        {
            if (_vymBridge != null && !_vymBridge.IsAvailable)
            {
                _vymBridge.TryDiscover();
            }

            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.BootstrapExistingMorphs();
            }

            RebuildNow(true, true);
            _nextContextCheckAt = Time.unscaledTime + ContextWatcherIntervalSeconds;
        }

        private void Update()
        {
            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.TickUpdate(Time.deltaTime);
            }

            HandleHotkeys();
            UpdateWindowInputLock();
            EnsureGearMenuWhenReady();

            float now = Time.unscaledTime;

            if (_rebuildPending && now >= _rebuildPendingAt)
            {
                bool refreshGear = _rebuildNeedsGearRefresh;
                _rebuildPending = false;
                _rebuildNeedsGearRefresh = false;
                RebuildNow(refreshGear, false);
            }

            if (now >= _nextContextCheckAt)
            {
                _nextContextCheckAt = now + ContextWatcherIntervalSeconds;
                CheckLiveContextChanges();
            }
        }

        private void LateUpdate()
        {
            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.TickLateUpdate();
            }
        }

        private void OnGUI()
        {
            if (_commandManagerUI != null)
            {
                _commandManagerUI.DrawOnGUI();
            }

            if (_numpadUI != null)
            {
                _numpadUI.DrawOnGUI(this);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Config.SettingChanged -= OnConfigSettingChanged;

            if (_configStore != null)
            {
                _configStore.ConfigMutated -= OnConfigStoreMutated;
            }

            if (_yotogiHandler != null)
            {
                _yotogiHandler.CommandsChanged -= OnYotogiCommandsChanged;
            }

            if (_speechEngine != null)
            {
                _speechEngine.PhraseRecognized -= OnSpeechPhraseRecognized;
                _speechEngine.StateChanged -= OnSpeechStateChanged;
            }

            InputLockPatches.ForceRelease();
            InputLockPatches.RemoveHarmonyPatches();

            if (_yotogiHandler != null)
            {
                _yotogiHandler.RemoveHarmonyPatches();
            }

            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.RemoveHarmonyPatches();
            }

            if (_harmony != null)
            {
                try
                {
                    _harmony.UnpatchSelf();
                }
                catch (Exception ex)
                {
                    Logger.LogDebug("Harmony.UnpatchSelf warning: " + ex.Message);
                }
                _harmony = null;
            }

            if (_speechEngine != null)
            {
                _speechEngine.Dispose();
                _speechEngine = null;
            }

            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.Dispose();
                _shapeKeyManager = null;
            }

            if (_gearMenuController != null)
            {
                _gearMenuController.Dispose();
                _gearMenuController = null;
            }

            if (_commandManagerUI != null)
            {
                _commandManagerUI.Dispose();
                _commandManagerUI = null;
            }

            if (_numpadUI != null)
            {
                _numpadUI.Dispose();
                _numpadUI = null;
            }

            GearMenuButtons.ClearTextureCache();
        }

        // ------------------------------------------------------------------
        // First-launch Legacy Migration
        // ------------------------------------------------------------------

        private void TryAutoImportLegacyConfigOnFirstLaunch()
        {
            if (_configStore == null || !_configStore.IsFirstLaunch())
            {
                return;
            }

            string legacyDir;
            if (!_configStore.CanImportLegacyConfig(out legacyDir))
            {
                return;
            }

            try
            {
                LegacyImportResult result = _configStore.ImportLegacyConfig(_settings, false);
                if (result != null && result.Success)
                {
                    Logger.LogInfo(
                        "Auto-imported legacy UnityInjector config from '" + result.LegacyDirectory +
                        "' (settings=" + result.ImportedSettingsCount +
                        ", shortcuts=" + result.ImportedShortcutsCount +
                        ", voiceConfig=" + result.ImportedVoiceConfig +
                        ", vymConfig=" + result.ImportedVymConfig + ").");
                    UILocalization.SetLanguage(_settings.UILanguage.Value);
                }
                else if (result != null && !CompatHelpers.IsNullOrWhiteSpace(result.ErrorMessage))
                {
                    Logger.LogWarning("Legacy config auto-import failed: " + result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Legacy config auto-import threw an exception: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // Hotkeys & Input Lock
        // ------------------------------------------------------------------

        private void HandleHotkeys()
        {
            if (_settings == null || IsNguiInputFocused())
            {
                return;
            }

            if (IsShortcutTriggered(_settings.ToggleManagerUIHotkey.Value))
            {
                ToggleManagerUI();
            }

            if (IsShortcutTriggered(_settings.ToggleMicHotkey.Value))
            {
                ToggleMic();
            }

            if (IsShortcutTriggered(_settings.ToggleNumpadHotkey.Value))
            {
                ToggleNumpad();
            }
        }

        private static bool IsShortcutTriggered(KeyboardShortcut shortcut)
        {
            return shortcut.MainKey != KeyCode.None && shortcut.IsDown();
        }

        private static bool IsNguiInputFocused()
        {
            try
            {
                return UICamera.inputHasFocus;
            }
            catch
            {
                return false;
            }
        }

        private void UpdateWindowInputLock()
        {
            bool managerVisible = _commandManagerUI != null && _commandManagerUI.IsVisible;
            bool numpadVisible = _numpadUI != null && _numpadUI.IsVisible && !_numpadUI.IsTemporarilyReleasingInput;

            if (!managerVisible && !numpadVisible)
            {
                InputLockPatches.UpdateInputLock(false);
                return;
            }

            float scale = UIStyles.GetEffectiveScale(_settings != null ? _settings.UiScale.Value : 0f);
            Vector2 logicalMouse = UIStyles.GetLogicalMousePosition(scale);

            bool isMouseOver =
                (managerVisible && _commandManagerUI.IsMouseOverScaledWindow(logicalMouse)) ||
                (numpadVisible && _numpadUI.IsMouseOverScaledWindow(logicalMouse));

            InputLockPatches.UpdateInputLock(isMouseOver);
        }

        private void EnsureGearMenuWhenReady()
        {
            if (_gearMenuInitialized || _gearMenuController == null || _settings == null)
            {
                return;
            }

            if (!_settings.GearMenuEnabled.Value || !GearMenuButtons.IsReady)
            {
                return;
            }

            _gearMenuController.RefreshForScene(_sceneContext);
            SyncGearMenuStates();
            _gearMenuInitialized = true;
        }

        // ------------------------------------------------------------------
        // Scene / Event Callbacks
        // ------------------------------------------------------------------

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_vymBridge != null && !_vymBridge.IsAvailable)
            {
                _vymBridge.TryDiscover();
            }

            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.OnSceneLoaded();
            }

            if (_commandManagerUI != null)
            {
                _commandManagerUI.OnSceneChanged();
            }

            _rebuildPending = false;
            _rebuildNeedsGearRefresh = false;

            bool isSkipScene = IsSkipSceneIndex(scene.buildIndex);
            RebuildNow(true, isSkipScene);
            _nextContextCheckAt = Time.unscaledTime + ContextWatcherIntervalSeconds;
        }

        private void OnYotogiCommandsChanged()
        {
            ScheduleRebuild(RebuildDebounceSeconds, false);
        }

        private void OnConfigStoreMutated()
        {
            // Rebuild immediately so UI list indices (SourceIndex) and newly added/deleted commands
            // stay 100% consistent with ConfigStore without a stale debounce window.
            RebuildNow(true, false);
        }

        private void OnConfigSettingChanged(object sender, SettingChangedEventArgs e)
        {
            if (_settings == null || e == null || e.ChangedSetting == null)
            {
                return;
            }

            string section = e.ChangedSetting.Definition.Section ?? string.Empty;
            string key = e.ChangedSetting.Definition.Key ?? string.Empty;

            if (string.Equals(key, "UILanguage", StringComparison.Ordinal))
            {
                UILocalization.SetLanguage(_settings.UILanguage.Value);
                if (_gearMenuController != null)
                {
                    _gearMenuController.UpdateManagerTooltip();
                }
                return;
            }

            if (string.Equals(key, "ShapeKeyBodyAnimHz", StringComparison.Ordinal))
            {
                if (_shapeKeyManager != null)
                {
                    _shapeKeyManager.BodyAnimationUpdateInterval = _settings.GetBodyAnimationUpdateInterval();
                }
                return;
            }

            if (string.Equals(key, "ResetShapeKeysOnSceneChange", StringComparison.Ordinal))
            {
                if (_shapeKeyManager != null)
                {
                    _shapeKeyManager.ResetOverridesOnSceneChange = _settings.ResetShapeKeysOnSceneChange.Value;
                }
                return;
            }

            if (string.Equals(key, "GearMenuEnabled", StringComparison.Ordinal) ||
                string.Equals(key, "KeepExplanation", StringComparison.Ordinal) ||
                string.Equals(key, "KeepExplanationYotogi", StringComparison.Ordinal) ||
                string.Equals(key, "KeyboardEnabled", StringComparison.Ordinal) ||
                string.Equals(key, "MicLabelOn", StringComparison.Ordinal) ||
                string.Equals(key, "MicLabelOff", StringComparison.Ordinal) ||
                string.Equals(key, "KeyboardLabelOn", StringComparison.Ordinal) ||
                string.Equals(key, "KeyboardLabelOff", StringComparison.Ordinal))
            {
                if (_gearMenuController != null)
                {
                    _gearMenuController.RebuildAll(
                        _sceneContext,
                        IsMicEffectivelyActive(),
                        _speechEngine != null && _speechEngine.IsSupported,
                        _speechEngine != null ? _speechEngine.ActivePhraseCount : 0,
                        _numpadUI != null && _numpadUI.IsVisible,
                        BuildCurrentYotogiTooltip());
                    _gearMenuInitialized = _settings.GearMenuEnabled.Value && GearMenuButtons.IsReady;
                }
                return;
            }

            if (string.Equals(key, "MicEnabled", StringComparison.Ordinal))
            {
                if (!_settings.MicEnabled.Value)
                {
                    _micDesiredActive = false;
                    if (_speechEngine != null)
                    {
                        _speechEngine.Stop();
                    }
                }
                ScheduleRebuild(RebuildDebounceSeconds, true);
                return;
            }

            if (string.Equals(section, "Speech", StringComparison.Ordinal) ||
                string.Equals(section, "VibeYourMaid", StringComparison.Ordinal) ||
                string.Equals(key, "ForceVoiceYotogiCommand", StringComparison.Ordinal))
            {
                ScheduleRebuild(RebuildDebounceSeconds, false);
            }
        }

        private void OnSpeechPhraseRecognized(string phrase, ConfidenceLevel confidence)
        {
            if (_registry == null || _speechEngine == null)
            {
                return;
            }

            VoiceCommandItem executed = null;
            bool succeeded = false;

            try
            {
                succeeded = _registry.TryExecutePhrase(phrase, out executed);
            }
            catch (Exception ex)
            {
                Logger.LogError("Error executing voice command for phrase '" + phrase + "': " + ex);
                succeeded = false;
            }

            string displayName = executed != null && !CompatHelpers.IsNullOrWhiteSpace(executed.DisplayName)
                ? executed.DisplayName
                : (phrase ?? string.Empty);

            _speechEngine.RecordRecognitionOutcome(phrase, confidence, succeeded, displayName);

            if (_commandManagerUI != null)
            {
                string toast = succeeded
                    ? UILocalization.TF("toast_executed", displayName)
                    : UILocalization.TF("toast_execute_failed", displayName);
                _commandManagerUI.ShowToast(toast);
            }
        }

        private void OnSpeechStateChanged()
        {
            SyncGearMenuStates();
        }

        private void OnNumpadVisibilityChanged(bool isVisible)
        {
            if (_gearMenuController != null)
            {
                _gearMenuController.UpdateNumpadState(isVisible);
            }

            if (!isVisible)
            {
                UpdateWindowInputLock();
            }
        }

        // ------------------------------------------------------------------
        // Coalesced Rebuild & Lightweight Context Watcher
        // ------------------------------------------------------------------

        private void ScheduleRebuild(float delaySeconds, bool refreshGearMenu)
        {
            float targetTime = Time.unscaledTime + Mathf.Max(0.02f, delaySeconds);
            if (!_rebuildPending || targetTime > _rebuildPendingAt)
            {
                _rebuildPendingAt = targetTime;
            }

            _rebuildPending = true;
            if (refreshGearMenu)
            {
                _rebuildNeedsGearRefresh = true;
            }
        }

        private void RebuildNow(bool refreshGearMenu, bool skipSpeechRestartIfSkipScene)
        {
            _rebuildPending = false;
            _rebuildNeedsGearRefresh = false;

            if (_sceneContext == null || _yotogiHandler == null || _commandRegistrar == null || _registry == null)
            {
                return;
            }

            string activeSkillName;
            List<LiveYotogiCommandInfo> liveYotogi = _yotogiHandler.ScanLiveCommands(out activeSkillName);
            bool hasVym = _vymBridge != null && _vymBridge.IsAvailable && _settings != null && _settings.VymEnabled.Value;
            _sceneContext.Refresh(hasVym, liveYotogi, activeSkillName);

            _lastWatchedMaidCount = _sceneContext.VisibleMaidCount;
            _lastWatchedManCount = _sceneContext.VisibleManCount;
            _lastWatchedYotogiPlaying = _sceneContext.IsYotogiPlaying;

            _commandRegistrar.PopulateRegistry(_registry);

            bool shouldSkipSpeech = skipSpeechRestartIfSkipScene && IsSkipSceneIndex(_sceneContext.SceneBuildIndex);
            if (!shouldSkipSpeech)
            {
                ApplySpeechRecognizerState();
            }

            if (_gearMenuController != null)
            {
                if (refreshGearMenu)
                {
                    _gearMenuController.RefreshForScene(_sceneContext);
                    _gearMenuInitialized = _settings != null && _settings.GearMenuEnabled.Value && GearMenuButtons.IsReady;
                }

                SyncGearMenuStates();
            }
        }

        private void ApplySpeechRecognizerState()
        {
            if (_speechEngine == null || _settings == null || _registry == null)
            {
                return;
            }

            if (!_settings.MicEnabled.Value || !_micDesiredActive)
            {
                if (_speechEngine.IsRunning)
                {
                    _speechEngine.Stop();
                }
                return;
            }

            if (!_speechEngine.IsSupported)
            {
                return;
            }

            string[] phrases = _registry.GetActivePhrases();
            _speechEngine.Start(phrases, _settings.GetConfidenceLevel());
        }

        private void CheckLiveContextChanges()
        {
            if (_rebuildPending)
            {
                return;
            }

            int maidCount;
            int manCount;
            bool yotogiPlaying;
            SampleLiveContextFast(out maidCount, out manCount, out yotogiPlaying);

            if (maidCount != _lastWatchedMaidCount ||
                manCount != _lastWatchedManCount ||
                yotogiPlaying != _lastWatchedYotogiPlaying)
            {
                _lastWatchedMaidCount = maidCount;
                _lastWatchedManCount = manCount;
                _lastWatchedYotogiPlaying = yotogiPlaying;
                ScheduleRebuild(RebuildDebounceSeconds, false);
            }
        }

        private static void SampleLiveContextFast(out int visibleMaids, out int visibleMen, out bool isYotogiPlaying)
        {
            visibleMaids = 0;
            visibleMen = 0;
            isYotogiPlaying = false;

            try
            {
                // Use the exact same character visibility logic as SceneContext.Refresh()
                // (including stock NPC maids and COM3D2.5 NewRealMan pairMan) to prevent
                // false-positive 1-second rebuild loops.
                visibleMaids = CompatHelpers.GetVisibleMaids().Count;
                visibleMen = CompatHelpers.GetVisibleMen().Count;
            }
            catch
            {
                // Ignore transient character manager errors
            }

            try
            {
                if (YotogiManager.instans != null)
                {
                    isYotogiPlaying = YotogiManager.instans.playing_skill != null ||
                        string.Equals(YotogiManager.instans.cur_call_screen_name, "Play", StringComparison.OrdinalIgnoreCase);
                }
                else if (YotogiOldManager.instans != null)
                {
                    isYotogiPlaying = string.Equals(
                        YotogiOldManager.instans.cur_call_screen_name,
                        "Play",
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                // Ignore transient Yotogi manager errors
            }
        }

        private bool IsSkipSceneIndex(int sceneBuildIndex)
        {
            if (_settings == null || sceneBuildIndex < 0)
            {
                return false;
            }

            HashSet<int> skipIds = _settings.GetSkipSceneIds();
            return skipIds != null && skipIds.Contains(sceneBuildIndex);
        }

        private bool IsMicEffectivelyActive()
        {
            if (_speechEngine == null) return false;
            if (_speechEngine.IsRunning) return true;
            return _micDesiredActive &&
                _settings != null &&
                _settings.MicEnabled.Value &&
                _speechEngine.IsSupported &&
                _registry != null &&
                _registry.ActivePhraseMap.Count == 0;
        }

        private string BuildCurrentYotogiTooltip()
        {
            if (_sceneContext == null || !_sceneContext.IsAnyYotogi || _yotogiHandler == null || _registry == null)
            {
                return string.Empty;
            }

            List<VoiceCommandItem> yotogiItems = _registry.GetCommands(VoiceCommandCategory.Yotogi, true, null);
            return _yotogiHandler.BuildYotogiTooltipSummary(yotogiItems);
        }

        private void SyncGearMenuStates()
        {
            if (_gearMenuController == null)
            {
                return;
            }

            _gearMenuController.UpdateMicState(
                IsMicEffectivelyActive(),
                _speechEngine != null && _speechEngine.IsSupported,
                _speechEngine != null ? _speechEngine.ActivePhraseCount : 0,
                BuildCurrentYotogiTooltip());

            _gearMenuController.UpdateNumpadState(_numpadUI != null && _numpadUI.IsVisible);
            _gearMenuController.UpdateManagerTooltip();
        }

        // ------------------------------------------------------------------
        // UI / GearMenu Actions
        // ------------------------------------------------------------------

        private void ToggleManagerUI()
        {
            if (_commandManagerUI == null) return;
            _commandManagerUI.Toggle();
            if (!_commandManagerUI.IsVisible)
            {
                UpdateWindowInputLock();
            }
        }

        private void ToggleNumpad()
        {
            if (_numpadUI == null) return;
            _numpadUI.Toggle();
        }

        private void ToggleMic()
        {
            if (_speechEngine == null || _settings == null)
            {
                return;
            }

            if (!_settings.MicEnabled.Value)
            {
                if (_commandManagerUI != null)
                {
                    _commandManagerUI.ShowToast(UILocalization.T("mic_off"));
                }
                return;
            }

            if (!_speechEngine.IsSupported)
            {
                Logger.LogWarning("Cannot start voice recognition: Windows Speech Recognition is not supported on this system.");
                if (_commandManagerUI != null)
                {
                    _commandManagerUI.ShowToast(UILocalization.T("mic_unsupported"));
                }
                SyncGearMenuStates();
                return;
            }

            _micDesiredActive = !_micDesiredActive;

            if (_micDesiredActive)
            {
                RebuildNow(false, false);
                if (_commandManagerUI != null)
                {
                    _commandManagerUI.ShowToast(UILocalization.TF("mic_on", _speechEngine.ActivePhraseCount));
                }
            }
            else
            {
                _speechEngine.Stop();
                SyncGearMenuStates();
                if (_commandManagerUI != null)
                {
                    _commandManagerUI.ShowToast(UILocalization.T("mic_off"));
                }
            }
        }

        private void ReloadAllFromDisk()
        {
            if (_configStore != null)
            {
                _configStore.ClearIconCache();
                _configStore.LoadAll();
            }

            if (_vymBridge != null && !_vymBridge.IsAvailable)
            {
                _vymBridge.TryDiscover();
            }

            if (_shapeKeyManager != null)
            {
                _shapeKeyManager.BootstrapExistingMorphs();
            }

            RebuildNow(true, false);

            if (_commandManagerUI != null)
            {
                _commandManagerUI.ShowToast(UILocalization.T("btn_reload") + " OK");
            }
        }

        private void ExecuteShortcutFromGearMenu(ShortcutEntry entry)
        {
            if (_faceSystemHandler == null || entry == null)
            {
                return;
            }

            _faceSystemHandler.ExecuteShortcut(this, entry);
        }
    }
}
