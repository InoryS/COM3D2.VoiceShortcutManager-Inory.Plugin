using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using UnityEngine.SceneManagement;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Core
{
    public sealed class LiveYotogiCommandInfo
    {
        public string InternalName { get; set; }
        public string DisplayLabel { get; set; }
        public string GroupName { get; set; }
        public string SkillName { get; set; }
        public UIButton Button { get; set; }
        public bool IsEnabled { get; set; }
        public bool Visible { get; set; }
        public Action Invoke { get; set; }
        public Action ForceInvoke { get; set; }
    }

    /// <summary>
    /// Snapshot of the active scene, Yotogi state, visible characters, ADV backlog, and VYM availability.
    /// Used by command handlers and VoiceCommandRegistry to gate scene availability cleanly.
    /// </summary>
    public sealed class SceneContext
    {
        private static bool _backlogFieldChecked;
        private static FieldInfo _backlogField;

        private static bool _oldPlayingSkillFieldChecked;
        private static FieldInfo _oldPlayingSkillField;

        public string SceneName { get; private set; }
        public string UnitySceneName { get; private set; }
        public int SceneBuildIndex { get; private set; }
        public bool IsVR { get; private set; }

        public bool IsYotogi { get; private set; }
        public bool IsOldYotogi { get; private set; }
        public bool IsAnyYotogi
        {
            get { return IsYotogi || IsOldYotogi; }
        }

        public bool IsYotogiPlaying { get; private set; }
        public string YotogiScreenName { get; private set; }
        public string YotogiSkillName { get; private set; }
        public List<LiveYotogiCommandInfo> ActiveYotogiCommands { get; private set; }

        public List<Maid> VisibleMaids { get; private set; }
        public List<Maid> VisibleMen { get; private set; }

        public bool HasAdvMessageWindow { get; private set; }
        public bool HasVoicedBacklog { get; private set; }
        public bool HasVym { get; private set; }

        public int ActiveMaidCount { get; private set; }

        public int VisibleMaidCount
        {
            get { return VisibleMaids != null ? VisibleMaids.Count : 0; }
        }

        public int VisibleManCount
        {
            get { return VisibleMen != null ? VisibleMen.Count : 0; }
        }

        public SceneContext()
        {
            SceneName = string.Empty;
            UnitySceneName = string.Empty;
            SceneBuildIndex = -1;
            YotogiScreenName = string.Empty;
            YotogiSkillName = string.Empty;
            ActiveYotogiCommands = new List<LiveYotogiCommandInfo>();
            VisibleMaids = new List<Maid>();
            VisibleMen = new List<Maid>();
        }

        public void Refresh(
            bool hasVym,
            List<LiveYotogiCommandInfo> liveYotogiCommands = null,
            string yotogiSkillName = null)
        {
            HasVym = hasVym;

            try
            {
                Scene activeScene = SceneManager.GetActiveScene();
                UnitySceneName = activeScene.name ?? string.Empty;
                SceneBuildIndex = activeScene.buildIndex;
            }
            catch
            {
                UnitySceneName = string.Empty;
                SceneBuildIndex = -1;
            }

            GameMain gameMain = null;
            try
            {
                gameMain = GameMain.Instance;
            }
            catch
            {
                gameMain = null;
            }

            if (gameMain != null)
            {
                try
                {
                    string nowScene = gameMain.GetNowSceneName();
                    SceneName = !CompatHelpers.IsNullOrWhiteSpace(nowScene) ? nowScene : UnitySceneName;
                }
                catch
                {
                    SceneName = UnitySceneName;
                }

                try
                {
                    IsVR = gameMain.VRMode;
                }
                catch
                {
                    IsVR = false;
                }
            }
            else
            {
                SceneName = UnitySceneName;
                IsVR = false;
            }

            RefreshYotogiState(liveYotogiCommands, yotogiSkillName);
            RefreshCharacterState(gameMain);
            RefreshAdvState(gameMain);
        }

        private void RefreshYotogiState(List<LiveYotogiCommandInfo> liveYotogiCommands, string yotogiSkillName)
        {
            IsYotogi = false;
            IsOldYotogi = false;
            IsYotogiPlaying = false;
            YotogiScreenName = string.Empty;
            YotogiSkillName = yotogiSkillName ?? string.Empty;

            try
            {
                if (YotogiManager.instans != null)
                {
                    IsYotogi = true;
                    YotogiScreenName = YotogiManager.instans.cur_call_screen_name ?? string.Empty;
                    IsYotogiPlaying = YotogiManager.instans.playing_skill != null ||
                        string.Equals(YotogiScreenName, "Play", StringComparison.OrdinalIgnoreCase);

                    if (CompatHelpers.IsNullOrWhiteSpace(YotogiSkillName) &&
                        YotogiManager.instans.playing_skill != null &&
                        YotogiManager.instans.playing_skill.skill_pair != null &&
                        YotogiManager.instans.playing_skill.skill_pair.base_data != null)
                    {
                        YotogiSkillName = YotogiManager.instans.playing_skill.skill_pair.base_data.name ?? string.Empty;
                    }
                }
                else if (YotogiOldManager.instans != null)
                {
                    IsOldYotogi = true;
                    YotogiScreenName = YotogiOldManager.instans.cur_call_screen_name ?? string.Empty;
                    IsYotogiPlaying = string.Equals(YotogiScreenName, "Play", StringComparison.OrdinalIgnoreCase);

                    if (!IsYotogiPlaying && YotogiOldManager.instans.play_mgr != null)
                    {
                        if (!_oldPlayingSkillFieldChecked)
                        {
                            _oldPlayingSkillFieldChecked = true;
                            _oldPlayingSkillField = typeof(YotogiOldPlayManager).GetField(
                                "playing_skill_",
                                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        }

                        if (_oldPlayingSkillField != null)
                        {
                            IsYotogiPlaying = _oldPlayingSkillField.GetValue(YotogiOldManager.instans.play_mgr) != null;
                        }
                    }
                }
            }
            catch
            {
                // Ignore transient Unity destroyed object exceptions
            }

            if (liveYotogiCommands != null)
            {
                ActiveYotogiCommands = new List<LiveYotogiCommandInfo>(liveYotogiCommands);
            }
            else
            {
                ActiveYotogiCommands = new List<LiveYotogiCommandInfo>();
            }
        }

        private void RefreshCharacterState(GameMain gameMain)
        {
            VisibleMaids = CompatHelpers.GetVisibleMaids();
            VisibleMen = CompatHelpers.GetVisibleMen();

            int activeCount = 0;
            if (gameMain != null && gameMain.CharacterMgr != null)
            {
                try
                {
                    int slotCount = gameMain.CharacterMgr.GetMaidCount();
                    for (int i = 0; i < slotCount; i++)
                    {
                        Maid m = gameMain.CharacterMgr.GetMaid(i);
                        if (m != null && !m.boMAN)
                        {
                            activeCount++;
                        }
                    }
                }
                catch
                {
                    // Ignore
                }
            }

            ActiveMaidCount = activeCount;
        }

        private void RefreshAdvState(GameMain gameMain)
        {
            HasAdvMessageWindow = false;
            HasVoicedBacklog = false;

            if (gameMain == null) return;

            try
            {
                MessageWindowMgr msgWnd = gameMain.MsgWnd;
                if (msgWnd != null)
                {
                    HasAdvMessageWindow = msgWnd.IsVisibleMessageViewer;
                    if (!HasAdvMessageWindow &&
                        gameMain.ScriptMgr != null &&
                        gameMain.ScriptMgr.adv_kag != null &&
                        gameMain.ScriptMgr.adv_kag.enabled)
                    {
                        HasAdvMessageWindow = true;
                    }

                    if (!_backlogFieldChecked)
                    {
                        _backlogFieldChecked = true;
                        _backlogField = typeof(MessageWindowMgr).GetField(
                            "m_listBacklogUnit",
                            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    }

                    if (_backlogField != null)
                    {
                        List<BacklogCtrl.BacklogUnit> backlog =
                            _backlogField.GetValue(msgWnd) as List<BacklogCtrl.BacklogUnit>;
                        if (backlog != null)
                        {
                            for (int i = backlog.Count - 1; i >= 0; i--)
                            {
                                BacklogCtrl.BacklogUnit unit = backlog[i];
                                if (unit != null && !string.IsNullOrEmpty(unit.m_voiceId))
                                {
                                    HasVoicedBacklog = true;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore ADV check errors during early boot
            }
        }

        public bool IsShortcutValidForScene(ShortcutEntry entry)
        {
            if (entry == null) return false;

            bool regexOk = true;
            if (!CompatHelpers.IsNullOrWhiteSpace(entry.sceneRegex))
            {
                regexOk = CompatHelpers.SafeRegexIsMatch(SceneName ?? string.Empty, entry.sceneRegex);
            }

            bool idOk = true;
            if (!CompatHelpers.IsNullOrWhiteSpace(entry.sceneId))
            {
                string cleanedIdPattern = entry.sceneId.Trim().TrimStart('^').TrimEnd('$');
                string sceneIdStr = SceneBuildIndex.ToString(CultureInfo.InvariantCulture);
                idOk = CompatHelpers.SafeRegexIsMatch(sceneIdStr, "^" + cleanedIdPattern + "$");
            }

            return regexOk && idOk;
        }
    }
}
