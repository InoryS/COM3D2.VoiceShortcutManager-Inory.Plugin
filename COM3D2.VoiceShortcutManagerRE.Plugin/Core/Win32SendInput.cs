using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Core
{
    /// <summary>
    /// Architecture-safe (x86 & x64) Win32 SendInput keyboard simulation helper.
    /// Replaces legacy hardcoded [FieldOffset(8)] and System.Windows.Forms.Keys dependency.
    /// </summary>
    public static class Win32SendInput
    {
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYDOWN = 0x0000;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_SCANCODE = 0x0008;

        [DllImport("user32.dll", EntryPoint = "SendInput", SetLastError = true)]
        private static extern uint SendInputNative(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", EntryPoint = "GetMessageExtraInfo", SetLastError = true)]
        private static extern IntPtr GetMessageExtraInfoNative();

        [DllImport("user32.dll", EntryPoint = "MapVirtualKey")]
        private static extern uint MapVirtualKeyNative(uint uCode, uint uMapType);

        // Sequential layout aligns InputUnion automatically on both 32-bit (offset 4, size 28)
        // and 64-bit (offset 8, size 40) Windows processes.
        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint Type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort Vk;
            public ushort Scan;
            public uint Flags;
            public uint Time;
            public IntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        public static void SendKey(VirtualKey vk, bool extended = false)
        {
            SendKey((ushort)vk, extended);
        }

        public static void SendKey(ushort vk, bool extended = false)
        {
            if (vk == 0) return;

            try
            {
                IntPtr extraInfo = GetMessageExtraInfoNative();
                INPUT[] inputs = new INPUT[2];

                inputs[0].Type = INPUT_KEYBOARD;
                inputs[0].U.ki = new KEYBDINPUT
                {
                    Vk = vk,
                    Scan = 0,
                    Flags = KEYEVENTF_KEYDOWN | (extended ? KEYEVENTF_EXTENDEDKEY : 0u),
                    Time = 0,
                    ExtraInfo = extraInfo,
                };

                inputs[1].Type = INPUT_KEYBOARD;
                inputs[1].U.ki = new KEYBDINPUT
                {
                    Vk = vk,
                    Scan = 0,
                    Flags = KEYEVENTF_KEYUP | (extended ? KEYEVENTF_EXTENDEDKEY : 0u),
                    Time = 0,
                    ExtraInfo = extraInfo,
                };

                SendInputNative((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch
            {
                // Ignore P/Invoke errors on non-Windows platforms
            }
        }

        public static void SendKeyDown(ushort vk, bool extended = false)
        {
            if (vk == 0) return;

            try
            {
                INPUT[] inputs = new INPUT[1];
                inputs[0].Type = INPUT_KEYBOARD;
                inputs[0].U.ki = new KEYBDINPUT
                {
                    Vk = vk,
                    Scan = 0,
                    Flags = KEYEVENTF_KEYDOWN | (extended ? KEYEVENTF_EXTENDEDKEY : 0u),
                    Time = 0,
                    ExtraInfo = GetMessageExtraInfoNative(),
                };
                SendInputNative(1u, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch
            {
                // Ignore
            }
        }

        public static void SendKeyUp(ushort vk, bool extended = false)
        {
            if (vk == 0) return;

            try
            {
                INPUT[] inputs = new INPUT[1];
                inputs[0].Type = INPUT_KEYBOARD;
                inputs[0].U.ki = new KEYBDINPUT
                {
                    Vk = vk,
                    Scan = 0,
                    Flags = KEYEVENTF_KEYUP | (extended ? KEYEVENTF_EXTENDEDKEY : 0u),
                    Time = 0,
                    ExtraInfo = GetMessageExtraInfoNative(),
                };
                SendInputNative(1u, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch
            {
                // Ignore
            }
        }

        public static void SendModifiersDown(bool shift, bool ctrl, bool alt)
        {
            int count = (shift ? 1 : 0) + (ctrl ? 1 : 0) + (alt ? 1 : 0);
            if (count == 0) return;

            try
            {
                INPUT[] inputs = new INPUT[count];
                int idx = 0;

                if (alt)
                {
                    inputs[idx].Type = INPUT_KEYBOARD;
                    inputs[idx].U.ki = CreateScanInput((ushort)VirtualKey.LMenu, KEYEVENTF_SCANCODE | KEYEVENTF_KEYDOWN);
                    idx++;
                }

                if (shift)
                {
                    inputs[idx].Type = INPUT_KEYBOARD;
                    inputs[idx].U.ki = CreateScanInput((ushort)VirtualKey.LShiftKey, KEYEVENTF_SCANCODE | KEYEVENTF_KEYDOWN);
                    idx++;
                }

                if (ctrl)
                {
                    inputs[idx].Type = INPUT_KEYBOARD;
                    inputs[idx].U.ki = CreateScanInput((ushort)VirtualKey.LControlKey, KEYEVENTF_SCANCODE | KEYEVENTF_KEYDOWN);
                    idx++;
                }

                SendInputNative((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch
            {
                // Ignore
            }
        }

        public static void SendModifiersUp(bool shift, bool ctrl, bool alt)
        {
            int count = (shift ? 1 : 0) + (ctrl ? 1 : 0) + (alt ? 1 : 0);
            if (count == 0) return;

            try
            {
                INPUT[] inputs = new INPUT[count];
                int idx = 0;

                if (ctrl)
                {
                    inputs[idx].Type = INPUT_KEYBOARD;
                    inputs[idx].U.ki = CreateScanInput((ushort)VirtualKey.LControlKey, KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP);
                    idx++;
                }

                if (shift)
                {
                    inputs[idx].Type = INPUT_KEYBOARD;
                    inputs[idx].U.ki = CreateScanInput((ushort)VirtualKey.LShiftKey, KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP);
                    idx++;
                }

                if (alt)
                {
                    inputs[idx].Type = INPUT_KEYBOARD;
                    inputs[idx].U.ki = CreateScanInput((ushort)VirtualKey.LMenu, KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP);
                    idx++;
                }

                SendInputNative((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch
            {
                // Ignore
            }
        }

        public static bool TrySendKeyCombo(
            MonoBehaviour coroutineHost,
            string keyName,
            bool shift,
            bool ctrl,
            bool alt,
            float keyUpDelaySeconds = 0.01f)
        {
            ushort vk;
            if (!VirtualKeyHelper.TryParseVirtualKey(keyName, out vk))
            {
                return false;
            }

            SendKeyCombo(coroutineHost, vk, shift, ctrl, alt, keyUpDelaySeconds);
            return true;
        }

        public static void SendKeyCombo(
            MonoBehaviour coroutineHost,
            ushort vk,
            bool shift,
            bool ctrl,
            bool alt,
            float keyUpDelaySeconds = 0.01f)
        {
            if (vk == 0) return;

            bool hasModifiers = shift || ctrl || alt;
            if (!hasModifiers)
            {
                SendKey(vk, false);
                return;
            }

            if (coroutineHost != null && coroutineHost.isActiveAndEnabled && keyUpDelaySeconds > 0f)
            {
                coroutineHost.StartCoroutine(SendKeyComboCoroutine(vk, shift, ctrl, alt, keyUpDelaySeconds));
            }
            else
            {
                SendModifiersDown(shift, ctrl, alt);
                SendKey(vk, false);
                SendModifiersUp(shift, ctrl, alt);
            }
        }

        public static IEnumerator SendKeyComboCoroutine(
            ushort vk,
            bool shift,
            bool ctrl,
            bool alt,
            float keyUpDelaySeconds)
        {
            SendModifiersDown(shift, ctrl, alt);
            SendKey(vk, false);

            if (keyUpDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(keyUpDelaySeconds);
            }

            SendModifiersUp(shift, ctrl, alt);
        }

        private static KEYBDINPUT CreateScanInput(ushort vk, uint flags)
        {
            return new KEYBDINPUT
            {
                Vk = vk,
                Scan = (ushort)MapVirtualKeyNative(vk, 0u),
                Flags = flags,
                Time = 0,
                ExtraInfo = GetMessageExtraInfoNative(),
            };
        }
    }
}
