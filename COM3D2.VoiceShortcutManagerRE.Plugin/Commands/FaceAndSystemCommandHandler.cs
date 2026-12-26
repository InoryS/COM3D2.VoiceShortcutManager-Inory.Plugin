using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using HarmonyLib;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Commands
{
    /// <summary>
    /// Handles eye &amp; head gaze commands, ADV auto-mode, ADV voice backlog replay,
    /// plugin self-config voice commands, and Win32 keyboard shortcut execution.
    /// </summary>
    public sealed class FaceAndSystemCommandHandler
    {
        private static readonly FieldInfo BacklogUnitListField =
            AccessTools.Field(typeof(MessageWindowMgr), "m_listBacklogUnit");

        private readonly ManualLogSource _logger;
        private readonly PluginSettings _settings;
        private readonly VymBridge _vymBridge;

        public FaceAndSystemCommandHandler(
            ManualLogSource logger,
            PluginSettings settings,
            VymBridge vymBridge)
        {
            _logger = logger;
            _settings = settings;
            _vymBridge = vymBridge;
        }

        public List<Maid> GetEyeFaceTargetMaids()
        {
            if (_settings != null &&
                _settings.VymEnabled.Value &&
                _vymBridge != null &&
                _vymBridge.IsAvailable)
            {
                return _vymBridge.GetMaidList(_settings.VymEyeFaceLinkType.Value);
            }

            return CompatHelpers.GetVisibleMaids();
        }

        // ------------------------------------------------------------------
        // Eye & Head Direction Commands
        // ------------------------------------------------------------------

        public void SetEyeToCamera(bool enabled)
        {
            List<Maid> maids = GetEyeFaceTargetMaids();
            for (int i = 0; i < maids.Count; i++)
            {
                Maid maid = maids[i];
                if (maid == null || !maid.Visible || maid.body0 == null) continue;

                try
                {
                    if (enabled)
                    {
                        Maid.EyeMoveType moveType = maid.body0.boHeadToCam
                            ? Maid.EyeMoveType.目と顔を向ける
                            : Maid.EyeMoveType.目だけ向ける;
                        maid.EyeToCamera(moveType, 1.0f);
                    }

                    maid.body0.boEyeToCam = enabled;
                }
                catch (Exception ex)
                {
                    LogDebug("SetEyeToCamera failed: " + ex.Message);
                }
            }
        }

        public void SetHeadToCamera(bool enabled)
        {
            List<Maid> maids = GetEyeFaceTargetMaids();
            for (int i = 0; i < maids.Count; i++)
            {
                Maid maid = maids[i];
                if (maid == null || !maid.Visible || maid.body0 == null) continue;

                try
                {
                    maid.EyeToCamera(Maid.EyeMoveType.目と顔を向ける, 1.0f);
                    maid.body0.boHeadToCam = enabled;
                }
                catch (Exception ex)
                {
                    LogDebug("SetHeadToCamera failed: " + ex.Message);
                }
            }
        }

        public void EyeLookAway()
        {
            List<Maid> maids = GetEyeFaceTargetMaids();
            for (int i = 0; i < maids.Count; i++)
            {
                Maid maid = maids[i];
                if (maid == null || !maid.Visible || maid.body0 == null) continue;

                try
                {
                    maid.EyeToCamera(Maid.EyeMoveType.目だけそらす, 1.0f);
                }
                catch (Exception ex)
                {
                    LogDebug("EyeLookAway failed: " + ex.Message);
                }
            }
        }

        public void HeadLookAway()
        {
            List<Maid> maids = GetEyeFaceTargetMaids();
            for (int i = 0; i < maids.Count; i++)
            {
                Maid maid = maids[i];
                if (maid == null || !maid.Visible || maid.body0 == null) continue;

                try
                {
                    maid.EyeToCamera(Maid.EyeMoveType.顔をそらす, 1.0f);
                }
                catch (Exception ex)
                {
                    LogDebug("HeadLookAway failed: " + ex.Message);
                }
            }
        }

        // ------------------------------------------------------------------
        // ADV Auto Mode & Backlog Voice Replay
        // ------------------------------------------------------------------

        public void SetAutoMode(bool auto)
        {
            try
            {
                GameMain gameMain = GameMain.Instance;
                if (gameMain == null || gameMain.ScriptMgr == null || gameMain.ScriptMgr.adv_kag == null)
                {
                    return;
                }

                ADVKagManager advKag = gameMain.ScriptMgr.adv_kag as ADVKagManager;
                if (advKag == null) return;
                bool changed = advKag.auto_mode != auto;

                if (changed && gameMain.MsgWnd != null)
                {
                    gameMain.MsgWnd.CallEvent(MessageWindowMgr.MessageWindowUnderButton.Auto);
                }

                advKag.auto_mode = auto;
                LogDebug("ADV Auto Mode set to: " + auto);
            }
            catch (Exception ex)
            {
                LogError("SetAutoMode failed: " + ex.Message);
            }
        }

        public void PlayBacklogVoice(int skipCount)
        {
            try
            {
                GameMain gameMain = GameMain.Instance;
                if (gameMain == null || gameMain.MsgWnd == null) return;

                MessageWindowMgr msgWnd = gameMain.MsgWnd;
                List<BacklogCtrl.BacklogUnit> backlogList = BacklogUnitListField != null
                    ? BacklogUnitListField.GetValue(msgWnd) as List<BacklogCtrl.BacklogUnit>
                    : null;

                if (backlogList != null)
                {
                    int remainingSkip = skipCount < 0 ? 0 : skipCount;
                    for (int i = backlogList.Count - 1; i >= 0; i--)
                    {
                        BacklogCtrl.BacklogUnit unit = backlogList[i];
                        if (unit == null || string.IsNullOrEmpty(unit.m_voiceId)) continue;

                        if (remainingSkip > 0)
                        {
                            remainingSkip--;
                            continue;
                        }

                        if (_settings != null && _settings.PlayVoiceMaidPos.Value)
                        {
                            List<Maid> visibleMaids = CompatHelpers.GetVisibleMaids();
                            for (int j = 0; j < visibleMaids.Count; j++)
                            {
                                Maid maid = visibleMaids[j];
                                if (maid == null || !maid.Visible || maid.status == null || maid.AudioMan == null) continue;

                                if (string.Equals(maid.status.firstName, unit.m_speakerName, StringComparison.Ordinal) ||
                                    string.Equals(maid.status.lastName, unit.m_speakerName, StringComparison.Ordinal))
                                {
                                    LogDebug("PlayBacklogVoice (3D maid): " + unit.m_speakerName + " -> " + unit.m_voiceId);
                                    maid.AudioMan.LoadPlay(unit.m_voiceId, 0f, false, false);
                                    return;
                                }
                            }
                        }

                        if (gameMain.SoundMgr != null)
                        {
                            LogDebug("PlayBacklogVoice (dummy): " + unit.m_voiceId);
                            gameMain.SoundMgr.PlayDummyVoice(
                                unit.m_voiceId,
                                0f,
                                false,
                                false,
                                50,
                                AudioSourceMgr.Type.Voice);
                            return;
                        }
                    }
                }

                // Fallback to standard message window voice replay button
                msgWnd.CallEvent(MessageWindowMgr.MessageWindowUnderButton.Voice);
            }
            catch (Exception ex)
            {
                LogError("PlayBacklogVoice failed: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // Plugin Self-Config Voice Command & Keyboard Shortcuts
        // ------------------------------------------------------------------

        public void ApplyPluginConfig(ConfigInfo info)
        {
            if (info == null || _settings == null) return;

            string summary;
            if (_settings.TryApplyDynamicSetting(info.name, info.value, out summary))
            {
                LogInfo("Applied voice setting: " + summary);
            }
            else
            {
                LogWarning("Failed to apply voice setting: " + (info.name ?? "<null>") + " = " + (info.value ?? "<null>"));
            }
        }

        public bool ExecuteShortcut(MonoBehaviour coroutineHost, ShortcutEntry entry)
        {
            if (entry == null || CompatHelpers.IsNullOrWhiteSpace(entry.key))
            {
                return false;
            }

            float keyUpDelay = _settings != null ? _settings.KeyUpDelay.Value : 0.01f;
            bool sent = Win32SendInput.TrySendKeyCombo(
                coroutineHost,
                entry.key,
                entry.shift,
                entry.ctrl,
                entry.alt,
                keyUpDelay);

            if (!sent)
            {
                LogWarning("Invalid shortcut key name: '" + entry.key + "' on shortcut '" + (entry.label ?? entry.name ?? string.Empty) + "'.");
            }
            else
            {
                LogDebug("Executed shortcut: " + VirtualKeyHelper.FormatKeyCombo(entry.key, entry.shift, entry.ctrl, entry.alt));
            }

            return sent;
        }

        private void LogInfo(string message)
        {
            if (_logger != null) _logger.LogInfo(message);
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
