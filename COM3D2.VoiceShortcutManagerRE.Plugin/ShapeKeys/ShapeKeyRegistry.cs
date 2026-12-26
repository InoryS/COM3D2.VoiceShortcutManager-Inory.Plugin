using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys
{
    internal sealed class ShapeKeyRegistry
    {
        private const BindingFlags DeclaredInstanceFlags =
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;

        // Cached separately per declared type because BlendValuesBackup is private at runtime
        // AND shadowed (`new`) on TMorphSkin in COM3D2.5!
        private static readonly FieldInfo MorphBlendValuesBackupField =
            typeof(TMorph).GetField("BlendValuesBackup", DeclaredInstanceFlags);

#if COM3D25_UNITY_2022
        private static readonly FieldInfo MorphSkinBlendValuesBackupField =
            typeof(TMorphSkin).GetField("BlendValuesBackup", DeclaredInstanceFlags);
#endif

        private static readonly FieldInfo StockNpcMaidListField =
            typeof(CharacterMgr).GetField("m_listStockNpcMaid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private readonly ManualLogSource _logger;
        private readonly HashSet<TMorph> _activeMorphs = new HashSet<TMorph>();
        private readonly Dictionary<TMorph, MorphBindingEntry> _morphBindings = new Dictionary<TMorph, MorphBindingEntry>();
        private readonly Dictionary<TMorph, Dictionary<int, float>> _originalValues = new Dictionary<TMorph, Dictionary<int, float>>();

        // Reusable scratch buffers to keep rebuild/prune passes low-GC.
        private readonly List<TMorph> _pruneBuffer = new List<TMorph>(16);
        private readonly HashSet<int> _stillBoundIndicesScratch = new HashSet<int>();
        private readonly List<int> _releaseIndexBuffer = new List<int>(8);
        private readonly List<TBodySkin> _skinBuffer = new List<TBodySkin>(64);

        public ShapeKeyRegistry(ManualLogSource logger)
        {
            _logger = logger;
        }

        public int ActiveMorphCount
        {
            get { return _activeMorphs.Count; }
        }

        public bool RegisterMorph(TMorph morph)
        {
            if (morph == null)
                return false;

            return _activeMorphs.Add(morph);
        }

        public void UnregisterMorph(TMorph morph)
        {
            if (morph == null)
                return;

            _activeMorphs.Remove(morph);

            MorphBindingEntry entry;
            if (_morphBindings.TryGetValue(morph, out entry))
            {
                for (int i = 0; i < entry.Bindings.Count; i++)
                {
                    ShapeKeyOverride ov = entry.Bindings[i].Override;
                    if (ov != null)
                    {
                        ov.BoundFaceMorphs.Remove(morph);
                        ov.BoundBodyMorphs.Remove(morph);
                    }
                }
                _morphBindings.Remove(morph);
            }

            _originalValues.Remove(morph);
        }

        public int PruneDestroyedMorphs()
        {
            _pruneBuffer.Clear();
            foreach (TMorph morph in _activeMorphs)
            {
                if (!IsMorphAlive(morph))
                    _pruneBuffer.Add(morph);
            }

            for (int i = 0; i < _pruneBuffer.Count; i++)
            {
                UnregisterMorph(_pruneBuffer[i]);
            }

            return _pruneBuffer.Count;
        }

        public void BootstrapFromAllLoadedMaids()
        {
            List<Maid> maids = CollectAllLoadedMaids();
            for (int i = 0; i < maids.Count; i++)
            {
                RegisterMorphsForMaid(maids[i]);
            }
        }

        public void RegisterMorphsForMaid(Maid maid)
        {
            if (maid == null || maid.body0 == null)
                return;

            _skinBuffer.Clear();
            EnumerateBodySkins(maid.body0, _skinBuffer);
            for (int i = 0; i < _skinBuffer.Count; i++)
            {
                TBodySkin skin = _skinBuffer[i];
                if (skin != null && skin.morph != null)
                    _activeMorphs.Add(skin.morph);
            }
        }

        public void CollectBoundMorphsForMaid(Maid maid, List<TMorph> output)
        {
            if (maid == null || output == null)
                return;

            foreach (KeyValuePair<TMorph, MorphBindingEntry> kvp in _morphBindings)
            {
                TMorph morph = kvp.Key;
                if (kvp.Value.Bindings.Count == 0)
                    continue;

                if (GetOwningMaid(morph) == maid)
                    output.Add(morph);
            }
        }

        public bool TryGetBindingEntry(TMorph morph, out MorphBindingEntry entry)
        {
            if (morph == null)
            {
                entry = null;
                return false;
            }

            return _morphBindings.TryGetValue(morph, out entry);
        }

        /// <summary>
        /// HOT PATH: Called from Harmony Prefix on FixBlendValues / FixFixBlendValues / FixBlendValues_Face.
        /// Strictly ZERO heap allocations, single TryGetValue, tight for-loop.
        /// </summary>
        public void ApplyBindingsBeforeFix(TMorph morph, bool isFaceFix)
        {
            MorphBindingEntry entry;
            if (morph == null || !_morphBindings.TryGetValue(morph, out entry))
                return;

            List<MorphKeyBinding> bindings = entry.Bindings;
            int count = bindings.Count;
            if (count == 0)
                return;

            if (isFaceFix)
                entry.LastFaceFixFrame = Time.frameCount;
            else
                entry.LastFullFixFrame = Time.frameCount;

            int morphCount = morph.MorphCount;
            if (morphCount <= 0)
                return;

            float[] backup = GetBlendValuesBackup(morph);
            int backupLen = backup != null ? backup.Length : 0;

            try
            {
                for (int i = 0; i < count; i++)
                {
                    MorphKeyBinding binding = bindings[i];
                    ShapeKeyOverride ov = binding.Override;
                    if (ov == null || !ov.IsActive)
                        continue;

                    int idx = binding.BlendIndex;
                    if ((uint)idx >= (uint)morphCount)
                        continue;

                    float val = ov.CurrentValue;
                    morph.SetBlendValues(idx, val);
                    if ((uint)idx < (uint)backupLen)
                        backup[idx] = val;
                }
            }
            catch
            {
                // Protect the game's render/morph loop against malformed modded meshes.
            }
        }

        /// <summary>
        /// Rebuilds bindings for a single morph (e.g., on InitGameObject / ctor) without touching other morphs.
        /// Returns true if the morph now has at least one active binding.
        /// </summary>
        public bool RebuildBindingsForMorph(
            TMorph morph,
            List<ShapeKeyOverride> activeOverrides,
            ShapeKeyOverride previewOverride,
            HashSet<Maid> activeTargetMaids)
        {
            if (!IsMorphReady(morph))
                return false;

            // Remove stale reverse links from previous bindings on this morph.
            MorphBindingEntry existing;
            if (_morphBindings.TryGetValue(morph, out existing))
            {
                for (int i = 0; i < existing.Bindings.Count; i++)
                {
                    ShapeKeyOverride prevOv = existing.Bindings[i].Override;
                    if (prevOv != null)
                    {
                        prevOv.BoundFaceMorphs.Remove(morph);
                        prevOv.BoundBodyMorphs.Remove(morph);
                    }
                }
                existing.Bindings.Clear();
            }

            if ((activeOverrides == null || activeOverrides.Count == 0) && previewOverride == null)
            {
                if (existing != null)
                    _morphBindings.Remove(morph);
                return false;
            }

            Maid owner = GetOwningMaid(morph);
            if (owner == null)
                return false;

            bool isFace = IsFaceMorph(morph);
            MorphBindingEntry entry = existing;

            if (activeOverrides != null)
            {
                for (int i = 0; i < activeOverrides.Count; i++)
                {
                    ShapeKeyOverride ov = activeOverrides[i];
                    TryBindOverrideToMorph(morph, owner, isFace, ov, activeTargetMaids, ref entry);
                }
            }

            // Append preview LAST so in the Prefix loop it overrides any underlying normal override
            // without destroying that normal override.
            if (previewOverride != null)
            {
                TryBindOverrideToMorph(morph, owner, isFace, previewOverride, activeTargetMaids, ref entry);
            }

            if (entry != null && entry.Bindings.Count > 0)
            {
                _morphBindings[morph] = entry;
                return true;
            }

            if (existing != null)
                _morphBindings.Remove(morph);

            return false;
        }

        /// <summary>
        /// Full binding rebuild across all live morphs.
        /// Handles restoring captured original values (or forcing 0f) for any (morph, idx) that became unbound,
        /// and appends all affected morphs that need a flush into <paramref name="morphsToFlush"/>.
        /// </summary>
        public void RebuildAllBindings(
            List<ShapeKeyOverride> activeOverrides,
            ShapeKeyOverride previewOverride,
            HashSet<Maid> activeTargetMaids,
            bool restoreUnboundOriginals,
            bool forceZeroOnUnbound,
            HashSet<TMorph> morphsToFlush)
        {
            // Clear reverse references on all overrides before rebuilding.
            if (activeOverrides != null)
            {
                for (int i = 0; i < activeOverrides.Count; i++)
                {
                    activeOverrides[i].BoundFaceMorphs.Clear();
                    activeOverrides[i].BoundBodyMorphs.Clear();
                }
            }

            if (previewOverride != null)
            {
                previewOverride.BoundFaceMorphs.Clear();
                previewOverride.BoundBodyMorphs.Clear();
            }

            PruneDestroyedMorphs();

            // Rebuild per-morph bindings for every active morph.
            foreach (TMorph morph in _activeMorphs)
            {
                if (!IsMorphReady(morph))
                {
                    _morphBindings.Remove(morph);
                    continue;
                }

                bool hadBindings = _morphBindings.ContainsKey(morph);
                MorphBindingEntry entry;
                if (_morphBindings.TryGetValue(morph, out entry))
                {
                    entry.Bindings.Clear();
                }

                Maid owner = GetOwningMaid(morph);
                bool isFace = IsFaceMorph(morph);

                if (owner != null)
                {
                    if (activeOverrides != null)
                    {
                        for (int i = 0; i < activeOverrides.Count; i++)
                        {
                            TryBindOverrideToMorph(morph, owner, isFace, activeOverrides[i], activeTargetMaids, ref entry);
                        }
                    }

                    if (previewOverride != null)
                    {
                        TryBindOverrideToMorph(morph, owner, isFace, previewOverride, activeTargetMaids, ref entry);
                    }
                }

                bool hasBindingsNow = entry != null && entry.Bindings.Count > 0;
                if (hasBindingsNow)
                {
                    _morphBindings[morph] = entry;
                }
                else
                {
                    _morphBindings.Remove(morph);
                }

                // Reconcile original values for any blend index that was previously captured on this morph
                // and is no longer bound by any active override or preview.
                Dictionary<int, float> morphOriginals;
                if (_originalValues.TryGetValue(morph, out morphOriginals) && morphOriginals.Count > 0)
                {
                    _stillBoundIndicesScratch.Clear();
                    if (hasBindingsNow)
                    {
                        for (int i = 0; i < entry.Bindings.Count; i++)
                        {
                            _stillBoundIndicesScratch.Add(entry.Bindings[i].BlendIndex);
                        }
                    }

                    _releaseIndexBuffer.Clear();
                    foreach (int capturedIdx in morphOriginals.Keys)
                    {
                        if (!_stillBoundIndicesScratch.Contains(capturedIdx))
                            _releaseIndexBuffer.Add(capturedIdx);
                    }

                    if (_releaseIndexBuffer.Count > 0)
                    {
                        float[] backup = GetBlendValuesBackup(morph);
                        int backupLen = backup != null ? backup.Length : 0;
                        int morphCount = morph.MorphCount;

                        for (int i = 0; i < _releaseIndexBuffer.Count; i++)
                        {
                            int idx = _releaseIndexBuffer[i];
                            float targetVal = 0f;
                            if (restoreUnboundOriginals && !forceZeroOnUnbound)
                                targetVal = morphOriginals[idx];

                            morphOriginals.Remove(idx);

                            if ((restoreUnboundOriginals || forceZeroOnUnbound) && (uint)idx < (uint)morphCount)
                            {
                                morph.SetBlendValues(idx, targetVal);
                                if ((uint)idx < (uint)backupLen)
                                    backup[idx] = targetVal;
                            }
                        }

                        if (morphsToFlush != null)
                            morphsToFlush.Add(morph);
                    }

                    if (morphOriginals.Count == 0)
                        _originalValues.Remove(morph);
                }
                else if (hadBindings && !hasBindingsNow && morphsToFlush != null)
                {
                    morphsToFlush.Add(morph);
                }
            }
        }

        private void TryBindOverrideToMorph(
            TMorph morph,
            Maid owner,
            bool isFace,
            ShapeKeyOverride ov,
            HashSet<Maid> activeTargetMaids,
            ref MorphBindingEntry entry)
        {
            if (ov == null || !ov.IsActive || ShapeKeyCompat.IsNullOrWhiteSpace(ov.KeyName))
                return;

            if (!MatchesMaidScope(owner, ov, activeTargetMaids))
                return;

            if (!MatchesSlotFilter(morph, ov.SlotFilter))
                return;

            int blendIndex;
            if (!TryResolveBlendIndex(morph, ov.KeyName, out blendIndex))
                return;

            CaptureOriginalValueIfNeeded(morph, blendIndex);

            if (entry == null)
                entry = new MorphBindingEntry();

            entry.Bindings.Add(new MorphKeyBinding
            {
                BlendIndex = blendIndex,
                Override = ov
            });

            if (isFace)
            {
                if (!ov.BoundFaceMorphs.Contains(morph))
                    ov.BoundFaceMorphs.Add(morph);
            }
            else
            {
                if (!ov.BoundBodyMorphs.Contains(morph))
                    ov.BoundBodyMorphs.Add(morph);
            }
        }

        private void CaptureOriginalValueIfNeeded(TMorph morph, int blendIndex)
        {
            Dictionary<int, float> morphOriginals;
            if (!_originalValues.TryGetValue(morph, out morphOriginals))
            {
                morphOriginals = new Dictionary<int, float>();
                _originalValues[morph] = morphOriginals;
            }

            if (!morphOriginals.ContainsKey(blendIndex))
            {
                morphOriginals[blendIndex] = SafeGetBlendValue(morph, blendIndex);
            }
        }

        public static bool MatchesMaidScope(Maid maid, ShapeKeyOverride ov, HashSet<Maid> activeTargetMaids)
        {
            if (maid == null || ov == null)
                return false;

            switch (ov.TargetScope)
            {
                case ShapeKeyTargetScope.AllLoadedMaids:
                    return maid.body0 != null;

                case ShapeKeyTargetScope.SpecificMaid:
                    if (ShapeKeyCompat.IsNullOrWhiteSpace(ov.TargetMaidGuid) || maid.status == null)
                        return false;

                    if (ShapeKeyCompat.EqualsOrdinalIgnoreCase(maid.status.guid, ov.TargetMaidGuid))
                        return true;

                    return ShapeKeyCompat.EqualsOrdinalIgnoreCase(maid.status.fullNameJpStyle, ov.TargetMaidGuid);

                case ShapeKeyTargetScope.ActiveVisibleMaids:
                default:
                    if (activeTargetMaids != null && activeTargetMaids.Count > 0)
                        return activeTargetMaids.Contains(maid);

                    return maid.isActiveAndEnabled && maid.Visible;
            }
        }

        public static bool MatchesSlotFilter(TMorph morph, string slotFilter)
        {
            if (ShapeKeyCompat.IsNullOrWhiteSpace(slotFilter))
                return true;

            if (morph == null || morph.bodyskin == null)
                return false;

            if (ShapeKeyCompat.EqualsOrdinalIgnoreCase(morph.bodyskin.Category, slotFilter))
                return true;

            return ShapeKeyCompat.EqualsOrdinalIgnoreCase(morph.bodyskin.SlotId.ToString(), slotFilter);
        }

        public static bool TryResolveBlendIndex(TMorph morph, string keyName, out int blendIndex)
        {
            blendIndex = -1;
            if (morph == null || morph.hash == null || ShapeKeyCompat.IsNullOrWhiteSpace(keyName))
                return false;

            object raw = morph.hash[keyName];
            if (raw == null)
            {
                // Fallback case-insensitive lookup only during binding rebuild (never on hot path).
                foreach (DictionaryEntry de in morph.hash)
                {
                    string existingKey = de.Key as string;
                    if (existingKey != null && ShapeKeyCompat.EqualsOrdinalIgnoreCase(existingKey, keyName))
                    {
                        raw = de.Value;
                        break;
                    }
                }
            }

            if (!(raw is int))
                return false;

            int idx = (int)raw;
            if (idx < 0 || idx >= morph.MorphCount)
                return false;

            blendIndex = idx;
            return true;
        }

        public static float SafeGetBlendValue(TMorph morph, int index)
        {
            if (morph == null || index < 0 || index >= morph.MorphCount)
                return 0f;

            try
            {
                return morph.GetBlendValues(index);
            }
            catch
            {
                return 0f;
            }
        }

        public static float[] GetBlendValuesBackup(TMorph morph)
        {
            if (morph == null)
                return null;

#if COM3D25_UNITY_2022
            if (morph is TMorphSkin)
            {
                return MorphSkinBlendValuesBackupField != null
                    ? MorphSkinBlendValuesBackupField.GetValue(morph) as float[]
                    : null;
            }
#endif

            return MorphBlendValuesBackupField != null
                ? MorphBlendValuesBackupField.GetValue(morph) as float[]
                : null;
        }

        public static bool IsMorphAlive(TMorph morph)
        {
            return morph != null
                && morph.bodyskin != null
                && morph.bodyskin.obj != null
                && morph.bodyskin.body != null
                && morph.bodyskin.body.maid != null;
        }

        public static bool IsMorphReady(TMorph morph)
        {
            return IsMorphAlive(morph)
                && morph.hash != null
                && morph.MorphCount > 0;
        }

        public static Maid GetOwningMaid(TMorph morph)
        {
            if (morph == null || morph.bodyskin == null || morph.bodyskin.body == null)
                return null;

            return morph.bodyskin.body.maid;
        }

        public static bool IsFaceMorph(TMorph morph)
        {
            if (morph == null || morph.bodyskin == null)
                return false;

            TBody body = morph.bodyskin.body;
            if (body != null && body.Face != null && body.Face.morph == morph)
                return true;

            return ShapeKeyCompat.EqualsOrdinalIgnoreCase(morph.bodyskin.Category, "head");
        }

        /// <summary>
        /// Version-safe slot enumeration across COM3D2 2.x (List&lt;TBodySkin&gt;)
        /// and COM3D2.5 3.x (TBody.Slot with parent slots + CRC child sub-slots),
        /// deduplicated by TBodySkin reference.
        /// </summary>
        public static void EnumerateBodySkins(TBody body, List<TBodySkin> output)
        {
            if (body == null || output == null)
                return;

            HashSet<TBodySkin> seen = new HashSet<TBodySkin>();

            if (body.Face != null && seen.Add(body.Face))
                output.Add(body.Face);

            if (body.goSlot == null)
                return;

#if COM3D25_UNITY_2022
            TBody.Slot slots = body.goSlot;
            int parentCount = slots.Count;
            for (int i = 0; i < parentCount; i++)
            {
                TBodySkin parent = slots[i];
                if (parent != null && seen.Add(parent))
                    output.Add(parent);

                if (slots.HasChildren(i))
                {
                    int childCount = slots.CountChildren(i);
                    for (int j = 0; j < childCount; j++)
                    {
                        TBodySkin child = slots[i, j];
                        if (child != null && seen.Add(child))
                            output.Add(child);
                    }
                }
            }
#else
            List<TBodySkin> slots = body.goSlot;
            int count = slots.Count;
            for (int i = 0; i < count; i++)
            {
                TBodySkin skin = slots[i];
                if (skin != null && seen.Add(skin))
                    output.Add(skin);
            }
#endif
        }

        public static List<Maid> CollectAllLoadedMaids()
        {
            List<Maid> result = new List<Maid>();
            HashSet<Maid> seen = new HashSet<Maid>();

            GameMain gameMain = GameMain.Instance;
            if (gameMain == null || gameMain.CharacterMgr == null)
                return result;

            CharacterMgr cm = gameMain.CharacterMgr;

            try
            {
                int activeCount = cm.GetMaidCount();
                for (int i = 0; i < activeCount; i++)
                {
                    Maid maid = cm.GetMaid(i);
                    if (maid != null && maid.body0 != null && seen.Add(maid))
                        result.Add(maid);
                }
            }
            catch
            {
                // CharacterMgr may not be fully initialized during very early startup.
            }

            try
            {
                if (StockNpcMaidListField != null)
                {
                    List<Maid> npcMaids = StockNpcMaidListField.GetValue(cm) as List<Maid>;
                    if (npcMaids != null)
                    {
                        for (int i = 0; i < npcMaids.Count; i++)
                        {
                            Maid npc = npcMaids[i];
                            if (npc != null && npc.body0 != null && seen.Add(npc))
                                result.Add(npc);
                        }
                    }
                }
            }
            catch
            {
                // Ignore reflection failure on custom CharacterMgr builds.
            }

            try
            {
                List<Maid> stockMaids = cm.GetStockMaidList();
                if (stockMaids != null)
                {
                    for (int i = 0; i < stockMaids.Count; i++)
                    {
                        Maid maid = stockMaids[i];
                        if (maid != null && maid.body0 != null && maid.body0.goSlot != null && seen.Add(maid))
                            result.Add(maid);
                    }
                }
            }
            catch
            {
                // Ignore if stock list is unavailable.
            }

            return result;
        }

        public static List<Maid> CollectVisibleActiveMaids()
        {
            List<Maid> all = CollectAllLoadedMaids();
            List<Maid> visible = new List<Maid>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                Maid maid = all[i];
                if (maid != null && maid.isActiveAndEnabled && maid.Visible)
                    visible.Add(maid);
            }
            return visible;
        }
    }
}
