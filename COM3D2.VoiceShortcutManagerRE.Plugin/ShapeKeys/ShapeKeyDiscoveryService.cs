using System;
using System.Collections;
using System.Collections.Generic;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys
{
    internal sealed class ShapeKeyDiscoveryService
    {
        private readonly ShapeKeyBlacklist _blacklist;
        private readonly Func<List<Maid>> _targetMaidProvider;
        private readonly Func<string, bool> _isOverriddenCheck;

        public ShapeKeyDiscoveryService(
            ShapeKeyBlacklist blacklist,
            Func<List<Maid>> targetMaidProvider,
            Func<string, bool> isOverriddenCheck)
        {
            _blacklist = blacklist;
            _targetMaidProvider = targetMaidProvider;
            _isOverriddenCheck = isOverriddenCheck;
        }

        public List<DiscoveredShapeKeyInfo> Discover(
            Maid specificMaid,
            bool filterCommonKeys,
            bool includeBlacklisted)
        {
            List<Maid> maids = ResolveMaidsToInspect(specificMaid);
            if (maids.Count == 0)
                return new List<DiscoveredShapeKeyInfo>();

            List<TBodySkin> skins = new List<TBodySkin>(64);
            HashSet<string> commonBodyOrHeadKeys = filterCommonKeys
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : null;

            // Pass 1: Collect body & head shapekeys so duplicated garment keys can be filtered out.
            if (filterCommonKeys)
            {
                for (int m = 0; m < maids.Count; m++)
                {
                    Maid maid = maids[m];
                    if (maid == null || maid.body0 == null)
                        continue;

                    skins.Clear();
                    ShapeKeyRegistry.EnumerateBodySkins(maid.body0, skins);
                    for (int s = 0; s < skins.Count; s++)
                    {
                        TBodySkin skin = skins[s];
                        if (skin == null || skin.morph == null || !ShapeKeyRegistry.IsMorphReady(skin.morph))
                            continue;

                        string category = GetCategoryName(skin);
                        bool isFace = ShapeKeyRegistry.IsFaceMorph(skin.morph);
                        if (!isFace
                            && !ShapeKeyCompat.EqualsOrdinalIgnoreCase(category, "body")
                            && !ShapeKeyCompat.EqualsOrdinalIgnoreCase(category, "head"))
                        {
                            continue;
                        }

                        foreach (DictionaryEntry de in skin.morph.hash)
                        {
                            string keyName = de.Key as string;
                            if (!ShapeKeyCompat.IsNullOrWhiteSpace(keyName))
                                commonBodyOrHeadKeys.Add(keyName);
                        }
                    }
                }
            }

            // Pass 2: Collect deduplicated (Category, KeyName) entries across parent + COM3D2.5 sub-slots.
            Dictionary<string, DiscoveredShapeKeyInfo> dedup =
                new Dictionary<string, DiscoveredShapeKeyInfo>(StringComparer.OrdinalIgnoreCase);

            for (int m = 0; m < maids.Count; m++)
            {
                Maid maid = maids[m];
                if (maid == null || maid.body0 == null)
                    continue;

                skins.Clear();
                ShapeKeyRegistry.EnumerateBodySkins(maid.body0, skins);
                for (int s = 0; s < skins.Count; s++)
                {
                    TBodySkin skin = skins[s];
                    if (skin == null || skin.morph == null || !ShapeKeyRegistry.IsMorphReady(skin.morph))
                        continue;

                    TMorph morph = skin.morph;
                    string category = GetCategoryName(skin);
                    string slotIdName = skin.SlotId.ToString();
                    bool isFace = ShapeKeyRegistry.IsFaceMorph(morph);
                    bool isBodyOrHead = isFace
                        || ShapeKeyCompat.EqualsOrdinalIgnoreCase(category, "body")
                        || ShapeKeyCompat.EqualsOrdinalIgnoreCase(category, "head");

                    foreach (DictionaryEntry de in morph.hash)
                    {
                        string keyName = de.Key as string;
                        if (ShapeKeyCompat.IsNullOrWhiteSpace(keyName) || !(de.Value is int))
                            continue;

                        int blendIdx = (int)de.Value;
                        if (blendIdx < 0 || blendIdx >= morph.MorphCount)
                            continue;

                        if (filterCommonKeys && !isBodyOrHead && commonBodyOrHeadKeys.Contains(keyName))
                            continue;

                        bool isBlacklisted = _blacklist != null && _blacklist.IsBlacklisted(keyName);
                        if (!includeBlacklisted && isBlacklisted)
                            continue;

                        float currentVal = ShapeKeyRegistry.SafeGetBlendValue(morph, blendIdx);
                        string compositeKey = category + "\0" + keyName;

                        DiscoveredShapeKeyInfo existing;
                        if (dedup.TryGetValue(compositeKey, out existing))
                        {
                            if (Math.Abs(currentVal) > Math.Abs(existing.CurrentValue))
                                existing.CurrentValue = currentVal;
                            if (isFace)
                                existing.IsFace = true;
                            continue;
                        }

                        dedup[compositeKey] = new DiscoveredShapeKeyInfo
                        {
                            KeyName = keyName,
                            Category = category,
                            SlotIdName = slotIdName,
                            CurrentValue = currentVal,
                            IsFace = isFace,
                            IsBlacklisted = isBlacklisted,
                            IsOverridden = _isOverriddenCheck != null && _isOverriddenCheck(keyName)
                        };
                    }
                }
            }

            List<DiscoveredShapeKeyInfo> results = new List<DiscoveredShapeKeyInfo>(dedup.Values);
            results.Sort(CompareDiscoveredInfo);
            return results;
        }

        private List<Maid> ResolveMaidsToInspect(Maid specificMaid)
        {
            List<Maid> result = new List<Maid>();
            if (specificMaid != null)
            {
                if (specificMaid.body0 != null)
                    result.Add(specificMaid);
                return result;
            }

            if (_targetMaidProvider != null)
            {
                try
                {
                    List<Maid> provided = _targetMaidProvider();
                    if (provided != null && provided.Count > 0)
                    {
                        HashSet<Maid> seen = new HashSet<Maid>();
                        for (int i = 0; i < provided.Count; i++)
                        {
                            Maid maid = provided[i];
                            if (maid != null && maid.body0 != null && seen.Add(maid))
                                result.Add(maid);
                        }
                        if (result.Count > 0)
                            return result;
                    }
                }
                catch
                {
                    // Fallback to CharacterMgr scan below.
                }
            }

            List<Maid> visible = ShapeKeyRegistry.CollectVisibleActiveMaids();
            if (visible.Count > 0)
                return visible;

            return ShapeKeyRegistry.CollectAllLoadedMaids();
        }

        private static string GetCategoryName(TBodySkin skin)
        {
            if (skin == null)
                return "unknown";

            if (!ShapeKeyCompat.IsNullOrWhiteSpace(skin.Category))
                return skin.Category;

            return skin.SlotId.ToString();
        }

        private static int GetCategorySortPriority(string category)
        {
            if (ShapeKeyCompat.EqualsOrdinalIgnoreCase(category, "body"))
                return 0;
            if (ShapeKeyCompat.EqualsOrdinalIgnoreCase(category, "head"))
                return 1;
            return 2;
        }

        private static int CompareDiscoveredInfo(DiscoveredShapeKeyInfo a, DiscoveredShapeKeyInfo b)
        {
            int pa = GetCategorySortPriority(a.Category);
            int pb = GetCategorySortPriority(b.Category);
            if (pa != pb)
                return pa.CompareTo(pb);

            int catCmp = StringComparer.OrdinalIgnoreCase.Compare(a.Category, b.Category);
            if (catCmp != 0)
                return catCmp;

            return StringComparer.OrdinalIgnoreCase.Compare(a.KeyName, b.KeyName);
        }
    }
}
