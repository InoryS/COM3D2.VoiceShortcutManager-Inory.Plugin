using System;
using System.Collections;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.UI
{
    /// <summary>
    /// HiDPI-aware, draggable on-screen numpad window using Win32SendInput directly
    /// (zero System.Windows.Forms dependency) with fixed DEL / Enter input-lock release.
    /// </summary>
    public sealed class NumpadUI : IDisposable
    {
        private const int WindowId = 2024020301;

        private readonly PluginSettings _settings;
        private readonly Action<bool> _onVisibilityChanged;

        private bool _isVisible;
        private Rect _windowRect;
        private MonoBehaviour _activeCoroutineHost;
        private bool _temporarilyReleasingInput;

        // Lazily initialized strictly inside OnGUI()
        private GUIStyle _winStyle;
        private GUIStyle _btnStyle;
        private Texture2D _bgTex;
        private Texture2D _lineTex;
        private Color _cachedBgColor;
        private int _cachedFontSize;
        private int _cachedButtonSize;
        private bool _disposed;

        public bool IsVisible
        {
            get { return _isVisible; }
            set
            {
                if (_isVisible == value) return;
                _isVisible = value;
                if (_isVisible)
                {
                    PositionNearCursor();
                }
                else
                {
                    _temporarilyReleasingInput = false;
                }

                if (_onVisibilityChanged != null)
                {
                    _onVisibilityChanged(_isVisible);
                }
            }
        }

        public bool IsTemporarilyReleasingInput
        {
            get { return _temporarilyReleasingInput; }
        }

        public NumpadUI(PluginSettings settings, Action<bool> onVisibilityChanged = null)
        {
            _settings = settings;
            _onVisibilityChanged = onVisibilityChanged;
            RecalculateWindowSize();
        }

        public void Toggle()
        {
            IsVisible = !IsVisible;
        }

        public bool IsMouseOverScaledWindow(Vector2 logicalMousePos)
        {
            if (!_isVisible || _temporarilyReleasingInput) return false;
            return _windowRect.Contains(logicalMousePos);
        }

        public void DrawOnGUI(MonoBehaviour coroutineHost)
        {
            if (_disposed || !_isVisible) return;

            _activeCoroutineHost = coroutineHost;
            float scale = UIStyles.GetEffectiveScale(_settings != null ? _settings.UiScale.Value : 0f);

            Matrix4x4 prevMatrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f)) * prevMatrix;
                EnsureStylesInitialized();
                RecalculateWindowSize();

                _windowRect = GUI.Window(WindowId, _windowRect, DrawWindowContents, string.Empty, _winStyle);
                _windowRect = UIStyles.ClampWindowToScreen(_windowRect, scale, 32f);

                if (!_temporarilyReleasingInput)
                {
                    InputLockPatches.BlockGameInputIfMouseOver(_windowRect, scale);
                }
            }
            finally
            {
                GUI.matrix = prevMatrix;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _isVisible = false;
            _temporarilyReleasingInput = false;

            if (_bgTex != null)
            {
                UnityEngine.Object.Destroy(_bgTex);
                _bgTex = null;
            }
            if (_lineTex != null)
            {
                UnityEngine.Object.Destroy(_lineTex);
                _lineTex = null;
            }
            _winStyle = null;
            _btnStyle = null;
        }

        private void PositionNearCursor()
        {
            RecalculateWindowSize();
            float scale = UIStyles.GetEffectiveScale(_settings != null ? _settings.UiScale.Value : 0f);
            Vector2 logicalMouse = UIStyles.GetLogicalMousePosition(scale);
            int offsetY = _settings != null ? _settings.NumpadOffsetY.Value : 60;

            _windowRect.x = logicalMouse.x - _windowRect.width * 0.5f;
            _windowRect.y = logicalMouse.y + offsetY;
            _windowRect = UIStyles.ClampWindowToScreen(_windowRect, scale, 32f);
        }

        private void RecalculateWindowSize()
        {
            int btnSize = _settings != null ? Mathf.Clamp(_settings.NumpadButtonSize.Value, 16, 96) : 32;
            int margin = btnSize + 4;
            float width = 2f + margin * 3f + 4f + (btnSize + 6f) + 4f;
            float height = 2f + margin * 5f + 2f;

            _windowRect.width = width;
            _windowRect.height = height;
            _cachedButtonSize = btnSize;
        }

        private void EnsureStylesInitialized()
        {
            Color targetColor = _settings != null
                ? _settings.NumpadBgColor.Value
                : new Color(96f / 255f, 96f / 255f, 96f / 255f, 240f / 255f);
            int targetFontSize = _settings != null ? Mathf.Clamp(_settings.NumpadFontSize.Value, 8, 48) : 16;

            bool needsRebuild = _winStyle == null || _btnStyle == null || _bgTex == null || _lineTex == null ||
                                _cachedBgColor != targetColor || _cachedFontSize != targetFontSize;

            if (!needsRebuild) return;

            if (_bgTex != null) UnityEngine.Object.Destroy(_bgTex);
            if (_lineTex != null) UnityEngine.Object.Destroy(_lineTex);

            _bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _bgTex.hideFlags = HideFlags.HideAndDontSave;
            _bgTex.SetPixel(0, 0, targetColor);
            _bgTex.Apply();

            _lineTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _lineTex.hideFlags = HideFlags.HideAndDontSave;
            _lineTex.SetPixel(0, 0, new Color(1f, 1f, 1f, 0.65f));
            _lineTex.Apply();

            _winStyle = new GUIStyle(GUI.skin.box);
            _winStyle.fontSize = targetFontSize;
            _winStyle.alignment = TextAnchor.UpperLeft;
            _winStyle.normal.background = _bgTex;
            _winStyle.hover.background = _bgTex;
            _winStyle.onHover.background = _bgTex;
            _winStyle.focused.background = _bgTex;
            _winStyle.onFocused.background = _bgTex;
            _winStyle.normal.textColor = Color.white;
            _winStyle.hover.textColor = Color.white;
            _winStyle.focused.textColor = Color.white;

            _btnStyle = new GUIStyle(GUI.skin.button);
            _btnStyle.fontSize = targetFontSize;
            _btnStyle.alignment = TextAnchor.MiddleCenter;

            _cachedBgColor = targetColor;
            _cachedFontSize = targetFontSize;
        }

        private void DrawWindowContents(int id)
        {
            int btnSize = _cachedButtonSize > 0 ? _cachedButtonSize : 32;
            int margin = btnSize + 4;
            int left = 2;
            int top = 2;

            // Drag handle indicator bar
            if (_lineTex != null)
            {
                GUI.DrawTexture(new Rect(2, 2, 8, btnSize), _lineTex, ScaleMode.StretchToFill, true, 0f);
            }

            // Close button
            if (GUI.Button(new Rect(_windowRect.width - 22f, 2f, 20f, 20f), "×", _btnStyle))
            {
                IsVisible = false;
                return;
            }

            // Digits 0-9
            int x = left + margin;
            int y = top + margin * 4;
            for (int i = 0; i < 10; i++)
            {
                if (GUI.Button(new Rect(x, y, btnSize, btnSize), i.ToString(), _btnStyle))
                {
                    Win32SendInput.SendKey((ushort)((ushort)VirtualKey.D0 + i), false);
                }

                if (i == 0 || i == 3 || i == 6)
                {
                    x = left;
                    y -= margin;
                }
                else
                {
                    x += margin;
                }
            }

            // Minus (-)
            if (GUI.Button(new Rect(left, top + margin * 4, btnSize, btnSize), "-", _btnStyle))
            {
                Win32SendInput.SendKey(VirtualKey.Subtract, false);
            }

            // Decimal (.)
            if (GUI.Button(new Rect(left + margin * 2, top + margin * 4, btnSize, btnSize), ".", _btnStyle))
            {
                Win32SendInput.SendKey(VirtualKey.Decimal, false);
            }

            // Left arrow
            if (GUI.Button(new Rect(left + margin, top, btnSize + 2, btnSize), "←", _btnStyle))
            {
                Win32SendInput.SendKey(VirtualKey.Left, true);
            }

            // Right arrow
            if (GUI.Button(new Rect(left + margin * 2, top, btnSize + 2, btnSize), "→", _btnStyle))
            {
                Win32SendInput.SendKey(VirtualKey.Right, true);
            }

            int rightColX = left + margin * 3 + 4;
            int rightColW = btnSize + 6;

            // Backspace (BS)
            if (GUI.Button(new Rect(rightColX, top + margin, rightColW, btnSize), "BS", _btnStyle))
            {
                Win32SendInput.SendKey(VirtualKey.Back, false);
            }

            // Delete (DEL) - fixed: always restores input lock in finally!
            if (GUI.Button(new Rect(rightColX, top + margin * 2, rightColW, btnSize), "DEL", _btnStyle))
            {
                TriggerFocusSafeKey(VirtualKey.Delete, true);
            }

            // Enter (⏎) - fixed: always restores input lock in finally!
            if (GUI.Button(new Rect(rightColX, top + margin * 3, rightColW, btnSize * 2 + 4), "⏎", _btnStyle))
            {
                TriggerFocusSafeKey(VirtualKey.Enter, false);
            }

            GUI.DragWindow();
        }

        private void TriggerFocusSafeKey(VirtualKey vk, bool extended)
        {
            if (_activeCoroutineHost != null && _activeCoroutineHost.isActiveAndEnabled)
            {
                _activeCoroutineHost.StartCoroutine(SendDelayedKeyCoroutine(vk, extended));
            }
            else
            {
                Win32SendInput.SendKey(vk, extended);
            }
        }

        private IEnumerator SendDelayedKeyCoroutine(VirtualKey vk, bool extended)
        {
            _temporarilyReleasingInput = true;
            InputLockPatches.ForceRelease();
            try
            {
                yield return new WaitForSeconds(0.08f);
                Win32SendInput.SendKey(vk, extended);
                yield return new WaitForSeconds(0.06f);
            }
            finally
            {
                _temporarilyReleasingInput = false;
            }
        }
    }
}
