using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys
{
    public sealed class ShapeKeyManager : IDisposable
    {
        public const string ShapekeyMasterGuid = "org.krypto5863.com3d2.shapekeymaster";

        private const float MaxTickDeltaTime = 0.1f;
        private const float ChangeEpsilon = 0.0005f;

        private readonly ManualLogSource _logger;
        private readonly Func<List<Maid>> _targetMaidProvider;
        private readonly ShapeKeyRegistry _registry;
        private readonly ShapeKeyHarmonyPatches _patches;
        private readonly ShapeKeyDiscoveryService _discoveryService;

        // Active voice/UI overrides keyed by normalized key name (case-insensitive).
        private readonly Dictionary<string, ShapeKeyOverride> _overrides =
            new Dictionary<string, ShapeKeyOverride>(StringComparer.OrdinalIgnoreCase);

        // Flat list mirroring _overrides so TickUpdate iterates with strictly zero allocations.
        private readonly List<ShapeKeyOverride> _overrideList = new List<ShapeKeyOverride>(16);

        // Separate live UI preview override so previewing and cancelling never clobbers an existing active override.
        private ShapeKeyOverride _previewOverride;

        // Pre-allocated dirty flush queues for TickLateUpdate (zero per-frame allocations).
        private readonly HashSet<TMorph> _dirtyFullSet = new HashSet<TMorph>();
        private readonly List<TMorph> _dirtyFullList = new List<TMorph>(16);
        private readonly HashSet<TMorph> _dirtyFaceSet = new HashSet<TMorph>();
        private readonly List<TMorph> _dirtyFaceList = new List<TMorph>(8);

        // Reusable scratch buffers for non-hot-path mutations.
        private readonly HashSet<Maid> _targetMaidScratch = new HashSet<Maid>();
        private readonly HashSet<TMorph> _flushScratch = new HashSet<TMorph>();
        private readonly List<TMorph> _maidMorphScratch = new List<TMorph>(16);
        private readonly List<TBodySkin> _skinQueryScratch = new List<TBodySkin>(64);

        private float _bodyFlushTimer;
        private bool _disposed;

        public float BodyAnimationUpdateInterval { get; set; }
        public bool ResetOverridesOnSceneChange { get; set; }
        public bool ShapekeyMasterDetected { get; private set; }
        public ShapeKeyBlacklist Blacklist { get; private set; }

        public ShapeKeyManager(ManualLogSource logger, string configDir, Func<List<Maid>> targetMaidProvider)
        {
            _logger = logger;
            _targetMaidProvider = targetMaidProvider;

            BodyAnimationUpdateInterval = 0.033f;
            ResetOverridesOnSceneChange = false;

            Blacklist = new ShapeKeyBlacklist(configDir, logger);
            _registry = new ShapeKeyRegistry(logger);
            _patches = new ShapeKeyHarmonyPatches(logger);
            _discoveryService = new ShapeKeyDiscoveryService(Blacklist, _targetMaidProvider, IsOverrideActive);

            DetectShapekeyMaster();
        }

        private void DetectShapekeyMaster()
        {
            try
            {
                if (Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(ShapekeyMasterGuid))
                {
                    ShapekeyMasterDetected = true;
                    if (_logger != null)
                    {
                        _logger.LogInfo(
                            "ShapekeyMaster detected — running in cooperative override mode " +
                            "(voice overrides take precedence while active and yield back when released).");
                    }
                }
            }
            catch
            {
                ShapekeyMasterDetected = false;
            }
        }

        // ------------------------------------------------------------------
        // Lifecycle
        // ------------------------------------------------------------------

        public void ApplyHarmonyPatches(Harmony harmony)
        {
            if (_disposed)
                return;

            if (!ShapekeyMasterDetected)
                DetectShapekeyMaster();

            _patches.Apply(harmony, this);
        }

        public void RemoveHarmonyPatches()
        {
            _patches.Remove();
        }

        public void BootstrapExistingMorphs()
        {
            if (_disposed)
                return;

            _registry.BootstrapFromAllLoadedMaids();

            if (_overrideList.Count > 0 || _previewOverride != null)
            {
                RebuildAllBindingsAndQueueFlush(false, false, true);
            }
        }

        public void OnSceneLoaded()
        {
            if (_disposed)
                return;

            ClearPreview();

            if (ResetOverridesOnSceneChange)
            {
                ReleaseAllOverrides();
                _registry.PruneDestroyedMorphs();
                _registry.BootstrapFromAllLoadedMaids();
                return;
            }

            _registry.PruneDestroyedMorphs();
            _registry.BootstrapFromAllLoadedMaids();

            if (_overrideList.Count > 0)
            {
                RebuildAllBindingsAndQueueFlush(false, false, true);
            }
        }

        /// <summary>
        /// Central animation tick called from Plugin.Update().
        /// Strictly zero heap allocations when idle or animating.
        /// </summary>
        public void TickUpdate(float deltaTime)
        {
            if (_disposed)
                return;

            int overrideCount = _overrideList.Count;
            if (overrideCount == 0)
                return;

            float dt = Mathf.Clamp(deltaTime, 0f, MaxTickDeltaTime);
            if (dt <= 0f)
                return;

            _bodyFlushTimer += dt;
            float interval = BodyAnimationUpdateInterval;
            bool allowBodyFlush = interval <= 0f || _bodyFlushTimer >= interval;
            bool anyBodyNeedsFlush = false;

            for (int i = 0; i < overrideCount; i++)
            {
                ShapeKeyOverride ov = _overrideList[i];
                if (ov.Mode != ShapeKeyOverrideMode.Animating || !ov.IsActive || ov.IsPaused)
                    continue;

                AdvanceAnimation(ov, dt);

                // Face morphs
                int faceCount = ov.BoundFaceMorphs.Count;
                if (faceCount > 0)
                {
                    bool faceChanged = float.IsNaN(ov.LastAppliedFaceValue)
                        || Mathf.Abs(ov.CurrentValue - ov.LastAppliedFaceValue) >= ChangeEpsilon;

                    if (faceChanged)
                    {
                        if (ov.IsStandardFaceKey)
                        {
                            for (int f = 0; f < faceCount; f++)
                            {
                                QueueFaceDirty(ov.BoundFaceMorphs[f]);
                            }
                            ov.LastAppliedFaceValue = ov.CurrentValue;
                        }
                        else if (allowBodyFlush)
                        {
                            for (int f = 0; f < faceCount; f++)
                            {
                                QueueFullDirty(ov.BoundFaceMorphs[f]);
                            }
                            ov.LastAppliedFaceValue = ov.CurrentValue;
                            anyBodyNeedsFlush = true;
                        }
                    }
                }

                // Body / clothing / accessory morphs (throttled by BodyAnimationUpdateInterval)
                int bodyCount = ov.BoundBodyMorphs.Count;
                if (bodyCount > 0 && allowBodyFlush)
                {
                    bool bodyChanged = float.IsNaN(ov.LastAppliedBodyValue)
                        || Mathf.Abs(ov.CurrentValue - ov.LastAppliedBodyValue) >= ChangeEpsilon;

                    if (bodyChanged)
                    {
                        for (int b = 0; b < bodyCount; b++)
                        {
                            QueueFullDirty(ov.BoundBodyMorphs[b]);
                        }
                        ov.LastAppliedBodyValue = ov.CurrentValue;
                        anyBodyNeedsFlush = true;
                    }
                }
            }

            if (anyBodyNeedsFlush || (allowBodyFlush && interval > 0f))
            {
                _bodyFlushTimer = 0f;
            }
        }

        /// <summary>
        /// Coalesced dirty-morph flush called from Plugin.LateUpdate().
        /// Strictly zero heap allocations.
        /// </summary>
        public void TickLateUpdate()
        {
            if (_disposed)
                return;

            int fullCount = _dirtyFullList.Count;
            int faceCount = _dirtyFaceList.Count;
            if (fullCount == 0 && faceCount == 0)
                return;

            for (int i = 0; i < fullCount; i++)
            {
                TMorph morph = _dirtyFullList[i];
                if (!ShapeKeyRegistry.IsMorphAlive(morph))
                    continue;

                try
                {
                    morph.FixBlendValues();
                    if (ShapeKeyRegistry.IsFaceMorph(morph))
                        morph.FixBlendValues_Face();
                }
                catch (Exception ex)
                {
                    if (_logger != null)
                        _logger.LogDebug("FixBlendValues failed on morph: " + ex.Message);
                }
            }

            int currentFrame = Time.frameCount;
            for (int i = 0; i < faceCount; i++)
            {
                TMorph morph = _dirtyFaceList[i];
                if (_dirtyFullSet.Contains(morph))
                    continue;
                if (!ShapeKeyRegistry.IsMorphAlive(morph))
                    continue;

                // Piggyback on the game's own per-frame FixBlendValues_Face() when it already ran this frame.
                MorphBindingEntry entry;
                if (_registry.TryGetBindingEntry(morph, out entry) && entry.LastFaceFixFrame == currentFrame)
                    continue;

                try
                {
                    morph.FixBlendValues_Face();
                }
                catch (Exception ex)
                {
                    if (_logger != null)
                        _logger.LogDebug("FixBlendValues_Face failed on morph: " + ex.Message);
                }
            }

            _dirtyFullList.Clear();
            _dirtyFullSet.Clear();
            _dirtyFaceList.Clear();
            _dirtyFaceSet.Clear();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                ReleaseAllOverrides();
                TickLateUpdate();
            }
            catch
            {
                // Best-effort cleanup during plugin unload/shutdown.
            }

            RemoveHarmonyPatches();
            _disposed = true;
        }

        // ------------------------------------------------------------------
        // Runtime Control API
        // ------------------------------------------------------------------

        public void SetStatic(
            string keyName,
            float value,
            string slotFilter = null,
            ShapeKeyTargetScope scope = ShapeKeyTargetScope.ActiveVisibleMaids,
            string maidGuid = null)
        {
            if (_disposed)
                return;

            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return;

            string normalizedSlot = ShapeKeyCompat.NormalizeSlotFilter(slotFilter);
            string normalizedGuid = ShapeKeyCompat.NormalizeKey(maidGuid);

            ShapeKeyOverride ov;
            bool isNew = !_overrides.TryGetValue(normalizedKey, out ov);
            if (isNew)
            {
                ov = new ShapeKeyOverride
                {
                    KeyName = normalizedKey,
                    IsStandardFaceKey = ShapeKeyCompat.IsStandardFaceKey(normalizedKey)
                };
                _overrides[normalizedKey] = ov;
                _overrideList.Add(ov);
            }

            // Cancels any running animation on this key by switching cleanly to Static mode.
            ov.Mode = ShapeKeyOverrideMode.Static;
            ov.IsActive = true;
            ov.IsPaused = false;
            ov.CurrentValue = value;
            ov.SlotFilter = normalizedSlot;
            ov.TargetScope = scope;
            ov.TargetMaidGuid = normalizedGuid;
            ov.LastAppliedFaceValue = value;
            ov.LastAppliedBodyValue = value;

            _registry.BootstrapFromAllLoadedMaids();
            RebuildAllBindingsAndQueueFlush(true, false, false);
            QueueBoundMorphsForOverride(ov);
        }

        public void StartAnimation(
            string keyName,
            float min,
            float max,
            float speed,
            string slotFilter = null,
            ShapeKeyStopBehavior stopBehavior = ShapeKeyStopBehavior.HoldCurrent,
            ShapeKeyTargetScope scope = ShapeKeyTargetScope.ActiveVisibleMaids,
            string maidGuid = null)
        {
            if (_disposed)
                return;

            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return;

            if (min > max)
            {
                float tmp = min;
                min = max;
                max = tmp;
            }

            float safeSpeed = speed > 0.0001f ? speed : 0.5f;
            string normalizedSlot = ShapeKeyCompat.NormalizeSlotFilter(slotFilter);
            string normalizedGuid = ShapeKeyCompat.NormalizeKey(maidGuid);

            ShapeKeyOverride ov;
            bool existed = _overrides.TryGetValue(normalizedKey, out ov);
            if (!existed)
            {
                ov = new ShapeKeyOverride
                {
                    KeyName = normalizedKey,
                    IsStandardFaceKey = ShapeKeyCompat.IsStandardFaceKey(normalizedKey),
                    CurrentValue = min,
                    Increasing = true
                };
                _overrides[normalizedKey] = ov;
                _overrideList.Add(ov);
            }
            else
            {
                // Promote smoothly from current value if already inside [min, max].
                if (ov.CurrentValue < min || ov.CurrentValue > max)
                {
                    ov.CurrentValue = min;
                    ov.Increasing = true;
                }
            }

            ov.Mode = ShapeKeyOverrideMode.Animating;
            ov.IsActive = true;
            ov.IsPaused = false;
            ov.MinValue = min;
            ov.MaxValue = max;
            ov.Speed = safeSpeed;
            ov.StopBehavior = stopBehavior;
            ov.SlotFilter = normalizedSlot;
            ov.TargetScope = scope;
            ov.TargetMaidGuid = normalizedGuid;
            ov.LastAppliedFaceValue = float.NaN;
            ov.LastAppliedBodyValue = float.NaN;

            _registry.BootstrapFromAllLoadedMaids();
            RebuildAllBindingsAndQueueFlush(true, false, false);
            QueueBoundMorphsForOverride(ov);
        }

        public void StopAnimation(string keyName, ShapeKeyStopBehavior? overrideStopBehavior = null)
        {
            if (_disposed)
                return;

            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return;

            ShapeKeyOverride ov;
            if (!_overrides.TryGetValue(normalizedKey, out ov))
                return;

            ShapeKeyStopBehavior behavior = overrideStopBehavior.HasValue
                ? overrideStopBehavior.Value
                : ov.StopBehavior;

            switch (behavior)
            {
                case ShapeKeyStopBehavior.HoldCurrent:
                    ov.Mode = ShapeKeyOverrideMode.Static;
                    ov.IsPaused = false;
                    ov.LastAppliedFaceValue = ov.CurrentValue;
                    ov.LastAppliedBodyValue = ov.CurrentValue;
                    QueueBoundMorphsForOverride(ov);
                    break;

                case ShapeKeyStopBehavior.ResetToZero:
                    RemoveOverrideInternal(normalizedKey, ov, false, true);
                    break;

                case ShapeKeyStopBehavior.ReleaseToGame:
                default:
                    RemoveOverrideInternal(normalizedKey, ov, true, false);
                    break;
            }
        }

        public void TogglePauseAnimation(string keyName)
        {
            if (_disposed)
                return;

            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return;

            ShapeKeyOverride ov;
            if (_overrides.TryGetValue(normalizedKey, out ov) && ov.Mode == ShapeKeyOverrideMode.Animating)
            {
                ov.IsPaused = !ov.IsPaused;
            }
        }

        public void ReleaseOverride(string keyName)
        {
            if (_disposed)
                return;

            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return;

            ShapeKeyOverride ov;
            if (!_overrides.TryGetValue(normalizedKey, out ov))
                return;

            RemoveOverrideInternal(normalizedKey, ov, true, false);
        }

        public void ReleaseAllOverrides()
        {
            if (_disposed)
                return;

            if (_overrides.Count == 0 && _previewOverride == null)
                return;

            _overrides.Clear();
            _overrideList.Clear();
            _previewOverride = null;

            RebuildAllBindingsAndQueueFlush(true, false, false);
        }

        public void SetPreview(string keyName, float value, string slotFilter = null)
        {
            if (_disposed)
                return;

            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
            {
                ClearPreview();
                return;
            }

            string normalizedSlot = ShapeKeyCompat.NormalizeSlotFilter(slotFilter);

            bool targetChanged = _previewOverride == null
                || !ShapeKeyCompat.EqualsOrdinalIgnoreCase(_previewOverride.KeyName, normalizedKey)
                || !ShapeKeyCompat.EqualsOrdinalIgnoreCase(_previewOverride.SlotFilter, normalizedSlot);

            if (targetChanged && _previewOverride != null)
            {
                ClearPreview();
            }

            if (_previewOverride == null)
            {
                _previewOverride = new ShapeKeyOverride
                {
                    KeyName = normalizedKey,
                    SlotFilter = normalizedSlot,
                    TargetScope = ShapeKeyTargetScope.ActiveVisibleMaids,
                    Mode = ShapeKeyOverrideMode.Static,
                    IsActive = true,
                    IsPaused = false,
                    CurrentValue = value,
                    IsPreview = true,
                    IsStandardFaceKey = ShapeKeyCompat.IsStandardFaceKey(normalizedKey)
                };

                _registry.BootstrapFromAllLoadedMaids();
                RebuildAllBindingsAndQueueFlush(true, false, false);
            }
            else
            {
                _previewOverride.CurrentValue = value;
            }

            QueueBoundMorphsForOverride(_previewOverride);
        }

        public void ClearPreview()
        {
            if (_disposed || _previewOverride == null)
                return;

            // Remember morphs touched by preview so underlying active overrides (if any) re-stamp immediately.
            _flushScratch.Clear();
            for (int i = 0; i < _previewOverride.BoundFaceMorphs.Count; i++)
                _flushScratch.Add(_previewOverride.BoundFaceMorphs[i]);
            for (int i = 0; i < _previewOverride.BoundBodyMorphs.Count; i++)
                _flushScratch.Add(_previewOverride.BoundBodyMorphs[i]);

            _previewOverride = null;

            HashSet<Maid> targetMaids = ResolveActiveTargetMaids();
            _registry.RebuildAllBindings(_overrideList, null, targetMaids, true, false, _flushScratch);

            foreach (TMorph morph in _flushScratch)
            {
                QueueFullDirty(morph);
            }
            _flushScratch.Clear();
        }

        // ------------------------------------------------------------------
        // Query API (for UI & VoiceCommandRegistry)
        // ------------------------------------------------------------------

        public List<ShapeKeyOverride> GetActiveOverridesSnapshot()
        {
            List<ShapeKeyOverride> snapshot = new List<ShapeKeyOverride>(_overrideList.Count);
            for (int i = 0; i < _overrideList.Count; i++)
            {
                snapshot.Add(_overrideList[i].Clone());
            }
            return snapshot;
        }

        public bool IsKeyLoadedOnAnyTargetMaid(string keyName, string slotFilter = null)
        {
            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return false;

            string normalizedSlot = ShapeKeyCompat.NormalizeSlotFilter(slotFilter);
            List<Maid> maids = GetTargetMaidListForQuery();

            for (int m = 0; m < maids.Count; m++)
            {
                Maid maid = maids[m];
                if (maid == null || maid.body0 == null)
                    continue;

                _skinQueryScratch.Clear();
                ShapeKeyRegistry.EnumerateBodySkins(maid.body0, _skinQueryScratch);
                for (int s = 0; s < _skinQueryScratch.Count; s++)
                {
                    TBodySkin skin = _skinQueryScratch[s];
                    if (skin == null || skin.morph == null || !ShapeKeyRegistry.IsMorphReady(skin.morph))
                        continue;

                    if (!ShapeKeyRegistry.MatchesSlotFilter(skin.morph, normalizedSlot))
                        continue;

                    int idx;
                    if (ShapeKeyRegistry.TryResolveBlendIndex(skin.morph, normalizedKey, out idx))
                        return true;
                }
            }

            return false;
        }

        public bool IsOverrideActive(string keyName)
        {
            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return false;

            ShapeKeyOverride ov;
            return _overrides.TryGetValue(normalizedKey, out ov) && ov.IsActive;
        }

        public bool IsAnimationRunning(string keyName)
        {
            string normalizedKey = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalizedKey == null)
                return false;

            ShapeKeyOverride ov;
            return _overrides.TryGetValue(normalizedKey, out ov)
                && ov.IsActive
                && ov.Mode == ShapeKeyOverrideMode.Animating
                && !ov.IsPaused;
        }

        public List<DiscoveredShapeKeyInfo> DiscoverShapeKeys(
            Maid specificMaid = null,
            bool filterCommonKeys = true,
            bool includeBlacklisted = false)
        {
            return _discoveryService.Discover(specificMaid, filterCommonKeys, includeBlacklisted);
        }

        // ------------------------------------------------------------------
        // Internal Callbacks from ShapeKeyHarmonyPatches
        // ------------------------------------------------------------------

        internal void OnMorphConstructed(TMorph morph)
        {
            if (_disposed || morph == null)
                return;

            _registry.RegisterMorph(morph);
        }

        internal void OnMorphInitialized(TMorph morph)
        {
            if (_disposed || morph == null)
                return;

            _registry.RegisterMorph(morph);

            if (_overrideList.Count == 0 && _previewOverride == null)
                return;

            HashSet<Maid> targets = ResolveActiveTargetMaids();
            if (_registry.RebuildBindingsForMorph(morph, _overrideList, _previewOverride, targets))
            {
                QueueFullDirty(morph);
            }
        }

        internal void OnMorphDeleted(TMorph morph)
        {
            if (_disposed || morph == null)
                return;

            _registry.UnregisterMorph(morph);
            if (_dirtyFullSet.Remove(morph))
                _dirtyFullList.Remove(morph);
            if (_dirtyFaceSet.Remove(morph))
                _dirtyFaceList.Remove(morph);
        }

        internal void OnMaidPropsOrMaskChanged(Maid maid)
        {
            if (_disposed || maid == null)
                return;

            _registry.RegisterMorphsForMaid(maid);

            if (_overrideList.Count == 0 && _previewOverride == null)
                return;

            HashSet<Maid> targets = ResolveActiveTargetMaids();
            _skinQueryScratch.Clear();
            ShapeKeyRegistry.EnumerateBodySkins(maid.body0, _skinQueryScratch);
            for (int i = 0; i < _skinQueryScratch.Count; i++)
            {
                TBodySkin skin = _skinQueryScratch[i];
                if (skin != null && skin.morph != null)
                {
                    if (_registry.RebuildBindingsForMorph(skin.morph, _overrideList, _previewOverride, targets))
                    {
                        QueueFullDirty(skin.morph);
                    }
                }
            }

            _maidMorphScratch.Clear();
            _registry.CollectBoundMorphsForMaid(maid, _maidMorphScratch);
            for (int i = 0; i < _maidMorphScratch.Count; i++)
            {
                QueueFullDirty(_maidMorphScratch[i]);
            }
        }

        /// <summary>
        /// Hot-path Harmony Prefix delegate. Zero allocations.
        /// </summary>
        internal void OnFixBlendValuesPrefix(TMorph morph, bool isFaceFix)
        {
            if (_disposed)
                return;

            _registry.ApplyBindingsBeforeFix(morph, isFaceFix);
        }

        // ------------------------------------------------------------------
        // Internal Helpers
        // ------------------------------------------------------------------

        private void RemoveOverrideInternal(string normalizedKey, ShapeKeyOverride ov, bool restoreOriginals, bool forceZero)
        {
            _overrides.Remove(normalizedKey);
            _overrideList.Remove(ov);

            RebuildAllBindingsAndQueueFlush(restoreOriginals, forceZero, false);
        }

        private void RebuildAllBindingsAndQueueFlush(bool restoreUnboundOriginals, bool forceZeroOnUnbound, bool flushAllBound)
        {
            _flushScratch.Clear();
            HashSet<Maid> targets = ResolveActiveTargetMaids();
            _registry.RebuildAllBindings(
                _overrideList,
                _previewOverride,
                targets,
                restoreUnboundOriginals,
                forceZeroOnUnbound,
                _flushScratch);

            foreach (TMorph morph in _flushScratch)
            {
                QueueFullDirty(morph);
            }
            _flushScratch.Clear();

            if (flushAllBound)
            {
                for (int i = 0; i < _overrideList.Count; i++)
                {
                    QueueBoundMorphsForOverride(_overrideList[i]);
                }

                if (_previewOverride != null)
                {
                    QueueBoundMorphsForOverride(_previewOverride);
                }
            }
        }

        private void QueueBoundMorphsForOverride(ShapeKeyOverride ov)
        {
            if (ov == null)
                return;

            for (int i = 0; i < ov.BoundFaceMorphs.Count; i++)
                QueueFullDirty(ov.BoundFaceMorphs[i]);

            for (int i = 0; i < ov.BoundBodyMorphs.Count; i++)
                QueueFullDirty(ov.BoundBodyMorphs[i]);
        }

        private void QueueFullDirty(TMorph morph)
        {
            if (morph != null && _dirtyFullSet.Add(morph))
                _dirtyFullList.Add(morph);
        }

        private void QueueFaceDirty(TMorph morph)
        {
            if (morph != null && !_dirtyFullSet.Contains(morph) && _dirtyFaceSet.Add(morph))
                _dirtyFaceList.Add(morph);
        }

        private HashSet<Maid> ResolveActiveTargetMaids()
        {
            _targetMaidScratch.Clear();
            if (_targetMaidProvider != null)
            {
                try
                {
                    List<Maid> provided = _targetMaidProvider();
                    if (provided != null)
                    {
                        for (int i = 0; i < provided.Count; i++)
                        {
                            if (provided[i] != null)
                                _targetMaidScratch.Add(provided[i]);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (_logger != null)
                        _logger.LogDebug("Target maid provider threw: " + ex.Message);
                }
            }

            return _targetMaidScratch;
        }

        private List<Maid> GetTargetMaidListForQuery()
        {
            if (_targetMaidProvider != null)
            {
                try
                {
                    List<Maid> provided = _targetMaidProvider();
                    if (provided != null && provided.Count > 0)
                        return provided;
                }
                catch
                {
                    // Fallback below.
                }
            }

            List<Maid> visible = ShapeKeyRegistry.CollectVisibleActiveMaids();
            if (visible.Count > 0)
                return visible;

            return ShapeKeyRegistry.CollectAllLoadedMaids();
        }

        private static void AdvanceAnimation(ShapeKeyOverride ov, float dt)
        {
            float min = ov.MinValue;
            float max = ov.MaxValue;
            float span = max - min;

            if (span <= 0.00001f)
            {
                ov.CurrentValue = min;
                return;
            }

            float step = ov.Speed * dt;
            if (step <= 0f)
                return;

            float next = ov.CurrentValue + (ov.Increasing ? step : -step);

            if (next >= max)
            {
                float overshoot = next - max;
                float cycle = span * 2f;
                overshoot = overshoot % cycle;
                if (overshoot <= span)
                {
                    next = max - overshoot;
                    ov.Increasing = false;
                }
                else
                {
                    next = min + (overshoot - span);
                    ov.Increasing = true;
                }
            }
            else if (next <= min)
            {
                float overshoot = min - next;
                float cycle = span * 2f;
                overshoot = overshoot % cycle;
                if (overshoot <= span)
                {
                    next = min + overshoot;
                    ov.Increasing = true;
                }
                else
                {
                    next = max - (overshoot - span);
                    ov.Increasing = false;
                }
            }

            ov.CurrentValue = Mathf.Clamp(next, min, max);
        }
    }
}
