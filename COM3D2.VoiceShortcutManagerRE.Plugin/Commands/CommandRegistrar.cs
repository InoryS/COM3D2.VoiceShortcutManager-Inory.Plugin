using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Commands
{
    /// <summary>
    /// Populates VoiceCommandRegistry across all 8 VoiceCommandCategory groups in priority order,
    /// computing accurate scene availability, live targets, and UI metadata for every command.
    /// </summary>
    public sealed class CommandRegistrar
    {
        private static readonly object DefaultYotogiLock = new object();
        private static HashSet<string> _defaultYotogiSignatures;

        private readonly ManualLogSource _logger;
        private readonly PluginSettings _settings;
        private readonly ConfigStore _configStore;
        private readonly SceneContext _sceneContext;
        private readonly YotogiCommandHandler _yotogiHandler;
        private readonly ClothingCommandHandler _clothingHandler;
        private readonly FaceAndSystemCommandHandler _faceSystemHandler;
        private readonly VymBridge _vymBridge;
        private readonly ShapeKeyManager _shapeKeyManager;
        private readonly MonoBehaviour _coroutineHost;

        public CommandRegistrar(
            ManualLogSource logger,
            PluginSettings settings,
            ConfigStore configStore,
            SceneContext sceneContext,
            YotogiCommandHandler yotogiHandler,
            ClothingCommandHandler clothingHandler,
            FaceAndSystemCommandHandler faceSystemHandler,
            VymBridge vymBridge,
            ShapeKeyManager shapeKeyManager,
            MonoBehaviour coroutineHost)
        {
            _logger = logger;
            _settings = settings;
            _configStore = configStore;
            _sceneContext = sceneContext;
            _yotogiHandler = yotogiHandler;
            _clothingHandler = clothingHandler;
            _faceSystemHandler = faceSystemHandler;
            _vymBridge = vymBridge;
            _shapeKeyManager = shapeKeyManager;
            _coroutineHost = coroutineHost;
        }

        public void PopulateRegistry(VoiceCommandRegistry registry)
        {
            if (registry == null) return;

            registry.Clear();

            // Registration order defines first-wins priority when phrases overlap:
            // Shortcuts -> System/ADV -> Yotogi -> Eye/Head -> Clothing/Acc/Half-Undress/Man -> Props -> ShapeKeys -> VYM -> Test
            RegisterShortcuts(registry);
            RegisterSystemCommands(registry);
            RegisterYotogiCommands(registry);
            RegisterEyeAndHeadCommands(registry);
            RegisterClothingAndManCommands(registry);
            RegisterPropCommands(registry);
            RegisterShapeKeyCommands(registry);
            RegisterVymCommands(registry);
            RegisterOptionalTestCommand(registry);

            bool onlyCurrentScene = _settings == null || _settings.OnlyRegisterCurrentSceneCommands.Value;
            registry.RebuildPhraseMap(onlyCurrentScene);
        }

        // ------------------------------------------------------------------
        // 1. Shortcuts
        // ------------------------------------------------------------------

        private void RegisterShortcuts(VoiceCommandRegistry registry)
        {
            if (_configStore == null || _configStore.ShortcutsConfig == null || _configStore.ShortcutsConfig.shortcuts == null)
            {
                return;
            }

            List<ShortcutEntry> shortcuts = _configStore.ShortcutsConfig.shortcuts;
            for (int i = 0; i < shortcuts.Count; i++)
            {
                ShortcutEntry entry = shortcuts[i];
                if (entry == null) continue;

                ShortcutEntry captured = entry;
                bool validForScene = _sceneContext != null && _sceneContext.IsShortcutValidForScene(captured);
                string combo = VirtualKeyHelper.FormatKeyCombo(captured.key, captured.shift, captured.ctrl, captured.alt);
                string displayName = !CompatHelpers.IsNullOrWhiteSpace(captured.label)
                    ? captured.label.Trim()
                    : (!CompatHelpers.IsNullOrWhiteSpace(captured.name) ? captured.name.Trim() : combo);

                string sceneFilterDesc = BuildShortcutSceneDescription(captured);

                registry.Register(new VoiceCommandItem
                {
                    Id = "shortcut:" + i,
                    Category = VoiceCommandCategory.Shortcuts,
                    DisplayName = displayName,
                    Description = sceneFilterDesc,
                    TargetSummary = combo,
                    Phrases = ToPhraseList(captured.voice),
                    IsAvailableInCurrentScene = validForScene,
                    UnavailableReason = validForScene ? string.Empty : "Scene mismatch",
                    IsCustom = true,
                    IsEnabled = !CompatHelpers.IsNullOrWhiteSpace(captured.key),
                    SourceType = "Shortcut",
                    SourceKey = captured.name ?? string.Empty,
                    SourceIndex = i,
                    Execute = () => _faceSystemHandler.ExecuteShortcut(_coroutineHost, captured)
                });
            }
        }

        private static string BuildShortcutSceneDescription(ShortcutEntry entry)
        {
            List<string> parts = new List<string>();
            if (!CompatHelpers.IsNullOrWhiteSpace(entry.sceneRegex))
            {
                parts.Add("Scene: " + entry.sceneRegex.Trim());
            }
            if (!CompatHelpers.IsNullOrWhiteSpace(entry.sceneId))
            {
                parts.Add("SceneId: " + entry.sceneId.Trim());
            }
            return parts.Count > 0 ? string.Join(" | ", parts.ToArray()) : "All scenes";
        }

        // ------------------------------------------------------------------
        // 2. System / ADV / Self-Config
        // ------------------------------------------------------------------

        private void RegisterSystemCommands(VoiceCommandRegistry registry)
        {
            VoiceConfigData voiceCfg = _configStore != null ? _configStore.VoiceConfig : null;
            if (voiceCfg == null) return;

            bool hasAdv = _sceneContext != null && _sceneContext.HasAdvMessageWindow;
            bool hasBacklog = _sceneContext != null && _sceneContext.HasVoicedBacklog;
            bool isYotogiPlaying = _sceneContext != null && _sceneContext.IsYotogiPlaying;
            bool configAvailable = _sceneContext != null && (_sceneContext.HasVym || _sceneContext.VisibleMaidCount > 0);

            RegisterBuiltIn(
                registry,
                "autoModeOn",
                VoiceCommandCategory.System,
                "ADV Auto Mode ON",
                "Enable ADV script auto-advance",
                "ADV",
                voiceCfg.autoModeOn,
                hasAdv,
                hasAdv ? string.Empty : "No ADV window",
                () => _faceSystemHandler.SetAutoMode(true));

            RegisterBuiltIn(
                registry,
                "autoModeOff",
                VoiceCommandCategory.System,
                "ADV Auto Mode OFF",
                "Disable ADV script auto-advance",
                "ADV",
                voiceCfg.autoModeOff,
                hasAdv,
                hasAdv ? string.Empty : "No ADV window",
                () => _faceSystemHandler.SetAutoMode(false));

            RegisterBuiltIn(
                registry,
                "playVoice",
                VoiceCommandCategory.System,
                "Replay Latest Voice",
                "Replay the latest voiced line in ADV backlog",
                "Backlog",
                voiceCfg.playVoice,
                hasBacklog,
                hasBacklog ? string.Empty : "No voiced backlog",
                () => _faceSystemHandler.PlayBacklogVoice(0));

            RegisterBuiltIn(
                registry,
                "playVoiceBefore",
                VoiceCommandCategory.System,
                "Replay Previous Voice",
                "Replay the second-most-recent voiced line in ADV backlog",
                "Backlog",
                voiceCfg.playVoiceBefore,
                hasBacklog,
                hasBacklog ? string.Empty : "No voiced backlog",
                () => _faceSystemHandler.PlayBacklogVoice(1));

            RegisterBuiltIn(
                registry,
                "yotogiParamMind",
                VoiceCommandCategory.System,
                "Yotogi Mind Recovery (+100)",
                "Restore +100 mind to active Yotogi maid and refresh commands",
                "Yotogi",
                voiceCfg.yotogiParamMind,
                isYotogiPlaying,
                isYotogiPlaying ? string.Empty : "Not in Yotogi play",
                () => _yotogiHandler.RecoverYotogiMind(100));

            if (voiceCfg.config != null)
            {
                for (int i = 0; i < voiceCfg.config.Length; i++)
                {
                    ConfigInfo info = voiceCfg.config[i];
                    if (info == null) continue;

                    ConfigInfo captured = info;
                    string label = (captured.name ?? "Setting") + " = " + (captured.value ?? string.Empty);

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "sysconfig:" + i,
                        Category = VoiceCommandCategory.System,
                        DisplayName = "Config: " + label,
                        Description = "Dynamically adjust plugin setting",
                        TargetSummary = label,
                        Phrases = ToPhraseList(captured.voice),
                        IsAvailableInCurrentScene = configAvailable,
                        UnavailableReason = configAvailable ? string.Empty : "Requires VYM or visible maid",
                        IsCustom = false,
                        IsEnabled = true,
                        SourceType = "Config",
                        SourceKey = captured.name ?? string.Empty,
                        SourceIndex = i,
                        Execute = () => _faceSystemHandler.ApplyPluginConfig(captured)
                    });
                }
            }
        }

        // ------------------------------------------------------------------
        // 3. Yotogi (Live Active Commands + User-Added Custom Aliases)
        // ------------------------------------------------------------------

        private struct IndexedYotogiAlias
        {
            public int Index;
            public YotogiVoiceInfo Info;
            public bool IsCustom;
        }

        private void RegisterYotogiCommands(VoiceCommandRegistry registry)
        {
            VoiceConfigData voiceCfg = _configStore != null ? _configStore.VoiceConfig : null;
            List<YotogiVoiceInfo> allAliases = voiceCfg != null && voiceCfg.yotogiVoiceList != null
                ? voiceCfg.yotogiVoiceList
                : new List<YotogiVoiceInfo>();

            EnsureDefaultYotogiSignatures();

            Dictionary<string, List<IndexedYotogiAlias>> aliasMap =
                new Dictionary<string, List<IndexedYotogiAlias>>(StringComparer.Ordinal);
            List<IndexedYotogiAlias> customAliases = new List<IndexedYotogiAlias>();

            for (int i = 0; i < allAliases.Count; i++)
            {
                YotogiVoiceInfo info = allAliases[i];
                if (info == null || CompatHelpers.IsNullOrWhiteSpace(info.command)) continue;

                string cmdKey = info.command.Trim();
                bool isCustom = !_defaultYotogiSignatures.Contains(BuildYotogiSignature(info));
                IndexedYotogiAlias indexed = new IndexedYotogiAlias
                {
                    Index = i,
                    Info = info,
                    IsCustom = isCustom
                };

                List<IndexedYotogiAlias> bucket;
                if (!aliasMap.TryGetValue(cmdKey, out bucket))
                {
                    bucket = new List<IndexedYotogiAlias>();
                    aliasMap.Add(cmdKey, bucket);
                }
                bucket.Add(indexed);

                if (isCustom)
                {
                    customAliases.Add(indexed);
                }
            }

            HashSet<int> matchedCustomIndices = new HashSet<int>();
            bool isYotogiPlaying = _sceneContext != null && _sceneContext.IsYotogiPlaying;
            List<LiveYotogiCommandInfo> liveCommands = _sceneContext != null ? _sceneContext.ActiveYotogiCommands : null;
            string activeSkillName = _sceneContext != null ? (_sceneContext.YotogiSkillName ?? string.Empty) : string.Empty;
            bool allowForce = _settings != null && _settings.ForceVoiceYotogiCommand.Value;

            if (isYotogiPlaying && liveCommands != null && liveCommands.Count > 0)
            {
                for (int i = 0; i < liveCommands.Count; i++)
                {
                    LiveYotogiCommandInfo liveCmd = liveCommands[i];
                    if (liveCmd == null || CompatHelpers.IsNullOrWhiteSpace(liveCmd.InternalName)) continue;

                    string internalName = liveCmd.InternalName;
                    string cmdSkillName = !CompatHelpers.IsNullOrWhiteSpace(liveCmd.SkillName)
                        ? liveCmd.SkillName
                        : activeSkillName;

                    List<string> phrases = new List<string>();
                    bool addRawCommand = true;
                    IndexedYotogiAlias? matchedAlias = null;

                    List<IndexedYotogiAlias> candidates;
                    if (aliasMap.TryGetValue(internalName, out candidates))
                    {
                        // Pass 1: User-added custom aliases take priority (most recently added first, skill-specific before generic).
                        IndexedYotogiAlias? customGenericFallback = null;
                        for (int c = candidates.Count - 1; c >= 0; c--)
                        {
                            IndexedYotogiAlias candidate = candidates[c];
                            if (!candidate.IsCustom) continue;

                            if (CompatHelpers.IsNullOrWhiteSpace(candidate.Info.skill))
                            {
                                if (!customGenericFallback.HasValue)
                                {
                                    customGenericFallback = candidate;
                                }
                            }
                            else if (CompatHelpers.SafeRegexIsMatch(cmdSkillName, candidate.Info.skill))
                            {
                                matchedAlias = candidate;
                                break;
                            }
                        }

                        if (!matchedAlias.HasValue && customGenericFallback.HasValue)
                        {
                            matchedAlias = customGenericFallback;
                        }

                        // Pass 2: Built-in default aliases in legacy priority order (first matching skill regex wins, else generic).
                        if (!matchedAlias.HasValue)
                        {
                            for (int c = 0; c < candidates.Count; c++)
                            {
                                IndexedYotogiAlias candidate = candidates[c];
                                if (candidate.IsCustom) continue;

                                if (CompatHelpers.IsNullOrWhiteSpace(candidate.Info.skill))
                                {
                                    matchedAlias = candidate;
                                }
                                else if (CompatHelpers.SafeRegexIsMatch(cmdSkillName, candidate.Info.skill))
                                {
                                    matchedAlias = candidate;
                                    break;
                                }
                            }
                        }
                    }

                    if (matchedAlias.HasValue && matchedAlias.Value.Info.alias != null)
                    {
                        if (matchedAlias.Value.IsCustom)
                        {
                            matchedCustomIndices.Add(matchedAlias.Value.Index);
                        }

                        string[] aliases = matchedAlias.Value.Info.alias;
                        for (int a = 0; a < aliases.Length; a++)
                        {
                            string alias = aliases[a];
                            if (string.IsNullOrEmpty(alias))
                            {
                                // Legacy rule: empty/null alias suppresses raw command registration
                                addRawCommand = false;
                            }
                            else if (!CompatHelpers.IsNullOrWhiteSpace(alias))
                            {
                                phrases.Add(alias.Trim());
                            }
                        }
                    }

                    if (addRawCommand)
                    {
                        string cleanedRaw = StripYotogiBrackets(internalName);
                        if (!CompatHelpers.IsNullOrWhiteSpace(cleanedRaw))
                        {
                            phrases.Add(cleanedRaw);
                        }
                    }

                    LiveYotogiCommandInfo capturedCmd = liveCmd;
                    bool effectiveEnabled = capturedCmd.IsEnabled || allowForce;

                    string displayName = !CompatHelpers.IsNullOrWhiteSpace(capturedCmd.DisplayLabel)
                        ? capturedCmd.DisplayLabel
                        : internalName;
                    string description = !string.Equals(displayName, internalName, StringComparison.Ordinal)
                        ? internalName
                        : cmdSkillName;

                    string targetSummary = !CompatHelpers.IsNullOrWhiteSpace(capturedCmd.GroupName)
                        ? capturedCmd.GroupName
                        : cmdSkillName;
                    if (!capturedCmd.IsEnabled)
                    {
                        targetSummary = CompatHelpers.IsNullOrWhiteSpace(targetSummary)
                            ? (allowForce ? "Disabled (Force ON)" : "Disabled")
                            : (targetSummary + (allowForce ? " [Disabled / Force]" : " [Disabled]"));
                    }

                    bool isCustomLive = matchedAlias.HasValue && matchedAlias.Value.IsCustom;

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "yotogi:live:" + i + ":" + internalName,
                        Category = VoiceCommandCategory.Yotogi,
                        DisplayName = displayName,
                        Description = description,
                        TargetSummary = targetSummary,
                        Phrases = phrases,
                        IsAvailableInCurrentScene = true,
                        UnavailableReason = string.Empty,
                        IsCustom = isCustomLive,
                        IsEnabled = effectiveEnabled,
                        SourceType = isCustomLive ? "YotogiAlias" : "YotogiLive",
                        SourceKey = internalName,
                        SourceIndex = isCustomLive ? matchedAlias.Value.Index : -1,
                        Execute = () =>
                        {
                            if (capturedCmd.IsEnabled)
                            {
                                if (capturedCmd.Invoke != null) capturedCmd.Invoke();
                            }
                            else if (_settings != null && _settings.ForceVoiceYotogiCommand.Value)
                            {
                                if (capturedCmd.ForceInvoke != null) capturedCmd.ForceInvoke();
                            }
                        },
                        ForceExecute = capturedCmd.ForceInvoke
                    });
                }
            }

            // Register user-added custom Yotogi aliases that are not currently active so users can view & delete them in UI
            for (int i = 0; i < customAliases.Count; i++)
            {
                IndexedYotogiAlias custom = customAliases[i];
                if (matchedCustomIndices.Contains(custom.Index)) continue;

                string targetDesc = CompatHelpers.IsNullOrWhiteSpace(custom.Info.skill)
                    ? "Any skill"
                    : "Skill regex: " + custom.Info.skill;

                registry.Register(new VoiceCommandItem
                {
                    Id = "yotogi:custom:" + custom.Index,
                    Category = VoiceCommandCategory.Yotogi,
                    DisplayName = custom.Info.command,
                    Description = "Custom Yotogi alias",
                    TargetSummary = targetDesc,
                    Phrases = ToPhraseList(custom.Info.alias),
                    IsAvailableInCurrentScene = false,
                    UnavailableReason = isYotogiPlaying ? "Not in active skill" : "Not in Yotogi play",
                    IsCustom = true,
                    IsEnabled = false,
                    SourceType = "YotogiAlias",
                    SourceKey = custom.Info.command,
                    SourceIndex = custom.Index,
                    Execute = null
                });
            }
        }

        private static string StripYotogiBrackets(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return string.Empty;
            string result = keyword.Trim();
            if (result.StartsWith("『", StringComparison.Ordinal))
            {
                result = result.Substring(1).Replace("』", string.Empty);
            }
            else if (result.StartsWith("「", StringComparison.Ordinal))
            {
                result = result.Substring(1).Replace("」", string.Empty);
            }
            return result.Trim();
        }

        private static void EnsureDefaultYotogiSignatures()
        {
            if (_defaultYotogiSignatures != null) return;
            lock (DefaultYotogiLock)
            {
                if (_defaultYotogiSignatures != null) return;
                HashSet<string> sigs = new HashSet<string>(StringComparer.Ordinal);
                VoiceConfigData defaults = new VoiceConfigData();
                defaults.InitDefault();
                if (defaults.yotogiVoiceList != null)
                {
                    for (int i = 0; i < defaults.yotogiVoiceList.Count; i++)
                    {
                        YotogiVoiceInfo info = defaults.yotogiVoiceList[i];
                        if (info != null)
                        {
                            sigs.Add(BuildYotogiSignature(info));
                        }
                    }
                }
                _defaultYotogiSignatures = sigs;
            }
        }

        private static string BuildYotogiSignature(YotogiVoiceInfo info)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(info.command ?? string.Empty).Append('|');
            sb.Append(info.skill ?? string.Empty).Append('|');
            if (info.alias != null)
            {
                for (int i = 0; i < info.alias.Length; i++)
                {
                    if (i > 0) sb.Append('\u001F');
                    sb.Append(info.alias[i] ?? string.Empty);
                }
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // 4. Eye & Head Direction
        // ------------------------------------------------------------------

        private void RegisterEyeAndHeadCommands(VoiceCommandRegistry registry)
        {
            VoiceConfigData voiceCfg = _configStore != null ? _configStore.VoiceConfig : null;
            if (voiceCfg == null) return;

            bool hasMaid = _sceneContext != null && _sceneContext.VisibleMaidCount > 0;
            string reason = hasMaid ? string.Empty : "No visible maid";
            string target = BuildMaidTargetSummary();

            RegisterBuiltIn(registry, "eyeToCam", VoiceCommandCategory.EyeHead, "Eyes To Camera", "Make maid look at camera", target, voiceCfg.eyeToCam, hasMaid, reason, () => _faceSystemHandler.SetEyeToCamera(true));
            RegisterBuiltIn(registry, "eyeToFront", VoiceCommandCategory.EyeHead, "Eyes To Front", "Reset maid eye gaze to front", target, voiceCfg.eyeToFront, hasMaid, reason, () => _faceSystemHandler.SetEyeToCamera(false));
            RegisterBuiltIn(registry, "eyeSorashi", VoiceCommandCategory.EyeHead, "Eyes Look Away", "Make maid avert eyes", target, voiceCfg.eyeSorashi, hasMaid, reason, () => _faceSystemHandler.EyeLookAway());
            RegisterBuiltIn(registry, "headToCam", VoiceCommandCategory.EyeHead, "Head To Camera", "Turn maid head and eyes toward camera", target, voiceCfg.headToCam, hasMaid, reason, () => _faceSystemHandler.SetHeadToCamera(true));
            RegisterBuiltIn(registry, "headToFront", VoiceCommandCategory.EyeHead, "Head To Front", "Reset maid head direction to front", target, voiceCfg.headToFront, hasMaid, reason, () => _faceSystemHandler.SetHeadToCamera(false));
            RegisterBuiltIn(registry, "headSorashi", VoiceCommandCategory.EyeHead, "Head Look Away", "Make maid turn head away", target, voiceCfg.headSorashi, hasMaid, reason, () => _faceSystemHandler.HeadLookAway());
        }

        // ------------------------------------------------------------------
        // 5. Clothing, Accessories, Half-Undress & Man Commands
        // ------------------------------------------------------------------

        private void RegisterClothingAndManCommands(VoiceCommandRegistry registry)
        {
            VoiceConfigData voiceCfg = _configStore != null ? _configStore.VoiceConfig : null;
            if (voiceCfg == null) return;

            bool hasMaid = _sceneContext != null && _sceneContext.VisibleMaidCount > 0;
            string maidReason = hasMaid ? string.Empty : "No visible maid";
            string maidTarget = BuildMaidTargetSummary();

            // Standard Clothing (21)
            RegisterBuiltIn(registry, "dressAll", VoiceCommandCategory.Clothing, "Dress All", "Put on all clothing", maidTarget, voiceCfg.dressAll, hasMaid, maidReason, () => _clothingHandler.DressAll());
            RegisterBuiltIn(registry, "undressAll", VoiceCommandCategory.Clothing, "Undress All (Nude)", "Remove all clothing", maidTarget, voiceCfg.undressAll, hasMaid, maidReason, () => _clothingHandler.UndressAll());
            RegisterBuiltIn(registry, "undressWear", VoiceCommandCategory.Clothing, "Undress Outerwear (To Underwear)", "Remove outerwear while keeping underwear on", maidTarget, voiceCfg.undressWear, hasMaid, maidReason, () => _clothingHandler.UndressWear());
            RegisterBuiltIn(registry, "dressTop", VoiceCommandCategory.Clothing, "Dress Top", "Put on top clothing", maidTarget, voiceCfg.dressTop, hasMaid, maidReason, () => _clothingHandler.DressTop());
            RegisterBuiltIn(registry, "undressTop", VoiceCommandCategory.Clothing, "Undress Top", "Remove top clothing", maidTarget, voiceCfg.undressTop, hasMaid, maidReason, () => _clothingHandler.UndressTop());
            RegisterBuiltIn(registry, "dressBottom", VoiceCommandCategory.Clothing, "Dress Bottom", "Put on skirt/bottom", maidTarget, voiceCfg.dressBottom, hasMaid, maidReason, () => _clothingHandler.DressBottom());
            RegisterBuiltIn(registry, "undressBottom", VoiceCommandCategory.Clothing, "Undress Bottom", "Remove skirt/bottom", maidTarget, voiceCfg.undressBottom, hasMaid, maidReason, () => _clothingHandler.UndressBottom());
            RegisterBuiltIn(registry, "dressMizugi", VoiceCommandCategory.Clothing, "Dress Swimsuit", "Put on swimsuit", maidTarget, voiceCfg.dressMizugi, hasMaid, maidReason, () => _clothingHandler.DressMizugi());
            RegisterBuiltIn(registry, "undressMizugi", VoiceCommandCategory.Clothing, "Undress Swimsuit", "Remove swimsuit", maidTarget, voiceCfg.undressMizugi, hasMaid, maidReason, () => _clothingHandler.UndressMizugi());
            RegisterBuiltIn(registry, "dressUnderWear", VoiceCommandCategory.Clothing, "Dress Underwear", "Put on bra & panties", maidTarget, voiceCfg.dressUnderWear, hasMaid, maidReason, () => _clothingHandler.DressUnderWear());
            RegisterBuiltIn(registry, "undressUnderWear", VoiceCommandCategory.Clothing, "Undress Underwear", "Remove bra & panties", maidTarget, voiceCfg.undressUnderWear, hasMaid, maidReason, () => _clothingHandler.UndressUnderWear());
            RegisterBuiltIn(registry, "dressBra", VoiceCommandCategory.Clothing, "Dress Bra", "Put on bra", maidTarget, voiceCfg.dressBra, hasMaid, maidReason, () => _clothingHandler.DressBra());
            RegisterBuiltIn(registry, "undressBra", VoiceCommandCategory.Clothing, "Undress Bra", "Remove bra", maidTarget, voiceCfg.undressBra, hasMaid, maidReason, () => _clothingHandler.UndressBra());
            RegisterBuiltIn(registry, "dressPants", VoiceCommandCategory.Clothing, "Dress Panties", "Put on panties", maidTarget, voiceCfg.dressPants, hasMaid, maidReason, () => _clothingHandler.DressPants());
            RegisterBuiltIn(registry, "undressPants", VoiceCommandCategory.Clothing, "Undress Panties", "Remove panties", maidTarget, voiceCfg.undressPants, hasMaid, maidReason, () => _clothingHandler.UndressPants());
            RegisterBuiltIn(registry, "dressStkg", VoiceCommandCategory.Clothing, "Dress Stockings", "Put on stockings/socks", maidTarget, voiceCfg.dressStkg, hasMaid, maidReason, () => _clothingHandler.DressStkg());
            RegisterBuiltIn(registry, "undressStkg", VoiceCommandCategory.Clothing, "Undress Stockings", "Remove stockings/socks", maidTarget, voiceCfg.undressStkg, hasMaid, maidReason, () => _clothingHandler.UndressStkg());
            RegisterBuiltIn(registry, "dressShoes", VoiceCommandCategory.Clothing, "Dress Shoes", "Put on shoes", maidTarget, voiceCfg.dressShoes, hasMaid, maidReason, () => _clothingHandler.DressShoes());
            RegisterBuiltIn(registry, "undressShoes", VoiceCommandCategory.Clothing, "Undress Shoes", "Remove shoes", maidTarget, voiceCfg.undressShoes, hasMaid, maidReason, () => _clothingHandler.UndressShoes());
            RegisterBuiltIn(registry, "dressAcc", VoiceCommandCategory.Clothing, "Dress Accessories", "Show accessories", maidTarget, voiceCfg.dressAcc, hasMaid, maidReason, () => _clothingHandler.DressAcc());
            RegisterBuiltIn(registry, "undressAcc", VoiceCommandCategory.Clothing, "Undress Accessories", "Hide accessories", maidTarget, voiceCfg.undressAcc, hasMaid, maidReason, () => _clothingHandler.UndressAcc());

            // Half-Undress / Shift / Mekure / Porori (9)
            RegisterBuiltIn(registry, "modoshiPants", VoiceCommandCategory.Clothing, "Reset Panties Shift", "Restore shifted panties/swimsuit", maidTarget, voiceCfg.modoshiPants, hasMaid, maidReason, () => _clothingHandler.ModoshiPants());
            RegisterBuiltIn(registry, "zurashiPants", VoiceCommandCategory.Clothing, "Shift Panties Aside", "Shift panties/swimsuit aside", maidTarget, voiceCfg.zurashiPants, hasMaid, maidReason, () => _clothingHandler.ZurashiPants());
            RegisterBuiltIn(registry, "mekureFront", VoiceCommandCategory.Clothing, "Lift Skirt Front", "Lift skirt/onepiece front", maidTarget, voiceCfg.mekureFront, hasMaid, maidReason, () => _clothingHandler.MekureFront());
            RegisterBuiltIn(registry, "mekureBack", VoiceCommandCategory.Clothing, "Lift Skirt Back", "Lift skirt/onepiece back", maidTarget, voiceCfg.mekureBack, hasMaid, maidReason, () => _clothingHandler.MekureBack());
            RegisterBuiltIn(registry, "mekureReset", VoiceCommandCategory.Clothing, "Reset Skirt Lift", "Restore lifted skirt/onepiece", maidTarget, voiceCfg.mekureReset, hasMaid, maidReason, () => _clothingHandler.MekureReset());
            RegisterBuiltIn(registry, "pororiTop", VoiceCommandCategory.Clothing, "Top Slip / Hadake", "Slip top/bra or CRC Hadake", maidTarget, voiceCfg.pororiTop, hasMaid, maidReason, () => _clothingHandler.PororiTop());
            RegisterBuiltIn(registry, "pororiTopReset", VoiceCommandCategory.Clothing, "Reset Top Slip / Hadake", "Restore top/bra slip or CRC Hadake", maidTarget, voiceCfg.pororiTopReset, hasMaid, maidReason, () => _clothingHandler.PororiTopReset());
            RegisterBuiltIn(registry, "pororiBottom", VoiceCommandCategory.Clothing, "Pull Panties Down", "Apply panties porori state", maidTarget, voiceCfg.pororiBottom, hasMaid, maidReason, () => _clothingHandler.PororiBottom());
            RegisterBuiltIn(registry, "pororiBottomReset", VoiceCommandCategory.Clothing, "Pull Panties Up", "Restore panties porori state", maidTarget, voiceCfg.pororiBottomReset, hasMaid, maidReason, () => _clothingHandler.PororiBottomReset());

            // Individual Accessory Slots (16)
            RegisterBuiltIn(registry, "dressAccXXX", VoiceCommandCategory.Clothing, "Dress Acc XXX", "Show accXXX slot", "accXXX", voiceCfg.dressAccXXX, hasMaid, maidReason, () => _clothingHandler.DressAccXXX());
            RegisterBuiltIn(registry, "undressAccXXX", VoiceCommandCategory.Clothing, "Undress Acc XXX", "Hide accXXX slot", "accXXX", voiceCfg.undressAccXXX, hasMaid, maidReason, () => _clothingHandler.UndressAccXXX());
            RegisterBuiltIn(registry, "dressAccShippo", VoiceCommandCategory.Clothing, "Dress Acc Tail", "Show accShippo slot", "accShippo", voiceCfg.dressAccShippo, hasMaid, maidReason, () => _clothingHandler.DressAccShippo());
            RegisterBuiltIn(registry, "undressAccShippo", VoiceCommandCategory.Clothing, "Undress Acc Tail", "Hide accShippo slot", "accShippo", voiceCfg.undressAccShippo, hasMaid, maidReason, () => _clothingHandler.UndressAccShippo());
            RegisterBuiltIn(registry, "dressAccVag", VoiceCommandCategory.Clothing, "Dress Acc Vag", "Show accVag slot", "accVag", voiceCfg.dressAccVag, hasMaid, maidReason, () => _clothingHandler.DressAccVag());
            RegisterBuiltIn(registry, "undressAccVag", VoiceCommandCategory.Clothing, "Undress Acc Vag", "Hide accVag slot", "accVag", voiceCfg.undressAccVag, hasMaid, maidReason, () => _clothingHandler.UndressAccVag());
            RegisterBuiltIn(registry, "dressAccAnl", VoiceCommandCategory.Clothing, "Dress Acc Anl", "Show accAnl slot", "accAnl", voiceCfg.dressAccAnl, hasMaid, maidReason, () => _clothingHandler.DressAccAnl());
            RegisterBuiltIn(registry, "undressAccAnl", VoiceCommandCategory.Clothing, "Undress Acc Anl", "Hide accAnl slot", "accAnl", voiceCfg.undressAccAnl, hasMaid, maidReason, () => _clothingHandler.UndressAccAnl());
            RegisterBuiltIn(registry, "dressAccSenaka", VoiceCommandCategory.Clothing, "Dress Acc Back", "Show accSenaka slot", "accSenaka", voiceCfg.dressAccSenaka, hasMaid, maidReason, () => _clothingHandler.DressAccSenaka());
            RegisterBuiltIn(registry, "undressAccSenaka", VoiceCommandCategory.Clothing, "Undress Acc Back", "Hide accSenaka slot", "accSenaka", voiceCfg.undressAccSenaka, hasMaid, maidReason, () => _clothingHandler.UndressAccSenaka());
            RegisterBuiltIn(registry, "dressAccHeso", VoiceCommandCategory.Clothing, "Dress Acc Navel", "Show accHeso slot", "accHeso", voiceCfg.dressAccHeso, hasMaid, maidReason, () => _clothingHandler.DressAccHeso());
            RegisterBuiltIn(registry, "undressAccHeso", VoiceCommandCategory.Clothing, "Undress Acc Navel", "Hide accHeso slot", "accHeso", voiceCfg.undressAccHeso, hasMaid, maidReason, () => _clothingHandler.UndressAccHeso());
            RegisterBuiltIn(registry, "dressAccHana", VoiceCommandCategory.Clothing, "Dress Acc Nose", "Show accHana slot", "accHana", voiceCfg.dressAccHana, hasMaid, maidReason, () => _clothingHandler.DressAccHana());
            RegisterBuiltIn(registry, "undressAccHana", VoiceCommandCategory.Clothing, "Undress Acc Nose", "Hide accHana slot", "accHana", voiceCfg.undressAccHana, hasMaid, maidReason, () => _clothingHandler.UndressAccHana());
            RegisterBuiltIn(registry, "dressAccAshi", VoiceCommandCategory.Clothing, "Dress Acc Ankle", "Show accAshi slot", "accAshi", voiceCfg.dressAccAshi, hasMaid, maidReason, () => _clothingHandler.DressAccAshi());
            RegisterBuiltIn(registry, "undressAccAshi", VoiceCommandCategory.Clothing, "Undress Acc Ankle", "Hide accAshi slot", "accAshi", voiceCfg.undressAccAshi, hasMaid, maidReason, () => _clothingHandler.UndressAccAshi());

            // Man commands
            bool hasMan = _sceneContext != null && _sceneContext.VisibleManCount > 0;
            string manReason = hasMan ? string.Empty : "No visible man";
            string manTarget = "Man (" + (_sceneContext != null ? _sceneContext.VisibleManCount : 0) + ")";

            RegisterBuiltIn(registry, "manShowChinko", VoiceCommandCategory.Clothing, "Man Show Chinko", "Show male anatomy", manTarget, voiceCfg.manShowChinko, hasMan, manReason, () => _clothingHandler.SetManChinkoVisible(true));
            RegisterBuiltIn(registry, "manHideChinko", VoiceCommandCategory.Clothing, "Man Hide Chinko", "Hide male anatomy", manTarget, voiceCfg.manHideChinko, hasMan, manReason, () => _clothingHandler.SetManChinkoVisible(false));

#if COM3D25_UNITY_2022
            bool man25Avail = hasMan;
            string man25Reason = manReason;
#else
            bool man25Avail = false;
            string man25Reason = "COM3D2.5 only";
#endif
            RegisterBuiltIn(registry, "manDressAll", VoiceCommandCategory.Clothing, "Man Dress All (2.5)", "Dress NewRealMan", manTarget, voiceCfg.manDressAll, man25Avail, man25Reason, () => _clothingHandler.ManDressAll());
            RegisterBuiltIn(registry, "manUndressAll", VoiceCommandCategory.Clothing, "Man Undress All (2.5)", "Undress NewRealMan completely", manTarget, voiceCfg.manUndressAll, man25Avail, man25Reason, () => _clothingHandler.ManUndressAll());
            RegisterBuiltIn(registry, "manUndressWear", VoiceCommandCategory.Clothing, "Man Undress Wear (2.5)", "Remove NewRealMan outerwear", manTarget, voiceCfg.manUndressWear, man25Avail, man25Reason, () => _clothingHandler.ManUndressWear());
            RegisterBuiltIn(registry, "manDressPants", VoiceCommandCategory.Clothing, "Man Dress Pants (2.5)", "Put on NewRealMan underwear", manTarget, voiceCfg.manDressPants, man25Avail, man25Reason, () => _clothingHandler.ManDressPants());
            RegisterBuiltIn(registry, "manUndressPants", VoiceCommandCategory.Clothing, "Man Undress Pants (2.5)", "Remove NewRealMan underwear", manTarget, voiceCfg.manUndressPants, man25Avail, man25Reason, () => _clothingHandler.ManUndressPants());
            RegisterBuiltIn(registry, "manDressShoes", VoiceCommandCategory.Clothing, "Man Dress Shoes (2.5)", "Put on NewRealMan shoes", manTarget, voiceCfg.manDressShoes, man25Avail, man25Reason, () => _clothingHandler.ManDressShoes());
            RegisterBuiltIn(registry, "manUndressShoes", VoiceCommandCategory.Clothing, "Man Undress Shoes (2.5)", "Remove NewRealMan shoes", manTarget, voiceCfg.manUndressShoes, man25Avail, man25Reason, () => _clothingHandler.ManUndressShoes());
        }

        // ------------------------------------------------------------------
        // 6. Props / Menus / Masks
        // ------------------------------------------------------------------

        private void RegisterPropCommands(VoiceCommandRegistry registry)
        {
            VoiceConfigData voiceCfg = _configStore != null ? _configStore.VoiceConfig : null;
            if (voiceCfg == null || voiceCfg.propVoiceList == null) return;

            bool hasMaid = _sceneContext != null && _sceneContext.VisibleMaidCount > 0;
            string reason = hasMaid ? string.Empty : "No visible maid";

            for (int i = 0; i < voiceCfg.propVoiceList.Count; i++)
            {
                PropVoiceInfo info = voiceCfg.propVoiceList[i];
                if (info == null) continue;

                PropVoiceInfo captured = info;
                string summary = BuildPropSummary(captured);
                string displayName = (captured.voice != null && captured.voice.Length > 0 && !CompatHelpers.IsNullOrWhiteSpace(captured.voice[0]))
                    ? captured.voice[0].Trim()
                    : summary;

                registry.Register(new VoiceCommandItem
                {
                    Id = "prop:" + i,
                    Category = VoiceCommandCategory.Props,
                    DisplayName = displayName,
                    Description = summary,
                    TargetSummary = summary,
                    Phrases = ToPhraseList(captured.voice),
                    IsAvailableInCurrentScene = hasMaid,
                    UnavailableReason = reason,
                    IsCustom = true,
                    IsEnabled = true,
                    SourceType = "Prop",
                    SourceKey = displayName,
                    SourceIndex = i,
                    Execute = () => _clothingHandler.ApplyPropVoice(captured)
                });
            }
        }

        private static string BuildPropSummary(PropVoiceInfo info)
        {
            List<string> parts = new List<string>();
            if (info.props != null)
            {
                for (int i = 0; i < info.props.Length; i++)
                {
                    PropInfo p = info.props[i];
                    if (p == null) continue;
                    string file = p.filename == null ? "<Reset>" : p.filename;
                    parts.Add((p.mpn ?? "?") + "=" + file);
                }
            }
            if (info.masks != null)
            {
                for (int i = 0; i < info.masks.Length; i++)
                {
                    MaskInfo m = info.masks[i];
                    if (m == null) continue;
                    parts.Add("mask:" + (m.slot ?? "?") + "=" + (m.visible ?? "?"));
                }
            }
            return parts.Count > 0 ? string.Join(", ", parts.ToArray()) : "Prop/Mask";
        }

        // ------------------------------------------------------------------
        // 7. ShapeKeys & ShapeKey Animations
        // ------------------------------------------------------------------

        private void RegisterShapeKeyCommands(VoiceCommandRegistry registry)
        {
            VoiceConfigData voiceCfg = _configStore != null ? _configStore.VoiceConfig : null;
            if (voiceCfg == null || _shapeKeyManager == null) return;

            bool hasMaid = _sceneContext != null && _sceneContext.VisibleMaidCount > 0;
            string reason = hasMaid ? string.Empty : "No visible maid";

            // Static ShapeKey commands
            if (voiceCfg.shapeKeyList != null)
            {
                for (int i = 0; i < voiceCfg.shapeKeyList.Count; i++)
                {
                    ShapeKeyInfo info = voiceCfg.shapeKeyList[i];
                    if (info == null || CompatHelpers.IsNullOrWhiteSpace(info.shapeKey)) continue;

                    ShapeKeyInfo captured = info;
                    bool loaded = hasMaid && _shapeKeyManager.IsKeyLoadedOnAnyTargetMaid(captured.shapeKey, captured.slot);
                    bool active = _shapeKeyManager.IsOverrideActive(captured.shapeKey);

                    string valueStr = captured.value.ToString("0.##", CultureInfo.InvariantCulture);
                    StringBuilder targetSb = new StringBuilder();
                    targetSb.Append(loaded ? "[Loaded]" : "[Not on model]");
                    if (active) targetSb.Append(" [Active]");
                    if (!CompatHelpers.IsNullOrWhiteSpace(captured.slot))
                    {
                        targetSb.Append(" slot:").Append(captured.slot.Trim());
                    }
                    targetSb.Append(" = ").Append(valueStr);

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "shapekey:static:" + i,
                        Category = VoiceCommandCategory.ShapeKeys,
                        DisplayName = captured.shapeKey + " = " + valueStr,
                        Description = "Persistent Harmony ShapeKey override",
                        TargetSummary = targetSb.ToString(),
                        Phrases = ToPhraseList(captured.voice),
                        IsAvailableInCurrentScene = hasMaid,
                        UnavailableReason = reason,
                        IsCustom = true,
                        IsEnabled = true,
                        SourceType = "ShapeKey",
                        SourceKey = captured.shapeKey,
                        SourceIndex = i,
                        Execute = () => _shapeKeyManager.SetStatic(captured.shapeKey, captured.value, captured.slot)
                    });
                }
            }

            // ShapeKey Animation commands (Start + Stop)
            if (voiceCfg.shapeKeyAnimationList != null)
            {
                for (int i = 0; i < voiceCfg.shapeKeyAnimationList.Count; i++)
                {
                    ShapeKeyAnimationInfo info = voiceCfg.shapeKeyAnimationList[i];
                    if (info == null || CompatHelpers.IsNullOrWhiteSpace(info.shapeKey)) continue;

                    ShapeKeyAnimationInfo captured = info;
                    bool loaded = hasMaid && _shapeKeyManager.IsKeyLoadedOnAnyTargetMaid(captured.shapeKey, captured.slot);
                    bool running = _shapeKeyManager.IsAnimationRunning(captured.shapeKey);
                    ShapeKeyStopBehavior stopBehavior = ParseStopBehavior(captured.stopBehavior);

                    string rangeDesc = captured.min.ToString("0.##", CultureInfo.InvariantCulture) + ".." +
                                       captured.max.ToString("0.##", CultureInfo.InvariantCulture) + " @ " +
                                       captured.speed.ToString("0.##", CultureInfo.InvariantCulture) + "/s";

                    StringBuilder targetSb = new StringBuilder();
                    targetSb.Append(loaded ? "[Loaded]" : "[Not on model]");
                    if (running) targetSb.Append(" [Running]");
                    if (!CompatHelpers.IsNullOrWhiteSpace(captured.slot))
                    {
                        targetSb.Append(" slot:").Append(captured.slot.Trim());
                    }
                    targetSb.Append(" ").Append(rangeDesc);

                    string targetSummary = targetSb.ToString();

                    // Start command
                    registry.Register(new VoiceCommandItem
                    {
                        Id = "shapekey:anim:start:" + i,
                        Category = VoiceCommandCategory.ShapeKeys,
                        DisplayName = "[Anim Start] " + captured.shapeKey,
                        Description = "Start ping-pong ShapeKey animation (" + rangeDesc + ")",
                        TargetSummary = targetSummary,
                        Phrases = ToPhraseList(captured.startVoice),
                        IsAvailableInCurrentScene = hasMaid,
                        UnavailableReason = reason,
                        IsCustom = true,
                        IsEnabled = captured.speed > 0f,
                        SourceType = "ShapeKeyAnimation",
                        SourceKey = captured.shapeKey,
                        SourceIndex = i,
                        Execute = () => _shapeKeyManager.StartAnimation(
                            captured.shapeKey,
                            captured.min,
                            captured.max,
                            captured.speed,
                            captured.slot,
                            stopBehavior)
                    });

                    // Stop command (registered if stopVoice has phrases)
                    List<string> stopPhrases = ToPhraseList(captured.stopVoice);
                    if (stopPhrases.Count > 0)
                    {
                        registry.Register(new VoiceCommandItem
                        {
                            Id = "shapekey:anim:stop:" + i,
                            Category = VoiceCommandCategory.ShapeKeys,
                            DisplayName = "[Anim Stop] " + captured.shapeKey,
                            Description = "Stop ShapeKey animation (" + stopBehavior + ")",
                            TargetSummary = targetSummary,
                            Phrases = stopPhrases,
                            IsAvailableInCurrentScene = hasMaid,
                            UnavailableReason = reason,
                            IsCustom = false,
                            IsEnabled = true,
                            SourceType = "ShapeKeyAnimationStop",
                            SourceKey = captured.shapeKey,
                            SourceIndex = i,
                            Execute = () => _shapeKeyManager.StopAnimation(captured.shapeKey, stopBehavior)
                        });
                    }
                }
            }

            // Built-in UI utility to release all ShapeKey overrides cleanly
            registry.Register(new VoiceCommandItem
            {
                Id = "shapekey:release_all",
                Category = VoiceCommandCategory.ShapeKeys,
                DisplayName = "Release All ShapeKey Overrides",
                Description = "Stop all ShapeKey animations and yield all overrides back to the game",
                TargetSummary = _shapeKeyManager.GetActiveOverridesSnapshot().Count + " active",
                Phrases = new List<string>(),
                IsAvailableInCurrentScene = hasMaid,
                UnavailableReason = reason,
                IsCustom = false,
                IsEnabled = true,
                SourceType = "System",
                SourceKey = "releaseAllShapeKeys",
                SourceIndex = -1,
                Execute = () => _shapeKeyManager.ReleaseAllOverrides()
            });
        }

        private static ShapeKeyStopBehavior ParseStopBehavior(string raw)
        {
            ShapeKeyStopBehavior parsed;
            if (CompatHelpers.TryParseEnum<ShapeKeyStopBehavior>(raw, true, out parsed))
            {
                return parsed;
            }
            return ShapeKeyStopBehavior.HoldCurrent;
        }

        // ------------------------------------------------------------------
        // 8. VibeYourMaid (VYM)
        // ------------------------------------------------------------------

        private void RegisterVymCommands(VoiceCommandRegistry registry)
        {
            VymConfigData vymCfg = _configStore != null ? _configStore.VymConfig : null;
            if (vymCfg == null) return;

            bool vymEnabled = _settings != null && _settings.VymEnabled.Value;
            bool vymLoaded = _vymBridge != null && _vymBridge.IsAvailable;
            bool hasMaid = _sceneContext != null && _sceneContext.VisibleMaidCount > 0;
            bool hasMan = _sceneContext != null && _sceneContext.VisibleManCount > 0;
            bool isVR = _sceneContext != null && _sceneContext.IsVR;

            bool camMoveEnabled = _settings != null && _settings.VymCamMoveEnabled.Value;
            bool unzipEnabled = _settings != null && _settings.VymUnzipEnabled.Value;
            bool faceMotionEnabled = _settings != null && _settings.VymFaceMotionEnabled.Value;

            bool baseAvailable = vymEnabled && vymLoaded && hasMaid;
            string baseReason = !vymEnabled
                ? "VYM disabled in settings"
                : (!vymLoaded ? "VibeYourMaid not loaded" : (hasMaid ? string.Empty : "No visible maid"));

            // Simple VYM groups (9)
            for (int g = 0; g < VymConfigRegistry.SimpleGroups.Count; g++)
            {
                VymSimpleArrayDescriptor desc = VymConfigRegistry.SimpleGroups[g];
                string[] phrases = desc.Getter(vymCfg);
                string groupKey = desc.Key;

                bool avail = baseAvailable;
                string reason = baseReason;

                if (groupKey == "vymCamFront" || groupKey == "vymCamBack")
                {
                    if (avail && !camMoveEnabled)
                    {
                        avail = false;
                        reason = "VYM CamMove disabled";
                    }
                }
                else if (groupKey == "vymInsertMotion" || groupKey == "vymSumataMotion")
                {
                    if (avail && !unzipEnabled)
                    {
                        avail = false;
                        reason = "VYM UNZIP disabled";
                    }
                }

                string capturedKey = groupKey;
                registry.Register(new VoiceCommandItem
                {
                    Id = "vym:simple:" + capturedKey,
                    Category = VoiceCommandCategory.Vym,
                    DisplayName = capturedKey,
                    Description = "VibeYourMaid action",
                    TargetSummary = "VYM",
                    Phrases = ToPhraseList(phrases),
                    IsAvailableInCurrentScene = avail,
                    UnavailableReason = reason,
                    IsCustom = false,
                    IsEnabled = vymLoaded,
                    SourceType = "VymSimple",
                    SourceKey = capturedKey,
                    SourceIndex = -1,
                    Execute = () => _vymBridge.ExecuteSimpleGroup(capturedKey)
                });
            }

            // VR Camera Move (VymMoveInfo[])
            if (vymCfg.vymCamMove != null)
            {
                bool camVrAvail = baseAvailable && camMoveEnabled && isVR;
                string camVrReason = !baseAvailable
                    ? baseReason
                    : (!camMoveEnabled ? "VYM CamMove disabled" : (isVR ? string.Empty : "Requires VR mode"));

                for (int i = 0; i < vymCfg.vymCamMove.Length; i++)
                {
                    VymMoveInfo moveInfo = vymCfg.vymCamMove[i];
                    if (moveInfo == null) continue;

                    VymMoveInfo capturedMove = moveInfo;
                    string vecStr = string.Format(
                        CultureInfo.InvariantCulture,
                        "({0:0.##}, {1:0.##}, {2:0.##})",
                        capturedMove.move.x,
                        capturedMove.move.y,
                        capturedMove.move.z);

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "vym:cammove:" + i,
                        Category = VoiceCommandCategory.Vym,
                        DisplayName = "vymCamMove " + vecStr,
                        Description = "VYM VR camera movement",
                        TargetSummary = "VR " + vecStr,
                        Phrases = ToPhraseList(capturedMove.voice),
                        IsAvailableInCurrentScene = camVrAvail,
                        UnavailableReason = camVrReason,
                        IsCustom = false,
                        IsEnabled = vymLoaded,
                        SourceType = "VymMove",
                        SourceKey = "vymCamMove",
                        SourceIndex = i,
                        Execute = () => _vymBridge.ExecuteCamMove(capturedMove)
                    });
                }
            }

            // Parameterized VYM voice groups (29)
            for (int g = 0; g < VymConfigRegistry.VoiceGroups.Count; g++)
            {
                VymVoiceArrayDescriptor desc = VymConfigRegistry.VoiceGroups[g];
                VymVoiceInfo[] entries = desc.Getter(vymCfg);
                if (entries == null || entries.Length == 0) continue;

                string groupKey = desc.Key;
                bool groupAvail;
                string groupReason;
                EvaluateVymVoiceGroupAvailability(
                    groupKey,
                    baseAvailable,
                    baseReason,
                    camMoveEnabled,
                    unzipEnabled,
                    hasMan,
                    out groupAvail,
                    out groupReason);

                for (int i = 0; i < entries.Length; i++)
                {
                    VymVoiceInfo entry = entries[i];
                    if (entry == null) continue;

                    string capturedKey = groupKey;
                    VymVoiceInfo capturedEntry = entry;
                    string argLabel = CompatHelpers.IsNullOrWhiteSpace(capturedEntry.value2)
                        ? (capturedEntry.value ?? string.Empty)
                        : ((capturedEntry.value ?? string.Empty) + ", " + capturedEntry.value2);

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "vym:voice:" + capturedKey + ":" + i,
                        Category = VoiceCommandCategory.Vym,
                        DisplayName = capturedKey + " (" + argLabel + ")",
                        Description = "VibeYourMaid command",
                        TargetSummary = argLabel,
                        Phrases = ToPhraseList(capturedEntry.voice),
                        IsAvailableInCurrentScene = groupAvail,
                        UnavailableReason = groupReason,
                        IsCustom = false,
                        IsEnabled = vymLoaded,
                        SourceType = "VymVoice",
                        SourceKey = capturedKey,
                        SourceIndex = i,
                        Execute = () => _vymBridge.ExecuteVoiceGroup(capturedKey, capturedEntry)
                    });
                }
            }

            // Combined Face / Motion / VoiceSet (VymFaceMotionInfo[])
            if (vymCfg.vymFaceMotion != null)
            {
                bool fmAvail = baseAvailable && faceMotionEnabled;
                string fmReason = !baseAvailable
                    ? baseReason
                    : (faceMotionEnabled ? string.Empty : "VYM FaceMotion disabled");

                for (int i = 0; i < vymCfg.vymFaceMotion.Length; i++)
                {
                    VymFaceMotionInfo fm = vymCfg.vymFaceMotion[i];
                    if (fm == null) continue;

                    VymFaceMotionInfo capturedFm = fm;
                    string summary = BuildFaceMotionSummary(capturedFm);
                    string displayName = (capturedFm.voice != null && capturedFm.voice.Length > 0 && !CompatHelpers.IsNullOrWhiteSpace(capturedFm.voice[0]))
                        ? "VYM: " + capturedFm.voice[0].Trim()
                        : "vymFaceMotion: " + summary;

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "vym:facemotion:" + i,
                        Category = VoiceCommandCategory.Vym,
                        DisplayName = displayName,
                        Description = summary,
                        TargetSummary = summary,
                        Phrases = ToPhraseList(capturedFm.voice),
                        IsAvailableInCurrentScene = fmAvail,
                        UnavailableReason = fmReason,
                        IsCustom = false,
                        IsEnabled = vymLoaded,
                        SourceType = "VymFaceMotion",
                        SourceKey = "vymFaceMotion",
                        SourceIndex = i,
                        Execute = () => _vymBridge.ExecuteFaceMotion(capturedFm)
                    });
                }
            }

            // VYM Config commands (VymConfigInfo[])
            if (vymCfg.vymConfig != null)
            {
                bool cfgAvail = vymEnabled && vymLoaded;
                string cfgReason = !vymEnabled
                    ? "VYM disabled in settings"
                    : (vymLoaded ? string.Empty : "VibeYourMaid not loaded");

                for (int i = 0; i < vymCfg.vymConfig.Length; i++)
                {
                    VymConfigInfo cfgInfo = vymCfg.vymConfig[i];
                    if (cfgInfo == null) continue;

                    VymConfigInfo capturedCfg = cfgInfo;
                    string summary = (capturedCfg.name ?? "?") + " = " + (capturedCfg.value ?? string.Empty);

                    registry.Register(new VoiceCommandItem
                    {
                        Id = "vym:config:" + i,
                        Category = VoiceCommandCategory.Vym,
                        DisplayName = "VYM Config: " + summary,
                        Description = "Modify VibeYourMaid configuration field",
                        TargetSummary = summary,
                        Phrases = ToPhraseList(capturedCfg.voice),
                        IsAvailableInCurrentScene = cfgAvail,
                        UnavailableReason = cfgReason,
                        IsCustom = false,
                        IsEnabled = vymLoaded,
                        SourceType = "VymConfig",
                        SourceKey = capturedCfg.name ?? string.Empty,
                        SourceIndex = i,
                        Execute = () => _vymBridge.ExecuteVymConfig(capturedCfg)
                    });
                }
            }
        }

        private static void EvaluateVymVoiceGroupAvailability(
            string groupKey,
            bool baseAvailable,
            string baseReason,
            bool camMoveEnabled,
            bool unzipEnabled,
            bool hasMan,
            out bool available,
            out string reason)
        {
            available = baseAvailable;
            reason = baseReason;
            if (!available) return;

            switch (groupKey)
            {
                case "vymCamDistance":
                case "vymCamTarget":
                    if (!camMoveEnabled)
                    {
                        available = false;
                        reason = "VYM CamMove disabled";
                    }
                    break;

                case "vymCamManHead":
                    if (!camMoveEnabled)
                    {
                        available = false;
                        reason = "VYM CamMove disabled";
                    }
                    else if (!hasMan)
                    {
                        available = false;
                        reason = "No visible man";
                    }
                    break;

                case "vymManVisible":
                case "vymSyasei":
                    if (!hasMan)
                    {
                        available = false;
                        reason = "No visible man";
                    }
                    break;

                case "vymUnzip":
                case "vymUnzipDerive":
                case "vymUnzipRandom":
                case "vymUnzipChange":
                case "vymRemoveMotion":
                case "vymAnalMode":
                    if (!unzipEnabled)
                    {
                        available = false;
                        reason = "VYM UNZIP disabled";
                    }
                    break;
            }
        }

        private static string BuildFaceMotionSummary(VymFaceMotionInfo fm)
        {
            List<string> parts = new List<string>();
            if (fm.motion != null && fm.motion.Length > 0)
            {
                parts.Add("Motion:" + string.Join(",", fm.motion));
            }
            if (fm.tags != null && fm.tags.Length > 0)
            {
                parts.Add("FaceTags:" + string.Join(",", fm.tags));
            }
            else if (!CompatHelpers.IsNullOrWhiteSpace(fm.face) || !CompatHelpers.IsNullOrWhiteSpace(fm.blend))
            {
                parts.Add("Face:" + (fm.face ?? string.Empty) + "/" + (fm.blend ?? string.Empty));
            }
            if (!CompatHelpers.IsNullOrWhiteSpace(fm.voiceSet))
            {
                parts.Add("Voice:" + fm.voiceSet);
            }
            return parts.Count > 0 ? string.Join(" | ", parts.ToArray()) : "Face/Motion";
        }

        // ------------------------------------------------------------------
        // 9. Optional Test Command
        // ------------------------------------------------------------------

        private void RegisterOptionalTestCommand(VoiceCommandRegistry registry)
        {
            if (_settings == null || !_settings.EnableTestCommand.Value) return;

            registry.Register(new VoiceCommandItem
            {
                Id = "system:test",
                Category = VoiceCommandCategory.System,
                DisplayName = "Voice Recognition Test",
                Description = "Logs a debug test message when recognized",
                TargetSummary = "Debug",
                Phrases = new List<string> { "テスト" },
                IsAvailableInCurrentScene = true,
                UnavailableReason = string.Empty,
                IsCustom = false,
                IsEnabled = true,
                SourceType = "System",
                SourceKey = "testCommand",
                SourceIndex = -1,
                Execute = () =>
                {
                    if (_logger != null) _logger.LogInfo("Voice Test : テスト");
                }
            });
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private void RegisterBuiltIn(
            VoiceCommandRegistry registry,
            string actionKey,
            VoiceCommandCategory category,
            string displayName,
            string description,
            string targetSummary,
            string[] phrases,
            bool isAvailable,
            string unavailableReason,
            Action execute)
        {
            registry.Register(new VoiceCommandItem
            {
                Id = "builtin:" + actionKey,
                Category = category,
                DisplayName = displayName,
                Description = description,
                TargetSummary = targetSummary,
                Phrases = ToPhraseList(phrases),
                IsAvailableInCurrentScene = isAvailable,
                UnavailableReason = unavailableReason ?? string.Empty,
                IsCustom = false,
                IsEnabled = true,
                SourceType = "BuiltIn",
                SourceKey = actionKey,
                SourceIndex = -1,
                Execute = execute
            });
        }

        private string BuildMaidTargetSummary()
        {
            int count = _sceneContext != null ? _sceneContext.VisibleMaidCount : 0;
            if (_settings != null && _settings.VymEnabled.Value && _vymBridge != null && _vymBridge.IsAvailable)
            {
                return "VYM (" + count + " visible)";
            }
            return "Maids (" + count + ")";
        }

        private static List<string> ToPhraseList(string[] phrases)
        {
            List<string> list = new List<string>();
            if (phrases == null) return list;

            for (int i = 0; i < phrases.Length; i++)
            {
                string raw = phrases[i];
                if (!CompatHelpers.IsNullOrWhiteSpace(raw))
                {
                    list.Add(raw.Trim());
                }
            }
            return list;
        }
    }
}
