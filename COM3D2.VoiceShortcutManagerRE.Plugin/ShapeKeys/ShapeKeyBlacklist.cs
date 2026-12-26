using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using BepInEx.Logging;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.ShapeKeys
{
    public sealed class ShapeKeyBlacklist
    {
        private const string FileName = "ShapeKeyBlacklist.xml";

        // Default ~107 game-managed body/face slider, blink, and lip-sync keys
        // (seeded from COM3D2.ShapekeyMaster's ShapeKeyBlacklist.cs).
        private static readonly string[] DefaultKeys =
        {
            "arml",
            "hara",
            "munel",
            "munes",
            "munetare",
            "regfat",
            "regmeet",
            "eyeclose",
            "eyeclose2",
            "eyeclose5",
            "eyeclose6",
            "eyeclose7",
            "eyeclose8",
            "fera1",
            "earelf",
            "earnone",
            "eyebig",
            "eyeclose1_normal",
            "eyeclose1_tare",
            "eyeclose1_tsuri",
            "eyeclose2_normal",
            "eyeclose2_tare",
            "eyeclose2_tsuri",
            "eyeclose3",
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
            "eyeeditl1_dw",
            "eyeeditl1_up",
            "eyeeditl2_dw",
            "eyeeditl2_up",
            "eyeeditl3_dw",
            "eyeeditl3_up",
            "eyeeditl4_dw",
            "eyeeditl4_up",
            "eyeeditl5_dw",
            "eyeeditl5_up",
            "eyeeditl6_dw",
            "eyeeditl6_up",
            "eyeeditl7_dw",
            "eyeeditl7_up",
            "eyeeditl8_dw",
            "eyeeditl8_up",
            "eyeeditr1_dw",
            "eyeeditr1_up",
            "eyeeditr2_dw",
            "eyeeditr2_up",
            "eyeeditr3_dw",
            "eyeeditr3_up",
            "eyeeditr4_dw",
            "eyeeditr4_up",
            "eyeeditr5_dw",
            "eyeeditr5_up",
            "eyeeditr6_dw",
            "eyeeditr6_up",
            "eyeeditr7_dw",
            "eyeeditr7_up",
            "eyeeditr8_dw",
            "eyeeditr8_up",
            "hitomih",
            "hitomis",
            "hoho",
            "hoho2",
            "hohol",
            "hohos",
            "mayueditin",
            "mayueditout",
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
            "shape",
            "shapehoho",
            "shapehohopushr",
            "shapeslim",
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

        private static readonly HashSet<string> DefaultKeySet = BuildDefaultKeySet();

        private readonly ManualLogSource _logger;
        private readonly HashSet<string> _effectiveKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _addedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _removedDefaultKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string FilePath { get; private set; }

        public int Count
        {
            get { return _effectiveKeys.Count; }
        }

        public ShapeKeyBlacklist(string configDir, ManualLogSource logger = null)
        {
            _logger = logger;
            if (!ShapeKeyCompat.IsNullOrWhiteSpace(configDir))
            {
                FilePath = Path.Combine(configDir, FileName);
            }

            Reload();
        }

        private static HashSet<string> BuildDefaultKeySet()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < DefaultKeys.Length; i++)
            {
                set.Add(DefaultKeys[i]);
            }
            return set;
        }

        public bool IsBlacklisted(string keyName)
        {
            string normalized = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalized == null)
                return false;

            return _effectiveKeys.Contains(normalized);
        }

        public bool Toggle(string keyName)
        {
            string normalized = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalized == null)
                return false;

            bool nowBlacklisted;
            if (_effectiveKeys.Contains(normalized))
            {
                RemoveInternal(normalized);
                nowBlacklisted = false;
            }
            else
            {
                AddInternal(normalized);
                nowBlacklisted = true;
            }

            Save();
            return nowBlacklisted;
        }

        public void Add(string keyName)
        {
            string normalized = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalized == null)
                return;

            if (AddInternal(normalized))
                Save();
        }

        public void Remove(string keyName)
        {
            string normalized = ShapeKeyCompat.NormalizeKey(keyName);
            if (normalized == null)
                return;

            if (RemoveInternal(normalized))
                Save();
        }

        public void ResetToDefaults()
        {
            _addedKeys.Clear();
            _removedDefaultKeys.Clear();
            RebuildEffectiveSet();
            Save();
        }

        public void Reload()
        {
            _addedKeys.Clear();
            _removedDefaultKeys.Clear();

            if (!ShapeKeyCompat.IsNullOrWhiteSpace(FilePath) && File.Exists(FilePath))
            {
                try
                {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(FilePath);

                    XmlNodeList addedNodes = doc.SelectNodes("/ShapeKeyBlacklist/Added/Key");
                    if (addedNodes != null)
                    {
                        for (int i = 0; i < addedNodes.Count; i++)
                        {
                            string key = ShapeKeyCompat.NormalizeKey(addedNodes[i].InnerText);
                            if (key != null && !DefaultKeySet.Contains(key))
                                _addedKeys.Add(key);
                        }
                    }

                    XmlNodeList removedNodes = doc.SelectNodes("/ShapeKeyBlacklist/RemovedDefaults/Key");
                    if (removedNodes != null)
                    {
                        for (int i = 0; i < removedNodes.Count; i++)
                        {
                            string key = ShapeKeyCompat.NormalizeKey(removedNodes[i].InnerText);
                            if (key != null && DefaultKeySet.Contains(key))
                                _removedDefaultKeys.Add(key);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (_logger != null)
                        _logger.LogWarning("Failed to load ShapeKeyBlacklist from '" + FilePath + "': " + ex.Message);
                }
            }

            RebuildEffectiveSet();
        }

        private bool AddInternal(string normalized)
        {
            bool changed = false;
            if (DefaultKeySet.Contains(normalized))
            {
                changed = _removedDefaultKeys.Remove(normalized);
            }
            else
            {
                changed = _addedKeys.Add(normalized);
            }

            if (_effectiveKeys.Add(normalized))
                changed = true;

            return changed;
        }

        private bool RemoveInternal(string normalized)
        {
            bool changed = false;
            if (DefaultKeySet.Contains(normalized))
            {
                changed = _removedDefaultKeys.Add(normalized);
            }
            else
            {
                changed = _addedKeys.Remove(normalized);
            }

            if (_effectiveKeys.Remove(normalized))
                changed = true;

            return changed;
        }

        private void RebuildEffectiveSet()
        {
            _effectiveKeys.Clear();
            for (int i = 0; i < DefaultKeys.Length; i++)
            {
                string key = DefaultKeys[i];
                if (!_removedDefaultKeys.Contains(key))
                    _effectiveKeys.Add(key);
            }

            foreach (string added in _addedKeys)
            {
                _effectiveKeys.Add(added);
            }
        }

        private void Save()
        {
            if (ShapeKeyCompat.IsNullOrWhiteSpace(FilePath))
                return;

            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!ShapeKeyCompat.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tempPath = FilePath + ".tmp";
                XmlWriterSettings settings = new XmlWriterSettings
                {
                    Indent = true,
                    Encoding = new UTF8Encoding(false)
                };

                List<string> sortedAdded = new List<string>(_addedKeys);
                sortedAdded.Sort(StringComparer.OrdinalIgnoreCase);

                List<string> sortedRemoved = new List<string>(_removedDefaultKeys);
                sortedRemoved.Sort(StringComparer.OrdinalIgnoreCase);

                using (XmlWriter writer = XmlWriter.Create(tempPath, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement("ShapeKeyBlacklist");

                    writer.WriteStartElement("Added");
                    for (int i = 0; i < sortedAdded.Count; i++)
                    {
                        writer.WriteElementString("Key", sortedAdded[i]);
                    }
                    writer.WriteEndElement();

                    writer.WriteStartElement("RemovedDefaults");
                    for (int i = 0; i < sortedRemoved.Count; i++)
                    {
                        writer.WriteElementString("Key", sortedRemoved[i]);
                    }
                    writer.WriteEndElement();

                    writer.WriteEndElement();
                    writer.WriteEndDocument();
                }

                if (File.Exists(FilePath))
                    File.Delete(FilePath);

                File.Move(tempPath, FilePath);
            }
            catch (Exception ex)
            {
                if (_logger != null)
                    _logger.LogWarning("Failed to save ShapeKeyBlacklist to '" + FilePath + "': " + ex.Message);
            }
        }
    }
}
