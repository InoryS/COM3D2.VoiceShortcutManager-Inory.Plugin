using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Config
{
    public class VymVoiceInfo
    {
        public string value;
        public string value2;
        public string[] voice;

        public VymVoiceInfo()
        {
        }

        public VymVoiceInfo(string value, string[] voice)
        {
            this.value = value;
            this.voice = voice;
        }

        public VymVoiceInfo(string value, string value2, string[] voice)
        {
            this.value = value;
            this.value2 = value2;
            this.voice = voice;
        }
    }

    public class VymMoveInfo
    {
        public Vector3 move;
        public bool useMoveValue;
        public string[] voice;

        public VymMoveInfo()
        {
        }

        public VymMoveInfo(Vector3 move, bool useMoveValue, string[] voice)
        {
            this.move = move;
            this.useMoveValue = useMoveValue;
            this.voice = voice;
        }
    }

    public class VymFaceMotionInfo
    {
        public string face;
        public string blend;
        public string[] tags;
        public string[] motion;
        public string loop;
        public string voiceSet;
        public string[] voice;

        public VymFaceMotionInfo()
        {
        }

        public VymFaceMotionInfo(string[] voice)
        {
            this.voice = voice;
        }

        public VymFaceMotionInfo addFace(string face, string blend)
        {
            this.face = face;
            this.blend = blend;
            return this;
        }

        public VymFaceMotionInfo addFaceTag(string[] tags)
        {
            this.tags = tags;
            return this;
        }

        public VymFaceMotionInfo addMotion(string[] motion, bool loop)
        {
            this.motion = motion;
            this.loop = loop ? "true" : "false";
            return this;
        }

        public VymFaceMotionInfo addVoiceSet(string voiceSet)
        {
            this.voiceSet = voiceSet;
            return this;
        }
    }

    public class VymConfigInfo
    {
        public string name;
        public string value;
        public bool init;
        public string[] voice;

        public VymConfigInfo()
        {
        }

        public VymConfigInfo(string name, string value, bool init, string[] voice)
        {
            this.name = name;
            this.value = value;
            this.init = init;
            this.voice = voice;
        }
    }

    [XmlRoot("VymConfig")]
    public class VymConfigData
    {
        public VymConfigData()
        {
        }

        public VymConfigInfo[] vymConfig =
        {
            new VymConfigInfo("mainGuiFlag", "1", false, new string[] { "リモコン表示" }),
            new VymConfigInfo("mainGuiFlag", "0", false, new string[] { "リモコン非表示" }),
            new VymConfigInfo("osawariEnabled", "true", false, new string[] { "おさわり開始", "おさわり有効" }),
            new VymConfigInfo("osawariEnabled", "false", false, new string[] { "おさわり終了", "おさわり無効" }),
            new VymConfigInfo("vrCameraMoveLimit", "true", false, new string[] { "最短制限" }),
            new VymConfigInfo("vrCameraMoveLimit", "false", false, new string[] { "最短制限解除" }),
        };

        public string[] vymSelectFrontMaid = { "正面のメイド" };

        public VymVoiceInfo[] vymSelectMaidName = { };

        public string[] vymPrevMaid = { "前のメイド" };
        public string[] vymNextMaid = { "次のメイド" };
        public string[] vymLeftMaid = { "左のメイド" };
        public string[] vymRightMaid = { "右のメイド" };

        public VymVoiceInfo[] vymMaidLink =
        {
            new VymVoiceInfo("all", new string[] { "全リンク" }),
            new VymVoiceInfo("null", new string[] { "リンク解除" }),
            new VymVoiceInfo("left", new string[] { "左とリンク" }),
            new VymVoiceInfo("right", new string[] { "右とリンク" }),
            new VymVoiceInfo("sync", new string[] { "モーション同期", "同期する" }),
        };

        public VymMoveInfo[] vymCamMove =
        {
            new VymMoveInfo(new Vector3(+1f, 0f, 0f), true, new string[] { "右に移動" }),
            new VymMoveInfo(new Vector3(-1f, 0f, 0f), true, new string[] { "左に移動" }),
            new VymMoveInfo(new Vector3(0f, +1f, 0f), true, new string[] { "上に移動" }),
            new VymMoveInfo(new Vector3(0f, -1f, 0f), true, new string[] { "下に移動" }),
            new VymMoveInfo(new Vector3(0f, 0f, +1f), true, new string[] { "前に移動" }),
            new VymMoveInfo(new Vector3(0f, 0f, -1f), true, new string[] { "後ろに移動" }),
            new VymMoveInfo(new Vector3(+0.05f, 0f, 0f), false, new string[] { "5センチ右" }),
            new VymMoveInfo(new Vector3(-0.05f, 0f, 0f), false, new string[] { "5センチ左" }),
            new VymMoveInfo(new Vector3(0f, +0.05f, 0f), false, new string[] { "5センチ上" }),
            new VymMoveInfo(new Vector3(0f, -0.05f, 0f), false, new string[] { "5センチ下" }),
            new VymMoveInfo(new Vector3(0f, 0f, +0.05f), false, new string[] { "5センチ前" }),
            new VymMoveInfo(new Vector3(0f, 0f, -0.05f), false, new string[] { "5センチ後ろ" }),
        };

        public VymVoiceInfo[] vymCamDistance =
        {
            new VymVoiceInfo("-25%", new string[] { "近づく" }),
            new VymVoiceInfo("+25%", new string[] { "離れる" }),
        };

        public string[] vymCamFront = { "メイド正面" };
        public string[] vymCamBack = { "メイド背面", "メイドの後ろ" };

        public VymVoiceInfo[] vymCamTarget =
        {
            new VymVoiceInfo("0.3", "1", new string[] { "顔の前" }),
            new VymVoiceInfo("0.3", "-1", new string[] { "顔の後ろ", "頭の後ろ" }),
            new VymVoiceInfo("0.4", "2", new string[] { "胸の前" }),
            new VymVoiceInfo("0.4", "-2", new string[] { "胸の後ろ", "背中の前" }),
            new VymVoiceInfo("0.3", "3", new string[] { "腰の前" }),
            new VymVoiceInfo("0.3", "-3", new string[] { "腰の後ろ", "尻の前" }),
        };

        public VymVoiceInfo[] vymCamManHead =
        {
            new VymVoiceInfo("-1", "1", new string[] { "男に移動", "男の位置" }),
            new VymVoiceInfo("-1", "0", new string[] { "男視点" }),
            new VymVoiceInfo("0", "0", new string[] { "ご主人様視点" }),
        };

        public VymVoiceInfo[] vymFps =
        {
            new VymVoiceInfo("0", new string[] { "一人称解除", "一人称終了", "FPS解除", "FPS終了" }),
            new VymVoiceInfo("1", new string[] { "一人称開始", "FPS開始" }),
        };

        public VymVoiceInfo[] vymFollow =
        {
            new VymVoiceInfo("0", new string[] { "メイド固定解除", "固定解除" }),
            new VymVoiceInfo("1", new string[] { "メイド固定" }),
        };

        public VymVoiceInfo[] vymLookPoint =
        {
            new VymVoiceInfo("0", new string[] { "胸に固定" }),
            new VymVoiceInfo("1", new string[] { "顔に固定" }),
            new VymVoiceInfo("2", new string[] { "腰に固定" }),
            new VymVoiceInfo("10", new string[] { "アングル固定" }),
            new VymVoiceInfo("-10", new string[] { "アングル解除" }),
        };

        public VymVoiceInfo[] vymBoneHitHeight =
        {
            new VymVoiceInfo("-1", new string[] { "地面下げる" }),
            new VymVoiceInfo("+1", new string[] { "地面上げる" }),
            new VymVoiceInfo("0", new string[] { "地面ゼロ" }),
        };

        public VymVoiceInfo[] vymCollider =
        {
            new VymVoiceInfo("hairR,hairT", "true", new string[] { "コライダー有効" }),
            new VymVoiceInfo("hairR,hairT", "false", new string[] { "コライダー無効" }),
        };

        public VymVoiceInfo[] vymExcite =
        {
            new VymVoiceInfo("-100", new string[] { "興奮下げる" }),
            new VymVoiceInfo("+100", new string[] { "興奮上げる", "興奮して" }),
            new VymVoiceInfo("0", new string[] { "興奮なし" }),
        };

        public VymVoiceInfo[] vymManVisible =
        {
            new VymVoiceInfo("1", new string[] { "ご主人様表示" }),
            new VymVoiceInfo("-1", new string[] { "ご主人様非表示" }),
            new VymVoiceInfo("2", new string[] { "モブ表示" }),
            new VymVoiceInfo("-255", new string[] { "男非表示" }),
            new VymVoiceInfo("-254", new string[] { "モブ非表示" }),
        };

        public VymVoiceInfo[] vymSyasei =
        {
            new VymVoiceInfo("1", new string[] { "射精する" }),
            new VymVoiceInfo("2", new string[] { "モブ射精" }),
            new VymVoiceInfo("255", new string[] { "全員射精" }),
            new VymVoiceInfo("+255", new string[] { "射精ロック" }),
            new VymVoiceInfo("-255", new string[] { "射精ロック解除" }),
        };

        public VymVoiceInfo[] vymFukitori =
        {
            new VymVoiceInfo("0", new string[] { "拭き取り" }),
            new VymVoiceInfo("1", new string[] { "顔拭き取り", "顔を拭く" }),
            new VymVoiceInfo("2", new string[] { "体拭き取り", "体を拭く" }),
        };

        public VymVoiceInfo[] vymStartNyo =
        {
            new VymVoiceInfo("0", new string[] { "おしっこして", "おしっこかけて", "漏らして" }),
            new VymVoiceInfo("1", new string[] { "全員おしっこ" }),
            new VymVoiceInfo("2", new string[] { "同時におしっこ" }),
        };

        public VymVoiceInfo[] vymStartSio =
        {
            new VymVoiceInfo("0", new string[] { "潮吹き", "潮吹いて" }),
            new VymVoiceInfo("1", new string[] { "全員潮吹き" }),
            new VymVoiceInfo("2", new string[] { "同時に潮吹き" }),
        };

        public VymVoiceInfo[] vymVibe =
        {
            new VymVoiceInfo("0", new string[] { "バイブOFF", "バイブ停止", "停止", "バイブ抜く" }),
            new VymVoiceInfo("1", new string[] { "バイブON", "バイブ入れる", "バイブ弱", "バイブ弱く" }),
            new VymVoiceInfo("2", new string[] { "バイブ強", "バイブ強く" }),
        };

        public VymVoiceInfo[] vymVibeAuto =
        {
            new VymVoiceInfo("+1", new string[] { "バイブオート" }),
            new VymVoiceInfo("1", new string[] { "バイブじっくり" }),
            new VymVoiceInfo("2", new string[] { "バイブ激しく" }),
            new VymVoiceInfo("3", new string[] { "バイブほどほど" }),
        };

        public VymVoiceInfo[] vymKupa =
        {
            new VymVoiceInfo("0", new string[] { "あそこ閉じる", "おまんこ閉じる" }),
            new VymVoiceInfo("60", new string[] { "くぱぁ", "くぱぁする", "くぱぁして", "あそこひらく", "おまんこひらく" }),
            new VymVoiceInfo("+20", new string[] { "あそこ拡げる", "おまんこ拡げる", "あそこ拡げて", "おまんこ拡げて" }),
            new VymVoiceInfo("-20", new string[] { "あそこ閉める", "おまんこ閉める", "あそこ締めて", "おまんこ締めて" }),
        };

        public VymVoiceInfo[] vymAnal =
        {
            new VymVoiceInfo("0", new string[] { "アナル閉じる" }),
            new VymVoiceInfo("60", new string[] { "アナルくぱぁ", "アナルひらく" }),
            new VymVoiceInfo("+20", new string[] { "アナル拡げる", "アナル拡げて" }),
            new VymVoiceInfo("-20", new string[] { "アナル閉める", "アナル締めて" }),
        };

        public VymVoiceInfo[] vymBokki =
        {
            new VymVoiceInfo("0", new string[] { "クリ最小" }),
            new VymVoiceInfo("100", new string[] { "クリ最大" }),
            new VymVoiceInfo("+30", new string[] { "クリ大きく", "クリ拡大", "クリぼっき" }),
            new VymVoiceInfo("-30", new string[] { "クリ小さく", "クリ縮小" }),
        };

        public VymVoiceInfo[] vymUnzip =
        {
            new VymVoiceInfo("om_aibu_hibu_1_f", new string[] { "愛撫" }),
            new VymVoiceInfo("om_seijyoui_1_f", new string[] { "正常位" }),
            new VymVoiceInfo("manguri_1_f", new string[] { "まんぐり" }),
            new VymVoiceInfo("om_taimenkijyoui_1_f", new string[] { "対面騎乗位" }),
            new VymVoiceInfo("kijyoui_sumata_1_f", new string[] { "騎乗位素股" }),
            new VymVoiceInfo("om_taimenzai_1_f", new string[] { "対面座位" }),
            new VymVoiceInfo("om_kouhaii_1_f", new string[] { "こうはいい" }),
            new VymVoiceInfo("ritui_1_f", new string[] { "りつい" }),
            new VymVoiceInfo("haimenritui_1_f", new string[] { "背面立位" }),
            new VymVoiceInfo("sokui_1_f", new string[] { "そくい" }),
            new VymVoiceInfo("haimen_kijyoui_1_f", new string[] { "背面騎乗位" }),
            new VymVoiceInfo("haimenzai2_1_f", new string[] { "背面座位" }),
            new VymVoiceInfo("ekiben_1_f", new string[] { "駅弁" }),
            new VymVoiceInfo("haimenekiben_1_f", new string[] { "背面駅弁" }),
            new VymVoiceInfo("sukebeisu_sex_1_f", new string[] { "スケベ椅子" }),
            new VymVoiceInfo("tikan_aibu_1_f", new string[] { "痴漢" }),
            new VymVoiceInfo("tikan_sex_1_f", new string[] { "痴漢挿入" }),
            new VymVoiceInfo("ganmenkijyoui_1_f", new string[] { "顔面騎乗位" }),
            new VymVoiceInfo("sixnine_1_f", new string[] { "シックスナイン" }),
            new VymVoiceInfo("fera_mzi_1_f", new string[] { "フェラえむじ", "しゃがみフェラ" }),
            new VymVoiceInfo("om_fera_ir_1_f", new string[] { "フェライラマ", "イラマチオ" }),
            new VymVoiceInfo("asikoki_1_f", new string[] { "足こき" }),
            new VymVoiceInfo("paizuri_1_f", new string[] { "パイズリ" }),
            new VymVoiceInfo("paizuri_fera_1_f", new string[] { "パイズリフェラ" }),
            new VymVoiceInfo("om_onani_1_f", new string[] { "オナニー" }),
            new VymVoiceInfo("om_fera_onani_1_f", new string[] { "フェラオナニー" }),
            new VymVoiceInfo("wfera_1_f", new string[] { "ダブルフェラ" }),
            new VymVoiceInfo("wasikoki_1_f", new string[] { "ダブル足こき" }),
            new VymVoiceInfo("harem_housi_1_f", new string[] { "ハーレム奉仕" }),
            new VymVoiceInfo("ran3p_seijyoui_kuti_1_f", new string[] { "乱交3P" }),
            new VymVoiceInfo("ran3p_2ana_1_f", new string[] { "乱交にけつ", "乱交にあな" }),
        };

        public VymVoiceInfo[] vymUnzipDerive =
        {
            new VymVoiceInfo(null, new string[] { "基本体位" }),
            new VymVoiceInfo("_gr", new string[] { "グラインドに変更", "グラインドして" }),
            new VymVoiceInfo("_daki,_kakae", new string[] { "抱きに変更", "抱える" }),
            new VymVoiceInfo("_hold", new string[] { "ホールドに変更", "ホールドして" }),
            new VymVoiceInfo("_69", new string[] { "シックスナインに変更" }),
            new VymVoiceInfo("_kiss", new string[] { "キスに変更", "キスする" }),
            new VymVoiceInfo("_aibu,_hibu_aibu", new string[] { "愛撫に変更", "愛撫する" }),
            new VymVoiceInfo("_momi,_ryoumomi", new string[] { "揉みに変更", "おっぱい揉む" }),
            new VymVoiceInfo("_kuti,_kutiosae,_kutifusagu", new string[] { "口に変更" }),
            new VymVoiceInfo("_cli", new string[] { "クリに変更", "クリさわる" }),
            new VymVoiceInfo("_hibu,_maeyubi,_hibuhiraki", new string[] { "秘部に変更", "あそこさわる" }),
            new VymVoiceInfo("_siri,_siriyubi", new string[] { "尻に変更", "尻さわる" }),
            new VymVoiceInfo("_name", new string[] { "舐めに変更", "舐めて" }),
            new VymVoiceInfo("_fera", new string[] { "フェラに変更", "フェラして" }),
            new VymVoiceInfo("_tekoki", new string[] { "手こきに変更", "手こきして" }),
        };

        public VymVoiceInfo[] vymUnzipRandom =
        {
            new VymVoiceInfo("ems_オナニーセット", new string[] { "オナニーセット" }),
            new VymVoiceInfo("ems_正常位セット", new string[] { "正常位セット" }),
        };

        public VymVoiceInfo[] vymUnzipChange =
        {
            new VymVoiceInfo("-1", new string[] { "前のモーション", "前の体位" }),
            new VymVoiceInfo("1", new string[] { "次のモーション", "次の体位", "体位変更" }),
            new VymVoiceInfo("2", new string[] { "カテゴリ変更" }),
            new VymVoiceInfo("-3", new string[] { "前のモーションセット" }),
            new VymVoiceInfo("3", new string[] { "次のモーションセット", "モーションセット変更" }),
        };

        public VymVoiceInfo[] vymRemoveMotion =
        {
            new VymVoiceInfo("false", new string[] { "抜く", "ちんこ抜く", "待機" }),
            new VymVoiceInfo("true", new string[] { "抜いて射精", "抜いて出す", "抜いてかける" }),
        };

        public string[] vymInsertMotion = { "入れる", "ちんこ入れる", "挿入", "再挿入" };
        public string[] vymSumataMotion = { "素股", "素股して" };

        public VymVoiceInfo[] vymAnalMode =
        {
            new VymVoiceInfo("false", new string[] { "前を使う", "前に入れる" }),
            new VymVoiceInfo("true", new string[] { "後ろを使う", "後ろに入れる" }),
        };

        public VymVoiceInfo[] vymVoiceSet =
        {
            new VymVoiceInfo(null, new string[] { "ボイスセット解除" }),
            new VymVoiceInfo("evs_オナニー(初々)_連動", new string[] { "オナニーボイス" }),
            new VymVoiceInfo("evs_オナニー(慣れ)_連動", new string[] { "オナニーボイス慣れ" }),
            new VymVoiceInfo("evs_オナニー(結婚)_連動", new string[] { "オナニーボイス結婚" }),
            new VymVoiceInfo("evs_愛撫(初々)_連動", new string[] { "愛撫ボイス" }),
            new VymVoiceInfo("evs_愛撫(慣れ)_連動", new string[] { "愛撫ボイス慣れ" }),
            new VymVoiceInfo("evs_愛撫(結婚)_連動", new string[] { "愛撫ボイス結婚" }),
            new VymVoiceInfo("evs_素股(初々)_連動", new string[] { "素股ボイス" }),
            new VymVoiceInfo("evs_素股(慣れ)_連動", new string[] { "素股ボイス慣れ" }),
            new VymVoiceInfo("evs_素股(結婚)_連動", new string[] { "素股ボイス結婚" }),
            new VymVoiceInfo("evs_挿入(初々)_連動", new string[] { "挿入ボイス" }),
            new VymVoiceInfo("evs_挿入(慣れ)_連動", new string[] { "挿入ボイス慣れ" }),
            new VymVoiceInfo("evs_挿入(結婚)_連動", new string[] { "挿入ボイス結婚" }),
            new VymVoiceInfo("evs_挿入事後(中出し)", new string[] { "事後中出しボイス", "中出しボイス" }),
        };

        public VymVoiceInfo[] vymKissVoiceSet =
        {
            new VymVoiceInfo(null, new string[] { "キスボイス解除" }),
            new VymVoiceInfo("evs_キス(初々)", new string[] { "キスボイス" }),
            new VymVoiceInfo("evs_キス(慣れ)", new string[] { "キスボイス慣れ" }),
            new VymVoiceInfo("evs_キス(結婚)", new string[] { "キスボイス結婚" }),
            new VymVoiceInfo("evs_キス(嫌悪)", new string[] { "キスボイス嫌悪" }),
            new VymVoiceInfo("evs_キス(初々)_客", new string[] { "キスボイス客" }),
            new VymVoiceInfo("evs_キス(慣れ)_客", new string[] { "キスボイス慣れ客" }),
            new VymVoiceInfo("evs_キス(嫌悪)_客", new string[] { "キスボイス嫌悪客" }),
        };

        public VymFaceMotionInfo[] vymFaceMotion =
        {
            new VymFaceMotionInfo(new string[] { "普通の顔" }).addFace("通常", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "微笑み", "微笑んで" }).addFace("微笑み", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "優しさ", "優しい顔" }).addFace("優しさ", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "にっこり" }).addFace("にっこり", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "笑って" }).addFace("笑顔", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "怒って" }).addFace("少し怒り", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "泣いて" }).addFace("泣き", "頬０涙１"),
            new VymFaceMotionInfo(new string[] { "拗ねて" }).addFace("拗ね", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "ジト目" }).addFace("ダンスジト目", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "キス顔" }).addFace("接吻", "頬１涙０"),
            new VymFaceMotionInfo(new string[] { "閉じ目" }).addFace("閉じ目", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "困った顔" }).addFace("困った", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "びっくり顔" }).addFace("びっくり", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "恥ずかしい顔" }).addFace("恥ずかしい", "頬１涙０"),
            new VymFaceMotionInfo(new string[] { "発情顔" }).addFace("発情", "頬２涙０"),
            new VymFaceMotionInfo(new string[] { "エロ顔" }).addFace("エロ通常２", null),
            new VymFaceMotionInfo(new string[] { "エロ興奮", "興奮顔" }).addFace("エロ興奮３", null),
            new VymFaceMotionInfo(new string[] { "エロ羞恥", "羞恥顔" }).addFace("エロ羞恥１", null),
            new VymFaceMotionInfo(new string[] { "エロ期待" }).addFace("エロ期待", null),
            new VymFaceMotionInfo(new string[] { "エロ怯え" }).addFace("エロ怯え", null),
            new VymFaceMotionInfo(new string[] { "エロ舐め" }).addFace("エロ舐め愛情", null),
            new VymFaceMotionInfo(new string[] { "頬染める" }).addFace(null, "頬１"),
            new VymFaceMotionInfo(new string[] { "頬染めない", "頬戻す" }).addFace(null, "頬０"),
            new VymFaceMotionInfo(new string[] { "涙出す" }).addFace(null, "涙１"),
            new VymFaceMotionInfo(new string[] { "涙拭く" }).addFace(null, "涙０"),
            new VymFaceMotionInfo(new string[] { "よだれ" }).addFace(null, "よだれ"),
            new VymFaceMotionInfo(new string[] { "よだれ拭く", "よだれ無し" }).addFace(null, ""),

            new VymFaceMotionInfo(new string[] { "普通の目", "目戻して" }).addFaceTag(new string[]
                { "eyeclose:0", "eyeclose2:0", "eyeclose3:0", "eyeclose6:0", "eyebig:0", "hitomis:0", "hitomih:0" }),
            new VymFaceMotionInfo(new string[] { "目を開けて" }).addFaceTag(new string[]
                { "eyeclose:0", "eyeclose2:0", "eyeclose3:0", "eyeclose6:0", "eyebig:0" }),
            new VymFaceMotionInfo(new string[] { "見開いて" }).addFaceTag(new string[]
                { "eyeclose:0", "eyeclose2:0", "eyebig:100" }),
            new VymFaceMotionInfo(new string[] { "目を閉じて", "目をつぶって" }).addFaceTag(new string[]
                { "eyeclose:100", "eyeclose2:0", "eyeclose3:0", "eyeclose6:0", "eyebig:0" }),
            new VymFaceMotionInfo(new string[] { "目をにっこり" }).addFaceTag(new string[]
                { "eyeclose:0", "eyeclose2:100", "eyebig:0" }),
            new VymFaceMotionInfo(new string[] { "少し目を開けて" }).addFaceTag(new string[]
                { "eyeclose:-10", "eyeclose2:-10" }),
            new VymFaceMotionInfo(new string[] { "少し目を閉じて", "目を細めて" }).addFaceTag(new string[]
                { "eyeclose:+10", "eyeclose2:-10", "eyebig:0" }),
            new VymFaceMotionInfo(new string[] { "少しにっこり" }).addFaceTag(new string[]
                { "eyeclose:-10", "eyeclose2:+10", "eyebig:0" }),
            new VymFaceMotionInfo(new string[] { "ウインク" }).addFaceTag(new string[]
                { "eyeclose:0", "eyeclose2:0", "eyeclose3:0", "eyeclose6:100", "eyebig:0" }),
            new VymFaceMotionInfo(new string[] { "口を閉じて" }).addFaceTag(new string[]
            {
                "mouthup:25", "moutha:0", "mouthi:0", "mouthc:0", "mouthdw:0", "mouthhe:0", "mouths:0", "mouthuphalf:0",
                "toothoff:0", "tangopen:0", "tangout:0", "tangup:0"
            }),
            new VymFaceMotionInfo(new string[] { "口を開けて", "口をひらいて" }).addFaceTag(new string[]
            {
                "mouthup:0", "moutha:100", "mouthi:0", "mouthc:0", "mouthdw:0", "mouthhe:0", "mouths:0",
                "mouthuphalf:0", "toothoff:0", "tangopen:0", "tangout:0", "tangup:0"
            }),
            new VymFaceMotionInfo(new string[] { "少し口を開けて" }).addFaceTag(new string[] { "moutha:+10" }),
            new VymFaceMotionInfo(new string[] { "少し口を閉じて" }).addFaceTag(new string[] { "moutha:-10" }),
            new VymFaceMotionInfo(new string[] { "口角上げて" }).addFaceTag(new string[] { "mouthup:+25" }),
            new VymFaceMotionInfo(new string[] { "口角下げて" }).addFaceTag(new string[] { "mouthup:-25" }),
            new VymFaceMotionInfo(new string[] { "口角戻して" }).addFaceTag(new string[] { "mouthup:0" }),
            new VymFaceMotionInfo(new string[] { "口細めて" }).addFaceTag(new string[] { "mouthc:+25" }),
            new VymFaceMotionInfo(new string[] { "口広げて" }).addFaceTag(new string[] { "mouthc:-25" }),
            new VymFaceMotionInfo(new string[] { "への字口" }).addFaceTag(new string[] { "mouthhe:+50", "mouthdw:0" }),
            new VymFaceMotionInfo(new string[] { "困った口" }).addFaceTag(new string[] { "mouthdw:+50", "mouthhe:0" }),
            new VymFaceMotionInfo(new string[] { "普通の眉", "眉戻して" }).addFaceTag(new string[]
                { "mayuup:0", "mayuha:0", "mayuv:0", "mayuw:0", "mayuvhalf:0" }),
            new VymFaceMotionInfo(new string[] { "眉上げて" }).addFaceTag(new string[] { "mayuup:+25" }),
            new VymFaceMotionInfo(new string[] { "眉下げて" }).addFaceTag(new string[] { "mayuup:-25" }),
            new VymFaceMotionInfo(new string[] { "ハの字眉" }).addFaceTag(new string[] { "mayuha:+50" }),
            new VymFaceMotionInfo(new string[] { "困った眉" }).addFaceTag(new string[] { "mayuw:+50" }),
            new VymFaceMotionInfo(new string[] { "舌出して" }).addFaceTag(new string[]
                { "tangopen:+25", "tangout:100", "tangup:0" }),
            new VymFaceMotionInfo(new string[] { "舌戻して" }).addFaceTag(new string[]
                { "tangopen:0", "tangout:0", "tangup:0" }),

            new VymFaceMotionInfo(new string[] { "基本立ち" }).addMotion(new string[] { "maid_stand01" }, true),
            new VymFaceMotionInfo(new string[] { "ぽよんぽよん" }).addMotion(new string[] { "edit_pose21_mune_tate_f_once_" }, true),
            new VymFaceMotionInfo(new string[] { "ぷるんぷるん" }).addMotion(new string[] { "edit_pose21_mune_yoko_f_once_" }, true),
            new VymFaceMotionInfo(new string[] { "ソファ座り" }).addMotion(new string[] { "kaiwa_sofa_1_f" }, true),
            new VymFaceMotionInfo(new string[] { "膝立ち" }).addMotion(new string[] { "pose_02_f" }, true),
            new VymFaceMotionInfo(new string[] { "ピロートーク" }).addMotion(new string[] { "pillow_talk_f" }, true),
            new VymFaceMotionInfo(new string[] { "ピロートークキス" }).addMotion(new string[] { "pillow_talk_dakituki_kiss_f" }, true),
            new VymFaceMotionInfo(new string[] { "気絶" }).addMotion(new string[] { "hanyou_kizetu_f" }, true),
            new VymFaceMotionInfo(new string[] { "犬ポーズ" }).addMotion(new string[] { "inu_pose_f" }, true),
            new VymFaceMotionInfo(new string[] { "もみもみ" }).addMotion(new string[] { "momi_momi_f" }, true),
            new VymFaceMotionInfo(new string[] { "くるっと回る" }).addMotion(new string[] { "turn01" }, true),
            new VymFaceMotionInfo(new string[] { "体を隠す" }).addMotion(new string[] { "sys_munehide" }, true)
                .addFace("恥ずかしい", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "お辞儀する" }).addMotion(new string[] { "kaiwa_tati_ozigi_n_f_once_" }, true),
            new VymFaceMotionInfo(new string[] { "バイバイ" }).addMotion(new string[] { "kaiwa_tati_teofuru_taiki_f" }, true),
            new VymFaceMotionInfo(new string[] { "お辞儀" }).addMotion(
                new string[] { "kaiwa_tati_ozigi_n_f_ONCE_", "kaiwa_tati_taiki_f" }, true),
            new VymFaceMotionInfo(new string[] { "敬礼" }).addMotion(
                new string[] { "kaiwa_tati_keirei_f_ONCE_", "kaiwa_tati_keirei_taiki_f" }, true),
            new VymFaceMotionInfo(new string[] { "ごめんね" }).addMotion(
                new string[] { "kaiwa_tati_ayamaru_f_ONCE_", "kaiwa_tati_ayamaru_taiki_f" }, true),
            new VymFaceMotionInfo(new string[] { "がっくり" }).addMotion(
                new string[]
                {
                    "kaiwa_tati_orz_f_once_", "kaiwa_tati_orz_taiki_f", "kaiwa_tati_orz_tatiagaru_f_ONCE_",
                    "maid_stand01"
                }, true),
            new VymFaceMotionInfo(new string[] { "ソファ手合わせ" }).addMotion(
                new string[]
                {
                    "kaiwa_sofa_teawase_f_ONCE_", "kaiwa_sofa_teawase_taiki_f", "kaiwa_sofa_teawase_end_f_ONCE_",
                    "kaiwa_sofa_1_f"
                }, true),

            new VymFaceMotionInfo(new string[] { "露出放尿", "おしっこポーズ" })
                .addMotion(new string[] { "rosyutu_hounyou_f_once_", "rosyutu_hounyou_taiki_f" }, true)
                .addFace("恥ずかしい", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "犬放尿" })
                .addMotion(new string[] { "inu_hounyou_f_once_", "inu_taiki_f" }, true).addFace("恥ずかしい", "頬０涙０"),
            new VymFaceMotionInfo(new string[] { "変態放尿" })
                .addMotion(new string[] { "hentai_pose_hounyou_f_once_", "hentai_pose_03_f" }, true)
                .addFace("恥ずかしい", "頬０涙０"),

            new VymFaceMotionInfo(new string[] { "前に歩く" }).addMotion(new string[] { "aruki_1_idou_f_once_" }, false),
        };

        public void Normalize()
        {
            if (vymConfig == null) vymConfig = new VymConfigInfo[0];
            if (vymSelectFrontMaid == null) vymSelectFrontMaid = new string[0];
            if (vymSelectMaidName == null) vymSelectMaidName = new VymVoiceInfo[0];
            if (vymPrevMaid == null) vymPrevMaid = new string[0];
            if (vymNextMaid == null) vymNextMaid = new string[0];
            if (vymLeftMaid == null) vymLeftMaid = new string[0];
            if (vymRightMaid == null) vymRightMaid = new string[0];
            if (vymMaidLink == null) vymMaidLink = new VymVoiceInfo[0];
            if (vymCamMove == null) vymCamMove = new VymMoveInfo[0];
            if (vymCamDistance == null) vymCamDistance = new VymVoiceInfo[0];
            if (vymCamFront == null) vymCamFront = new string[0];
            if (vymCamBack == null) vymCamBack = new string[0];
            if (vymCamTarget == null) vymCamTarget = new VymVoiceInfo[0];
            if (vymCamManHead == null) vymCamManHead = new VymVoiceInfo[0];
            if (vymFps == null) vymFps = new VymVoiceInfo[0];
            if (vymFollow == null) vymFollow = new VymVoiceInfo[0];
            if (vymLookPoint == null) vymLookPoint = new VymVoiceInfo[0];
            if (vymBoneHitHeight == null) vymBoneHitHeight = new VymVoiceInfo[0];
            if (vymCollider == null) vymCollider = new VymVoiceInfo[0];
            if (vymExcite == null) vymExcite = new VymVoiceInfo[0];
            if (vymManVisible == null) vymManVisible = new VymVoiceInfo[0];
            if (vymSyasei == null) vymSyasei = new VymVoiceInfo[0];
            if (vymFukitori == null) vymFukitori = new VymVoiceInfo[0];
            if (vymStartNyo == null) vymStartNyo = new VymVoiceInfo[0];
            if (vymStartSio == null) vymStartSio = new VymVoiceInfo[0];
            if (vymVibe == null) vymVibe = new VymVoiceInfo[0];
            if (vymVibeAuto == null) vymVibeAuto = new VymVoiceInfo[0];
            if (vymKupa == null) vymKupa = new VymVoiceInfo[0];
            if (vymAnal == null) vymAnal = new VymVoiceInfo[0];
            if (vymBokki == null) vymBokki = new VymVoiceInfo[0];
            if (vymUnzip == null) vymUnzip = new VymVoiceInfo[0];
            if (vymUnzipDerive == null) vymUnzipDerive = new VymVoiceInfo[0];
            if (vymUnzipRandom == null) vymUnzipRandom = new VymVoiceInfo[0];
            if (vymUnzipChange == null) vymUnzipChange = new VymVoiceInfo[0];
            if (vymRemoveMotion == null) vymRemoveMotion = new VymVoiceInfo[0];
            if (vymInsertMotion == null) vymInsertMotion = new string[0];
            if (vymSumataMotion == null) vymSumataMotion = new string[0];
            if (vymAnalMode == null) vymAnalMode = new VymVoiceInfo[0];
            if (vymVoiceSet == null) vymVoiceSet = new VymVoiceInfo[0];
            if (vymKissVoiceSet == null) vymKissVoiceSet = new VymVoiceInfo[0];
            if (vymFaceMotion == null) vymFaceMotion = new VymFaceMotionInfo[0];
        }
    }

    public sealed class VymVoiceArrayDescriptor
    {
        public string Key { get; private set; }
        public Func<VymConfigData, VymVoiceInfo[]> Getter { get; private set; }
        public Action<VymConfigData, VymVoiceInfo[]> Setter { get; private set; }

        public VymVoiceArrayDescriptor(
            string key,
            Func<VymConfigData, VymVoiceInfo[]> getter,
            Action<VymConfigData, VymVoiceInfo[]> setter)
        {
            Key = key;
            Getter = getter;
            Setter = setter;
        }
    }

    public sealed class VymSimpleArrayDescriptor
    {
        public string Key { get; private set; }
        public Func<VymConfigData, string[]> Getter { get; private set; }
        public Action<VymConfigData, string[]> Setter { get; private set; }

        public VymSimpleArrayDescriptor(
            string key,
            Func<VymConfigData, string[]> getter,
            Action<VymConfigData, string[]> setter)
        {
            Key = key;
            Getter = getter;
            Setter = setter;
        }
    }

    public static class VymConfigRegistry
    {
        public static readonly List<VymVoiceArrayDescriptor> VoiceGroups;
        public static readonly List<VymSimpleArrayDescriptor> SimpleGroups;

        private static readonly Dictionary<string, VymVoiceArrayDescriptor> VoiceGroupMap;
        private static readonly Dictionary<string, VymSimpleArrayDescriptor> SimpleGroupMap;

        static VymConfigRegistry()
        {
            VoiceGroups = new List<VymVoiceArrayDescriptor>
            {
                new VymVoiceArrayDescriptor("vymSelectMaidName", c => c.vymSelectMaidName, (c, v) => c.vymSelectMaidName = v),
                new VymVoiceArrayDescriptor("vymMaidLink", c => c.vymMaidLink, (c, v) => c.vymMaidLink = v),
                new VymVoiceArrayDescriptor("vymCamDistance", c => c.vymCamDistance, (c, v) => c.vymCamDistance = v),
                new VymVoiceArrayDescriptor("vymCamTarget", c => c.vymCamTarget, (c, v) => c.vymCamTarget = v),
                new VymVoiceArrayDescriptor("vymCamManHead", c => c.vymCamManHead, (c, v) => c.vymCamManHead = v),
                new VymVoiceArrayDescriptor("vymFps", c => c.vymFps, (c, v) => c.vymFps = v),
                new VymVoiceArrayDescriptor("vymFollow", c => c.vymFollow, (c, v) => c.vymFollow = v),
                new VymVoiceArrayDescriptor("vymLookPoint", c => c.vymLookPoint, (c, v) => c.vymLookPoint = v),
                new VymVoiceArrayDescriptor("vymBoneHitHeight", c => c.vymBoneHitHeight, (c, v) => c.vymBoneHitHeight = v),
                new VymVoiceArrayDescriptor("vymCollider", c => c.vymCollider, (c, v) => c.vymCollider = v),
                new VymVoiceArrayDescriptor("vymExcite", c => c.vymExcite, (c, v) => c.vymExcite = v),
                new VymVoiceArrayDescriptor("vymManVisible", c => c.vymManVisible, (c, v) => c.vymManVisible = v),
                new VymVoiceArrayDescriptor("vymSyasei", c => c.vymSyasei, (c, v) => c.vymSyasei = v),
                new VymVoiceArrayDescriptor("vymFukitori", c => c.vymFukitori, (c, v) => c.vymFukitori = v),
                new VymVoiceArrayDescriptor("vymStartNyo", c => c.vymStartNyo, (c, v) => c.vymStartNyo = v),
                new VymVoiceArrayDescriptor("vymStartSio", c => c.vymStartSio, (c, v) => c.vymStartSio = v),
                new VymVoiceArrayDescriptor("vymVibe", c => c.vymVibe, (c, v) => c.vymVibe = v),
                new VymVoiceArrayDescriptor("vymVibeAuto", c => c.vymVibeAuto, (c, v) => c.vymVibeAuto = v),
                new VymVoiceArrayDescriptor("vymKupa", c => c.vymKupa, (c, v) => c.vymKupa = v),
                new VymVoiceArrayDescriptor("vymAnal", c => c.vymAnal, (c, v) => c.vymAnal = v),
                new VymVoiceArrayDescriptor("vymBokki", c => c.vymBokki, (c, v) => c.vymBokki = v),
                new VymVoiceArrayDescriptor("vymUnzip", c => c.vymUnzip, (c, v) => c.vymUnzip = v),
                new VymVoiceArrayDescriptor("vymUnzipDerive", c => c.vymUnzipDerive, (c, v) => c.vymUnzipDerive = v),
                new VymVoiceArrayDescriptor("vymUnzipRandom", c => c.vymUnzipRandom, (c, v) => c.vymUnzipRandom = v),
                new VymVoiceArrayDescriptor("vymUnzipChange", c => c.vymUnzipChange, (c, v) => c.vymUnzipChange = v),
                new VymVoiceArrayDescriptor("vymRemoveMotion", c => c.vymRemoveMotion, (c, v) => c.vymRemoveMotion = v),
                new VymVoiceArrayDescriptor("vymAnalMode", c => c.vymAnalMode, (c, v) => c.vymAnalMode = v),
                new VymVoiceArrayDescriptor("vymVoiceSet", c => c.vymVoiceSet, (c, v) => c.vymVoiceSet = v),
                new VymVoiceArrayDescriptor("vymKissVoiceSet", c => c.vymKissVoiceSet, (c, v) => c.vymKissVoiceSet = v),
            };

            SimpleGroups = new List<VymSimpleArrayDescriptor>
            {
                new VymSimpleArrayDescriptor("vymSelectFrontMaid", c => c.vymSelectFrontMaid, (c, v) => c.vymSelectFrontMaid = v),
                new VymSimpleArrayDescriptor("vymPrevMaid", c => c.vymPrevMaid, (c, v) => c.vymPrevMaid = v),
                new VymSimpleArrayDescriptor("vymNextMaid", c => c.vymNextMaid, (c, v) => c.vymNextMaid = v),
                new VymSimpleArrayDescriptor("vymLeftMaid", c => c.vymLeftMaid, (c, v) => c.vymLeftMaid = v),
                new VymSimpleArrayDescriptor("vymRightMaid", c => c.vymRightMaid, (c, v) => c.vymRightMaid = v),
                new VymSimpleArrayDescriptor("vymCamFront", c => c.vymCamFront, (c, v) => c.vymCamFront = v),
                new VymSimpleArrayDescriptor("vymCamBack", c => c.vymCamBack, (c, v) => c.vymCamBack = v),
                new VymSimpleArrayDescriptor("vymInsertMotion", c => c.vymInsertMotion, (c, v) => c.vymInsertMotion = v),
                new VymSimpleArrayDescriptor("vymSumataMotion", c => c.vymSumataMotion, (c, v) => c.vymSumataMotion = v),
            };

            VoiceGroupMap = new Dictionary<string, VymVoiceArrayDescriptor>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < VoiceGroups.Count; i++)
            {
                VoiceGroupMap[VoiceGroups[i].Key] = VoiceGroups[i];
            }

            SimpleGroupMap = new Dictionary<string, VymSimpleArrayDescriptor>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < SimpleGroups.Count; i++)
            {
                SimpleGroupMap[SimpleGroups[i].Key] = SimpleGroups[i];
            }
        }

        public static bool TryGetVoiceGroup(string key, out VymVoiceArrayDescriptor descriptor)
        {
            descriptor = null;
            if (Core.CompatHelpers.IsNullOrWhiteSpace(key)) return false;
            return VoiceGroupMap.TryGetValue(key.Trim(), out descriptor);
        }

        public static bool TryGetSimpleGroup(string key, out VymSimpleArrayDescriptor descriptor)
        {
            descriptor = null;
            if (Core.CompatHelpers.IsNullOrWhiteSpace(key)) return false;
            return SimpleGroupMap.TryGetValue(key.Trim(), out descriptor);
        }
    }
}
