using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys
{
    internal sealed class ShapeKeyHarmonyPatches
    {
        private struct AppliedPatch
        {
            public MethodBase Original;
            public MethodInfo Patch;
        }

        private static ShapeKeyManager _activeManager;

        private readonly ManualLogSource _logger;
        private readonly List<AppliedPatch> _appliedPatches = new List<AppliedPatch>(16);
        private Harmony _harmony;

        public ShapeKeyHarmonyPatches(ManualLogSource logger)
        {
            _logger = logger;
        }

        public bool IsPatched
        {
            get { return _appliedPatches.Count > 0; }
        }

        public void Apply(Harmony harmony, ShapeKeyManager manager)
        {
            if (harmony == null)
                throw new ArgumentNullException("harmony");
            if (manager == null)
                throw new ArgumentNullException("manager");

            if (_appliedPatches.Count > 0)
                Remove();

            _harmony = harmony;
            _activeManager = manager;

            MethodInfo ctorPostfix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnMorphCtorPostfix");
            MethodInfo initGameObjectPostfix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnMorphInitGameObjectPostfix");
            MethodInfo deleteObjPostfix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnMorphDeleteObjPostfix");
            MethodInfo allProcPropPostfix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnMaidAllProcPropPostfix");
            MethodInfo fixMaskFlagPostfix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnBodyFixMaskFlagPostfix");
            MethodInfo fixBlendPrefix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnFixBlendValuesPrefix");
            MethodInfo fixBlendFacePrefix = AccessTools.Method(typeof(ShapeKeyHarmonyPatches), "OnFixBlendValuesFacePrefix");

            // 1. TMorph lifecycle hooks (2.x & 3.x)
            PatchPostfix(
                AccessTools.Constructor(typeof(TMorph), new Type[] { typeof(TBodySkin) }),
                ctorPostfix,
                "TMorph..ctor(TBodySkin)");

            PatchPostfix(
                AccessTools.Method(typeof(TMorph), "InitGameObject", new Type[] { typeof(GameObject) }),
                initGameObjectPostfix,
                "TMorph.InitGameObject(GameObject)");

#if COM3D25_UNITY_2022
            PatchPostfix(
                AccessTools.Method(typeof(TMorph), "LoadMoprhData2", new Type[] { typeof(BinaryReader), typeof(int) }),
                initGameObjectPostfix,
                "TMorph.LoadMoprhData2(BinaryReader, int)");
#else
            PatchPostfix(
                AccessTools.Method(typeof(TMorph), "LoadMoprhData2", new Type[] { typeof(BinaryReader) }),
                initGameObjectPostfix,
                "TMorph.LoadMoprhData2(BinaryReader)");
#endif

            PatchPostfix(
                AccessTools.Method(typeof(TMorph), "DeleteObj", Type.EmptyTypes),
                deleteObjPostfix,
                "TMorph.DeleteObj()");

            // 2. TMorph blend gatekeepers (Prefix ONLY — NO Postfix!)
            PatchBlendPrefix(
                AccessTools.Method(typeof(TMorph), "FixBlendValues", Type.EmptyTypes),
                fixBlendPrefix,
                "TMorph.FixBlendValues()");

            PatchBlendPrefix(
                AccessTools.Method(typeof(TMorph), "FixFixBlendValues", Type.EmptyTypes),
                fixBlendPrefix,
                "TMorph.FixFixBlendValues()");

            PatchBlendPrefix(
                AccessTools.Method(typeof(TMorph), "FixBlendValues_Face", Type.EmptyTypes),
                fixBlendFacePrefix,
                "TMorph.FixBlendValues_Face()");

#if COM3D25_UNITY_2022
            // 3. COM3D2.5 CRC TMorphSkin hooks (overrides virtual methods & shadows BlendValues/BlendValuesBackup)
            PatchPostfix(
                AccessTools.Constructor(typeof(TMorphSkin), new Type[] { typeof(TBodySkin), typeof(bool) }),
                ctorPostfix,
                "TMorphSkin..ctor(TBodySkin, bool)");

            PatchDeclaredPostfix(
                typeof(TMorphSkin),
                AccessTools.Method(typeof(TMorphSkin), "InitGameObject", new Type[] { typeof(GameObject) }),
                initGameObjectPostfix,
                "TMorphSkin.InitGameObject(GameObject)");

            PatchDeclaredPostfix(
                typeof(TMorphSkin),
                AccessTools.Method(typeof(TMorphSkin), "LoadMoprhData2", new Type[] { typeof(BinaryReader), typeof(int) }),
                initGameObjectPostfix,
                "TMorphSkin.LoadMoprhData2(BinaryReader, int)");

            PatchDeclaredPostfix(
                typeof(TMorphSkin),
                AccessTools.Method(typeof(TMorphSkin), "DeleteObj", Type.EmptyTypes),
                deleteObjPostfix,
                "TMorphSkin.DeleteObj()");

            PatchDeclaredBlendPrefix(
                typeof(TMorphSkin),
                AccessTools.Method(typeof(TMorphSkin), "FixBlendValues", Type.EmptyTypes),
                fixBlendPrefix,
                "TMorphSkin.FixBlendValues()");

            PatchDeclaredBlendPrefix(
                typeof(TMorphSkin),
                AccessTools.Method(typeof(TMorphSkin), "FixBlendValues_Face", Type.EmptyTypes),
                fixBlendFacePrefix,
                "TMorphSkin.FixBlendValues_Face()");
#endif

            // 4. Outfit / mask change hooks
            PatchPostfix(
                AccessTools.Method(typeof(Maid), "AllProcProp", Type.EmptyTypes),
                allProcPropPostfix,
                "Maid.AllProcProp()");

            PatchPostfix(
                AccessTools.Method(typeof(TBody), "FixMaskFlag", Type.EmptyTypes),
                fixMaskFlagPostfix,
                "TBody.FixMaskFlag()");

            if (_logger != null)
            {
                _logger.LogInfo("ShapeKey Harmony patches applied (" + _appliedPatches.Count + " hooks active).");
            }
        }

        public void Remove()
        {
            if (_harmony != null && _appliedPatches.Count > 0)
            {
                for (int i = _appliedPatches.Count - 1; i >= 0; i--)
                {
                    AppliedPatch applied = _appliedPatches[i];
                    try
                    {
                        _harmony.Unpatch(applied.Original, applied.Patch);
                    }
                    catch (Exception ex)
                    {
                        if (_logger != null)
                            _logger.LogWarning("Failed to unpatch '" + applied.Original + "': " + ex.Message);
                    }
                }
            }

            _appliedPatches.Clear();
            _harmony = null;
            _activeManager = null;
        }

        private void PatchPostfix(MethodBase target, MethodInfo postfix, string label)
        {
            if (target == null || postfix == null)
            {
                if (_logger != null)
                    _logger.LogWarning("ShapeKey Harmony target not found (skipped): " + label);
                return;
            }

            try
            {
                _harmony.Patch(target, null, new HarmonyMethod(postfix));
                _appliedPatches.Add(new AppliedPatch { Original = target, Patch = postfix });
            }
            catch (Exception ex)
            {
                if (_logger != null)
                    _logger.LogWarning("Failed to apply ShapeKey Postfix on " + label + ": " + ex.Message);
            }
        }

        private void PatchBlendPrefix(MethodBase target, MethodInfo prefix, string label)
        {
            if (target == null || prefix == null)
            {
                if (_logger != null)
                    _logger.LogWarning("ShapeKey Harmony target not found (skipped): " + label);
                return;
            }

            try
            {
                HarmonyMethod hm = new HarmonyMethod(prefix)
                {
                    priority = Priority.Low,
                    after = new string[] { ShapeKeyManager.ShapekeyMasterGuid }
                };
                _harmony.Patch(target, hm, null);
                _appliedPatches.Add(new AppliedPatch { Original = target, Patch = prefix });
            }
            catch (Exception ex)
            {
                if (_logger != null)
                    _logger.LogWarning("Failed to apply ShapeKey Prefix on " + label + ": " + ex.Message);
            }
        }

#if COM3D25_UNITY_2022
        private void PatchDeclaredPostfix(Type expectedDeclaringType, MethodBase target, MethodInfo postfix, string label)
        {
            if (target == null)
            {
                if (_logger != null)
                    _logger.LogWarning("ShapeKey Harmony target not found (skipped): " + label);
                return;
            }

            if (target.DeclaringType != expectedDeclaringType)
                return;

            PatchPostfix(target, postfix, label);
        }

        private void PatchDeclaredBlendPrefix(Type expectedDeclaringType, MethodBase target, MethodInfo prefix, string label)
        {
            if (target == null)
            {
                if (_logger != null)
                    _logger.LogWarning("ShapeKey Harmony target not found (skipped): " + label);
                return;
            }

            if (target.DeclaringType != expectedDeclaringType)
                return;

            PatchBlendPrefix(target, prefix, label);
        }
#endif

        private static void OnMorphCtorPostfix(TMorph __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null && __instance != null)
                mgr.OnMorphConstructed(__instance);
        }

        private static void OnMorphInitGameObjectPostfix(TMorph __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null && __instance != null)
                mgr.OnMorphInitialized(__instance);
        }

        private static void OnMorphDeleteObjPostfix(TMorph __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null && __instance != null)
                mgr.OnMorphDeleted(__instance);
        }

        private static void OnMaidAllProcPropPostfix(Maid __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null && __instance != null)
                mgr.OnMaidPropsOrMaskChanged(__instance);
        }

        private static void OnBodyFixMaskFlagPostfix(TBody __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null && __instance != null && __instance.maid != null)
                mgr.OnMaidPropsOrMaskChanged(__instance.maid);
        }

        // Hot-path Prefix ONLY (no Postfix) so active voice overrides cleanly override
        // both game updates and ShapekeyMaster while active, and yield back seamlessly when released.
        [HarmonyPrefix]
        [HarmonyAfter(ShapeKeyManager.ShapekeyMasterGuid)]
        [HarmonyPriority(Priority.Low)]
        private static void OnFixBlendValuesPrefix(TMorph __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null)
                mgr.OnFixBlendValuesPrefix(__instance, false);
        }

        [HarmonyPrefix]
        [HarmonyAfter(ShapeKeyManager.ShapekeyMasterGuid)]
        [HarmonyPriority(Priority.Low)]
        private static void OnFixBlendValuesFacePrefix(TMorph __instance)
        {
            ShapeKeyManager mgr = _activeManager;
            if (mgr != null)
                mgr.OnFixBlendValuesPrefix(__instance, true);
        }
    }
}
