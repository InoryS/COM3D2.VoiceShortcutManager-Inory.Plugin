using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.UI
{
    /// <summary>
    /// Main interactive IMGUI window for browsing scene-available voice commands by category,
    /// adding/editing/deleting voice commands with live hot-reload, browsing/previewing maid ShapeKeys,
    /// and inspecting recognition history, conflicts, and migration tools.
    /// </summary>
    public sealed class CommandManagerUI : IDisposable
    {
        private const int WindowId = 2024020302;
        private const float MinWindowWidth = 720f;
        private const float MinWindowHeight = 480f;
        private const float DefaultWindowWidth = 940f;
        private const float DefaultWindowHeight = 690f;
        private const int ItemsPerPage = 60;

        private enum MainTab
        {
            Commands = 0,
            AddCommand = 1,
            Tools = 2
        }

        private enum AddCommandType
        {
            Shortcut = 0,
            ShapeKeyStatic = 1,
            ShapeKeyAnim = 2,
            Prop = 3,
            YotogiAlias = 4,
            BuiltInAction = 5,
            Vym = 6
        }

        private sealed class EquippedPropEntry
        {
            public string MpnName;
            public string FileName;
            public bool IsTemp;
        }

        private static readonly VoiceCommandCategory[] OrderedCategories =
        {
            VoiceCommandCategory.Yotogi,
            VoiceCommandCategory.Clothing,
            VoiceCommandCategory.ShapeKeys,
            VoiceCommandCategory.Props,
            VoiceCommandCategory.Shortcuts,
            VoiceCommandCategory.EyeHead,
            VoiceCommandCategory.System,
            VoiceCommandCategory.Vym
        };

        private static readonly string[] QuickKeys =
        {
            "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
            "Enter", "Space", "I", "Tab", "Escape"
        };

        private static readonly string[] CommonMpns =
        {
            "wear", "skirt", "onepiece", "bra", "panz", "stkg", "shoes", "glove",
            "headset", "megane", "accHat", "accHead", "accUde", "accAshi",
            "accKubi", "accKubiwa", "accSenaka", "accShippo", "accVag", "accAnl", "accXXX", "handitem"
        };

        private static readonly char[] PhraseSeparators = { ',', ';', '\r', '\n', '\uFF0C', '\uFF1B', '\u3001' };

        private readonly ManualLogSource _logger;
        private readonly PluginSettings _settings;
        private readonly ConfigStore _configStore;
        private readonly SceneContext _sceneContext;
        private readonly VoiceCommandRegistry _registry;
        private readonly SpeechRecognitionEngine _speechEngine;
        private readonly ShapeKeyManager _shapeKeyManager;
        private readonly Action _onToggleMic;
        private readonly Action _onReloadAll;
        private readonly Action _onToggleNumpad;
        private readonly Func<bool> _isNumpadVisible;

        private readonly UIStyles _styles = new UIStyles();

        private bool _isVisible;
        private bool _windowInitialized;
        private Rect _windowRect = new Rect(60f, 40f, DefaultWindowWidth, DefaultWindowHeight);
        private bool _isResizing;
        private Vector2 _resizeStartMouse;
        private Vector2 _resizeStartSize;
        private bool _disposed;

        // HUD Toast
        private string _toastMessage = string.Empty;
        private float _toastExpireTime;

        // Main navigation
        private MainTab _activeTab = MainTab.Commands;
        private AddCommandType _activeAddType = AddCommandType.Shortcut;

        // Tab 1: Scene Commands state
        private string _cmdSearch = string.Empty;
        private bool _onlyCurrentScene = true;
        private bool _onlyCustom = false;
        private VoiceCommandCategory? _selectedCategory = null;
        private int _cmdPage = 0;
        private Vector2 _cmdScroll;
        private readonly Dictionary<VoiceCommandCategory, bool> _categoryExpanded = new Dictionary<VoiceCommandCategory, bool>();
        private string _pendingDeleteKey = string.Empty;
        private float _pendingDeleteExpireTime;

        // Tab 2: Shared feedback
        private Vector2 _addFormScroll;
        private string _addError = string.Empty;
        private string _addSuccess = string.Empty;
        private float _addSuccessExpireTime;

        // Tab 2.1: Shortcut form
        private string _scName = string.Empty;
        private string _scLabel = string.Empty;
        private string _scKey = "F5";
        private bool _scShift;
        private bool _scCtrl;
        private bool _scAlt;
        private string _scSceneRegex = string.Empty;
        private string _scSceneId = string.Empty;
        private string _scPhrases = string.Empty;

        // Tab 2.2 & 2.3: ShapeKey Static / Anim form & Live Picker
        private string _skName = string.Empty;
        private float _skStaticValue = 1.0f;
        private string _skSlot = string.Empty;
        private string _skStaticPhrases = string.Empty;

        private float _skAnimMin = 0.0f;
        private float _skAnimMax = 1.0f;
        private float _skAnimSpeed = 0.5f;
        private ShapeKeyStopBehavior _skStopBehavior = ShapeKeyStopBehavior.HoldCurrent;
        private string _skAnimStartPhrases = string.Empty;
        private string _skAnimStopPhrases = string.Empty;

        private int _pickerMaidIndex = -1; // -1 = all visible maids
        private string _pickerSearch = string.Empty;
        private bool _pickerFilterCommon = true;
        private bool _pickerHideBlacklisted = true;
        private bool _pickerDirty = true;
        private List<DiscoveredShapeKeyInfo> _pickerCache = new List<DiscoveredShapeKeyInfo>();
        private readonly Dictionary<string, bool> _pickerSlotExpanded = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private Vector2 _pickerScroll;
        private float _previewValue = 1.0f;
        private bool _previewActive;

        // Tab 2.4: Prop form
        private string _propMpn = "accHead";
        private string _propFilename = string.Empty;
        private bool _propTemp = true;
        private bool _propEnableMask;
        private string _propMaskSlot = string.Empty;
        private string _propMaskVisible = "false";
        private string _propPhrases = string.Empty;
        private bool _showEquippedDrawer;
        private string _equippedSearch = string.Empty;
        private Vector2 _equippedScroll;
        private List<EquippedPropEntry> _equippedCache = new List<EquippedPropEntry>();
        private bool _equippedDirty = true;

        // Tab 2.5: Yotogi Alias form
        private string _yotogiCmd = string.Empty;
        private string _yotogiSkill = string.Empty;
        private string _yotogiPhrases = string.Empty;
        private string _yotogiLiveSearch = string.Empty;
        private Vector2 _yotogiLiveScroll;

        // Tab 2.6: Built-in Action editor
        private VoiceCommandCategory? _builtInCategoryFilter = null;
        private string _builtInSearch = string.Empty;
        private string _selectedBuiltInKey = string.Empty;
        private string _builtInAddPhrases = string.Empty;
        private Vector2 _builtInListScroll;

        // Tab 2.7: VYM form
        private bool _vymUseSimpleGroup;
        private int _vymGroupIndex;
        private string _vymValue1 = string.Empty;
        private string _vymValue2 = string.Empty;
        private string _vymPhrases = string.Empty;
        private Vector2 _vymGroupScroll;

        // Tab 3: Tools state
        private Vector2 _toolsScroll;
        private bool _legacyOverwrite;
        private string _legacyImportStatus = string.Empty;
        private bool _legacyImportWasSuccess;

        public bool IsVisible
        {
            get { return _isVisible; }
            set
            {
                if (_isVisible == value) return;
                _isVisible = value;
                if (_isVisible)
                {
                    if (_settings != null)
                    {
                        Localization.SetLanguage(_settings.UILanguage.Value);
                    }
                    _pickerDirty = true;
                    _equippedDirty = true;
                }
                else
                {
                    ClearActivePreview();
                    _isResizing = false;
                }
            }
        }

        public CommandManagerUI(
            ManualLogSource logger,
            PluginSettings settings,
            ConfigStore configStore,
            SceneContext sceneContext,
            VoiceCommandRegistry registry,
            SpeechRecognitionEngine speechEngine,
            ShapeKeyManager shapeKeyManager,
            Action onToggleMic,
            Action onReloadAll,
            Action onToggleNumpad,
            Func<bool> isNumpadVisible)
        {
            _logger = logger;
            _settings = settings;
            _configStore = configStore;
            _sceneContext = sceneContext;
            _registry = registry;
            _speechEngine = speechEngine;
            _shapeKeyManager = shapeKeyManager;
            _onToggleMic = onToggleMic;
            _onReloadAll = onReloadAll;
            _onToggleNumpad = onToggleNumpad;
            _isNumpadVisible = isNumpadVisible;

            for (int i = 0; i < OrderedCategories.Length; i++)
            {
                _categoryExpanded[OrderedCategories[i]] = true;
            }

            if (_settings != null)
            {
                Localization.SetLanguage(_settings.UILanguage.Value);
            }
        }

        public void Toggle()
        {
            IsVisible = !IsVisible;
        }

        public bool IsMouseOverScaledWindow(Vector2 logicalMousePos)
        {
            return _isVisible && _windowRect.Contains(logicalMousePos);
        }

        public void ShowToast(string message)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(message)) return;
            _toastMessage = message.Trim();
            float duration = _settings != null ? _settings.HudToastDuration.Value : 2.5f;
            _toastExpireTime = Time.realtimeSinceStartup + Mathf.Clamp(duration, 0.5f, 10f);
        }

        public void OnSceneChanged()
        {
            ClearActivePreview();
            _pickerDirty = true;
            _equippedDirty = true;
            _pickerMaidIndex = -1;
            _pendingDeleteKey = string.Empty;
            _cmdPage = 0;
        }

        public void DrawOnGUI()
        {
            if (_disposed) return;

            if (_isVisible)
            {
                float scale = UIStyles.GetEffectiveScale(_settings != null ? _settings.UiScale.Value : 0f);
                Matrix4x4 prevMatrix = GUI.matrix;
                GUISkin prevSkin = GUI.skin;

                try
                {
                    GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f)) * prevMatrix;
                    _styles.EnsureInitialized();
                    GUI.skin = _styles.Skin;

                    EnsureWindowInitialBounds(scale);

                    string title = Localization.T("window_title");
                    _windowRect = GUI.Window(WindowId, _windowRect, DrawWindowContents, title, _styles.WindowStyle);
                    _windowRect = UIStyles.ClampWindowToScreen(_windowRect, scale, 60f);

                    InputLockPatches.BlockGameInputIfMouseOver(_windowRect, scale);
                }
                finally
                {
                    GUI.skin = prevSkin;
                    GUI.matrix = prevMatrix;
                }
            }

            DrawToastOnlyOnGUI();
        }

        public void DrawToastOnlyOnGUI()
        {
            if (_disposed) return;
            if (_settings != null && !_settings.ShowHudToast.Value) return;
            if (string.IsNullOrEmpty(_toastMessage)) return;

            float remaining = _toastExpireTime - Time.realtimeSinceStartup;
            if (remaining <= 0f)
            {
                _toastMessage = string.Empty;
                return;
            }

            float scale = UIStyles.GetEffectiveScale(_settings != null ? _settings.UiScale.Value : 0f);
            Matrix4x4 prevMatrix = GUI.matrix;
            Color prevColor = GUI.color;

            try
            {
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f)) * prevMatrix;
                _styles.EnsureInitialized();

                float alpha = remaining < 0.4f ? Mathf.Clamp01(remaining / 0.4f) : 1f;
                GUI.color = new Color(1f, 1f, 1f, alpha);

                Vector2 logicalScreen = UIStyles.GetLogicalScreenSize(scale);
                GUIContent content = new GUIContent(_toastMessage);
                Vector2 size = _styles.ToastBoxStyle.CalcSize(content);
                float w = Mathf.Clamp(size.x + 24f, 180f, Mathf.Max(260f, logicalScreen.x - 80f));
                float h = Mathf.Max(34f, size.y + 8f);
                Rect toastRect = new Rect((logicalScreen.x - w) * 0.5f, 18f, w, h);

                GUI.Box(toastRect, content, _styles.ToastBoxStyle);
            }
            finally
            {
                GUI.color = prevColor;
                GUI.matrix = prevMatrix;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _isVisible = false;
            ClearActivePreview();
            _styles.Dispose();
        }

        private void EnsureWindowInitialBounds(float scale)
        {
            Vector2 screen = UIStyles.GetLogicalScreenSize(scale);
            if (!_windowInitialized)
            {
                _windowInitialized = true;
                float w = Mathf.Min(DefaultWindowWidth, Mathf.Max(MinWindowWidth, screen.x - 40f));
                float h = Mathf.Min(DefaultWindowHeight, Mathf.Max(MinWindowHeight, screen.y - 60f));
                _windowRect = new Rect((screen.x - w) * 0.5f, (screen.y - h) * 0.5f, w, h);
            }
            else
            {
                float maxW = Mathf.Max(MinWindowWidth, screen.x - 20f);
                float maxH = Mathf.Max(MinWindowHeight, screen.y - 20f);
                _windowRect.width = Mathf.Clamp(_windowRect.width, MinWindowWidth, maxW);
                _windowRect.height = Mathf.Clamp(_windowRect.height, MinWindowHeight, maxH);
            }
        }

        private void DrawWindowContents(int id)
        {
            // Top-right close button in title bar
            if (GUI.Button(new Rect(_windowRect.width - 30f, 4f, 24f, 22f), Localization.T("btn_close"), _styles.DangerButtonStyle))
            {
                IsVisible = false;
                return;
            }

            DrawHeaderBar();
            DrawLiveFeedbackStrip();
            DrawMainTabsBar();

            GUILayout.Space(2f);

            switch (_activeTab)
            {
                case MainTab.Commands:
                    DrawCommandsTab();
                    break;
                case MainTab.AddCommand:
                    DrawAddCommandTab();
                    break;
                case MainTab.Tools:
                    DrawToolsTab();
                    break;
            }

            HandleResizeGrip();
            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width - 34f, 28f));
        }

        private void HandleResizeGrip()
        {
            Rect gripRect = new Rect(_windowRect.width - 18f, _windowRect.height - 18f, 16f, 16f);
            GUI.Label(gripRect, "◢", _styles.SmallLabelStyle);

            Event e = Event.current;
            if (e == null) return;

            if (_isResizing && !Input.GetMouseButton(0))
            {
                _isResizing = false;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && gripRect.Contains(e.mousePosition))
            {
                _isResizing = true;
                _resizeStartMouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
                _resizeStartSize = new Vector2(_windowRect.width, _windowRect.height);
                e.Use();
            }
            else if (_isResizing && e.type == EventType.MouseDrag)
            {
                Vector2 currentScreen = GUIUtility.GUIToScreenPoint(e.mousePosition);
                Vector2 delta = currentScreen - _resizeStartMouse;
                float scale = UIStyles.GetEffectiveScale(_settings != null ? _settings.UiScale.Value : 0f);
                Vector2 maxScreen = UIStyles.GetLogicalScreenSize(scale);

                _windowRect.width = Mathf.Clamp(_resizeStartSize.x + delta.x, MinWindowWidth, Mathf.Max(MinWindowWidth, maxScreen.x - 20f));
                _windowRect.height = Mathf.Clamp(_resizeStartSize.y + delta.y, MinWindowHeight, Mathf.Max(MinWindowHeight, maxScreen.y - 20f));
                e.Use();
            }
            else if (_isResizing && (e.type == EventType.MouseUp || e.rawType == EventType.MouseUp))
            {
                _isResizing = false;
                e.Use();
            }
        }

        // =====================================================================
        // Header Bar & Live Feedback Strip
        // =====================================================================

        private void DrawHeaderBar()
        {
            GUILayout.BeginHorizontal(_styles.HeaderBarStyle, UIStyles.EmptyOptions);

            // Scene info badges
            string sceneDisplay = (_sceneContext != null && !CompatHelpers.IsNullOrWhiteSpace(_sceneContext.SceneName))
                ? _sceneContext.SceneName
                : "-";
            _styles.DrawBadge(Localization.T("scene_label") + ": " + sceneDisplay, _styles.BadgeBlueStyle);

            if (_sceneContext != null && _sceneContext.IsAnyYotogi)
            {
                string yotogiBadge = !CompatHelpers.IsNullOrWhiteSpace(_sceneContext.YotogiSkillName)
                    ? _sceneContext.YotogiSkillName
                    : (!CompatHelpers.IsNullOrWhiteSpace(_sceneContext.YotogiScreenName) ? _sceneContext.YotogiScreenName : "Yotogi");
                _styles.DrawBadge(yotogiBadge, _styles.BadgeAmberStyle);
            }

            if (_sceneContext != null && _sceneContext.IsVR)
            {
                _styles.DrawBadge(Localization.T("vr_badge"), _styles.BadgeGreenStyle);
            }

            int maidCount = _sceneContext != null ? _sceneContext.VisibleMaidCount : 0;
            _styles.DrawBadge(Localization.TF("maids_count", maidCount), _styles.BadgeGrayStyle);

            GUILayout.FlexibleSpace();

            // Mic Toggle
            bool supported = _speechEngine != null && _speechEngine.IsSupported;
            bool running = _speechEngine != null && _speechEngine.IsRunning;
            int activePhrases = _speechEngine != null ? _speechEngine.ActivePhraseCount : 0;

            string micLabel;
            GUIStyle micStyle;
            if (!supported)
            {
                micLabel = Localization.T("mic_unsupported");
                micStyle = _styles.DangerButtonStyle;
            }
            else if (running)
            {
                micLabel = Localization.TF("mic_on", activePhrases);
                micStyle = _styles.SuccessButtonStyle;
            }
            else
            {
                micLabel = Localization.T("mic_off");
                micStyle = _styles.ButtonStyle;
            }

            if (GUILayout.Button(micLabel, micStyle, GUILayout.ExpandWidth(false)))
            {
                if (_onToggleMic != null) _onToggleMic();
            }

            // Confidence Cycler
            if (_settings != null)
            {
                string confText = Localization.TF("confidence_label", _settings.SpeechConfidence.Value);
                if (GUILayout.Button(confText, _styles.ButtonStyle, GUILayout.ExpandWidth(false)))
                {
                    CycleConfidence();
                }
            }

            // Reload
            if (GUILayout.Button(Localization.T("btn_reload"), _styles.ButtonStyle, GUILayout.ExpandWidth(false)))
            {
                if (_onReloadAll != null) _onReloadAll();
                _pickerDirty = true;
                _equippedDirty = true;
            }

            // Language Cycler
            string langText = Localization.GetLanguageDisplayName(Localization.CurrentLanguage);
            if (GUILayout.Button(langText, _styles.ButtonStyle, GUILayout.Width(54f)))
            {
                Localization.CycleLanguage(_settings);
            }

            // Numpad Toggle
            bool numpadOpen = _isNumpadVisible != null && _isNumpadVisible();
            GUIStyle numpadStyle = numpadOpen ? _styles.PrimaryButtonStyle : _styles.ButtonStyle;
            if (GUILayout.Button(Localization.T("btn_numpad"), numpadStyle, GUILayout.ExpandWidth(false)))
            {
                if (_onToggleNumpad != null) _onToggleNumpad();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawLiveFeedbackStrip()
        {
            if (_speechEngine == null) return;

            if (!_speechEngine.IsSupported || !CompatHelpers.IsNullOrWhiteSpace(_speechEngine.LastError))
            {
                string err = !CompatHelpers.IsNullOrWhiteSpace(_speechEngine.LastError)
                    ? _speechEngine.LastError
                    : Localization.T("mic_unsupported");
                GUILayout.Label(Localization.T("speech_error_prefix") + err, _styles.ErrorBannerStyle, UIStyles.EmptyOptions);
                return;
            }

            string text;
            if (!CompatHelpers.IsNullOrWhiteSpace(_speechEngine.LastRecognizedPhrase) &&
                _speechEngine.LastRecognizedTime > DateTime.MinValue)
            {
                text = Localization.TF(
                    "last_voice_fmt",
                    _speechEngine.LastRecognizedPhrase,
                    _speechEngine.LastRecognizedConfidence,
                    _speechEngine.LastRecognizedTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }
            else
            {
                text = Localization.T("waiting_for_voice");
            }

            GUILayout.BeginHorizontal(_styles.ToolbarStyle, UIStyles.EmptyOptions);
            GUILayout.Label(text, _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            GUILayout.EndHorizontal();
        }

        private void DrawMainTabsBar()
        {
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            DrawMainTabButton(MainTab.Commands, Localization.T("tab_commands"));
            DrawMainTabButton(MainTab.AddCommand, Localization.T("tab_add"));
            DrawMainTabButton(MainTab.Tools, Localization.T("tab_tools"));
            GUILayout.EndHorizontal();
        }

        private void DrawMainTabButton(MainTab tab, string label)
        {
            GUIStyle style = _activeTab == tab ? _styles.TabButtonActiveStyle : _styles.TabButtonStyle;
            if (GUILayout.Button(label, style, GUILayout.Height(30f)))
            {
                if (_activeTab != tab)
                {
                    if (_activeTab == MainTab.AddCommand)
                    {
                        ClearActivePreview();
                    }
                    _activeTab = tab;
                    if (_activeTab == MainTab.AddCommand)
                    {
                        _pickerDirty = true;
                        _equippedDirty = true;
                    }
                }
            }
        }

        // =====================================================================
        // Tab 1: Current Scene Commands
        // =====================================================================

        private void DrawCommandsTab()
        {
            if (_registry == null) return;

            // Search & Filter toolbar
            GUILayout.BeginHorizontal(_styles.ToolbarStyle, UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("search_label"), _styles.LabelStyle, GUILayout.Width(48f));
            string newSearch = GUILayout.TextField(_cmdSearch, _styles.TextFieldStyle, GUILayout.Width(210f));
            if (newSearch != _cmdSearch)
            {
                _cmdSearch = newSearch;
                _cmdPage = 0;
            }
            if (!string.IsNullOrEmpty(_cmdSearch) && GUILayout.Button("×", _styles.SmallButtonStyle, GUILayout.Width(24f)))
            {
                _cmdSearch = string.Empty;
                _cmdPage = 0;
            }

            GUILayout.Space(8f);
            bool newOnlyCurrent = GUILayout.Toggle(_onlyCurrentScene, " " + Localization.T("filter_current_scene"), _styles.ToggleStyle, GUILayout.ExpandWidth(false));
            if (newOnlyCurrent != _onlyCurrentScene)
            {
                _onlyCurrentScene = newOnlyCurrent;
                _cmdPage = 0;
            }

            GUILayout.Space(8f);
            bool newOnlyCustom = GUILayout.Toggle(_onlyCustom, " " + Localization.T("filter_custom_only"), _styles.ToggleStyle, GUILayout.ExpandWidth(false));
            if (newOnlyCustom != _onlyCustom)
            {
                _onlyCustom = newOnlyCustom;
                _cmdPage = 0;
            }

            GUILayout.FlexibleSpace();

            // Summary count
            int totalCount = _registry.AllCommands.Count;
            int availCount = 0;
            for (int i = 0; i < totalCount; i++)
            {
                if (_registry.AllCommands[i] != null && _registry.AllCommands[i].IsAvailableInCurrentScene)
                {
                    availCount++;
                }
            }
            GUILayout.Label(
                Localization.TF("summary_commands", availCount, totalCount, _registry.ActivePhraseMap.Count),
                _styles.SmallLabelStyle,
                GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();

            // Category Filter Bar
            Dictionary<VoiceCommandCategory, int> counts = _registry.GetCategoryCounts(_onlyCurrentScene);
            int allFilteredCount = 0;
            for (int i = 0; i < OrderedCategories.Length; i++)
            {
                int c;
                if (counts.TryGetValue(OrderedCategories[i], out c))
                {
                    allFilteredCount += c;
                }
            }

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUIStyle allStyle = !_selectedCategory.HasValue ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle;
            if (GUILayout.Button(Localization.T("cat_all") + " (" + allFilteredCount + ")", allStyle, GUILayout.ExpandWidth(false)))
            {
                _selectedCategory = null;
                _cmdPage = 0;
            }

            for (int i = 0; i < OrderedCategories.Length; i++)
            {
                VoiceCommandCategory cat = OrderedCategories[i];
                int count = 0;
                counts.TryGetValue(cat, out count);
                GUIStyle pillStyle = (_selectedCategory.HasValue && _selectedCategory.Value == cat)
                    ? _styles.PillButtonActiveStyle
                    : _styles.PillButtonStyle;

                if (GUILayout.Button(Localization.GetCategoryLabel(cat) + " (" + count + ")", pillStyle, GUILayout.ExpandWidth(false)))
                {
                    _selectedCategory = cat;
                    _cmdPage = 0;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Collect matching commands
            List<VoiceCommandItem> rawItems = _registry.GetCommands(_selectedCategory, _onlyCurrentScene, _cmdSearch);
            List<VoiceCommandItem> items = rawItems;
            if (_onlyCustom)
            {
                items = new List<VoiceCommandItem>(rawItems.Count);
                for (int i = 0; i < rawItems.Count; i++)
                {
                    if (rawItems[i].IsCustom) items.Add(rawItems[i]);
                }
            }

            // Collapse/Expand helpers when viewing All
            if (!_selectedCategory.HasValue && items.Count > 0)
            {
                GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                if (GUILayout.Button(Localization.T("expand_all"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
                {
                    for (int i = 0; i < OrderedCategories.Length; i++) _categoryExpanded[OrderedCategories[i]] = true;
                }
                if (GUILayout.Button(Localization.T("collapse_all"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
                {
                    for (int i = 0; i < OrderedCategories.Length; i++) _categoryExpanded[OrderedCategories[i]] = false;
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            // Reset expired delete confirmation
            if (!string.IsNullOrEmpty(_pendingDeleteKey) && Time.realtimeSinceStartup > _pendingDeleteExpireTime)
            {
                _pendingDeleteKey = string.Empty;
            }

            // Scrollable Command List
            _cmdScroll = GUILayout.BeginScrollView(_cmdScroll, GUILayout.ExpandHeight(true));

            if (items.Count == 0)
            {
                GUILayout.Space(20f);
                GUILayout.Label(Localization.T("no_commands_found"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else if (!_selectedCategory.HasValue)
            {
                // Grouped collapsible view by VoiceCommandCategory
                Dictionary<VoiceCommandCategory, List<VoiceCommandItem>> grouped =
                    new Dictionary<VoiceCommandCategory, List<VoiceCommandItem>>();
                for (int i = 0; i < items.Count; i++)
                {
                    VoiceCommandItem item = items[i];
                    List<VoiceCommandItem> bucket;
                    if (!grouped.TryGetValue(item.Category, out bucket))
                    {
                        bucket = new List<VoiceCommandItem>();
                        grouped[item.Category] = bucket;
                    }
                    bucket.Add(item);
                }

                for (int c = 0; c < OrderedCategories.Length; c++)
                {
                    VoiceCommandCategory cat = OrderedCategories[c];
                    List<VoiceCommandItem> bucket;
                    if (!grouped.TryGetValue(cat, out bucket) || bucket.Count == 0) continue;

                    bool expanded;
                    if (!_categoryExpanded.TryGetValue(cat, out expanded)) expanded = true;

                    string arrow = expanded ? "▼ " : "▶ ";
                    string headerLabel = arrow + Localization.GetCategoryLabel(cat) + " (" + bucket.Count + ")";
                    if (GUILayout.Button(headerLabel, _styles.CategoryHeaderStyle, GUILayout.ExpandWidth(true)))
                    {
                        _categoryExpanded[cat] = !expanded;
                    }

                    if (expanded)
                    {
                        int renderLimit = Math.Min(bucket.Count, 80);
                        for (int i = 0; i < renderLimit; i++)
                        {
                            DrawCommandCard(bucket[i]);
                        }

                        if (bucket.Count > renderLimit)
                        {
                            if (GUILayout.Button(
                                "... +" + (bucket.Count - renderLimit) + " (" + Localization.GetCategoryLabel(cat) + ")",
                                _styles.SmallButtonStyle,
                                GUILayout.ExpandWidth(false)))
                            {
                                _selectedCategory = cat;
                                _cmdPage = 0;
                            }
                        }
                    }
                }
            }
            else
            {
                // Paginated flat list for specific category
                int totalPages = Math.Max(1, (items.Count + ItemsPerPage - 1) / ItemsPerPage);
                if (_cmdPage >= totalPages) _cmdPage = totalPages - 1;
                if (_cmdPage < 0) _cmdPage = 0;

                int startIdx = _cmdPage * ItemsPerPage;
                int endIdx = Math.Min(items.Count, startIdx + ItemsPerPage);
                for (int i = startIdx; i < endIdx; i++)
                {
                    DrawCommandCard(items[i]);
                }

                if (totalPages > 1)
                {
                    GUILayout.Space(6f);
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                    GUILayout.FlexibleSpace();
                    GUI.enabled = _cmdPage > 0;
                    if (GUILayout.Button(Localization.T("btn_prev"), _styles.ButtonStyle, GUILayout.Width(80f)))
                    {
                        _cmdPage--;
                        _cmdScroll.y = 0f;
                    }
                    GUI.enabled = true;
                    GUILayout.Label(
                        Localization.TF("page_info", _cmdPage + 1, totalPages, items.Count),
                        _styles.MutedLabelStyle,
                        GUILayout.ExpandWidth(false));
                    GUI.enabled = _cmdPage < totalPages - 1;
                    if (GUILayout.Button(Localization.T("btn_next"), _styles.ButtonStyle, GUILayout.Width(80f)))
                    {
                        _cmdPage++;
                        _cmdScroll.y = 0f;
                    }
                    GUI.enabled = true;
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndScrollView();
        }

        private void DrawCommandCard(VoiceCommandItem item)
        {
            GUILayout.BeginVertical(_styles.CardStyle, UIStyles.EmptyOptions);

            // Row 1: Status dot + DisplayName + Badges + Action Buttons
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);

            // Availability dot
            string dotHex;
            if (!item.IsAvailableInCurrentScene)
            {
                dotHex = "#8E9AAF";
            }
            else if (!item.IsEnabled)
            {
                dotHex = "#F59E0B";
            }
            else
            {
                dotHex = "#22C55E";
            }
            GUILayout.Label("<color=" + dotHex + ">●</color> " + EscapeRichText(item.DisplayName), _styles.BoldLabelStyle, GUILayout.ExpandWidth(false));

            if (item.IsCustom)
            {
                _styles.DrawBadge(Localization.T("badge_custom"), _styles.BadgeBlueStyle);
            }

            if (item.Category == VoiceCommandCategory.ShapeKeys && _shapeKeyManager != null && !CompatHelpers.IsNullOrWhiteSpace(item.SourceKey))
            {
                if (_shapeKeyManager.IsAnimationRunning(item.SourceKey))
                {
                    _styles.DrawBadge(Localization.T("badge_running"), _styles.BadgeGreenStyle);
                }
                else if (_shapeKeyManager.IsOverrideActive(item.SourceKey))
                {
                    _styles.DrawBadge(Localization.T("badge_overridden"), _styles.BadgeAmberStyle);
                }
            }

            if (!item.IsAvailableInCurrentScene)
            {
                string reason = !CompatHelpers.IsNullOrWhiteSpace(item.UnavailableReason)
                    ? item.UnavailableReason
                    : Localization.T("badge_unavailable");
                _styles.DrawBadge(reason, _styles.BadgeGrayStyle);
            }

            GUILayout.FlexibleSpace();

            // Execute button
            bool canExec = item.Execute != null || item.ForceExecute != null;
            if (canExec)
            {
                bool useForce = !item.IsEnabled && item.ForceExecute != null;
                string execLabel = useForce ? Localization.T("btn_force_execute") : Localization.T("btn_execute");
                GUIStyle execStyle = useForce ? _styles.WarningButtonStyle : _styles.PrimaryButtonStyle;
                if (GUILayout.Button(execLabel, execStyle, GUILayout.Width(58f)))
                {
                    ExecuteItemFromUI(item, useForce);
                }
            }

            // Delete button for removable custom items
            if (CanDeleteCommand(item))
            {
                string delKey = item.SourceType + ":" + item.SourceKey + ":" + item.SourceIndex;
                bool isConfirming = _pendingDeleteKey == delKey;
                string delLabel = isConfirming ? Localization.T("btn_confirm_delete") : Localization.T("btn_delete");
                GUIStyle delStyle = isConfirming ? _styles.DangerButtonStyle : _styles.SmallButtonStyle;

                if (GUILayout.Button(delLabel, delStyle, GUILayout.Width(58f)))
                {
                    if (isConfirming)
                    {
                        _pendingDeleteKey = string.Empty;
                        DeleteCustomCommand(item);
                    }
                    else
                    {
                        _pendingDeleteKey = delKey;
                        _pendingDeleteExpireTime = Time.realtimeSinceStartup + 4f;
                    }
                }
            }

            GUILayout.EndHorizontal();

            // Row 2: Description / TargetSummary
            bool hasDesc = !CompatHelpers.IsNullOrWhiteSpace(item.Description);
            bool hasTarget = !CompatHelpers.IsNullOrWhiteSpace(item.TargetSummary);
            if (hasDesc || hasTarget)
            {
                string subLine = hasDesc && hasTarget
                    ? item.Description + "  |  " + item.TargetSummary
                    : (hasDesc ? item.Description : item.TargetSummary);
                GUILayout.Label(subLine, _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }

            // Row 3: Voice trigger phrase badges (wrapped in neat rows)
            if (item.Phrases != null && item.Phrases.Count > 0)
            {
                DrawPhraseBadgesWrapped(item);
            }

            GUILayout.EndVertical();
        }

        private void DrawPhraseBadgesWrapped(VoiceCommandItem item)
        {
            float maxLineWidth = Mathf.Max(320f, _windowRect.width - 68f);
            float usedWidth = 0f;
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);

            for (int i = 0; i < item.Phrases.Count; i++)
            {
                string phrase = item.Phrases[i];
                if (CompatHelpers.IsNullOrWhiteSpace(phrase)) continue;

                bool shadowed = false;
                VoiceCommandItem owner;
                if (_registry.ActivePhraseMap.TryGetValue(phrase, out owner) &&
                    owner != null &&
                    !ReferenceEquals(owner, item))
                {
                    shadowed = true;
                }

                string display = shadowed ? ("! " + phrase) : phrase;
                GUIStyle badgeStyle = shadowed ? _styles.PhraseConflictBadgeStyle : _styles.PhraseBadgeStyle;
                float estWidth = badgeStyle.CalcSize(new GUIContent(display)).x + 6f;

                if (usedWidth > 0f && usedWidth + estWidth > maxLineWidth)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                    usedWidth = 0f;
                }

                GUILayout.Label(display, badgeStyle, GUILayout.ExpandWidth(false));
                usedWidth += estWidth;
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void ExecuteItemFromUI(VoiceCommandItem item, bool force)
        {
            try
            {
                if (force && item.ForceExecute != null)
                {
                    item.ForceExecute();
                }
                else if (item.Execute != null)
                {
                    item.Execute();
                }
                else if (item.ForceExecute != null)
                {
                    item.ForceExecute();
                }
                ShowToast(Localization.TF("toast_executed", item.DisplayName));
            }
            catch (Exception ex)
            {
                if (_logger != null) _logger.LogError("UI Execute failed for " + item.DisplayName + ": " + ex);
                ShowToast(Localization.TF("toast_execute_failed", item.DisplayName));
            }
        }

        private static bool CanDeleteCommand(VoiceCommandItem item)
        {
            if (item == null || item.SourceIndex < 0 || CompatHelpers.IsNullOrWhiteSpace(item.SourceType))
            {
                return false;
            }

            string st = item.SourceType.Trim();
            return string.Equals(st, "Shortcut", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "ShapeKey", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "ShapeKeyAnimation", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "Prop", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "YotogiAlias", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "VymVoice", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "VymFaceMotion", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(st, "VymConfig", StringComparison.OrdinalIgnoreCase);
        }

        private void DeleteCustomCommand(VoiceCommandItem item)
        {
            if (_configStore == null || item == null) return;

            bool removed = false;
            string st = item.SourceType != null ? item.SourceType.Trim() : string.Empty;

            if (string.Equals(st, "Shortcut", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveShortcutCommand(item.SourceIndex);
            }
            else if (string.Equals(st, "ShapeKey", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveShapeKeyCommand(item.SourceIndex);
            }
            else if (string.Equals(st, "ShapeKeyAnimation", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveShapeKeyAnimationCommand(item.SourceIndex);
            }
            else if (string.Equals(st, "Prop", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemovePropCommand(item.SourceIndex);
            }
            else if (string.Equals(st, "YotogiAlias", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveYotogiAlias(item.SourceIndex);
            }
            else if (string.Equals(st, "VymVoice", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveVymVoiceCommand(item.SourceKey, item.SourceIndex);
            }
            else if (string.Equals(st, "VymFaceMotion", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveVymFaceMotionCommand(item.SourceIndex);
            }
            else if (string.Equals(st, "VymConfig", StringComparison.OrdinalIgnoreCase))
            {
                removed = _configStore.RemoveVymConfigCommand(item.SourceIndex);
            }

            if (removed)
            {
                ShowToast(Localization.TF("toast_deleted", item.DisplayName));
            }
        }

        // =====================================================================
        // Tab 2: Add Voice Command (All 7 Workflows)
        // =====================================================================

        private void DrawAddCommandTab()
        {
            // Sub-type pill bar
            GUILayout.BeginHorizontal(_styles.ToolbarStyle, UIStyles.EmptyOptions);
            DrawAddTypePill(AddCommandType.Shortcut, Localization.T("add_type_shortcut"));
            DrawAddTypePill(AddCommandType.ShapeKeyStatic, Localization.T("add_type_sk_static"));
            DrawAddTypePill(AddCommandType.ShapeKeyAnim, Localization.T("add_type_sk_anim"));
            DrawAddTypePill(AddCommandType.Prop, Localization.T("add_type_prop"));
            DrawAddTypePill(AddCommandType.YotogiAlias, Localization.T("add_type_yotogi"));
            DrawAddTypePill(AddCommandType.BuiltInAction, Localization.T("add_type_builtin"));
            DrawAddTypePill(AddCommandType.Vym, Localization.T("add_type_vym"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Success / Error banners
            if (!string.IsNullOrEmpty(_addSuccess))
            {
                if (Time.realtimeSinceStartup > _addSuccessExpireTime)
                {
                    _addSuccess = string.Empty;
                }
                else
                {
                    GUILayout.Label(_addSuccess, _styles.SuccessBannerStyle, UIStyles.EmptyOptions);
                }
            }

            if (!string.IsNullOrEmpty(_addError))
            {
                GUILayout.Label(_addError, _styles.ErrorBannerStyle, UIStyles.EmptyOptions);
            }

            _addFormScroll = GUILayout.BeginScrollView(_addFormScroll, GUILayout.ExpandHeight(true));

            switch (_activeAddType)
            {
                case AddCommandType.Shortcut:
                    DrawAddShortcutForm();
                    break;
                case AddCommandType.ShapeKeyStatic:
                    DrawAddShapeKeyStaticForm();
                    break;
                case AddCommandType.ShapeKeyAnim:
                    DrawAddShapeKeyAnimForm();
                    break;
                case AddCommandType.Prop:
                    DrawAddPropForm();
                    break;
                case AddCommandType.YotogiAlias:
                    DrawAddYotogiAliasForm();
                    break;
                case AddCommandType.BuiltInAction:
                    DrawAddBuiltInActionForm();
                    break;
                case AddCommandType.Vym:
                    DrawAddVymForm();
                    break;
            }

            GUILayout.EndScrollView();
        }

        private void DrawAddTypePill(AddCommandType type, string label)
        {
            GUIStyle style = _activeAddType == type ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle;
            if (GUILayout.Button(label, style, GUILayout.ExpandWidth(false)))
            {
                if (_activeAddType != type)
                {
                    bool wasSk = _activeAddType == AddCommandType.ShapeKeyStatic || _activeAddType == AddCommandType.ShapeKeyAnim;
                    bool isSk = type == AddCommandType.ShapeKeyStatic || type == AddCommandType.ShapeKeyAnim;
                    if (wasSk && !isSk)
                    {
                        ClearActivePreview();
                    }

                    _activeAddType = type;
                    _addError = string.Empty;
                    if (isSk) _pickerDirty = true;
                    if (type == AddCommandType.Prop) _equippedDirty = true;
                }
            }
        }

        private void DrawAddShortcutForm()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_name_optional"), _styles.LabelStyle, GUILayout.Width(210f));
            _scName = GUILayout.TextField(_scName, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_label"), _styles.LabelStyle, GUILayout.Width(210f));
            _scLabel = GUILayout.TextField(_scLabel, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            // Key + live validation
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_key"), _styles.LabelStyle, GUILayout.Width(210f));
            _scKey = GUILayout.TextField(_scKey, _styles.TextFieldStyle, GUILayout.Width(140f));
            ushort parsedVk;
            bool keyValid = VirtualKeyHelper.TryParseVirtualKey(_scKey, out parsedVk);
            if (keyValid)
            {
                string combo = VirtualKeyHelper.FormatKeyCombo(_scKey, _scShift, _scCtrl, _scAlt);
                _styles.DrawBadge(Localization.TF("key_valid", combo), _styles.BadgeGreenStyle);
            }
            else
            {
                _styles.DrawBadge(Localization.T("key_invalid"), _styles.BadgeRedStyle);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Quick key picker
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Space(8f);
            for (int i = 0; i < QuickKeys.Length; i++)
            {
                if (i == 12)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                    GUILayout.Space(8f);
                }

                string k = QuickKeys[i];
                GUIStyle ks = string.Equals(_scKey, k, StringComparison.OrdinalIgnoreCase)
                    ? _styles.PillButtonActiveStyle
                    : _styles.SmallButtonStyle;
                if (GUILayout.Button(k, ks, GUILayout.ExpandWidth(false)))
                {
                    _scKey = k;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Modifiers
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_modifiers"), _styles.LabelStyle, GUILayout.Width(210f));
            _scCtrl = GUILayout.Toggle(_scCtrl, " Ctrl", _styles.ToggleStyle, GUILayout.Width(72f));
            _scShift = GUILayout.Toggle(_scShift, " Shift", _styles.ToggleStyle, GUILayout.Width(76f));
            _scAlt = GUILayout.Toggle(_scAlt, " Alt", _styles.ToggleStyle, GUILayout.Width(72f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Scene regex + quick buttons
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_scene_regex"), _styles.LabelStyle, GUILayout.Width(210f));
            _scSceneRegex = GUILayout.TextField(_scSceneRegex, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button(Localization.T("btn_current_scene"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                string sn = _sceneContext != null ? _sceneContext.SceneName : string.Empty;
                if (!CompatHelpers.IsNullOrWhiteSpace(sn))
                {
                    _scSceneRegex = "^" + Regex.Escape(sn) + "$";
                    _scSceneId = string.Empty;
                }
            }
            if (GUILayout.Button(Localization.T("btn_any_scene"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _scSceneRegex = string.Empty;
                _scSceneId = string.Empty;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_scene_id"), _styles.LabelStyle, GUILayout.Width(210f));
            _scSceneId = GUILayout.TextField(_scSceneId, _styles.TextFieldStyle, GUILayout.Width(120f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Voice phrases
            GUILayout.Label(Localization.T("field_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _scPhrases = GUILayout.TextArea(_scPhrases, _styles.TextAreaStyle, GUILayout.Height(46f));

            string[] parsedPhrases = ParsePhrases(_scPhrases);
            DrawDuplicatePhraseWarning(parsedPhrases);

            GUILayout.Space(4f);
            if (GUILayout.Button(Localization.T("btn_save_apply"), _styles.PrimaryButtonStyle, GUILayout.Height(30f)))
            {
                if (!keyValid)
                {
                    _addError = Localization.T("err_key_invalid");
                }
                else if (parsedPhrases.Length == 0 && CompatHelpers.IsNullOrWhiteSpace(_scName))
                {
                    _addError = Localization.T("err_phrases_required");
                }
                else
                {
                    string lbl = !CompatHelpers.IsNullOrWhiteSpace(_scLabel)
                        ? _scLabel.Trim()
                        : (!CompatHelpers.IsNullOrWhiteSpace(_scName)
                            ? _scName.Trim()
                            : VirtualKeyHelper.FormatKeyCombo(_scKey, _scShift, _scCtrl, _scAlt));

                    ShortcutEntry entry = new ShortcutEntry(
                        CompatHelpers.IsNullOrWhiteSpace(_scName) ? null : _scName.Trim(),
                        lbl,
                        parsedPhrases.Length > 0 ? parsedPhrases : null,
                        _scKey.Trim(),
                        _scShift,
                        _scCtrl,
                        _scAlt,
                        CompatHelpers.IsNullOrWhiteSpace(_scSceneRegex) ? null : _scSceneRegex.Trim(),
                        CompatHelpers.IsNullOrWhiteSpace(_scSceneId) ? null : _scSceneId.Trim());

                    _configStore.AddShortcutCommand(entry);
                    _scPhrases = string.Empty;
                    NotifyAddSuccess();
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawAddShapeKeyStaticForm()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_shapekey_name"), _styles.LabelStyle, GUILayout.Width(175f));
            _skName = GUILayout.TextField(_skName, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            bool valChanged;
            _skStaticValue = _styles.DrawFloatSliderWithInput(
                "sk_static_val",
                Localization.T("field_shapekey_value"),
                _skStaticValue,
                0f,
                2f,
                0.05f,
                out valChanged,
                175f);

            if (valChanged && _previewActive && !CompatHelpers.IsNullOrWhiteSpace(_skName) && _shapeKeyManager != null)
            {
                _previewValue = _skStaticValue;
                _shapeKeyManager.SetPreview(_skName, _previewValue, _skSlot);
            }

            // Quick value buttons
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Space(178f);
            DrawQuickFloatButton("0", 0f);
            DrawQuickFloatButton("0.5", 0.5f);
            DrawQuickFloatButton("1.0", 1.0f);
            DrawQuickFloatButton("1.5", 1.5f);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_shapekey_slot"), _styles.LabelStyle, GUILayout.Width(175f));
            _skSlot = GUILayout.TextField(_skSlot, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button(Localization.T("btn_all_slots"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _skSlot = string.Empty;
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(Localization.T("field_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _skStaticPhrases = GUILayout.TextArea(_skStaticPhrases, _styles.TextAreaStyle, GUILayout.Height(42f));

            string[] parsedPhrases = ParsePhrases(_skStaticPhrases);
            DrawDuplicatePhraseWarning(parsedPhrases);

            GUILayout.Space(4f);
            if (GUILayout.Button(Localization.T("btn_save_apply"), _styles.PrimaryButtonStyle, GUILayout.Height(28f)))
            {
                if (CompatHelpers.IsNullOrWhiteSpace(_skName))
                {
                    _addError = Localization.T("err_shapekey_required");
                }
                else if (parsedPhrases.Length == 0)
                {
                    _addError = Localization.T("err_phrases_required");
                }
                else
                {
                    ShapeKeyInfo entry = new ShapeKeyInfo(
                        _skName.Trim(),
                        _skStaticValue,
                        parsedPhrases,
                        _skSlot != null ? _skSlot.Trim() : string.Empty);

                    ClearActivePreview();
                    _configStore.AddShapeKeyCommand(entry);
                    _skStaticPhrases = string.Empty;
                    NotifyAddSuccess();
                }
            }

            GUILayout.EndVertical();

            DrawEmbeddedShapeKeyPicker();
        }

        private void DrawQuickFloatButton(string label, float target)
        {
            if (GUILayout.Button(label, _styles.SmallButtonStyle, GUILayout.Width(44f)))
            {
                _skStaticValue = target;
                if (_previewActive && !CompatHelpers.IsNullOrWhiteSpace(_skName) && _shapeKeyManager != null)
                {
                    _previewValue = target;
                    _shapeKeyManager.SetPreview(_skName, _previewValue, _skSlot);
                }
            }
        }

        private void DrawAddShapeKeyAnimForm()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_shapekey_name"), _styles.LabelStyle, GUILayout.Width(175f));
            _skName = GUILayout.TextField(_skName, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            bool changed;
            _skAnimMin = _styles.DrawFloatSliderWithInput("sk_anim_min", Localization.T("field_anim_min"), _skAnimMin, 0f, 2f, 0.05f, out changed, 175f);
            _skAnimMax = _styles.DrawFloatSliderWithInput("sk_anim_max", Localization.T("field_anim_max"), _skAnimMax, 0f, 2f, 0.05f, out changed, 175f);
            _skAnimSpeed = _styles.DrawFloatSliderWithInput("sk_anim_spd", Localization.T("field_anim_speed"), _skAnimSpeed, 0.05f, 5f, 0.05f, out changed, 175f);

            // Stop behavior selector
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_stop_behavior"), _styles.LabelStyle, GUILayout.Width(175f));
            DrawStopBehaviorButton(ShapeKeyStopBehavior.HoldCurrent, Localization.T("stop_hold"));
            DrawStopBehaviorButton(ShapeKeyStopBehavior.ResetToZero, Localization.T("stop_zero"));
            DrawStopBehaviorButton(ShapeKeyStopBehavior.ReleaseToGame, Localization.T("stop_release"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_shapekey_slot"), _styles.LabelStyle, GUILayout.Width(175f));
            _skSlot = GUILayout.TextField(_skSlot, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            if (GUILayout.Button(Localization.T("btn_all_slots"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _skSlot = string.Empty;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.BeginVertical(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_start_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _skAnimStartPhrases = GUILayout.TextArea(_skAnimStartPhrases, _styles.TextAreaStyle, GUILayout.Height(40f));
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_stop_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _skAnimStopPhrases = GUILayout.TextArea(_skAnimStopPhrases, _styles.TextAreaStyle, GUILayout.Height(40f));
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            string[] startPhrases = ParsePhrases(_skAnimStartPhrases);
            string[] stopPhrases = ParsePhrases(_skAnimStopPhrases);
            List<string> combined = new List<string>(startPhrases.Length + stopPhrases.Length);
            combined.AddRange(startPhrases);
            combined.AddRange(stopPhrases);
            DrawDuplicatePhraseWarning(combined.ToArray());

            GUILayout.Space(4f);
            if (GUILayout.Button(Localization.T("btn_save_apply"), _styles.PrimaryButtonStyle, GUILayout.Height(28f)))
            {
                if (CompatHelpers.IsNullOrWhiteSpace(_skName))
                {
                    _addError = Localization.T("err_shapekey_required");
                }
                else if (startPhrases.Length == 0 && stopPhrases.Length == 0)
                {
                    _addError = Localization.T("err_phrases_required");
                }
                else
                {
                    ShapeKeyAnimationInfo entry = new ShapeKeyAnimationInfo(
                        _skName.Trim(),
                        _skAnimMin,
                        _skAnimMax,
                        _skAnimSpeed,
                        startPhrases,
                        stopPhrases,
                        _skSlot != null ? _skSlot.Trim() : string.Empty,
                        _skStopBehavior.ToString());

                    ClearActivePreview();
                    _configStore.AddShapeKeyAnimationCommand(entry);
                    _skAnimStartPhrases = string.Empty;
                    _skAnimStopPhrases = string.Empty;
                    NotifyAddSuccess();
                }
            }

            GUILayout.EndVertical();

            DrawEmbeddedShapeKeyPicker();
        }

        private void DrawStopBehaviorButton(ShapeKeyStopBehavior behavior, string label)
        {
            GUIStyle style = _skStopBehavior == behavior ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle;
            if (GUILayout.Button(label, style, GUILayout.ExpandWidth(false)))
            {
                _skStopBehavior = behavior;
            }
        }

        private void DrawEmbeddedShapeKeyPicker()
        {
            if (_shapeKeyManager == null) return;

            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            // Header + Refresh
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("picker_title"), _styles.SectionTitleStyle, UIStyles.EmptyOptions);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Localization.T("picker_refresh"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _pickerDirty = true;
            }
            GUILayout.EndHorizontal();

            // Maid selector pills
            List<Maid> maids = _sceneContext != null && _sceneContext.VisibleMaids != null
                ? _sceneContext.VisibleMaids
                : new List<Maid>();
            if (_pickerMaidIndex >= maids.Count) _pickerMaidIndex = -1;

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            if (GUILayout.Button(
                Localization.T("picker_maid_all"),
                _pickerMaidIndex == -1 ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle,
                GUILayout.ExpandWidth(false)))
            {
                if (_pickerMaidIndex != -1)
                {
                    _pickerMaidIndex = -1;
                    _pickerDirty = true;
                }
            }

            for (int i = 0; i < maids.Count; i++)
            {
                Maid m = maids[i];
                if (m == null) continue;
                string mName = GetMaidDisplayName(m, i);
                if (GUILayout.Button(
                    mName,
                    _pickerMaidIndex == i ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle,
                    GUILayout.ExpandWidth(false)))
                {
                    if (_pickerMaidIndex != i)
                    {
                        _pickerMaidIndex = i;
                        _pickerDirty = true;
                    }
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Filter row
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("search_label"), _styles.LabelStyle, GUILayout.Width(48f));
            _pickerSearch = GUILayout.TextField(_pickerSearch, _styles.TextFieldStyle, GUILayout.Width(180f));
            if (!string.IsNullOrEmpty(_pickerSearch) && GUILayout.Button("×", _styles.SmallButtonStyle, GUILayout.Width(24f)))
            {
                _pickerSearch = string.Empty;
            }

            bool newFilterCommon = GUILayout.Toggle(_pickerFilterCommon, " " + Localization.T("picker_filter_common"), _styles.ToggleStyle, GUILayout.ExpandWidth(false));
            if (newFilterCommon != _pickerFilterCommon)
            {
                _pickerFilterCommon = newFilterCommon;
                _pickerDirty = true;
            }

            bool newHideBl = GUILayout.Toggle(_pickerHideBlacklisted, " " + Localization.T("picker_hide_blacklist"), _styles.ToggleStyle, GUILayout.ExpandWidth(false));
            if (newHideBl != _pickerHideBlacklisted)
            {
                _pickerHideBlacklisted = newHideBl;
                _pickerDirty = true;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Inline Live Preview bar
            if (!CompatHelpers.IsNullOrWhiteSpace(_skName))
            {
                GUILayout.BeginHorizontal(_styles.ToolbarStyle, UIStyles.EmptyOptions);
                bool previewChanged;
                _previewValue = _styles.DrawFloatSliderWithInput(
                    "sk_live_preview",
                    Localization.T("picker_preview") + " " + _skName,
                    _previewValue,
                    0f,
                    2f,
                    0.05f,
                    out previewChanged,
                    220f);

                if (previewChanged)
                {
                    _previewActive = true;
                    _shapeKeyManager.SetPreview(_skName, _previewValue, _skSlot);
                }

                if (_previewActive)
                {
                    if (GUILayout.Button(Localization.T("picker_clear_preview"), _styles.WarningButtonStyle, GUILayout.ExpandWidth(false)))
                    {
                        ClearActivePreview();
                    }
                }
                GUILayout.EndHorizontal();
            }

            // Refresh discovery cache if dirty
            if (_pickerDirty)
            {
                _pickerDirty = false;
                Maid selectedMaid = (_pickerMaidIndex >= 0 && _pickerMaidIndex < maids.Count) ? maids[_pickerMaidIndex] : null;
                _pickerCache = _shapeKeyManager.DiscoverShapeKeys(selectedMaid, _pickerFilterCommon, !_pickerHideBlacklisted);
            }

            // Filter by search & group by Category
            Dictionary<string, List<DiscoveredShapeKeyInfo>> byCat =
                new Dictionary<string, List<DiscoveredShapeKeyInfo>>(StringComparer.OrdinalIgnoreCase);
            List<string> catOrder = new List<string>();
            bool hasSearch = !CompatHelpers.IsNullOrWhiteSpace(_pickerSearch);
            string needle = hasSearch ? _pickerSearch.Trim() : string.Empty;

            for (int i = 0; i < _pickerCache.Count; i++)
            {
                DiscoveredShapeKeyInfo info = _pickerCache[i];
                if (info == null || string.IsNullOrEmpty(info.KeyName)) continue;

                string cat = !CompatHelpers.IsNullOrWhiteSpace(info.Category) ? info.Category : "unknown";
                string catLabel = Localization.GetSlotCategoryLabel(cat);

                if (hasSearch &&
                    info.KeyName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                    cat.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                    catLabel.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                List<DiscoveredShapeKeyInfo> list;
                if (!byCat.TryGetValue(cat, out list))
                {
                    list = new List<DiscoveredShapeKeyInfo>();
                    byCat[cat] = list;
                    catOrder.Add(cat);
                }
                list.Add(info);
            }

            _pickerScroll = GUILayout.BeginScrollView(_pickerScroll, GUILayout.Height(210f));
            if (catOrder.Count == 0)
            {
                GUILayout.Label(Localization.T("picker_no_keys"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else
            {
                for (int c = 0; c < catOrder.Count; c++)
                {
                    string cat = catOrder[c];
                    List<DiscoveredShapeKeyInfo> keys = byCat[cat];

                    bool expanded;
                    if (!_pickerSlotExpanded.TryGetValue(cat, out expanded))
                    {
                        expanded = hasSearch || c == 0;
                        _pickerSlotExpanded[cat] = expanded;
                    }

                    string catTitle = (expanded ? "▼ " : "▶ ") +
                        Localization.GetSlotCategoryLabel(cat) + " [" + cat + "] (" + keys.Count + ")";
                    if (GUILayout.Button(catTitle, _styles.CategoryHeaderStyle, GUILayout.ExpandWidth(true)))
                    {
                        _pickerSlotExpanded[cat] = !expanded;
                    }

                    if (expanded)
                    {
                        for (int k = 0; k < keys.Count; k++)
                        {
                            DiscoveredShapeKeyInfo info = keys[k];
                            bool isSelected = string.Equals(_skName, info.KeyName, StringComparison.OrdinalIgnoreCase);

                            GUIStyle btnStyle;
                            if (info.IsBlacklisted)
                            {
                                btnStyle = _styles.DangerButtonStyle;
                            }
                            else if (isSelected)
                            {
                                btnStyle = _styles.PrimaryButtonStyle;
                            }
                            else
                            {
                                btnStyle = _styles.SmallButtonStyle;
                            }

                            string rowLabel = info.KeyName + "  (" + info.CurrentValue.ToString("0.##", CultureInfo.InvariantCulture) + ")";
                            if (info.IsOverridden) rowLabel += " [" + Localization.T("badge_overridden") + "]";

                            int mouseBtn = Event.current != null ? Event.current.button : 0;
                            if (GUILayout.Button(rowLabel, btnStyle, GUILayout.ExpandWidth(true)))
                            {
                                if (mouseBtn == 1)
                                {
                                    // Right-click toggles blacklist
                                    bool nowBl = _shapeKeyManager.Blacklist.Toggle(info.KeyName);
                                    _pickerDirty = true;
                                    ShowToast(Localization.TF(
                                        nowBl ? "picker_blacklisted_toast" : "picker_unblacklisted_toast",
                                        info.KeyName));
                                }
                                else
                                {
                                    // Left-click selects key & starts live preview
                                    _skName = info.KeyName;
                                    _previewValue = _activeAddType == AddCommandType.ShapeKeyStatic ? _skStaticValue : _skAnimMax;
                                    _previewActive = true;
                                    _shapeKeyManager.SetPreview(_skName, _previewValue, _skSlot);
                                }
                            }
                        }
                    }
                }
            }
            GUILayout.EndScrollView();

            GUILayout.EndVertical();
        }

        private void DrawAddPropForm()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_mpn"), _styles.LabelStyle, GUILayout.Width(175f));
            _propMpn = GUILayout.TextField(_propMpn, _styles.TextFieldStyle, GUILayout.Width(160f));
            if (GUILayout.Button(Localization.T("btn_pick_from_maid"), _showEquippedDrawer ? _styles.PrimaryButtonStyle : _styles.ButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _showEquippedDrawer = !_showEquippedDrawer;
                if (_showEquippedDrawer) _equippedDirty = true;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Quick MPN pills
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            for (int i = 0; i < CommonMpns.Length; i++)
            {
                if (i == 11)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                }
                string mpn = CommonMpns[i];
                GUIStyle ms = string.Equals(_propMpn, mpn, StringComparison.OrdinalIgnoreCase)
                    ? _styles.PillButtonActiveStyle
                    : _styles.SmallButtonStyle;
                if (GUILayout.Button(mpn, ms, GUILayout.ExpandWidth(false)))
                {
                    _propMpn = mpn;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Equipped props picker drawer
            if (_showEquippedDrawer)
            {
                DrawEquippedPropsDrawer();
            }

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_menu_file"), _styles.LabelStyle, GUILayout.Width(175f));
            _propFilename = GUILayout.TextField(_propFilename, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            _propTemp = GUILayout.Toggle(_propTemp, " " + Localization.T("field_temp"), _styles.ToggleStyle, UIStyles.EmptyOptions);

            // Optional Mask section
            _propEnableMask = GUILayout.Toggle(_propEnableMask, " " + Localization.T("field_enable_mask"), _styles.ToggleStyle, UIStyles.EmptyOptions);
            if (_propEnableMask)
            {
                GUILayout.BeginHorizontal(_styles.ToolbarStyle, UIStyles.EmptyOptions);
                GUILayout.Label(Localization.T("field_mask_slot"), _styles.LabelStyle, GUILayout.Width(150f));
                _propMaskSlot = GUILayout.TextField(_propMaskSlot, _styles.TextFieldStyle, GUILayout.Width(140f));

                GUILayout.Space(8f);
                GUILayout.Label(Localization.T("field_mask_visible"), _styles.LabelStyle, GUILayout.Width(76f));
                DrawMaskVisibleOption("true");
                DrawMaskVisibleOption("false");
                DrawMaskVisibleOption("force");
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            GUILayout.Label(Localization.T("field_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _propPhrases = GUILayout.TextArea(_propPhrases, _styles.TextAreaStyle, GUILayout.Height(46f));

            string[] parsedPhrases = ParsePhrases(_propPhrases);
            DrawDuplicatePhraseWarning(parsedPhrases);

            GUILayout.Space(4f);
            if (GUILayout.Button(Localization.T("btn_save_apply"), _styles.PrimaryButtonStyle, GUILayout.Height(30f)))
            {
                bool hasProp = !CompatHelpers.IsNullOrWhiteSpace(_propMpn) && !CompatHelpers.IsNullOrWhiteSpace(_propFilename);
                bool hasMask = _propEnableMask && !CompatHelpers.IsNullOrWhiteSpace(_propMaskSlot);

                if (!hasProp && !hasMask)
                {
                    _addError = Localization.T("err_prop_required");
                }
                else if (parsedPhrases.Length == 0)
                {
                    _addError = Localization.T("err_phrases_required");
                }
                else
                {
                    PropInfo[] props = hasProp
                        ? new PropInfo[] { new PropInfo(_propMpn.Trim(), _propFilename.Trim(), _propTemp) }
                        : null;
                    MaskInfo[] masks = hasMask
                        ? new MaskInfo[] { new MaskInfo(_propMaskSlot.Trim(), _propMaskVisible) }
                        : null;

                    _configStore.AddPropCommand(new PropVoiceInfo(parsedPhrases, props, masks));
                    _propPhrases = string.Empty;
                    NotifyAddSuccess();
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawMaskVisibleOption(string option)
        {
            GUIStyle style = string.Equals(_propMaskVisible, option, StringComparison.OrdinalIgnoreCase)
                ? _styles.PillButtonActiveStyle
                : _styles.PillButtonStyle;
            if (GUILayout.Button(option, style, GUILayout.ExpandWidth(false)))
            {
                _propMaskVisible = option;
            }
        }

        private void DrawEquippedPropsDrawer()
        {
            if (_equippedDirty)
            {
                _equippedDirty = false;
                RefreshEquippedPropsCache();
            }

            GUILayout.BeginVertical(_styles.CardStyle, UIStyles.EmptyOptions);
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("search_label"), _styles.SmallLabelStyle, GUILayout.Width(44f));
            _equippedSearch = GUILayout.TextField(_equippedSearch, _styles.TextFieldStyle, GUILayout.Width(200f));
            if (GUILayout.Button(Localization.T("picker_refresh"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _equippedDirty = true;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            _equippedScroll = GUILayout.BeginScrollView(_equippedScroll, GUILayout.Height(150f));
            if (_equippedCache.Count == 0)
            {
                GUILayout.Label(Localization.T("picker_no_props"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else
            {
                bool hasSearch = !CompatHelpers.IsNullOrWhiteSpace(_equippedSearch);
                string needle = hasSearch ? _equippedSearch.Trim() : string.Empty;
                for (int i = 0; i < _equippedCache.Count; i++)
                {
                    EquippedPropEntry item = _equippedCache[i];
                    if (hasSearch &&
                        item.MpnName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                        item.FileName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    string label = "[" + item.MpnName + "] " + item.FileName + (item.IsTemp ? " (temp)" : string.Empty);
                    if (GUILayout.Button(label, _styles.SmallButtonStyle, GUILayout.ExpandWidth(true)))
                    {
                        _propMpn = item.MpnName;
                        _propFilename = item.FileName;
                        _showEquippedDrawer = false;
                    }
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void RefreshEquippedPropsCache()
        {
            _equippedCache.Clear();
            Maid maid = null;
            if (_sceneContext != null && _sceneContext.VisibleMaids != null && _sceneContext.VisibleMaids.Count > 0)
            {
                maid = _sceneContext.VisibleMaids[0];
            }
            if (maid == null)
            {
                maid = CompatHelpers.GetActiveMaid(0);
            }
            if (maid == null) return;

            Array mpnValues = Enum.GetValues(typeof(MPN));
            for (int i = 0; i < mpnValues.Length; i++)
            {
                MPN mpn = (MPN)mpnValues.GetValue(i);
                if (mpn == MPN.null_mpn) continue;

                try
                {
                    MaidProp mp = maid.GetProp(mpn);
                    if (mp == null) continue;

                    string fn = !CompatHelpers.IsNullOrWhiteSpace(mp.strTempFileName) ? mp.strTempFileName : mp.strFileName;
                    if (CompatHelpers.IsNullOrWhiteSpace(fn)) continue;
                    if (fn.IndexOf("_del", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    _equippedCache.Add(new EquippedPropEntry
                    {
                        MpnName = mpn.ToString(),
                        FileName = fn.Trim(),
                        IsTemp = !CompatHelpers.IsNullOrWhiteSpace(mp.strTempFileName)
                    });
                }
                catch
                {
                    // Skip unsupported/uninitialized MPN slots safely
                }
            }
        }

        private void DrawAddYotogiAliasForm()
        {
            // Active Yotogi commands helper box
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("yotogi_live_title"), _styles.SectionTitleStyle, UIStyles.EmptyOptions);

            List<LiveYotogiCommandInfo> liveCmds = _sceneContext != null ? _sceneContext.ActiveYotogiCommands : null;
            if (liveCmds == null || liveCmds.Count == 0)
            {
                GUILayout.Label(Localization.T("yotogi_not_playing"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else
            {
                GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                GUILayout.Label(Localization.T("search_label"), _styles.SmallLabelStyle, GUILayout.Width(44f));
                _yotogiLiveSearch = GUILayout.TextField(_yotogiLiveSearch, _styles.TextFieldStyle, GUILayout.Width(200f));
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                _yotogiLiveScroll = GUILayout.BeginScrollView(_yotogiLiveScroll, GUILayout.Height(140f));
                bool hasSearch = !CompatHelpers.IsNullOrWhiteSpace(_yotogiLiveSearch);
                string needle = hasSearch ? _yotogiLiveSearch.Trim() : string.Empty;

                for (int i = 0; i < liveCmds.Count; i++)
                {
                    LiveYotogiCommandInfo cmd = liveCmds[i];
                    if (cmd == null) continue;

                    string internalName = cmd.InternalName ?? string.Empty;
                    string displayLabel = !CompatHelpers.IsNullOrWhiteSpace(cmd.DisplayLabel) ? cmd.DisplayLabel : internalName;
                    if (hasSearch &&
                        internalName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                        displayLabel.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    string text = displayLabel;
                    if (!string.Equals(displayLabel, internalName, StringComparison.Ordinal))
                    {
                        text += "  [" + internalName + "]";
                    }
                    if (!CompatHelpers.IsNullOrWhiteSpace(cmd.SkillName))
                    {
                        text += "  (" + cmd.SkillName + ")";
                    }

                    if (GUILayout.Button(text, _styles.SmallButtonStyle, GUILayout.ExpandWidth(true)))
                    {
                        _yotogiCmd = internalName;
                        if (!CompatHelpers.IsNullOrWhiteSpace(cmd.SkillName))
                        {
                            _yotogiSkill = "^" + Regex.Escape(cmd.SkillName) + "$";
                        }
                    }
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndVertical();

            // Manual form
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_yotogi_cmd"), _styles.LabelStyle, GUILayout.Width(195f));
            _yotogiCmd = GUILayout.TextField(_yotogiCmd, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("field_yotogi_skill"), _styles.LabelStyle, GUILayout.Width(195f));
            _yotogiSkill = GUILayout.TextField(_yotogiSkill, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
            if (_sceneContext != null && !CompatHelpers.IsNullOrWhiteSpace(_sceneContext.YotogiSkillName))
            {
                if (GUILayout.Button(Localization.T("btn_use_current_skill"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
                {
                    _yotogiSkill = "^" + Regex.Escape(_sceneContext.YotogiSkillName) + "$";
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(Localization.T("field_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _yotogiPhrases = GUILayout.TextArea(_yotogiPhrases, _styles.TextAreaStyle, GUILayout.Height(46f));

            string[] parsedPhrases = ParsePhrases(_yotogiPhrases);
            DrawDuplicatePhraseWarning(parsedPhrases);

            GUILayout.Space(4f);
            if (GUILayout.Button(Localization.T("btn_save_apply"), _styles.PrimaryButtonStyle, GUILayout.Height(30f)))
            {
                if (CompatHelpers.IsNullOrWhiteSpace(_yotogiCmd))
                {
                    _addError = Localization.T("err_yotogi_required");
                }
                else if (parsedPhrases.Length == 0)
                {
                    _addError = Localization.T("err_phrases_required");
                }
                else
                {
                    string skillPattern = CompatHelpers.IsNullOrWhiteSpace(_yotogiSkill) ? null : _yotogiSkill.Trim();
                    _configStore.AddYotogiAlias(new YotogiVoiceInfo(_yotogiCmd.Trim(), parsedPhrases, skillPattern));
                    _yotogiPhrases = string.Empty;
                    NotifyAddSuccess();
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawAddBuiltInActionForm()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("builtin_title"), _styles.SectionTitleStyle, UIStyles.EmptyOptions);

            // Filter bar
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            DrawBuiltInCatPill(null, Localization.T("cat_all"));
            DrawBuiltInCatPill(VoiceCommandCategory.System, Localization.GetCategoryLabel(VoiceCommandCategory.System));
            DrawBuiltInCatPill(VoiceCommandCategory.EyeHead, Localization.GetCategoryLabel(VoiceCommandCategory.EyeHead));
            DrawBuiltInCatPill(VoiceCommandCategory.Clothing, Localization.GetCategoryLabel(VoiceCommandCategory.Clothing));
            GUILayout.Space(8f);
            _builtInSearch = GUILayout.TextField(_builtInSearch, _styles.TextFieldStyle, GUILayout.Width(170f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Action list
            _builtInListScroll = GUILayout.BeginScrollView(_builtInListScroll, GUILayout.Height(180f));
            bool hasSearch = !CompatHelpers.IsNullOrWhiteSpace(_builtInSearch);
            string needle = hasSearch ? _builtInSearch.Trim() : string.Empty;
            BuiltInActionDescriptor selectedDesc = null;

            for (int i = 0; i < BuiltInVoiceActions.All.Count; i++)
            {
                BuiltInActionDescriptor desc = BuiltInVoiceActions.All[i];
                if (_builtInCategoryFilter.HasValue && desc.Category != _builtInCategoryFilter.Value) continue;
                if (hasSearch &&
                    desc.Key.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                    desc.DefaultDisplayName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                bool isSelected = string.Equals(_selectedBuiltInKey, desc.Key, StringComparison.OrdinalIgnoreCase);
                if (isSelected) selectedDesc = desc;

                string[] existing = _configStore != null && _configStore.VoiceConfig != null
                    ? (desc.Getter(_configStore.VoiceConfig) ?? new string[0])
                    : new string[0];

                string btnText = "[" + Localization.GetCategoryLabel(desc.Category) + "] " + desc.DefaultDisplayName +
                                 " (" + desc.Key + ") — " + existing.Length;

                if (GUILayout.Button(btnText, isSelected ? _styles.PrimaryButtonStyle : _styles.SmallButtonStyle, GUILayout.ExpandWidth(true)))
                {
                    _selectedBuiltInKey = desc.Key;
                    selectedDesc = desc;
                }
            }
            GUILayout.EndScrollView();

            if (selectedDesc == null && !CompatHelpers.IsNullOrWhiteSpace(_selectedBuiltInKey))
            {
                BuiltInVoiceActions.TryGet(_selectedBuiltInKey, out selectedDesc);
            }

            if (selectedDesc != null && _configStore != null && _configStore.VoiceConfig != null)
            {
                GUILayout.Space(6f);
                GUILayout.BeginVertical(_styles.CardStyle, UIStyles.EmptyOptions);
                GUILayout.Label(selectedDesc.DefaultDisplayName + " (" + selectedDesc.Key + ")", _styles.BoldLabelStyle, UIStyles.EmptyOptions);

                GUILayout.Label(Localization.T("builtin_current_phrases"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
                string[] currentPhrases = selectedDesc.Getter(_configStore.VoiceConfig) ?? new string[0];
                DrawRemovablePhrasePills(selectedDesc.Key, currentPhrases);

                GUILayout.Space(4f);
                GUILayout.Label(Localization.T("builtin_add_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
                _builtInAddPhrases = GUILayout.TextField(_builtInAddPhrases, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));

                string[] parsedNew = ParsePhrases(_builtInAddPhrases);
                DrawDuplicatePhraseWarning(parsedNew);

                GUILayout.Space(4f);
                if (GUILayout.Button(Localization.T("btn_append_phrases"), _styles.PrimaryButtonStyle, GUILayout.Height(28f)))
                {
                    if (parsedNew.Length == 0)
                    {
                        _addError = Localization.T("err_phrases_required");
                    }
                    else
                    {
                        if (_configStore.AddBuiltInActionPhrases(selectedDesc.Key, parsedNew))
                        {
                            _builtInAddPhrases = string.Empty;
                            NotifyAddSuccess();
                        }
                        else
                        {
                            _addError = Localization.TF("warn_duplicate_phrases", string.Join(", ", parsedNew));
                        }
                    }
                }
                GUILayout.EndVertical();
            }

            GUILayout.EndVertical();
        }

        private void DrawBuiltInCatPill(VoiceCommandCategory? cat, string label)
        {
            bool active = _builtInCategoryFilter == cat;
            if (GUILayout.Button(label, active ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _builtInCategoryFilter = cat;
            }
        }

        private void DrawRemovablePhrasePills(string actionKey, string[] phrases)
        {
            if (phrases == null || phrases.Length == 0)
            {
                GUILayout.Label("-", _styles.MutedLabelStyle, UIStyles.EmptyOptions);
                return;
            }

            float maxW = Mathf.Max(300f, _windowRect.width - 80f);
            float usedW = 0f;
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            for (int i = 0; i < phrases.Length; i++)
            {
                string p = phrases[i];
                if (CompatHelpers.IsNullOrWhiteSpace(p)) continue;

                string btnText = p + " ×";
                float estW = _styles.SmallButtonStyle.CalcSize(new GUIContent(btnText)).x + 6f;
                if (usedW > 0f && usedW + estW > maxW)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                    usedW = 0f;
                }

                if (GUILayout.Button(btnText, _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
                {
                    _configStore.RemoveBuiltInActionPhrase(actionKey, p);
                    ShowToast(Localization.TF("toast_deleted", p));
                    break;
                }
                usedW += estW;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawAddVymForm()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            bool hasVym = _sceneContext != null && _sceneContext.HasVym;
            _styles.DrawBadge(
                hasVym ? Localization.T("vym_status_ok") : Localization.T("vym_status_missing"),
                hasVym ? _styles.BadgeGreenStyle : _styles.BadgeAmberStyle);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            if (GUILayout.Button(
                Localization.T("vym_mode_voice"),
                !_vymUseSimpleGroup ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle,
                GUILayout.ExpandWidth(false)))
            {
                if (_vymUseSimpleGroup)
                {
                    _vymUseSimpleGroup = false;
                    _vymGroupIndex = 0;
                }
            }
            if (GUILayout.Button(
                Localization.T("vym_mode_simple"),
                _vymUseSimpleGroup ? _styles.PillButtonActiveStyle : _styles.PillButtonStyle,
                GUILayout.ExpandWidth(false)))
            {
                if (!_vymUseSimpleGroup)
                {
                    _vymUseSimpleGroup = true;
                    _vymGroupIndex = 0;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Group list
            _vymGroupScroll = GUILayout.BeginScrollView(_vymGroupScroll, GUILayout.Height(140f));
            string selectedGroupKey = string.Empty;
            if (!_vymUseSimpleGroup)
            {
                if (_vymGroupIndex < 0 || _vymGroupIndex >= VymConfigRegistry.VoiceGroups.Count) _vymGroupIndex = 0;
                for (int i = 0; i < VymConfigRegistry.VoiceGroups.Count; i++)
                {
                    VymVoiceArrayDescriptor desc = VymConfigRegistry.VoiceGroups[i];
                    bool sel = i == _vymGroupIndex;
                    if (sel) selectedGroupKey = desc.Key;
                    if (GUILayout.Button(desc.Key, sel ? _styles.PrimaryButtonStyle : _styles.SmallButtonStyle, GUILayout.ExpandWidth(true)))
                    {
                        _vymGroupIndex = i;
                        selectedGroupKey = desc.Key;
                    }
                }
            }
            else
            {
                if (_vymGroupIndex < 0 || _vymGroupIndex >= VymConfigRegistry.SimpleGroups.Count) _vymGroupIndex = 0;
                for (int i = 0; i < VymConfigRegistry.SimpleGroups.Count; i++)
                {
                    VymSimpleArrayDescriptor desc = VymConfigRegistry.SimpleGroups[i];
                    bool sel = i == _vymGroupIndex;
                    if (sel) selectedGroupKey = desc.Key;
                    if (GUILayout.Button(desc.Key, sel ? _styles.PrimaryButtonStyle : _styles.SmallButtonStyle, GUILayout.ExpandWidth(true)))
                    {
                        _vymGroupIndex = i;
                        selectedGroupKey = desc.Key;
                    }
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(4f);
            GUILayout.Label(Localization.T("field_vym_group") + " " + selectedGroupKey, _styles.BoldLabelStyle, UIStyles.EmptyOptions);

            if (!_vymUseSimpleGroup)
            {
                GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                GUILayout.Label(Localization.T("field_vym_val1"), _styles.LabelStyle, GUILayout.Width(160f));
                _vymValue1 = GUILayout.TextField(_vymValue1, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                GUILayout.Label(Localization.T("field_vym_val2"), _styles.LabelStyle, GUILayout.Width(160f));
                _vymValue2 = GUILayout.TextField(_vymValue2, _styles.TextFieldStyle, GUILayout.ExpandWidth(true));
                GUILayout.EndHorizontal();
            }

            GUILayout.Label(Localization.T("field_phrases"), _styles.LabelStyle, UIStyles.EmptyOptions);
            _vymPhrases = GUILayout.TextArea(_vymPhrases, _styles.TextAreaStyle, GUILayout.Height(46f));

            string[] parsedPhrases = ParsePhrases(_vymPhrases);
            DrawDuplicatePhraseWarning(parsedPhrases);

            GUILayout.Space(4f);
            if (GUILayout.Button(Localization.T("btn_save_apply"), _styles.PrimaryButtonStyle, GUILayout.Height(30f)))
            {
                if (CompatHelpers.IsNullOrWhiteSpace(selectedGroupKey))
                {
                    _addError = Localization.T("err_vym_group_required");
                }
                else if (parsedPhrases.Length == 0)
                {
                    _addError = Localization.T("err_phrases_required");
                }
                else
                {
                    bool saved;
                    if (!_vymUseSimpleGroup)
                    {
                        VymVoiceInfo info = new VymVoiceInfo(
                            _vymValue1 != null ? _vymValue1.Trim() : string.Empty,
                            CompatHelpers.IsNullOrWhiteSpace(_vymValue2) ? null : _vymValue2.Trim(),
                            parsedPhrases);
                        saved = _configStore.AddVymVoiceCommand(selectedGroupKey, info);
                    }
                    else
                    {
                        saved = _configStore.AddVymSimplePhrases(selectedGroupKey, parsedPhrases);
                    }

                    if (saved)
                    {
                        _vymPhrases = string.Empty;
                        NotifyAddSuccess();
                    }
                    else
                    {
                        _addError = Localization.TF("warn_duplicate_phrases", string.Join(", ", parsedPhrases));
                    }
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawDuplicatePhraseWarning(string[] phrases)
        {
            if (_registry == null || phrases == null || phrases.Length == 0) return;

            List<string> dupes = null;
            for (int i = 0; i < phrases.Length; i++)
            {
                VoiceCommandItem existing;
                if (_registry.ActivePhraseMap.TryGetValue(phrases[i], out existing) && existing != null)
                {
                    if (dupes == null) dupes = new List<string>();
                    dupes.Add("\"" + phrases[i] + "\" (" + existing.DisplayName + ")");
                }
            }

            if (dupes != null && dupes.Count > 0)
            {
                GUILayout.Label(
                    Localization.TF("warn_duplicate_phrases", string.Join(", ", dupes.ToArray())),
                    _styles.WarningBannerStyle,
                    UIStyles.EmptyOptions);
            }
        }

        private void NotifyAddSuccess()
        {
            _addError = string.Empty;
            _addSuccess = Localization.T("save_success");
            _addSuccessExpireTime = Time.realtimeSinceStartup + 3f;
            ShowToast(_addSuccess);
        }

        // =====================================================================
        // Tab 3: ShapeKey Status & Tools
        // =====================================================================

        private void DrawToolsTab()
        {
            _toolsScroll = GUILayout.BeginScrollView(_toolsScroll, GUILayout.ExpandHeight(true));

            DrawShapeKeyEngineSection();
            DrawRecognitionHistorySection();
            DrawDuplicateConflictsSection();
            DrawConfigToolsSection();

            GUILayout.EndScrollView();
        }

        private void DrawShapeKeyEngineSection()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("sk_engine_title"), _styles.SectionTitleStyle, UIStyles.EmptyOptions);
            GUILayout.Space(8f);
            bool skm = _shapeKeyManager != null && _shapeKeyManager.ShapekeyMasterDetected;
            _styles.DrawBadge(
                skm ? Localization.T("skm_detected") : Localization.T("skm_standalone"),
                skm ? _styles.BadgeGreenStyle : _styles.BadgeBlueStyle);
            GUILayout.FlexibleSpace();

            if (_shapeKeyManager != null && GUILayout.Button(Localization.T("btn_release_all_sk"), _styles.DangerButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _shapeKeyManager.ReleaseAllOverrides();
            }
            GUILayout.EndHorizontal();

            if (_settings != null && _shapeKeyManager != null)
            {
                bool hzChanged;
                float hz = _styles.DrawFloatSliderWithInput(
                    "sk_body_hz",
                    Localization.T("sk_body_hz"),
                    _settings.ShapeKeyBodyAnimHz.Value,
                    5f,
                    120f,
                    5f,
                    out hzChanged,
                    185f);
                if (hzChanged)
                {
                    _settings.ShapeKeyBodyAnimHz.Value = hz;
                    _shapeKeyManager.BodyAnimationUpdateInterval = _settings.GetBodyAnimationUpdateInterval();
                }

                bool resetOnScene = GUILayout.Toggle(
                    _settings.ResetShapeKeysOnSceneChange.Value,
                    " " + Localization.T("sk_reset_on_scene"),
                    _styles.ToggleStyle,
                    UIStyles.EmptyOptions);
                if (resetOnScene != _settings.ResetShapeKeysOnSceneChange.Value)
                {
                    _settings.ResetShapeKeysOnSceneChange.Value = resetOnScene;
                    _shapeKeyManager.ResetOverridesOnSceneChange = resetOnScene;
                    if (_settings.ConfigFile != null) _settings.ConfigFile.Save();
                }
            }

            GUILayout.Space(4f);

            List<ShapeKeyOverride> overrides = _shapeKeyManager != null
                ? _shapeKeyManager.GetActiveOverridesSnapshot()
                : new List<ShapeKeyOverride>();

            if (overrides.Count == 0)
            {
                GUILayout.Label(Localization.T("sk_active_none"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else
            {
                for (int i = 0; i < overrides.Count; i++)
                {
                    ShapeKeyOverride ov = overrides[i];
                    GUILayout.BeginHorizontal(_styles.CardStyle, UIStyles.EmptyOptions);

                    string title = ov.KeyName;
                    if (!CompatHelpers.IsNullOrWhiteSpace(ov.SlotFilter))
                    {
                        title += " [" + ov.SlotFilter + "]";
                    }
                    GUILayout.Label(title, _styles.BoldLabelStyle, GUILayout.Width(190f));

                    string modeText;
                    GUIStyle modeStyle;
                    if (ov.Mode == ShapeKeyOverrideMode.Animating)
                    {
                        modeText = ov.IsPaused ? Localization.T("sk_mode_paused") : Localization.T("sk_mode_anim");
                        modeStyle = ov.IsPaused ? _styles.BadgeAmberStyle : _styles.BadgeGreenStyle;
                    }
                    else
                    {
                        modeText = Localization.T("sk_mode_static");
                        modeStyle = _styles.BadgeBlueStyle;
                    }
                    _styles.DrawBadge(modeText, modeStyle);

                    string barOverlay = ov.CurrentValue.ToString("0.00", CultureInfo.InvariantCulture);
                    if (ov.Mode == ShapeKeyOverrideMode.Animating)
                    {
                        barOverlay += " (" + ov.MinValue.ToString("0.##", CultureInfo.InvariantCulture) +
                                      "-" + ov.MaxValue.ToString("0.##", CultureInfo.InvariantCulture) +
                                      " @" + ov.Speed.ToString("0.##", CultureInfo.InvariantCulture) + ")";
                    }
                    float norm = ov.MaxValue > 1.05f ? (ov.CurrentValue / Mathf.Max(1f, ov.MaxValue)) : ov.CurrentValue;
                    _styles.DrawProgressBar(norm, barOverlay, 18f);

                    if (ov.Mode == ShapeKeyOverrideMode.Animating)
                    {
                        string pauseLabel = ov.IsPaused ? Localization.T("btn_resume") : Localization.T("btn_pause");
                        if (GUILayout.Button(pauseLabel, _styles.SmallButtonStyle, GUILayout.Width(52f)))
                        {
                            _shapeKeyManager.TogglePauseAnimation(ov.KeyName);
                        }
                        if (GUILayout.Button(Localization.T("btn_stop"), _styles.WarningButtonStyle, GUILayout.Width(52f)))
                        {
                            _shapeKeyManager.StopAnimation(ov.KeyName);
                        }
                    }

                    if (GUILayout.Button(Localization.T("btn_release"), _styles.DangerButtonStyle, GUILayout.Width(52f)))
                    {
                        _shapeKeyManager.ReleaseOverride(ov.KeyName);
                    }

                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawRecognitionHistorySection()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);

            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("history_title"), _styles.SectionTitleStyle, UIStyles.EmptyOptions);
            GUILayout.FlexibleSpace();
            if (_speechEngine != null && GUILayout.Button(Localization.T("btn_clear"), _styles.SmallButtonStyle, GUILayout.ExpandWidth(false)))
            {
                _speechEngine.ClearHistory();
            }
            GUILayout.EndHorizontal();

            List<RecognizedPhraseRecord> history = _speechEngine != null
                ? _speechEngine.RecentRecognitions
                : new List<RecognizedPhraseRecord>();

            if (history.Count == 0)
            {
                GUILayout.Label(Localization.T("history_empty"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else
            {
                for (int i = 0; i < history.Count; i++)
                {
                    RecognizedPhraseRecord rec = history[i];
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                    GUILayout.Label(rec.Timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture), _styles.SmallLabelStyle, GUILayout.Width(62f));
                    GUILayout.Label("\"" + rec.Phrase + "\"", _styles.BoldLabelStyle, GUILayout.Width(180f));
                    _styles.DrawBadge(rec.Confidence.ToString(), _styles.BadgeGrayStyle);
                    _styles.DrawBadge(
                        rec.Executed ? ("✓ " + rec.CommandDisplayName) : "✗",
                        rec.Executed ? _styles.BadgeGreenStyle : _styles.BadgeRedStyle);
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawDuplicateConflictsSection()
        {
            List<string> conflicts = _registry != null ? _registry.DuplicateConflicts : new List<string>();

            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);
            GUILayout.Label(Localization.TF("conflicts_title", conflicts.Count), _styles.SectionTitleStyle, UIStyles.EmptyOptions);

            if (conflicts.Count == 0)
            {
                GUILayout.Label(Localization.T("conflicts_none"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
            }
            else
            {
                int limit = Math.Min(conflicts.Count, 30);
                for (int i = 0; i < limit; i++)
                {
                    GUILayout.Label("• " + conflicts[i], _styles.WrappedLabelStyle, UIStyles.EmptyOptions);
                }
                if (conflicts.Count > limit)
                {
                    GUILayout.Label("... +" + (conflicts.Count - limit), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawConfigToolsSection()
        {
            GUILayout.BeginVertical(_styles.SubPanelStyle, UIStyles.EmptyOptions);
            GUILayout.Label(Localization.T("config_tools_title"), _styles.SectionTitleStyle, UIStyles.EmptyOptions);

            if (_configStore != null)
            {
                GUILayout.Label(Localization.TF("config_dir_label", _configStore.ConfigDirectory), _styles.SmallLabelStyle, UIStyles.EmptyOptions);

                string legacyDir;
                bool hasLegacy = _configStore.CanImportLegacyConfig(out legacyDir);
                if (hasLegacy)
                {
                    GUILayout.Label(Localization.TF("legacy_found", legacyDir), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
                    GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
                    _legacyOverwrite = GUILayout.Toggle(_legacyOverwrite, " " + Localization.T("legacy_overwrite"), _styles.ToggleStyle, GUILayout.ExpandWidth(false));
                    GUILayout.Space(8f);
                    if (GUILayout.Button(Localization.T("btn_import_legacy"), _styles.WarningButtonStyle, GUILayout.ExpandWidth(false)))
                    {
                        LegacyImportResult res = _configStore.ImportLegacyConfig(_settings, _legacyOverwrite);
                        _legacyImportWasSuccess = res.Success;
                        if (res.Success)
                        {
                            _legacyImportStatus = Localization.TF(
                                "import_success_fmt",
                                res.ImportedSettingsCount,
                                res.ImportedShortcutsCount,
                                res.ImportedVoiceConfig,
                                res.ImportedVymConfig);
                            ShowToast(_legacyImportStatus);
                        }
                        else
                        {
                            _legacyImportStatus = Localization.TF("import_failed_fmt", res.ErrorMessage);
                        }
                    }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.Label(Localization.T("legacy_not_found"), _styles.MutedLabelStyle, UIStyles.EmptyOptions);
                }

                if (!string.IsNullOrEmpty(_legacyImportStatus))
                {
                    GUILayout.Label(
                        _legacyImportStatus,
                        _legacyImportWasSuccess ? _styles.SuccessBannerStyle : _styles.ErrorBannerStyle,
                        UIStyles.EmptyOptions);
                }
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal(UIStyles.EmptyOptions);
            if (GUILayout.Button(Localization.T("btn_reload_all"), _styles.PrimaryButtonStyle, GUILayout.ExpandWidth(false)))
            {
                if (_onReloadAll != null) _onReloadAll();
            }

            bool numpadOpen = _isNumpadVisible != null && _isNumpadVisible();
            string numpadLabel = numpadOpen ? Localization.T("btn_toggle_numpad_close") : Localization.T("btn_toggle_numpad_open");
            if (GUILayout.Button(numpadLabel, _styles.ButtonStyle, GUILayout.ExpandWidth(false)))
            {
                if (_onToggleNumpad != null) _onToggleNumpad();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
        }

        // =====================================================================
        // Helpers
        // =====================================================================

        private void CycleConfidence()
        {
            if (_settings == null) return;
            SpeechConfidenceOption current = _settings.SpeechConfidence.Value;
            SpeechConfidenceOption next;
            if (current == SpeechConfidenceOption.Low) next = SpeechConfidenceOption.Medium;
            else if (current == SpeechConfidenceOption.Medium) next = SpeechConfidenceOption.High;
            else next = SpeechConfidenceOption.Low;

            _settings.SpeechConfidence.Value = next;
            if (_settings.ConfigFile != null) _settings.ConfigFile.Save();
            if (_onReloadAll != null) _onReloadAll();
        }

        private void ClearActivePreview()
        {
            if (_previewActive && _shapeKeyManager != null)
            {
                _shapeKeyManager.ClearPreview();
            }
            _previewActive = false;
        }

        private static string[] ParsePhrases(string raw)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(raw)) return new string[0];
            string[] split = raw.Split(PhraseSeparators, StringSplitOptions.RemoveEmptyEntries);
            return CompatHelpers.CleanPhrases(split);
        }

        private static string GetMaidDisplayName(Maid maid, int fallbackIndex)
        {
            try
            {
                if (maid != null && maid.status != null)
                {
                    if (!CompatHelpers.IsNullOrWhiteSpace(maid.status.fullNameJpStyle))
                    {
                        return maid.status.fullNameJpStyle;
                    }
                    if (!CompatHelpers.IsNullOrWhiteSpace(maid.status.firstName))
                    {
                        return maid.status.firstName;
                    }
                }
            }
            catch
            {
                // Ignore
            }
            return "Maid #" + (fallbackIndex + 1);
        }

        private static string EscapeRichText(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Replace("<", "\u2039").Replace(">", "\u203A");
        }
    }
}
