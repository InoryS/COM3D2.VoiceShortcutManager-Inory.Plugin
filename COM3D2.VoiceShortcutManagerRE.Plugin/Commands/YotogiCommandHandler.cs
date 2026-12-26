using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using HarmonyLib;
using UnityEngine;
using Yotogis;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Commands
{
    /// <summary>
    /// Handles live Yotogi command enumeration (New Yotogi and Old/CM3D2-compat Yotogi),
    /// Harmony hooks for immediate skill/command refresh, Yotogi mind recovery,
    /// UndressingManager lookup, and GearMenu tooltip formatting.
    /// </summary>
    public sealed class YotogiCommandHandler
    {
        private const string CommandUnitPath =
            "/UI Root/YotogiPlayPanel/CommandViewer/SkillViewer/MaskGroup/SkillGroup/CommandParent/CommandUnit";
        private const string UndressParentPath =
            "UI Root/YotogiPlayPanel/UndressingViewer/UndressingViewer/MaskGroup/UndressParent";

        // Cached reflection metadata for New Yotogi
        private static readonly FieldInfo NewCommandFactoryField =
            AccessTools.Field(typeof(YotogiPlayManager), "command_factory_");
        private static readonly FieldInfo NewUndressingMgrField =
            AccessTools.Field(typeof(YotogiPlayManager), "undressing_mgr_");
        private static readonly FieldInfo NewCommandDicField =
            AccessTools.Field(typeof(YotogiCommandFactory), "command_dic_");

        // Cached reflection metadata for Old Yotogi
        private static readonly FieldInfo OldCommandFactoryField =
            AccessTools.Field(typeof(YotogiOldPlayManager), "command_factory_");
        private static readonly FieldInfo OldUndressingMgrField =
            AccessTools.Field(typeof(YotogiOldPlayManager), "undressing_mgr_");
        private static readonly FieldInfo OldCommandDicField =
            AccessTools.Field(typeof(YotogiOldCommandFactory), "command_dic_");
        private static readonly MethodInfo OldUpdateCommandMethod =
            AccessTools.Method(typeof(YotogiOldPlayManager), "UpdateCommand", new Type[] { typeof(Maid) });

        // Lazily cached nested Command / Children FieldInfos
        private static bool _newNestedCached;
        private static bool _newChildCached;
        private static FieldInfo _newChildrenField;
        private static FieldInfo _newChildDataField;
        private static FieldInfo _newChildButtonField;
        private static FieldInfo _newChildNameLabelField;
        private static FieldInfo _newChildObjectField;
        private static FieldInfo _newChildVisibleField;

        private static bool _oldNestedCached;
        private static bool _oldChildCached;
        private static FieldInfo _oldChildrenField;
        private static FieldInfo _oldChildDataField;
        private static FieldInfo _oldChildObjectField;
        private static FieldInfo _oldChildVisibleField;

        // Active instance for static Harmony postfix dispatch
        private static YotogiCommandHandler _patchedInstance;

        private readonly ManualLogSource _logger;
        private readonly List<MethodBase> _patchedMethods = new List<MethodBase>();
        private Harmony _harmony;

        private YotogiParamBasicBar _cachedNewBasicBar;
        private YotogiOldParamBasicBar _cachedOldBasicBar;

        public event Action CommandsChanged;

        public YotogiCommandHandler(ManualLogSource logger)
        {
            _logger = logger;
        }

        public void ApplyHarmonyPatches(Harmony harmony)
        {
            if (harmony == null) return;

            RemoveHarmonyPatches();
            _harmony = harmony;
            _patchedInstance = this;

            MethodInfo postfixMethod = AccessTools.Method(typeof(YotogiCommandHandler), "OnYotogiCommandsChangedPostfix");
            if (postfixMethod == null)
            {
                LogWarning("Failed to locate OnYotogiCommandsChangedPostfix.");
                return;
            }

            HarmonyMethod postfix = new HarmonyMethod(postfixMethod);

            PatchAllOverloads(typeof(YotogiPlayManager), "UpdateCommand", postfix);
            PatchAllOverloads(typeof(YotogiCommandFactory), "UpdateCommand", postfix);
            PatchAllOverloads(typeof(YotogiCommandFactory), "AddCommand", postfix);
            PatchAllOverloads(typeof(YotogiCommandFactory), "RemoveCommand", postfix);
            PatchAllOverloads(typeof(YotogiCommandFactory), "ClearCommand", postfix);

            PatchAllOverloads(typeof(YotogiOldCommandFactory), "UpdateCommandEnabled", postfix);
            PatchAllOverloads(typeof(YotogiOldCommandFactory), "AddCommand", postfix);
            PatchAllOverloads(typeof(YotogiOldCommandFactory), "RemoveCommand", postfix);
            PatchAllOverloads(typeof(YotogiOldCommandFactory), "ClearCommand", postfix);
        }

        public void RemoveHarmonyPatches()
        {
            if (_harmony != null && _patchedMethods.Count > 0)
            {
                MethodInfo postfixMethod = AccessTools.Method(typeof(YotogiCommandHandler), "OnYotogiCommandsChangedPostfix");
                for (int i = 0; i < _patchedMethods.Count; i++)
                {
                    try
                    {
                        if (_patchedMethods[i] != null && postfixMethod != null)
                        {
                            _harmony.Unpatch(_patchedMethods[i], postfixMethod);
                        }
                    }
                    catch
                    {
                        // Best-effort unpatch
                    }
                }
            }

            _patchedMethods.Clear();
            if (ReferenceEquals(_patchedInstance, this))
            {
                _patchedInstance = null;
            }
            _harmony = null;
        }

        private void PatchAllOverloads(Type targetType, string methodName, HarmonyMethod postfix)
        {
            if (targetType == null || _harmony == null) return;

            try
            {
                MethodInfo[] methods = targetType.GetMethods(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                bool foundAny = false;
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method != null && string.Equals(method.Name, methodName, StringComparison.Ordinal))
                    {
                        foundAny = true;
                        try
                        {
                            _harmony.Patch(method, null, postfix);
                            _patchedMethods.Add(method);
                        }
                        catch (Exception ex)
                        {
                            LogWarning("Failed to patch " + targetType.Name + "." + methodName + ": " + ex.Message);
                        }
                    }
                }

                if (!foundAny)
                {
                    MethodInfo fallback = AccessTools.Method(targetType, methodName);
                    if (fallback != null)
                    {
                        _harmony.Patch(fallback, null, postfix);
                        _patchedMethods.Add(fallback);
                    }
                }
            }
            catch (Exception ex)
            {
                LogWarning("Error inspecting " + targetType.Name + "." + methodName + ": " + ex.Message);
            }
        }

        private static void OnYotogiCommandsChangedPostfix()
        {
            YotogiCommandHandler instance = _patchedInstance;
            if (instance != null)
            {
                instance.NotifyCommandsChanged();
            }
        }

        private void NotifyCommandsChanged()
        {
            Action handler = CommandsChanged;
            if (handler == null) return;

            try
            {
                handler();
            }
            catch (Exception ex)
            {
                LogWarning("Error in Yotogi CommandsChanged callback: " + ex.Message);
            }
        }

        /// <summary>
        /// Hybrid live Yotogi command scanner.
        /// Primary: reflects YotogiPlayManager / YotogiOldPlayManager command_factory_ &amp; command_dic_.
        /// Fallback: walks CommandUnit UI tree.
        /// </summary>
        public List<LiveYotogiCommandInfo> ScanLiveCommands(out string activeSkillName)
        {
            activeSkillName = string.Empty;
            List<LiveYotogiCommandInfo> result = new List<LiveYotogiCommandInfo>();

            bool hasNew = false;
            bool hasOld = false;
            try
            {
                hasNew = YotogiManager.instans != null;
                hasOld = !hasNew && YotogiOldManager.instans != null;
            }
            catch
            {
                return result;
            }

            if (!hasNew && !hasOld)
            {
                return result;
            }

            // Read active skill name from New Yotogi if available
            if (hasNew)
            {
                try
                {
                    if (YotogiManager.instans.playing_skill != null &&
                        YotogiManager.instans.playing_skill.skill_pair != null &&
                        YotogiManager.instans.playing_skill.skill_pair.base_data != null)
                    {
                        activeSkillName = YotogiManager.instans.playing_skill.skill_pair.base_data.name ?? string.Empty;
                    }
                }
                catch
                {
                    // Ignore transient state
                }
            }

            // Read skill header from CommandUnit if still empty (always present in both New & Old Yotogi)
            GameObject commandUnit = null;
            if (CompatHelpers.IsNullOrWhiteSpace(activeSkillName))
            {
                commandUnit = GameObject.Find(CommandUnitPath);
                if (commandUnit != null)
                {
                    string headerSkill = ReadSkillHeaderFromCommandUnit(commandUnit);
                    if (!CompatHelpers.IsNullOrWhiteSpace(headerSkill))
                    {
                        activeSkillName = headerSkill;
                    }
                }
            }

            // Primary: reflect command_factory_ & command_dic_
            try
            {
                if (hasNew && YotogiManager.instans.play_mgr != null)
                {
                    ScanFromNewCommandFactory(YotogiManager.instans.play_mgr, activeSkillName, result);
                }
                else if (hasOld && YotogiOldManager.instans.play_mgr != null)
                {
                    ScanFromOldCommandFactory(YotogiOldManager.instans.play_mgr, activeSkillName, result);
                }
            }
            catch (Exception ex)
            {
                LogDebug("Primary Yotogi reflection scan failed, falling back to UI tree: " + ex.Message);
            }

            // Fallback: walk CommandUnit UI tree if reflection yielded nothing
            if (result.Count == 0)
            {
                if (commandUnit == null)
                {
                    commandUnit = GameObject.Find(CommandUnitPath);
                }

                if (commandUnit != null)
                {
                    ScanFromCommandUnitTree(commandUnit, ref activeSkillName, result);
                }
            }

            return result;
        }

        private void ScanFromNewCommandFactory(
            YotogiPlayManager playMgr,
            string activeSkillName,
            List<LiveYotogiCommandInfo> output)
        {
            if (playMgr == null || NewCommandFactoryField == null || NewCommandDicField == null) return;

            YotogiCommandFactory factory = NewCommandFactoryField.GetValue(playMgr) as YotogiCommandFactory;
            if (factory == null) return;

            IDictionary commandDic = NewCommandDicField.GetValue(factory) as IDictionary;
            if (commandDic == null || commandDic.Count == 0) return;

            HashSet<UIButton> seenButtons = new HashSet<UIButton>();

            foreach (DictionaryEntry entry in commandDic)
            {
                string groupKey = entry.Key as string ?? string.Empty;
                object commandObj = entry.Value;
                if (commandObj == null) continue;

                EnsureNewNestedFields(commandObj.GetType());
                if (_newChildrenField == null) continue;

                Array children = _newChildrenField.GetValue(commandObj) as Array;
                if (children == null) continue;

                for (int i = 0; i < children.Length; i++)
                {
                    object child = children.GetValue(i);
                    if (child == null) continue;

                    EnsureNewChildFields(child.GetType());

                    GameObject go = _newChildObjectField != null ? _newChildObjectField.GetValue(child) as GameObject : null;
                    bool visible = _newChildVisibleField == null || Convert.ToBoolean(_newChildVisibleField.GetValue(child));
                    if (!visible || go == null || !go.activeInHierarchy) continue;

                    UIButton button = _newChildButtonField != null ? _newChildButtonField.GetValue(child) as UIButton : null;
                    if (button == null) button = go.GetComponent<UIButton>();
                    if (button == null || !seenButtons.Add(button)) continue;

                    string internalName = string.Empty;
                    string groupName = groupKey;

                    Skill.Data.Command.Data cmdData = _newChildDataField != null
                        ? _newChildDataField.GetValue(child) as Skill.Data.Command.Data
                        : null;
                    if (cmdData != null && cmdData.basic != null)
                    {
                        internalName = cmdData.basic.name ?? string.Empty;
                        if (!CompatHelpers.IsNullOrWhiteSpace(cmdData.basic.group_name))
                        {
                            groupName = cmdData.basic.group_name;
                        }
                    }

                    if (CompatHelpers.IsNullOrWhiteSpace(internalName))
                    {
                        internalName = ExtractCommandNameFromObject(go.name);
                    }

                    if (CompatHelpers.IsNullOrWhiteSpace(internalName)) continue;

                    UILabel nameLabel = _newChildNameLabelField != null
                        ? _newChildNameLabelField.GetValue(child) as UILabel
                        : null;
                    if (nameLabel == null) nameLabel = go.GetComponentInChildren<UILabel>();

                    string displayLabel = (nameLabel != null && !CompatHelpers.IsNullOrWhiteSpace(nameLabel.text))
                        ? nameLabel.text.Trim()
                        : internalName;

                    output.Add(CreateLiveCommandInfo(
                        internalName,
                        displayLabel,
                        groupName,
                        activeSkillName,
                        button,
                        true));
                }
            }
        }

        private void ScanFromOldCommandFactory(
            YotogiOldPlayManager playMgr,
            string activeSkillName,
            List<LiveYotogiCommandInfo> output)
        {
            if (playMgr == null || OldCommandFactoryField == null || OldCommandDicField == null) return;

            YotogiOldCommandFactory factory = OldCommandFactoryField.GetValue(playMgr) as YotogiOldCommandFactory;
            if (factory == null) return;

            IDictionary commandDic = OldCommandDicField.GetValue(factory) as IDictionary;
            if (commandDic == null || commandDic.Count == 0) return;

            HashSet<UIButton> seenButtons = new HashSet<UIButton>();

            foreach (DictionaryEntry entry in commandDic)
            {
                string groupKey = entry.Key as string ?? string.Empty;
                object commandObj = entry.Value;
                if (commandObj == null) continue;

                EnsureOldNestedFields(commandObj.GetType());
                if (_oldChildrenField == null) continue;

                Array children = _oldChildrenField.GetValue(commandObj) as Array;
                if (children == null) continue;

                for (int i = 0; i < children.Length; i++)
                {
                    object child = children.GetValue(i);
                    if (child == null) continue;

                    EnsureOldChildFields(child.GetType());

                    GameObject go = _oldChildObjectField != null ? _oldChildObjectField.GetValue(child) as GameObject : null;
                    bool visible = _oldChildVisibleField == null || Convert.ToBoolean(_oldChildVisibleField.GetValue(child));
                    if (!visible || go == null || !go.activeInHierarchy) continue;

                    UIButton button = go.GetComponent<UIButton>();
                    if (button == null || !seenButtons.Add(button)) continue;

                    string internalName = string.Empty;
                    string groupName = groupKey;

                    Skill.Old.Data.Command.Data cmdData = _oldChildDataField != null
                        ? _oldChildDataField.GetValue(child) as Skill.Old.Data.Command.Data
                        : null;
                    if (cmdData != null && cmdData.basic != null)
                    {
                        internalName = cmdData.basic.name ?? string.Empty;
                        if (!CompatHelpers.IsNullOrWhiteSpace(cmdData.basic.group_name))
                        {
                            groupName = cmdData.basic.group_name;
                        }
                    }

                    if (CompatHelpers.IsNullOrWhiteSpace(internalName))
                    {
                        internalName = ExtractCommandNameFromObject(go.name);
                    }

                    if (CompatHelpers.IsNullOrWhiteSpace(internalName)) continue;

                    UILabel nameLabel = go.GetComponentInChildren<UILabel>();
                    string displayLabel = (nameLabel != null && !CompatHelpers.IsNullOrWhiteSpace(nameLabel.text))
                        ? nameLabel.text.Trim()
                        : internalName;

                    output.Add(CreateLiveCommandInfo(
                        internalName,
                        displayLabel,
                        groupName,
                        activeSkillName,
                        button,
                        true));
                }
            }
        }

        private void ScanFromCommandUnitTree(
            GameObject commandUnit,
            ref string activeSkillName,
            List<LiveYotogiCommandInfo> output)
        {
            if (commandUnit == null) return;

            string currentGroup = string.Empty;
            HashSet<UIButton> seenButtons = new HashSet<UIButton>();

            foreach (Transform child in commandUnit.transform)
            {
                if (child == null || !child.gameObject.activeInHierarchy) continue;

                string objName = child.name ?? string.Empty;
                if (objName.StartsWith("-", StringComparison.Ordinal))
                {
                    string parsedSkill = objName.Substring(1);
                    if (!CompatHelpers.IsNullOrWhiteSpace(parsedSkill))
                    {
                        if (CompatHelpers.IsNullOrWhiteSpace(activeSkillName))
                        {
                            activeSkillName = parsedSkill;
                        }
                        currentGroup = parsedSkill;
                    }
                    continue;
                }

                if (!objName.StartsWith("cm:", StringComparison.Ordinal)) continue;

                UIButton button = child.GetComponent<UIButton>();
                if (button == null || !seenButtons.Add(button)) continue;

                string internalName = objName.Substring(3);
                if (CompatHelpers.IsNullOrWhiteSpace(internalName)) continue;

                UILabel label = child.GetComponentInChildren<UILabel>();
                string displayLabel = (label != null && !CompatHelpers.IsNullOrWhiteSpace(label.text))
                    ? label.text.Trim()
                    : internalName;

                output.Add(CreateLiveCommandInfo(
                    internalName,
                    displayLabel,
                    currentGroup,
                    activeSkillName,
                    button,
                    true));
            }
        }

        private static string ReadSkillHeaderFromCommandUnit(GameObject commandUnit)
        {
            if (commandUnit == null) return string.Empty;
            foreach (Transform child in commandUnit.transform)
            {
                if (child == null) continue;
                string objName = child.name;
                if (!string.IsNullOrEmpty(objName) && objName.StartsWith("-", StringComparison.Ordinal))
                {
                    return objName.Substring(1);
                }
            }
            return string.Empty;
        }

        private static string ExtractCommandNameFromObject(string objName)
        {
            if (string.IsNullOrEmpty(objName)) return string.Empty;
            if (objName.StartsWith("cm:", StringComparison.Ordinal))
            {
                return objName.Substring(3);
            }
            return objName;
        }

        private LiveYotogiCommandInfo CreateLiveCommandInfo(
            string internalName,
            string displayLabel,
            string groupName,
            string skillName,
            UIButton button,
            bool visible)
        {
            UIButton capturedButton = button;
            string capturedName = internalName;

            return new LiveYotogiCommandInfo
            {
                InternalName = internalName,
                DisplayLabel = displayLabel,
                GroupName = groupName ?? string.Empty,
                SkillName = skillName ?? string.Empty,
                Button = capturedButton,
                IsEnabled = capturedButton != null && capturedButton.isEnabled,
                Visible = visible,
                Invoke = () => ExecuteButton(capturedButton, capturedName, false),
                ForceInvoke = () => ExecuteButton(capturedButton, capturedName, true)
            };
        }

        private void ExecuteButton(UIButton button, string commandName, bool force)
        {
            if (button == null || button.gameObject == null) return;
            if (!force && !button.isEnabled) return;

            bool wasEnabled = button.isEnabled;
            try
            {
                if (force && !wasEnabled)
                {
                    button.isEnabled = true;
                }

                if (button.onClick != null && button.onClick.Count > 0)
                {
                    EventDelegate.Execute(button.onClick);
                }
                else
                {
                    button.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
                }

                LogDebug("Executed Yotogi command: " + commandName + (force && !wasEnabled ? " (forced)" : string.Empty));
            }
            catch (Exception ex)
            {
                LogError("Failed to execute Yotogi command '" + commandName + "': " + ex.Message);
            }
            finally
            {
                if (force && !wasEnabled && button != null)
                {
                    try
                    {
                        button.isEnabled = false;
                    }
                    catch
                    {
                        // Ignore if button was destroyed by command execution
                    }
                }
            }
        }

        /// <summary>
        /// Safely restores the active Yotogi maid's mind parameter (clamped to maxMind),
        /// refreshes YotogiParamBasicBar / YotogiOldParamBasicBar, and calls play_mgr.UpdateCommand().
        /// </summary>
        public void RecoverYotogiMind(int amount = 100)
        {
            try
            {
                if (YotogiManager.instans != null && YotogiManager.instans.maid != null)
                {
                    Maid maid = YotogiManager.instans.maid;
                    if (maid.status == null) return;

                    maid.status.currentMind = Math.Min(maid.status.maxMind, maid.status.currentMind + amount);

                    if (_cachedNewBasicBar == null)
                    {
                        _cachedNewBasicBar = UnityEngine.Object.FindObjectOfType(typeof(YotogiParamBasicBar)) as YotogiParamBasicBar;
                    }

                    if (_cachedNewBasicBar != null)
                    {
                        _cachedNewBasicBar.SetMaxMind(maid.status.maxMind);
                        _cachedNewBasicBar.SetCurrentMind(maid.status.currentMind, false);
                    }

                    if (YotogiManager.instans.play_mgr != null)
                    {
                        YotogiManager.instans.play_mgr.UpdateCommand();
                    }

                    LogDebug("Recovered Yotogi mind +" + amount + " -> " + maid.status.currentMind + "/" + maid.status.maxMind);
                    return;
                }

                if (YotogiOldManager.instans != null && YotogiOldManager.instans.maid != null)
                {
                    Maid maid = YotogiOldManager.instans.maid;
                    if (maid.status == null) return;

                    maid.status.currentMind = Math.Min(maid.status.maxMind, maid.status.currentMind + amount);

                    if (_cachedOldBasicBar == null)
                    {
                        _cachedOldBasicBar = UnityEngine.Object.FindObjectOfType(typeof(YotogiOldParamBasicBar)) as YotogiOldParamBasicBar;
                    }

                    if (_cachedOldBasicBar != null)
                    {
                        _cachedOldBasicBar.SetMaxMind(maid.status.maxMind);
                        _cachedOldBasicBar.SetCurrentMind(maid.status.currentMind, false);
                    }

                    if (YotogiOldManager.instans.play_mgr != null && OldUpdateCommandMethod != null)
                    {
                        OldUpdateCommandMethod.Invoke(YotogiOldManager.instans.play_mgr, new object[] { maid });
                    }

                    LogDebug("Recovered Old Yotogi mind +" + amount + " -> " + maid.status.currentMind + "/" + maid.status.maxMind);
                }
            }
            catch (Exception ex)
            {
                LogError("RecoverYotogiMind failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Reads the cached undressing_mgr_ field from YotogiPlayManager / YotogiOldPlayManager,
        /// with GameObject.Find fallback.
        /// </summary>
        public UndressingManager GetUndressingManager()
        {
            try
            {
                if (YotogiManager.instans != null &&
                    YotogiManager.instans.play_mgr != null &&
                    YotogiManager.instans.play_mgr.playingSkill != null)
                {
                    if (NewUndressingMgrField != null)
                    {
                        UndressingManager mgr = NewUndressingMgrField.GetValue(YotogiManager.instans.play_mgr) as UndressingManager;
                        if (mgr != null) return mgr;
                    }

                    GameObject obj = GameObject.Find(UndressParentPath);
                    if (obj != null) return obj.GetComponent<UndressingManager>();
                }
                else if (YotogiOldManager.instans != null && YotogiOldManager.instans.play_mgr != null)
                {
                    if (OldUndressingMgrField != null)
                    {
                        UndressingManager mgr = OldUndressingMgrField.GetValue(YotogiOldManager.instans.play_mgr) as UndressingManager;
                        if (mgr != null) return mgr;
                    }

                    GameObject obj = GameObject.Find(UndressParentPath);
                    if (obj != null) return obj.GetComponent<UndressingManager>();
                }
            }
            catch (Exception ex)
            {
                LogDebug("GetUndressingManager failed: " + ex.Message);
            }

            return null;
        }

        /// <summary>
        /// Formats a clean multi-line tooltip summary for the GearMenu Mic hover tooltip.
        /// </summary>
        public string BuildYotogiTooltipSummary(List<VoiceCommandItem> yotogiItems)
        {
            if (yotogiItems == null || yotogiItems.Count == 0) return string.Empty;

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < yotogiItems.Count; i++)
            {
                VoiceCommandItem item = yotogiItems[i];
                if (item == null || !item.IsAvailableInCurrentScene) continue;

                sb.Append("\n【 ").Append(item.DisplayName).Append(" 】");
                if (!item.IsEnabled)
                {
                    sb.Append(" [×]");
                }

                if (item.Phrases != null && item.Phrases.Count > 0)
                {
                    sb.Append("\n  → ");
                    for (int j = 0; j < item.Phrases.Count; j++)
                    {
                        if (j > 0) sb.Append("  |  ");
                        sb.Append(item.Phrases[j]);
                    }
                    sb.Append("  ");
                }
                else
                {
                    sb.Append("\n");
                }
            }

            return sb.ToString();
        }

        private static void EnsureNewNestedFields(Type commandType)
        {
            if (_newNestedCached || commandType == null) return;
            _newChildrenField = AccessTools.Field(commandType, "children");
            _newNestedCached = true;
        }

        private static void EnsureNewChildFields(Type childType)
        {
            if (_newChildCached || childType == null) return;
            _newChildDataField = AccessTools.Field(childType, "data");
            _newChildButtonField = AccessTools.Field(childType, "button");
            _newChildNameLabelField = AccessTools.Field(childType, "nameLabel");
            _newChildObjectField = AccessTools.Field(childType, "this_object");
            _newChildVisibleField = AccessTools.Field(childType, "visible");
            _newChildCached = true;
        }

        private static void EnsureOldNestedFields(Type commandType)
        {
            if (_oldNestedCached || commandType == null) return;
            _oldChildrenField = AccessTools.Field(commandType, "children");
            _oldNestedCached = true;
        }

        private static void EnsureOldChildFields(Type childType)
        {
            if (_oldChildCached || childType == null) return;
            _oldChildDataField = AccessTools.Field(childType, "data");
            _oldChildObjectField = AccessTools.Field(childType, "this_object");
            _oldChildVisibleField = AccessTools.Field(childType, "visible");
            _oldChildCached = true;
        }

        private void LogDebug(string message)
        {
            if (_logger != null) _logger.LogDebug(message);
        }

        private void LogWarning(string message)
        {
            if (_logger != null) _logger.LogWarning(message);
        }

        private void LogError(string message)
        {
            if (_logger != null) _logger.LogError(message);
        }
    }
}
