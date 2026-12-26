using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.UI
{
    /// <summary>
    /// Leak-free, null-safe GearMenu integration compatible with other CM3D2/COM3D2 GearMenu plugins.
    /// Zero UnityInjector dependencies. Caches Texture2D with HideFlags.HideAndDontSave and reuses Materials.
    /// </summary>
    public static class GearMenuButtons
    {
        private const string RepositionName = "CM3D2.GearMenu.Buttons";
        private const string RepositionVersion = RepositionName + " 0.0.2.1";

        private static readonly FieldInfo SpriteExplanationField =
            typeof(SystemShortcut).GetField("m_spriteExplanation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly FieldInfo LabelExplanationField =
            typeof(SystemShortcut).GetField("m_labelExplanation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly Dictionary<string, Texture2D> TextureCache =
            new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        private static readonly List<GameObject> OwnedButtons = new List<GameObject>();
        private static readonly Dictionary<GameObject, Material> OwnedMaterials = new Dictionary<GameObject, Material>();
        private static readonly Dictionary<GameObject, Texture2D> UncachedTextures = new Dictionary<GameObject, Texture2D>();

        private static byte[] _defaultIconPng;

        public static bool KeepExplanation { get; set; }

        public static string Name
        {
            get { return RepositionName; }
        }

        public static string Version
        {
            get { return RepositionVersion; }
        }

        public static readonly Color DefaultFrameColor = new Color(1f, 1f, 1f, 0f);

        public static bool IsReady
        {
            get { return GridUI != null && BaseSprite != null; }
        }

        public static SystemShortcut SysShortcut
        {
            get
            {
                try
                {
                    GameMain gm = GameMain.Instance;
                    return gm != null ? gm.SysShortcut : null;
                }
                catch
                {
                    return null;
                }
            }
        }

        public static GameObject Base
        {
            get
            {
                SystemShortcut sys = SysShortcut;
                if (sys == null || sys.gameObject == null) return null;
                Transform t = sys.gameObject.transform.Find("Base");
                return t != null ? t.gameObject : null;
            }
        }

        public static UISprite BaseSprite
        {
            get
            {
                GameObject baseObj = Base;
                return baseObj != null ? baseObj.GetComponent<UISprite>() : null;
            }
        }

        public static GameObject Grid
        {
            get
            {
                GameObject baseObj = Base;
                if (baseObj == null) return null;
                Transform t = baseObj.transform.Find("Grid");
                return t != null ? t.gameObject : null;
            }
        }

        public static UIGrid GridUI
        {
            get
            {
                GameObject gridObj = Grid;
                return gridObj != null ? gridObj.GetComponent<UIGrid>() : null;
            }
        }

        public static UISprite SysShortcutExplanation
        {
            get
            {
                SystemShortcut sys = SysShortcut;
                if (sys == null || SpriteExplanationField == null) return null;
                try
                {
                    return SpriteExplanationField.GetValue(sys) as UISprite;
                }
                catch
                {
                    return null;
                }
            }
        }

        public static UILabel SysShortcutLabelExplanation
        {
            get
            {
                SystemShortcut sys = SysShortcut;
                if (sys == null || LabelExplanationField == null) return null;
                try
                {
                    return LabelExplanationField.GetValue(sys) as UILabel;
                }
                catch
                {
                    return null;
                }
            }
        }

        public static byte[] DefaultIconPng
        {
            get
            {
                if (_defaultIconPng == null)
                {
                    _defaultIconPng = Convert.FromBase64String(
                        "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAIAAAD8GO2jAAAAA3NCSVQICAjb4U/g" +
                        "AAAACXBIWXMAABYlAAAWJQFJUiTwAAAA/0lEQVRIie2WPYqFMBRGb35QiARM4QZS" +
                        "uAX3X7sDkWwgRYSQgJLEKfLGh6+bZywG/JrbnZPLJfChfd/hzuBb6QBA89i2zTln" +
                        "jFmWZV1XAPjrZgghAKjrum1bIUTTNFVVvQXOOaXUNE0xxhDC9++llBDS972U8iTQ" +
                        "Ws/zPAyDlPJreo5SahxHzrkQAo4baK0B4Dr9gGTgW4Ax5pxfp+dwzjH+JefhvaeU" +
                        "lhJQSr33J0GMsRT9A3j7P3gEj+ARPIJHUFBACCnLPYAvAWPsSpn4SAiBMXYSpJSs" +
                        "taUE1tqU0knQdR0AKKWu0zMkAwEA5QZnjClevHIvegnuq47o37frH81sg91rI7H3" +
                        "AAAAAElFTkSuQmCC");
                }
                return _defaultIconPng;
            }
        }

        public static Texture2D GetOrCreateCachedTexture(string cacheKey, byte[] pngData)
        {
            byte[] effectiveBytes = (pngData != null && pngData.Length > 0) ? pngData : DefaultIconPng;
            string effectiveKey = !CompatHelpers.IsNullOrWhiteSpace(cacheKey) ? cacheKey.Trim() : null;

            if (effectiveKey != null)
            {
                Texture2D existing;
                if (TextureCache.TryGetValue(effectiveKey, out existing) && existing != null)
                {
                    return existing;
                }
            }

            Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.LoadImage(effectiveBytes);

            if (effectiveKey != null)
            {
                TextureCache[effectiveKey] = tex;
            }

            return tex;
        }

        public static GameObject Add(
            string name,
            string label,
            byte[] pngData,
            Action<GameObject> action,
            string textureCacheKey = null)
        {
            if (action == null) return null;

            GameObject gridObj = Grid;
            if (gridObj == null) return null;

            if (!string.IsNullOrEmpty(name) && Contains(name))
            {
                Remove(name);
            }

            GameObject template = UTY.GetChildObject(gridObj, "Config", true);
            if (template == null) return null;

            GameObject goButton = null;
            try
            {
                goButton = NGUITools.AddChild(gridObj, template);
                if (goButton == null) return null;

                if (!string.IsNullOrEmpty(name))
                {
                    goButton.name = name;
                }

                UIButton uiButton = goButton.GetComponent<UIButton>();
                if (uiButton != null)
                {
                    GameObject captured = goButton;
                    EventDelegate.Set(uiButton.onClick, () => action(captured));
                }

                UIEventTrigger trigger = goButton.GetComponent<UIEventTrigger>();
                if (trigger != null)
                {
                    EventDelegate.Add(trigger.onHoverOut, () => VisibleExplanation(null, false));
                    EventDelegate.Add(trigger.onDragStart, () => VisibleExplanation(null, false));
                }
                SetText(goButton, label);

                UISprite existingSprite = goButton.GetComponent<UISprite>();
                if (existingSprite != null)
                {
                    existingSprite.type = UIBasicSprite.Type.Filled;
                    existingSprite.fillAmount = 0.0f;
                }

                UITexture ut = NGUITools.AddWidget<UITexture>(goButton);
                if (ut != null)
                {
                    Material mat = new Material(ut.shader);
                    mat.hideFlags = HideFlags.HideAndDontSave;
                    ut.material = mat;
                    OwnedMaterials[goButton] = mat;

                    ApplyTextureToWidget(goButton, ut, pngData, textureCacheKey);
                }

                OwnedButtons.Add(goButton);
                Reposition();
                return goButton;
            }
            catch
            {
                if (goButton != null)
                {
                    CleanupButtonResources(goButton);
                    NGUITools.Destroy(goButton);
                }
                return null;
            }
        }

        public static void Remove(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            Remove(Find(name));
        }

        public static void Remove(GameObject go)
        {
            if (go == null) return;

            OwnedButtons.Remove(go);
            CleanupButtonResources(go);

            try
            {
                NGUITools.Destroy(go);
            }
            catch
            {
                // Ignore if already destroyed during scene teardown
            }

            Reposition();
        }

        public static void RemoveAllOwned()
        {
            for (int i = OwnedButtons.Count - 1; i >= 0; i--)
            {
                GameObject go = OwnedButtons[i];
                CleanupButtonResources(go);
                if (go != null)
                {
                    try
                    {
                        NGUITools.Destroy(go);
                    }
                    catch
                    {
                        // Ignore
                    }
                }
            }
            OwnedButtons.Clear();
            OwnedMaterials.Clear();
            UncachedTextures.Clear();

            Reposition();
        }

        public static void ClearTextureCache()
        {
            foreach (KeyValuePair<string, Texture2D> kv in TextureCache)
            {
                if (kv.Value != null)
                {
                    UnityEngine.Object.Destroy(kv.Value);
                }
            }
            TextureCache.Clear();
        }

        public static bool Contains(string name)
        {
            return Find(name) != null;
        }

        public static bool Contains(GameObject go)
        {
            return go != null && Contains(go.name);
        }

        public static void SetTexture(GameObject go, byte[] pngData, string textureCacheKey = null)
        {
            if (go == null) return;
            UITexture ut = go.GetComponentInChildren<UITexture>();
            if (ut == null) return;

            ApplyTextureToWidget(go, ut, pngData, textureCacheKey);
        }

        public static void SetText(string name, string label)
        {
            SetText(Find(name), label);
        }

        public static void SetText(GameObject go, string label)
        {
            if (go == null) return;

            UIEventTrigger trigger = go.GetComponent<UIEventTrigger>();
            if (trigger != null)
            {
                trigger.onHoverOver.Clear();
                string capturedLabel = label;
                EventDelegate.Add(trigger.onHoverOver, () => VisibleExplanation(capturedLabel, capturedLabel != null));
            }

            UIButton button = go.GetComponent<UIButton>();
            if (button != null && button.state == UIButtonColor.State.Hover)
            {
                VisibleExplanation(label, label != null);
            }
            else if (KeepExplanation)
            {
                if (label == null)
                {
                    VisibleExplanation(null, false);
                }
                else if (label.Contains("\n"))
                {
                    VisibleExplanation(label, true);
                }
                else
                {
                    VisibleExplanation(label, true);
                    VisibleExplanation(label, false);
                }
            }
        }

        public static void SetFrameColor(GameObject go, Color color)
        {
            if (go == null) return;
            UITexture uiTexture = go.GetComponentInChildren<UITexture>();
            if (uiTexture == null) return;
            Texture2D tex = uiTexture.mainTexture as Texture2D;
            if (tex == null) return;

            try
            {
                for (int x = 1; x < tex.width - 1; x++)
                {
                    tex.SetPixel(x, 0, color);
                    tex.SetPixel(x, tex.height - 1, color);
                }
                for (int y = 1; y < tex.height - 1; y++)
                {
                    tex.SetPixel(0, y, color);
                    tex.SetPixel(tex.width - 1, y, color);
                }
                tex.Apply();
            }
            catch
            {
                // Non-readable textures are ignored safely
            }
        }

        public static void VisibleExplanation(string text, bool visible)
        {
            UISprite spriteExplanation = SysShortcutExplanation;
            UILabel labelExplanation = SysShortcutLabelExplanation;
            GameObject baseObj = Base;
            UISprite baseSprite = BaseSprite;

            if (visible)
            {
                if (labelExplanation != null)
                {
                    labelExplanation.alignment = NGUIText.Alignment.Left;
                    labelExplanation.text = text;
                    labelExplanation.width = 0;
                    labelExplanation.height = 0;
                    labelExplanation.spacingY = (text != null && text.Contains("\n")) ? 4 : 0;
                    labelExplanation.MakePixelPerfect();

                    if (spriteExplanation != null)
                    {
                        spriteExplanation.width = labelExplanation.width + 15;
                        spriteExplanation.height = labelExplanation.height + 15;
                        if (baseObj != null && baseSprite != null)
                        {
                            Vector3 v = spriteExplanation.gameObject.transform.localPosition;
                            v.y = baseObj.transform.localPosition.y - baseSprite.height - spriteExplanation.height * 0.5f - 10f;
                            spriteExplanation.gameObject.transform.localPosition = v;
                        }
                    }
                }

                if (spriteExplanation != null)
                {
                    spriteExplanation.gameObject.SetActive(true);
                }
            }
            else
            {
                if (labelExplanation != null)
                {
                    if (KeepExplanation && labelExplanation.text != null && labelExplanation.text.Contains("\n"))
                    {
                        return;
                    }

                    labelExplanation.text = null;
                    labelExplanation.spacingY = 0;
                    labelExplanation.MakePixelPerfect();
                }

                if (spriteExplanation != null)
                {
                    spriteExplanation.height = 33;
                    if (baseObj != null && baseSprite != null)
                    {
                        Vector3 v = spriteExplanation.gameObject.transform.localPosition;
                        v.y = baseObj.transform.localPosition.y - baseSprite.height - spriteExplanation.height * 0.5f - 10f;
                        spriteExplanation.gameObject.transform.localPosition = v;
                    }
                    spriteExplanation.gameObject.SetActive(false);
                }
            }
        }

        private static void ApplyTextureToWidget(GameObject go, UITexture ut, byte[] pngData, string textureCacheKey)
        {
            Texture2D prevUncached;
            if (UncachedTextures.TryGetValue(go, out prevUncached))
            {
                UncachedTextures.Remove(go);
                if (prevUncached != null)
                {
                    UnityEngine.Object.Destroy(prevUncached);
                }
            }

            Texture2D tex = GetOrCreateCachedTexture(textureCacheKey, pngData);
            if (CompatHelpers.IsNullOrWhiteSpace(textureCacheKey) && tex != null)
            {
                UncachedTextures[go] = tex;
            }

            Material mat;
            if (!OwnedMaterials.TryGetValue(go, out mat) || mat == null)
            {
                mat = new Material(ut.shader);
                mat.hideFlags = HideFlags.HideAndDontSave;
                OwnedMaterials[go] = mat;
                ut.material = mat;
            }

            mat.mainTexture = tex;
            ut.mainTexture = tex;
            ut.MakePixelPerfect();
        }

        private static void CleanupButtonResources(GameObject go)
        {
            if (go == null) return;

            Material mat;
            if (OwnedMaterials.TryGetValue(go, out mat))
            {
                OwnedMaterials.Remove(go);
                if (mat != null)
                {
                    UnityEngine.Object.Destroy(mat);
                }
            }

            Texture2D uncached;
            if (UncachedTextures.TryGetValue(go, out uncached))
            {
                UncachedTextures.Remove(go);
                if (uncached != null)
                {
                    UnityEngine.Object.Destroy(uncached);
                }
            }
        }

        private static GameObject Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            UIGrid gridUi = GridUI;
            if (gridUi == null) return null;

            List<Transform> children = gridUi.GetChildList();
            if (children == null) return null;

            for (int i = 0; i < children.Count; i++)
            {
                Transform t = children[i];
                if (t != null && t.gameObject != null && t.gameObject.name == name)
                {
                    return t.gameObject;
                }
            }
            return null;
        }

        private static void Reposition()
        {
            UIGrid gridUi = GridUI;
            if (gridUi == null) return;

            try
            {
                SetAndCallOnReposition(gridUi);
                gridUi.repositionNow = true;
            }
            catch
            {
                // Ignore transient NGUI errors during scene transition
            }
        }

        private static void SetAndCallOnReposition(UIGrid uiGrid)
        {
            string targetVersion = GetOnRepositionVersion(uiGrid);
            if (targetVersion == null) return;

            if (targetVersion == string.Empty || string.Compare(targetVersion, Version, StringComparison.Ordinal) < 0)
            {
                uiGrid.onReposition = (new OnRepositionHandler(Version)).OnReposition;
            }

            if (uiGrid.onReposition != null)
            {
                object target = uiGrid.onReposition.Target;
                if (target != null)
                {
                    MethodInfo mi = target.GetType().GetMethod("PreOnReposition");
                    if (mi != null)
                    {
                        mi.Invoke(target, new object[0]);
                    }
                }
            }
        }

        private static string GetOnRepositionVersion(UIGrid uiGrid)
        {
            if (uiGrid.onReposition == null) return string.Empty;

            object target = uiGrid.onReposition.Target;
            if (target == null) return null;

            Type type = target.GetType();
            FieldInfo fi = type.GetField("Version", BindingFlags.Instance | BindingFlags.Public);
            if (fi == null) return null;

            string targetVersion = fi.GetValue(target) as string;
            if (targetVersion == null || !targetVersion.StartsWith(Name, StringComparison.Ordinal))
            {
                return null;
            }

            return targetVersion;
        }

        private sealed class OnRepositionHandler
        {
            public string Version;

            private static readonly string[] OnlineButtonNames =
            {
                "Config", "Ss", "SsUi", "Shop", "ToTitle", "Info", "Exit"
            };

            private static readonly string[] OfflineButtonNames =
            {
                "Config", "Ss", "SsUi", "ToTitle", "Info", "Exit"
            };

            public OnRepositionHandler(string version)
            {
                Version = version;
            }

            public void OnReposition()
            {
            }

            public void PreOnReposition()
            {
                UIGrid g = GridUI;
                UISprite b = BaseSprite;
                GameObject baseObj = Base;
                GameObject gridObj = Grid;
                if (g == null || b == null || baseObj == null || gridObj == null) return;

                float ratio = 3.0f / 4.0f;
                float pixelSizeAdjustment = UIRoot.GetPixelSizeAdjustment(baseObj);
                if (pixelSizeAdjustment <= 0.0001f) pixelSizeAdjustment = 1f;

                g.cellHeight = g.cellWidth;
                g.arrangement = UIGrid.Arrangement.CellSnap;
                g.sorting = UIGrid.Sorting.None;
                g.pivot = UIWidget.Pivot.TopRight;

                int computedMaxPerLine = (int)(Screen.width / (g.cellWidth / pixelSizeAdjustment) * ratio);
                g.maxPerLine = Math.Max(1, computedMaxPerLine);

                List<Transform> children = g.GetChildList();
                int itemCount = children.Count;
                int spriteItemX = Math.Min(g.maxPerLine, Math.Max(1, itemCount));
                int spriteItemY = Math.Max(1, (Math.Max(1, itemCount) - 1) / g.maxPerLine + 1);
                int spriteWidthMargin = (int)(g.cellWidth * 3f / 2f + 8f);
                int spriteHeightMargin = (int)(g.cellHeight / 2f);
                float pivotOffsetY = spriteHeightMargin * 1.5f + 1f;

                b.pivot = UIWidget.Pivot.TopRight;
                b.width = (int)(spriteWidthMargin + g.cellWidth * spriteItemX);
                b.height = (int)(spriteHeightMargin + g.cellHeight * spriteItemY + 2f);

                baseObj.transform.localPosition = new Vector3(946.0f, 502.0f + pivotOffsetY, 0.0f);
                gridObj.transform.localPosition = new Vector3(
                    -2.0f + (-spriteItemX - 1 + spriteItemY - 1) * g.cellWidth,
                    -1.0f - pivotOffsetY,
                    0f);

                bool netUse = false;
                try
                {
                    if (GameMain.Instance != null && GameMain.Instance.CMSystem != null)
                    {
                        netUse = GameMain.Instance.CMSystem.NetUse;
                    }
                }
                catch
                {
                    netUse = false;
                }

                string[] specialNames = netUse ? OnlineButtonNames : OfflineButtonNames;
                int a = 0;
                for (int idx = 0; idx < children.Count; idx++)
                {
                    Transform child = children[idx];
                    if (child == null || child.gameObject == null) continue;

                    int i = a++;
                    int si = Array.IndexOf(specialNames, child.gameObject.name);
                    if (si >= 0) i = si;

                    float x = (-i % g.maxPerLine + spriteItemX - 1) * g.cellWidth;
                    float y = (i / g.maxPerLine) * g.cellHeight;
                    child.localPosition = new Vector3(x, -y, 0f);
                }

                UISprite sse = SysShortcutExplanation;
                if (sse != null)
                {
                    Vector3 v = sse.gameObject.transform.localPosition;
                    v.y = baseObj.transform.localPosition.y - b.height - sse.height;
                    sse.gameObject.transform.localPosition = v;
                }
            }
        }
    }

    /// <summary>
    /// High-level controller owning all VoiceShortcutManagerRE GearMenu buttons
    /// (Manager UI toggle, Mic toggle, Numpad toggle, and per-scene custom shortcuts).
    /// </summary>
    public sealed class GearMenuController : IDisposable
    {
        private const string ButtonNameManager = "VSMRE_ManagerUI";
        private const string ButtonNameMic = "VSMRE_Mic";
        private const string ButtonNameNumpad = "VSMRE_Keyboard";
        private const string ShortcutPrefix = "VSMRE_SC_";

        private readonly ManualLogSource _logger;
        private readonly PluginSettings _settings;
        private readonly ConfigStore _configStore;
        private readonly Action _onToggleManagerUI;
        private readonly Action _onToggleMic;
        private readonly Action _onToggleNumpad;
        private readonly Action<ShortcutEntry> _onExecuteShortcut;

        private GameObject _managerButton;
        private GameObject _micButton;
        private GameObject _numpadButton;
        private readonly List<GameObject> _shortcutButtons = new List<GameObject>();
        private bool _disposed;

        public GearMenuController(
            ManualLogSource logger,
            PluginSettings settings,
            ConfigStore configStore,
            Action onToggleManagerUI,
            Action onToggleMic,
            Action onToggleNumpad,
            Action<ShortcutEntry> onExecuteShortcut)
        {
            _logger = logger;
            _settings = settings;
            _configStore = configStore;
            _onToggleManagerUI = onToggleManagerUI;
            _onToggleMic = onToggleMic;
            _onToggleNumpad = onToggleNumpad;
            _onExecuteShortcut = onExecuteShortcut;
        }

        public void EnsureBaseButtons()
        {
            if (_disposed || !_settings.GearMenuEnabled.Value || !GearMenuButtons.IsReady)
            {
                return;
            }

            if (_managerButton == null)
            {
                byte[] icon = _configStore.GetIconBytes("ManagerUI") ?? _configStore.GetIconBytes("ShapeAnimetor");
                _managerButton = GearMenuButtons.Add(
                    ButtonNameManager,
                    Localization.T("gear_manager_tooltip"),
                    icon,
                    go => { if (_onToggleManagerUI != null) _onToggleManagerUI(); },
                    "ManagerUI");
            }

            if (_settings.KeyboardEnabled.Value && _numpadButton == null)
            {
                byte[] icon = _configStore.GetIconBytes("Keyboard");
                _numpadButton = GearMenuButtons.Add(
                    ButtonNameNumpad,
                    _settings.KeyboardLabelOff.Value,
                    icon,
                    go => { if (_onToggleNumpad != null) _onToggleNumpad(); },
                    "Keyboard");
            }
            else if (!_settings.KeyboardEnabled.Value && _numpadButton != null)
            {
                GearMenuButtons.Remove(_numpadButton);
                _numpadButton = null;
            }

            if (_settings.MicEnabled.Value && _micButton == null)
            {
                byte[] icon = _configStore.GetIconBytes("MicOFF");
                _micButton = GearMenuButtons.Add(
                    ButtonNameMic,
                    _settings.MicLabelOff.Value,
                    icon,
                    go => { if (_onToggleMic != null) _onToggleMic(); },
                    "MicOFF");
            }
            else if (!_settings.MicEnabled.Value && _micButton != null)
            {
                GearMenuButtons.Remove(_micButton);
                _micButton = null;
            }
        }

        public void RefreshForScene(SceneContext sceneContext)
        {
            if (_disposed) return;

            bool isYotogi = sceneContext != null && sceneContext.IsAnyYotogi;
            GearMenuButtons.KeepExplanation = isYotogi
                ? _settings.KeepExplanationYotogi.Value
                : _settings.KeepExplanation.Value;

            if (!isYotogi)
            {
                GearMenuButtons.VisibleExplanation(null, false);
            }

            if (!_settings.GearMenuEnabled.Value)
            {
                RemoveAll();
                return;
            }

            if (!GearMenuButtons.IsReady) return;

            EnsureBaseButtons();
            RebuildShortcutButtons(sceneContext);
        }

        public void UpdateMicState(bool isRunning, bool isSupported, int activePhraseCount, string extraTooltipLines = null)
        {
            if (_disposed || _micButton == null) return;

            string iconKey;
            string tooltip;

            if (!isSupported)
            {
                iconKey = "MicDisabled";
                tooltip = Localization.T("mic_unsupported");
            }
            else if (isRunning && activePhraseCount == 0)
            {
                iconKey = "MicDisabled";
                tooltip = _settings.MicLabelOn.Value + " (0)";
            }
            else if (isRunning)
            {
                iconKey = "MicON";
                tooltip = _settings.MicLabelOn.Value;
                if (!CompatHelpers.IsNullOrWhiteSpace(extraTooltipLines))
                {
                    tooltip = tooltip + "\n" + extraTooltipLines;
                }
            }
            else
            {
                iconKey = "MicOFF";
                tooltip = _settings.MicLabelOff.Value;
            }

            byte[] bytes = _configStore.GetIconBytes(iconKey);
            GearMenuButtons.SetTexture(_micButton, bytes, iconKey);
            GearMenuButtons.SetText(_micButton, tooltip);
        }

        public void UpdateNumpadState(bool isVisible)
        {
            if (_disposed || _numpadButton == null) return;
            GearMenuButtons.SetText(
                _numpadButton,
                isVisible ? _settings.KeyboardLabelOn.Value : _settings.KeyboardLabelOff.Value);
        }

        public void UpdateManagerTooltip()
        {
            if (_disposed || _managerButton == null) return;
            GearMenuButtons.SetText(_managerButton, Localization.T("gear_manager_tooltip"));
        }

        public void RebuildAll(
            SceneContext sceneContext,
            bool micRunning,
            bool micSupported,
            int activePhraseCount,
            bool numpadVisible,
            string micExtraTooltip = null)
        {
            if (_disposed) return;

            RemoveAll();
            if (!_settings.GearMenuEnabled.Value || !GearMenuButtons.IsReady) return;

            RefreshForScene(sceneContext);
            UpdateMicState(micRunning, micSupported, activePhraseCount, micExtraTooltip);
            UpdateNumpadState(numpadVisible);
            UpdateManagerTooltip();
        }

        public void RemoveAll()
        {
            RemoveShortcutButtons();

            if (_managerButton != null)
            {
                GearMenuButtons.Remove(_managerButton);
                _managerButton = null;
            }

            if (_micButton != null)
            {
                GearMenuButtons.Remove(_micButton);
                _micButton = null;
            }

            if (_numpadButton != null)
            {
                GearMenuButtons.Remove(_numpadButton);
                _numpadButton = null;
            }

            GearMenuButtons.RemoveAllOwned();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                RemoveAll();
                GearMenuButtons.ClearTextureCache();
            }
            catch (Exception ex)
            {
                if (_logger != null) _logger.LogDebug("GearMenuController.Dispose warning: " + ex.Message);
            }
        }

        private void RebuildShortcutButtons(SceneContext sceneContext)
        {
            RemoveShortcutButtons();

            if (_configStore == null ||
                _configStore.ShortcutsConfig == null ||
                _configStore.ShortcutsConfig.shortcuts == null)
            {
                return;
            }

            List<ShortcutEntry> list = _configStore.ShortcutsConfig.shortcuts;
            for (int i = 0; i < list.Count; i++)
            {
                ShortcutEntry entry = list[i];
                if (entry == null || CompatHelpers.IsNullOrWhiteSpace(entry.name)) continue;
                if (sceneContext != null && !sceneContext.IsShortcutValidForScene(entry)) continue;

                ShortcutEntry captured = entry;
                string btnName = ShortcutPrefix + i + "_" + entry.name.Trim();
                string label = !CompatHelpers.IsNullOrWhiteSpace(entry.label) ? entry.label : entry.name;
                byte[] iconBytes = _configStore.GetIconBytes(entry.name);
                string cacheKey = "SC_" + entry.name.Trim();

                GameObject btn = GearMenuButtons.Add(
                    btnName,
                    label,
                    iconBytes,
                    go => { if (_onExecuteShortcut != null) _onExecuteShortcut(captured); },
                    cacheKey);

                if (btn != null)
                {
                    _shortcutButtons.Add(btn);
                }
            }
        }

        private void RemoveShortcutButtons()
        {
            for (int i = _shortcutButtons.Count - 1; i >= 0; i--)
            {
                if (_shortcutButtons[i] != null)
                {
                    GearMenuButtons.Remove(_shortcutButtons[i]);
                }
            }
            _shortcutButtons.Clear();
        }
    }
}
