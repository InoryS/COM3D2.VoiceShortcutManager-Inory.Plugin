using System;
using System.Collections.Generic;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Core
{
    public enum VoiceCommandCategory
    {
        Yotogi,
        Clothing,
        EyeHead,
        ShapeKeys,
        Props,
        System,
        Shortcuts,
        Vym
    }

    public sealed class VoiceCommandItem
    {
        public string Id { get; set; }
        public VoiceCommandCategory Category { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public string TargetSummary { get; set; }
        public List<string> Phrases { get; set; }
        public bool IsAvailableInCurrentScene { get; set; }
        public string UnavailableReason { get; set; }
        public bool IsCustom { get; set; }
        public bool IsEnabled { get; set; }

        // Metadata for UI editing/deletion
        public string SourceType { get; set; }
        public string SourceKey { get; set; }
        public int SourceIndex { get; set; }

        public Action Execute { get; set; }
        public Action ForceExecute { get; set; }

        public VoiceCommandItem()
        {
            Id = string.Empty;
            DisplayName = string.Empty;
            Description = string.Empty;
            TargetSummary = string.Empty;
            Phrases = new List<string>();
            IsAvailableInCurrentScene = true;
            UnavailableReason = string.Empty;
            IsEnabled = true;
            SourceType = string.Empty;
            SourceKey = string.Empty;
            SourceIndex = -1;
        }
    }

    /// <summary>
    /// Central command registry maintaining all known voice commands, their scene availability,
    /// case-insensitive deduplicated phrase routing, conflict tracking, and UI search/filter queries.
    /// </summary>
    public sealed class VoiceCommandRegistry
    {
        private readonly List<VoiceCommandItem> _allCommands = new List<VoiceCommandItem>();
        private readonly Dictionary<string, VoiceCommandItem> _activePhraseMap =
            new Dictionary<string, VoiceCommandItem>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _duplicateConflicts = new List<string>();

        public IList<VoiceCommandItem> AllCommands
        {
            get { return _allCommands; }
        }

        public Dictionary<string, VoiceCommandItem> ActivePhraseMap
        {
            get { return _activePhraseMap; }
        }

        public List<string> DuplicateConflicts
        {
            get { return _duplicateConflicts; }
        }

        public void Clear()
        {
            _allCommands.Clear();
            _activePhraseMap.Clear();
            _duplicateConflicts.Clear();
        }

        public void Register(VoiceCommandItem item)
        {
            if (item == null) return;

            if (item.Phrases == null)
            {
                item.Phrases = new List<string>();
            }
            else
            {
                List<string> cleaned = new List<string>(item.Phrases.Count);
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < item.Phrases.Count; i++)
                {
                    string raw = item.Phrases[i];
                    if (CompatHelpers.IsNullOrWhiteSpace(raw)) continue;
                    string trimmed = raw.Trim();
                    if (seen.Add(trimmed))
                    {
                        cleaned.Add(trimmed);
                    }
                }
                item.Phrases = cleaned;
            }

            _allCommands.Add(item);
        }

        /// <summary>
        /// Rebuilds ActivePhraseMap and DuplicateConflicts from AllCommands in registration priority order (first-wins).
        /// </summary>
        public void RebuildPhraseMap(bool onlyAvailableInCurrentScene)
        {
            _activePhraseMap.Clear();
            _duplicateConflicts.Clear();

            for (int i = 0; i < _allCommands.Count; i++)
            {
                VoiceCommandItem item = _allCommands[i];
                if (item == null) continue;
                if (onlyAvailableInCurrentScene && !item.IsAvailableInCurrentScene) continue;
                if (item.Phrases == null || item.Phrases.Count == 0) continue;

                for (int j = 0; j < item.Phrases.Count; j++)
                {
                    string phrase = item.Phrases[j];
                    if (CompatHelpers.IsNullOrWhiteSpace(phrase)) continue;

                    string trimmed = phrase.Trim();
                    VoiceCommandItem existing;
                    if (_activePhraseMap.TryGetValue(trimmed, out existing))
                    {
                        if (!ReferenceEquals(existing, item))
                        {
                            _duplicateConflicts.Add(
                                "\"" + trimmed + "\": [" + existing.Category + "] " + existing.DisplayName +
                                " shadows [" + item.Category + "] " + item.DisplayName);
                        }
                        continue;
                    }

                    _activePhraseMap.Add(trimmed, item);
                }
            }
        }

        public string[] GetActivePhrases()
        {
            string[] result = new string[_activePhraseMap.Count];
            _activePhraseMap.Keys.CopyTo(result, 0);
            return result;
        }

        public List<VoiceCommandItem> GetCommands(
            VoiceCommandCategory? category,
            bool onlyAvailableInCurrentScene,
            string searchQuery)
        {
            List<VoiceCommandItem> result = new List<VoiceCommandItem>();
            bool hasQuery = !CompatHelpers.IsNullOrWhiteSpace(searchQuery);
            string needle = hasQuery ? searchQuery.Trim() : string.Empty;

            for (int i = 0; i < _allCommands.Count; i++)
            {
                VoiceCommandItem item = _allCommands[i];
                if (item == null) continue;

                if (category.HasValue && item.Category != category.Value) continue;
                if (onlyAvailableInCurrentScene && !item.IsAvailableInCurrentScene) continue;
                if (hasQuery && !MatchesQuery(item, needle)) continue;

                result.Add(item);
            }

            return result;
        }

        public Dictionary<VoiceCommandCategory, int> GetCategoryCounts(bool onlyAvailableInCurrentScene)
        {
            Dictionary<VoiceCommandCategory, int> counts = new Dictionary<VoiceCommandCategory, int>();
            Array values = Enum.GetValues(typeof(VoiceCommandCategory));
            for (int i = 0; i < values.Length; i++)
            {
                counts[(VoiceCommandCategory)values.GetValue(i)] = 0;
            }

            for (int i = 0; i < _allCommands.Count; i++)
            {
                VoiceCommandItem item = _allCommands[i];
                if (item == null) continue;
                if (onlyAvailableInCurrentScene && !item.IsAvailableInCurrentScene) continue;
                counts[item.Category] = counts[item.Category] + 1;
            }

            return counts;
        }

        public bool TryExecutePhrase(string phrase, out VoiceCommandItem executed)
        {
            executed = null;
            if (CompatHelpers.IsNullOrWhiteSpace(phrase)) return false;

            VoiceCommandItem item;
            if (!_activePhraseMap.TryGetValue(phrase.Trim(), out item) || item == null)
            {
                return false;
            }

            executed = item;
            if (item.Execute != null)
            {
                item.Execute();
                return true;
            }

            return false;
        }

        private static bool MatchesQuery(VoiceCommandItem item, string needle)
        {
            if (ContainsIgnoreCase(item.DisplayName, needle)) return true;
            if (ContainsIgnoreCase(item.Description, needle)) return true;
            if (ContainsIgnoreCase(item.TargetSummary, needle)) return true;
            if (ContainsIgnoreCase(item.SourceKey, needle)) return true;

            if (item.Phrases != null)
            {
                for (int i = 0; i < item.Phrases.Count; i++)
                {
                    if (ContainsIgnoreCase(item.Phrases[i], needle)) return true;
                }
            }

            return false;
        }

        private static bool ContainsIgnoreCase(string haystack, string needle)
        {
            if (string.IsNullOrEmpty(haystack) || string.IsNullOrEmpty(needle)) return false;
            return haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
