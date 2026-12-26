using System;
using System.Collections.Generic;
using System.Globalization;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.UI
{
    /// <summary>
    /// Scoped dark IMGUI theme, procedural texture manager (HideFlags.HideAndDontSave),
    /// HiDPI scaling helpers, and reusable composite widgets.
    /// IMPORTANT: Never construct GUIStyle/GUISkin outside OnGUI()! Always call EnsureInitialized() inside OnGUI().
    /// </summary>
    public sealed class UIStyles : IDisposable
    {
        public static readonly GUILayoutOption[] EmptyOptions = new GUILayoutOption[0];

        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly Dictionary<string, string> _floatInputBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private bool _initialized;
        private Texture2D _windowTex;
        private Texture2D _progressBgTex;
        private Texture2D _progressFillTex;

        public GUISkin Skin { get; private set; }

        public GUIStyle WindowStyle { get; private set; }
        public GUIStyle HeaderBarStyle { get; private set; }
        public GUIStyle CardStyle { get; private set; }
        public GUIStyle CardAltStyle { get; private set; }
        public GUIStyle SubPanelStyle { get; private set; }
        public GUIStyle ToolbarStyle { get; private set; }

        public GUIStyle TitleStyle { get; private set; }
        public GUIStyle SectionTitleStyle { get; private set; }
        public GUIStyle CategoryHeaderStyle { get; private set; }
        public GUIStyle LabelStyle { get; private set; }
        public GUIStyle BoldLabelStyle { get; private set; }
        public GUIStyle MutedLabelStyle { get; private set; }
        public GUIStyle WrappedLabelStyle { get; private set; }
        public GUIStyle SmallLabelStyle { get; private set; }

        public GUIStyle ButtonStyle { get; private set; }
        public GUIStyle PrimaryButtonStyle { get; private set; }
        public GUIStyle SuccessButtonStyle { get; private set; }
        public GUIStyle DangerButtonStyle { get; private set; }
        public GUIStyle WarningButtonStyle { get; private set; }
        public GUIStyle TabButtonStyle { get; private set; }
        public GUIStyle TabButtonActiveStyle { get; private set; }
        public GUIStyle PillButtonStyle { get; private set; }
        public GUIStyle PillButtonActiveStyle { get; private set; }
        public GUIStyle SmallButtonStyle { get; private set; }

        public GUIStyle BadgeGreenStyle { get; private set; }
        public GUIStyle BadgeAmberStyle { get; private set; }
        public GUIStyle BadgeGrayStyle { get; private set; }
        public GUIStyle BadgeBlueStyle { get; private set; }
        public GUIStyle BadgeRedStyle { get; private set; }
        public GUIStyle PhraseBadgeStyle { get; private set; }
        public GUIStyle PhraseConflictBadgeStyle { get; private set; }

        public GUIStyle TextFieldStyle { get; private set; }
        public GUIStyle TextAreaStyle { get; private set; }
        public GUIStyle ToggleStyle { get; private set; }
        public GUIStyle ToastBoxStyle { get; private set; }
        public GUIStyle ErrorBannerStyle { get; private set; }
        public GUIStyle SuccessBannerStyle { get; private set; }
        public GUIStyle WarningBannerStyle { get; private set; }

        public static readonly Color AccentBlue = new Color(0.23f, 0.51f, 0.96f, 1f);
        public static readonly Color StatusGreen = new Color(0.18f, 0.80f, 0.44f, 1f);
        public static readonly Color StatusAmber = new Color(0.96f, 0.65f, 0.14f, 1f);
        public static readonly Color StatusRed = new Color(0.92f, 0.30f, 0.30f, 1f);
        public static readonly Color StatusGray = new Color(0.56f, 0.62f, 0.72f, 1f);
        public static readonly Color TextPrimary = new Color(0.93f, 0.95f, 0.98f, 1f);
        public static readonly Color TextMuted = new Color(0.62f, 0.68f, 0.78f, 1f);

        /// <summary>
        /// Computes effective HiDPI scale factor. userScale &lt;= 0.01 uses automatic 1080p-based scaling.
        /// </summary>
        public static float GetEffectiveScale(float userScale)
        {
            if (userScale > 0.01f)
            {
                return Mathf.Clamp(userScale, 0.5f, 2.5f);
            }

            return Mathf.Clamp(Mathf.Max(Screen.height / 1080f, Screen.width / 1920f), 0.75f, 2.0f);
        }

        /// <summary>
        /// Converts raw Unity screen mouse position (bottom-left origin) into logical IMGUI coordinates (top-left origin, scaled).
        /// </summary>
        public static Vector2 GetLogicalMousePosition(float scale)
        {
            float safeScale = scale > 0.01f ? scale : 1f;
            Vector3 mp = Input.mousePosition;
            return new Vector2(mp.x / safeScale, (Screen.height - mp.y) / safeScale);
        }

        public static Vector2 GetLogicalScreenSize(float scale)
        {
            float safeScale = scale > 0.01f ? scale : 1f;
            return new Vector2(Screen.width / safeScale, Screen.height / safeScale);
        }

        public static Rect ClampWindowToScreen(Rect rect, float scale, float minVisible = 48f)
        {
            Vector2 screen = GetLogicalScreenSize(scale);
            float maxX = Mathf.Max(0f, screen.x - minVisible);
            float maxY = Mathf.Max(0f, screen.y - minVisible);
            float minX = -Mathf.Max(0f, rect.width - minVisible);

            rect.x = Mathf.Clamp(rect.x, minX, maxX);
            rect.y = Mathf.Clamp(rect.y, 0f, maxY);
            return rect;
        }

        /// <summary>
        /// Lazily builds all procedural textures, GUISkin, and GUIStyles.
        /// MUST ONLY be called from inside OnGUI().
        /// </summary>
        public void EnsureInitialized()
        {
            if (_initialized && _windowTex != null && Skin != null)
            {
                return;
            }

            DisposeTexturesOnly();
            _initialized = true;

            Skin = ScriptableObject.CreateInstance<GUISkin>();
            Skin.hideFlags = HideFlags.HideAndDontSave;

            // Core procedural textures (all HideAndDontSave so scene switches never wipe them)
            _windowTex = CreateBorderedTex(
                new Color(0.08f, 0.10f, 0.14f, 0.96f),
                new Color(0.20f, 0.27f, 0.38f, 1f));
            Texture2D headerTex = CreateSolidTex(new Color(0.06f, 0.08f, 0.12f, 0.98f));
            Texture2D cardTex = CreateBorderedTex(
                new Color(0.11f, 0.14f, 0.20f, 0.96f),
                new Color(0.18f, 0.23f, 0.32f, 0.90f));
            Texture2D cardAltTex = CreateBorderedTex(
                new Color(0.13f, 0.17f, 0.24f, 0.96f),
                new Color(0.22f, 0.30f, 0.42f, 0.95f));
            Texture2D subPanelTex = CreateBorderedTex(
                new Color(0.09f, 0.12f, 0.17f, 0.96f),
                new Color(0.17f, 0.22f, 0.31f, 0.85f));
            Texture2D toolbarTex = CreateSolidTex(new Color(0.10f, 0.13f, 0.19f, 0.95f));

            Texture2D btnNormal = CreateBorderedTex(
                new Color(0.17f, 0.21f, 0.29f, 1f),
                new Color(0.26f, 0.33f, 0.44f, 1f));
            Texture2D btnHover = CreateBorderedTex(
                new Color(0.22f, 0.28f, 0.38f, 1f),
                new Color(0.36f, 0.46f, 0.62f, 1f));
            Texture2D btnActive = CreateBorderedTex(
                new Color(0.14f, 0.18f, 0.25f, 1f),
                new Color(0.30f, 0.44f, 0.68f, 1f));

            Texture2D primaryNormal = CreateBorderedTex(
                new Color(0.18f, 0.42f, 0.82f, 1f),
                new Color(0.30f, 0.56f, 0.96f, 1f));
            Texture2D primaryHover = CreateBorderedTex(
                new Color(0.23f, 0.50f, 0.92f, 1f),
                new Color(0.45f, 0.68f, 1.00f, 1f));

            Texture2D successNormal = CreateBorderedTex(
                new Color(0.12f, 0.48f, 0.28f, 1f),
                new Color(0.20f, 0.68f, 0.40f, 1f));
            Texture2D successHover = CreateBorderedTex(
                new Color(0.16f, 0.58f, 0.34f, 1f),
                new Color(0.28f, 0.80f, 0.48f, 1f));

            Texture2D dangerNormal = CreateBorderedTex(
                new Color(0.56f, 0.17f, 0.19f, 1f),
                new Color(0.78f, 0.27f, 0.29f, 1f));
            Texture2D dangerHover = CreateBorderedTex(
                new Color(0.70f, 0.22f, 0.24f, 1f),
                new Color(0.92f, 0.35f, 0.37f, 1f));

            Texture2D warningNormal = CreateBorderedTex(
                new Color(0.58f, 0.38f, 0.08f, 1f),
                new Color(0.84f, 0.58f, 0.14f, 1f));
            Texture2D warningHover = CreateBorderedTex(
                new Color(0.70f, 0.47f, 0.11f, 1f),
                new Color(0.95f, 0.68f, 0.20f, 1f));

            Texture2D tabNormal = CreateSolidTex(new Color(0.11f, 0.14f, 0.20f, 1f));
            Texture2D tabHover = CreateSolidTex(new Color(0.16f, 0.21f, 0.29f, 1f));
            Texture2D tabActive = CreateBorderedTex(
                new Color(0.19f, 0.36f, 0.66f, 1f),
                new Color(0.35f, 0.58f, 0.96f, 1f));

            Texture2D pillNormal = CreateBorderedTex(
                new Color(0.14f, 0.18f, 0.25f, 1f),
                new Color(0.23f, 0.29f, 0.39f, 1f));
            Texture2D pillActive = CreateBorderedTex(
                new Color(0.20f, 0.43f, 0.78f, 1f),
                new Color(0.38f, 0.62f, 0.98f, 1f));

            Texture2D catHeaderTex = CreateBorderedTex(
                new Color(0.14f, 0.19f, 0.27f, 1f),
                new Color(0.24f, 0.33f, 0.47f, 1f));
            Texture2D catHeaderHover = CreateBorderedTex(
                new Color(0.18f, 0.24f, 0.34f, 1f),
                new Color(0.32f, 0.44f, 0.62f, 1f));

            Texture2D inputNormal = CreateBorderedTex(
                new Color(0.06f, 0.08f, 0.12f, 1f),
                new Color(0.24f, 0.31f, 0.42f, 1f));
            Texture2D inputFocus = CreateBorderedTex(
                new Color(0.07f, 0.10f, 0.15f, 1f),
                new Color(0.32f, 0.58f, 0.96f, 1f));

            Texture2D badgeGreenTex = CreateSolidTex(new Color(0.12f, 0.34f, 0.22f, 0.95f));
            Texture2D badgeAmberTex = CreateSolidTex(new Color(0.42f, 0.28f, 0.08f, 0.95f));
            Texture2D badgeGrayTex = CreateSolidTex(new Color(0.20f, 0.24f, 0.31f, 0.95f));
            Texture2D badgeBlueTex = CreateSolidTex(new Color(0.13f, 0.28f, 0.48f, 0.95f));
            Texture2D badgeRedTex = CreateSolidTex(new Color(0.44f, 0.14f, 0.16f, 0.95f));
            Texture2D phraseTex = CreateBorderedTex(
                new Color(0.15f, 0.22f, 0.33f, 1f),
                new Color(0.25f, 0.38f, 0.56f, 1f));
            Texture2D phraseConflictTex = CreateBorderedTex(
                new Color(0.42f, 0.23f, 0.08f, 1f),
                new Color(0.86f, 0.50f, 0.14f, 1f));

            Texture2D toastTex = CreateBorderedTex(
                new Color(0.07f, 0.10f, 0.16f, 0.94f),
                new Color(0.26f, 0.56f, 0.96f, 0.95f));
            Texture2D errBannerTex = CreateBorderedTex(
                new Color(0.35f, 0.11f, 0.13f, 0.95f),
                new Color(0.82f, 0.26f, 0.28f, 1f));
            Texture2D okBannerTex = CreateBorderedTex(
                new Color(0.10f, 0.32f, 0.19f, 0.95f),
                new Color(0.22f, 0.72f, 0.42f, 1f));
            Texture2D warnBannerTex = CreateBorderedTex(
                new Color(0.36f, 0.24f, 0.07f, 0.95f),
                new Color(0.86f, 0.58f, 0.14f, 1f));

            Texture2D scrollTrackTex = CreateSolidTex(new Color(0.07f, 0.09f, 0.13f, 0.95f));
            Texture2D scrollThumbTex = CreateSolidTex(new Color(0.26f, 0.33f, 0.45f, 1f));
            Texture2D scrollThumbHover = CreateSolidTex(new Color(0.36f, 0.46f, 0.62f, 1f));
            Texture2D sliderTrackTex = CreateSolidTex(new Color(0.18f, 0.23f, 0.32f, 1f));
            Texture2D sliderThumbTex = CreateSolidTex(AccentBlue);

            _progressBgTex = CreateSolidTex(new Color(0.08f, 0.11f, 0.16f, 1f));
            _progressFillTex = CreateSolidTex(AccentBlue);

            // Base styles cloned from default GUI.skin (safe inside OnGUI)
            WindowStyle = new GUIStyle(GUI.skin.window);
            WindowStyle.normal.background = _windowTex;
            WindowStyle.onNormal.background = _windowTex;
            WindowStyle.focused.background = _windowTex;
            WindowStyle.onFocused.background = _windowTex;
            WindowStyle.normal.textColor = TextPrimary;
            WindowStyle.onNormal.textColor = TextPrimary;
            WindowStyle.fontSize = 14;
            WindowStyle.fontStyle = FontStyle.Bold;
            WindowStyle.alignment = TextAnchor.UpperLeft;
            WindowStyle.border = new RectOffset(2, 2, 2, 2);
            WindowStyle.padding = new RectOffset(10, 10, 30, 10);
            WindowStyle.contentOffset = new Vector2(8f, -23f);

            HeaderBarStyle = new GUIStyle(GUI.skin.box);
            HeaderBarStyle.normal.background = headerTex;
            HeaderBarStyle.padding = new RectOffset(8, 8, 6, 6);
            HeaderBarStyle.margin = new RectOffset(0, 0, 2, 4);

            CardStyle = new GUIStyle(GUI.skin.box);
            CardStyle.normal.background = cardTex;
            CardStyle.border = new RectOffset(2, 2, 2, 2);
            CardStyle.padding = new RectOffset(8, 8, 6, 6);
            CardStyle.margin = new RectOffset(0, 0, 3, 3);

            CardAltStyle = new GUIStyle(CardStyle);
            CardAltStyle.normal.background = cardAltTex;

            SubPanelStyle = new GUIStyle(GUI.skin.box);
            SubPanelStyle.normal.background = subPanelTex;
            SubPanelStyle.border = new RectOffset(2, 2, 2, 2);
            SubPanelStyle.padding = new RectOffset(8, 8, 6, 6);
            SubPanelStyle.margin = new RectOffset(0, 0, 4, 4);

            ToolbarStyle = new GUIStyle(GUI.skin.box);
            ToolbarStyle.normal.background = toolbarTex;
            ToolbarStyle.padding = new RectOffset(6, 6, 4, 4);
            ToolbarStyle.margin = new RectOffset(0, 0, 2, 4);

            LabelStyle = new GUIStyle(GUI.skin.label);
            LabelStyle.normal.textColor = TextPrimary;
            LabelStyle.fontSize = 13;
            LabelStyle.wordWrap = false;
            LabelStyle.richText = true;

            TitleStyle = new GUIStyle(LabelStyle);
            TitleStyle.fontSize = 15;
            TitleStyle.fontStyle = FontStyle.Bold;

            SectionTitleStyle = new GUIStyle(LabelStyle);
            SectionTitleStyle.fontSize = 13;
            SectionTitleStyle.fontStyle = FontStyle.Bold;
            SectionTitleStyle.normal.textColor = new Color(0.68f, 0.82f, 1f, 1f);

            BoldLabelStyle = new GUIStyle(LabelStyle);
            BoldLabelStyle.fontStyle = FontStyle.Bold;

            MutedLabelStyle = new GUIStyle(LabelStyle);
            MutedLabelStyle.normal.textColor = TextMuted;
            MutedLabelStyle.fontSize = 12;

            WrappedLabelStyle = new GUIStyle(LabelStyle);
            WrappedLabelStyle.wordWrap = true;
            WrappedLabelStyle.fontSize = 12;

            SmallLabelStyle = new GUIStyle(LabelStyle);
            SmallLabelStyle.fontSize = 11;
            SmallLabelStyle.normal.textColor = TextMuted;

            CategoryHeaderStyle = new GUIStyle(GUI.skin.button);
            CategoryHeaderStyle.normal.background = catHeaderTex;
            CategoryHeaderStyle.hover.background = catHeaderHover;
            CategoryHeaderStyle.active.background = catHeaderTex;
            CategoryHeaderStyle.normal.textColor = TextPrimary;
            CategoryHeaderStyle.hover.textColor = Color.white;
            CategoryHeaderStyle.fontSize = 13;
            CategoryHeaderStyle.fontStyle = FontStyle.Bold;
            CategoryHeaderStyle.alignment = TextAnchor.MiddleLeft;
            CategoryHeaderStyle.border = new RectOffset(2, 2, 2, 2);
            CategoryHeaderStyle.padding = new RectOffset(10, 10, 5, 5);
            CategoryHeaderStyle.margin = new RectOffset(0, 0, 4, 2);

            ButtonStyle = BuildButtonStyle(btnNormal, btnHover, btnActive, TextPrimary, 12, FontStyle.Normal);
            PrimaryButtonStyle = BuildButtonStyle(primaryNormal, primaryHover, primaryNormal, Color.white, 12, FontStyle.Bold);
            SuccessButtonStyle = BuildButtonStyle(successNormal, successHover, successNormal, Color.white, 12, FontStyle.Bold);
            DangerButtonStyle = BuildButtonStyle(dangerNormal, dangerHover, dangerNormal, Color.white, 12, FontStyle.Bold);
            WarningButtonStyle = BuildButtonStyle(warningNormal, warningHover, warningNormal, Color.white, 12, FontStyle.Bold);

            TabButtonStyle = BuildButtonStyle(tabNormal, tabHover, tabActive, TextMuted, 13, FontStyle.Bold);
            TabButtonStyle.padding = new RectOffset(12, 12, 6, 6);

            TabButtonActiveStyle = BuildButtonStyle(tabActive, tabActive, tabActive, Color.white, 13, FontStyle.Bold);
            TabButtonActiveStyle.padding = new RectOffset(12, 12, 6, 6);

            PillButtonStyle = BuildButtonStyle(pillNormal, btnHover, pillActive, TextMuted, 12, FontStyle.Normal);
            PillButtonStyle.padding = new RectOffset(8, 8, 4, 4);

            PillButtonActiveStyle = BuildButtonStyle(pillActive, primaryHover, pillActive, Color.white, 12, FontStyle.Bold);
            PillButtonActiveStyle.padding = new RectOffset(8, 8, 4, 4);

            SmallButtonStyle = BuildButtonStyle(btnNormal, btnHover, btnActive, TextPrimary, 11, FontStyle.Normal);
            SmallButtonStyle.padding = new RectOffset(6, 6, 3, 3);

            BadgeGreenStyle = BuildBadgeStyle(badgeGreenTex, new Color(0.68f, 0.98f, 0.78f, 1f));
            BadgeAmberStyle = BuildBadgeStyle(badgeAmberTex, new Color(1f, 0.88f, 0.56f, 1f));
            BadgeGrayStyle = BuildBadgeStyle(badgeGrayTex, new Color(0.76f, 0.80f, 0.88f, 1f));
            BadgeBlueStyle = BuildBadgeStyle(badgeBlueTex, new Color(0.70f, 0.88f, 1f, 1f));
            BadgeRedStyle = BuildBadgeStyle(badgeRedTex, new Color(1f, 0.72f, 0.74f, 1f));

            PhraseBadgeStyle = BuildBadgeStyle(phraseTex, new Color(0.86f, 0.94f, 1f, 1f));
            PhraseBadgeStyle.border = new RectOffset(1, 1, 1, 1);

            PhraseConflictBadgeStyle = BuildBadgeStyle(phraseConflictTex, new Color(1f, 0.90f, 0.65f, 1f));
            PhraseConflictBadgeStyle.border = new RectOffset(1, 1, 1, 1);

            TextFieldStyle = new GUIStyle(GUI.skin.textField);
            TextFieldStyle.normal.background = inputNormal;
            TextFieldStyle.hover.background = inputNormal;
            TextFieldStyle.focused.background = inputFocus;
            TextFieldStyle.active.background = inputFocus;
            TextFieldStyle.normal.textColor = TextPrimary;
            TextFieldStyle.focused.textColor = Color.white;
            TextFieldStyle.fontSize = 12;
            TextFieldStyle.border = new RectOffset(2, 2, 2, 2);
            TextFieldStyle.padding = new RectOffset(6, 6, 4, 4);

            TextAreaStyle = new GUIStyle(TextFieldStyle);
            TextAreaStyle.wordWrap = true;
            TextAreaStyle.alignment = TextAnchor.UpperLeft;

            ToggleStyle = new GUIStyle(GUI.skin.toggle);
            ToggleStyle.normal.textColor = TextPrimary;
            ToggleStyle.hover.textColor = Color.white;
            ToggleStyle.onNormal.textColor = Color.white;
            ToggleStyle.onHover.textColor = Color.white;
            ToggleStyle.fontSize = 12;
            ToggleStyle.alignment = TextAnchor.MiddleLeft;

            ToastBoxStyle = new GUIStyle(GUI.skin.box);
            ToastBoxStyle.normal.background = toastTex;
            ToastBoxStyle.normal.textColor = Color.white;
            ToastBoxStyle.fontSize = 14;
            ToastBoxStyle.fontStyle = FontStyle.Bold;
            ToastBoxStyle.alignment = TextAnchor.MiddleCenter;
            ToastBoxStyle.border = new RectOffset(2, 2, 2, 2);
            ToastBoxStyle.padding = new RectOffset(16, 16, 8, 8);

            ErrorBannerStyle = BuildBannerStyle(errBannerTex, new Color(1f, 0.80f, 0.80f, 1f));
            SuccessBannerStyle = BuildBannerStyle(okBannerTex, new Color(0.75f, 1f, 0.83f, 1f));
            WarningBannerStyle = BuildBannerStyle(warnBannerTex, new Color(1f, 0.90f, 0.68f, 1f));

            // Configure scoped GUISkin defaults
            Skin.window = WindowStyle;
            Skin.box = SubPanelStyle;
            Skin.label = LabelStyle;
            Skin.button = ButtonStyle;
            Skin.textField = TextFieldStyle;
            Skin.textArea = TextAreaStyle;
            Skin.toggle = ToggleStyle;

            Skin.horizontalSlider = new GUIStyle(GUI.skin.horizontalSlider);
            Skin.horizontalSlider.normal.background = sliderTrackTex;
            Skin.horizontalSlider.fixedHeight = 8f;
            Skin.horizontalSlider.margin = new RectOffset(4, 4, 8, 8);

            Skin.horizontalSliderThumb = new GUIStyle(GUI.skin.horizontalSliderThumb);
            Skin.horizontalSliderThumb.normal.background = sliderThumbTex;
            Skin.horizontalSliderThumb.hover.background = primaryHover;
            Skin.horizontalSliderThumb.active.background = primaryHover;
            Skin.horizontalSliderThumb.fixedWidth = 14f;
            Skin.horizontalSliderThumb.fixedHeight = 14f;

            Skin.verticalScrollbar = new GUIStyle(GUI.skin.verticalScrollbar);
            Skin.verticalScrollbar.normal.background = scrollTrackTex;
            Skin.verticalScrollbar.fixedWidth = 12f;

            Skin.verticalScrollbarThumb = new GUIStyle(GUI.skin.verticalScrollbarThumb);
            Skin.verticalScrollbarThumb.normal.background = scrollThumbTex;
            Skin.verticalScrollbarThumb.hover.background = scrollThumbHover;
            Skin.verticalScrollbarThumb.active.background = primaryHover;

            Skin.horizontalScrollbar = new GUIStyle(GUI.skin.horizontalScrollbar);
            Skin.horizontalScrollbar.normal.background = scrollTrackTex;
            Skin.horizontalScrollbar.fixedHeight = 12f;

            Skin.horizontalScrollbarThumb = new GUIStyle(GUI.skin.horizontalScrollbarThumb);
            Skin.horizontalScrollbarThumb.normal.background = scrollThumbTex;
            Skin.horizontalScrollbarThumb.hover.background = scrollThumbHover;

            Skin.scrollView = new GUIStyle(GUI.skin.scrollView);
            Skin.settings.cursorColor = Color.white;
            Skin.settings.selectionColor = new Color(0.25f, 0.52f, 0.96f, 0.45f);
        }

        /// <summary>
        /// Draws a labeled float slider with [-]/[+] step buttons and a decimal-friendly TextField
        /// (supports partial typing like "0.", "-", "1.25" without snapping until valid).
        /// </summary>
        public float DrawFloatSliderWithInput(
            string id,
            string label,
            float value,
            float min,
            float max,
            float step,
            out bool changed,
            float labelWidth = 110f)
        {
            changed = false;
            float result = value;
            string controlName = "VSMRE_Float_" + id;

            GUILayout.BeginHorizontal(EmptyOptions);
            if (!string.IsNullOrEmpty(label))
            {
                GUILayout.Label(label, LabelStyle, GUILayout.Width(labelWidth));
            }

            if (GUILayout.Button("-", SmallButtonStyle, GUILayout.Width(24f)))
            {
                result = Mathf.Clamp((float)Math.Round(result - step, 3), min, max);
                _floatInputBuffers[controlName] = result.ToString("0.##", CultureInfo.InvariantCulture);
                changed = true;
            }

            float sliderVal = GUILayout.HorizontalSlider(result, min, max, GUILayout.ExpandWidth(true));
            if (Mathf.Abs(sliderVal - result) > 0.0005f)
            {
                result = (float)Math.Round(sliderVal, 3);
                _floatInputBuffers[controlName] = result.ToString("0.##", CultureInfo.InvariantCulture);
                changed = true;
            }

            if (GUILayout.Button("+", SmallButtonStyle, GUILayout.Width(24f)))
            {
                result = Mathf.Clamp((float)Math.Round(result + step, 3), min, max);
                _floatInputBuffers[controlName] = result.ToString("0.##", CultureInfo.InvariantCulture);
                changed = true;
            }

            bool isFocused = GUI.GetNameOfFocusedControl() == controlName;
            string displayText;
            if (!_floatInputBuffers.TryGetValue(controlName, out displayText) || !isFocused)
            {
                displayText = result.ToString("0.##", CultureInfo.InvariantCulture);
                _floatInputBuffers[controlName] = displayText;
            }

            GUI.SetNextControlName(controlName);
            string edited = GUILayout.TextField(displayText, TextFieldStyle, GUILayout.Width(62f));
            if (edited != displayText)
            {
                _floatInputBuffers[controlName] = edited;
                float parsed;
                if (CompatHelpers.TryParseFloatInvariant(edited, out parsed))
                {
                    float clamped = Mathf.Clamp(parsed, min, max);
                    if (Mathf.Abs(clamped - result) > 0.0001f)
                    {
                        result = clamped;
                        changed = true;
                    }
                }
            }

            GUILayout.EndHorizontal();
            return result;
        }

        public void DrawProgressBar(float normalized01, string overlayText, float height = 18f)
        {
            Rect rect = GUILayoutUtility.GetRect(80f, height, GUILayout.ExpandWidth(true));
            if (_progressBgTex != null)
            {
                GUI.DrawTexture(rect, _progressBgTex);
            }

            float clamped = Mathf.Clamp01(normalized01);
            if (_progressFillTex != null && clamped > 0.001f)
            {
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * clamped, rect.height), _progressFillTex);
            }

            if (!string.IsNullOrEmpty(overlayText))
            {
                TextAnchor prevAlign = SmallLabelStyle.alignment;
                Color prevColor = SmallLabelStyle.normal.textColor;
                SmallLabelStyle.alignment = TextAnchor.MiddleCenter;
                SmallLabelStyle.normal.textColor = Color.white;
                GUI.Label(rect, overlayText, SmallLabelStyle);
                SmallLabelStyle.alignment = prevAlign;
                SmallLabelStyle.normal.textColor = prevColor;
            }
        }

        public void DrawBadge(string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return;
            GUILayout.Label(text, style, GUILayout.ExpandWidth(false));
        }

        public void Dispose()
        {
            DisposeTexturesOnly();
            if (Skin != null)
            {
                UnityEngine.Object.Destroy(Skin);
                Skin = null;
            }
            _floatInputBuffers.Clear();
            _initialized = false;
        }

        private void DisposeTexturesOnly()
        {
            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                if (_ownedTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(_ownedTextures[i]);
                }
            }
            _ownedTextures.Clear();
            _windowTex = null;
            _progressBgTex = null;
            _progressFillTex = null;
        }

        private Texture2D CreateSolidTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, color);
            tex.Apply();
            _ownedTextures.Add(tex);
            return tex;
        }

        private Texture2D CreateBorderedTex(Color fill, Color border)
        {
            const int size = 8;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    tex.SetPixel(x, y, isBorder ? border : fill);
                }
            }
            tex.Apply();
            _ownedTextures.Add(tex);
            return tex;
        }

        private static GUIStyle BuildButtonStyle(
            Texture2D normal,
            Texture2D hover,
            Texture2D active,
            Color textColor,
            int fontSize,
            FontStyle fontStyle)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = active;
            style.focused.background = hover;
            style.onNormal.background = active;
            style.onHover.background = hover;
            style.normal.textColor = textColor;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            style.focused.textColor = Color.white;
            style.fontSize = fontSize;
            style.fontStyle = fontStyle;
            style.border = new RectOffset(2, 2, 2, 2);
            style.padding = new RectOffset(8, 8, 4, 4);
            style.margin = new RectOffset(2, 2, 2, 2);
            return style;
        }

        private static GUIStyle BuildBadgeStyle(Texture2D bg, Color textColor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.normal.background = bg;
            style.normal.textColor = textColor;
            style.fontSize = 11;
            style.fontStyle = FontStyle.Normal;
            style.alignment = TextAnchor.MiddleCenter;
            style.padding = new RectOffset(6, 6, 2, 2);
            style.margin = new RectOffset(2, 2, 2, 2);
            return style;
        }

        private static GUIStyle BuildBannerStyle(Texture2D bg, Color textColor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.normal.background = bg;
            style.normal.textColor = textColor;
            style.fontSize = 12;
            style.wordWrap = true;
            style.alignment = TextAnchor.MiddleLeft;
            style.border = new RectOffset(2, 2, 2, 2);
            style.padding = new RectOffset(8, 8, 5, 5);
            style.margin = new RectOffset(0, 0, 3, 3);
            return style;
        }
    }
}
