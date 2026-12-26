using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Config
{
    [XmlType("MenuInfo")]
    public class ShortcutEntry
    {
        public string name;
        public string label;
        public string[] voice;
        public string key;
        public bool shift;
        public bool ctrl;
        public bool alt;
        public string sceneRegex;
        public string sceneId;

        public ShortcutEntry()
        {
        }

        public ShortcutEntry(
            string name,
            string label,
            string[] voice,
            string key,
            bool shift,
            bool ctrl,
            bool alt,
            string sceneRegex,
            string sceneId)
        {
            this.name = name;
            this.label = label;
            this.voice = voice;
            this.key = key;
            this.shift = shift;
            this.ctrl = ctrl;
            this.alt = alt;
            this.sceneRegex = sceneRegex;
            this.sceneId = sceneId;
        }
    }

    [XmlRoot("ShortcutsConfig")]
    public class ShortcutsConfigData
    {
        public List<ShortcutEntry> shortcuts = new List<ShortcutEntry>();

        public ShortcutsConfigData()
        {
        }

        public void InitDefault()
        {
            shortcuts = new List<ShortcutEntry>
            {
                new ShortcutEntry("PropMyItem", "PropMyItem", null, "I", true, false, false, null, null),
                new ShortcutEntry("ModsSlider", "ModsSlider", null, "F5", false, false, false, "^SceneEdit$", null),
                new ShortcutEntry("YotogiSlider", "YotogiSlider", null, "F5", false, false, false, "^SceneYotogi$", null),
                new ShortcutEntry("Pause", "Pause", new string[] { "ポーズ", "停止" }, "Enter", false, false, false, "^(SceneDance_|SceneVR)", null),
            };
        }

        public void Normalize()
        {
            if (shortcuts == null)
            {
                shortcuts = new List<ShortcutEntry>();
            }

            for (int i = shortcuts.Count - 1; i >= 0; i--)
            {
                ShortcutEntry entry = shortcuts[i];
                if (entry == null)
                {
                    shortcuts.RemoveAt(i);
                    continue;
                }

                if (entry.sceneId != null)
                {
                    entry.sceneId = entry.sceneId.Trim().TrimStart('^').TrimEnd('$');
                    if (entry.sceneId.Length == 0) entry.sceneId = null;
                }
            }
        }
    }

    public class YotogiVoiceInfo
    {
        public string command;
        public string[] alias;
        public string skill;

        public YotogiVoiceInfo()
        {
        }

        public YotogiVoiceInfo(string command, string[] alias, string skill)
        {
            this.command = command;
            this.alias = alias;
            this.skill = skill;
        }
    }

    public class ConfigInfo
    {
        public string name;
        public string value;
        public string[] voice;

        public ConfigInfo()
        {
        }

        public ConfigInfo(string name, string value, string[] voice)
        {
            this.name = name;
            this.value = value;
            this.voice = voice;
        }
    }

    public class PropVoiceInfo
    {
        public string[] voice;
        public PropInfo[] props;
        public MaskInfo[] masks;

        public PropVoiceInfo()
        {
        }

        public PropVoiceInfo(string[] voice, PropInfo[] props, MaskInfo[] masks)
        {
            this.voice = voice;
            this.props = props;
            this.masks = masks;
        }
    }

    public class PropInfo
    {
        public string mpn;
        public string filename;
        public bool temp = true;

        public PropInfo()
        {
        }

        public PropInfo(string mpn, string filename, bool temp)
        {
            this.mpn = mpn;
            this.filename = filename;
            this.temp = temp;
        }
    }

    public class MaskInfo
    {
        public string slot;
        public string visible;

        public MaskInfo()
        {
        }

        public MaskInfo(string slot, string visible)
        {
            this.slot = slot;
            this.visible = visible;
        }
    }

    public class ShapeKeyInfo
    {
        public string shapeKey;
        public float value;
        public string[] voice;
        public string slot = "";

        public ShapeKeyInfo()
        {
        }

        public ShapeKeyInfo(string shapeKey, float value, string[] voice, string slot = "")
        {
            this.shapeKey = shapeKey;
            this.value = value;
            this.voice = voice;
            this.slot = slot ?? "";
        }
    }

    public class ShapeKeyAnimationInfo
    {
        public string shapeKey;
        public float min;
        public float max;
        public float speed;
        public string[] startVoice;
        public string[] stopVoice;
        public string slot = "";
        public string stopBehavior = "HoldCurrent";

        public ShapeKeyAnimationInfo()
        {
        }

        public ShapeKeyAnimationInfo(
            string shapeKey,
            float min,
            float max,
            float speed,
            string[] startVoice,
            string[] stopVoice,
            string slot = "",
            string stopBehavior = "HoldCurrent")
        {
            this.shapeKey = shapeKey;
            this.min = min;
            this.max = max;
            this.speed = speed;
            this.startVoice = startVoice;
            this.stopVoice = stopVoice;
            this.slot = slot ?? "";
            this.stopBehavior = CompatHelpers.IsNullOrWhiteSpace(stopBehavior) ? "HoldCurrent" : stopBehavior;
        }
    }

    [XmlRoot("VoiceConfig")]
    public class VoiceConfigData
    {
        public VoiceConfigData()
        {
        }

        // System / ADV
        public string[] autoModeOn = { "オート開始", "オートオン", "オートモード" };
        public string[] autoModeOff = { "オート終了", "オートオフ" };
        public string[] playVoice = { "ボイス再生" };
        public string[] playVoiceBefore = { "前のボイス" };
        public string[] yotogiParamMind = { "夜伽回復" };

        // Plugin self-config voice commands
        public ConfigInfo[] config =
        {
            new ConfigInfo("vymEyeFaceLinkType", "-1", new string[] { "目線全員" }),
            new ConfigInfo("vymEyeFaceLinkType", "0", new string[] { "目線個別" }),

            new ConfigInfo("vymUndressLinkType", "-1", new string[] { "脱衣全員" }),
            new ConfigInfo("vymUndressLinkType", "0", new string[] { "脱衣個別" }),

            new ConfigInfo("vymVibeLinkType", "0", new string[] { "バイブ個別" }),
            new ConfigInfo("vymVibeLinkType", "1", new string[] { "バイブリンク" }),
            new ConfigInfo("vymVibeLinkType", "2", new string[] { "バイブ同時" }),

            new ConfigInfo("vymFaceLinkType", "0", new string[] { "表情個別" }),
            new ConfigInfo("vymFaceLinkType", "1", new string[] { "表情リンク" }),
            new ConfigInfo("vymFaceLinkType", "2", new string[] { "表情同時" }),

            new ConfigInfo("vymMotionLinkType", "0", new string[] { "モーション個別" }),
            new ConfigInfo("vymMotionLinkType", "1", new string[] { "モーションリンク" }),
            new ConfigInfo("vymMotionLinkType", "2", new string[] { "モーション同時" }),
        };

        // Eye & Head Direction
        public string[] eyeToCam = { "こっち見て", "こっちを見て", "目を見て", "目を向けて" };
        public string[] eyeToFront = { "あっち見て", "前見て", "前を見て" };
        public string[] eyeSorashi = { "目をそらして", "そっぽ見て" };
        public string[] headToCam = { "こっち向いて", "こっちを向いて", "顔を見せて", "顔を向けて" };
        public string[] headToFront = { "あっち向いて", "前向いて", "前を向いて" };
        public string[] headSorashi = { "顔をそらして", "そっぽ向いて" };

        // Standard Clothing & Accessories
        public string[] dressAll = { "服着て", "服を着て", "服を着せる" };
        public string[] undressAll = { "全部脱いで", "全部脱がす", "裸になって" };
        public string[] undressWear = { "服脱いで", "服を脱いで", "服を脱がす", "下着になって" };
        public string[] dressTop = { "上着着て", "上着着せる" };
        public string[] undressTop = { "上着脱いで", "上脱いで", "上着脱がす" };
        public string[] dressBottom = { "下履いて", "スカート履いて" };
        public string[] undressBottom = { "下脱いで", "スカート脱いで" };
        public string[] dressMizugi = { "水着着て" };
        public string[] undressMizugi = { "水着脱いで" };
        public string[] dressUnderWear = { "下着つけて", "下着をつけて", "下着着て", "下着を着て", "下着を着せる" };
        public string[] undressUnderWear = { "下着脱いで", "下着を脱いで", "下着を脱がす" };
        public string[] dressBra = { "ブラつけて", "ブラを着て", "ブラつける", "ブラをつける" };
        public string[] undressBra = { "ブラ外して", "ブラ脱いで", "ブラ外す", "ブラを外す" };
        public string[] dressPants = { "パンツ履いて", "パンツを履いて", "パンツ履かせる", "パンツを履かせる" };
        public string[] undressPants = { "パンツ脱いで", "パンツを脱いで", "パンツ脱がす", "パンツを脱がす" };
        public string[] dressStkg = { "靴下履いて", "靴下履かせる" };
        public string[] undressStkg = { "靴下脱いで", "靴下を脱がす" };
        public string[] dressShoes = { "靴履いて", "靴を履いて", "靴を履かせる" };
        public string[] undressShoes = { "靴脱いで", "靴を脱いで", "靴を脱がす" };
        public string[] dressAcc = { "アクセつけて" };
        public string[] undressAcc = { "アクセ外して" };

        // Half-Undress / Shift / Mekure / Porori
        public string[] modoshiPants = { "パンツ戻す" };
        public string[] zurashiPants = { "パンツずらす" };
        public string[] mekureFront = { "めくれ前", "前めくる" };
        public string[] mekureBack = { "めくれ後ろ", "後ろめくる" };
        public string[] mekureReset = { "めくれ戻す" };
        public string[] pororiTop = { "ポロリ", "はだける" };
        public string[] pororiTopReset = { "ポロリ戻す", "はだけ戻す" };
        public string[] pororiBottom = { "ずり下げ" };
        public string[] pororiBottomReset = { "ずり上げ" };

        // Man (COM3D2 + COM3D2.5 unconditionally in XML schema for cross-version config sharing)
        public string[] manShowChinko = { "竿表示" };
        public string[] manHideChinko = { "竿非表示" };
        public string[] manDressAll = { "服を着る", "男着衣" };
        public string[] manUndressAll = { "全裸になる", "男全裸" };
        public string[] manUndressWear = { "服を脱ぐ", "男脱衣" };
        public string[] manDressPants = { "パンツ履く" };
        public string[] manUndressPants = { "パンツ脱ぐ" };
        public string[] manDressShoes = { "靴を履く" };
        public string[] manUndressShoes = { "靴を脱ぐ" };

        // Individual Accessory Slots (fixed Ashi English phrases: "dress Acc Ashi" / "undress Acc Ashi")
        public string[] dressAccXXX = { "dress Acc XXX", "穿上阴蒂", "戴上阴蒂", "穿阴蒂", "穿上阴蒂配饰", "戴上阴蒂配饰", "穿阴蒂配饰" };
        public string[] undressAccXXX = { "undress Acc XXX", "脱下阴蒂", "脱掉阴蒂", "脱阴蒂", "脱下阴蒂配饰", "脱掉阴蒂配饰", "脱阴蒂配饰" };
        public string[] dressAccShippo = { "dress Acc Shippo", "穿上尾巴", "戴上尾巴", "穿尾巴" };
        public string[] undressAccShippo = { "undress Acc Shippo", "脱下尾巴", "脱掉尾巴", "脱尾巴" };
        public string[] dressAccVag = { "dress Acc Vag", "穿上小穴", "戴上小穴", "穿小穴", "穿上小穴配饰", "戴上小穴配饰", "穿小穴配饰" };
        public string[] undressAccVag = { "undress Acc Vag", "脱下小穴", "脱掉小穴", "脱小穴", "脱下小穴配饰", "脱掉小穴配饰", "脱小穴配饰" };
        public string[] dressAccAnl = { "dress Acc Anl", "穿上屁眼", "戴上屁眼", "穿屁眼", "穿上屁眼配饰", "戴上屁眼配饰", "穿屁眼配饰" };
        public string[] undressAccAnl = { "undress Acc Anl", "脱下屁眼", "脱掉屁眼", "脱屁眼", "脱下屁眼配饰", "脱掉屁眼配饰", "脱屁眼配饰" };
        public string[] dressAccSenaka = { "dress Acc Senaka", "穿上背部", "戴上背部", "穿背部", "穿上背部配饰", "戴上背部配饰", "穿背部配饰" };
        public string[] undressAccSenaka = { "undress Acc Senaka", "脱下背部", "脱掉背部", "脱背部", "脱下背部配饰", "脱掉背部配饰", "脱背部配饰" };
        public string[] dressAccHeso = { "dress Acc Heso", "穿上肚脐", "戴上肚脐", "穿肚脐", "穿上肚脐配饰", "戴上肚脐配饰", "穿肚脐配饰" };
        public string[] undressAccHeso = { "undress Acc Heso", "脱下肚脐", "脱掉肚脐", "脱肚脐", "脱下肚脐配饰", "脱掉肚脐配饰", "脱肚脐配饰" };
        public string[] dressAccHana = { "dress Acc Hana", "穿上鼻子", "戴上鼻子", "穿鼻子", "穿上鼻子配饰", "戴上鼻子配饰", "穿鼻子配饰" };
        public string[] undressAccHana = { "undress Acc Hana", "脱下鼻子", "脱掉鼻子", "脱鼻子", "脱下鼻子配饰", "脱掉鼻子配饰", "脱鼻子配饰" };
        public string[] dressAccAshi = { "dress Acc Ashi", "穿上脚踝", "戴上脚踝", "穿脚踝", "穿上脚踝配饰", "戴上脚踝配饰", "穿脚踝配饰" };
        public string[] undressAccAshi = { "undress Acc Ashi", "脱下脚踝", "脱掉脚踝", "脱脚踝", "脱下脚踝配饰", "脱掉脚踝配饰", "脱脚踝配饰" };

        // Dynamic lists
        public List<PropVoiceInfo> propVoiceList = new List<PropVoiceInfo>();
        public List<YotogiVoiceInfo> yotogiVoiceList = new List<YotogiVoiceInfo>();
        public List<ShapeKeyInfo> shapeKeyList = new List<ShapeKeyInfo>();
        public List<ShapeKeyAnimationInfo> shapeKeyAnimationList = new List<ShapeKeyAnimationInfo>();

        private void AddYotogi(string command, string[] keywords)
        {
            AddYotogi(command, keywords, null);
        }

        private void AddYotogi(string command, string[] keywords, string skill)
        {
            yotogiVoiceList.Add(new YotogiVoiceInfo(command, keywords, skill));
        }

        public List<string> Normalize()
        {
            List<string> warnings = new List<string>();

            if (autoModeOn == null) autoModeOn = new string[0];
            if (autoModeOff == null) autoModeOff = new string[0];
            if (playVoice == null) playVoice = new string[0];
            if (playVoiceBefore == null) playVoiceBefore = new string[0];
            if (yotogiParamMind == null) yotogiParamMind = new string[0];
            if (config == null) config = new ConfigInfo[0];

            if (eyeToCam == null) eyeToCam = new string[0];
            if (eyeToFront == null) eyeToFront = new string[0];
            if (eyeSorashi == null) eyeSorashi = new string[0];
            if (headToCam == null) headToCam = new string[0];
            if (headToFront == null) headToFront = new string[0];
            if (headSorashi == null) headSorashi = new string[0];

            if (dressAll == null) dressAll = new string[0];
            if (undressAll == null) undressAll = new string[0];
            if (undressWear == null) undressWear = new string[0];
            if (dressTop == null) dressTop = new string[0];
            if (undressTop == null) undressTop = new string[0];
            if (dressBottom == null) dressBottom = new string[0];
            if (undressBottom == null) undressBottom = new string[0];
            if (dressMizugi == null) dressMizugi = new string[0];
            if (undressMizugi == null) undressMizugi = new string[0];
            if (dressUnderWear == null) dressUnderWear = new string[0];
            if (undressUnderWear == null) undressUnderWear = new string[0];
            if (dressBra == null) dressBra = new string[0];
            if (undressBra == null) undressBra = new string[0];
            if (dressPants == null) dressPants = new string[0];
            if (undressPants == null) undressPants = new string[0];
            if (dressStkg == null) dressStkg = new string[0];
            if (undressStkg == null) undressStkg = new string[0];
            if (dressShoes == null) dressShoes = new string[0];
            if (undressShoes == null) undressShoes = new string[0];
            if (dressAcc == null) dressAcc = new string[0];
            if (undressAcc == null) undressAcc = new string[0];

            if (modoshiPants == null) modoshiPants = new string[0];
            if (zurashiPants == null) zurashiPants = new string[0];
            if (mekureFront == null) mekureFront = new string[0];
            if (mekureBack == null) mekureBack = new string[0];
            if (mekureReset == null) mekureReset = new string[0];
            if (pororiTop == null) pororiTop = new string[0];
            if (pororiTopReset == null) pororiTopReset = new string[0];
            if (pororiBottom == null) pororiBottom = new string[0];
            if (pororiBottomReset == null) pororiBottomReset = new string[0];

            if (manShowChinko == null) manShowChinko = new string[0];
            if (manHideChinko == null) manHideChinko = new string[0];
            if (manDressAll == null) manDressAll = new string[0];
            if (manUndressAll == null) manUndressAll = new string[0];
            if (manUndressWear == null) manUndressWear = new string[0];
            if (manDressPants == null) manDressPants = new string[0];
            if (manUndressPants == null) manUndressPants = new string[0];
            if (manDressShoes == null) manDressShoes = new string[0];
            if (manUndressShoes == null) manUndressShoes = new string[0];

            if (dressAccXXX == null) dressAccXXX = new string[0];
            if (undressAccXXX == null) undressAccXXX = new string[0];
            if (dressAccShippo == null) dressAccShippo = new string[0];
            if (undressAccShippo == null) undressAccShippo = new string[0];
            if (dressAccVag == null) dressAccVag = new string[0];
            if (undressAccVag == null) undressAccVag = new string[0];
            if (dressAccAnl == null) dressAccAnl = new string[0];
            if (undressAccAnl == null) undressAccAnl = new string[0];
            if (dressAccSenaka == null) dressAccSenaka = new string[0];
            if (undressAccSenaka == null) undressAccSenaka = new string[0];
            if (dressAccHeso == null) dressAccHeso = new string[0];
            if (undressAccHeso == null) undressAccHeso = new string[0];
            if (dressAccHana == null) dressAccHana = new string[0];
            if (undressAccHana == null) undressAccHana = new string[0];
            if (dressAccAshi == null) dressAccAshi = new string[0];
            if (undressAccAshi == null) undressAccAshi = new string[0];

            if (propVoiceList == null) propVoiceList = new List<PropVoiceInfo>();
            if (yotogiVoiceList == null) yotogiVoiceList = new List<YotogiVoiceInfo>();
            if (shapeKeyList == null) shapeKeyList = new List<ShapeKeyInfo>();
            if (shapeKeyAnimationList == null) shapeKeyAnimationList = new List<ShapeKeyAnimationInfo>();

            // Fix legacy "glope" typo on PropVoiceInfo masks
            for (int i = 0; i < propVoiceList.Count; i++)
            {
                PropVoiceInfo info = propVoiceList[i];
                if (info == null || info.masks == null) continue;
                for (int j = 0; j < info.masks.Length; j++)
                {
                    MaskInfo mask = info.masks[j];
                    if (mask != null && string.Equals(mask.slot, "glope", StringComparison.OrdinalIgnoreCase))
                    {
                        mask.slot = "glove";
                        warnings.Add("Auto-fixed legacy slot typo \"glope\" -> \"glove\" in propVoiceList[" + i + "].");
                    }
                }
            }

            // Normalize optional ShapeKey fields
            for (int i = 0; i < shapeKeyList.Count; i++)
            {
                ShapeKeyInfo sk = shapeKeyList[i];
                if (sk == null) continue;
                if (sk.slot == null) sk.slot = "";
                if (sk.voice == null) sk.voice = new string[0];
            }

            for (int i = 0; i < shapeKeyAnimationList.Count; i++)
            {
                ShapeKeyAnimationInfo anim = shapeKeyAnimationList[i];
                if (anim == null) continue;
                if (anim.slot == null) anim.slot = "";
                if (CompatHelpers.IsNullOrWhiteSpace(anim.stopBehavior)) anim.stopBehavior = "HoldCurrent";
                if (anim.startVoice == null) anim.startVoice = new string[0];
                if (anim.stopVoice == null) anim.stopVoice = new string[0];
            }

            return warnings;
        }

        public void InitDefault()
        {
            propVoiceList = new List<PropVoiceInfo>
            {
                new PropVoiceInfo(new string[] { "ブラ表示" }, null,
                    new MaskInfo[] { new MaskInfo("bra", "force") }),
                new PropVoiceInfo(new string[] { "手袋つける" }, null,
                    new MaskInfo[] { new MaskInfo("glove", "true") }),
                new PropVoiceInfo(new string[] { "手袋外す" }, null,
                    new MaskInfo[] { new MaskInfo("glove", "false") }),

                new PropVoiceInfo(new string[] { "バイブ入れる" },
                    new PropInfo[] { new PropInfo("accvag", "accVag_VibePink_I_.menu", true) },
                    new MaskInfo[] { new MaskInfo("accVag", "true") }),
                new PropVoiceInfo(new string[] { "バイブ抜く", "バイブ外す" },
                    new PropInfo[] { new PropInfo("accvag", null, true) },
                    new MaskInfo[] { new MaskInfo("accVag", "false") }),

                new PropVoiceInfo(new string[] { "ハート目" },
                    new PropInfo[]
                    {
                        new PropInfo("eye_hi", "_i_skinhi_nky003.menu", true),
                        new PropInfo("eye_hi_r", "_i_skinhi_nky003.menu", true)
                    }, null),
                new PropVoiceInfo(new string[] { "ハイライト無し" },
                    new PropInfo[]
                    {
                        new PropInfo("eye_hi", "_i_skinhi002.menu", true),
                        new PropInfo("eye_hi_r", "_i_skinhi002.menu", true)
                    }, null),
                new PropVoiceInfo(new string[] { "ハイライト戻す" },
                    new PropInfo[]
                    {
                        new PropInfo("eye_hi", null, true),
                        new PropInfo("eye_hi_r", null, true)
                    }, null),

                new PropVoiceInfo(new string[] { "リップ無し" },
                    new PropInfo[] { new PropInfo("lip", "_i_lip_del.menu", true) }, null),
                new PropVoiceInfo(new string[] { "リップ戻す" },
                    new PropInfo[] { new PropInfo("lip", null, true) }, null),
            };

            shapeKeyList = new List<ShapeKeyInfo>
            {
                new ShapeKeyInfo("tits_nipple_kupa", 1f, new string[] { "maximal nipple kupa" }),
                new ShapeKeyInfo("tits_nipple_kupa", 0f, new string[] { "minimal nipple kupa" }),
            };

            shapeKeyAnimationList = new List<ShapeKeyAnimationInfo>
            {
                new ShapeKeyAnimationInfo(
                    "tits_nipple_kupa",
                    0f,
                    1f,
                    0.5f,
                    new string[] { "start nipple kupa animate" },
                    new string[] { "stop nipple kupa animate" }),
            };

            yotogiVoiceList = new List<YotogiVoiceInfo>();
            InitDefaultYotogiAliases();
        }

        private void InitDefaultYotogiAliases()
        {
            //夜伽コマンド
            //汎用コマンドより優先するもの
            AddYotogi("動いてもらう", new string[] { "動いて" });

            //複数スキル
            AddYotogi("責める", new string[] { "奉仕して", "洗って", "こすって" }, "マットプレイ");
            AddYotogi("責める", new string[] { "すまたして", "あそこでこすって", "こすりつけて" }, "素股");
            AddYotogi("責める", new string[] { "舐める", "舐めるよ", "舐めて", "しゃぶって" }, "シックスナイン");
            AddYotogi("責める", new string[] { "イラマする", "つっこむ" }, "イラマチオ");
            AddYotogi("責める", new string[] { "責めて", "さわって", "いじって" }, "百合愛撫");
            AddYotogi("責める", new string[] { "舐めて", "舐めあって" }, "百合クンニ");
            AddYotogi("責める", new string[] { "責めて", "バイブ入れて" }, "(百合バイブ|百合双頭バイブ)");
            AddYotogi("責める", new string[] { "責めて", "貝合わせして", "あそこ合わせて" }, "百合貝合わせ");
            AddYotogi("責める", new string[] { "責めて", "バイブ入れる", "バイブ入れるよ" }, "バイブ責め");
            AddYotogi("責める", new string[] { "顔に乗って", "押し付けて" }, "顔面騎乗位");
            AddYotogi("責める", new string[] { "責めて", "入れる", "入れて", "動いて" }, "騎乗位");
            AddYotogi("責める", new string[] { "入れる", "入れて", "入れるよ", "動くよ" },
                "(セックス|アナル|正常位|後背位|座位|立位|測位|駅弁|寝バック|性交)");
            AddYotogi("責める", new string[] { "さわる", "さわるよ", "いじる", "いじるよ" }, "愛撫");
            AddYotogi("責める", new string[] { "入れる", "入れて", "入れるよ" });
            AddYotogi("強く責める", new string[] { "強くして", "もっとこすって" }, "マットプレイ");
            AddYotogi("強く責める", new string[] { "強くして", "もっと舐めて" }, "百合クンニ");
            AddYotogi("強く責める", new string[] { "強くして", "もっと責めて" }, "百合");
            AddYotogi("強く責める", new string[] { "強くして", "もっと動いて" }, "騎乗位");
            AddYotogi("強く責める", new string[] { "強くする", "強くするよ" });
            AddYotogi("止める", new string[] { "やめて", "止まって", "抜いて" }, "騎乗位");
            AddYotogi("止める", new string[] { "やめる", "やめるよ", "抜く", "抜くよ", "止まって" },
                "(セックス|アナル|正常位|後背位|座位|立位|測位|駅弁|寝バック|性交)");
            AddYotogi("止める", new string[] { "やめる", "やめるよ", "やめて" });
            AddYotogi("奉仕させる", new string[] { "奉仕して", "尻舐めして", "お尻舐めて", "アナル舐めて" }, "尻舐め");
            AddYotogi("奉仕させる", new string[] { "奉仕して", "パイズリして", "挟んで", "胸で挟んで" }, "パイズリ");
            AddYotogi("奉仕させる", new string[] { "奉仕して", "手コキして", "手でして", "しごいて" }, "手コキ");
            AddYotogi("奉仕させる", new string[] { "奉仕して", "ご奉仕して" });
            AddYotogi("奉仕して頂く", new string[] { "奉仕して", "奉仕してください", "挟んでください" }, "パイズリ");
            AddYotogi("奉仕して頂く", new string[] { "奉仕して", "奉仕してください", "しごいてください" }, "手コキ");
            AddYotogi("奉仕して頂く", new string[] { "奉仕して", "奉仕してください", "足でしてください" }, "足コキ");
            AddYotogi("奉仕して頂く", new string[] { "奉仕して", "奉仕してください", "お尻にしてください" }, "アナル");
            AddYotogi("奉仕して頂く", new string[] { "奉仕して", "奉仕してください" });
            AddYotogi("胸を揉みながら", new string[] { "胸を揉んで", "胸揉んで", "おっぱい揉んで" }, "百合");
            AddYotogi("胸を揉みながら", new string[] { "胸を揉む", "胸揉むよ", "おっぱい揉む", "おっぱい揉むよ" });

            //発情
            AddYotogi("発情させる", new string[] { "発情して", "アヘって", "イきまくって" });
            AddYotogi("オホらせる", new string[] { "おほって" });
            AddYotogi("ラブバイブで発情させる", new string[] { "発情させる", "発情して", "アヘって", "バイブで発情して" });
            AddYotogi("覚醒させる", new string[] { "覚醒して", "覚醒してください" });
            //開始・停止
            AddYotogi("責めさせる", new string[] { "責めて", "責めるよ", "入れる", "入れるよ", "入れて" });
            AddYotogi("責めさせる_A", new string[] { "責めさせる", "責めて" });
            AddYotogi("責めさせる_B", new string[] { "責めさせる", "責めて" });
            AddYotogi("責めさせる_C", new string[] { "責めさせる", "責めて" });
            AddYotogi("責めて頂く", new string[] { "責めてください" });
            AddYotogi("責めさせて頂く", new string[] { "責めさせてください", "責めます" });
            AddYotogi("責める_A", new string[] { "責める", "責めるよ" });
            AddYotogi("責める_B", new string[] { "責める", "責めるよ" });
            AddYotogi("責める_C", new string[] { "責める", "責めるよ" });
            AddYotogi("止めさせて頂く", new string[] { "やめさせていただきます", "やめさせてください", "やめます" });
            AddYotogi("止めさせる", new string[] { "やめさせる", "やめて", "やめる", "やめるよ" });
            AddYotogi("止めてもらう", new string[] { "やめてもらう", "やめてください" });
            AddYotogi("止めて頂く", new string[] { "やめてもらう", "やめてください" });
            AddYotogi("止めて貰う", new string[] { "やめてもらう", "やめて" });
            AddYotogi("やめる", new string[] { "やめて" });
            AddYotogi("奉仕させて頂く", new string[] { "奉仕させてください", "ご奉仕します" });
            AddYotogi("奉仕してもらう", new string[] { "奉仕して", "ご奉仕して" });
            AddYotogi("奉仕セックスさせる", new string[] { "奉仕して", "ご奉仕して", "ご奉仕セックスして" });
            AddYotogi("奉仕を任せる", new string[] { "おまかせする" });
            AddYotogi("強く責めさせて頂く", new string[] { "強く責めます", "強くします" });
            AddYotogi("強く責めさせる", new string[] { "強く責めて", "強くして", "強くするよ" });
            AddYotogi("強く責めて頂く", new string[] { "強く責めてください", "強くしてください" });
            AddYotogi("強く責める_A", new string[] { "強く責める", "強くする", "強くするよ" });
            AddYotogi("激しくメイドを求める", new string[] { "激しく求める", "もっと求める", "もっとする" });
            AddYotogi("激しく責める", new string[] { "激しくする", "激しくするよ", "激しくして" });
            AddYotogi("激しく責める_A", new string[] { "激しく責める", "激しくする", "激しくするよ" });
            AddYotogi("激しく犯す", new string[] { "激しくする" });
            AddYotogi("激しく奉仕させる", new string[] { "激しくして", "強くして" });
            AddYotogi("激しく舐める", new string[] { "激しく舐めるよ" });
            AddYotogi("丁寧にオナホでシゴいて頂く", new string[] { "オナホでシゴいてください", "シゴいてください" });
            AddYotogi("丁寧に愛撫する", new string[] { "丁寧にする", "丁寧にするよ", "丁寧にさわる" });
            AddYotogi("丁寧に手で奉仕させる", new string[] { "丁寧に奉仕して", "丁寧にして", "手で奉仕して" });
            AddYotogi("丁寧に責めさせる", new string[] { "丁寧に責めて", "丁寧にして" });
            AddYotogi("丁寧に責めさせる_A", new string[] { "丁寧に責めて", "丁寧にして" });
            AddYotogi("丁寧に責めさせる_B", new string[] { "丁寧に責めて", "丁寧にして" });
            AddYotogi("丁寧に責めさせる_C", new string[] { "丁寧に責めて", "丁寧にして" });
            AddYotogi("丁寧に責める", new string[] { "丁寧にして", "じっくり責めて" });
            AddYotogi("丁寧に素股させる", new string[] { "丁寧にすまたして", "じっくりすまたして" });
            AddYotogi("丁寧に掃除させてもらう", new string[] { "お掃除させて", "お掃除するよ", "綺麗にするよ" });
            AddYotogi("丁寧に掃除させて頂く", new string[] { "お掃除させていただきます", "綺麗にさせていただきます" });
            AddYotogi("丁寧に足で奉仕して頂く", new string[] { "丁寧に足で奉仕してください", "丁寧に足でしてください", "丁寧に奉仕してください" });
            AddYotogi("丁寧に奉仕させて頂く", new string[] { "丁寧に奉仕させてください", "丁寧に奉仕します" });
            AddYotogi("丁寧に奉仕させる", new string[] { "丁寧に奉仕して", "丁寧にして" });
            AddYotogi("丁寧に奉仕して頂く", new string[] { "丁寧に奉仕してください", "丁寧に奉仕します", "丁寧にしてください" });
            AddYotogi("丁寧に咥えさせる", new string[] { "丁寧に咥えて", "丁寧にしゃぶって", "じっくり咥えて", "じっくりしゃぶって" });
            AddYotogi("丁寧に舐めさせてもらう", new string[] { "丁寧に舐めさせて", "丁寧に舐めるよ", "じっくり舐めて" });
            AddYotogi("丁寧に舐めさせて頂く", new string[] { "丁寧に舐めさせてください", "丁寧に舐めます", "じっくり舐めます" });
            AddYotogi("丁寧に舐める", new string[] { "丁寧に舐めるよ", "じっくり舐める", "じっくり舐めるよ" });
            //行為
            AddYotogi("咥えさせる", new string[] { "咥えて", "しゃぶって", "お口でして" });
            AddYotogi("咥えて頂く", new string[] { "咥えてください", "しゃぶってください" });
            AddYotogi("フェラしながら", new string[] { "フェラして", "しゃぶって" });
            AddYotogi("口を責める", new string[] { "口にするよ", "口に入れるよ" });
            AddYotogi("キスおねだり", new string[] { "キスおねだりして", "キスして欲しい？" });
            AddYotogi("キスさせながら", new string[] { "キスして" });
            AddYotogi("キスさせる", new string[] { "キスして" });
            AddYotogi("キスして頂きながら", new string[] { "キスしてください" });
            AddYotogi("キスして頂く", new string[] { "キスしてください" });
            AddYotogi("キスしながら", new string[] { "キスする", "キスするよ", "キスして" });
            AddYotogi("キスする", new string[] { "キスする", "キスするよ", "キスして" });
            AddYotogi("キスだけでもさせてやる", new string[] { "キスさせてやる" });
            AddYotogi("キスでイカせる", new string[] { "キスでイって" });
            AddYotogi("キスでイかせる", new string[] { "キスでイって" });
            AddYotogi("キスで興奮を煽る", new string[] { "キスで興奮して" });
            AddYotogi("キスをさせる", new string[] { "キスして" });
            AddYotogi("キスをしてビッチにする", new string[] { "キスをする", "キスする", "キスでビッチになって" });
            AddYotogi("キスをして気持ちを確かめ合う", new string[] { "キスしよう", "気持ちを確かめ合おう" });
            AddYotogi("キスをして緊張を解す", new string[] { "リラックスして" });
            AddYotogi("キスをして夢中にさせる", new string[] { "キスで夢中にさせる", "キスする", "夢中にさせる" });
            AddYotogi("キスをして様子を見る", new string[] { "キスで様子を見る", "キスする", "様子を見る" });
            AddYotogi("キスをしながら", new string[] { "キスする", "キスするよ", "キスして" });
            AddYotogi("キスをする", new string[] { "キスする", "キスするよ", "キスして" });
            AddYotogi("ディープキス", new string[] { "ベロチュー", "ベロチューする", "ベロチューするよ", "ベロチューして" });
            AddYotogi("ディープキスをして頂く", new string[] { "ディープキスしてください", "ベロチューしてください" });
            AddYotogi("ディープキスをする", new string[] { "ディープキスして", "ディープキスするよ", "ベロチューする", "ベロチューするよ", "ベロチューして" });
            AddYotogi("胸を揉みながらイチャイチャする", new string[] { "いちゃいちゃする", "いちゃいちゃしよ" });
            AddYotogi("胸を揉みながらキス", new string[] { "揉みながらキス" });
            AddYotogi("胸を揉みながらキスしながら", new string[] { "揉みながらキス", "揉みながらキスするよ" });
            AddYotogi("胸を揉む", new string[] { "胸を揉む", "胸揉むよ", "おっぱい揉む", "おっぱい揉むよ" });
            AddYotogi("胸揉み", new string[] { "胸を揉む", "胸揉むよ", "おっぱい揉む", "おっぱい揉むよ" });
            AddYotogi("胸を虐める", new string[] { "胸いじめるよ" });
            AddYotogi("胸を見る", new string[] { "胸見せて", "胸を見せて", "おっぱい見せて" });
            AddYotogi("胸を使う", new string[] { "胸を使って", "胸使って", "おっぱい使って" });
            AddYotogi("胸を責め快楽を与える", new string[] { "胸を責める", "胸で気持ちよくなって" });
            AddYotogi("胸を嬲りながら", new string[] { "胸を嬲る", "おっぱいを嬲る", "おっぱい嬲るよ" });
            AddYotogi("胸を揉ませて頂く", new string[] { "胸を揉ませてください", "胸を揉みます" });
            AddYotogi("胸を揉ませながら", new string[] { "胸を揉んで", "おっぱい揉んで" });
            AddYotogi("胸を揉ませながらキス", new string[] { "揉ませながらキス" });
            AddYotogi("胸を揉まれたことを指摘する", new string[] { "揉まれてるよ", "揉まれちゃったね" });
            AddYotogi("胸を揉む＆尻穴を弄る", new string[] { "", "胸と尻を弄る", "胸とアナルを弄る" });
            AddYotogi("胸を揉むのを見せつける", new string[] { "胸を揉む", "見せつける" });
            AddYotogi("胸を揉んでビッチにする", new string[] { "胸を揉む", "ビッチになって" });
            AddYotogi("胸を揉んで気持ち良くさせる", new string[] { "気持ちよくなって", "胸で気持ちよくなって" });
            AddYotogi("胸を揉んで見せつける", new string[] { "胸を揉む", "胸を見せて", "おっぱい見せて" });
            AddYotogi("胸を揉んで自分に夢中にさせる", new string[] { "夢中にさせる", "夢中になって" });
            AddYotogi("胸洗いをさせる", new string[] { "胸洗いして", "胸で洗って", "おっぱいで洗って" });
            AddYotogi("まずは胸に触る", new string[] { "胸に触る", "胸触るよ", "おっぱい触る", "おっぱい触るよ" });
            AddYotogi("尻コキ", new string[] { "尻コキする", "尻でこする" });
            AddYotogi("尻を叩いていただく", new string[] { "尻を叩いてください" });
            AddYotogi("尻を叩かせながら", new string[] { "尻叩いて", "尻を叩いて", "尻を叩かせる" });
            AddYotogi("尻を叩きながら", new string[] { "尻叩く", "尻を叩く", "お尻叩くよ", "叩くよ" });
            AddYotogi("尻を叩く", new string[] { "尻叩く", "尻を叩く", "尻叩いて", "尻を叩かせる" });
            AddYotogi("尻を撫でる", new string[] { "尻撫でる", "お尻撫でるよ" });
            AddYotogi("尻を舐める", new string[] { "尻舐める", "お尻舐めるよ" });
            AddYotogi("尻穴セックス&前穴愛撫", new string[] { "", "尻と前を責める", "尻と前を責める", "前後を責める" });
            AddYotogi("尻穴を責めさせながら", new string[] { "尻穴責めて", "アナル責めて" });
            AddYotogi("尻穴を責めながら", new string[] { "尻穴責める", "アナル責める", "お尻弄るよ", "アナル弄るよ" });
            AddYotogi("尻穴を責める", new string[] { "尻穴責める", "アナル責める", "お尻弄るよ", "アナル弄るよ" });
            AddYotogi("尻穴を弄りながら", new string[] { "尻穴弄る", "尻穴弄るよ", "お尻弄るよ", "アナル弄るよ" });
            AddYotogi("尻穴を弄る", new string[] { "尻穴弄る", "尻穴弄るよ", "お尻弄るよ", "アナル弄るよ" });
            AddYotogi("尻穴弄り", new string[] { "尻穴弄る", "尻穴弄るよ", "お尻弄るよ", "アナル弄るよ" });
            AddYotogi("尻穴弄りして頂く", new string[] { "尻穴いじってください", "アナルいじってください" });
            AddYotogi("クリトリスでイカせる", new string[] { "クリでイって", "クリトリスでイって" });
            AddYotogi("クリトリスを責めさせながら", new string[] { "クリ責めて", "クリを責めて", "クリ触って" });
            AddYotogi("クリトリスを責めさせる", new string[] { "クリ責めて", "クリを責めて", "クリ触って" });
            AddYotogi("クリトリスを責めながら", new string[] { "クリを責める", "クリ責めるよ", "クリ触るよ" });
            AddYotogi("クリトリスを責める", new string[] { "クリを責める", "クリ責めるよ", "クリ触るよ" });
            AddYotogi("クリトリスを摘み上げる", new string[] { "クリを摘み上げる", "クリを摘まむ", "クリ摘まむよ" });
            AddYotogi("クリトリスを弄りながら", new string[] { "クリトリスを弄る", "クリを弄る", "クリ弄るよ" });
            AddYotogi("くぱぁさせながら", new string[] { "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("くぱぁさせる", new string[] { "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("くぱぁポーズをとらせる", new string[] { "くぱぁポーズして", "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("くぱぁポーズをとる", new string[] { "くぱぁポーズして", "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("くぱぁポーズを取る", new string[] { "くぱぁポーズして", "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("秘部を拡げさせる", new string[] { "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("秘部を拡げる", new string[] { "くぱぁして", "あそこ拡げて", "おまんこ拡げて" });
            AddYotogi("グラインド", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドさせながら", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドさせる", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドしてもらう", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドして見せつける", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドして頂きながら", new string[] { "グラインドしてください", "腰を回してください" });
            AddYotogi("グラインドして頂く", new string[] { "グラインドしてください", "腰を回してください" });
            AddYotogi("グラインドしながら", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドする", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインドで責める", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインド奉仕", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("グラインド奉仕を旦那に見せつける", new string[] { "グラインドして", "腰を回して", "グラインドする", "腰回すよ" });
            AddYotogi("舐めさせてもらう", new string[] { "舐めさせて", "舐めるよ" });
            AddYotogi("舐めさせて頂く", new string[] { "舐めさせていただきます", "舐めます", "舐めるよ" });
            AddYotogi("舐めさせる", new string[] { "舐めて" });
            AddYotogi("舐めしゃぶり奉仕", new string[] { "舐めて奉仕して", "しゃぶって奉仕して" });
            AddYotogi("舐める", new string[] { "舐める", "舐めるよ", "舐めて" });
            AddYotogi("舐めるのを止める", new string[] { "やめる", "やめるよ" });
            AddYotogi("クンニ", new string[] { "クンニする", "クンニするよ", "舐める", "舐めるよ" });
            AddYotogi("クンニする", new string[] { "クンニするよ", "舐める", "舐めるよ" });
            AddYotogi("手コキ", new string[] { "手コキして", "手でして", "手でこすって" });
            AddYotogi("手コキしながら咥える", new string[] { "手コキしながら咥えて", "こすりながらしゃぶって" });
            AddYotogi("手コキでイカせてもらう", new string[] { "手コキでイかせて", "手でイかせて" });
            AddYotogi("手コキでイカせる", new string[] { "手コキでイかせて", "手でイかせて" });
            AddYotogi("手コキで奉仕", new string[] { "手コキして", "手でして", "手でこすって" });
            AddYotogi("手でしてもらう", new string[] { "手コキして", "手でして", "手でこすって" });
            AddYotogi("手でもしてもらう", new string[] { "手でもして", "手コキして", "手でして", "手でこすって" });
            AddYotogi("手で奉仕させる", new string[] { "手コキして", "手でして", "手でこすって" });
            AddYotogi("順手コキ", new string[] { "手コキして", "手でして", "手でこすって" });
            //絶頂
            AddYotogi("イカさせて頂く", new string[] { "イかせてください", "イかせていただきます" });
            AddYotogi("イカせる", new string[] { "イけ", "イって", "イっちゃえ" });
            AddYotogi("イってもらう", new string[] { "イってください", "イって" });
            AddYotogi("イって頂く", new string[] { "イってください", "イって" });
            AddYotogi("絶頂", new string[] { "絶頂して", "イけ", "イって", "イっちゃえ" });
            AddYotogi("絶頂&射精", new string[] { "一緒にイくよ", "一緒にイって" });
            AddYotogi("絶頂させる", new string[] { "絶頂して", "イけ", "イって", "イっちゃえ" });
            AddYotogi("絶頂焦らし", new string[] { "焦らす", "イかせない", "イっちゃダメ" });
            AddYotogi("潮吹き絶頂", new string[] { "潮吹いて", "潮吹いてイって" });
            AddYotogi("連続絶頂", new string[] { "イきまくって", "イきまくれ", "何度もイって", "何度もイかせる" });
            AddYotogi("連続絶頂告白", new string[] { "どうだった？" });
            AddYotogi("射精", new string[] { "射精するよ", "出すよ", "出すぞ", "出るよ" });
            AddYotogi("射精させてもらう", new string[] { "射精させて", "出させて", "イかせて" });
            AddYotogi("射精させて頂く", new string[] { "射精させてください", "出させてください", "イかせてください" });
            AddYotogi("射精させる", new string[] { "射精させて", "出すよ", "出させて" });
            AddYotogi("射精する", new string[] { "射精するよ", "出すよ", "出すぞ", "出るよ" });
            AddYotogi("大量射精", new string[] { "いっぱい出す", "いっぱい出すよ", "いっぱい出るよ" });
            AddYotogi("大量射精する", new string[] { "いっぱい出す", "いっぱい出すよ", "いっぱい出るよ" });
            AddYotogi("中に出させて頂く", new string[] { "中に出させてください", "中に出します" });
            AddYotogi("中出し", new string[] { "中出しする", "中に出す", "中に出すよ" });
            AddYotogi("中出し&口内射精", new string[] { "", "中と口に出す", "同時に出すぞ", "同時に出すよ" });
            AddYotogi("中出し＆絶頂", new string[] { "", "中に出す", "中に出すよ", "中で一緒に", "一緒にイって" });
            AddYotogi("中出しおねだり", new string[] { "おねだりして", "中出しおねだりして", "中に欲しい？" });
            AddYotogi("中出しさせて頂く", new string[] { "中出しさせてください", "中出しします" });
            AddYotogi("中出しさせる", new string[] { "中出しして", "中に出す", "中に出して" });
            AddYotogi("中出しする", new string[] { "中出しするよ", "中に出す", "中に出すよ", "中に出すぞ" });
            AddYotogi("中出し感想", new string[] { "中出しどうだった？" });
            AddYotogi("膣内に注ぎ込む", new string[] { "注ぎ込む", "奥に出すよ", "子宮に注ぐ" });
            AddYotogi("孕ませおねだり", new string[] { "おねだりして", "孕みたい？", "妊娠したい？", "受精したい？", "赤ちゃん欲しい？" });
            AddYotogi("孕ませる", new string[] { "孕んで", "孕め", "妊娠して", "受精して", "赤ちゃん作ろう" });
            AddYotogi("孕ませ連続射精", new string[] { "孕んで", "孕め", "妊娠して", "受精して", "赤ちゃん作ろう" });
            AddYotogi("種付け", new string[] { "孕んで", "孕め", "妊娠して", "受精して", "赤ちゃん作ろう" });
            AddYotogi("種付けする", new string[] { "孕んで", "孕め", "妊娠して", "受精して", "赤ちゃん作ろう" });
            AddYotogi("連続種付け", new string[] { "孕ませる", "孕め", "妊娠しろ", "受精しろ" });
            AddYotogi("尻穴に注ぎ込む", new string[] { "注ぎ込む", "しりに注ぐ", "アナルに注ぐ" });
            AddYotogi("連続尻穴射精", new string[] { "しりに出す", "おしりに出すよ" });
            AddYotogi("顔にかける", new string[] { "顔に出す", "顔にかける", "ぶっかける" });
            AddYotogi("顔にぶっかけ", new string[] { "顔に出す", "顔にかける", "ぶっかける" });
            AddYotogi("顔に掛ける", new string[] { "顔に出す", "顔にかける", "ぶっかける" });
            AddYotogi("顔に出す", new string[] { "顔に出す", "顔にかける", "ぶっかける" });
            AddYotogi("顔に出す２", new string[] { "同時に出す", "同時にかける" });
            AddYotogi("顔射", new string[] { "顔に出す", "顔にかける", "ぶっかける" });
            AddYotogi("顔射&絶頂", new string[] { "", "顔射絶頂", "顔射でイって", "かけられながらイって" });
            AddYotogi("顔射２", new string[] { "そっちの顔に出すよ", "そっちにかけるよ" });
            AddYotogi("顔射させて頂く", new string[] { "顔射させてください", "顔射します", "顔に出させてください" });
            AddYotogi("顔射させる", new string[] { "顔に出す", "顔に出して", "ぶっかける", "ぶっかけて" });
            AddYotogi("顔射する", new string[] { "顔に出す", "顔にかける", "ぶっかける" });
            AddYotogi("ドヘンタイぶっかけ", new string[] { "ぶっかける" });
            AddYotogi("胸にぶっかけ", new string[] { "胸にかける", "胸にかけるよ" });
            AddYotogi("腹にぶっかけ", new string[] { "腹にかける", "腹にかけるよ" });
            AddYotogi("外に出させて頂く", new string[] { "そと出しさせてください", "外に出します", "出させてください" });
            AddYotogi("外出し", new string[] { "", "そと出し", "外に出す", "外に出すよ", "ぶっかける" });
            AddYotogi("外出し&顔射", new string[] { "", "同時にかける", "同時にかけるぞ", "同時にかけるよ", "ぶっかける" });
            AddYotogi("外出し＆絶頂", new string[] { "", "そと出し", "外に出す", "外に出すよ", "ぶっかける" });
            AddYotogi("外出しさせて頂く", new string[] { "", "そと出しさせて頂く", "外に出します", "出させてください" });
            AddYotogi("外出しさせる", new string[] { "", "そと出しさせる", "そと出しして", "外に出して", "ぶっかけて" });
            AddYotogi("外出しする", new string[] { "", "そと出しする", "外に出す", "外に出すよ", "ぶっかける" });
            AddYotogi("口に出す", new string[] { "口に出すよ" });
            AddYotogi("口に出す２", new string[] { "こっちに出す", "こっちの口に出す", "こっちに出すよ" });
            AddYotogi("口内に射精させて頂く", new string[] { "口に出させてください" });
            AddYotogi("口内射精", new string[] { "口に出す", "口に出すよ" });
            AddYotogi("口内射精&絶頂", new string[] { "", "口でイって", "一緒にイって" });
            AddYotogi("口内射精２", new string[] { "そっちに出す", "そっちの口に出す" });
            AddYotogi("口内射精させる", new string[] { "口に出させる" });
            AddYotogi("口内射精する", new string[] { "口に出す", "口に出すよ" });
            AddYotogi("口内出しおねだり", new string[] { "おねだりして", "口におねだりして" });
            AddYotogi("精液の感想を言わせる", new string[] { "精液おいしい？" });
            AddYotogi("精液を飲み込ませる", new string[] { "精液飲んで", "ごっくんして" });
            AddYotogi("精液飲み", new string[] { "精液飲んで", "ごっくんして" });
            //その他コマンド
            AddYotogi("『……話してほしいな』", new string[] { "", "話してほしいな" });
            AddYotogi("『アナルセックスの感想を聞かせて』", new string[] { "感想を聞かせて", "感想は？", "どうだった？" });
            AddYotogi("『オナホ扱いされる気分はどうか？』", new string[] { "気分はどう？", "オナホの気分は？" });
            AddYotogi("『オレへの気持ちを告白させる』", new string[] { "気持ちを告白して", "告白して" });
            AddYotogi("『お客様にどんな風に触られてる？』", new string[] { "どんな風に触られてる？" });
            AddYotogi("『お客様にどんな奉仕をしたの？』", new string[] { "どんな奉仕をしたの？" });
            AddYotogi("『お客様の前でオナニーしたの？』", new string[] { "オナニーしたの？" });
            AddYotogi("『お客様の前で楽しんでくれた？』", new string[] { "楽しんでくれた？" });
            AddYotogi("『キスするね……』", new string[] { "キスするね" });
            AddYotogi("『ココにチンポを……』", new string[] { "ココにチンポを" });
            AddYotogi("『ご主人様とどっちがいい？』", new string[] { "どっちがいい？" });
            AddYotogi("『セックスの感想を聞かせて』", new string[] { "感想を聞かせて", "感想は？", "どうだった？" });
            AddYotogi("『そっちからおねだりしてよ』", new string[] { "おねだりしてよ" });
            AddYotogi("『ちゃんと中出ししてもらった？』", new string[] { "中出ししてもらった？" });
            AddYotogi("『もう一度聞くけど……俺の方がいいよね？』", new string[] { "俺の方がいいよね？" });
            AddYotogi("『もう慣れてきたよね……？』", new string[] { "もう慣れてきたよね" });
            AddYotogi("『もっと詳細にされた事を告白して』", new string[] { "された事を告白して", "もっと詳細に" });
            AddYotogi("『嘘をつかずに、された事を答えてね』", new string[] { "された事を答えてね", "答えてね" });
            AddYotogi("『何回お客様をイカせたの？』", new string[] { "何回イカせたの？" });
            AddYotogi("『興奮してる、変態なの？』", new string[] { "変態なの？" });
            AddYotogi("『激しくしている所、見せてあげよう』", new string[] { "見せてあげよう" });
            AddYotogi("『今、どんな気持ち？』", new string[] { "どんな気持ち？" });
            AddYotogi("『自分からいっぱい搾り取ったの？』", new string[] { "いっぱい搾り取ったの？" });
            AddYotogi("『自分で動いて気持ち良くしたの？』", new string[] { "動いて気持ち良くしたの？" });
            AddYotogi("『女王様に従います』", new string[] { "従います" });
            AddYotogi("『誰のセックスが一番気持ちいい？』", new string[] { "誰が一番気持ちいい？", "誰がよかった？" });
            AddYotogi("『恥ずかしがらず教えてほしいな』", new string[] { "教えてほしいな" });
            AddYotogi("『中出ししている所を見せつける』", new string[] { "見せつける" });
            AddYotogi("『彼に何をしてあげたの？』", new string[] { "何をしてあげたの？" });
            AddYotogi("『目の前で中出しするね』", new string[] { "中出しするね" });
            AddYotogi("【報告】オナニーさせる", new string[] { "オナニーさせる", "オナニーしたの？", "オナニーして", "オナって" });
            AddYotogi("【報告】キスしながら", new string[] { "キスしながら", "キスしたの？", "キスして" });
            AddYotogi("【報告】くぱぁさせながら", new string[] { "くぱぁさせながら", "くぱぁしたの？", "くぱぁして" });
            AddYotogi("【報告】胸を揉みながら", new string[] { "胸を揉みながら", "胸揉まれたの？", "胸揉むよ", "おっぱい揉むよ" });
            AddYotogi("【報告】自分の胸を揉ませながら", new string[] { "自分の胸を揉ませながら", "自分で揉んだの？", "胸揉んで", "おっぱい揉んで" });
            AddYotogi("【報告】素股させる", new string[] { "すまたさせる", "すまたしたの？", "すまたして" });
            AddYotogi("【報告】放尿した事を報告する", new string[] { "放尿した事を報告する", "おしっこしたの？", "漏らしたの？" });
            AddYotogi("【報告】乱暴に責める", new string[] { "乱暴に責める", "乱暴されたの？" });
            AddYotogi("２人に会話してもらう", new string[] { "会話して", "ふたりで会話して" });
            AddYotogi("Aに外出しする", new string[] { "", "そと出しする", "そと出しするよ", "外に出すよ" });
            AddYotogi("Aに顔射", new string[] { "顔に出すよ" });
            AddYotogi("Aに玉弄りさせる", new string[] { "玉いじって" });
            AddYotogi("Aに口内射精", new string[] { "口に出すよ" });
            AddYotogi("Aに尻穴を責めさせる", new string[] { "尻穴責めて", "お尻にして" });
            AddYotogi("Aに中出しする", new string[] { "", "中出しするよ", "中に出すよ" });
            AddYotogi("Aに丁寧に咥えさせる", new string[] { "丁寧に咥えて" });
            AddYotogi("Aに壷洗いさせる", new string[] { "つほ洗いして", "あそこで洗って" });
            AddYotogi("Aに咥えさせる", new string[] { "咥えて", "しゃぶって" });
            AddYotogi("Aを強く責める", new string[] { "強く責める", "強くするよ" });
            AddYotogi("Aを責める", new string[] { "責める", "責めるよ" });
            AddYotogi("Aを絶頂させる", new string[] { "絶頂させる", "イって" });
            AddYotogi("Bに顔射", new string[] { "そっちの顔に出すよ" });
            AddYotogi("Bに玉弄りさせる", new string[] { "そっちも玉いじって" });
            AddYotogi("Bに口内射精", new string[] { "そっちの口に出すよ" });
            AddYotogi("Bに尻穴を責めさせる", new string[] { "そっちも尻穴責めて" });
            AddYotogi("Bに丁寧に咥えさせる", new string[] { "そっちも丁寧に咥えて" });
            AddYotogi("Bに壷洗いさせる", new string[] { "そっちもつぼ洗いして", "そっちも洗って" });
            AddYotogi("Bに咥えさせる", new string[] { "そっちも咥えて", "そっちもしゃぶって" });
            AddYotogi("Bをクンニでイカせる", new string[] { "クンニでイって" });
            AddYotogi("Bを強く責める", new string[] { "そっちも強くするよ" });
            AddYotogi("Bを責める", new string[] { "そっちも責めるよ" });
            AddYotogi("Bを絶頂させる", new string[] { "そっちもイって" });
            AddYotogi("M豚で惨めなメイドを罵倒する", new string[] { "罵倒する" });
            AddYotogi("アナル弄り", new string[] { "アナル弄るよ", "尻穴いじるよ", "お尻いじるよ" });
            AddYotogi("イチャイチャする", new string[] { "イチャイチャしよ" });
            AddYotogi("いちゃいちゃする", new string[] { "いちゃいちゃしよ" });
            AddYotogi("いっぱいぺろぺろする", new string[] { "いっぱい舐める", "いっぱい舐めるよ" });
            AddYotogi("いっぱい責める", new string[] { "いっぱい責めるよ", "いっぱいするよ" });
            AddYotogi("イラマチオ", new string[] { "つっこむ", "しゃぶって", "しゃぶれ" });
            AddYotogi("イラマチオする", new string[] { "つっこむ", "しゃぶって", "しゃぶれ" });
            AddYotogi("エッチにイジめる", new string[] { "いじめる" });
            AddYotogi("えっちに弄る", new string[] { "いじるよ" });
            AddYotogi("おっぱいに甘える", new string[] { "甘えさせて", "おっぱいして" });
            AddYotogi("オナホでシゴいて頂く", new string[] { "オナホでしごいてください", "しごいてください", "オナホでしごいて" });
            AddYotogi("オナホで苛めて頂く", new string[] { "オナホで苛めてください", "苛めてください", "オナホで苛めて" });
            AddYotogi("オナニーさせる", new string[] { "オナニーして", "オナニー見せて", "おなって" });
            AddYotogi("オナニーして頂く", new string[] { "オナニーしてください" });
            AddYotogi("オナニーしながら", new string[] { "オナニーして", "おなって" });
            AddYotogi("おねだりオナニー", new string[] { "おねだりして" });
            AddYotogi("おねだりさせる", new string[] { "おねだりして" });
            AddYotogi("おもらしさせる", new string[] { "おもらしして", "漏らして" });
            AddYotogi("お客様にセックスの実況を聞かせる", new string[] { "セックスの実況を聞かせる", "実況を聞かせる" });
            AddYotogi("お客様に強く責めさせる", new string[] { "強く責めさせる" });
            AddYotogi("お客様に責めさせる", new string[] { "責めさせる" });
            AddYotogi("お客様に丁寧に責めさせる", new string[] { "丁寧に責めさせる" });
            AddYotogi("お客様に奉仕させる", new string[] { "お客様に奉仕して", "奉仕して" });
            AddYotogi("お客様のモノを丁寧に咥えさせる", new string[] { "丁寧に咥えさせる", "丁寧に咥えて" });
            AddYotogi("お客様のモノを咥えさせる", new string[] { "咥えさせる" });
            AddYotogi("お客様を止めさせる", new string[] { "やめさせる" });
            AddYotogi("お情けでフェラさせてやる", new string[] { "フェラさせてやる" });
            AddYotogi("お尻の穴を弄りながら", new string[] { "尻穴弄る", "お尻弄るよ", "アナル弄る" });
            AddYotogi("お尻を見る", new string[] { "お尻見せて", "お尻を見せて" });
            AddYotogi("お掃除フェラ", new string[] { "お掃除フェラして", "お掃除して" });
            AddYotogi("がに股ポーズを取らせる", new string[] { "がに股ポーズして", "がに股になって" });
            AddYotogi("ぐりぐりと踏んで頂く", new string[] { "ぐりぐりと踏んでください", "踏んでください" });
            AddYotogi("こき下ろして頂く", new string[] { "こき下ろしてください" });
            AddYotogi("こんな風にキスされたの？", new string[] { "こんな風にされたの？" });
            AddYotogi("こんな風に胸を揉まれたの？", new string[] { "こんな風に揉まれたの？" });
            AddYotogi("ご主人様を貶める", new string[] { "おとしめてください", "おとしめて" });
            AddYotogi("しっかり咥えろと罵る", new string[] { "しっかり咥えろ" });
            AddYotogi("スワッピング連続中出し", new string[] { "連続中出し", "連続で出すよ", "何度も出す" });
            AddYotogi("セックスの感想を聞く", new string[] { "感想を聞かせて", "セックスどうだった？", "気持ちよかった？" });
            AddYotogi("セックス中のメイドにおねだりさせる", new string[] { "おねだりして" });
            AddYotogi("セックス中のメイドに感想を聞く", new string[] { "感想を聞く", "気持ちいい？" });
            AddYotogi("ダブルピースしながら", new string[] { "ダブルピースして", "ダブピして" });
            AddYotogi("ダブルピースをしながら", new string[] { "ダブルピースして", "ダブピして" });
            AddYotogi("たわし洗いをさせる", new string[] { "たわし洗いして" });
            AddYotogi("チェンジする", new string[] { "チェンジして", "入れ替わって" });
            AddYotogi("ちょっと強引にイラマチオする", new string[] { "イラマチオする", "つっこむ" });
            AddYotogi("ちんちんポーズを取らせる", new string[] { "ちんちんポーズして", "ちんちんして" });
            AddYotogi("ちんちんをさせる", new string[] { "ちんちんして" });
            AddYotogi("チンポの感想を聞く", new string[] { "チンポどうだった？", "チンポよかった？" });
            AddYotogi("どこが敏感になっているのか言わせる", new string[] { "どこが敏感になってる？", "どこが感じる？" });
            AddYotogi("とても動いて頂く", new string[] { "とても動いてください", "たくさん動いてください", "いっぱい動いてください" });
            AddYotogi("パートナーに外出しさせる", new string[] { "", "パートナーにそと出しさせる", "そと出しさせる" });
            AddYotogi("パートナーに中出しさせる", new string[] { "中出しさせる" });
            AddYotogi("パートナーを絶頂させる", new string[] { "絶頂させる", "絶頂して", "イって" });
            AddYotogi("パイズリ", new string[] { "パイズリして", "胸でして", "胸で挟んで" });
            AddYotogi("バイブで責める", new string[] { "バイブで責めるよ", "バイブ入れるよ", "バイブでするよ" });
            AddYotogi("バイブの感想を言わせる", new string[] { "バイブどう？", "バイブ気持ちいい？" });
            AddYotogi("バイブをグラインドさせる", new string[] { "バイブまわすよ" });
            AddYotogi("バイブをぐりぐりしながら", new string[] { "ぐりぐりする", "ぐりぐりするよ" });
            AddYotogi("バイブを舐めさせる", new string[] { "バイブ舐めて" });
            AddYotogi("バイブ挿入+寸止め告白", new string[] { "寸止め" });
            AddYotogi("バイブ挿入+連続寸止め懇願", new string[] { "連続寸止め", "イかせてほしい？" });
            AddYotogi("ハメ撮り告白撮影", new string[] { "ハメ撮り告白", "告白して", "どんな気分？" });
            AddYotogi("ピースしながら", new string[] { "ピースして" });
            AddYotogi("ピースをしながら", new string[] { "ピースして" });
            AddYotogi("ペニスで激しく口を責める", new string[] { "激しく口を責める", "激しくするよ", "もっとしゃぶって" });
            AddYotogi("ペニスで口を責める", new string[] { "口を責める", "入れるよ", "つっこむ", "しゃぶって" });
            AddYotogi("ペニスと指で責める", new string[] { "責める", "指で責めて" });
            AddYotogi("ペニスをグラインドして詰る", new string[] { "グラインドして", "ペニスを詰って" });
            AddYotogi("ペニスをしごいて射精させる", new string[] { "しごいて射精させて", "しごいてイかせて" });
            AddYotogi("ペニスをしごきながら", new string[] { "しごいて", "ちんこしごいて", "チンポしごいて" });
            AddYotogi("ペニスをねだらせる", new string[] { "おねだりして", "なにが欲しい？", "入れて欲しい？" });
            AddYotogi("ペニスを扱いて頂く", new string[] { "しごいてください", "ちんこしごいて", "チンポしごいて" });
            AddYotogi("ペニスを擦りつけてその気にさせる", new string[] { "こすりつける", "こすりつけるよ", "チンポこすりつけるよ", "その気にさせる" });
            AddYotogi("ペニスを擦りつける", new string[] { "こすりつける", "こすりつけるよ", "チンポこすりつけるよ" });
            AddYotogi("ペニスを擦り付ける", new string[] { "こすりつける", "こすりつけるよ", "チンポこすりつけるよ" });
            AddYotogi("ペニスを比べさせる", new string[] { "どっちがいい？", "どっちが大きい？" });
            AddYotogi("ぺろぺろする", new string[] { "ぺろぺろして", "ぺろぺろするよ", "舐めるよ" });
            AddYotogi("ポーズをとらせるA", new string[] { "おすわりポーズ", "おすわりして" });
            AddYotogi("ポーズをとらせるB", new string[] { "おっぱいポーズ", "おっぱい寄せて" });
            AddYotogi("ポーズをとらせるC", new string[] { "セクシーポーズ", "足を上げて" });
            AddYotogi("ホールドおねだり", new string[] { "ホールドおねだりして", "おねだりして", "ぎゅってしてほしい？" });
            AddYotogi("マゾであると認めさせる", new string[] { "マゾを認めろ", "マゾなんだろ" });
            AddYotogi("ママにして貰う", new string[] { "ママ、して", "ママおねがい" });
            AddYotogi("ママにディープキスしてもらう", new string[] { "ベロチューして" });
            AddYotogi("みんなで責める", new string[] { "みんなでするよ" });
            AddYotogi("みんなに奉仕させる", new string[] { "みんなに奉仕して", "みんなにして" });
            AddYotogi("ムチで胸を叩く", new string[] { "胸を叩く", "おっぱい叩く" });
            AddYotogi("ムチで秘部を叩く", new string[] { "秘部を叩く", "あそこを叩く", "おまんこ叩く" });
            AddYotogi("メイドが自分の胸を揉みながら", new string[] { "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("メイドが囁く", new string[] { "ささやいて", "声聞かせて" });
            AddYotogi("メイドにオナニーさせる", new string[] { "オナニーして" });
            AddYotogi("メイドにキスさせながら", new string[] { "キスして" });
            AddYotogi("メイドをお客様に強く責めさせる", new string[] { "強く責めさせる" });
            AddYotogi("メイドをお客様に責めさせる", new string[] { "責めさせる" });
            AddYotogi("ラブバイブでイカせる", new string[] { "バイブでイって", "イって" });
            AddYotogi("ラブバイブでグラインドする", new string[] { "グラインドする", "バイブまわすよ" });
            AddYotogi("ラブバイブで強く責める", new string[] { "強く責める", "強くするよ" });
            AddYotogi("ラブバイブで高速責め", new string[] { "高速責め", "速くするよ" });
            AddYotogi("ラブバイブで最奥責め", new string[] { "最奥責め", "奥を責めるよ" });
            AddYotogi("ラブバイブで責める", new string[] { "責める", "バイブ入れるよ" });
            AddYotogi("ラブバイブを止める", new string[] { "とめる", "バイブとめる" });
            AddYotogi("リードさせる", new string[] { "リードして" });
            AddYotogi("ロウを胸に垂らす", new string[] { "胸に垂らす", "おっぱいに垂らす" });
            AddYotogi("ロウを秘部に垂らす", new string[] { "秘部に垂らす", "あそこに垂らす", "おまんこに垂らす" });
            AddYotogi("ローションを塗る", new string[] { "ローション塗って" });
            AddYotogi("愛液を見せつける", new string[] { "いっぱい出てるよ", "べとべとだよ", "びちょびちょだよ" });
            AddYotogi("愛液を味わう", new string[] { "愛液舐めるよ", "愛液飲むよ", "愛液吸うよ" });
            AddYotogi("愛撫しあう", new string[] { "愛撫しよう", "触りあう" });
            AddYotogi("愛撫する", new string[] { "さわるよ", " いじるよ" });
            AddYotogi("愛撫中のメイドにおねだりさせる", new string[] { "愛撫おねだりして" });
            AddYotogi("愛撫中のメイドに感想を聞く", new string[] { "愛撫どう？", "愛撫気持ちいい？" });
            AddYotogi("圧迫しながら抽送する", new string[] { "抽送する" });
            AddYotogi("一人に咥えさせるA", new string[] { "そっちも咥えて", "そっちもしゃぶって" });
            AddYotogi("一人に咥えさせるB", new string[] { "ひとりで咥えて", "ひとりでしゃぶって" });
            AddYotogi("淫語実況", new string[] { "実況して", "淫語実況して", "エロ実況して" });
            AddYotogi("淫乱だと罵倒する", new string[] { "淫乱だ", "淫乱め" });
            AddYotogi("淫乱な女に玉弄りさせる", new string[] { "玉弄りして" });
            AddYotogi("淫乱抽送", new string[] { "淫乱に動いて", "エッチに動いて" });
            AddYotogi("汚い尻穴を責めていただく", new string[] { "汚い尻穴を責めてください", "尻穴を責めてください" });
            AddYotogi("汚い尻穴を舐めて頂く", new string[] { "汚い尻穴を舐めてください", "尻穴を舐めてください" });
            AddYotogi("横に咥える", new string[] { "横に咥えて" });
            AddYotogi("下品セックス", new string[] { "下品にして", "下品になれ" });
            AddYotogi("何が気持ちいいのか語らせる", new string[] { "なにが気持ちいい？" });
            AddYotogi("我慢できず乱暴に犯してしまう", new string[] { "もう我慢できない", "我慢できない" });
            AddYotogi("会話させる", new string[] { "会話して" });
            AddYotogi("会話する", new string[] { "会話して" });
            AddYotogi("会話をする", new string[] { "会話して" });
            AddYotogi("学んだ知識を教えてもらう", new string[] { "教えて" });
            AddYotogi("感じているかいやらしく聞かせる", new string[] { "感じてる？", "感じちゃってる？" });
            AddYotogi("感じているかいやらしく聞く", new string[] { "感じてる？", "感じちゃってる？" });
            AddYotogi("感想を言ってもらう", new string[] { "感想言って", "どんな気持ち？" });
            AddYotogi("感想を言わせる", new string[] { "感想言って", "どんな気持ち？" });
            AddYotogi("感想を聞く", new string[] { "感想を聞かせて", "どんな気持ち？" });
            AddYotogi("甘えさせる", new string[] { "甘えて" });
            AddYotogi("甘やかしてもらう", new string[] { "甘やかして" });
            AddYotogi("甘やかして貰う", new string[] { "甘やかして" });
            AddYotogi("甘やかしなでなで", new string[] { "甘やかして", "なでなでして" });
            AddYotogi("亀頭を中心に奉仕", new string[] { "亀頭を奉仕して", "さきっぽ奉仕して", "さきっぽして" });
            AddYotogi("亀頭責め", new string[] { "亀頭責めて", "さきっぽ責めて", "さきっぽして" });
            AddYotogi("亀頭弄りして頂く", new string[] { "亀頭いじってください", "さきっぽいじってください" });
            AddYotogi("詰って頂く", new string[] { "なじってください" });
            AddYotogi("脚にロウを垂らす", new string[] { "脚に垂らす" });
            AddYotogi("脚に高温ロウを垂らす", new string[] { "脚に垂らす" });
            AddYotogi("脚をムチで叩く", new string[] { "脚を叩く" });
            AddYotogi("脚を一本ムチで叩く", new string[] { "脚を叩く" });
            AddYotogi("休憩させる", new string[] { "休憩して", "休んで" });
            AddYotogi("強くオナニーさせる", new string[] { "強くして", "もっとオナニーして", "もっとオナって" });
            AddYotogi("強くバイブで責める", new string[] { "強く責める", "強くする", "強くするよ" });
            AddYotogi("強くペニスと指で責める", new string[] { "強く責める", "強くする", "強くするよ" });
            AddYotogi("強くママにして貰う", new string[] { "強くして", "ママもっとして" });
            AddYotogi("強く素股させる", new string[] { "強くすまたして", "強くこすって", "強くして" });
            AddYotogi("強く二人に奉仕させる", new string[] { "強く奉仕して", "強くふたりで奉仕して" });
            AddYotogi("強く犯させる", new string[] { "強く犯して", "強く犯す" });
            AddYotogi("強く奉仕セックスさせる", new string[] { "強くして", "もっと奉仕して" });
            AddYotogi("強めに奉仕させる", new string[] { "強めに奉仕して", "強くして", "もっと奉仕して" });
            AddYotogi("強めに奉仕してもらう", new string[] { "強めに奉仕して", "強くして", "もっと奉仕して" });
            AddYotogi("強めに咥えさせる", new string[] { "強めに咥えて", "強く咥えて", "強くしゃぶって", "もっとしゃぶって" });
            AddYotogi("強めに咥えて頂く", new string[] { "強くくわえてください" });
            AddYotogi("強引に責める", new string[] { "強引にする", "強くするよ", "強くするぞ" });
            AddYotogi("強引に電マ責め", new string[] { "強くする", "強くするよ", "強くするぞ" });
            AddYotogi("強制お掃除フェラ", new string[] { "掃除しろ", "掃除させる" });
            AddYotogi("胸だけでも揉ませてやる", new string[] { "揉ませてやる" });
            AddYotogi("胸とお尻を揉みながら", new string[] { "胸とお尻揉むよ", "両方揉むよ" });
            AddYotogi("胸にロウを垂らす", new string[] { "胸に垂らす", "おっぱいに垂らす" });
            AddYotogi("胸に高温ロウを垂らす", new string[] { "胸に垂らす", "おっぱいに垂らす" });
            AddYotogi("胸をムチで叩く", new string[] { "胸を叩く", "おっぱい叩く" });
            AddYotogi("胸を一本ムチで叩く", new string[] { "胸を叩く", "おっぱい叩く" });
            AddYotogi("胸を叩く", new string[] { "胸を叩く", "おっぱい叩く" });
            AddYotogi("玉を踏んで頂く", new string[] { "玉を踏んでください", "踏んでください" });
            AddYotogi("玉を弄って頂く", new string[] { "玉を弄ってください" });
            AddYotogi("玉を弄らせる", new string[] { "玉弄って", "玉を弄って" });
            AddYotogi("玉を舐めさせる", new string[] { "玉舐めて", "玉を舐めて" });
            AddYotogi("玉舐め", new string[] { "玉舐めて", "玉を舐めて" });
            AddYotogi("金玉を揉んで頂く", new string[] { "金玉を揉んでください", "玉を揉んでください" });
            AddYotogi("金玉奉仕", new string[] { "金玉奉仕して", "玉に奉仕して" });
            AddYotogi("靴を舐める", new string[] { "靴舐めて", "靴を舐めて" });
            AddYotogi("犬ポーズを取らせる", new string[] { "犬ポーズ", "犬ポーズして", "わんわんポーズして" });
            AddYotogi("見下して罵って頂く", new string[] { "罵ってください" });
            AddYotogi("言葉責め", new string[] { "言葉責めして", "なじって" });
            AddYotogi("交互に突く", new string[] { "交互に突くよ" });
            AddYotogi("交互パイズリ", new string[] { "交互にパイズリして", "交互にして" });
            AddYotogi("口を塞ぎながら", new string[] { "口を塞ぐ", "口を塞ぐよ" });
            AddYotogi("口を塞ぐ", new string[] { "口を塞ぐよ" });
            AddYotogi("口を覆う", new string[] { "口を覆って", "くち覆って" });
            AddYotogi("口汚く詰って頂く", new string[] { "なじってください" });
            AddYotogi("口汚く罵っていただく", new string[] { "口汚く罵ってください", "罵ってください" });
            AddYotogi("口汚く罵って頂く", new string[] { "口汚く罵ってください", "罵ってください" });
            AddYotogi("喉奥を責めながら", new string[] { "奥を責める", "奥まで咥えて", "奥までしゃぶって" });
            AddYotogi("高速責め", new string[] { "速くするよ" });
            AddYotogi("告白させる", new string[] { "告白して", "どんな気持ち？" });
            AddYotogi("今の気持ちを告白させる", new string[] { "告白して", "どんな気持ち？" });
            AddYotogi("根元舐め", new string[] { "根本舐めて", "根本を舐めて" });
            AddYotogi("最奥を擦らせる", new string[] { "奥をこする", "奥をこすって", "一番奥をこすって" });
            AddYotogi("最奥を責めながら", new string[] { "奥を責める", "奥を責めるよ", "奥責めるよ" });
            AddYotogi("最奥を責める", new string[] { "一番奥を責めて", "奥を責めて" });
            AddYotogi("最奥責め", new string[] { "奥を責める", "奥を責めるよ", "奥責めるよ" });
            AddYotogi("撮影しながら", new string[] { "奥を責める", "ハメ撮り", "ハメ撮りするよ" });
            AddYotogi("撮影する", new string[] { "撮るよ", "ハメ撮り", "ハメ撮りするよ" });
            AddYotogi("擦りつけさせて頂く", new string[] { "こすりつけさせてください", "こすりつけます" });
            AddYotogi("擦りつける", new string[] { "こすりつけるよ", "こするよ" });
            AddYotogi("惨めなメイドを罵倒する", new string[] { "罵倒する" });
            AddYotogi("残念ながら舐めるのを止める", new string[] { "やめさせていただきます" });
            AddYotogi("四つん這い尻舐め手コキ", new string[] { "手コキして", "尻舐め手コキして" });
            AddYotogi("指で愛撫", new string[] { "指でするよ" });
            AddYotogi("指で弄りながら", new string[] { "指でするよ", "指でいじるよ" });
            AddYotogi("指を増やしてオナニーさせる", new string[] { "指を増やして" });
            AddYotogi("私は変態ですと言わせる", new string[] { "変態ですと言って" });
            AddYotogi("自分が動く", new string[] { "こっちが動くよ" });
            AddYotogi("自分で胸を揉みながら", new string[] { "胸を揉んで", "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("自分で動く", new string[] { "自分で動いて", "こっちが動くよ" });
            AddYotogi("自分の胸を揉ませながら", new string[] { "胸を揉んで", "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("自分の胸を揉みながら", new string[] { "胸を揉んで", "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("自分の胸を揉みながら＆特殊愛撫", new string[] { "胸を揉んで", "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("邪淫に翻弄する", new string[] { "翻弄して" });
            AddYotogi("主従逆転でオナホで苛めて頂く", new string[] { "苛めてください" });
            AddYotogi("主従逆転で口汚く罵って頂く", new string[] { "罵ってください" });
            AddYotogi("手マンさせて頂く", new string[] { "手マンさせてください", "手マンします" });
            AddYotogi("手マンする", new string[] { "手マンするよ", "指でするよ" });
            AddYotogi("首を絞めながら", new string[] { "首を絞める" });
            AddYotogi("首絞めながら", new string[] { "首を絞める" });
            AddYotogi("熟練した技術でたわし洗いをさせる", new string[] { "たわし洗いして" });
            AddYotogi("熟練した技術で胸洗いをさせる", new string[] { "胸で洗って" });
            AddYotogi("熟練した技術で乳首を舐めさせる", new string[] { "乳首で洗って" });
            AddYotogi("熟練した技術で壺洗いをさせる", new string[] { "ツボ洗いして", "あそこで洗って" });
            AddYotogi("女王様にお尻の穴を弄って頂く", new string[] { "尻穴を弄ってください", "アナルを弄ってください" });
            AddYotogi("女王様に詰って頂く", new string[] { "なじってください" });
            AddYotogi("女王様に止めて頂く", new string[] { "やめてください" });
            AddYotogi("女王様に射精させて頂く", new string[] { "出させてください" });
            AddYotogi("女王様に手で嬲って頂く", new string[] { "なぶってください" });
            AddYotogi("女王様に素股して頂く", new string[] { "すまたしてください" });
            AddYotogi("女王様に丁寧に手で嬲って頂く", new string[] { "丁寧になぶってください" });
            AddYotogi("女王様に秘部を押し付けられる", new string[] { "押し付けてください", "あそこを押し付けてください" });
            AddYotogi("女王様に弄ばれる", new string[] { "もてあそんでください" });
            AddYotogi("小馬鹿にする", new string[] { "小馬鹿にしてください" });
            AddYotogi("焦らされる", new string[] { "焦らして" });
            AddYotogi("焦らしている所を見せつける", new string[] { "焦らす" });
            AddYotogi("焦らしてみる", new string[] { "焦らす" });
            AddYotogi("焦らして様子を見る", new string[] { "焦らす", "様子を見る" });
            AddYotogi("焦らしながら", new string[] { "焦らす" });
            AddYotogi("焦らし続ける", new string[] { "焦らす" });
            AddYotogi("焦らすように亀頭を舐める", new string[] { "亀頭を焦らして", "亀頭を舐めて", "先っぽ舐めて" });
            AddYotogi("上級奉仕パイズリ", new string[] { "パイズリ", "パイズリして", "胸でして" });
            AddYotogi("上級奉仕フェラチオ", new string[] { "フェラチオ", "フェラして", "しゃぶって" });
            AddYotogi("上級奉仕全身洗い", new string[] { "全身で洗って", "洗って" });
            AddYotogi("触りっこ", new string[] { "触りっこしよ" });
            AddYotogi("深く咥える", new string[] { "深く咥えて", "奥まで咥えて" });
            AddYotogi("寸止め", new string[] { "寸止めする" });
            AddYotogi("性癖覚醒【いじられ好き】", new string[] { "", "いじられ好き" });
            AddYotogi("性癖覚醒【お尻中出し大好き】", new string[] { "", "お尻中出し大好き" });
            AddYotogi("性癖覚醒【お漏らし癖】", new string[] { "", "お漏らし癖" });
            AddYotogi("性癖覚醒【ごっくん大好き】", new string[] { "", "ごっくん大好き" });
            AddYotogi("性癖覚醒【ドＭの素質】", new string[] { "", "ドＭの素質" });
            AddYotogi("性癖覚醒【ドS女王様】", new string[] { "", "ドS女王様" });
            AddYotogi("性癖覚醒【ムチがご褒美】", new string[] { "", "ムチがご褒美" });
            AddYotogi("性癖覚醒【ロウがご褒美】", new string[] { "", "ロウがご褒美" });
            AddYotogi("性癖覚醒【甘えん坊】", new string[] { "", "甘えん坊" });
            AddYotogi("性癖覚醒【中出し大好き】", new string[] { "", "中出し大好き" });
            AddYotogi("性癖覚醒【桃色泡姫】", new string[] { "", "桃色泡姫" });
            AddYotogi("性癖覚醒【罵倒がご褒美】", new string[] { "", "罵倒がご褒美" });
            AddYotogi("性癖覚醒【敏感なクリトリス】", new string[] { "", "敏感なクリトリス", "クリを敏感にして" });
            AddYotogi("性癖覚醒【敏感体質】", new string[] { "", "敏感体質", "敏感になって" });
            AddYotogi("性癖覚醒【変態の素質】", new string[] { "", "変態の素質", "変態になって" });
            AddYotogi("聖水を浴びさせて頂く", new string[] { "聖水をかけてください" });
            AddYotogi("声を出させる", new string[] { "声出して" });
            AddYotogi("洗わせる", new string[] { "洗って" });
            AddYotogi("洗わせる２", new string[] { "こっちも洗って", "逆向きで洗って" });
            AddYotogi("煽られてしまう", new string[] { "煽ってください" });
            AddYotogi("前穴を弄る", new string[] { "前穴弄って", "前を弄って", "あそこ弄って", "おまんこ弄って" });
            AddYotogi("素股", new string[] { "すまたして", "股でこすって", "あそこでこすって" });
            AddYotogi("素股させる", new string[] { "すまたして", "股でこすって", "あそこでこすって" });
            AddYotogi("素股で焦らして頂く", new string[] { "すまたで焦らしてください", "股で焦らしてください", "あそこで焦らしてください" });
            AddYotogi("素股で焦らす", new string[] { "すまたで焦らして", "股で焦らして", "あそこで焦らして" });
            AddYotogi("素股をさせる", new string[] { "すまたして", "股でこすって", "あそこでこすって" });
            AddYotogi("足で奉仕して頂く", new string[] { "足で奉仕してください", "足で踏んでください", "足でしてください" });
            AddYotogi("足を舐める", new string[] { "足を舐めて", "足舐めて" });
            AddYotogi("足洗い", new string[] { "足で洗って", "足でして" });
            AddYotogi("太腿を舐める", new string[] { "", "ふとももを舐める", "ふともも舐めるよ" });
            AddYotogi("大胆に責める", new string[] { "大胆に責めて", "大胆に責めるよ", "大胆に動いて" });
            AddYotogi("叩きつけ押さえつける", new string[] { "押さえつける" });
            AddYotogi("恥ずかしいポーズを取らせながら", new string[] { "恥ずかしいポーズして", "エッチなポーズして" });
            AddYotogi("注入したままセックスする", new string[] { "セックスする", "このままする" });
            AddYotogi("調教状況告白", new string[] { "気分はどう？", "どんな気持ち？" });
            AddYotogi("超・みんなで責める", new string[] { "みんなで責める", "みんなでするよ" });
            AddYotogi("超・みんなに奉仕させる", new string[] { "みんなに奉仕させる", "みんなに奉仕して", "みんなにして" });
            AddYotogi("超・責める", new string[] { "責める" });
            AddYotogi("超・奉仕させる", new string[] { "奉仕させる", "もっと奉仕して" });
            AddYotogi("痛烈にビンタをして頂く", new string[] { "ビンタしてください" });
            AddYotogi("抵抗させる", new string[] { "抵抗して", "嫌がって" });
            AddYotogi("電マ告白", new string[] { "でんまどうだった？" });
            AddYotogi("電マ責め", new string[] { "でんまで責める" });
            AddYotogi("電流告白", new string[] { "電気どうだった？" });
            AddYotogi("踏まれながら", new string[] { "踏んで", "踏んでください" });
            AddYotogi("頭を掴みながら", new string[] { "頭をつかむ" });
            AddYotogi("頭を踏んであげる", new string[] { "踏んであげる" });
            AddYotogi("頭を撫でさせる", new string[] { "撫でさせる", "頭を撫でる", "撫でる" });
            AddYotogi("頭を撫でてもらう", new string[] { "撫でてもらう", "頭撫でて", "撫でて" });
            AddYotogi("頭を撫でてやる", new string[] { "撫でてやる", "頭を撫でる", "頭撫でるよ", "撫でるよ" });
            AddYotogi("頭を撫でて頂く", new string[] { "頭を撫でてください", "撫でてください" });
            AddYotogi("頭を撫でながら", new string[] { "頭を撫でる", "頭撫でるよ", "撫でるよ" });
            AddYotogi("頭を撫でる", new string[] { "頭撫でるよ", "撫でるよ" });
            AddYotogi("頭を抑えつける", new string[] { "抑えつける" });
            //AddYotogi("動いてもらう", new string[]{"動いて"});
            AddYotogi("動いて頂く", new string[] { "動いてください" });
            AddYotogi("内緒で愛撫_おねだりさせる", new string[] { "おねだりして" });
            AddYotogi("二人に止めさせる", new string[] { "やめて" });
            AddYotogi("二人に丁寧に奉仕させる", new string[] { "丁寧に奉仕して", "丁寧に舐めて" });
            AddYotogi("二人に奉仕させる", new string[] { "奉仕して", "ふたりで奉仕して", "ふたりで舐めて" });
            AddYotogi("二人の自分の胸を揉ませながら", new string[] { "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("二人を責める", new string[] { "二人で動いて" });
            AddYotogi("肉便器おねだり", new string[] { "おねだり", "おねだりして", "おねだりしろ" });
            AddYotogi("肉便器だと罵倒する", new string[] { "肉便器め", "罵倒する" });
            AddYotogi("乳首でイカせる", new string[] { "乳首でイって" });
            AddYotogi("乳首をつまむ", new string[] { "乳首つまむよ", "乳首をつまむよ" });
            AddYotogi("乳首を摘まみ上げる", new string[] { "乳首をつまむ", "乳首つまむよ", "摘まみ上げる" });
            AddYotogi("乳首を弄って緊張を解す", new string[] { "緊張をほぐす" });
            AddYotogi("乳首を舐めさせる", new string[] { "乳首舐めて" });
            AddYotogi("乳首電流", new string[] { "電気流すよ" });
            AddYotogi("熱烈にキスをして頂きながら", new string[] { "キスしてください" });
            AddYotogi("馬鹿にしてもらう", new string[] { "馬鹿にしてください" });
            AddYotogi("背中にロウを垂らす", new string[] { "背中に垂らす" });
            AddYotogi("背中に高温ロウを垂らす", new string[] { "背中に垂らす" });
            AddYotogi("背中をムチで叩く", new string[] { "背中を叩く" });
            AddYotogi("背中を一本ムチで叩く", new string[] { "背中を叩く" });
            AddYotogi("犯させる", new string[] { "犯して" });
            AddYotogi("秘部にロウを垂らす", new string[] { "秘部に垂らす", "あそこに垂らす", "おまんこに垂らす" });
            AddYotogi("秘部に高温ロウを垂らす", new string[] { "秘部に垂らす", "あそこに垂らす", "おまんこに垂らす" });
            AddYotogi("秘部のみ責める", new string[] { "あそこを責める", "おまんこ責める", "おまんこ責めるよ" });
            AddYotogi("秘部をムチで叩く", new string[] { "秘部を叩く", "あそこを叩く", "おまんこ叩く" });
            AddYotogi("秘部を一本ムチで叩く", new string[] { "秘部を叩く", "あそこを叩く", "おまんこ叩く" });
            AddYotogi("秘部を押し付けられる", new string[] { "押し付けて", "あそこ押し付けて", "おまんこ押し付けて" });
            AddYotogi("秘部を見る", new string[] { "あそこ見せて", "おまんこ見せて" });
            AddYotogi("秘部を弄りながら", new string[] { "あそこ弄る", "あそこ弄るよ", "おまんこ弄る", "おまんこ弄るよ" });
            AddYotogi("百合顔面騎乗位", new string[] { "顔に乗って" });
            AddYotogi("夫の目の前で胸を揉みながら", new string[] { "胸を揉む", "胸揉んで" });
            AddYotogi("腹を殴る", new string[] { "腹パンする" });
            AddYotogi("変態だといやらしく詰る", new string[] { "変態だ", "変態だな" });
            AddYotogi("変態ポーズを取る", new string[] { "変態ポーズして" });
            AddYotogi("鞭でお尻をぶって頂く", new string[] { "お尻をぶってください", "ムチでぶってください" });
            AddYotogi("放出させる", new string[] { "吹き出せ", "漏らせ", "ぶちまけろ" });
            AddYotogi("放尿させる", new string[] { "放尿して", "おしっこして", "漏らして" });
            AddYotogi("放尿してもらう", new string[] { "放尿して", "おしっこして", "おしっこかけて" });
            AddYotogi("放尿して頂く", new string[] { "放尿してください", "おしっこしてください", "かけてください", "おしっこかけてください" });
            AddYotogi("放尿する", new string[] { "放尿して", "おしっこして", "漏らして" });
            AddYotogi("放尿をさせる", new string[] { "放尿して", "おしっこして", "漏らして" });
            AddYotogi("放尿実況させる", new string[] { "おしっこ実況して" });
            AddYotogi("放尿絶頂", new string[] { "イきながら漏らして", "漏らしてイって", "おしっこして", "漏らして" });
            AddYotogi("頬を叩く", new string[] { "ビンタする", "ひっぱたく" });
            AddYotogi("密着して囁いてもらう", new string[] { "ささやいて" });
            AddYotogi("密着しながら", new string[] { "密着して" });
            AddYotogi("夢中になって貪る", new string[] { "貪る", "貪るよ" });
            AddYotogi("目線を隠しながら", new string[] { "目を隠して", "目線隠して" });
            AddYotogi("癒してもらう", new string[] { "癒して" });
            AddYotogi("乱暴に責めさせる", new string[] { "乱暴にして" });
            AddYotogi("乱暴に責める", new string[] { "乱暴に責めるよ", "乱暴にする", "乱暴にするよ" });
            AddYotogi("乱暴に犯させる", new string[] { "乱暴に犯して", "乱暴に犯す" });
            AddYotogi("裏筋を舐めさせる", new string[] { "裏筋舐めて", "裏筋を舐めて" });
            AddYotogi("裏筋を舐め上げる", new string[] { "裏筋舐めて", "裏筋を舐めて", "舐め上げて" });
            AddYotogi("両胸を揉みながら", new string[] { "両胸揉んで", "胸揉んで", "おっぱい揉んで", "両胸揉むよ", "胸揉むよ" });
            AddYotogi("両胸を揉む", new string[] { "両胸揉んで", "胸揉んで", "おっぱい揉んで", "自分で揉んで" });
            AddYotogi("両穴愛撫", new string[] { "両方触るよ" });
            AddYotogi("両手コキ", new string[] { "両手でして", "両手でしごいて" });
            AddYotogi("両手でしごいていただく", new string[] { "両手でしごいてください", "両手でしてください" });
            AddYotogi("両手で激しくして見せつける", new string[] { "両手で激しくして" });
            AddYotogi("両手で弄りながら", new string[] { "両手で弄って" });
            AddYotogi("隷属させる", new string[] { "隷属しろ" });
            AddYotogi("恋人同士のようにキスをする", new string[] { "キスして", "キスをして", "ベロチューして", "ベロチューするよ" });
            AddYotogi("恋人同士の様に胸を揉む", new string[] { "胸を揉んで", "胸を揉ませて" });
            AddYotogi("弄ばれる", new string[] { "弄んで" });
            AddYotogi("腕を持ちながら", new string[] { "腕を持つ", "腕持つよ" });
            AddYotogi("壺洗いをさせる", new string[] { "ツボ洗いして", "あそこで洗って" });
            AddYotogi("壺洗いをさせる2", new string[] { "もっとツボ洗いして", "こっちもツボ洗いして" });
            AddYotogi("嬲り倒して頂く", new string[] { "嬲り倒してください" });
            AddYotogi("嬲るようにキスをしながら", new string[] { "キスしながら", "嬲るようにキスさせる", "キスさせる" });
            AddYotogi("浣腸液を注入する", new string[] { "注入する", "浣腸する" });
            AddYotogi("膣内放尿", new string[] { "中に放尿", "中におしっこ" });
            AddYotogi("貪らせる", new string[] { "貪って" });
            //優先度低
            AddYotogi("ドＭの脚に高温ロウを垂らす", new string[] { "どえむの脚に垂らす", "脚に垂らす" });
            AddYotogi("ドＭの脚を一本ムチで叩く", new string[] { "どえむの脚を叩く", "脚を叩く" });
            AddYotogi("ドＭの胸に高温ロウを垂らす", new string[] { "どえむの胸に垂らす", "胸に垂らす" });
            AddYotogi("ドＭの胸を一本ムチで叩く", new string[] { "どえむの胸を叩く", "胸を叩く" });
            AddYotogi("ドMの首を絞めながら", new string[] { "どえむの首を絞める", "首を絞める" });
            AddYotogi("ドＭの尻を叩きながら", new string[] { "どえむの尻を叩く", "尻を叩く" });
            AddYotogi("ドＭの背中に高温ロウを垂らす", new string[] { "どえむの背中に垂らす", "背中に垂らす" });
            AddYotogi("ドＭの背中を一本ムチで叩く", new string[] { "どえむの背中を叩く", "背中を叩く" });
            AddYotogi("ドＭの秘部に高温ロウを垂らす", new string[] { "どえむのあそこに垂らす", "あそこに垂らす" });
            AddYotogi("ドＭの秘部を一本ムチで叩く", new string[] { "どえむのあそこを叩く", "あそこを叩く" });
            //スワッピング
            AddYotogi("はるのに外出し", new string[] { "", "そと出しする", "外に出す", "はるのにぶっかける" });
            AddYotogi("はるのに顔射", new string[] { "顔射する", "顔にかける", "はるのにぶっかける" });
            AddYotogi("はるのに中出し", new string[] { "中出しする", "中に出す", "はるのに出す" });
            AddYotogi("はるのを絶頂させる", new string[] { "はるのもイって" });
            AddYotogi("千秋に外出しさせる", new string[] { "", "そと出しさせる" });
            AddYotogi("千秋に強く責めさせるA", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("千秋に強く責めさせるB", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("千秋に強く責めさせるC", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("千秋に止めさせる", new string[] { "止めさせる", "止めて" });
            AddYotogi("千秋に止めさせるA", new string[] { "止めさせる", "止めて" });
            AddYotogi("千秋に止めさせるB", new string[] { "止めさせる", "止めて" });
            AddYotogi("千秋に止めさせるC", new string[] { "止めさせる", "止めて" });
            AddYotogi("千秋に責めさせるA", new string[] { "責めさせる", "責めて" });
            AddYotogi("千秋に責めさせるB", new string[] { "責めさせる", "責めて" });
            AddYotogi("千秋に責めさせるC", new string[] { "責めさせる", "責めて" });
            AddYotogi("千秋に中出しさせる", new string[] { "中出しさせる", "中出しして" });
            AddYotogi("千秋に丁寧に奉仕させる", new string[] { "丁寧に奉仕させる", "丁寧に奉仕して" });
            AddYotogi("千秋に奉仕させる", new string[] { "奉仕させる" });
            AddYotogi("千里に外出し", new string[] { "", "そと出しする", "外に出す", "千里にぶっかける" });
            AddYotogi("千里に顔射させる", new string[] { "顔射する", "顔にかける", "千里にぶっかける" });
            AddYotogi("千里に口内射精させる", new string[] { "口に出す", "口に出す", "千里の口に出す" });
            AddYotogi("千里に射精", new string[] { "射精する", "千里に出す" });
            AddYotogi("千里に中出し", new string[] { "中出しする", "中に出す", "千里に出す" });
            AddYotogi("拳斗に外出しさせる", new string[] { "", "そと出しさせる" });
            AddYotogi("拳斗に強く責めさせるA", new string[] { "強く責めさせる" });
            AddYotogi("拳斗に強く責めさせるB", new string[] { "強く責めさせる" });
            AddYotogi("拳斗に止めさせる", new string[] { "止めさせる" });
            AddYotogi("拳斗に止めさせるA", new string[] { "止めさせる" });
            AddYotogi("拳斗に止めさせるB", new string[] { "止めさせる" });
            AddYotogi("拳斗に責めさせるA", new string[] { "責めさせる" });
            AddYotogi("拳斗に責めさせるB", new string[] { "責めさせる" });
            AddYotogi("拳斗に中出しさせる", new string[] { "中出しさせる" });
            AddYotogi("拳斗に丁寧に奉仕させる", new string[] { "丁寧に奉仕させる" });
            AddYotogi("拳斗に奉仕させる", new string[] { "奉仕させる" });
            AddYotogi("美希に外出し", new string[] { "", "そと出しする", "美希にぶっかける" });
            AddYotogi("美希に外出しさせる", new string[] { "", "そと出しして", "美希にぶっかけて" });
            AddYotogi("美希に顔射", new string[] { "顔射する", "顔にかける", "美希にぶっかける" });
            AddYotogi("美希に顔射させる", new string[] { "顔射して", "顔にかけて", "美希にぶっかけて" });
            AddYotogi("美希に口内射精させる", new string[] { "口に出して", "美希の口に出して" });
            AddYotogi("美希に中出し", new string[] { "中出しする", "中に出す", "美希に出す" });
            AddYotogi("美希に中出しさせる", new string[] { "中出しして", "中に出して", "美希に出して" });
            AddYotogi("富彦に外出しさせる", new string[] { "", "そと出しさせる" });
            AddYotogi("富彦に強く責めさせるA", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("富彦に強く責めさせるB", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("富彦に強く責めさせるC", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("富彦に強く責めさせるD", new string[] { "強く責めさせる", "強く責めて" });
            AddYotogi("富彦に止めさせるA", new string[] { "止めさせる", "止めて" });
            AddYotogi("富彦に止めさせるB", new string[] { "止めさせる", "止めて" });
            AddYotogi("富彦に止めさせるC", new string[] { "止めさせる", "止めて" });
            AddYotogi("富彦に止めさせるD", new string[] { "止めさせる", "止めて" });
            AddYotogi("富彦に責めさせるA", new string[] { "責めさせる", "責めて" });
            AddYotogi("富彦に責めさせるB", new string[] { "責めさせる", "責めて" });
            AddYotogi("富彦に責めさせるC", new string[] { "責めさせる", "責めて" });
            AddYotogi("富彦に責めさせるD", new string[] { "責めさせる", "責めて" });
            AddYotogi("富彦に中出しさせる", new string[] { "中出しさせる", "中出しして" });

            //CM3D2
            AddYotogi("M豚を絞って頂く", new string[] { "絞ってください" });
            AddYotogi("M豚を躾けて頂く", new string[] { "躾けてください" });
            AddYotogi("イカせられる", new string[] { "イかせて", "イっちゃえ" });
            AddYotogi("オナニーさせて頂く", new string[] { "オナニーさせていただきます" });
            AddYotogi("オナニーさせながら", new string[] { "オナニして" });
            AddYotogi("オナニーを問い詰めてもらう", new string[] { "問い詰めて" });
            AddYotogi("おねだりさせるA", new string[] { "おねだりして" });
            AddYotogi("おねだりさせるB", new string[] { "そっちもおねだりして" });
            AddYotogi("お客様との夜伽を告白させる", new string[] { "告白して" });
            AddYotogi("お客様との夜伽を聞く", new string[] { "夜伽どうだった？" });
            AddYotogi("お尻の奥をガンガン突く", new string[] { "尻奥を突く", "ガンガン突く" });
            AddYotogi("キスをさせながら", new string[] { "キスさせる" });
            AddYotogi("くぱぁってする", new string[] { "くぱぁする", "くぱぁってして", "くぱぁして" });
            AddYotogi("グラインドして責める", new string[] { "回して責める" });
            AddYotogi("クリトリスを弄らせる", new string[] { "クリトリス弄って", "クリを弄って" });
            AddYotogi("クリトリスを弄る", new string[] { "クリトリス弄るよ", "クリを弄るよ" });
            AddYotogi("クンニさせて頂く", new string[] { "クンニしてさせてください" });
            AddYotogi("クンニさせる", new string[] { "クンニして" });
            AddYotogi("パイズリさせる", new string[] { "パイズリして" });
            AddYotogi("パンツで苛めて頂く", new string[] { "パンツで苛めてください" });
            AddYotogi("ビッチに誘わせる", new string[] { "誘って" });
            AddYotogi("ぶっかけ外出しさせる", new string[] { "外にぶっかけさせる" });
            AddYotogi("ぶっかけ外出しする", new string[] { "外にぶっかける" });
            AddYotogi("ぶっかけ中出しさせる", new string[] { "中出しさせる", "ぶっかける" });
            AddYotogi("ぶっかけ中出しする", new string[] { "中出しする", "ぶっかけて" });
            AddYotogi("ペニスを握らせる", new string[] { "ペニス握って", "ちんちん握って" });
            AddYotogi("ムリヤリ尻穴に注ぎ込む", new string[] { "無理やり尻出し" });
            AddYotogi("ムリヤリ膣内に注ぎ込む", new string[] { "無理やり中出し" });
            AddYotogi("愛撫させる", new string[] { "愛撫して" });
            AddYotogi("汚いモノを絞って頂く", new string[] { "汚いモノを絞ってください", "絞ってください" });
            AddYotogi("汚い尻を叩いて頂く", new string[] { "汚い尻を叩いてください", "叩いてください" });
            AddYotogi("汚い尻穴を責めて頂く", new string[] { "汚い尻穴を責めてください", "尻穴を責めてください" });
            AddYotogi("奥を責めながら", new string[] { "奥を責める", "奥責めるよ" });
            AddYotogi("奥を責める", new string[] { "奥責めるよ" });
            AddYotogi("押し付けて頂く", new string[] { "押し付けてください" });
            AddYotogi("下手な奉仕だと罵る", new string[] { "下手な奉仕だ" });
            AddYotogi("感想を聞くA", new string[] { "感想を聞く", "感想は？" });
            AddYotogi("感想を聞くB", new string[] { "感想を聞く", "感想は？" });
            AddYotogi("感想を聞くC", new string[] { "感想を聞く", "感想は？" });
            AddYotogi("顔に掛ける&バイブ絶頂", new string[] { "顔とバイブでイって" });
            AddYotogi("詰ってもらう", new string[] { "詰ってください" });
            AddYotogi("逆手で奉仕して頂く", new string[] { "逆手でしてください" });
            AddYotogi("強く奉仕させる", new string[] { "強く奉仕して" });
            AddYotogi("強く奉仕して頂く", new string[] { "強く奉仕してください", "強くしてください" });
            AddYotogi("激しくオナニーさせる", new string[] { "激しくオナニーして" });
            AddYotogi("激しく口を責める", new string[] { "激しく責める" });
            AddYotogi("激しく口を責める&バイブ責め", new string[] { "激しく責める", "激しく口とバイブ責め" });
            AddYotogi("激しく犯させる", new string[] { "激しく犯して" });
            AddYotogi("口に出す&バイブ絶頂", new string[] { "口とバイブでイって" });
            AddYotogi("口を責める&バイブ責め", new string[] { "口とバイブ責め" });
            AddYotogi("口汚く罵らせる", new string[] { "口汚く罵って", "罵って" });
            AddYotogi("口内射精させて頂く", new string[] { "口に出させてください", "口に出します" });
            AddYotogi("喉奥に擦りつけさせる", new string[] { "こすりつけて", "喉奥にこすりつけて", "喉こすって" });
            AddYotogi("喉奥に擦りつける", new string[] { "こすりつけるよ", "喉奥こすりつけるよ", "喉こするよ" });
            AddYotogi("喉奥に擦り付けさせる", new string[] { "こすりつけて", "喉奥にこすりつけて", "喉こすって" });
            AddYotogi("喉奥を責めながらバイブを強くする", new string[] { "バイブを強くする" });
            AddYotogi("喉奥を責めながらローソクを垂らす", new string[] { "ローソクを垂らす" });
            AddYotogi("喉奥を責める", new string[] { "喉奥責めるよ", "喉責めるよ" });
            AddYotogi("三人に丁寧に奉仕させる", new string[] { "三人で丁寧に奉仕して", "三人で丁寧にして" });
            AddYotogi("三人に奉仕させる", new string[] { "三人で奉仕して" });
            AddYotogi("残念だが止めさせて頂く", new string[] { "やめさせていただきます", "やめます" });
            AddYotogi("四つん這い尻舐め", new string[] { "尻舐めして", "お尻舐めて" });
            AddYotogi("子宮をコンコンする", new string[] { "コンコンするよ", "奥コンコンするよ" });
            AddYotogi("指三本で弄らせる", new string[] { "指三本で弄って" });
            AddYotogi("自分の胸を揉んで頂きながら", new string[] { "胸を揉んでください" });
            AddYotogi("実況させる", new string[] { "実況して" });
            AddYotogi("手コキさせる", new string[] { "手コキして" });
            AddYotogi("種付けさせる", new string[] { "種付けする" });
            AddYotogi("尻コキさせる", new string[] { "尻コキして", "お尻でして", "尻でこすって" });
            AddYotogi("尻を叩いて頂く", new string[] { "尻を叩いてください" });
            AddYotogi("尻を揉む", new string[] { "尻を揉むよ" });
            AddYotogi("尻穴を拡げさせながら", new string[] { "尻穴拡げて", "お尻拡げて" });
            AddYotogi("尻穴を拡げながら", new string[] { "尻穴拡げて", "お尻拡げて" });
            AddYotogi("尻穴を責められる", new string[] { "尻穴責めて", "お尻責めて" });
            AddYotogi("尻穴を弄らせながら", new string[] { "尻穴いじって", "お尻いじって" });
            AddYotogi("尻穴を舐めて頂く", new string[] { "尻穴を舐めてください" });
            AddYotogi("責められる", new string[] { "責めて" });
            AddYotogi("絶頂放尿", new string[] { "イきながら漏らして" });
            AddYotogi("丁寧に責められる", new string[] { "丁寧にして" });
            AddYotogi("丁寧に洗わせる", new string[] { "丁寧に洗って" });
            AddYotogi("丁寧に咥えて頂く", new string[] { "丁寧に咥えて" });
            AddYotogi("丁寧に舐めさせる", new string[] { "丁寧に舐めて" });
            AddYotogi("丁寧に舐められる", new string[] { "丁寧に舐めて" });
            AddYotogi("童貞を罵って頂く", new string[] { "童貞を罵ってください" });
            AddYotogi("二人に足で奉仕して頂く", new string[] { "足でしてください" });
            AddYotogi("二人に丁寧に足で奉仕して頂く", new string[] { "足で丁寧にしてください" });
            AddYotogi("乳首を捻り上げる", new string[] { "捻り上げる", "乳首捻るよ" });
            AddYotogi("悲鳴を聞きながら", new string[] { "悲鳴を聞く" });
            AddYotogi("秘部に擦りつける", new string[] { "アソコにこすりつけるよ", "アソコこするよ" });
            AddYotogi("秘部を開かせながら", new string[] { "くぱぁして" });
            AddYotogi("秘部を開く", new string[] { "くぱぁして" });
            AddYotogi("秘部を責めながら", new string[] { "アソコ責めるよ" });
            AddYotogi("非常に激しく犯す", new string[] { "犯しまくる" });
            AddYotogi("服従を誓わせる", new string[] { "服従を誓え" });
            AddYotogi("物凄く激しく責める", new string[] { "物凄く責める" });
            AddYotogi("変態ポーズをとらせる", new string[] { "変態ポーズして" });
            AddYotogi("抱え上げる", new string[] { "だっこするよ" });
            AddYotogi("乱暴に愛撫させる", new string[] { "乱暴に弄らせる", "乱暴に弄って" });
            AddYotogi("乱暴に輪姦させる", new string[] { "乱暴にまわわせる", "乱暴にまわして" });
            AddYotogi("両手で扱いてもらう", new string[] { "両手でしごいて" });
            AddYotogi("両手で奉仕させる", new string[] { "両手でして" });
            AddYotogi("輪姦させる", new string[] { "まわさせる", "まわして" });
            AddYotogi("舐められる", new string[] { "舐めて" });
        }
    }

    public sealed class BuiltInActionDescriptor
    {
        public string Key { get; private set; }
        public VoiceCommandCategory Category { get; private set; }
        public string DefaultDisplayName { get; private set; }
        public Func<VoiceConfigData, string[]> Getter { get; private set; }
        public Action<VoiceConfigData, string[]> Setter { get; private set; }

        public BuiltInActionDescriptor(
            string key,
            VoiceCommandCategory category,
            string defaultDisplayName,
            Func<VoiceConfigData, string[]> getter,
            Action<VoiceConfigData, string[]> setter)
        {
            Key = key;
            Category = category;
            DefaultDisplayName = defaultDisplayName;
            Getter = getter;
            Setter = setter;
        }
    }

    /// <summary>
    /// Typed registry of all built-in string[] voice action properties on VoiceConfigData,
    /// allowing UI phrase editing without reflection.
    /// </summary>
    public static class BuiltInVoiceActions
    {
        public static readonly List<BuiltInActionDescriptor> All;
        private static readonly Dictionary<string, BuiltInActionDescriptor> ByKey;

        static BuiltInVoiceActions()
        {
            All = new List<BuiltInActionDescriptor>
            {
                // System
                new BuiltInActionDescriptor("autoModeOn", VoiceCommandCategory.System, "ADV Auto Mode ON", c => c.autoModeOn, (c, v) => c.autoModeOn = v),
                new BuiltInActionDescriptor("autoModeOff", VoiceCommandCategory.System, "ADV Auto Mode OFF", c => c.autoModeOff, (c, v) => c.autoModeOff = v),
                new BuiltInActionDescriptor("playVoice", VoiceCommandCategory.System, "Replay Latest Voice", c => c.playVoice, (c, v) => c.playVoice = v),
                new BuiltInActionDescriptor("playVoiceBefore", VoiceCommandCategory.System, "Replay Previous Voice", c => c.playVoiceBefore, (c, v) => c.playVoiceBefore = v),
                new BuiltInActionDescriptor("yotogiParamMind", VoiceCommandCategory.System, "Yotogi Mind Recovery (+100)", c => c.yotogiParamMind, (c, v) => c.yotogiParamMind = v),

                // Eye & Head
                new BuiltInActionDescriptor("eyeToCam", VoiceCommandCategory.EyeHead, "Eyes To Camera", c => c.eyeToCam, (c, v) => c.eyeToCam = v),
                new BuiltInActionDescriptor("eyeToFront", VoiceCommandCategory.EyeHead, "Eyes To Front", c => c.eyeToFront, (c, v) => c.eyeToFront = v),
                new BuiltInActionDescriptor("eyeSorashi", VoiceCommandCategory.EyeHead, "Eyes Look Away", c => c.eyeSorashi, (c, v) => c.eyeSorashi = v),
                new BuiltInActionDescriptor("headToCam", VoiceCommandCategory.EyeHead, "Head To Camera", c => c.headToCam, (c, v) => c.headToCam = v),
                new BuiltInActionDescriptor("headToFront", VoiceCommandCategory.EyeHead, "Head To Front", c => c.headToFront, (c, v) => c.headToFront = v),
                new BuiltInActionDescriptor("headSorashi", VoiceCommandCategory.EyeHead, "Head Look Away", c => c.headSorashi, (c, v) => c.headSorashi = v),

                // Standard Clothing
                new BuiltInActionDescriptor("dressAll", VoiceCommandCategory.Clothing, "Dress All", c => c.dressAll, (c, v) => c.dressAll = v),
                new BuiltInActionDescriptor("undressAll", VoiceCommandCategory.Clothing, "Undress All (Nude)", c => c.undressAll, (c, v) => c.undressAll = v),
                new BuiltInActionDescriptor("undressWear", VoiceCommandCategory.Clothing, "Undress Outerwear (To Underwear)", c => c.undressWear, (c, v) => c.undressWear = v),
                new BuiltInActionDescriptor("dressTop", VoiceCommandCategory.Clothing, "Dress Top", c => c.dressTop, (c, v) => c.dressTop = v),
                new BuiltInActionDescriptor("undressTop", VoiceCommandCategory.Clothing, "Undress Top", c => c.undressTop, (c, v) => c.undressTop = v),
                new BuiltInActionDescriptor("dressBottom", VoiceCommandCategory.Clothing, "Dress Bottom", c => c.dressBottom, (c, v) => c.dressBottom = v),
                new BuiltInActionDescriptor("undressBottom", VoiceCommandCategory.Clothing, "Undress Bottom", c => c.undressBottom, (c, v) => c.undressBottom = v),
                new BuiltInActionDescriptor("dressMizugi", VoiceCommandCategory.Clothing, "Dress Swimsuit", c => c.dressMizugi, (c, v) => c.dressMizugi = v),
                new BuiltInActionDescriptor("undressMizugi", VoiceCommandCategory.Clothing, "Undress Swimsuit", c => c.undressMizugi, (c, v) => c.undressMizugi = v),
                new BuiltInActionDescriptor("dressUnderWear", VoiceCommandCategory.Clothing, "Dress Underwear", c => c.dressUnderWear, (c, v) => c.dressUnderWear = v),
                new BuiltInActionDescriptor("undressUnderWear", VoiceCommandCategory.Clothing, "Undress Underwear", c => c.undressUnderWear, (c, v) => c.undressUnderWear = v),
                new BuiltInActionDescriptor("dressBra", VoiceCommandCategory.Clothing, "Dress Bra", c => c.dressBra, (c, v) => c.dressBra = v),
                new BuiltInActionDescriptor("undressBra", VoiceCommandCategory.Clothing, "Undress Bra", c => c.undressBra, (c, v) => c.undressBra = v),
                new BuiltInActionDescriptor("dressPants", VoiceCommandCategory.Clothing, "Dress Panties", c => c.dressPants, (c, v) => c.dressPants = v),
                new BuiltInActionDescriptor("undressPants", VoiceCommandCategory.Clothing, "Undress Panties", c => c.undressPants, (c, v) => c.undressPants = v),
                new BuiltInActionDescriptor("dressStkg", VoiceCommandCategory.Clothing, "Dress Stockings", c => c.dressStkg, (c, v) => c.dressStkg = v),
                new BuiltInActionDescriptor("undressStkg", VoiceCommandCategory.Clothing, "Undress Stockings", c => c.undressStkg, (c, v) => c.undressStkg = v),
                new BuiltInActionDescriptor("dressShoes", VoiceCommandCategory.Clothing, "Dress Shoes", c => c.dressShoes, (c, v) => c.dressShoes = v),
                new BuiltInActionDescriptor("undressShoes", VoiceCommandCategory.Clothing, "Undress Shoes", c => c.undressShoes, (c, v) => c.undressShoes = v),
                new BuiltInActionDescriptor("dressAcc", VoiceCommandCategory.Clothing, "Dress Accessories", c => c.dressAcc, (c, v) => c.dressAcc = v),
                new BuiltInActionDescriptor("undressAcc", VoiceCommandCategory.Clothing, "Undress Accessories", c => c.undressAcc, (c, v) => c.undressAcc = v),

                // Half-Undress / Shift / Mekure / Porori
                new BuiltInActionDescriptor("modoshiPants", VoiceCommandCategory.Clothing, "Reset Panties Shift", c => c.modoshiPants, (c, v) => c.modoshiPants = v),
                new BuiltInActionDescriptor("zurashiPants", VoiceCommandCategory.Clothing, "Shift Panties Aside", c => c.zurashiPants, (c, v) => c.zurashiPants = v),
                new BuiltInActionDescriptor("mekureFront", VoiceCommandCategory.Clothing, "Lift Skirt Front", c => c.mekureFront, (c, v) => c.mekureFront = v),
                new BuiltInActionDescriptor("mekureBack", VoiceCommandCategory.Clothing, "Lift Skirt Back", c => c.mekureBack, (c, v) => c.mekureBack = v),
                new BuiltInActionDescriptor("mekureReset", VoiceCommandCategory.Clothing, "Reset Skirt Lift", c => c.mekureReset, (c, v) => c.mekureReset = v),
                new BuiltInActionDescriptor("pororiTop", VoiceCommandCategory.Clothing, "Top Slip / Hadake", c => c.pororiTop, (c, v) => c.pororiTop = v),
                new BuiltInActionDescriptor("pororiTopReset", VoiceCommandCategory.Clothing, "Reset Top Slip / Hadake", c => c.pororiTopReset, (c, v) => c.pororiTopReset = v),
                new BuiltInActionDescriptor("pororiBottom", VoiceCommandCategory.Clothing, "Pull Panties Down", c => c.pororiBottom, (c, v) => c.pororiBottom = v),
                new BuiltInActionDescriptor("pororiBottomReset", VoiceCommandCategory.Clothing, "Pull Panties Up", c => c.pororiBottomReset, (c, v) => c.pororiBottomReset = v),

                // Extra Accessories
                new BuiltInActionDescriptor("dressAccXXX", VoiceCommandCategory.Clothing, "Dress Acc XXX", c => c.dressAccXXX, (c, v) => c.dressAccXXX = v),
                new BuiltInActionDescriptor("undressAccXXX", VoiceCommandCategory.Clothing, "Undress Acc XXX", c => c.undressAccXXX, (c, v) => c.undressAccXXX = v),
                new BuiltInActionDescriptor("dressAccShippo", VoiceCommandCategory.Clothing, "Dress Acc Tail", c => c.dressAccShippo, (c, v) => c.dressAccShippo = v),
                new BuiltInActionDescriptor("undressAccShippo", VoiceCommandCategory.Clothing, "Undress Acc Tail", c => c.undressAccShippo, (c, v) => c.undressAccShippo = v),
                new BuiltInActionDescriptor("dressAccVag", VoiceCommandCategory.Clothing, "Dress Acc Vag", c => c.dressAccVag, (c, v) => c.dressAccVag = v),
                new BuiltInActionDescriptor("undressAccVag", VoiceCommandCategory.Clothing, "Undress Acc Vag", c => c.undressAccVag, (c, v) => c.undressAccVag = v),
                new BuiltInActionDescriptor("dressAccAnl", VoiceCommandCategory.Clothing, "Dress Acc Anl", c => c.dressAccAnl, (c, v) => c.dressAccAnl = v),
                new BuiltInActionDescriptor("undressAccAnl", VoiceCommandCategory.Clothing, "Undress Acc Anl", c => c.undressAccAnl, (c, v) => c.undressAccAnl = v),
                new BuiltInActionDescriptor("dressAccSenaka", VoiceCommandCategory.Clothing, "Dress Acc Back", c => c.dressAccSenaka, (c, v) => c.dressAccSenaka = v),
                new BuiltInActionDescriptor("undressAccSenaka", VoiceCommandCategory.Clothing, "Undress Acc Back", c => c.undressAccSenaka, (c, v) => c.undressAccSenaka = v),
                new BuiltInActionDescriptor("dressAccHeso", VoiceCommandCategory.Clothing, "Dress Acc Navel", c => c.dressAccHeso, (c, v) => c.dressAccHeso = v),
                new BuiltInActionDescriptor("undressAccHeso", VoiceCommandCategory.Clothing, "Undress Acc Navel", c => c.undressAccHeso, (c, v) => c.undressAccHeso = v),
                new BuiltInActionDescriptor("dressAccHana", VoiceCommandCategory.Clothing, "Dress Acc Nose", c => c.dressAccHana, (c, v) => c.dressAccHana = v),
                new BuiltInActionDescriptor("undressAccHana", VoiceCommandCategory.Clothing, "Undress Acc Nose", c => c.undressAccHana, (c, v) => c.undressAccHana = v),
                new BuiltInActionDescriptor("dressAccAshi", VoiceCommandCategory.Clothing, "Dress Acc Ankle", c => c.dressAccAshi, (c, v) => c.dressAccAshi = v),
                new BuiltInActionDescriptor("undressAccAshi", VoiceCommandCategory.Clothing, "Undress Acc Ankle", c => c.undressAccAshi, (c, v) => c.undressAccAshi = v),

                // Man
                new BuiltInActionDescriptor("manShowChinko", VoiceCommandCategory.Clothing, "Man Show Chinko", c => c.manShowChinko, (c, v) => c.manShowChinko = v),
                new BuiltInActionDescriptor("manHideChinko", VoiceCommandCategory.Clothing, "Man Hide Chinko", c => c.manHideChinko, (c, v) => c.manHideChinko = v),
                new BuiltInActionDescriptor("manDressAll", VoiceCommandCategory.Clothing, "Man Dress All (2.5)", c => c.manDressAll, (c, v) => c.manDressAll = v),
                new BuiltInActionDescriptor("manUndressAll", VoiceCommandCategory.Clothing, "Man Undress All (2.5)", c => c.manUndressAll, (c, v) => c.manUndressAll = v),
                new BuiltInActionDescriptor("manUndressWear", VoiceCommandCategory.Clothing, "Man Undress Wear (2.5)", c => c.manUndressWear, (c, v) => c.manUndressWear = v),
                new BuiltInActionDescriptor("manDressPants", VoiceCommandCategory.Clothing, "Man Dress Pants (2.5)", c => c.manDressPants, (c, v) => c.manDressPants = v),
                new BuiltInActionDescriptor("manUndressPants", VoiceCommandCategory.Clothing, "Man Undress Pants (2.5)", c => c.manUndressPants, (c, v) => c.manUndressPants = v),
                new BuiltInActionDescriptor("manDressShoes", VoiceCommandCategory.Clothing, "Man Dress Shoes (2.5)", c => c.manDressShoes, (c, v) => c.manDressShoes = v),
                new BuiltInActionDescriptor("manUndressShoes", VoiceCommandCategory.Clothing, "Man Undress Shoes (2.5)", c => c.manUndressShoes, (c, v) => c.manUndressShoes = v),
            };

            ByKey = new Dictionary<string, BuiltInActionDescriptor>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < All.Count; i++)
            {
                ByKey[All[i].Key] = All[i];
            }
        }

        public static bool TryGet(string actionKey, out BuiltInActionDescriptor descriptor)
        {
            descriptor = null;
            if (CompatHelpers.IsNullOrWhiteSpace(actionKey)) return false;
            return ByKey.TryGetValue(actionKey.Trim(), out descriptor);
        }
    }
}
