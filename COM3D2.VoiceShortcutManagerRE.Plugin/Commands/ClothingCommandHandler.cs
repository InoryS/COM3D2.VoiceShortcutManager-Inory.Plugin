using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using HarmonyLib;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Commands
{
    /// <summary>
    /// Handles all clothing, accessory, individual accessory, half-undress (zurashi/mekure/porori/hadake),
    /// man visibility/clothing, and PropVoiceInfo (props + masks) commands across COM3D2 2.x and COM3D2.5 3.x.
    /// </summary>
    public sealed class ClothingCommandHandler
    {
        private static readonly FieldInfo MenuResourceRefField =
            AccessTools.Field(typeof(Menu), "m_dicResourceRef");

        private readonly ManualLogSource _logger;
        private readonly PluginSettings _settings;
        private readonly YotogiCommandHandler _yotogiHandler;
        private readonly VymBridge _vymBridge;

        public ClothingCommandHandler(
            ManualLogSource logger,
            PluginSettings settings,
            YotogiCommandHandler yotogiHandler,
            VymBridge vymBridge)
        {
            _logger = logger;
            _settings = settings;
            _yotogiHandler = yotogiHandler;
            _vymBridge = vymBridge;
        }

        public List<Maid> GetTargetMaids()
        {
            if (_settings != null &&
                _settings.VymEnabled.Value &&
                _vymBridge != null &&
                _vymBridge.IsAvailable)
            {
                return _vymBridge.GetMaidList(_settings.VymUndressLinkType.Value);
            }

            return CompatHelpers.GetVisibleMaids();
        }

        private UndressingManager GetActiveUndressingManager()
        {
            if (_settings == null || !_settings.UseUndressManager.Value || _yotogiHandler == null)
            {
                return null;
            }

            return _yotogiHandler.GetUndressingManager();
        }

        private static IDictionary<int, SortedDictionary<string, string>> GetMenuResourceRefMap()
        {
            if (MenuResourceRefField == null) return null;
            try
            {
                return MenuResourceRefField.GetValue(null) as IDictionary<int, SortedDictionary<string, string>>;
            }
            catch
            {
                return null;
            }
        }

        private static bool SetSlotMask(Maid maid, string slotName, bool visible)
        {
            if (maid == null || maid.body0 == null) return false;

            TBody.SlotID slotId;
            if (CompatHelpers.TryGetSlotId(slotName, out slotId))
            {
                maid.body0.SetMask(slotId, visible);
                return true;
            }
            return false;
        }

        private static bool GetSlotVisible(Maid maid, string slotName)
        {
            if (maid == null || maid.body0 == null) return false;

            TBody.SlotID slotId;
            return CompatHelpers.TryGetSlotId(slotName, out slotId) && maid.body0.GetSlotVisible(slotId);
        }

        private static void SetMaskWearAll(Maid maid, bool visible)
        {
            SetSlotMask(maid, "wear", visible);
            SetSlotMask(maid, "onepiece", visible);
            SetSlotMask(maid, "skirt", visible);
            SetSlotMask(maid, "shoes", visible);
            SetSlotMask(maid, "accSenaka", visible);
#if COM3D25_UNITY_2022
            SetSlotMask(maid, "outerwear", visible);
            SetSlotMask(maid, "jacket", visible);
            SetSlotMask(maid, "vest", visible);
            SetSlotMask(maid, "shirt", visible);
#endif
        }

        private static void SetMaskOuterwearOnly(Maid maid, bool visible)
        {
            SetSlotMask(maid, "wear", visible);
            SetSlotMask(maid, "onepiece", visible);
            SetSlotMask(maid, "skirt", visible);
#if COM3D25_UNITY_2022
            SetSlotMask(maid, "outerwear", visible);
            SetSlotMask(maid, "jacket", visible);
            SetSlotMask(maid, "vest", visible);
            SetSlotMask(maid, "shirt", visible);
#endif
        }

        private static void SetMaskTopOnly(Maid maid, bool visible)
        {
            SetSlotMask(maid, "wear", visible);
            SetSlotMask(maid, "onepiece", visible);
            SetSlotMask(maid, "accSenaka", visible);
#if COM3D25_UNITY_2022
            SetSlotMask(maid, "outerwear", visible);
            SetSlotMask(maid, "jacket", visible);
            SetSlotMask(maid, "vest", visible);
            SetSlotMask(maid, "shirt", visible);
#endif
        }

        private static void SetMaskUnderwear(Maid maid, bool visible)
        {
            SetSlotMask(maid, "mizugi", visible);
            SetSlotMask(maid, "bra", visible);
            SetSlotMask(maid, "panz", visible);
#if COM3D25_UNITY_2022
            SetSlotMask(maid, "mizugi_top", visible);
            SetSlotMask(maid, "mizugi_buttom", visible);
            SetSlotMask(maid, "slip", visible);
#endif
        }

        private static void SetMaskOther(Maid maid, bool visible)
        {
            SetSlotMask(maid, "stkg", visible);
            SetSlotMask(maid, "glove", visible);
            SetSlotMask(maid, "accUde", visible);
            SetSlotMask(maid, "accKubi", visible);
#if COM3D25_UNITY_2022
            SetSlotMask(maid, "accUde_2", visible);
#endif
        }

        private static void SetMaskAccessories(Maid maid, bool visible)
        {
            SetSlotMask(maid, "headset", visible);
            SetSlotMask(maid, "accHat", visible);
            SetSlotMask(maid, "accHead", visible);
            SetSlotMask(maid, "accKubiwa", visible);
            SetSlotMask(maid, "accMiMiR", visible);
            SetSlotMask(maid, "accMiMiL", visible);
            SetSlotMask(maid, "megane", visible);
            SetSlotMask(maid, "accXXX", visible);
            SetSlotMask(maid, "accAshi", visible);
            SetSlotMask(maid, "accShippo", visible);
            SetSlotMask(maid, "accHana", visible);
            SetSlotMask(maid, "accNipR", visible);
            SetSlotMask(maid, "accNipL", visible);
            SetSlotMask(maid, "accHeso", visible);
#if COM3D25_UNITY_2022
            SetSlotMask(maid, "accHat_2", visible);
            SetSlotMask(maid, "accHead_2", visible);
            SetSlotMask(maid, "accAshi_2", visible);
            SetSlotMask(maid, "accKoshi", visible);
#endif
        }

        private void ForEachVisibleTargetMaid(Action<Maid> action)
        {
            if (action == null) return;

            List<Maid> maids = GetTargetMaids();
            for (int i = 0; i < maids.Count; i++)
            {
                Maid maid = maids[i];
                if (maid == null || !maid.Visible || maid.body0 == null) continue;

                try
                {
                    action(maid);
                }
                catch (Exception ex)
                {
                    LogDebug("Clothing action failed on maid: " + ex.Message);
                }
            }
        }

        // ------------------------------------------------------------------
        // Standard Clothing & Accessory Groups
        // ------------------------------------------------------------------

        public void DressAll()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.全着衣, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid =>
            {
                SetMaskWearAll(maid, true);
                SetMaskUnderwear(maid, true);
                SetMaskOther(maid, true);
            });
        }

        public void UndressAll()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.全脱衣, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid =>
            {
                SetMaskWearAll(maid, false);
                SetMaskUnderwear(maid, false);
                SetMaskOther(maid, false);
            });
        }

        /// <summary>
        /// Strips ONLY outerwear (wear/onepiece/skirt + 2.5 outerwear/jacket/vest/shirt),
        /// keeping underwear (bra/panz/slip/mizugi) ON!
        /// </summary>
        public void UndressWear()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.トップス, UndressingManager.MaskStatus.On);
                mgr.SetMaskMode(UndressingManager.UnitType.ボトムス, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetMaskOuterwearOnly(maid, false));
        }

        public void DressTop()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.トップス, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetMaskTopOnly(maid, true));
        }

        public void UndressTop()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.トップス, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetMaskTopOnly(maid, false));
        }

        public void DressBottom()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ボトムス, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "skirt", true));
        }

        public void UndressBottom()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ボトムス, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "skirt", false));
        }

        /// <summary>
        /// Bypasses UndressingManager.UnitType.トップス and directly toggles mizugi (+ 2.5 mizugi_top/mizugi_buttom).
        /// </summary>
        public void DressMizugi()
        {
            SetMizugiVisible(true);
        }

        /// <summary>
        /// Bypasses UndressingManager.UnitType.トップス and directly toggles mizugi (+ 2.5 mizugi_top/mizugi_buttom).
        /// </summary>
        public void UndressMizugi()
        {
            SetMizugiVisible(false);
        }

        private void SetMizugiVisible(bool visible)
        {
            ForEachVisibleTargetMaid(maid =>
            {
                SetSlotMask(maid, "mizugi", visible);
#if COM3D25_UNITY_2022
                SetSlotMask(maid, "mizugi_top", visible);
                SetSlotMask(maid, "mizugi_buttom", visible);
#endif
            });
        }

        public void DressUnderWear()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ブラジャー, UndressingManager.MaskStatus.Off);
                mgr.SetMaskMode(UndressingManager.UnitType.パンツ, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetMaskUnderwear(maid, true));
        }

        public void UndressUnderWear()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ブラジャー, UndressingManager.MaskStatus.On);
                mgr.SetMaskMode(UndressingManager.UnitType.パンツ, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetMaskUnderwear(maid, false));
        }

        public void DressBra()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ブラジャー, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "bra", true));
        }

        public void UndressBra()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ブラジャー, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "bra", false));
        }

        public void DressPants()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.パンツ, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "panz", true));
        }

        public void UndressPants()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.パンツ, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "panz", false));
        }

        public void DressStkg()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ソックス, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "stkg", true));
        }

        public void UndressStkg()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ソックス, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "stkg", false));
        }

        public void DressShoes()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.シューズ, UndressingManager.MaskStatus.Off);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "shoes", true));
        }

        public void UndressShoes()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.シューズ, UndressingManager.MaskStatus.On);
                return;
            }

            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, "shoes", false));
        }

        public void DressAcc()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ヘッドドレス, UndressingManager.MaskStatus.Off);
                mgr.SetMaskMode(UndressingManager.UnitType.メガネ, UndressingManager.MaskStatus.Off);
            }

            ForEachVisibleTargetMaid(maid => SetMaskAccessories(maid, true));
        }

        public void UndressAcc()
        {
            UndressingManager mgr = GetActiveUndressingManager();
            if (mgr != null)
            {
                mgr.SetMaskMode(UndressingManager.UnitType.ヘッドドレス, UndressingManager.MaskStatus.On);
                mgr.SetMaskMode(UndressingManager.UnitType.メガネ, UndressingManager.MaskStatus.On);
            }

            ForEachVisibleTargetMaid(maid => SetMaskAccessories(maid, false));
        }

        // ------------------------------------------------------------------
        // Individual Accessory Slots (always bypass UndressingManager)
        // ------------------------------------------------------------------

        public void SetSingleSlotVisible(string slotName, bool visible)
        {
            ForEachVisibleTargetMaid(maid => SetSlotMask(maid, slotName, visible));
        }

        public void DressAccXXX() { SetSingleSlotVisible("accXXX", true); }
        public void UndressAccXXX() { SetSingleSlotVisible("accXXX", false); }
        public void DressAccShippo() { SetSingleSlotVisible("accShippo", true); }
        public void UndressAccShippo() { SetSingleSlotVisible("accShippo", false); }
        public void DressAccVag() { SetSingleSlotVisible("accVag", true); }
        public void UndressAccVag() { SetSingleSlotVisible("accVag", false); }
        public void DressAccAnl() { SetSingleSlotVisible("accAnl", true); }
        public void UndressAccAnl() { SetSingleSlotVisible("accAnl", false); }
        public void DressAccSenaka() { SetSingleSlotVisible("accSenaka", true); }
        public void UndressAccSenaka() { SetSingleSlotVisible("accSenaka", false); }
        public void DressAccHeso() { SetSingleSlotVisible("accHeso", true); }
        public void UndressAccHeso() { SetSingleSlotVisible("accHeso", false); }
        public void DressAccHana() { SetSingleSlotVisible("accHana", true); }
        public void UndressAccHana() { SetSingleSlotVisible("accHana", false); }

        public void DressAccAshi()
        {
            ForEachVisibleTargetMaid(maid =>
            {
                SetSlotMask(maid, "accAshi", true);
#if COM3D25_UNITY_2022
                SetSlotMask(maid, "accAshi_2", true);
#endif
            });
        }

        public void UndressAccAshi()
        {
            ForEachVisibleTargetMaid(maid =>
            {
                SetSlotMask(maid, "accAshi", false);
#if COM3D25_UNITY_2022
                SetSlotMask(maid, "accAshi_2", false);
#endif
            });
        }

        // ------------------------------------------------------------------
        // Half-Undress / Shift / Mekure / Porori / CRC Hadake
        // ------------------------------------------------------------------

        public void ModoshiPants()
        {
            ForEachVisibleTargetMaid(ModoshiPants);
        }

        public void ModoshiPants(Maid maid)
        {
            string mpn = ResolveVisiblePantsMpn(maid);
            if (mpn == null) return;

            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return;

            if (prop.nTempFileNameRID != 0)
            {
                string tempFile = prop.strTempFileName ?? string.Empty;
                maid.SetProp(mpn, tempFile.Replace("_zurashi", string.Empty), 0, true, false);
            }
            else if (prop.nFileNameRID != 0)
            {
                maid.ResetProp(mpn, false);
            }
            else
            {
                return;
            }

            maid.AllProcPropSeqStart();
        }

        public void ZurashiPants()
        {
            ForEachVisibleTargetMaid(ZurashiPants);
        }

        public void ZurashiPants(Maid maid)
        {
            string mpn = ResolveVisiblePantsMpn(maid);
            if (mpn == null) return;

            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return;

            IDictionary<int, SortedDictionary<string, string>> resourceRef = GetMenuResourceRefMap();
            if (resourceRef == null) return;

            string tempFile = prop.strTempFileName ?? string.Empty;
            SortedDictionary<string, string> refTable;
            string targetFilename;

            if (prop.nTempFileNameRID != 0)
            {
                if (tempFile.Contains("del.menu") || tempFile.Contains("_zurashi")) return;

                if (resourceRef.TryGetValue(prop.nTempFileNameRID, out refTable) &&
                    refTable != null &&
                    refTable.TryGetValue("パンツずらし", out targetFilename) &&
                    !string.IsNullOrEmpty(targetFilename))
                {
                    if (string.Equals(targetFilename, tempFile, StringComparison.Ordinal)) return;
                    maid.SetProp(mpn, targetFilename, 0, true, false);
                    maid.AllProcPropSeqStart();
                }
            }
            else if (prop.nFileNameRID != 0)
            {
                if (tempFile.Contains("_zurashi")) return;

                if (resourceRef.TryGetValue(prop.nFileNameRID, out refTable) &&
                    refTable != null &&
                    refTable.TryGetValue("パンツずらし", out targetFilename) &&
                    !string.IsNullOrEmpty(targetFilename))
                {
                    if (string.Equals(targetFilename, tempFile, StringComparison.Ordinal)) return;
                    maid.SetProp(mpn, targetFilename, 0, true, false);
                    maid.AllProcPropSeqStart();
                }
            }
        }

        private static string ResolveVisiblePantsMpn(Maid maid)
        {
            if (GetSlotVisible(maid, "panz")) return "panz";
            if (GetSlotVisible(maid, "mizugi")) return "mizugi";
#if COM3D25_UNITY_2022
            if (GetSlotVisible(maid, "mizugi_buttom")) return "mizugi_buttom";
            if (GetSlotVisible(maid, "slip")) return "slip";
#endif
            return null;
        }

        public void MekureFront()
        {
            ForEachVisibleTargetMaid(maid => MekureChange(maid, true));
        }

        public void MekureBack()
        {
            ForEachVisibleTargetMaid(maid => MekureChange(maid, false));
        }

        public void MekureReset()
        {
            ForEachVisibleTargetMaid(MekureReset);
        }

        public void MekureReset(Maid maid)
        {
            string mpn = ResolveVisibleSkirtMpn(maid);
            if (mpn == null) return;

            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return;

            if (prop.nTempFileNameRID != 0)
            {
                string tempFile = prop.strTempFileName ?? string.Empty;
                if (tempFile.Contains("_mekure_back"))
                {
                    maid.SetProp(mpn, tempFile.Replace("_mekure_back", string.Empty), 0, true, false);
                }
                else if (tempFile.Contains("_mekure"))
                {
                    maid.SetProp(mpn, tempFile.Replace("_mekure", string.Empty), 0, true, false);
                }
                else
                {
                    return;
                }
            }
            else if (prop.nFileNameRID != 0)
            {
                maid.ResetProp(mpn, false);
            }
            else
            {
                return;
            }

            maid.AllProcPropSeqStart();
        }

        public void MekureChange(Maid maid, bool front)
        {
            string mpn = ResolveVisibleSkirtMpn(maid);
            if (mpn == null) return;

            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return;

            string tempFile = prop.strTempFileName ?? string.Empty;
            bool changed = false;

            if (prop.nTempFileNameRID != 0)
            {
                if (tempFile.Contains("del.menu")) return;

                if (tempFile.Contains("_mekure_back"))
                {
                    if (front)
                    {
                        maid.SetProp(mpn, tempFile.Replace("_mekure_back", "_mekure"), 0, true, false);
                        changed = true;
                    }
                }
                else if (tempFile.Contains("_mekure"))
                {
                    if (!front)
                    {
                        maid.SetProp(mpn, tempFile.Replace("_mekure", "_mekure_back"), 0, true, false);
                        changed = true;
                    }
                }
                else
                {
                    changed = TryApplyMekureFromRef(maid, mpn, prop.nTempFileNameRID, front);
                }
            }
            else if (prop.nFileNameRID != 0)
            {
                changed = TryApplyMekureFromRef(maid, mpn, prop.nFileNameRID, front);
            }

            if (changed)
            {
                maid.AllProcPropSeqStart();
            }
        }

        private bool TryApplyMekureFromRef(Maid maid, string mpn, int rid, bool front)
        {
            IDictionary<int, SortedDictionary<string, string>> resourceRef = GetMenuResourceRefMap();
            if (resourceRef == null) return false;

            SortedDictionary<string, string> refTable;
            string filename;
            string refKey = front ? "めくれスカート" : "めくれスカート後ろ";
            if (resourceRef.TryGetValue(rid, out refTable) &&
                refTable != null &&
                refTable.TryGetValue(refKey, out filename) &&
                !string.IsNullOrEmpty(filename))
            {
                LogDebug("Mekure (" + mpn + "): " + filename);
                maid.SetProp(mpn, filename, 0, true, false);
                return true;
            }

            return false;
        }

        private static string ResolveVisibleSkirtMpn(Maid maid)
        {
            if (GetSlotVisible(maid, "skirt")) return "skirt";
            if (GetSlotVisible(maid, "onepiece")) return "onepiece";
            return null;
        }

        public void PororiTop()
        {
            ForEachVisibleTargetMaid(PororiTop);
        }

        public void PororiTopReset()
        {
            ForEachVisibleTargetMaid(PororiTopReset);
        }

        public void PororiBottom()
        {
            ForEachVisibleTargetMaid(PororiBottom);
        }

        public void PororiBottomReset()
        {
            ForEachVisibleTargetMaid(maid =>
            {
                if (PororiOff(maid, "panz"))
                {
                    maid.AllProcPropSeqStart();
                }
            });
        }

        public void PororiTop(Maid maid)
        {
#if COM3D25_UNITY_2022
            if (maid.IsCrcBody && _settings != null && _settings.UseMekureController.Value)
            {
                if (maid.mekureController != null &&
                    maid.mekureController.IsSupportedCostumeType(MaidExtension.MaidCostumeChangeController.CostumeType.Hadake))
                {
                    maid.mekureController.SetEnabledCostumeType(
                        MaidExtension.MaidCostumeChangeController.CostumeType.Hadake,
                        true,
                        null);
                }
                return;
            }
#endif
            ApplyPororiTopStages(maid);
        }

        public void PororiTopReset(Maid maid)
        {
#if COM3D25_UNITY_2022
            if (maid.IsCrcBody && _settings != null && _settings.UseMekureController.Value)
            {
                if (maid.mekureController != null &&
                    maid.mekureController.IsSupportedCostumeType(MaidExtension.MaidCostumeChangeController.CostumeType.Hadake))
                {
                    maid.mekureController.SetEnabledCostumeType(
                        MaidExtension.MaidCostumeChangeController.CostumeType.Hadake,
                        false,
                        null);
                }
                return;
            }
#endif
            bool changed = false;
            if (PororiOff(maid, "wear")) changed = true;
            if (PororiOff(maid, "onepiece")) changed = true;
            if (PororiOff(maid, "mizugi")) changed = true;
            if (PororiOff(maid, "bra")) changed = true;
            if (changed)
            {
                maid.AllProcPropSeqStart();
            }
        }

        public void PororiBottom(Maid maid)
        {
            PororiChange(maid, "panz");
        }

        private static bool IsPorori(Maid maid, string mpn)
        {
            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return false;

            string mainFile = prop.strFileName ?? string.Empty;
            string tempFile = prop.strTempFileName ?? string.Empty;
            return mainFile.Contains("_porori") || tempFile.Contains("_porori");
        }

        private static bool ApplyPororiTopStages(Maid maid)
        {
            if (!IsPorori(maid, "wear") && PororiChange(maid, "wear")) return true;
            if (!IsPorori(maid, "onepiece") && PororiChange(maid, "onepiece")) return true;
            if (!IsPorori(maid, "mizugi") && PororiChange(maid, "mizugi")) return true;
            if (!IsPorori(maid, "bra") && PororiChange(maid, "bra")) return true;
            return false;
        }

        private static bool PororiChange(Maid maid, string mpn)
        {
            if (!GetSlotVisible(maid, mpn)) return false;

            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return false;

            string mainFile = prop.strFileName ?? string.Empty;
            string tempFile = prop.strTempFileName ?? string.Empty;

            if (prop.nFileNameRID != 0 && !mainFile.Contains("_porori"))
            {
                if (TryApplyTempSuffix(maid, prop, mpn, "_porori", false))
                {
                    maid.AllProcPropSeqStart();
                    return true;
                }
            }
            else if (prop.nTempFileNameRID != 0 && !tempFile.Contains("_porori"))
            {
                if (TryApplyTempSuffix(maid, prop, mpn, "_porori", true))
                {
                    maid.AllProcPropSeqStart();
                    return true;
                }
            }

            return false;
        }

        private static bool PororiOff(Maid maid, string mpn)
        {
            MaidProp prop = maid.GetProp(mpn);
            if (prop == null) return false;

            string mainFile = prop.strFileName ?? string.Empty;
            string tempFile = prop.strTempFileName ?? string.Empty;

            if (mainFile.Contains("_porori"))
            {
                maid.SetProp(mpn, mainFile.Replace("_porori", string.Empty), 0, true, false);
                return true;
            }
            if (tempFile.Contains("_porori"))
            {
                maid.SetProp(mpn, tempFile.Replace("_porori", string.Empty), 0, true, false);
                return true;
            }

            return false;
        }

        private static bool TryApplyTempSuffix(Maid maid, MaidProp prop, string mpn, string suffix, bool useTemp)
        {
            string source = useTemp ? prop.strTempFileName : prop.strFileName;
            if (string.IsNullOrEmpty(source)) return false;

            string candidate = source.Replace(suffix, string.Empty).Replace(".menu", suffix + ".menu");
            if (GameUty.IsExistFile(candidate, null))
            {
                maid.SetProp(mpn, candidate, 0, true, false);
                return true;
            }

            string cleaned = source
                .Replace("_zurashi", string.Empty)
                .Replace("_mekure_back", string.Empty)
                .Replace("_mekure", string.Empty);
            candidate = cleaned.Replace(suffix, string.Empty).Replace(".menu", suffix + ".menu");
            if (GameUty.IsExistFile(candidate, null))
            {
                maid.SetProp(mpn, candidate, 0, true, false);
                return true;
            }

            return false;
        }

        // ------------------------------------------------------------------
        // Man Visibility & COM3D2.5 Man Clothing Commands
        // ------------------------------------------------------------------

        public void SetManChinkoVisible(bool visible)
        {
            List<Maid> men = CompatHelpers.GetVisibleMen();
            for (int i = 0; i < men.Count; i++)
            {
                Maid man = men[i];
                if (man == null) continue;

                try
                {
                    if (man.Visible && man.body0 != null)
                    {
                        man.body0.SetChinkoVisible(visible);
                    }
#if COM3D25_UNITY_2022
                    if (man.HasNewRealMan && man.pairMan != null && man.pairMan.Visible && man.pairMan.body0 != null)
                    {
                        man.pairMan.body0.SetChinkoVisible(visible);
                    }
#endif
                }
                catch (Exception ex)
                {
                    LogDebug("SetManChinkoVisible failed: " + ex.Message);
                }
            }
        }

        public void ManDressAll()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan =>
            {
                SetMaskWearAll(pairMan, true);
                SetMaskUnderwear(pairMan, true);
                SetMaskOther(pairMan, true);
            });
