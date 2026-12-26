[English](#english) | [简体中文](#%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87)

# English

## COM3D2.VoiceShortcutManagerRE.Plugin

A full **BepInEx 5** rewrite of **VoiceShortcutManager** (originally by [@ankokusamochi](https://x.com/ankokusamochi)), supporting both **COM3D2 (2.x / Unity 5.6.4)** and **COM3D2.5 (3.x / Unity 2022.3)**.

Control Yotogi commands, clothing/accessory slots, props, persistent ShapeKeys & ShapeKey animations, VibeYourMaid actions, and keyboard/GearMenu shortcuts via Windows speech recognition—now with an in-game scene-aware Voice Command Manager UI and a Harmony-driven ShapeKey engine.

### Highlights & New Features

1. **Pure BepInEx 5 Architecture**
   - **Zero `UnityInjector` or `System.Windows.Forms` runtime dependencies**: Keyboard shortcuts use native Win32 `SendInput`, and all plugin settings bind directly to BepInEx `ConfigEntry<T>` (compatible with `BepInEx.ConfigurationManager` and live hot-reload).
   - **Dual-Version Support**: Dedicated builds for COM3D2 (`COM3D2.VoiceShortcutManagerRE.Plugin.dll`, `net35` / Unity 5.6.4) and COM3D2.5 (`COM3D25.VoiceShortcutManagerRE.Plugin.dll`, `net48` / Unity 2022.3), with runtime name-based `SlotID`/`MPN` caching and COM3D2.5 CRC/KCES body sub-slot support.
   - **Embedded Icons**: Default GearMenu icons are embedded directly in the DLL (you can still drop custom `.png` overrides into `BepInEx/config/VoiceShortcutManagerRE/`).
   - **Non-Destructive Legacy Import**: Detects existing UnityInjector configs under `Sybaris/UnityInjector/Config/VoiceShortcutManager/` and lets you import them into BepInEx without touching or deleting your old files.

2. **In-Game Scene-Aware Voice Command Manager UI (`Ctrl + F8`)**
   - Open anytime via **`Ctrl + F8`** (configurable) or the GearMenu button.
   - **Scene-Aware Command Browser**: Lists voice commands grouped by category (Yotogi, Clothing, Props, ShapeKeys, ShapeKey Animations, Face/System, VibeYourMaid, Shortcuts), filtered to what is valid in the current scene—with a toggle to inspect unavailable commands and why they are currently unavailable.
   - **Search, Test & Diagnostics**: Real-time search/filter, one-click test execution without speaking, live recognition history with confidence levels, and duplicate phrase conflict diagnostics.
   - **Create & Manage Commands In-Game (Instant Hot-Reload)**: Add or delete voice commands directly in the UI—automatically persisted to XML and hot-reloaded into Windows speech recognition:
     - **Shortcuts**: Bind voice phrases & GearMenu entries to keyboard shortcuts.
     - **ShapeKeys**: Browse live ShapeKeys on active maids with real-time value preview before saving.
     - **ShapeKey Animations**: Configure ping-pong `min` / `max` / `speed` and stop behavior (`HoldCurrent`, `ResetToZero`, `ReleaseToGame`).
     - **Props (`.menu`)**: Pick directly from currently equipped maid items/accessories.
     - **Yotogi Aliases**: Pick directly from live Yotogi commands in the current scene.
     - **Built-in Action Phrases**: Append or remove trigger phrases for built-in clothing, accessory, face, and system actions.
     - **VibeYourMaid (VYM) Commands**: Add custom VYM voice triggers (optional integration discovered automatically via pure reflection).
   - Includes multi-language UI (`Auto`, `zh-CN`, `en`, `ja`), HiDPI auto-scaling, camera/input lock while interacting, and an optional on-screen Numpad UI.

3. **ShapekeyMaster-Inspired Harmony ShapeKey Engine**
   - **Prefix-Only Harmony Patching on `TMorph` & COM3D2.5 `TMorphSkin`**: Enforces static overrides and animations across standard bodies, faces, accessories, and COM3D2.5 CRC/KCES sub-slots so game ticks, clothing changes, and facial expressions no longer wipe out voice-applied ShapeKeys.
   - **Cooperative Coexistence with `COM3D2.ShapekeyMaster`**: Uses `[HarmonyAfter("org.krypto5863.com3d2.shapekeymaster")]` and `Priority.Low` so both plugins work smoothly side by side.
   - **Zero-GC Hot Path & Configurable Throttle**: Batched per-`TMorph` updates with zero per-frame allocations, configurable body animation refresh rate (`ShapeKeyBodyAnimHz`, default `30 Hz`), plus Pause / Resume / Release controls.
   - **Blacklist-Filtered Live Discovery**: Ships with a default game-managed ShapeKey blacklist (`ShapeKeyBlacklist.xml`, customizable) to keep the in-game ShapeKey picker clean and focused on useful morphs.

### Requirements

- **Game**: COM3D2 (2.x / Unity 5.6.4) or COM3D2.5 (3.x / Unity 2022.3)
- **Mod Loader**: **BepInEx 5.x** installed in the game directory
- **OS**: Windows with speech recognition enabled (`UnityEngine.Windows.Speech.KeywordRecognizer`)
- *(Optional)* `BepInEx.ConfigurationManager` for editing `.cfg` settings in-game
- *(Optional)* `VibeYourMaid` (v2.1.0.0+) for VYM voice commands
- *Building from source*: .NET SDK 10+ and internet access to restore NuGet packages

### Installation

1. Download the release archive matching your game version from the [Releases](../../releases) page:
   - **COM3D2 (2.x)**: `COM3D2.VoiceShortcutManagerRE.Plugin-<version>.zip`
   - **COM3D2.5 (3.x)**: `COM3D25.VoiceShortcutManagerRE.Plugin-<version>.zip`
2. Extract the archive directly into your **game root directory**:
   - Plugin DLL: `BepInEx/plugins/VoiceShortcutManagerRE/COM3D2.VoiceShortcutManagerRE.Plugin.dll` (or `COM3D25.VoiceShortcutManagerRE.Plugin.dll`)
3. Launch the game once. Configuration files will be generated automatically:
   - **BepInEx Settings**: `BepInEx/config/COM3D2.VoiceShortcutManagerRE.Plugin.cfg`
   - **Voice / Shortcut / ShapeKey XMLs** (`BepInEx/config/VoiceShortcutManagerRE/`):
     - `VoiceConfig.xml` — Yotogi aliases, clothing/accessory/face/system phrases, props, ShapeKeys & ShapeKey animations
     - `VymConfig.xml` — VibeYourMaid voice commands
     - `Shortcuts.xml` — Keyboard & GearMenu voice shortcuts
     - `ShapeKeyBlacklist.xml` — Optional customizations to the ShapeKey discovery blacklist
   - *(Optional)* Custom GearMenu icons: place override `.png` files under `BepInEx/config/VoiceShortcutManagerRE/`.

> **Note**: Release archives intentionally omit `.xml` files so updating the plugin never overwrites your existing custom voice configurations.

### Migrating from the Legacy UnityInjector Version

If you previously used `COM3D2.VoiceShortcutManager.Plugin.dll` under `Sybaris/UnityInjector/`:

1. **Remove or disable the old DLL** (`Sybaris/UnityInjector/COM3D2.VoiceShortcutManager.Plugin.dll` or `COM3D25.VoiceShortcutManager.Plugin.dll`) so both versions do not compete for the microphone or GearMenu.
2. **Keep** your old config folder at `Sybaris/UnityInjector/Config/VoiceShortcutManager/` intact.
3. Install **VoiceShortcutManagerRE** into `BepInEx/plugins/VoiceShortcutManagerRE/` and start the game.
4. Open the in-game Voice Command Manager UI (**`Ctrl + F8`**) and click **Import Legacy Config**.
   - Imports settings from `VoiceShortcutManager.xml` into `BepInEx/config/COM3D2.VoiceShortcutManagerRE.Plugin.cfg` and `menuList` into `Shortcuts.xml`, plus copies/normalizes `VoiceConfig.xml` and `VymConfig.xml` into `BepInEx/config/VoiceShortcutManagerRE/`.
   - The import is **non-destructive**: your original `Sybaris/UnityInjector/Config/VoiceShortcutManager/` files are never modified or deleted.

### Usage Example

<details>
<summary>ShapeKey &amp; ShapeKey Animation XML Example (<code>BepInEx/config/VoiceShortcutManagerRE/VoiceConfig.xml</code>)</summary>

You can create these entries directly inside the **`Ctrl + F8`** UI (using the live ShapeKey browser and equipped-item picker), or edit `VoiceConfig.xml` manually. Example controlling the [facehugger mod](https://mega.nz/folder/U6Jy0a6a#Pv5G9G_J5zoYc46TVmz6iA): say `butt facehugger` to equip it, then say `Facehugger ready` and `Facehugger animation` to animate it.

```xml
    <propVoiceList>
        <PropVoiceInfo>
            <voice>
                <string>butt facehugger</string>
            </voice>
            <props>
                <PropInfo>
                    <mpn>accanl</mpn>
                    <filename>InoryS_FaceHugger_accanl_z1.menu</filename>
                    <temp>false</temp>
                </PropInfo>
            </props>
            <masks>
                <MaskInfo>
                    <slot>accAnl</slot>
                    <visible>true</visible>
                </MaskInfo>
            </masks>
        </PropVoiceInfo>
        <PropVoiceInfo>
            <voice>
                <string>cancle butt facehugger</string>
            </voice>
            <props>
                <PropInfo>
                    <mpn>accanl</mpn>
                    <filename>_i_accanl_del.menu</filename>
                    <temp>false</temp>
                </PropInfo>
            </props>
            <masks>
                <MaskInfo>
                    <slot>accAnl</slot>
                    <visible>true</visible>
                </MaskInfo>
            </masks>
        </PropVoiceInfo>
    </propVoiceList>

    <shapeKeyList>
        <ShapeKeyInfo>
            <shapeKey>facehugger_ready</shapeKey>
            <value>1</value>
            <voice>
                <string>Facehugger ready</string>
                <string>Facehugger ready to insert</string>
            </voice>
        </ShapeKeyInfo>
        <ShapeKeyInfo>
            <shapeKey>facehugger_ready</shapeKey>
            <value>0</value>
            <voice>
                <string>Facehugger cancel ready</string>
                <string>Facehugger cancel ready to insert</string>
                <string>Cancel Facehugger ready to insert</string>
            </voice>
        </ShapeKeyInfo>
        <ShapeKeyInfo>
            <shapeKey>facehugger_insert</shapeKey>
            <value>1</value>
            <voice>
                <string>Facehugger insert</string>
            </voice>
        </ShapeKeyInfo>
        <ShapeKeyInfo>
            <shapeKey>facehugger_insert</shapeKey>
            <value>0</value>
            <voice>
                <string>Cancel facehugger insert</string>
            </voice>
        </ShapeKeyInfo>
    </shapeKeyList>

    <shapeKeyAnimationList>
        <ShapeKeyAnimationInfo>
            <shapeKey>facehugger_insert</shapeKey>
            <min>0</min>
            <max>1</max>
            <speed>0.5</speed>
            <startVoice>
                <string>Facehugger insert animation</string>
                <string>Facehugger animation</string>
            </startVoice>
            <stopVoice>
                <string>Cancel facehugger insert animation</string>
                <string>Cancel facehugger animation</string>
            </stopVoice>
        </ShapeKeyAnimationInfo>
    </shapeKeyAnimationList>
```

</details>

### Build from Source

NuGet feeds (`nuget.bepinex.dev`, `nuget.samboy.dev`, `nuget.org`) are preconfigured in `COM3D2.VoiceShortcutManagerRE.Plugin/COM3D2.VoiceShortcutManagerRE.Plugin.csproj` for `COM3D2.GameLibs`, `UnityEngine.Modules`, and `BepInEx.Core`.

```bash
# COM3D2 (2.x, Unity 5.6.4, net35)
dotnet build COM3D2.VoiceShortcutManagerRE.Plugin.sln -c COM3D2-Release

# COM3D2.5 (3.x, Unity 2022.3, net48)
dotnet build COM3D2.VoiceShortcutManagerRE.Plugin.sln -c COM3D25_UNITY_2022-Release
```

Build outputs:
- **COM3D2**: `COM3D2.VoiceShortcutManagerRE.Plugin/bin/Release/COM3D2/net35/COM3D2.VoiceShortcutManagerRE.Plugin.dll`
- **COM3D2.5**: `COM3D2.VoiceShortcutManagerRE.Plugin/bin/Release/COM3D25/net48/COM3D25.VoiceShortcutManagerRE.Plugin.dll`

### Credits & Notice

- **Original Plugin**: Originally created by [@ankokusamochi](https://x.com/ankokusamochi) ([original release post](https://x.com/ankokusamochi/status/1857758072518705453)). All original rights belong to [@ankokusamochi](https://x.com/ankokusamochi). If the original author prefers this repository not to be hosted here, please reach out and it will be removed.
- **ShapeKey Architecture**: Inspired by [COM3D2.ShapekeyMaster](https://github.com/krypto5863/COM3D2.ShapekeyMaster) by `krypto5863` (Harmony `TMorph` persistence pattern and default game-managed ShapeKey blacklist).
- **BepInEx 5 Project Template & CI**: Based on [COM3D2.PluginTemplate](https://github.com/MeidoPromotionAssociation/COM3D2.PluginTemplate) by MeidoPromotionAssociation.

Original README license excerpt:
```text
## ソースコードについて
- ソースコードの流用、改変、再配布用は自由に行ってもらって構いません
- GearMenu.cs はラベル開業対応とアイコン画像の切替ができるように一部改修しています
- アイコン画像は以下のフリーアイコンを利用しています
  https://icooon-mono.com/license/
  https://icon-rainbow.com/
```

---

# 简体中文

## COM3D2.VoiceShortcutManagerRE.Plugin

基于原作者 [@ankokusamochi](https://x.com/ankokusamochi) 的 **VoiceShortcutManager** 打造的全新 **BepInEx 5** 重写版本，同时兼容 **COM3D2（2.x / Unity 5.6.4）** 与 **COM3D2.5（3.x / Unity 2022.3）**。

通过 Windows 语音识别控制夜伽指令、服装与配饰穿脱、道具装备、持久化 ShapeKey 变形与循环动画、VibeYourMaid 联动操作以及键盘/齿轮菜单快捷键，现已内置**游戏内场景感知语音指令管理界面**与基于 **Harmony** 的全新 ShapeKey 引擎。

### 核心特性与全新改进

1. **纯 BepInEx 5 架构**
   - **零 `UnityInjector` 与 `System.Windows.Forms` 运行时依赖**：键盘快捷键采用原生 Win32 `SendInput` 模拟；所有插件参数均绑定为标准 BepInEx `ConfigEntry<T>`，原生支持 `BepInEx.ConfigurationManager` 可视化修改与实时热重载。
   - **双版本独立构建**：提供 COM3D2（`COM3D2.VoiceShortcutManagerRE.Plugin.dll`，`net35` / Unity 5.6.4）与 COM3D2.5（`COM3D25.VoiceShortcutManagerRE.Plugin.dll`，`net48` / Unity 2022.3）两个构建目标，运行时按名称解析并缓存 `SlotID` / `MPN`，完整兼容 COM3D2.5 CRC/KCES 身体子槽位。
   - **图标内嵌 DLL**：默认齿轮菜单图标已直接作为嵌入式资源打包进 DLL，无需额外放置图片（如需自定义，仍可在 `BepInEx/config/VoiceShortcutManagerRE/` 下放置同名 `.png` 覆盖）。
   - **旧版配置无损导入**：自动检测 `Sybaris/UnityInjector/Config/VoiceShortcutManager/` 下的旧版配置，支持一键导入至 BepInEx 目录而不修改或删除原文件。

2. **游戏内场景感知语音指令管理界面（默认 `Ctrl + F8`）**
   - 随时按下 **`Ctrl + F8`**（可在配置中修改）或点击齿轮菜单按钮呼出。
   - **场景感知指令总览**：按分类（夜伽、服装配饰、道具、ShapeKey、ShapeKey 动画、表情/系统、VibeYourMaid、快捷键）展示当前场景实际可用的语音指令；也可切换查看当前不可用指令及不可用原因。
   - **搜索、一键测试与诊断**：支持关键字搜索过滤、无需开口即可一键测试执行、实时语音识别历史与置信度显示，以及重复语音短语冲突提示。
   - **界面内新建/管理指令并即时热重载**：无需手改 XML，直接在游戏内新增或删除语音指令，保存后自动重载 Windows 语音识别词库：
     - **快捷键（Shortcuts）**：绑定语音短语、齿轮菜单按钮与组合键。
     - **ShapeKey**：实时浏览当前女仆身上已加载的 ShapeKey，支持滑块实时预览效果后再保存。
     - **ShapeKey 动画**：配置往复动画的 `min` / `max` / `speed` 以及停止行为（保持当前值 / 归零 / 交还游戏）。
     - **道具（Props / `.menu`）**：可直接从当前女仆已穿戴的服装/配饰中选取。
     - **夜伽别名（Yotogi Aliases）**：可直接从当前场景实时的夜伽指令列表中选取。
     - **内置动作短语**：为内置穿脱、表情与系统指令追加或删除自定义触发词。
     - **VibeYourMaid（VYM）指令**：添加自定义 VYM 语音联动指令（纯反射自动检测，未安装 VYM 时自动静默跳过）。
   - 支持多语言界面（`Auto` / 简体中文 / English / 日本語）、HiDPI 自动缩放、操作界面时自动锁定镜头与输入，并保留屏幕数字小键盘功能。

3. **参考 ShapekeyMaster 设计的 Harmony ShapeKey 引擎**
   - **仅 Prefix 补丁覆盖 `TMorph` 与 COM3D2.5 `TMorphSkin`**：同时兼容标准身体、脸部、配饰及 COM3D2.5 CRC/KCES 子槽位，确保语音设定的静态 ShapeKey 与动画在游戏刷新、换装、表情切换时持续生效不被覆盖。
   - **与 `COM3D2.ShapekeyMaster` 友好共存**：使用 `[HarmonyAfter("org.krypto5863.com3d2.shapekeymaster")]` 与 `Priority.Low`，可与 ShapekeyMaster 同时启用互不冲突。
   - **零 GC 热路径与帧率节流**：同一 `TMorph` 每帧合并提交、热路径零堆内存分配，支持配置身体动画更新频率（`ShapeKeyBodyAnimHz`，默认 `30 Hz`）及暂停 / 恢复 / 释放控制。
   - **带黑名单过滤的实时 ShapeKey 发现**：内置常见游戏自管 ShapeKey 黑名单（`ShapeKeyBlacklist.xml`，支持自定义），避免眨眼/口型/基础体型滑块干扰浏览和选择。

### 环境要求

- **游戏**：COM3D2（2.x / Unity 5.6.4）或 COM3D2.5（3.x / Unity 2022.3）
- **插件框架**：游戏目录已安装 **BepInEx 5.x**
- **系统**：开启 Windows 语音识别功能（`UnityEngine.Windows.Speech.KeywordRecognizer`）
- *（可选）* `BepInEx.ConfigurationManager`（用于在游戏内调整 `.cfg` 配置）
- *（可选）* `VibeYourMaid`（2.1.0.0 及以上，用于 VYM 语音联动）
- *从源码编译需要*：.NET SDK 10+ 及联网还原 NuGet 包

### 安装与配置路径

1. 前往 [Releases](../../releases) 页面下载对应游戏版本的压缩包：
   - **COM3D2（2.x）**：`COM3D2.VoiceShortcutManagerRE.Plugin-<版本号>.zip`
   - **COM3D2.5（3.x）**：`COM3D25.VoiceShortcutManagerRE.Plugin-<版本号>.zip`
2. 直接解压至**游戏根目录**：
   - 插件主文件：`BepInEx/plugins/VoiceShortcutManagerRE/COM3D2.VoiceShortcutManagerRE.Plugin.dll`（或 `COM3D25.VoiceShortcutManagerRE.Plugin.dll`）
3. 启动游戏一次，插件会自动生成以下配置文件：
   - **BepInEx 主配置**：`BepInEx/config/COM3D2.VoiceShortcutManagerRE.Plugin.cfg`
   - **语音 / 快捷键 / ShapeKey XML 配置目录**（`BepInEx/config/VoiceShortcutManagerRE/`）：
     - `VoiceConfig.xml` — 夜伽别名、服装/配饰/表情/系统短语、道具、ShapeKey 与动画配置
     - `VymConfig.xml` — VibeYourMaid 联动语音配置
     - `Shortcuts.xml` — 键盘快捷键与齿轮菜单语音配置
     - `ShapeKeyBlacklist.xml` — ShapeKey 浏览黑名单自定义项
   - *（可选）* 自定义齿轮菜单图标：将同名 `.png` 文件放入 `BepInEx/config/VoiceShortcutManagerRE/` 即可覆盖内嵌图标。

> **注意**：发布压缩包刻意不包含 `.xml` 文件，覆盖更新插件时绝不会冲掉你原有的自定义语音配置。

### 从旧版 UnityInjector 版本迁移

如果你此前在 `Sybaris/UnityInjector/` 下使用旧版 `COM3D2.VoiceShortcutManager.Plugin.dll`：

1. **移除或停用旧版 DLL**（`Sybaris/UnityInjector/COM3D2.VoiceShortcutManager.Plugin.dll` 或 `COM3D25.VoiceShortcutManager.Plugin.dll`），避免新旧插件同时抢占麦克风与齿轮菜单。
2. **保留**原有的旧配置目录 `Sybaris/UnityInjector/Config/VoiceShortcutManager/`。
3. 将新版 **VoiceShortcutManagerRE** 解压安装至 `BepInEx/plugins/VoiceShortcutManagerRE/` 并启动游戏。
4. 在游戏内按 **`Ctrl + F8`** 打开语音指令管理界面，点击**导入旧版配置（Import Legacy Config）**即可：
   - 自动将 `VoiceShortcutManager.xml` 中的设置迁移到 `BepInEx/config/COM3D2.VoiceShortcutManagerRE.Plugin.cfg`、将 `menuList` 迁移至 `Shortcuts.xml`，并将 `VoiceConfig.xml` 与 `VymConfig.xml` 导入规范化至 `BepInEx/config/VoiceShortcutManagerRE/`。
   - 导入过程完全**无损**：不会修改或删除原有的 `Sybaris/UnityInjector/Config/VoiceShortcutManager/` 文件。

### 使用示例

<details>
<summary>ShapeKey 与 ShapeKey 动画 XML 配置示例（<code>BepInEx/config/VoiceShortcutManagerRE/VoiceConfig.xml</code>）</summary>

你可以直接在 **`Ctrl + F8`** 管理界面内通过实时 ShapeKey 浏览器与已穿戴道具选择器创建这些指令，也可以手动编辑 `VoiceConfig.xml`。以下以语音控制 [facehugger mod](https://mega.nz/folder/U6Jy0a6a#Pv5G9G_J5zoYc46TVmz6iA) 为例：说出 `butt facehugger` 穿戴，再说出 `Facehugger ready` 与 `Facehugger animation` 即可驱动其循环变形。

```xml
    <propVoiceList>
        <PropVoiceInfo>
            <voice>
                <string>butt facehugger</string>
            </voice>
            <props>
                <PropInfo>
                    <mpn>accanl</mpn>
                    <filename>InoryS_FaceHugger_accanl_z1.menu</filename>
                    <temp>false</temp>
                </PropInfo>
            </props>
            <masks>
                <MaskInfo>
                    <slot>accAnl</slot>
                    <visible>true</visible>
                </MaskInfo>
            </masks>
        </PropVoiceInfo>
        <PropVoiceInfo>
            <voice>
                <string>cancle butt facehugger</string>
            </voice>
            <props>
                <PropInfo>
                    <mpn>accanl</mpn>
                    <filename>_i_accanl_del.menu</filename>
                    <temp>false</temp>
                </PropInfo>
            </props>
            <masks>
                <MaskInfo>
                    <slot>accAnl</slot>
                    <visible>true</visible>
                </MaskInfo>
            </masks>
        </PropVoiceInfo>
    </propVoiceList>

    <shapeKeyList>
        <ShapeKeyInfo>
            <shapeKey>facehugger_ready</shapeKey>
            <value>1</value>
            <voice>
                <string>Facehugger ready</string>
                <string>Facehugger ready to insert</string>
            </voice>
        </ShapeKeyInfo>
        <ShapeKeyInfo>
            <shapeKey>facehugger_ready</shapeKey>
            <value>0</value>
            <voice>
                <string>Facehugger cancel ready</string>
                <string>Facehugger cancel ready to insert</string>
                <string>Cancel Facehugger ready to insert</string>
            </voice>
        </ShapeKeyInfo>
        <ShapeKeyInfo>
            <shapeKey>facehugger_insert</shapeKey>
            <value>1</value>
            <voice>
                <string>Facehugger insert</string>
            </voice>
        </ShapeKeyInfo>
        <ShapeKeyInfo>
            <shapeKey>facehugger_insert</shapeKey>
            <value>0</value>
            <voice>
                <string>Cancel facehugger insert</string>
            </voice>
        </ShapeKeyInfo>
    </shapeKeyList>

    <shapeKeyAnimationList>
        <ShapeKeyAnimationInfo>
            <shapeKey>facehugger_insert</shapeKey>
            <min>0</min>
            <max>1</max>
            <speed>0.5</speed>
            <startVoice>
                <string>Facehugger insert animation</string>
                <string>Facehugger animation</string>
            </startVoice>
            <stopVoice>
                <string>Cancel facehugger insert animation</string>
                <string>Cancel facehugger animation</string>
            </stopVoice>
        </ShapeKeyAnimationInfo>
    </shapeKeyAnimationList>
```

</details>

### 从源码构建

`COM3D2.VoiceShortcutManagerRE.Plugin/COM3D2.VoiceShortcutManagerRE.Plugin.csproj` 已预配置 BepInEx 与 Unity 相关 NuGet 源，构建时会自动还原 `COM3D2.GameLibs`、`UnityEngine.Modules` 与 `BepInEx.Core` 依赖。

```bash
# 构建 COM3D2 版本 (2.x, Unity 5.6.4, net35)
dotnet build COM3D2.VoiceShortcutManagerRE.Plugin.sln -c COM3D2-Release

# 构建 COM3D2.5 版本 (3.x, Unity 2022.3, net48)
dotnet build COM3D2.VoiceShortcutManagerRE.Plugin.sln -c COM3D25_UNITY_2022-Release
```

输出产物路径：
- **COM3D2**：`COM3D2.VoiceShortcutManagerRE.Plugin/bin/Release/COM3D2/net35/COM3D2.VoiceShortcutManagerRE.Plugin.dll`
- **COM3D2.5**：`COM3D2.VoiceShortcutManagerRE.Plugin/bin/Release/COM3D25/net48/COM3D25.VoiceShortcutManagerRE.Plugin.dll`

### 致谢与声明

- **原版插件**：原作者为 [@ankokusamochi](https://x.com/ankokusamochi)（[原发布地址](https://x.com/ankokusamochi/status/1857758072518705453)）。所有原始版权归原作者 [@ankokusamochi](https://x.com/ankokusamochi) 所有；如原作者不希望本仓库继续公开，请联系移除。
- **ShapeKey 引擎参考**：参考了 `krypto5863` 的 [COM3D2.ShapekeyMaster](https://github.com/krypto5863/COM3D2.ShapekeyMaster)（基于 Harmony 的 `TMorph` 持久化机制与默认游戏内置 ShapeKey 黑名单）。
- **BepInEx 5 工程模板与自动化发布**：参考了 MeidoPromotionAssociation 的 [COM3D2.PluginTemplate](https://github.com/MeidoPromotionAssociation/COM3D2.PluginTemplate)。

原版 README 授权说明：
```text
## ソースコードについて
- ソースコードの流用、改変、再配布用は自由に行ってもらって構いません
- GearMenu.cs はラベル開業対応とアイコン画像の切替ができるように一部改修しています
- アイコン画像は以下のフリーアイコンを利用しています
  https://icooon-mono.com/license/
  https://icon-rainbow.com/
```

---

# KISS Rule

[KISS](https://www.kisskiss.tv/) is the company/brand that makes these games.

*This Project is not owned or endorsed by KISS.

*This MOD is outside the scope of KISS's customer support.

*KISS will take no responsibility for any problems incurred while using this MOD.

*KISS cannot be held responsible for any problems that may arise when using MODs.

*If any problem occurs, please do not contact KISS.

```
KISS 規約
配布する場合は、利用者が目にする箇所に以下の記述を追記して下さい。

・原作がMOD作成者にある場合、又は、原作が「カスタムメイド3D2」のみに存在する内部データの場合、又は、原作が「カスタムメイド3D2」と「カスタムオーダーメイド3D2」の両方に存在する内部データの場合。
※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」を購入されている方のみが利用できます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」上で表示する目的以外の利用は禁止します。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。

・原作が「カスタムオーダーメイド3D2(GP01含む)」の内部データのみにある場合。
※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」を購入されている方のみが利用できます。
※「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」上で表示する目的以外の利用は禁止します。
※「カスタムメイド3D2」上では利用しないで下さい。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。

・原作が「CR EditSystem」（KCES以降を含む。「カスタムオーダーメイド3D2.5＋KCES2」を含む）の内部データのみにある場合。
※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「CR EditSystem」（KCES以降を含む）を購入されている方のみが利用できます。
※「CR EditSystem」（KCES以降を含む）上で表示する目的以外の利用は禁止します。
※「カスタムメイド3D2」「カスタムオーダーメイド3D2」「カスタムロマンスシティ3D3」上では利用しないで下さい。
※同じKCES2であっても、「カスタムロマンスシティ3D3」に搭載のKCES2上では利用しないで下さい。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。

・原作が「カスタムロマンスシティ3D3」（搭載のKCES2を含む）の内部データのみにある場合。
※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「カスタムロマンスシティ3D3」を購入されている方のみが利用できます。
※「カスタムロマンスシティ3D3」上で表示する目的以外の利用は禁止します。
※「カスタムメイド3D2」「カスタムオーダーメイド3D2」「CR EditSystem」（KCES以降を含む）上では利用しないで下さい。
※同じKCES2であっても、「カスタムオーダーメイド3D2.5＋KCES2」上では利用しないで下さい。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。
```
