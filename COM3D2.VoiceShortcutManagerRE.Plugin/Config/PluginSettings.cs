using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;
using UnityEngine.Windows.Speech;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Config
{
    public enum SpeechConfidenceOption
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// Binds all BepInEx ConfigEntry&lt;T&gt; settings for VoiceShortcutManagerRE.
    /// </summary>
    public sealed class PluginSettings
    {
        private const string SectionGeneral = "General";
        private const string SectionSpeech = "Speech";
        private const string SectionUI = "UI";
        private const string SectionYotogi = "Yotogi";
        private const string SectionClothing = "Clothing";
        private const string SectionShapeKeys = "ShapeKeys";
        private const string SectionVym = "VibeYourMaid";
        private const string SectionNumpad = "Numpad";

        public ConfigFile ConfigFile { get; private set; }

        // General
        public ConfigEntry<KeyboardShortcut> ToggleManagerUIHotkey { get; private set; }
        public ConfigEntry<KeyboardShortcut> ToggleMicHotkey { get; private set; }
        public ConfigEntry<KeyboardShortcut> ToggleNumpadHotkey { get; private set; }
        public ConfigEntry<string> UILanguage { get; private set; }
        public ConfigEntry<bool> GearMenuEnabled { get; private set; }
        public ConfigEntry<bool> KeepExplanation { get; private set; }
        public ConfigEntry<bool> KeepExplanationYotogi { get; private set; }
        public ConfigEntry<string> MicLabelOn { get; private set; }
        public ConfigEntry<string> MicLabelOff { get; private set; }
        public ConfigEntry<bool> KeyboardEnabled { get; private set; }
        public ConfigEntry<string> KeyboardLabelOn { get; private set; }
        public ConfigEntry<string> KeyboardLabelOff { get; private set; }

        // Speech
        public ConfigEntry<bool> MicEnabled { get; private set; }
        public ConfigEntry<bool> MicActivateOnStart { get; private set; }
        public ConfigEntry<SpeechConfidenceOption> SpeechConfidence { get; private set; }
        public ConfigEntry<bool> OnlyRegisterCurrentSceneCommands { get; private set; }
        public ConfigEntry<bool> EnableTestCommand { get; private set; }
        public ConfigEntry<string> KeywordUpdateSkipSceneIds { get; private set; }

        // UI
        public ConfigEntry<float> UiScale { get; private set; }
        public ConfigEntry<bool> ShowHudToast { get; private set; }
        public ConfigEntry<float> HudToastDuration { get; private set; }

        // Yotogi
        public ConfigEntry<bool> ForceVoiceYotogiCommand { get; private set; }
        public ConfigEntry<bool> PlayVoiceMaidPos { get; private set; }

        // Clothing
        public ConfigEntry<bool> UseUndressManager { get; private set; }
        public ConfigEntry<bool> UseMekureController { get; private set; }

        // ShapeKeys
        public ConfigEntry<float> ShapeKeyBodyAnimHz { get; private set; }
        public ConfigEntry<bool> ResetShapeKeysOnSceneChange { get; private set; }

        // VibeYourMaid
        public ConfigEntry<bool> VymEnabled { get; private set; }
        public ConfigEntry<bool> VymCamMoveEnabled { get; private set; }
        public ConfigEntry<bool> VymUnzipEnabled { get; private set; }
        public ConfigEntry<bool> VymFaceMotionEnabled { get; private set; }
        public ConfigEntry<int> VymUndressLinkType { get; private set; }
        public ConfigEntry<int> VymEyeFaceLinkType { get; private set; }
        public ConfigEntry<int> VymVibeLinkType { get; private set; }
        public ConfigEntry<int> VymFaceLinkType { get; private set; }
        public ConfigEntry<int> VymMotionLinkType { get; private set; }
        public ConfigEntry<float> FaceFadeTime { get; private set; }
        public ConfigEntry<float> MotionFadeTime { get; private set; }

        // Numpad
        public ConfigEntry<float> KeyUpDelay { get; private set; }
        public ConfigEntry<int> NumpadOffsetY { get; private set; }
        public ConfigEntry<int> NumpadButtonSize { get; private set; }
        public ConfigEntry<int> NumpadFontSize { get; private set; }
        public ConfigEntry<Color> NumpadBgColor { get; private set; }

        public PluginSettings(ConfigFile config)
        {
            if (config == null) throw new ArgumentNullException("config");
            ConfigFile = config;

            // General
            ToggleManagerUIHotkey = config.Bind(
                SectionGeneral,
                "ToggleManagerUIHotkey",
                new KeyboardShortcut(KeyCode.F8, KeyCode.LeftControl),
                "Hotkey to toggle the Voice Shortcut Manager UI window.");

            ToggleMicHotkey = config.Bind(
                SectionGeneral,
                "ToggleMicHotkey",
                KeyboardShortcut.Empty,
                "Optional hotkey to toggle voice recognition on/off.");

            ToggleNumpadHotkey = config.Bind(
                SectionGeneral,
                "ToggleNumpadHotkey",
                KeyboardShortcut.Empty,
                "Optional hotkey to toggle the on-screen numpad.");

            UILanguage = config.Bind(
                SectionGeneral,
                "UILanguage",
                "Auto",
                new ConfigDescription(
                    "UI display language (Auto detects OS/Unity language).",
                    new AcceptableValueList<string>("Auto", "zh-CN", "en", "ja")));

            GearMenuEnabled = config.Bind(
                SectionGeneral,
                "GearMenuEnabled",
                true,
                "Add quick-access buttons to the COM3D2 Gear Menu.");

            KeepExplanation = config.Bind(
                SectionGeneral,
                "KeepExplanation",
                false,
                "Keep multi-line Gear Menu tooltip visible outside Yotogi scenes.");

            KeepExplanationYotogi = config.Bind(
                SectionGeneral,
                "KeepExplanationYotogi",
                false,
                "Keep multi-line Gear Menu tooltip visible during Yotogi scenes.");

            MicLabelOn = config.Bind(
                SectionGeneral,
                "MicLabelOn",
                "音声認識 ON",
                "Gear Menu tooltip label when voice recognition is ON.");

            MicLabelOff = config.Bind(
                SectionGeneral,
                "MicLabelOff",
                "音声認識 OFF",
                "Gear Menu tooltip label when voice recognition is OFF.");

            KeyboardEnabled = config.Bind(
                SectionGeneral,
                "KeyboardEnabled",
                true,
                "Show the on-screen Numpad button in the Gear Menu.");

            KeyboardLabelOn = config.Bind(
                SectionGeneral,
                "KeyboardLabelOn",
                "テンキー表示 ON",
                "Gear Menu tooltip label when on-screen Numpad is visible.");

            KeyboardLabelOff = config.Bind(
                SectionGeneral,
                "KeyboardLabelOff",
                "テンキー表示",
                "Gear Menu tooltip label when on-screen Numpad is hidden.");

            // Speech
            MicEnabled = config.Bind(
                SectionSpeech,
                "MicEnabled",
                true,
                "Enable voice recognition integration and Gear Menu Mic button.");

            MicActivateOnStart = config.Bind(
                SectionSpeech,
                "MicActivateOnStart",
                false,
                "Automatically start voice recognition when entering the first active scene.");

            SpeechConfidence = config.Bind(
                SectionSpeech,
                "SpeechConfidence",
                SpeechConfidenceOption.Medium,
                "Minimum confidence level required by Windows Speech Recognition (Low, Medium, High).");

            OnlyRegisterCurrentSceneCommands = config.Bind(
                SectionSpeech,
                "OnlyRegisterCurrentSceneCommands",
                true,
                "Only register voice phrases that are valid in the current scene for better accuracy.");

            EnableTestCommand = config.Bind(
                SectionSpeech,
                "EnableTestCommand",
                false,
                "Register the legacy debug test phrase (テスト).");

            KeywordUpdateSkipSceneIds = config.Bind(
                SectionSpeech,
                "KeywordUpdateSkipSceneIds",
                "15",
                "Comma-separated Unity scene build indices where voice keywords should not be reloaded.");

            // UI
            UiScale = config.Bind(
                SectionUI,
                "UiScale",
                0f,
                new ConfigDescription(
                    "UI scale multiplier. Set to 0 for automatic HiDPI scaling based on screen resolution.",
                    new AcceptableValueRange<float>(0f, 2.5f)));

            ShowHudToast = config.Bind(
                SectionUI,
                "ShowHudToast",
                true,
                "Show a brief on-screen toast notification when a voice phrase is recognized.");

            HudToastDuration = config.Bind(
                SectionUI,
                "HudToastDuration",
                2.5f,
                new ConfigDescription(
                    "Duration in seconds to show the recognized-phrase HUD toast.",
                    new AcceptableValueRange<float>(0.5f, 10f)));

            // Yotogi
            ForceVoiceYotogiCommand = config.Bind(
                SectionYotogi,
                "ForceVoiceYotogiCommand",
                false,
                "Allow voice commands to trigger disabled Yotogi command buttons.");

            PlayVoiceMaidPos = config.Bind(
                SectionYotogi,
                "PlayVoiceMaidPos",
                true,
                "Play replayed backlog voice lines from the speaking maid's 3D AudioSource when found.");

            // Clothing
            UseUndressManager = config.Bind(
                SectionClothing,
                "UseUndressManager",
                true,
                "Use Yotogi's UndressingManager UI when executing standard clothing voice commands in Yotogi.");

            UseMekureController = config.Bind(
                SectionClothing,
                "UseMekureController",
                true,
                "Use COM3D2.5 CRC MaidCostumeChangeController for Hadake/pororiTop when available.");

            // ShapeKeys
            ShapeKeyBodyAnimHz = config.Bind(
                SectionShapeKeys,
                "ShapeKeyBodyAnimHz",
                30f,
                new ConfigDescription(
                    "Body shapekey animation update rate in Hz (lower reduces CPU overhead).",
                    new AcceptableValueRange<float>(5f, 120f)));

            ResetShapeKeysOnSceneChange = config.Bind(
                SectionShapeKeys,
                "ResetShapeKeysOnSceneChange",
                false,
                "Release all active shapekey overrides and animations when changing scenes.");

            // VibeYourMaid
            VymEnabled = config.Bind(
                SectionVym,
                "VymEnabled",
                true,
                "Enable VibeYourMaid (VYM) reflection integration when VYM is installed.");

            VymCamMoveEnabled = config.Bind(
                SectionVym,
                "VymCamMoveEnabled",
                true,
                "Enable VibeYourMaid camera movement voice commands.");

            VymUnzipEnabled = config.Bind(
                SectionVym,
                "VymUnzipEnabled",
                true,
                "Enable VibeYourMaid UNZIP motion voice commands.");

            VymFaceMotionEnabled = config.Bind(
                SectionVym,
                "VymFaceMotionEnabled",
                true,
                "Enable VibeYourMaid face/motion/voiceSet combined commands.");

            VymUndressLinkType = config.Bind(
                SectionVym,
                "VymUndressLinkType",
                1,
                "VYM target maid link type for undressing (-1=all, 0=main, 1=main+linked, 2=UNZIP main+sub, 9=all visible).");

            VymEyeFaceLinkType = config.Bind(
                SectionVym,
                "VymEyeFaceLinkType",
                1,
                "VYM target maid link type for eye/head commands (-1=all, 0=main, 1=main+linked, 2=UNZIP main+sub, 9=all visible).");

            VymVibeLinkType = config.Bind(
                SectionVym,
                "VymVibeLinkType",
                1,
                "VYM target maid link type for vibrator commands (0=main, 1=main+linked, 2=UNZIP main+sub, 9=all visible).");

            VymFaceLinkType = config.Bind(
                SectionVym,
                "VymFaceLinkType",
                0,
                "VYM target maid link type for face commands (0=main, 1=main+linked, 2=UNZIP main+sub, 9=all visible).");

            VymMotionLinkType = config.Bind(
                SectionVym,
                "VymMotionLinkType",
                0,
                "VYM target maid link type for motion commands (0=main, 1=main+linked, 2=UNZIP main+sub, 9=all visible).");

            FaceFadeTime = config.Bind(
                SectionVym,
                "FaceFadeTime",
                0.5f,
                new ConfigDescription(
                    "Crossfade duration in seconds for VYM face changes.",
                    new AcceptableValueRange<float>(0f, 5f)));

            MotionFadeTime = config.Bind(
                SectionVym,
                "MotionFadeTime",
                0.7f,
                new ConfigDescription(
                    "Crossfade duration in seconds for VYM motion changes.",
                    new AcceptableValueRange<float>(0f, 5f)));

            // Numpad
            KeyUpDelay = config.Bind(
                SectionNumpad,
                "KeyUpDelay",
                0.01f,
                new ConfigDescription(
                    "Delay in seconds before releasing modifier keys (Shift/Ctrl/Alt) after SendInput.",
                    new AcceptableValueRange<float>(0f, 1f)));

            NumpadOffsetY = config.Bind(
                SectionNumpad,
                "NumpadOffsetY",
                60,
                new ConfigDescription(
                    "Vertical pixel offset from cursor when opening the on-screen numpad.",
                    new AcceptableValueRange<int>(-500, 500)));

            NumpadButtonSize = config.Bind(
                SectionNumpad,
                "NumpadButtonSize",
                32,
                new ConfigDescription(
                    "Button size in pixels for the on-screen numpad.",
                    new AcceptableValueRange<int>(16, 96)));

            NumpadFontSize = config.Bind(
                SectionNumpad,
                "NumpadFontSize",
                16,
                new ConfigDescription(
                    "Font size in pixels for the on-screen numpad.",
                    new AcceptableValueRange<int>(8, 48)));

            NumpadBgColor = config.Bind(
                SectionNumpad,
                "NumpadBgColor",
                new Color(96f / 255f, 96f / 255f, 96f / 255f, 240f / 255f),
                "Background color of the on-screen numpad window.");
        }

        public ConfidenceLevel GetConfidenceLevel()
        {
            switch (SpeechConfidence.Value)
            {
                case SpeechConfidenceOption.Low:
                    return ConfidenceLevel.Low;
                case SpeechConfidenceOption.High:
                    return ConfidenceLevel.High;
                default:
                    return ConfidenceLevel.Medium;
            }
        }

        public float GetBodyAnimationUpdateInterval()
        {
            float hz = ShapeKeyBodyAnimHz.Value;
            if (hz <= 0f) return 0f;
            return 1f / hz;
        }

        public HashSet<int> GetSkipSceneIds()
        {
            HashSet<int> result = new HashSet<int>();
            string raw = KeywordUpdateSkipSceneIds.Value;
            if (CompatHelpers.IsNullOrWhiteSpace(raw)) return result;

            string[] parts = raw.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                int id;
                if (CompatHelpers.TryParseIntInvariant(parts[i], out id))
                {
                    result.Add(id);
                }
            }
            return result;
        }

        /// <summary>
        /// Applies a legacy ConfigInfo dynamic setting change (e.g. "vymEyeFaceLinkType", "-1" or bool "toggle")
        /// directly to the corresponding BepInEx ConfigEntry.
        /// </summary>
        public bool TryApplyDynamicSetting(string fieldName, string rawValue, out string summary)
        {
            summary = string.Empty;
            if (CompatHelpers.IsNullOrWhiteSpace(fieldName)) return false;

            string key = fieldName.Trim().ToLowerInvariant();
            switch (key)
            {
                case "vymeyefacelinktype":
                    return ApplyIntEntry(VymEyeFaceLinkType, rawValue, out summary);
                case "vymundresslinktype":
                    return ApplyIntEntry(VymUndressLinkType, rawValue, out summary);
                case "vymvibelinktype":
                    return ApplyIntEntry(VymVibeLinkType, rawValue, out summary);
                case "vymfacelinktype":
                    return ApplyIntEntry(VymFaceLinkType, rawValue, out summary);
                case "vymmotionlinktype":
                    return ApplyIntEntry(VymMotionLinkType, rawValue, out summary);
                case "vymenabled":
                    return ApplyBoolEntry(VymEnabled, rawValue, out summary);
                case "vymcammoveenabled":
                    return ApplyBoolEntry(VymCamMoveEnabled, rawValue, out summary);
                case "vymunzipenabled":
                    return ApplyBoolEntry(VymUnzipEnabled, rawValue, out summary);
                case "vymfacemotionenabled":
                    return ApplyBoolEntry(VymFaceMotionEnabled, rawValue, out summary);
                case "useundressmanager":
                    return ApplyBoolEntry(UseUndressManager, rawValue, out summary);
                case "usemekurecontroller":
                    return ApplyBoolEntry(UseMekureController, rawValue, out summary);
                case "forcevoiceyotogicommand":
                    return ApplyBoolEntry(ForceVoiceYotogiCommand, rawValue, out summary);
                case "playvoicemaidpos":
                case "playvoiccemaidpos":
                    return ApplyBoolEntry(PlayVoiceMaidPos, rawValue, out summary);
                case "keepexplanation":
                    return ApplyBoolEntry(KeepExplanation, rawValue, out summary);
                case "keepexplanationyotogi":
                    return ApplyBoolEntry(KeepExplanationYotogi, rawValue, out summary);
                case "facefadetime":
                    return ApplyFloatEntry(FaceFadeTime, rawValue, out summary);
                case "motionfadetime":
                    return ApplyFloatEntry(MotionFadeTime, rawValue, out summary);
                case "keyupdelay":
                case "keyupdeley":
                    return ApplyFloatEntry(KeyUpDelay, rawValue, out summary);
                default:
                    return false;
            }
        }

        private static bool ApplyBoolEntry(ConfigEntry<bool> entry, string rawValue, out string summary)
        {
            summary = string.Empty;
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return false;

            string trimmed = rawValue.Trim();
            bool value;
            if (string.Equals(trimmed, "toggle", StringComparison.OrdinalIgnoreCase))
            {
                value = !entry.Value;
            }
            else if (!bool.TryParse(trimmed, out value))
            {
                return false;
            }

            entry.Value = value;
            summary = entry.Definition.Key + " = " + value;
            return true;
        }

        private static bool ApplyIntEntry(ConfigEntry<int> entry, string rawValue, out string summary)
        {
            summary = string.Empty;
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return false;

            entry.Value = value;
            summary = entry.Definition.Key + " = " + value.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        private static bool ApplyFloatEntry(ConfigEntry<float> entry, string rawValue, out string summary)
        {
            summary = string.Empty;
            float value;
            if (!CompatHelpers.TryParseFloatInvariant(rawValue, out value)) return false;

            entry.Value = value;
            summary = entry.Definition.Key + " = " + value.ToString(CultureInfo.InvariantCulture);
            return true;
        }
    }
}
