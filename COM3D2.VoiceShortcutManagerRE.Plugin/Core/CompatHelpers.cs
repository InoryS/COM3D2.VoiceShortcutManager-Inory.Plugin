using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Core
{
    /// <summary>
    /// .NET 3.5 / Unity 5.6 & .NET 4.8 / Unity 2022.3 compatibility helpers and safe game enumeration utilities.
    /// </summary>
    public static class CompatHelpers
    {
        private static readonly object SlotCacheLock = new object();
        private static Dictionary<string, TBody.SlotID> _slotIdCache;

        private static readonly object MpnCacheLock = new object();
        private static Dictionary<string, MPN> _mpnCache;

        private static readonly object RegexCacheLock = new object();
        private static readonly Dictionary<string, Regex> RegexCache = new Dictionary<string, Regex>(StringComparer.Ordinal);
        private static readonly HashSet<string> InvalidRegexPatterns = new HashSet<string>(StringComparer.Ordinal);

        private static bool _npcMaidFieldChecked;
        private static FieldInfo _npcMaidField;

        public static bool IsNullOrWhiteSpace(string value)
        {
            if (value == null) return true;
            for (int i = 0; i < value.Length; i++)
            {
                if (!char.IsWhiteSpace(value[i])) return false;
            }
            return true;
        }

        public static bool TryParseEnum<T>(string value, out T result) where T : struct
        {
            return TryParseEnum(value, true, out result);
        }

        public static bool TryParseEnum<T>(string value, bool ignoreCase, out T result) where T : struct
        {
            result = default(T);
            if (IsNullOrWhiteSpace(value)) return false;

            string trimmed = value.Trim();
            try
            {
                if (!typeof(T).IsEnum) return false;
                object parsed = Enum.Parse(typeof(T), trimmed, ignoreCase);
                if (parsed is T)
                {
                    result = (T)parsed;
                    return true;
                }
            }
            catch
            {
                // Ignore invalid enum names
            }

            return false;
        }

        public static float ParseFloatInvariant(string value, float defaultValue = 0f)
        {
            float parsed;
            return TryParseFloatInvariant(value, out parsed) ? parsed : defaultValue;
        }

        public static bool TryParseFloatInvariant(string value, out float result)
        {
            result = 0f;
            if (IsNullOrWhiteSpace(value)) return false;
            return float.TryParse(
                value.Trim(),
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out result);
        }

        public static bool TryParseIntInvariant(string value, out int result)
        {
            result = 0;
            if (IsNullOrWhiteSpace(value)) return false;
            return int.TryParse(
                value.Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out result);
        }

        public static string CombinePath(params string[] parts)
        {
            if (parts == null || parts.Length == 0) return string.Empty;
            string current = parts[0] ?? string.Empty;
            for (int i = 1; i < parts.Length; i++)
            {
                if (parts[i] != null)
                {
                    current = Path.Combine(current, parts[i]);
                }
            }
            return current;
        }

        public static string[] CleanPhrases(IEnumerable<string> phrases)
        {
            if (phrases == null) return new string[0];

            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in phrases)
            {
                if (IsNullOrWhiteSpace(raw)) continue;
                string trimmed = raw.Trim();
                if (seen.Add(trimmed))
                {
                    result.Add(trimmed);
                }
            }
            return result.ToArray();
        }

        public static bool TryGetSlotId(string slotName, out TBody.SlotID slotId)
        {
            slotId = TBody.SlotID.body;
            if (IsNullOrWhiteSpace(slotName)) return false;

            EnsureSlotCache();
            return _slotIdCache.TryGetValue(slotName.Trim(), out slotId);
        }

        private static void EnsureSlotCache()
        {
            if (_slotIdCache != null) return;
            lock (SlotCacheLock)
            {
                if (_slotIdCache != null) return;
                Dictionary<string, TBody.SlotID> map = new Dictionary<string, TBody.SlotID>(StringComparer.OrdinalIgnoreCase);
                string[] names = Enum.GetNames(typeof(TBody.SlotID));
                Array values = Enum.GetValues(typeof(TBody.SlotID));
                for (int i = 0; i < names.Length && i < values.Length; i++)
                {
                    if (!map.ContainsKey(names[i]))
                    {
                        map.Add(names[i], (TBody.SlotID)values.GetValue(i));
                    }
                }
                _slotIdCache = map;
            }
        }

        public static bool TryGetMpn(string mpnName, out MPN mpn)
        {
            mpn = MPN.null_mpn;
            if (IsNullOrWhiteSpace(mpnName)) return false;

            EnsureMpnCache();
            return _mpnCache.TryGetValue(mpnName.Trim(), out mpn);
        }

        private static void EnsureMpnCache()
        {
            if (_mpnCache != null) return;
            lock (MpnCacheLock)
            {
                if (_mpnCache != null) return;
                Dictionary<string, MPN> map = new Dictionary<string, MPN>(StringComparer.OrdinalIgnoreCase);
                string[] names = Enum.GetNames(typeof(MPN));
                Array values = Enum.GetValues(typeof(MPN));
                for (int i = 0; i < names.Length && i < values.Length; i++)
                {
                    if (!map.ContainsKey(names[i]))
                    {
                        map.Add(names[i], (MPN)values.GetValue(i));
                    }
                }
                _mpnCache = map;
            }
        }

        public static bool SafeRegexIsMatch(string input, string pattern)
        {
            return SafeRegexIsMatch(input, pattern, RegexOptions.None);
        }

        public static bool SafeRegexIsMatch(string input, string pattern, RegexOptions options)
        {
            if (input == null || pattern == null) return false;

            string cacheKey = ((int)options).ToString(CultureInfo.InvariantCulture) + "|" + pattern;
            Regex regex;
            lock (RegexCacheLock)
            {
                if (InvalidRegexPatterns.Contains(cacheKey)) return false;

                if (!RegexCache.TryGetValue(cacheKey, out regex))
                {
                    try
                    {
                        regex = new Regex(pattern, options);
                        if (RegexCache.Count > 512)
                        {
                            RegexCache.Clear();
                        }
                        RegexCache[cacheKey] = regex;
                    }
                    catch (ArgumentException)
                    {
                        InvalidRegexPatterns.Add(cacheKey);
                        return false;
                    }
                }
            }

            try
            {
                return regex.IsMatch(input);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Safely enumerates all TBodySkin slots (including COM3D2.5 CRC child sub-slots),
        /// deduplicated by reference.
        /// </summary>
        public static List<TBodySkin> GetAllBodySkins(TBody body)
        {
            List<TBodySkin> result = new List<TBodySkin>();
            if (body == null || body.goSlot == null) return result;

            HashSet<TBodySkin> seen = new HashSet<TBodySkin>();
            int parentCount = body.goSlot.Count;
            for (int i = 0; i < parentCount; i++)
            {
                TBodySkin parentSkin = body.goSlot[i];
                if (parentSkin != null && seen.Add(parentSkin))
                {
                    result.Add(parentSkin);
                }

#if COM3D25_UNITY_2022
                if (body.goSlot.HasChildren(i))
                {
                    int childCount = body.goSlot.CountChildren(i);
                    for (int j = 0; j < childCount; j++)
                    {
                        TBodySkin childSkin = body.goSlot[i, j];
                        if (childSkin != null && seen.Add(childSkin))
                        {
                            result.Add(childSkin);
                        }
                    }
                }
#endif
            }

            return result;
        }

        /// <summary>
        /// Always returns a NEW list containing all stock maids, stock NPC maids, and active maids.
        /// Never mutates CharacterMgr's internal lists.
        /// </summary>
        public static List<Maid> GetAllStockAndNpcMaids()
        {
            List<Maid> result = new List<Maid>();
            GameMain gameMain = GameMain.Instance;
            if (gameMain == null || gameMain.CharacterMgr == null) return result;

            CharacterMgr charMgr = gameMain.CharacterMgr;
            HashSet<Maid> seen = new HashSet<Maid>();

            try
            {
                List<Maid> stockMaids = charMgr.GetStockMaidList();
                if (stockMaids != null)
                {
                    for (int i = 0; i < stockMaids.Count; i++)
                    {
                        Maid maid = stockMaids[i];
                        if (maid != null && seen.Add(maid))
                        {
                            result.Add(maid);
                        }
                    }
                }
            }
            catch
            {
                // Fallback to indexed stock maid enumeration
                int count = charMgr.GetStockMaidCount();
                for (int i = 0; i < count; i++)
                {
                    Maid maid = charMgr.GetStockMaid(i);
                    if (maid != null && seen.Add(maid))
                    {
                        result.Add(maid);
                    }
                }
            }

            try
            {
                if (!_npcMaidFieldChecked)
                {
                    _npcMaidFieldChecked = true;
                    _npcMaidField = typeof(CharacterMgr).GetField(
                        "m_listStockNpcMaid",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                }

                if (_npcMaidField != null)
                {
                    List<Maid> npcMaids = _npcMaidField.GetValue(charMgr) as List<Maid>;
                    if (npcMaids != null)
                    {
                        for (int i = 0; i < npcMaids.Count; i++)
                        {
                            Maid npc = npcMaids[i];
                            if (npc != null && seen.Add(npc))
                            {
                                result.Add(npc);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore NPC list reflection failure
            }

            try
            {
                int activeCount = charMgr.GetMaidCount();
                for (int i = 0; i < activeCount; i++)
                {
                    Maid active = charMgr.GetMaid(i);
                    if (active != null && !active.boMAN && seen.Add(active))
                    {
                        result.Add(active);
                    }
                }
            }
            catch
            {
                // Ignore active slot enumeration failure
            }

            return result;
        }

        public static List<Maid> GetVisibleMaids()
        {
            List<Maid> all = GetAllStockAndNpcMaids();
            List<Maid> visible = new List<Maid>();
            for (int i = 0; i < all.Count; i++)
            {
                Maid maid = all[i];
                if (maid != null && !maid.boMAN && maid.Visible && maid.body0 != null)
                {
                    visible.Add(maid);
                }
            }
            return visible;
        }

        public static List<Maid> GetVisibleMen()
        {
            List<Maid> result = new List<Maid>();
            GameMain gameMain = GameMain.Instance;
            if (gameMain == null || gameMain.CharacterMgr == null) return result;

            CharacterMgr charMgr = gameMain.CharacterMgr;
            HashSet<Maid> seen = new HashSet<Maid>();

            try
            {
                int stockManCount = charMgr.GetStockManCount();
                for (int i = 0; i < stockManCount; i++)
                {
                    Maid man = charMgr.GetStockMan(i);
                    TryAddVisibleMan(man, seen, result);
                }
            }
            catch
            {
                // Ignore
            }

            try
            {
                int activeManCount = charMgr.GetManCount();
                for (int i = 0; i < activeManCount; i++)
                {
                    Maid man = charMgr.GetMan(i);
                    TryAddVisibleMan(man, seen, result);
                }
            }
            catch
            {
                // Ignore
            }

            return result;
        }

        private static void TryAddVisibleMan(Maid man, HashSet<Maid> seen, List<Maid> result)
        {
            if (man == null) return;

            bool isVisible = man.Visible;
#if COM3D25_UNITY_2022
            if (!isVisible && man.HasNewRealMan && man.pairMan != null && man.pairMan.Visible)
            {
                isVisible = true;
            }
#endif
            if (isVisible && seen.Add(man))
            {
                result.Add(man);
            }
        }

        public static Maid GetActiveMaid(int index = 0)
        {
            GameMain gameMain = GameMain.Instance;
            if (gameMain == null || gameMain.CharacterMgr == null) return null;
            if (index < 0 || index >= gameMain.CharacterMgr.GetMaidCount()) return null;
            return gameMain.CharacterMgr.GetMaid(index);
        }
    }
}
