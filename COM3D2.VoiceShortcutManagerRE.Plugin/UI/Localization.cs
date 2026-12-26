using System;
using System.Collections.Generic;
using System.Globalization;
using COM3D2.VoiceShortcutManagerRE.Plugin.Config;
using COM3D2.VoiceShortcutManagerRE.Plugin.Core;
using UnityEngine;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.UI
{
    /// <summary>
    /// Lightweight trilingual (zh-CN / en / ja) localization table for UI labels,
    /// voice command categories, and COM3D2 / COM3D2.5 slot category names.
    /// </summary>
    public static class Localization
    {
        public const string LangAuto = "Auto";
        public const string LangZhCn = "zh-CN";
        public const string LangEn = "en";
        public const string LangJa = "ja";

        private static string _currentLanguage = LangEn;
        private static readonly Dictionary<string, string> ZhStrings;
        private static readonly Dictionary<string, string> EnStrings;
        private static readonly Dictionary<string, string> JaStrings;

        private static readonly Dictionary<string, string> ZhSlots;
        private static readonly Dictionary<string, string> EnSlots;
        private static readonly Dictionary<string, string> JaSlots;

        public static string CurrentLanguage
        {
            get { return _currentLanguage; }
        }

        static Localization()
        {
            ZhStrings = BuildZhStrings();
            EnStrings = BuildEnStrings();
            JaStrings = BuildJaStrings();

            ZhSlots = BuildZhSlots();
            EnSlots = BuildEnSlots();
            JaSlots = BuildJaSlots();

            SetLanguage(LangAuto);
        }

        public static string ResolveLanguage(string configuredLang)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(configuredLang) ||
                string.Equals(configuredLang.Trim(), LangAuto, StringComparison.OrdinalIgnoreCase))
            {
                SystemLanguage sysLang = Application.systemLanguage;
                if (sysLang == SystemLanguage.Chinese ||
                    sysLang == SystemLanguage.ChineseSimplified ||
                    sysLang == SystemLanguage.ChineseTraditional)
                {
                    return LangZhCn;
                }

                if (sysLang == SystemLanguage.Japanese)
                {
                    return LangJa;
                }

                return LangEn;
            }

            string trimmed = configuredLang.Trim();
            if (string.Equals(trimmed, LangZhCn, StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                return LangZhCn;
            }

            if (string.Equals(trimmed, LangJa, StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("ja", StringComparison.OrdinalIgnoreCase))
            {
                return LangJa;
            }

            return LangEn;
        }

        public static void SetLanguage(string configuredLang)
        {
            _currentLanguage = ResolveLanguage(configuredLang);
        }

        public static string GetLanguageDisplayName(string configuredOrResolved)
        {
            string resolved = ResolveLanguage(configuredOrResolved);
            if (resolved == LangZhCn) return "中文";
            if (resolved == LangJa) return "日本語";
            return "EN";
        }

        public static string CycleLanguage(PluginSettings settings)
        {
            string next;
            if (_currentLanguage == LangZhCn)
            {
                next = LangEn;
            }
            else if (_currentLanguage == LangEn)
            {
                next = LangJa;
            }
            else
            {
                next = LangZhCn;
            }

            _currentLanguage = next;
            if (settings != null)
            {
                settings.UILanguage.Value = next;
                if (settings.ConfigFile != null)
                {
                    settings.ConfigFile.Save();
                }
            }

            return next;
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            Dictionary<string, string> active = GetActiveTable();
            string value;
            if (active.TryGetValue(key, out value))
            {
                return value;
            }

            if (EnStrings.TryGetValue(key, out value))
            {
                return value;
            }

            return key;
        }

        public static string TF(string key, params object[] args)
        {
            string template = T(key);
            if (args == null || args.Length == 0) return template;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, args);
            }
            catch
            {
                return template;
            }
        }

        public static string GetCategoryLabel(VoiceCommandCategory category)
        {
            switch (category)
            {
                case VoiceCommandCategory.Yotogi: return T("cat_yotogi");
                case VoiceCommandCategory.Clothing: return T("cat_clothing");
                case VoiceCommandCategory.EyeHead: return T("cat_eyehead");
                case VoiceCommandCategory.ShapeKeys: return T("cat_shapekeys");
                case VoiceCommandCategory.Props: return T("cat_props");
                case VoiceCommandCategory.System: return T("cat_system");
                case VoiceCommandCategory.Shortcuts: return T("cat_shortcuts");
                case VoiceCommandCategory.Vym: return T("cat_vym");
                default: return category.ToString();
            }
        }

        public static string GetSlotCategoryLabel(string rawCategory)
        {
            if (CompatHelpers.IsNullOrWhiteSpace(rawCategory))
            {
                return T("slot_unknown");
            }

            string trimmed = rawCategory.Trim();
            Dictionary<string, string> slotTable = GetActiveSlotTable();
            string label;
            if (slotTable.TryGetValue(trimmed, out label))
            {
                return label;
            }

            if (EnSlots.TryGetValue(trimmed, out label))
            {
                return label;
            }

            return trimmed;
        }

        private static Dictionary<string, string> GetActiveTable()
        {
            if (_currentLanguage == LangZhCn) return ZhStrings;
            if (_currentLanguage == LangJa) return JaStrings;
            return EnStrings;
        }

        private static Dictionary<string, string> GetActiveSlotTable()
        {
            if (_currentLanguage == LangZhCn) return ZhSlots;
            if (_currentLanguage == LangJa) return JaSlots;
            return EnSlots;
        }

        private static Dictionary<string, string> BuildZhStrings()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "语音命令管理器 RE" },
                { "gear_manager_tooltip", "语音命令管理器 UI" },
                { "mic_on", "麦克风 ON ({0})" },
                { "mic_off", "麦克风 OFF" },
                { "mic_unsupported", "语音不可用" },
                { "btn_reload", "重载" },
                { "btn_numpad", "小键盘" },
                { "btn_close", "×" },
                { "confidence_label", "置信度: {0}" },
                { "scene_label", "场景" },
                { "maids_count", "女仆: {0}" },
                { "vr_badge", "VR" },
                { "waiting_for_voice", "等待语音输入..." },
                { "last_voice_fmt", "最近识别: \"{0}\" ({1}) [{2}]" },
                { "speech_error_prefix", "语音识别异常: " },

                // Tabs
                { "tab_commands", "当前场景命令" },
                { "tab_add", "添加语音命令" },
                { "tab_tools", "ShapeKey 状态与工具" },

                // Categories
                { "cat_all", "全部" },
                { "cat_yotogi", "夜伽" },
                { "cat_clothing", "服装与配饰" },
                { "cat_eyehead", "视线/头部" },
                { "cat_shapekeys", "ShapeKey" },
                { "cat_props", "道具" },
                { "cat_system", "系统/ADV" },
                { "cat_shortcuts", "快捷键" },
                { "cat_vym", "VYM" },

                // Tab 1: Commands
                { "search_label", "搜索:" },
                { "filter_current_scene", "仅当前场景可用" },
                { "filter_custom_only", "仅自定义" },
                { "summary_commands", "可用 {0} / 共 {1} 条 | 已注册短语 {2}" },
                { "btn_execute", "执行" },
                { "btn_force_execute", "强制" },
                { "btn_delete", "删除" },
                { "btn_confirm_delete", "确认?" },
                { "badge_custom", "自定义" },
                { "badge_running", "运行中" },
                { "badge_overridden", "已覆盖" },
                { "badge_unavailable", "不可用" },
                { "badge_conflict_mark", "冲突" },
                { "no_commands_found", "当前筛选条件下没有匹配的语音命令。" },
                { "toast_executed", "已执行: {0}" },
                { "toast_execute_failed", "执行失败: {0}" },
                { "toast_deleted", "已删除自定义命令: {0}" },
                { "page_info", "第 {0} / {1} 页 (共 {2} 条)" },
                { "btn_prev", "上一页" },
                { "btn_next", "下一页" },
                { "expand_all", "全部展开" },
                { "collapse_all", "全部折叠" },

                // Tab 2: Add Command
                { "add_type_shortcut", "快捷键" },
                { "add_type_sk_static", "ShapeKey 静态值" },
                { "add_type_sk_anim", "ShapeKey 动画" },
                { "add_type_prop", "道具/菜单" },
                { "add_type_yotogi", "夜伽别名" },
                { "add_type_builtin", "内置命令追加" },
                { "add_type_vym", "VibeYourMaid" },

                { "field_name_optional", "名称 (可选，用于齿轮菜单图标):" },
                { "field_label", "显示标签:" },
                { "field_key", "按键名称:" },
                { "field_modifiers", "修饰键:" },
                { "field_scene_regex", "场景正则 (留空=任意场景):" },
                { "field_scene_id", "场景 ID (可选):" },
                { "btn_current_scene", "当前场景" },
                { "btn_any_scene", "任意场景" },
                { "field_phrases", "语音触发短语 (逗号/分号/换行分隔):" },
                { "field_start_phrases", "启动动画语音短语:" },
                { "field_stop_phrases", "停止动画语音短语:" },
                { "key_valid", "有效按键: {0}" },
                { "key_invalid", "无效按键名称" },

                { "field_shapekey_name", "ShapeKey 名称:" },
                { "field_shapekey_value", "目标值:" },
                { "field_shapekey_slot", "槽位过滤 (留空=全部槽位):" },
                { "btn_all_slots", "全部槽位" },
                { "field_anim_min", "最小值:" },
                { "field_anim_max", "最大值:" },
                { "field_anim_speed", "速度 (/秒):" },
                { "field_stop_behavior", "停止行为:" },
                { "stop_hold", "保持当前值" },
                { "stop_zero", "重置为 0" },
                { "stop_release", "释放给游戏" },

                // ShapeKey Picker
                { "picker_title", "实时 ShapeKey 浏览器 (左键选择 / 右键黑名单)" },
                { "picker_refresh", "刷新列表" },
                { "picker_maid_all", "全部可见女仆" },
                { "picker_filter_common", "隐藏服装共有Key" },
                { "picker_hide_blacklist", "隐藏黑名单" },
                { "picker_preview", "实时预览:" },
                { "picker_clear_preview", "清除预览" },
                { "picker_no_keys", "未在当前可见女仆上检测到匹配的 ShapeKey。" },
                { "picker_blacklisted_toast", "已加入黑名单: {0}" },
                { "picker_unblacklisted_toast", "已移出黑名单: {0}" },

                // Prop
                { "field_mpn", "MPN 分类:" },
                { "field_menu_file", ".menu 文件名:" },
                { "field_temp", "临时装备 (不覆盖存档)" },
                { "btn_pick_from_maid", "从当前女仆拾取" },
                { "picker_no_props", "当前没有可见女仆或未检测到已装备菜单。" },
                { "field_enable_mask", "附加槽位遮罩 (Mask)" },
                { "field_mask_slot", "遮罩槽位 (SlotID):" },
                { "field_mask_visible", "遮罩状态:" },

                // Yotogi
                { "yotogi_live_title", "当前可用夜伽命令 (点击自动填充)" },
                { "yotogi_not_playing", "当前未处于夜伽游玩中，仍可手动输入命令名和技能正则。" },
                { "field_yotogi_cmd", "夜伽内部命令名:" },
                { "field_yotogi_skill", "技能名称正则 (可选):" },
                { "btn_use_current_skill", "当前技能" },

                // Built-in
                { "builtin_title", "为内置语音命令追加或移除触发短语" },
                { "builtin_current_phrases", "当前短语 (点击 × 移除):" },
                { "builtin_add_phrases", "追加新短语:" },
                { "btn_append_phrases", "追加语音" },

                // VYM
                { "vym_status_ok", "VibeYourMaid 已加载" },
                { "vym_status_missing", "未检测到 VibeYourMaid (仍可预先编辑配置)" },
                { "vym_mode_voice", "带参数命令组 (VoiceGroups)" },
                { "vym_mode_simple", "无参数短语组 (SimpleGroups)" },
                { "field_vym_group", "命令组:" },
                { "field_vym_val1", "参数 Value:" },
                { "field_vym_val2", "参数 Value2 (可选):" },

                // Save / Validation
                { "btn_save_apply", "保存并立即生效" },
                { "warn_duplicate_phrases", "注意：以下短语已被现有命令占用，可能被遮蔽: {0}" },
                { "err_phrases_required", "请至少输入一个语音触发短语。" },
                { "err_key_invalid", "请输入有效的快捷键名称。" },
                { "err_shapekey_required", "请输入或选择一个 ShapeKey 名称。" },
                { "err_prop_required", "请输入 MPN 和 .menu 文件名（或启用遮罩并指定槽位）。" },
                { "err_yotogi_required", "请输入夜伽内部命令名。" },
                { "err_vym_group_required", "请选择一个 VYM 命令组。" },
                { "save_success", "已保存并热重载语音命令！" },

                // Tab 3: Tools
                { "sk_engine_title", "ShapeKey 引擎状态" },
                { "skm_detected", "ShapekeyMaster 已检测 — 协作覆盖模式" },
                { "skm_standalone", "独立 Harmony 覆盖模式" },
                { "sk_body_hz", "身体动画刷新率 (Hz):" },
                { "sk_reset_on_scene", "切换场景时自动释放全部 ShapeKey" },
                { "btn_release_all_sk", "释放全部 ShapeKey" },
                { "sk_active_none", "当前没有活跃的 ShapeKey 覆盖或动画。" },
                { "btn_pause", "暂停" },
                { "btn_resume", "继续" },
                { "btn_stop", "停止" },
                { "btn_release", "释放" },
                { "sk_mode_static", "静态" },
                { "sk_mode_anim", "动画" },
                { "sk_mode_paused", "暂停" },

                { "history_title", "最近语音识别记录" },
                { "btn_clear", "清空" },
                { "history_empty", "暂无识别记录。" },

                { "conflicts_title", "重复关键词冲突 ({0})" },
                { "conflicts_none", "当前没有重复短语冲突。" },

                { "config_tools_title", "配置与迁移工具" },
                { "config_dir_label", "配置目录: {0}" },
                { "legacy_found", "检测到旧版 UnityInjector 配置: {0}" },
                { "legacy_not_found", "未检测到旧版 UnityInjector 配置。" },
                { "legacy_overwrite", "覆盖现有 XML 配置" },
                { "btn_import_legacy", "导入旧版 UnityInjector 配置" },
                { "btn_reload_all", "重新加载全部配置" },
                { "btn_toggle_numpad_open", "打开数字小键盘" },
                { "btn_toggle_numpad_close", "关闭数字小键盘" },
                { "import_success_fmt", "导入成功：设置 {0} 项，快捷键 {1} 条，VoiceConfig={2}，VymConfig={3}" },
                { "import_failed_fmt", "导入失败：{0}" },
                { "slot_unknown", "未知槽位" }
            };
        }

        private static Dictionary<string, string> BuildEnStrings()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "Voice Shortcut Manager RE" },
                { "gear_manager_tooltip", "Voice Command Manager UI" },
                { "mic_on", "Mic ON ({0})" },
                { "mic_off", "Mic OFF" },
                { "mic_unsupported", "Unsupported" },
                { "btn_reload", "Reload" },
                { "btn_numpad", "Numpad" },
                { "btn_close", "×" },
                { "confidence_label", "Conf: {0}" },
                { "scene_label", "Scene" },
                { "maids_count", "Maids: {0}" },
                { "vr_badge", "VR" },
                { "waiting_for_voice", "Waiting for voice input..." },
                { "last_voice_fmt", "Last recognized: \"{0}\" ({1}) [{2}]" },
                { "speech_error_prefix", "Speech error: " },

                // Tabs
                { "tab_commands", "Scene Commands" },
                { "tab_add", "Add Voice Command" },
                { "tab_tools", "ShapeKeys & Tools" },

                // Categories
                { "cat_all", "All" },
                { "cat_yotogi", "Yotogi" },
                { "cat_clothing", "Clothing & Acc" },
                { "cat_eyehead", "Eye / Head" },
                { "cat_shapekeys", "ShapeKey" },
                { "cat_props", "Props" },
                { "cat_system", "System / ADV" },
                { "cat_shortcuts", "Shortcuts" },
                { "cat_vym", "VYM" },

                // Tab 1: Commands
                { "search_label", "Search:" },
                { "filter_current_scene", "Current Scene Only" },
                { "filter_custom_only", "Custom Only" },
                { "summary_commands", "Available {0} / {1} total | {2} active phrases" },
                { "btn_execute", "Run" },
                { "btn_force_execute", "Force" },
                { "btn_delete", "Delete" },
                { "btn_confirm_delete", "Confirm?" },
                { "badge_custom", "Custom" },
                { "badge_running", "Running" },
                { "badge_overridden", "Active" },
                { "badge_unavailable", "Unavailable" },
                { "badge_conflict_mark", "Conflict" },
                { "no_commands_found", "No voice commands match the current filter." },
                { "toast_executed", "Executed: {0}" },
                { "toast_execute_failed", "Execution failed: {0}" },
                { "toast_deleted", "Deleted custom command: {0}" },
                { "page_info", "Page {0} / {1} ({2} items)" },
                { "btn_prev", "Prev" },
                { "btn_next", "Next" },
                { "expand_all", "Expand All" },
                { "collapse_all", "Collapse All" },

                // Tab 2: Add Command
                { "add_type_shortcut", "Shortcut" },
                { "add_type_sk_static", "ShapeKey Static" },
                { "add_type_sk_anim", "ShapeKey Anim" },
                { "add_type_prop", "Prop / Menu" },
                { "add_type_yotogi", "Yotogi Alias" },
                { "add_type_builtin", "Built-in Action" },
                { "add_type_vym", "VibeYourMaid" },

                { "field_name_optional", "Name (optional GearMenu icon name):" },
                { "field_label", "Display Label:" },
                { "field_key", "Key Name:" },
                { "field_modifiers", "Modifiers:" },
                { "field_scene_regex", "Scene Regex (blank = any scene):" },
                { "field_scene_id", "Scene ID (optional):" },
                { "btn_current_scene", "Current Scene" },
                { "btn_any_scene", "Any Scene" },
                { "field_phrases", "Voice Phrases (comma / semicolon / newline separated):" },
                { "field_start_phrases", "Start Animation Voice Phrases:" },
                { "field_stop_phrases", "Stop Animation Voice Phrases:" },
                { "key_valid", "Valid key: {0}" },
                { "key_invalid", "Invalid key name" },

                { "field_shapekey_name", "ShapeKey Name:" },
                { "field_shapekey_value", "Target Value:" },
                { "field_shapekey_slot", "Slot Filter (blank = all slots):" },
                { "btn_all_slots", "All Slots" },
                { "field_anim_min", "Min Value:" },
                { "field_anim_max", "Max Value:" },
                { "field_anim_speed", "Speed (/sec):" },
                { "field_stop_behavior", "Stop Behavior:" },
                { "stop_hold", "Hold Current" },
                { "stop_zero", "Reset to 0" },
                { "stop_release", "Release to Game" },

                // ShapeKey Picker
                { "picker_title", "Live ShapeKey Browser (L-Click pick / R-Click blacklist)" },
                { "picker_refresh", "Refresh" },
                { "picker_maid_all", "All Visible Maids" },
                { "picker_filter_common", "Hide Common Clothing Keys" },
                { "picker_hide_blacklist", "Hide Blacklisted" },
                { "picker_preview", "Live Preview:" },
                { "picker_clear_preview", "Clear Preview" },
                { "picker_no_keys", "No matching ShapeKeys found on visible maids." },
                { "picker_blacklisted_toast", "Blacklisted: {0}" },
                { "picker_unblacklisted_toast", "Unblacklisted: {0}" },

                // Prop
                { "field_mpn", "MPN Category:" },
                { "field_menu_file", ".menu Filename:" },
                { "field_temp", "Temporary (do not overwrite save)" },
                { "btn_pick_from_maid", "Pick from Active Maid" },
                { "picker_no_props", "No visible maid or no equipped .menu items found." },
                { "field_enable_mask", "Attach Slot Mask" },
                { "field_mask_slot", "Mask Slot (SlotID):" },
                { "field_mask_visible", "Mask Mode:" },

                // Yotogi
                { "yotogi_live_title", "Active Yotogi Commands (click to auto-fill)" },
                { "yotogi_not_playing", "Not currently in Yotogi Play. You can still enter command name & skill regex manually." },
                { "field_yotogi_cmd", "Yotogi Internal Command Name:" },
                { "field_yotogi_skill", "Skill Regex (optional):" },
                { "btn_use_current_skill", "Current Skill" },

                // Built-in
                { "builtin_title", "Add or remove phrases on built-in voice actions" },
                { "builtin_current_phrases", "Current Phrases (click × to remove):" },
                { "builtin_add_phrases", "Append Phrases:" },
                { "btn_append_phrases", "Append Phrases" },

                // VYM
                { "vym_status_ok", "VibeYourMaid Detected" },
                { "vym_status_missing", "VibeYourMaid not loaded (config can still be edited)" },
                { "vym_mode_voice", "Parameterized Groups (VoiceGroups)" },
                { "vym_mode_simple", "Simple Phrase Groups (SimpleGroups)" },
                { "field_vym_group", "Group:" },
                { "field_vym_val1", "Value:" },
                { "field_vym_val2", "Value2 (optional):" },

                // Save / Validation
                { "btn_save_apply", "Save & Apply Now" },
                { "warn_duplicate_phrases", "Warning: These phrases are already bound and may be shadowed: {0}" },
                { "err_phrases_required", "Please enter at least one voice phrase." },
                { "err_key_invalid", "Please enter a valid key name." },
                { "err_shapekey_required", "Please enter or pick a ShapeKey name." },
                { "err_prop_required", "Please enter MPN and .menu filename (or enable Mask with a slot)." },
                { "err_yotogi_required", "Please enter a Yotogi command name." },
                { "err_vym_group_required", "Please select a VYM group." },
                { "save_success", "Saved and hot-reloaded voice commands!" },

                // Tab 3: Tools
                { "sk_engine_title", "ShapeKey Engine Status" },
                { "skm_detected", "ShapekeyMaster Detected — Cooperative Mode" },
                { "skm_standalone", "Standalone Harmony Override Mode" },
                { "sk_body_hz", "Body Anim Rate (Hz):" },
                { "sk_reset_on_scene", "Release all ShapeKeys on scene change" },
                { "btn_release_all_sk", "Release All ShapeKeys" },
                { "sk_active_none", "No active ShapeKey overrides or animations." },
                { "btn_pause", "Pause" },
                { "btn_resume", "Resume" },
                { "btn_stop", "Stop" },
                { "btn_release", "Release" },
                { "sk_mode_static", "Static" },
                { "sk_mode_anim", "Anim" },
                { "sk_mode_paused", "Paused" },

                { "history_title", "Recent Voice Recognition History" },
                { "btn_clear", "Clear" },
                { "history_empty", "No recognized phrases yet." },

                { "conflicts_title", "Duplicate Keyword Conflicts ({0})" },
                { "conflicts_none", "No duplicate phrase conflicts." },

                { "config_tools_title", "Configuration & Migration Tools" },
                { "config_dir_label", "Config Dir: {0}" },
                { "legacy_found", "Legacy UnityInjector config detected: {0}" },
                { "legacy_not_found", "No legacy UnityInjector config found." },
                { "legacy_overwrite", "Overwrite existing XML files" },
                { "btn_import_legacy", "Import Legacy UnityInjector Config" },
                { "btn_reload_all", "Reload All Configs" },
                { "btn_toggle_numpad_open", "Open On-Screen Numpad" },
                { "btn_toggle_numpad_close", "Close On-Screen Numpad" },
                { "import_success_fmt", "Imported: {0} settings, {1} shortcuts, VoiceConfig={2}, VymConfig={3}" },
                { "import_failed_fmt", "Import failed: {0}" },
                { "slot_unknown", "Unknown" }
            };
        }

        private static Dictionary<string, string> BuildJaStrings()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "window_title", "音声コマンド管理 RE" },
                { "gear_manager_tooltip", "音声コマンド管理 UI" },
                { "mic_on", "マイク ON ({0})" },
                { "mic_off", "マイク OFF" },
                { "mic_unsupported", "音声非対応" },
                { "btn_reload", "再読込" },
                { "btn_numpad", "テンキー" },
                { "btn_close", "×" },
                { "confidence_label", "信頼度: {0}" },
                { "scene_label", "シーン" },
                { "maids_count", "メイド: {0}" },
                { "vr_badge", "VR" },
                { "waiting_for_voice", "音声入力待機中..." },
                { "last_voice_fmt", "最終認識: \"{0}\" ({1}) [{2}]" },
                { "speech_error_prefix", "音声認識エラー: " },

                // Tabs
                { "tab_commands", "現在のシーンコマンド" },
                { "tab_add", "音声コマンド追加" },
                { "tab_tools", "ShapeKey 状態・ツール" },

                // Categories
                { "cat_all", "すべて" },
                { "cat_yotogi", "夜伽" },
                { "cat_clothing", "衣装・アクセ" },
                { "cat_eyehead", "視線・顔向き" },
                { "cat_shapekeys", "ShapeKey" },
                { "cat_props", "アイテム" },
                { "cat_system", "システム・ADV" },
                { "cat_shortcuts", "ショートカット" },
                { "cat_vym", "VYM" },

                // Tab 1: Commands
                { "search_label", "検索:" },
                { "filter_current_scene", "現在のシーンのみ" },
                { "filter_custom_only", "カスタムのみ" },
                { "summary_commands", "利用可能 {0} / 全 {1} 件 | 登録フレーズ {2}" },
                { "btn_execute", "実行" },
                { "btn_force_execute", "強制" },
                { "btn_delete", "削除" },
                { "btn_confirm_delete", "確認?" },
                { "badge_custom", "カスタム" },
                { "badge_running", "実行中" },
                { "badge_overridden", "適用中" },
                { "badge_unavailable", "利用不可" },
                { "badge_conflict_mark", "重複" },
                { "no_commands_found", "条件に一致する音声コマンドはありません。" },
                { "toast_executed", "実行: {0}" },
                { "toast_execute_failed", "実行失敗: {0}" },
                { "toast_deleted", "カスタムコマンドを削除しました: {0}" },
                { "page_info", "{0} / {1} ページ (全 {2} 件)" },
                { "btn_prev", "前へ" },
                { "btn_next", "次へ" },
                { "expand_all", "すべて展開" },
                { "collapse_all", "すべて折畳" },

                // Tab 2: Add Command
                { "add_type_shortcut", "ショートカット" },
                { "add_type_sk_static", "ShapeKey 固定値" },
                { "add_type_sk_anim", "ShapeKey アニメ" },
                { "add_type_prop", "アイテム/Menu" },
                { "add_type_yotogi", "夜伽エイリアス" },
                { "add_type_builtin", "標準コマンド追記" },
                { "add_type_vym", "VibeYourMaid" },

                { "field_name_optional", "名前 (任意・歯車メニューアイコン用):" },
                { "field_label", "表示ラベル:" },
                { "field_key", "キー名:" },
                { "field_modifiers", "修飾キー:" },
                { "field_scene_regex", "シーン正規表現 (空欄=全シーン):" },
                { "field_scene_id", "シーン ID (任意):" },
                { "btn_current_scene", "現在のシーン" },
                { "btn_any_scene", "全シーン" },
                { "field_phrases", "音声フレーズ (カンマ/セミコロン/改行区切り):" },
                { "field_start_phrases", "開始音声フレーズ:" },
                { "field_stop_phrases", "停止音声フレーズ:" },
                { "key_valid", "有効キー: {0}" },
                { "key_invalid", "無効なキー名" },

                { "field_shapekey_name", "ShapeKey 名:" },
                { "field_shapekey_value", "設定値:" },
                { "field_shapekey_slot", "スロット制限 (空欄=全スロット):" },
                { "btn_all_slots", "全スロット" },
                { "field_anim_min", "最小値:" },
                { "field_anim_max", "最大値:" },
                { "field_anim_speed", "速度 (/秒):" },
                { "field_stop_behavior", "停止時の動作:" },
                { "stop_hold", "現在値を維持" },
                { "stop_zero", "0 にリセット" },
                { "stop_release", "ゲームへ解放" },

                // ShapeKey Picker
                { "picker_title", "ShapeKey ブラウザ (左クリック選択 / 右クリック除外)" },
                { "picker_refresh", "更新" },
                { "picker_maid_all", "表示中の全メイド" },
                { "picker_filter_common", "衣装共通キーを隠す" },
                { "picker_hide_blacklist", "ブラックリスト非表示" },
                { "picker_preview", "プレビュー:" },
                { "picker_clear_preview", "プレビュー解除" },
                { "picker_no_keys", "表示中のメイドから一致する ShapeKey が見つかりません。" },
                { "picker_blacklisted_toast", "ブラックリスト追加: {0}" },
                { "picker_unblacklisted_toast", "ブラックリスト解除: {0}" },

                // Prop
                { "field_mpn", "MPN カテゴリ:" },
                { "field_menu_file", ".menu ファイル名:" },
                { "field_temp", "一時適用 (セーブに反映しない)" },
                { "btn_pick_from_maid", "現在のメイドから取得" },
                { "picker_no_props", "表示中のメイドまたは装備アイテムが見つかりません。" },
                { "field_enable_mask", "スロットマスクを追加" },
                { "field_mask_slot", "マスクスロット (SlotID):" },
                { "field_mask_visible", "マスク設定:" },

                // Yotogi
                { "yotogi_live_title", "現在の夜伽コマンド (クリックで自動入力)" },
                { "yotogi_not_playing", "夜伽プレイ中ではありません。手動でコマンド名とスキル正規表現を入力できます。" },
                { "field_yotogi_cmd", "夜伽コマンド内部名:" },
                { "field_yotogi_skill", "スキル名正規表現 (任意):" },
                { "btn_use_current_skill", "現在のスキル" },

                // Built-in
                { "builtin_title", "標準音声コマンドのフレーズ追加・削除" },
                { "builtin_current_phrases", "登録済みフレーズ (×で削除):" },
                { "builtin_add_phrases", "追加フレーズ:" },
                { "btn_append_phrases", "フレーズ追加" },

                // VYM
                { "vym_status_ok", "VibeYourMaid 検出済み" },
                { "vym_status_missing", "VibeYourMaid 未検出 (設定編集は可能)" },
                { "vym_mode_voice", "パラメータ付きグループ (VoiceGroups)" },
                { "vym_mode_simple", "シンプルフレーズ群 (SimpleGroups)" },
                { "field_vym_group", "グループ:" },
                { "field_vym_val1", "Value:" },
                { "field_vym_val2", "Value2 (任意):" },

                // Save / Validation
                { "btn_save_apply", "保存して即時反映" },
                { "warn_duplicate_phrases", "注意: 以下のフレーズは既存コマンドと重複しています: {0}" },
                { "err_phrases_required", "音声フレーズを1つ以上入力してください。" },
                { "err_key_invalid", "有効なキー名を入力してください。" },
                { "err_shapekey_required", "ShapeKey 名を入力または選択してください。" },
                { "err_prop_required", "MPN と .menu 名を入力（またはマスクを指定）してください。" },
                { "err_yotogi_required", "夜伽コマンド名を入力してください。" },
                { "err_vym_group_required", "VYM グループを選択してください。" },
                { "save_success", "保存し、音声コマンドを即時反映しました！" },

                // Tab 3: Tools
                { "sk_engine_title", "ShapeKey エンジン状態" },
                { "skm_detected", "ShapekeyMaster 検出 — 協調オーバーライドモード" },
                { "skm_standalone", "単独 Harmony オーバーライドモード" },
                { "sk_body_hz", "ボディアニメ更新レート (Hz):" },
                { "sk_reset_on_scene", "シーン切替時に全 ShapeKey を解放" },
                { "btn_release_all_sk", "全 ShapeKey 解放" },
                { "sk_active_none", "現在アクティブな ShapeKey オーバーライドはありません。" },
                { "btn_pause", "一時停止" },
                { "btn_resume", "再開" },
                { "btn_stop", "停止" },
                { "btn_release", "解放" },
                { "sk_mode_static", "固定" },
                { "sk_mode_anim", "アニメ" },
                { "sk_mode_paused", "一時停止" },

                { "history_title", "最近の音声認識履歴" },
                { "btn_clear", "クリア" },
                { "history_empty", "認識履歴はまだありません。" },

                { "conflicts_title", "重複キーワード競合 ({0})" },
                { "conflicts_none", "重複キーワードの競合はありません。" },

                { "config_tools_title", "設定・移行ツール" },
                { "config_dir_label", "設定フォルダ: {0}" },
                { "legacy_found", "旧 UnityInjector 設定を検出: {0}" },
                { "legacy_not_found", "旧 UnityInjector 設定は見つかりませんでした。" },
                { "legacy_overwrite", "既存の XML 設定を上書きする" },
                { "btn_import_legacy", "旧 UnityInjector 設定をインポート" },
                { "btn_reload_all", "全設定を再読込" },
                { "btn_toggle_numpad_open", "テンキーを開く" },
                { "btn_toggle_numpad_close", "テンキーを閉じる" },
                { "import_success_fmt", "インポート完了: 設定 {0} 件, ショートカット {1} 件, VoiceConfig={2}, VymConfig={3}" },
                { "import_failed_fmt", "インポート失敗: {0}" },
                { "slot_unknown", "不明スロット" }
            };
        }

        private static Dictionary<string, string> BuildZhSlots()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "body", "身体" },
                { "head", "脸" },
                { "chikubi", "乳头" },
                { "moza", "马赛克" },
                { "asshair", "阴毛/臀毛" },
                { "underhair", "阴毛" },
                { "wear", "上装" },
                { "skirt", "裙子" },
                { "onepiece", "连衣裙" },
                { "mizugi", "泳装" },
                { "mizugi_top", "泳装上衣" },
                { "mizugi_buttom", "泳装下装" },
                { "outerwear", "外套" },
                { "jacket", "夹克/外套" },
                { "vest", "背心/马甲" },
                { "shirt", "衬衫" },
                { "bra", "胸罩" },
                { "panz", "内裤" },
                { "slip", "衬裙" },
                { "stkg", "袜子" },
                { "shoes", "鞋子" },
                { "glove", "手套" },
                { "headset", "头饰" },
                { "megane", "眼镜" },
                { "accHat", "帽子" },
                { "accHat_2", "帽子 2" },
                { "accHead", "头部配饰" },
                { "accHead_2", "头部配饰 2" },
                { "accUde", "手腕配饰" },
                { "accUde_2", "手腕配饰 2" },
                { "accAshi", "脚踝配饰" },
                { "accAshi_2", "脚踝配饰 2" },
                { "accKubi", "项链" },
                { "accKubiwa", "项圈" },
                { "accKoshi", "腰部配饰" },
                { "accMiMi", "耳环" },
                { "accMiMiR", "右耳环" },
                { "accMiMiL", "左耳环" },
                { "accNip", "乳头配饰" },
                { "accNipR", "右乳头配饰" },
                { "accNipL", "左乳头配饰" },
                { "accHeso", "肚脐配饰" },
                { "accHana", "鼻配饰" },
                { "accHa", "牙配饰" },
                { "accKami", "前发饰" },
                { "accKamiSub", "丝带" },
                { "accKamiSubR", "右丝带" },
                { "accKamiSubL", "左丝带" },
                { "accSenaka", "背部配饰" },
                { "accShippo", "尾巴配饰" },
                { "accVag", "小穴配饰" },
                { "accAnl", "肛门配饰" },
                { "accXXX", "阴蒂配饰" },
                { "accFace", "面部配饰" },
                { "hairF", "前发" },
                { "hairR", "后发" },
                { "hairS", "侧发" },
                { "hairS_2", "侧发 2" },
                { "hairT", "假发/接发" },
                { "hairT_2", "假发/接发 2" },
                { "hairAho", "呆毛" },
                { "handitem", "手上物品" },
                { "handitemR", "右手物品" },
                { "handitemL", "左手物品" },
                { "kousoku_upper", "手拘束具" },
                { "kousoku_lower", "腿拘束具" }
            };
        }

        private static Dictionary<string, string> BuildEnSlots()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "body", "Body" },
                { "head", "Head / Face" },
                { "chikubi", "Nipples" },
                { "moza", "Mosaic" },
                { "asshair", "Body Hair" },
                { "underhair", "Pubic Hair" },
                { "wear", "Top Wear" },
                { "skirt", "Skirt" },
                { "onepiece", "One-Piece" },
                { "mizugi", "Swimsuit" },
                { "mizugi_top", "Swimsuit Top" },
                { "mizugi_buttom", "Swimsuit Bottom" },
                { "outerwear", "Outerwear" },
                { "jacket", "Jacket" },
                { "vest", "Vest" },
                { "shirt", "Shirt" },
                { "bra", "Bra" },
                { "panz", "Panties" },
                { "slip", "Slip" },
                { "stkg", "Stockings" },
                { "shoes", "Shoes" },
                { "glove", "Gloves" },
                { "headset", "Headset" },
                { "megane", "Glasses" },
                { "accHat", "Hat" },
                { "accHat_2", "Hat 2" },
                { "accHead", "Head Acc" },
                { "accHead_2", "Head Acc 2" },
                { "accUde", "Arm Acc" },
                { "accUde_2", "Arm Acc 2" },
                { "accAshi", "Ankle Acc" },
                { "accAshi_2", "Ankle Acc 2" },
                { "accKubi", "Necklace" },
                { "accKubiwa", "Collar" },
                { "accKoshi", "Waist Acc" },
                { "accMiMi", "Earrings" },
                { "accMiMiR", "Right Earring" },
                { "accMiMiL", "Left Earring" },
                { "accNip", "Nipple Acc" },
                { "accNipR", "Right Nipple Acc" },
                { "accNipL", "Left Nipple Acc" },
                { "accHeso", "Navel Acc" },
                { "accHana", "Nose Acc" },
                { "accHa", "Teeth Acc" },
                { "accKami", "Hair Acc" },
                { "accKamiSub", "Hair Ribbon" },
                { "accKamiSubR", "Right Ribbon" },
                { "accKamiSubL", "Left Ribbon" },
                { "accSenaka", "Back Acc" },
                { "accShippo", "Tail Acc" },
                { "accVag", "Vaginal Acc" },
                { "accAnl", "Anal Acc" },
                { "accXXX", "Intimate Acc" },
                { "accFace", "Face Acc" },
                { "hairF", "Front Hair" },
                { "hairR", "Back Hair" },
                { "hairS", "Side Hair" },
                { "hairS_2", "Side Hair 2" },
                { "hairT", "Hair Extension" },
                { "hairT_2", "Hair Extension 2" },
                { "hairAho", "Ahoge" },
                { "handitem", "Hand Item" },
                { "handitemR", "Right Hand Item" },
                { "handitemL", "Left Hand Item" },
                { "kousoku_upper", "Upper Restraint" },
                { "kousoku_lower", "Lower Restraint" }
            };
        }

        private static Dictionary<string, string> BuildJaSlots()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "body", "身体" },
                { "head", "顔" },
                { "chikubi", "乳首" },
                { "moza", "モザイク" },
                { "asshair", "尻毛" },
                { "underhair", "アンダーヘア" },
                { "wear", "トップス" },
                { "skirt", "ボトムス" },
                { "onepiece", "ワンピース" },
                { "mizugi", "水着" },
                { "mizugi_top", "水着(上)" },
                { "mizugi_buttom", "水着(下)" },
                { "outerwear", "アウター" },
                { "jacket", "ジャケット" },
                { "vest", "ベスト" },
                { "shirt", "シャツ" },
                { "bra", "ブラジャー" },
                { "panz", "パンツ" },
                { "slip", "スリップ" },
                { "stkg", "靴下" },
                { "shoes", "靴" },
                { "glove", "手袋" },
                { "headset", "ヘッドドレス" },
                { "megane", "メガネ" },
                { "accHat", "帽子" },
                { "accHat_2", "帽子 2" },
                { "accHead", "頭アクセ" },
                { "accHead_2", "頭アクセ 2" },
                { "accUde", "腕アクセ" },
                { "accUde_2", "腕アクセ 2" },
                { "accAshi", "足首アクセ" },
                { "accAshi_2", "足首アクセ 2" },
                { "accKubi", "ネックレス" },
                { "accKubiwa", "チョーカー" },
                { "accKoshi", "腰アクセ" },
                { "accMiMi", "耳アクセ" },
                { "accMiMiR", "右耳アクセ" },
                { "accMiMiL", "左耳アクセ" },
                { "accNip", "乳首アクセ" },
                { "accNipR", "右乳首アクセ" },
                { "accNipL", "左乳首アクセ" },
                { "accHeso", "へそアクセ" },
                { "accHana", "鼻アクセ" },
                { "accHa", "歯アクセ" },
                { "accKami", "前髪アクセ" },
                { "accKamiSub", "リボン" },
                { "accKamiSubR", "右リボン" },
                { "accKamiSubL", "左リボン" },
                { "accSenaka", "背中アクセ" },
                { "accShippo", "尻尾アクセ" },
                { "accVag", "秘部アクセ" },
                { "accAnl", "アナルアクセ" },
                { "accXXX", "クリアクセ" },
                { "accFace", "顔アクセ" },
                { "hairF", "前髪" },
                { "hairR", "後髪" },
                { "hairS", "横髪" },
                { "hairS_2", "横髪 2" },
                { "hairT", "エクステ" },
                { "hairT_2", "エクステ 2" },
                { "hairAho", "アホ毛" },
                { "handitem", "手持ちアイテム" },
                { "handitemR", "右手アイテム" },
                { "handitemL", "左手アイテム" },
                { "kousoku_upper", "拘束具(上)" },
                { "kousoku_lower", "拘束具(下)" }
            };
        }
    }
}
