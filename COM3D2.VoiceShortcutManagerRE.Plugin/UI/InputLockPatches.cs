using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.UI
{
    /// <summary>
    /// Prevents clicks, drags, and scroll-wheel events over our visible IMGUI windows from leaking
    /// to COM3D2's 3D orbit camera (UltimateOrbitCamera / CameraMain) or NGUI (UICamera).
    /// </summary>
    public static class InputLockPatches
    {
        private static bool _lockedByUs;
        private static bool _prevCameraControl = true;
        private static bool _prevUiCameraInputEnable = true;
        private static bool _patched;
        private static Harmony _harmony;
        private static MethodInfo _orbitUpdateTarget;
        private static MethodInfo _orbitUpdatePrefix;

        public static bool IsMouseOverAnyVisibleWindow { get; private set; }

        public static void ApplyHarmonyPatches(Harmony harmony, ManualLogSource logger = null)
        {
            if (_patched || harmony == null) return;

            try
            {
                Type orbitType = typeof(UltimateOrbitCamera);
                MethodInfo target = AccessTools.Method(orbitType, "Update", Type.EmptyTypes);
                MethodInfo prefix = AccessTools.Method(typeof(InputLockPatches), "UltimateOrbitCamera_Update_Prefix");

                if (target != null && prefix != null)
                {
                    harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                    _harmony = harmony;
                    _orbitUpdateTarget = target;
                    _orbitUpdatePrefix = prefix;
                    _patched = true;
                }
                else if (logger != null)
                {
                    logger.LogWarning("InputLockPatches: UltimateOrbitCamera.Update not found; falling back to CameraMain.SetControl lock only.");
                }
            }
            catch (Exception ex)
            {
                if (logger != null)
                {
                    logger.LogWarning("InputLockPatches: Failed to patch UltimateOrbitCamera.Update: " + ex.Message);
                }
            }
        }

        public static void RemoveHarmonyPatches()
        {
            ForceRelease();

            if (_patched && _harmony != null && _orbitUpdateTarget != null && _orbitUpdatePrefix != null)
            {
                try
                {
                    _harmony.Unpatch(_orbitUpdateTarget, _orbitUpdatePrefix);
                }
                catch
                {
                    // Ignore unpatch errors during shutdown
                }
            }

            _patched = false;
            _harmony = null;
            _orbitUpdateTarget = null;
            _orbitUpdatePrefix = null;
        }

        /// <summary>
        /// Harmony Prefix on UltimateOrbitCamera.Update: skips camera orbit/zoom while hovering our UI.
        /// </summary>
        private static bool UltimateOrbitCamera_Update_Prefix()
        {
            return !IsMouseOverAnyVisibleWindow;
        }

        /// <summary>
        /// Transitions CameraMain and NGUI UICamera locks cleanly ONLY on hover-enter / hover-exit.
        /// Never clobbers game-initiated camera locks.
        /// </summary>
        public static void UpdateInputLock(bool isMouseOverWindow)
        {
            IsMouseOverAnyVisibleWindow = isMouseOverWindow;

            if (isMouseOverWindow && !_lockedByUs)
            {
                try
                {
                    CameraMain cam = GetMainCameraSafe();
                    if (cam != null)
                    {
                        _prevCameraControl = cam.GetControl();
                        cam.SetControl(false);
                    }
                    else
                    {
                        _prevCameraControl = true;
                    }
                }
                catch
                {
                    _prevCameraControl = true;
                }

                try
                {
                    _prevUiCameraInputEnable = UICamera.InputEnable;
                    UICamera.InputEnable = false;
                }
                catch
                {
                    _prevUiCameraInputEnable = true;
                }

                _lockedByUs = true;
            }
            else if (!isMouseOverWindow && _lockedByUs)
            {
                ReleaseLockInternal();
            }
        }

        /// <summary>
        /// Immediately restores camera & NGUI input lock if currently held by us.
        /// Call from OnDestroy() and when closing windows.
        /// </summary>
        public static void ForceRelease()
        {
            IsMouseOverAnyVisibleWindow = false;
            if (_lockedByUs)
            {
                ReleaseLockInternal();
            }
        }

        /// <summary>
        /// Resets UnityEngine.Input axes on mouse clicks or scroll wheel while cursor is inside our window
        /// so game MonoBehaviour.Update() listeners do not react to clicks/scrolls inside our IMGUI.
        /// </summary>
        public static void BlockGameInputIfMouseOver(Rect logicalWindowRect, float scale)
        {
            Vector2 mousePos = UIStyles.GetLogicalMousePosition(scale);
            if (!logicalWindowRect.Contains(mousePos)) return;

            bool hasScroll = Mathf.Abs(Input.mouseScrollDelta.y) > 0.001f || Mathf.Abs(Input.GetAxis("Mouse ScrollWheel")) > 0.001f;
            bool hasMouseBtn = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2) ||
                               Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);

            if (hasScroll || hasMouseBtn)
            {
                Input.ResetInputAxes();
            }
        }

        private static void ReleaseLockInternal()
        {
            _lockedByUs = false;

            try
            {
                if (_prevCameraControl)
                {
                    CameraMain cam = GetMainCameraSafe();
                    if (cam != null)
                    {
                        cam.SetControl(true);
                    }
                }
            }
            catch
            {
                // Ignore during teardown
            }

            try
            {
                if (_prevUiCameraInputEnable)
                {
                    UICamera.InputEnable = true;
                }
            }
            catch
            {
                // Ignore
            }
        }

        private static CameraMain GetMainCameraSafe()
        {
            GameMain gm = GameMain.Instance;
            return gm != null ? gm.MainCamera : null;
        }
    }
}