#endif
        }

        public void ManUndressAll()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan =>
            {
                SetMaskWearAll(pairMan, false);
                SetMaskUnderwear(pairMan, false);
                SetMaskOther(pairMan, false);
            });
#endif
        }

        public void ManUndressWear()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan => SetMaskWearAll(pairMan, false));
#endif
        }

        public void ManDressPants()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan => SetSlotMask(pairMan, "panz", true));
#endif
        }

        public void ManUndressPants()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan => SetSlotMask(pairMan, "panz", false));
#endif
        }

        public void ManDressShoes()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan => SetSlotMask(pairMan, "shoes", true));
#endif
        }

        public void ManUndressShoes()
        {
#if COM3D25_UNITY_2022
            ForEachVisiblePairMan(pairMan => SetSlotMask(pairMan, "shoes", false));
#endif
        }

#if COM3D25_UNITY_2022
        private void ForEachVisiblePairMan(Action<Maid> action)
        {
            if (action == null) return;
            List<Maid> men = CompatHelpers.GetVisibleMen();
            for (int i = 0; i < men.Count; i++)
            {
                Maid man = men[i];
                if (man == null || !man.HasNewRealMan || man.pairMan == null || !man.pairMan.Visible || man.pairMan.body0 == null)
                {
                    continue;
                }

                try
                {
                    action(man.pairMan);
                }
                catch (Exception ex)
                {
                    LogDebug("Man clothing action failed: " + ex.Message);
                }
            }
        }
