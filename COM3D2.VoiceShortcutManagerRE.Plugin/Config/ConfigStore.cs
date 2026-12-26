using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using BepInEx;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Config
{
    public sealed class LegacyImportResult
    {
        public bool Success { get; set; }
        public string LegacyDirectory { get; set; }
        public int ImportedSettingsCount { get; set; }
        public int ImportedShortcutsCount { get; set; }
        public bool ImportedVoiceConfig { get; set; }
        public bool ImportedVymConfig { get; set; }
        public List<string> Warnings { get; private set; }
        public string ErrorMessage { get; set; }

        public LegacyImportResult()
        {
            LegacyDirectory = string.Empty;
            Warnings = new List<string>();
            ErrorMessage = string.Empty;
        }
    }

    /// <summary>
    /// Manages persistent XML configuration files under BepInEx/config/VoiceShortcutManagerRE/,
    /// non-destructive legacy UnityInjector import, embedded/override icons, and UI mutation APIs.
    /// </summary>
    public sealed class ConfigStore
    {
        private const string IconResourcePrefix = "COM3D2.VoiceShortcutManagerRE.Plugin.Icons.";

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private readonly ManualLogSource _logger;
        private readonly Dictionary<string, byte[]> _iconCache =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public string ConfigDirectory { get; private set; }
        public string VoiceConfigPath { get; private set; }
        public string VymConfigPath { get; private set; }
        public string ShortcutsConfigPath { get; private set; }

        public VoiceConfigData VoiceConfig { get; private set; }
        public VymConfigData VymConfig { get; private set; }
        public ShortcutsConfigData ShortcutsConfig { get; private set; }

        public event Action ConfigMutated;

        public ConfigStore(ManualLogSource logger)
            : this(logger, Path.Combine(Paths.ConfigPath, "VoiceShortcutManagerRE"))
        {
        }

        public ConfigStore(ManualLogSource logger, string configDirectory)
        {
            _logger = logger;
            ConfigDirectory = configDirectory;
            VoiceConfigPath = Path.Combine(ConfigDirectory, "VoiceConfig.xml");
            VymConfigPath = Path.Combine(ConfigDirectory, "VymConfig.xml");
            ShortcutsConfigPath = Path.Combine(ConfigDirectory, "Shortcuts.xml");

            VoiceConfig = new VoiceConfigData();
            VymConfig = new VymConfigData();
            ShortcutsConfig = new ShortcutsConfigData();
        }

        public bool IsFirstLaunch()
        {
            return !Directory.Exists(ConfigDirectory) ||
                (!File.Exists(VoiceConfigPath) && !File.Exists(VymConfigPath) && !File.Exists(ShortcutsConfigPath));
        }

        public void EnsureDirectoryExists()
        {
            if (!Directory.Exists(ConfigDirectory))
            {
                Directory.CreateDirectory(ConfigDirectory);
            }
        }

        public void LoadAll()
        {
            EnsureDirectoryExists();
            LoadVoiceConfig();
            LoadVymConfig();
            LoadShortcutsConfig();
        }

        public void LoadVoiceConfig()
        {
            EnsureDirectoryExists();
            if (File.Exists(VoiceConfigPath))
            {
                try
                {
                    VoiceConfigData loaded = DeserializeXml<VoiceConfigData>(VoiceConfigPath);
                    if (loaded != null)
                    {
                        List<string> warnings = loaded.Normalize();
                        LogWarnings("VoiceConfig.xml", warnings);
                        VoiceConfig = loaded;
                        LogInfo("Loaded VoiceConfig.xml (" + VoiceConfig.yotogiVoiceList.Count + " Yotogi aliases, " +
                            VoiceConfig.shapeKeyList.Count + " shapekeys, " +
                            VoiceConfig.shapeKeyAnimationList.Count + " animations).");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    LogError("Failed to load VoiceConfig.xml, falling back to defaults: " + ex);
                }
            }

            VoiceConfig = new VoiceConfigData();
            VoiceConfig.InitDefault();
            VoiceConfig.Normalize();
            SaveVoiceConfig();
        }

        public void LoadVymConfig()
        {
            EnsureDirectoryExists();
            if (File.Exists(VymConfigPath))
            {
                try
                {
                    VymConfigData loaded = DeserializeXml<VymConfigData>(VymConfigPath);
                    if (loaded != null)
                    {
                        loaded.Normalize();
                        VymConfig = loaded;
                        LogInfo("Loaded VymConfig.xml.");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    LogError("Failed to load VymConfig.xml, falling back to defaults: " + ex);
                }
            }

            VymConfig = new VymConfigData();
            VymConfig.Normalize();
            SaveVymConfig();
        }

        public void LoadShortcutsConfig()
        {
            EnsureDirectoryExists();
            if (File.Exists(ShortcutsConfigPath))
            {
                try
                {
                    ShortcutsConfigData loaded = DeserializeXml<ShortcutsConfigData>(ShortcutsConfigPath);
                    if (loaded != null)
                    {
                        loaded.Normalize();
                        ShortcutsConfig = loaded;
                        LogInfo("Loaded Shortcuts.xml (" + ShortcutsConfig.shortcuts.Count + " shortcuts).");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    LogError("Failed to load Shortcuts.xml, falling back to defaults: " + ex);
                }
            }

            ShortcutsConfig = new ShortcutsConfigData();
            ShortcutsConfig.InitDefault();
            ShortcutsConfig.Normalize();
            SaveShortcutsConfig();
        }

        public void SaveVoiceConfig()
        {
            EnsureDirectoryExists();
            if (VoiceConfig == null)
            {
                VoiceConfig = new VoiceConfigData();
                VoiceConfig.InitDefault();
            }
            VoiceConfig.Normalize();
            SerializeXmlAtomic(VoiceConfigPath, VoiceConfig);
        }

        public void SaveVymConfig()
        {
            EnsureDirectoryExists();
            if (VymConfig == null)
            {
                VymConfig = new VymConfigData();
            }
            VymConfig.Normalize();
            SerializeXmlAtomic(VymConfigPath, VymConfig);
        }

        public void SaveShortcutsConfig()
        {
            EnsureDirectoryExists();
            if (ShortcutsConfig == null)
            {
                ShortcutsConfig = new ShortcutsConfigData();
                ShortcutsConfig.InitDefault();
            }
            ShortcutsConfig.Normalize();
            SerializeXmlAtomic(ShortcutsConfigPath, ShortcutsConfig);
        }

        #region Legacy UnityInjector Import

        public bool CanImportLegacyConfig(out string legacyDir)
        {
            legacyDir = CompatHelpers.CombinePath(
                Paths.GameRootPath,
                "Sybaris",
                "UnityInjector",
                "Config",
                "VoiceShortcutManager");

            if (!Directory.Exists(legacyDir))
            {
                return false;
            }

            return File.Exists(Path.Combine(legacyDir, "VoiceShortcutManager.xml")) ||
                   File.Exists(Path.Combine(legacyDir, "VoiceConfig.xml")) ||
                   File.Exists(Path.Combine(legacyDir, "VymConfig.xml"));
        }

        public LegacyImportResult ImportLegacyConfig(PluginSettings settings, bool overwriteExisting)
        {
            LegacyImportResult result = new LegacyImportResult();
            string legacyDir;
            if (!CanImportLegacyConfig(out legacyDir))
            {
                result.Success = false;
                result.LegacyDirectory = legacyDir;
                result.ErrorMessage = "Legacy UnityInjector config directory not found: " + legacyDir;
                return result;
            }

            result.LegacyDirectory = legacyDir;
            EnsureDirectoryExists();

            try
            {
                // 1. VoiceShortcutManager.xml (scalar settings + menuList -> Shortcuts.xml)
                string legacyMainPath = Path.Combine(legacyDir, "VoiceShortcutManager.xml");
                if (File.Exists(legacyMainPath))
                {
                    ImportLegacyMainXml(legacyMainPath, settings, overwriteExisting, result);
                }

                // 2. VoiceConfig.xml
                string legacyVoicePath = Path.Combine(legacyDir, "VoiceConfig.xml");
                if (File.Exists(legacyVoicePath) && (overwriteExisting || !File.Exists(VoiceConfigPath)))
                {
                    try
                    {
                        VoiceConfigData importedVoice = DeserializeXml<VoiceConfigData>(legacyVoicePath);
                        if (importedVoice != null)
                        {
                            List<string> warnings = importedVoice.Normalize();
                            result.Warnings.AddRange(warnings);
                            VoiceConfig = importedVoice;
                            SaveVoiceConfig();
                            result.ImportedVoiceConfig = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Warnings.Add("Failed to import VoiceConfig.xml: " + ex.Message);
                    }
                }

                // 3. VymConfig.xml
                string legacyVymPath = Path.Combine(legacyDir, "VymConfig.xml");
                if (File.Exists(legacyVymPath) && (overwriteExisting || !File.Exists(VymConfigPath)))
                {
                    try
                    {
                        VymConfigData importedVym = DeserializeXml<VymConfigData>(legacyVymPath);
                        if (importedVym != null)
                        {
                            importedVym.Normalize();
                            VymConfig = importedVym;
                            SaveVymConfig();
                            result.ImportedVymConfig = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Warnings.Add("Failed to import VymConfig.xml: " + ex.Message);
                    }
                }

                result.Success = result.ImportedSettingsCount > 0 ||
                                 result.ImportedShortcutsCount > 0 ||
                                 result.ImportedVoiceConfig ||
                                 result.ImportedVymConfig;

                if (result.Success)
                {
                    LogInfo("Legacy import completed from " + legacyDir +
                            " (settings=" + result.ImportedSettingsCount +
                            ", shortcuts=" + result.ImportedShortcutsCount +
                            ", voiceConfig=" + result.ImportedVoiceConfig +
                            ", vymConfig=" + result.ImportedVymConfig + ").");
                    NotifyMutated();
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                LogError("Legacy import failed: " + ex);
            }

            return result;
        }

        private void ImportLegacyMainXml(
            string legacyMainPath,
            PluginSettings settings,
            bool overwriteExisting,
            LegacyImportResult result)
        {
            XmlDocument doc = new XmlDocument();
            using (StreamReader sr = new StreamReader(legacyMainPath, Utf8NoBom))
            {
                doc.Load(sr);
            }

            XmlElement root = doc.DocumentElement;
            if (root == null) return;

            if (settings != null)
            {
                int count = 0;
                if (TryImportBool(root, "micActivateOnStart", settings.MicActivateOnStart)) count++;
                if (TryImportBool(root, "micEnabled", settings.MicEnabled)) count++;
                if (TryImportString(root, "micLabelON", settings.MicLabelOn)) count++;
                if (TryImportString(root, "micLabelOFF", settings.MicLabelOff)) count++;
                if (TryImportBool(root, "keyboardEnabled", settings.KeyboardEnabled)) count++;
                if (TryImportString(root, "keyboardLabelON", settings.KeyboardLabelOn)) count++;
                if (TryImportString(root, "keyboardLabelOFF", settings.KeyboardLabelOff)) count++;

                // Tolerate legacy typos: keyUpDeley, keybordOffsetY, playVoicceMaidPos
                if (TryImportFloat(root, "keyUpDelay", settings.KeyUpDelay) ||
                    TryImportFloat(root, "keyUpDeley", settings.KeyUpDelay)) count++;

                if (TryImportInt(root, "keyboardOffsetY", settings.NumpadOffsetY) ||
                    TryImportInt(root, "keybordOffsetY", settings.NumpadOffsetY)) count++;

                if (TryImportInt(root, "buttonSize", settings.NumpadButtonSize)) count++;
                if (TryImportInt(root, "fontSize", settings.NumpadFontSize)) count++;

                XmlNode colorNode = root.SelectSingleNode("color");
                if (colorNode != null)
                {
                    int r, g, b, a;
                    if (TryReadChildInt(colorNode, "r", out r) &&
                        TryReadChildInt(colorNode, "g", out g) &&
                        TryReadChildInt(colorNode, "b", out b) &&
                        TryReadChildInt(colorNode, "a", out a))
                    {
                        settings.NumpadBgColor.Value = new Color(
                            Mathf.Clamp01(r / 255f),
                            Mathf.Clamp01(g / 255f),
                            Mathf.Clamp01(b / 255f),
                            Mathf.Clamp01(a / 255f));
                        count++;
                    }
                }

                XmlNode skipNode = root.SelectSingleNode("keywordUpdateSkipSceneId");
                if (skipNode != null)
                {
                    List<string> ids = new List<string>();
                    foreach (XmlNode child in skipNode.ChildNodes)
                    {
                        int parsedId;
                        if (child.NodeType == XmlNodeType.Element &&
                            CompatHelpers.TryParseIntInvariant(child.InnerText, out parsedId))
                        {
                            ids.Add(parsedId.ToString(CultureInfo.InvariantCulture));
                        }
                    }
                    if (ids.Count > 0)
                    {
                        settings.KeywordUpdateSkipSceneIds.Value = string.Join(",", ids.ToArray());
                        count++;
                    }
                }

                if (TryImportBool(root, "forceVoiceYotogiCommand", settings.ForceVoiceYotogiCommand)) count++;
                if (TryImportBool(root, "keepExplanationYotogi", settings.KeepExplanationYotogi)) count++;
                if (TryImportBool(root, "keepExplanation", settings.KeepExplanation)) count++;
                if (TryImportBool(root, "useUndressManager", settings.UseUndressManager)) count++;
                if (TryImportBool(root, "useMekureController", settings.UseMekureController)) count++;

                if (TryImportBool(root, "playVoiceMaidPos", settings.PlayVoiceMaidPos) ||
                    TryImportBool(root, "playVoicceMaidPos", settings.PlayVoiceMaidPos)) count++;

                if (TryImportBool(root, "vymEnabled", settings.VymEnabled)) count++;
                if (TryImportBool(root, "vymCamMoveEnabled", settings.VymCamMoveEnabled)) count++;
                if (TryImportBool(root, "vymUnzipEnabled", settings.VymUnzipEnabled)) count++;
                if (TryImportBool(root, "vymFaceMotionEnabled", settings.VymFaceMotionEnabled)) count++;

                if (TryImportInt(root, "vymUndressLinkType", settings.VymUndressLinkType)) count++;
                if (TryImportInt(root, "vymEyeFaceLinkType", settings.VymEyeFaceLinkType)) count++;
                if (TryImportInt(root, "vymVibeLinkType", settings.VymVibeLinkType)) count++;
                if (TryImportInt(root, "vymFaceLinkType", settings.VymFaceLinkType)) count++;
                if (TryImportInt(root, "vymMotionLinkType", settings.VymMotionLinkType)) count++;

                if (TryImportFloat(root, "faceFadeTime", settings.FaceFadeTime)) count++;
                if (TryImportFloat(root, "motionFadeTime", settings.MotionFadeTime)) count++;

                settings.ConfigFile.Save();
                result.ImportedSettingsCount = count;
            }

            XmlNode menuListNode = root.SelectSingleNode("menuList");
            if (menuListNode != null && (overwriteExisting || !File.Exists(ShortcutsConfigPath)))
            {
                List<ShortcutEntry> importedShortcuts = new List<ShortcutEntry>();
                foreach (XmlNode menuNode in menuListNode.ChildNodes)
                {
                    if (menuNode.NodeType != XmlNodeType.Element) continue;

                    ShortcutEntry entry = new ShortcutEntry();
                    entry.name = ReadChildString(menuNode, "name");
                    entry.label = ReadChildString(menuNode, "label");
                    entry.key = ReadChildString(menuNode, "key");
                    entry.shift = ReadChildBool(menuNode, "shift", false);
                    entry.ctrl = ReadChildBool(menuNode, "ctrl", false);
                    entry.alt = ReadChildBool(menuNode, "alt", false);
                    entry.sceneRegex = ReadChildString(menuNode, "sceneRegex");
                    entry.sceneId = ReadChildString(menuNode, "sceneId");

                    XmlNode voiceNode = menuNode.SelectSingleNode("voice");
                    if (voiceNode != null)
                    {
                        List<string> phrases = new List<string>();
                        foreach (XmlNode pNode in voiceNode.ChildNodes)
                        {
                            if (pNode.NodeType == XmlNodeType.Element && !CompatHelpers.IsNullOrWhiteSpace(pNode.InnerText))
                            {
                                phrases.Add(pNode.InnerText.Trim());
                            }
                        }
                        entry.voice = phrases.ToArray();
                    }

                    if (!CompatHelpers.IsNullOrWhiteSpace(entry.key))
                    {
                        ushort vk;
                        if (!VirtualKeyHelper.TryParseVirtualKey(entry.key, out vk))
                        {
                            result.Warnings.Add("Unrecognized legacy shortcut key \"" + entry.key + "\" on menu \"" + entry.name + "\".");
                        }
                    }

                    importedShortcuts.Add(entry);
                }

                ShortcutsConfig = new ShortcutsConfigData { shortcuts = importedShortcuts };
                ShortcutsConfig.Normalize();
                SaveShortcutsConfig();
                result.ImportedShortcutsCount = importedShortcuts.Count;
            }
        }

        private static bool TryImportBool(XmlElement root, string nodeName, BepInEx.Configuration.ConfigEntry<bool> entry)
        {
            XmlNode node = root.SelectSingleNode(nodeName);
            if (node == null || CompatHelpers.IsNullOrWhiteSpace(node.InnerText)) return false;
            bool parsed;
            if (!bool.TryParse(node.InnerText.Trim(), out parsed)) return false;
            entry.Value = parsed;
            return true;
        }

        private static bool TryImportInt(XmlElement root, string nodeName, BepInEx.Configuration.ConfigEntry<int> entry)
        {
            XmlNode node = root.SelectSingleNode(nodeName);
            if (node == null || CompatHelpers.IsNullOrWhiteSpace(node.InnerText)) return false;
            int parsed;
            if (!CompatHelpers.TryParseIntInvariant(node.InnerText, out parsed)) return false;
            entry.Value = parsed;
            return true;
        }

        private static bool TryImportFloat(XmlElement root, string nodeName, BepInEx.Configuration.ConfigEntry<float> entry)
        {
            XmlNode node = root.SelectSingleNode(nodeName);
            if (node == null || CompatHelpers.IsNullOrWhiteSpace(node.InnerText)) return false;
            float parsed;
            if (!CompatHelpers.TryParseFloatInvariant(node.InnerText, out parsed)) return false;
            entry.Value = parsed;
            return true;
        }

        private static bool TryImportString(XmlElement root, string nodeName, BepInEx.Configuration.ConfigEntry<string> entry)
        {
            XmlNode node = root.SelectSingleNode(nodeName);
            if (node == null) return false;
            entry.Value = node.InnerText ?? string.Empty;
            return true;
        }

        private static string ReadChildString(XmlNode parent, string childName)
        {
            XmlNode child = parent.SelectSingleNode(childName);
            return child != null ? child.InnerText : null;
        }

        private static bool ReadChildBool(XmlNode parent, string childName, bool defaultVal)
        {
            XmlNode child = parent.SelectSingleNode(childName);
            if (child == null || CompatHelpers.IsNullOrWhiteSpace(child.InnerText)) return defaultVal;
            bool parsed;
            return bool.TryParse(child.InnerText.Trim(), out parsed) ? parsed : defaultVal;
        }

        private static bool TryReadChildInt(XmlNode parent, string childName, out int value)
        {
            value = 0;
            XmlNode child = parent.SelectSingleNode(childName);
            if (child == null) return false;
            return CompatHelpers.TryParseIntInvariant(child.InnerText, out value);
        }

        #endregion

        #region UI Mutation Helpers

        public void AddShortcutCommand(ShortcutEntry entry)
        {
            if (entry == null) return;
            ShortcutsConfig.Normalize();
            ShortcutsConfig.shortcuts.Add(entry);
            SaveShortcutsConfig();
            NotifyMutated();
        }

        public bool UpdateShortcutCommand(int index, ShortcutEntry entry)
        {
            if (entry == null) return false;
            ShortcutsConfig.Normalize();
            if (index < 0 || index >= ShortcutsConfig.shortcuts.Count) return false;
            ShortcutsConfig.shortcuts[index] = entry;
            SaveShortcutsConfig();
            NotifyMutated();
            return true;
        }

        public bool RemoveShortcutCommand(int index)
        {
            ShortcutsConfig.Normalize();
            if (index < 0 || index >= ShortcutsConfig.shortcuts.Count) return false;
            ShortcutsConfig.shortcuts.RemoveAt(index);
            SaveShortcutsConfig();
            NotifyMutated();
            return true;
        }

        public void AddShapeKeyCommand(ShapeKeyInfo entry)
        {
            if (entry == null) return;
            VoiceConfig.Normalize();
            VoiceConfig.shapeKeyList.Add(entry);
            SaveVoiceConfig();
            NotifyMutated();
        }

        public bool UpdateShapeKeyCommand(int index, ShapeKeyInfo entry)
        {
            if (entry == null) return false;
            VoiceConfig.Normalize();
            if (index < 0 || index >= VoiceConfig.shapeKeyList.Count) return false;
            VoiceConfig.shapeKeyList[index] = entry;
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public bool RemoveShapeKeyCommand(int index)
        {
            VoiceConfig.Normalize();
            if (index < 0 || index >= VoiceConfig.shapeKeyList.Count) return false;
            VoiceConfig.shapeKeyList.RemoveAt(index);
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public void AddShapeKeyAnimationCommand(ShapeKeyAnimationInfo entry)
        {
            if (entry == null) return;
            VoiceConfig.Normalize();
            VoiceConfig.shapeKeyAnimationList.Add(entry);
            SaveVoiceConfig();
            NotifyMutated();
        }

        public bool UpdateShapeKeyAnimationCommand(int index, ShapeKeyAnimationInfo entry)
        {
            if (entry == null) return false;
            VoiceConfig.Normalize();
            if (index < 0 || index >= VoiceConfig.shapeKeyAnimationList.Count) return false;
            VoiceConfig.shapeKeyAnimationList[index] = entry;
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public bool RemoveShapeKeyAnimationCommand(int index)
        {
            VoiceConfig.Normalize();
            if (index < 0 || index >= VoiceConfig.shapeKeyAnimationList.Count) return false;
            VoiceConfig.shapeKeyAnimationList.RemoveAt(index);
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public void AddPropCommand(PropVoiceInfo entry)
        {
            if (entry == null) return;
            VoiceConfig.Normalize();
            VoiceConfig.propVoiceList.Add(entry);
            SaveVoiceConfig();
            NotifyMutated();
        }

        public bool RemovePropCommand(int index)
        {
            VoiceConfig.Normalize();
            if (index < 0 || index >= VoiceConfig.propVoiceList.Count) return false;
            VoiceConfig.propVoiceList.RemoveAt(index);
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public void AddYotogiAlias(YotogiVoiceInfo entry)
        {
            if (entry == null) return;
            VoiceConfig.Normalize();
            VoiceConfig.yotogiVoiceList.Add(entry);
            SaveVoiceConfig();
            NotifyMutated();
        }

        public bool RemoveYotogiAlias(int index)
        {
            VoiceConfig.Normalize();
            if (index < 0 || index >= VoiceConfig.yotogiVoiceList.Count) return false;
            VoiceConfig.yotogiVoiceList.RemoveAt(index);
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public bool AddBuiltInActionPhrases(string actionKey, string[] newPhrases)
        {
            BuiltInActionDescriptor descriptor;
            if (!BuiltInVoiceActions.TryGet(actionKey, out descriptor)) return false;

            string[] cleanedNew = CompatHelpers.CleanPhrases(newPhrases);
            if (cleanedNew.Length == 0) return false;

            VoiceConfig.Normalize();
            string[] existing = descriptor.Getter(VoiceConfig) ?? new string[0];
            List<string> merged = new List<string>(existing);
            HashSet<string> seen = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

            bool changed = false;
            for (int i = 0; i < cleanedNew.Length; i++)
            {
                if (seen.Add(cleanedNew[i]))
                {
                    merged.Add(cleanedNew[i]);
                    changed = true;
                }
            }

            if (!changed) return false;

            descriptor.Setter(VoiceConfig, merged.ToArray());
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public bool RemoveBuiltInActionPhrase(string actionKey, string phrase)
        {
            BuiltInActionDescriptor descriptor;
            if (!BuiltInVoiceActions.TryGet(actionKey, out descriptor)) return false;
            if (CompatHelpers.IsNullOrWhiteSpace(phrase)) return false;

            VoiceConfig.Normalize();
            string[] existing = descriptor.Getter(VoiceConfig) ?? new string[0];
            string target = phrase.Trim();
            List<string> updated = new List<string>(existing.Length);
            bool removed = false;

            for (int i = 0; i < existing.Length; i++)
            {
                string current = existing[i];
                if (!removed && current != null && string.Equals(current.Trim(), target, StringComparison.OrdinalIgnoreCase))
                {
                    removed = true;
                    continue;
                }
                updated.Add(current);
            }

            if (!removed) return false;

            descriptor.Setter(VoiceConfig, updated.ToArray());
            SaveVoiceConfig();
            NotifyMutated();
            return true;
        }

        public bool AddVymVoiceCommand(string groupKey, VymVoiceInfo entry)
        {
            if (entry == null) return false;
            VymVoiceArrayDescriptor descriptor;
            if (!VymConfigRegistry.TryGetVoiceGroup(groupKey, out descriptor)) return false;

            VymConfig.Normalize();
            VymVoiceInfo[] existing = descriptor.Getter(VymConfig) ?? new VymVoiceInfo[0];
            List<VymVoiceInfo> list = new List<VymVoiceInfo>(existing);
            list.Add(entry);
            descriptor.Setter(VymConfig, list.ToArray());
            SaveVymConfig();
            NotifyMutated();
            return true;
        }

        public bool RemoveVymVoiceCommand(string groupKey, int index)
        {
            VymVoiceArrayDescriptor descriptor;
            if (!VymConfigRegistry.TryGetVoiceGroup(groupKey, out descriptor)) return false;

            VymConfig.Normalize();
            VymVoiceInfo[] existing = descriptor.Getter(VymConfig) ?? new VymVoiceInfo[0];
            if (index < 0 || index >= existing.Length) return false;

            List<VymVoiceInfo> list = new List<VymVoiceInfo>(existing);
            list.RemoveAt(index);
            descriptor.Setter(VymConfig, list.ToArray());
            SaveVymConfig();
            NotifyMutated();
            return true;
        }

        public bool AddVymSimplePhrases(string groupKey, string[] newPhrases)
        {
            VymSimpleArrayDescriptor descriptor;
            if (!VymConfigRegistry.TryGetSimpleGroup(groupKey, out descriptor)) return false;

            string[] cleanedNew = CompatHelpers.CleanPhrases(newPhrases);
            if (cleanedNew.Length == 0) return false;

            VymConfig.Normalize();
            string[] existing = descriptor.Getter(VymConfig) ?? new string[0];
            List<string> merged = new List<string>(existing);
            HashSet<string> seen = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

            bool changed = false;
            for (int i = 0; i < cleanedNew.Length; i++)
            {
                if (seen.Add(cleanedNew[i]))
                {
                    merged.Add(cleanedNew[i]);
                    changed = true;
                }
            }

            if (!changed) return false;

            descriptor.Setter(VymConfig, merged.ToArray());
            SaveVymConfig();
            NotifyMutated();
            return true;
        }

        public void AddVymFaceMotionCommand(VymFaceMotionInfo entry)
        {
            if (entry == null) return;
            VymConfig.Normalize();
            List<VymFaceMotionInfo> list = new List<VymFaceMotionInfo>(VymConfig.vymFaceMotion);
            list.Add(entry);
            VymConfig.vymFaceMotion = list.ToArray();
            SaveVymConfig();
            NotifyMutated();
        }

        public bool RemoveVymFaceMotionCommand(int index)
        {
            VymConfig.Normalize();
            if (index < 0 || index >= VymConfig.vymFaceMotion.Length) return false;
            List<VymFaceMotionInfo> list = new List<VymFaceMotionInfo>(VymConfig.vymFaceMotion);
            list.RemoveAt(index);
            VymConfig.vymFaceMotion = list.ToArray();
            SaveVymConfig();
            NotifyMutated();
            return true;
        }

        public void AddVymConfigCommand(VymConfigInfo entry)
        {
            if (entry == null) return;
            VymConfig.Normalize();
            List<VymConfigInfo> list = new List<VymConfigInfo>(VymConfig.vymConfig);
            list.Add(entry);
            VymConfig.vymConfig = list.ToArray();
            SaveVymConfig();
            NotifyMutated();
        }

        public bool RemoveVymConfigCommand(int index)
        {
            VymConfig.Normalize();
            if (index < 0 || index >= VymConfig.vymConfig.Length) return false;
            List<VymConfigInfo> list = new List<VymConfigInfo>(VymConfig.vymConfig);
            list.RemoveAt(index);
            VymConfig.vymConfig = list.ToArray();
            SaveVymConfig();
            NotifyMutated();
            return true;
        }

        #endregion

        #region Icon Loading (External Override + Embedded Fallback)

        public byte[] GetIconBytes(string iconName)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(iconName)) return null;
            string key = iconName.Trim();

            byte[] cached;
            if (_iconCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            // 1. Check user override in ConfigDirectory/<iconName>.png
            string fileName = key.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? key : key + ".png";
            string externalPath = Path.Combine(ConfigDirectory, fileName);
            if (File.Exists(externalPath))
            {
                try
                {
                    byte[] diskBytes = File.ReadAllBytes(externalPath);
                    if (diskBytes != null && diskBytes.Length > 0)
                    {
                        _iconCache[key] = diskBytes;
                        return diskBytes;
                    }
                }
                catch (Exception ex)
                {
                    LogWarning("Failed to read external icon " + externalPath + ": " + ex.Message);
                }
            }

            // 2. Fallback to embedded resource
            try
            {
                Assembly asm = typeof(ConfigStore).Assembly;
                string exactResource = IconResourcePrefix + fileName;
                Stream stream = asm.GetManifestResourceStream(exactResource);
                if (stream == null)
                {
                    // Case-insensitive search across manifest resources
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (string.Equals(names[i], exactResource, StringComparison.OrdinalIgnoreCase))
                        {
                            stream = asm.GetManifestResourceStream(names[i]);
                            break;
                        }
                    }
                }

                if (stream != null)
                {
                    using (stream)
                    using (MemoryStream ms = new MemoryStream())
                    {
                        byte[] buffer = new byte[4096];
                        int read;
                        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            ms.Write(buffer, 0, read);
                        }
                        byte[] embeddedBytes = ms.ToArray();
                        if (embeddedBytes.Length > 0)
                        {
                            _iconCache[key] = embeddedBytes;
                            return embeddedBytes;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogWarning("Failed to load embedded icon " + key + ": " + ex.Message);
            }

            _iconCache[key] = null;
            return null;
        }

        public void ClearIconCache()
        {
            _iconCache.Clear();
        }

        #endregion

        #region Atomic XML Serialization

        private static T DeserializeXml<T>(string path) where T : class
        {
            XmlSerializer serializer = new XmlSerializer(typeof(T));
            using (StreamReader sr = new StreamReader(path, Utf8NoBom))
            {
                return serializer.Deserialize(sr) as T;
            }
        }

        private void SerializeXmlAtomic<T>(string path, T data)
        {
            EnsureDirectoryExists();
            string tempPath = path + ".tmp";

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(T));
                using (StreamWriter sw = new StreamWriter(tempPath, false, Utf8NoBom))
                {
                    serializer.Serialize(sw, data);
                }

                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tempPath, path, null);
                    }
                    catch
                    {
                        File.Copy(tempPath, path, true);
                        File.Delete(tempPath);
                    }
                }
                else
                {
                    File.Move(tempPath, path);
                }
            }
            catch (Exception ex)
            {
                LogError("Failed to save " + path + ": " + ex);
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch
                {
                    // Ignore cleanup errors
                }
                throw;
            }
        }

        #endregion

        private void NotifyMutated()
        {
            Action handler = ConfigMutated;
            if (handler != null)
            {
                try
                {
                    handler();
                }
                catch (Exception ex)
                {
                    LogError("Error in ConfigStore.ConfigMutated handler: " + ex);
                }
            }
        }

        private void LogWarnings(string source, List<string> warnings)
        {
            if (warnings == null || warnings.Count == 0) return;
            for (int i = 0; i < warnings.Count; i++)
            {
                LogWarning("[" + source + "] " + warnings[i]);
            }
        }

        private void LogInfo(string msg)
        {
            if (_logger != null) _logger.LogInfo(msg);
        }

        private void LogWarning(string msg)
        {
            if (_logger != null) _logger.LogWarning(msg);
        }

        private void LogError(string msg)
        {
            if (_logger != null) _logger.LogError(msg);
        }
    }
}
