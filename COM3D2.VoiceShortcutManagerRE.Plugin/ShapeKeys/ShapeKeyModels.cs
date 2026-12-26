using System;
using System.Collections.Generic;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys
{
    public enum ShapeKeyOverrideMode
    {
        Static,
        Animating
    }

    public enum ShapeKeyStopBehavior
    {
        HoldCurrent,
        ResetToZero,
        ReleaseToGame
    }

    public enum ShapeKeyTargetScope
    {
        ActiveVisibleMaids,
        AllLoadedMaids,
        SpecificMaid
    }

    public sealed class ShapeKeyOverride
    {
        public string KeyName { get; set; }
        public string SlotFilter { get; set; }
        public ShapeKeyTargetScope TargetScope { get; set; }
        public string TargetMaidGuid { get; set; }

        public ShapeKeyOverrideMode Mode { get; set; }
        public bool IsActive { get; set; }
        public bool IsPaused { get; set; }

        public float CurrentValue { get; set; }
        public float MinValue { get; set; }
        public float MaxValue { get; set; }
        public float Speed { get; set; }
        public bool Increasing { get; set; }

        public ShapeKeyStopBehavior StopBehavior { get; set; }

        // Internal runtime tracking for zero-GC animation ticks and binding dispatch.
        internal bool IsPreview;
        internal bool IsStandardFaceKey;
        internal float LastAppliedFaceValue = float.NaN;
        internal float LastAppliedBodyValue = float.NaN;
        internal readonly List<TMorph> BoundFaceMorphs = new List<TMorph>(2);
        internal readonly List<TMorph> BoundBodyMorphs = new List<TMorph>(4);

        public ShapeKeyOverride Clone()
        {
            return new ShapeKeyOverride
            {
                KeyName = KeyName,
                SlotFilter = SlotFilter,
                TargetScope = TargetScope,
                TargetMaidGuid = TargetMaidGuid,
                Mode = Mode,
                IsActive = IsActive,
                IsPaused = IsPaused,
                CurrentValue = CurrentValue,
                MinValue = MinValue,
                MaxValue = MaxValue,
                Speed = Speed,
                Increasing = Increasing,
                StopBehavior = StopBehavior
            };
        }
    }

    public sealed class DiscoveredShapeKeyInfo
    {
        public string KeyName { get; set; }
        public string Category { get; set; }
        public string SlotIdName { get; set; }
        public float CurrentValue { get; set; }
        public bool IsFace { get; set; }
        public bool IsBlacklisted { get; set; }
        public bool IsOverridden { get; set; }
    }

    internal struct MorphKeyBinding
    {
        public int BlendIndex;
        public ShapeKeyOverride Override;
    }

    internal sealed class MorphBindingEntry
    {
        public readonly List<MorphKeyBinding> Bindings = new List<MorphKeyBinding>(4);
        public int LastFaceFixFrame = -1;
        public int LastFullFixFrame = -1;
    }

    internal static class ShapeKeyCompat
    {
        private static readonly HashSet<string> StandardFaceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "eyeclose",
            "eyeclose2",
            "eyeclose3",
            "eyeclose5",
            "eyeclose6",
            "eyeclose7",
            "eyeclose8",
            "eyeclose1_normal",
            "eyeclose1_tare",
            "eyeclose1_tsuri",
            "eyeclose2_normal",
            "eyeclose2_tare",
            "eyeclose2_tsuri",
            "eyeclose5_normal",
            "eyeclose5_tare",
            "eyeclose5_tsuri",
            "eyeclose6_normal",
            "eyeclose6_tare",
            "eyeclose6_tsuri",
            "eyeclose7_normal",
            "eyeclose7_tare",
            "eyeclose7_tsuri",
            "eyeclose8_normal",
            "eyeclose8_tare",
            "eyeclose8_tsuri",
            "eyebig",
            "hitomih",
            "hitomis",
            "hoho",
            "hoho2",
            "hohol",
            "hohos",
            "mayuha",
            "mayuup",
            "mayuv",
            "mayuvhalf",
            "mayuw",
            "moutha",
            "mouthc",
            "mouthdw",
            "mouthfera",
            "mouthferar",
            "mouthhe",
            "mouthi",
            "mouths",
            "mouthup",
            "mouthuphalf",
            "namida",
            "nosefook",
            "shock",
            "tangopen",
            "tangout",
            "tangup",
            "tear1",
            "tear2",
            "tear3",
            "toothoff",
            "uru-uru",
            "yodare"
        };

        public static bool IsNullOrWhiteSpace(string value)
        {
            if (value == null)
                return true;

            for (int i = 0; i < value.Length; i++)
            {
                if (!char.IsWhiteSpace(value[i]))
                    return false;
            }

            return true;
        }

        public static bool EqualsOrdinalIgnoreCase(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeKey(string keyName)
        {
            if (IsNullOrWhiteSpace(keyName))
                return null;

            return keyName.Trim();
        }

        public static string NormalizeSlotFilter(string slotFilter)
        {
            if (IsNullOrWhiteSpace(slotFilter))
                return null;

            return slotFilter.Trim();
        }

        public static bool IsStandardFaceKey(string keyName)
        {
            if (IsNullOrWhiteSpace(keyName))
                return false;

            if (StandardFaceKeys.Contains(keyName))
                return true;

            return keyName.StartsWith("eyeclose", StringComparison.OrdinalIgnoreCase)
                || keyName.StartsWith("mouth", StringComparison.OrdinalIgnoreCase)
                || keyName.StartsWith("mayu", StringComparison.OrdinalIgnoreCase)
                || keyName.StartsWith("hoho", StringComparison.OrdinalIgnoreCase)
                || keyName.StartsWith("hitomi", StringComparison.OrdinalIgnoreCase)
                || keyName.StartsWith("tear", StringComparison.OrdinalIgnoreCase)
                || keyName.StartsWith("tang", StringComparison.OrdinalIgnoreCase);
        }
    }
}