#endif

        // ------------------------------------------------------------------
        // PropVoiceInfo (Props + Masks, including "force" on 2.x & 3.x CRC)
        // ------------------------------------------------------------------

        public void ApplyPropVoice(PropVoiceInfo info)
        {
            if (info == null) return;
            SetPropMask(info.props, info.masks);
        }

        public void SetPropMask(PropInfo[] props, MaskInfo[] masks)
        {
            ForEachVisibleTargetMaid(maid => SetPropMask(maid, props, masks));
        }

        public void SetPropMask(Maid maid, PropInfo[] props, MaskInfo[] masks)
        {
            if (maid == null || maid.body0 == null) return;

            if (props != null && props.Length > 0)
            {
                bool anyPropChanged = false;
                for (int i = 0; i < props.Length; i++)
                {
                    PropInfo propInfo = props[i];
                    if (propInfo == null || CompatHelpers.IsNullOrWhiteSpace(propInfo.mpn)) continue;

                    MPN mpn;
                    if (!CompatHelpers.TryGetMpn(propInfo.mpn, out mpn))
                    {
                        LogWarning("Unknown MPN in PropVoiceInfo: " + propInfo.mpn);
                        continue;
                    }

                    string canonicalMpn = mpn.ToString();
                    try
                    {
                        if (propInfo.filename == null)
                        {
                            maid.ResetProp(canonicalMpn, false);
                        }
                        else
                        {
                            maid.SetProp(canonicalMpn, propInfo.filename, 0, propInfo.temp, false);
                        }
                        anyPropChanged = true;
                    }
                    catch (Exception ex)
                    {
                        LogError("Failed to apply prop '" + canonicalMpn + "': " + ex.Message);
                    }
                }

                if (anyPropChanged)
                {
                    maid.AllProcPropSeqStart();
                }
            }

            if (masks != null && masks.Length > 0)
            {
                for (int i = 0; i < masks.Length; i++)
                {
                    MaskInfo maskInfo = masks[i];
                    if (maskInfo == null || CompatHelpers.IsNullOrWhiteSpace(maskInfo.slot) || maskInfo.visible == null)
                    {
                        continue;
                    }

                    TBody.SlotID slotId;
                    if (!CompatHelpers.TryGetSlotId(maskInfo.slot, out slotId))
                    {
                        LogWarning("Unknown slot in MaskInfo: " + maskInfo.slot);
                        continue;
                    }

                    string visibleMode = maskInfo.visible.Trim();
                    bool show = !string.Equals(visibleMode, "false", StringComparison.OrdinalIgnoreCase);
                    maid.body0.SetMask(slotId, show);

                    if (string.Equals(visibleMode, "force", StringComparison.OrdinalIgnoreCase))
                    {
                        ForceSlotVisible(maid.body0, (int)slotId);
                    }
                }
            }
        }

        private static void ForceSlotVisible(TBody body, int slotIndex)
        {
            if (body == null || body.goSlot == null) return;
            if (slotIndex < 0 || slotIndex >= body.goSlot.Count) return;

            TBodySkin parentSkin = body.goSlot[slotIndex];
            if (parentSkin != null)
            {
                parentSkin.boVisible = true;
            }

#if COM3D25_UNITY_2022
            if (body.goSlot.HasChildren(slotIndex))
            {
                int childCount = body.goSlot.CountChildren(slotIndex);
                for (int j = 0; j < childCount; j++)
                {
                    TBodySkin childSkin = body.goSlot[slotIndex, j];
                    if (childSkin != null)
                    {
                        childSkin.boVisible = true;
                    }
                }
            }
#endif
        }

        private void LogDebug(string message)
        {
            if (_logger != null) _logger.LogDebug(message);
        }

        private void LogWarning(string message)
        {
            if (_logger != null) _logger.LogWarning(message);
        }

        private void LogError(string message)
        {
            if (_logger != null) _logger.LogError(message);
        }
    }
}
