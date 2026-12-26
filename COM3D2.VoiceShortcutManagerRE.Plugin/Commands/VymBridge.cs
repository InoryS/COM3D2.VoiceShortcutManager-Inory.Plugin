using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Commands
{
    /// <summary>
    /// Pure-reflection bridge to CM3D2.VibeYourMaid.Plugin.API with cached MethodInfo lookups,
    /// invariant-culture parsing, dynamic link-type/fade-time reads, and safe face/motion handling.
    /// </summary>
    public sealed class VymBridge
    {
        private const string VymTypeFullName = "CM3D2.VibeYourMaid.Plugin.API";
        private const string VymAssemblyQualifiedName = "CM3D2.VibeYourMaid.Plugin.API, com3d2.vibeyourmaid.plugin";

        private readonly ManualLogSource _logger;
        private readonly PluginSettings _settings;

        private readonly Dictionary<string, MethodInfo> _methodCache =
            new Dictionary<string, MethodInfo>(StringComparer.Ordinal);
        private readonly Dictionary<string, FieldInfo> _configFieldCache =
            new Dictionary<string, FieldInfo>(StringComparer.Ordinal);

        private Type _vymType;
        private Type _cachedConfigType;

        public bool IsAvailable
        {
            get { return _vymType != null; }
        }

        public string Version { get; private set; }

        public VymBridge(ManualLogSource logger, PluginSettings settings)
        {
            _logger = logger;
            _settings = settings;
            Version = string.Empty;
            TryDiscover();
        }

        /// <summary>
        /// Auto-discovers VibeYourMaid API across currently loaded AppDomain assemblies.
        /// Safe to call again if VYM loads later.
        /// </summary>
        public bool TryDiscover()
        {
            if (_vymType != null) return true;

            try
            {
                Type found = Type.GetType(VymAssemblyQualifiedName);
                if (found == null)
                {
                    Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; i++)
                    {
                        Assembly asm = assemblies[i];
                        if (asm == null) continue;
                        try
                        {
                            found = asm.GetType(VymTypeFullName);
                            if (found != null) break;
                        }
                        catch
                        {
                            // Ignore dynamic/reflection-only assembly failures
                        }
                    }
                }

                if (found == null)
                {
                    return false;
                }

                MethodInfo versionMethod = found.GetMethod("vymGetVersion", BindingFlags.Static | BindingFlags.Public);
                if (versionMethod == null)
                {
                    LogWarning("Found VibeYourMaid API type, but vymGetVersion() is missing; ignoring.");
                    return false;
                }

                _vymType = found;
                _methodCache.Clear();
                _methodCache["vymGetVersion"] = versionMethod;

                object verObj = InvokeCached("vymGetVersion");
                Version = verObj as string ?? string.Empty;
                LogInfo("VibeYourMaid detected (version: " + (CompatHelpers.IsNullOrWhiteSpace(Version) ? "unknown" : Version) + ").");
                return true;
            }
            catch (Exception ex)
            {
                LogWarning("Error while probing VibeYourMaid: " + ex.Message);
                return false;
            }
        }

        private MethodInfo GetCachedMethod(string methodName)
        {
            if (_vymType == null || string.IsNullOrEmpty(methodName)) return null;

            MethodInfo method;
            if (_methodCache.TryGetValue(methodName, out method))
            {
                return method;
            }

            try
            {
                method = _vymType.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public);
            }
            catch
            {
                method = null;
            }

            _methodCache[methodName] = method;
            return method;
        }

        private object InvokeCached(string methodName, params object[] args)
        {
            if (_vymType == null) return null;

            MethodInfo method = GetCachedMethod(methodName);
            if (method == null)
            {
                LogWarning("VYM API method not found: " + methodName);
                return null;
            }

            try
            {
                return method.Invoke(null, args);
            }
            catch (Exception ex)
            {
                Exception inner = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                LogError("VYM API call failed (" + methodName + "): " + inner.Message);
                return null;
            }
        }

        public List<Maid> GetMaidList(int linkType)
        {
            if (IsAvailable && _settings != null && _settings.VymEnabled.Value)
            {
                List<Maid> vymMaids = InvokeCached("vymGetMaidList", linkType) as List<Maid>;
                if (vymMaids != null)
                {
                    return vymMaids;
                }
            }

            return CompatHelpers.GetVisibleMaids();
        }

        public Maid GetFrontMaid()
        {
            if (!IsAvailable) return null;
            return InvokeCached("vymGetFrontMaid") as Maid;
        }

        // ------------------------------------------------------------------
        // Simple (parameterless / fixed-argument) VYM actions
        // ------------------------------------------------------------------

        public void SelectFrontMaid() { InvokeCached("vymSelectFrontMaid"); }
        public void PrevMaid() { InvokeCached("vymPrevMaid", false); }
        public void NextMaid() { InvokeCached("vymNextMaid", false); }
        public void LeftMaid() { InvokeCached("vymLeftMaid", false); }
        public void RightMaid() { InvokeCached("vymRightMaid", false); }
        public void CamFront() { InvokeCached("vymCamAround", 1, 0f); }
        public void CamBack() { InvokeCached("vymCamAround", 1, 180f); }
        public void InsertMotion() { InvokeCached("vymInsertMotion"); }
        public void SumataMotion() { InvokeCached("vymSumataMotion"); }

        public void ExecuteSimpleGroup(string groupKey)
        {
            if (!IsAvailable || CompatHelpers.IsNullOrWhiteSpace(groupKey)) return;

            switch (groupKey.Trim())
            {
                case "vymSelectFrontMaid": SelectFrontMaid(); break;
                case "vymPrevMaid": PrevMaid(); break;
                case "vymNextMaid": NextMaid(); break;
                case "vymLeftMaid": LeftMaid(); break;
                case "vymRightMaid": RightMaid(); break;
                case "vymCamFront": CamFront(); break;
                case "vymCamBack": CamBack(); break;
                case "vymInsertMotion": InsertMotion(); break;
                case "vymSumataMotion": SumataMotion(); break;
                default:
                    LogWarning("Unknown VYM simple group: " + groupKey);
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Parameterized VYM actions (all 29 VymVoiceInfo groups + CamMove)
        // ------------------------------------------------------------------

        public void ExecuteCamMove(VymMoveInfo info)
        {
            if (!IsAvailable || info == null) return;
            InvokeCached("vymCamMove", info.move, info.useMoveValue);
        }

        public void SelectMaidName(string name) { InvokeCached("vymSelectMaidName", name); }
        public void MaidLink(string mode) { InvokeCached("vymMaidLink", mode); }

        public void CamDistance(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            float value = CompatHelpers.ParseFloatInvariant(trimmed.Replace("%", string.Empty));
            int moveType = 0;
            if (trimmed.EndsWith("%", StringComparison.Ordinal))
            {
                moveType = 2;
            }
            else if (IsSignedOffset(trimmed))
            {
                moveType = 1;
            }
            InvokeCached("vymCamDistance", value, moveType);
        }

        public void CamTarget(string rawDistance, string rawTarget)
        {
            float distance = CompatHelpers.ParseFloatInvariant(rawDistance);
            int target;
            if (!CompatHelpers.TryParseIntInvariant(rawTarget, out target)) return;
            InvokeCached("vymCamTarget", distance, Math.Abs(target), target < 0);
        }

        public void CamManHead(string rawMan, string rawLookDir)
        {
            int man;
            int dir;
            if (!CompatHelpers.TryParseIntInvariant(rawMan, out man)) return;
            if (!CompatHelpers.TryParseIntInvariant(rawLookDir, out dir)) return;
            InvokeCached("vymCamManHead", man, dir);
        }

        public void SetFps(string rawFps)
        {
            int fps;
            if (!CompatHelpers.TryParseIntInvariant(rawFps, out fps)) return;
            InvokeCached("vymLookPoint", fps, -1, -1);
        }

        public void SetFollow(string rawFollow)
        {
            int follow;
            if (!CompatHelpers.TryParseIntInvariant(rawFollow, out follow)) return;
            InvokeCached("vymLookPoint", -1, follow, -1);
        }

        public void SetLookPoint(string rawLookPoint)
        {
            int lookPoint;
            if (!CompatHelpers.TryParseIntInvariant(rawLookPoint, out lookPoint)) return;
            int follow = lookPoint == 11 ? 1 : -1;
            InvokeCached("vymLookPoint", -1, follow, lookPoint);
        }

        public void BoneHitHeight(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            float value = CompatHelpers.ParseFloatInvariant(trimmed);
            InvokeCached("vymBoneHitHeight", value, IsSignedOffset(trimmed));
        }

        public void SetCollider(string rawSlots, string rawEnabled)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawSlots)) return;
            string[] slots = rawSlots.Split(',');
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = slots[i] != null ? slots[i].Trim() : string.Empty;
            }

            bool enabled;
            if (!TryParseBool(rawEnabled, out enabled)) return;
            InvokeCached("vymCollider", slots, enabled);
        }

        public void SetExcite(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            int value;
            if (!CompatHelpers.TryParseIntInvariant(trimmed, out value)) return;
            InvokeCached("vymExcite", value, IsSignedOffset(trimmed));
        }

        public void SetManVisible(string rawValue)
        {
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return;
            InvokeCached("vymManVisible", value);
        }

        public void Syasei(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            int value;
            if (!CompatHelpers.TryParseIntInvariant(trimmed, out value)) return;
            InvokeCached("vymSyasei", value, IsSignedOffset(trimmed));
        }

        public void Fukitori(string rawValue)
        {
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return;
            InvokeCached("vymFukitori", value);
        }

        public void StartNyo(string rawValue)
        {
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return;
            InvokeCached("vymStartNyo", value);
        }

        public void StartSio(string rawValue)
        {
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return;
            InvokeCached("vymStartSio", value);
        }

        public void SetVibe(string rawValue)
        {
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return;
            int linkType = _settings != null ? _settings.VymVibeLinkType.Value : 1;
            InvokeCached("vymVibe", value, linkType);
        }

        public void SetVibeAuto(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            int value;
            if (!CompatHelpers.TryParseIntInvariant(trimmed, out value)) return;
            int linkType = _settings != null ? _settings.VymVibeLinkType.Value : 1;
            InvokeCached("vymVibeAuto", value, IsSignedOffset(trimmed), linkType);
        }

        public void SetKupa(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            float value = CompatHelpers.ParseFloatInvariant(trimmed);
            InvokeCached("vymKupa", value, IsSignedOffset(trimmed));
        }

        public void SetAnal(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            float value = CompatHelpers.ParseFloatInvariant(trimmed);
            InvokeCached("vymAnal", value, IsSignedOffset(trimmed));
        }

        public void SetBokki(string rawValue)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return;
            string trimmed = rawValue.Trim();
            float value = CompatHelpers.ParseFloatInvariant(trimmed);
            InvokeCached("vymBokki", value, IsSignedOffset(trimmed));
        }

        public void Unzip(string rawValue)
        {
            InvokeCached("vymUnzip", rawValue);
        }

        public void UnzipDerive(string rawValue)
        {
            string[] values = rawValue != null ? rawValue.Split(',') : null;
            InvokeCached("vymUnzipDerive", (object)values);
        }

        public void UnzipRandom(string rawValue)
        {
            InvokeCached("vymUnzipRandom", rawValue);
        }

        public void UnzipChange(string rawValue)
        {
            int value;
            if (!CompatHelpers.TryParseIntInvariant(rawValue, out value)) return;
            InvokeCached("vymUnzipChange", value);
        }

        public void RemoveMotion(string rawValue)
        {
            bool value;
            if (!TryParseBool(rawValue, out value)) return;
            InvokeCached("vymRemoveMotion", value);
        }

        public void AnalMode(string rawValue)
        {
            bool value;
            if (!TryParseBool(rawValue, out value)) return;
            InvokeCached("vymAnalMode", value);
        }

        public void SetVoiceSet(string voiceFile)
        {
            InvokeCached("vymVoiceSet", voiceFile);
        }

        public void SetKissVoiceSet(string voiceFile)
        {
            InvokeCached("vymKissVoiceSet", voiceFile);
        }

        public void ExecuteVoiceGroup(string groupKey, VymVoiceInfo info)
        {
            if (!IsAvailable || info == null || CompatHelpers.IsNullOrWhiteSpace(groupKey)) return;

            switch (groupKey.Trim())
            {
                case "vymSelectMaidName": SelectMaidName(info.value); break;
                case "vymMaidLink": MaidLink(info.value); break;
                case "vymCamDistance": CamDistance(info.value); break;
                case "vymCamTarget": CamTarget(info.value, info.value2); break;
                case "vymCamManHead": CamManHead(info.value, info.value2); break;
                case "vymFps": SetFps(info.value); break;
                case "vymFollow": SetFollow(info.value); break;
                case "vymLookPoint": SetLookPoint(info.value); break;
                case "vymBoneHitHeight": BoneHitHeight(info.value); break;
                case "vymCollider": SetCollider(info.value, info.value2); break;
                case "vymExcite": SetExcite(info.value); break;
                case "vymManVisible": SetManVisible(info.value); break;
                case "vymSyasei": Syasei(info.value); break;
                case "vymFukitori": Fukitori(info.value); break;
                case "vymStartNyo": StartNyo(info.value); break;
                case "vymStartSio": StartSio(info.value); break;
                case "vymVibe": SetVibe(info.value); break;
                case "vymVibeAuto": SetVibeAuto(info.value); break;
                case "vymKupa": SetKupa(info.value); break;
                case "vymAnal": SetAnal(info.value); break;
                case "vymBokki": SetBokki(info.value); break;
                case "vymUnzip": Unzip(info.value); break;
                case "vymUnzipDerive": UnzipDerive(info.value); break;
                case "vymUnzipRandom": UnzipRandom(info.value); break;
                case "vymUnzipChange": UnzipChange(info.value); break;
                case "vymRemoveMotion": RemoveMotion(info.value); break;
                case "vymAnalMode": AnalMode(info.value); break;
                case "vymVoiceSet": SetVoiceSet(info.value); break;
                case "vymKissVoiceSet": SetKissVoiceSet(info.value); break;
                default:
                    LogWarning("Unknown VYM voice group: " + groupKey);
                    break;
            }
        }

        /// <summary>
        /// Executes a combined VYM voiceSet / motion / face command.
        /// Reads FadeTime and LinkType dynamically and never clobbers face on motion-only entries.
        /// </summary>
        public void ExecuteFaceMotion(VymFaceMotionInfo info)
        {
            if (!IsAvailable || info == null) return;

            if (!CompatHelpers.IsNullOrWhiteSpace(info.voiceSet))
            {
                SetVoiceSet(info.voiceSet);
            }

            if (info.motion != null && info.motion.Length > 0)
            {
                bool loop = string.Equals(info.loop, "true", StringComparison.OrdinalIgnoreCase);
                float motionFade = _settings != null ? _settings.MotionFadeTime.Value : 0.7f;
                int motionLinkType = _settings != null ? _settings.VymMotionLinkType.Value : 0;
                InvokeCached("vymMotion", info.motion, new float[] { motionFade }, loop, motionLinkType);
            }

            if (info.tags != null && info.tags.Length > 0)
            {
                int faceLinkType = _settings != null ? _settings.VymFaceLinkType.Value : 0;
                InvokeCached("vymFaceBlend", info.tags, faceLinkType);
            }
            else if (!CompatHelpers.IsNullOrWhiteSpace(info.face) || !CompatHelpers.IsNullOrWhiteSpace(info.blend))
            {
                float faceFade = _settings != null ? _settings.FaceFadeTime.Value : 0.5f;
                int faceLinkType = _settings != null ? _settings.VymFaceLinkType.Value : 0;
                InvokeCached("vymFace", info.face, info.blend, faceFade, faceLinkType);
            }
        }

        /// <summary>
        /// Reflectively modifies a field on VibeYourMaid's config object and calls vymInitConfig() if requested.
        /// </summary>
        public void ExecuteVymConfig(VymConfigInfo info)
        {
            if (!IsAvailable || info == null || CompatHelpers.IsNullOrWhiteSpace(info.name)) return;

            try
            {
                object cfgObj = InvokeCached("vymGetConfig");
                if (cfgObj == null) return;

                Type cfgType = cfgObj.GetType();
                if (_cachedConfigType != cfgType)
                {
                    _cachedConfigType = cfgType;
                    _configFieldCache.Clear();
                }

                string fieldName = info.name.Trim();
                FieldInfo field;
                if (!_configFieldCache.TryGetValue(fieldName, out field))
                {
                    field = cfgType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    _configFieldCache[fieldName] = field;
                }

                if (field == null)
                {
                    LogWarning("VYM config field not found: " + fieldName);
                    return;
                }

                Type fieldType = field.FieldType;
                if (fieldType == typeof(bool))
                {
                    bool value;
                    if (string.Equals(info.value != null ? info.value.Trim() : null, "toggle", StringComparison.OrdinalIgnoreCase))
                    {
                        value = !(bool)field.GetValue(cfgObj);
                    }
                    else if (!TryParseBool(info.value, out value))
                    {
                        LogWarning("VYM config invalid bool value for " + fieldName + ": " + info.value);
                        return;
                    }
                    field.SetValue(cfgObj, value);
                }
                else if (fieldType == typeof(int))
                {
                    int value;
                    if (!CompatHelpers.TryParseIntInvariant(info.value, out value))
                    {
                        LogWarning("VYM config invalid int value for " + fieldName + ": " + info.value);
                        return;
                    }
                    field.SetValue(cfgObj, value);
                }
                else if (fieldType == typeof(float))
                {
                    float value;
                    if (!CompatHelpers.TryParseFloatInvariant(info.value, out value))
                    {
                        LogWarning("VYM config invalid float value for " + fieldName + ": " + info.value);
                        return;
                    }
                    field.SetValue(cfgObj, value);
                }
                else if (fieldType == typeof(string))
                {
                    field.SetValue(cfgObj, info.value);
                }
                else
                {
                    LogWarning("VYM config unsupported field type: " + fieldName + " (" + fieldType.Name + ")");
                    return;
                }

                LogInfo("VYM config updated: " + fieldName + " = " + info.value);
                if (info.init)
                {
                    InvokeCached("vymInitConfig");
                }
            }
            catch (Exception ex)
            {
                LogError("ExecuteVymConfig failed for '" + info.name + "': " + ex.Message);
            }
        }

        private static bool IsSignedOffset(string trimmedValue)
        {
            return !string.IsNullOrEmpty(trimmedValue) &&
                   (trimmedValue[0] == '+' || trimmedValue[0] == '-');
        }

        private static bool TryParseBool(string rawValue, out bool result)
        {
            result = false;
            if (CompatHelpers.IsNullOrWhiteSpace(rawValue)) return false;
            return bool.TryParse(rawValue.Trim(), out result);
        }

        private void LogInfo(string message)
        {
            if (_logger != null) _logger.LogInfo(message);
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
