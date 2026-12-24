[English](#english) | [简体中文](#%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87)

# English

## COM3D2.VoiceShortcutManager

A personal fork of **VoiceShortcutManager** (originally by [@ankokusamochi](https://x.com/ankokusamochi)), built on **UnityInjector** and supporting both **COM3D2 (2.x / Unity 5.6.4)** and **COM3D2.5 (3.x / Unity 2022.3)**.

Control Yotogi commands, clothing/accessory slots, ShapeKeys, VibeYourMaid actions, and Gear Menu shortcuts via Windows voice recognition, with an optional on-screen numpad.

### Key Additions & Improvements

- **Dual-Version Compatibility (COM3D2 & COM3D2.5)**:
  - Builds both `COM3D2.VoiceShortcutManager.Plugin.dll` (`net35` / Unity 5.6.4) and `COM3D25.VoiceShortcutManager.Plugin.dll` (`net48` / Unity 2022.3).
  - Resolves `TBody.SlotID` and `MPN` by name at runtime with caching, avoiding enum index shifts across game updates (e.g., COM3D2.5 3.49+ `SlotID.outerwear` and new `MPN` additions).
  - Supports COM3D2.5 CRC/KCES body sub-slots (`goSlot[i, j]`), additional clothing/accessory slots (`outerwear`, `jacket`, `vest`, `shirt`, `mizugi_top`, `mizugi_buttom`, `slip`, `accUde_2`, `accHead_2`, `accHat_2`, `accAshi_2`, `accKoshi`), and CRC Hadake (`mekureController`).
  - Decouples optional VibeYourMaid integration via pure reflection (auto-discovers loaded `CM3D2.VibeYourMaid.Plugin.API` across assembly names).
- **Extra Accessory Slot Voice Controls**:
  - Added dress/undress voice commands for `accXXX`, `accShippo`, `accVag`, `accAnl`, `accSenaka`, `accHeso`, `accHana`, and `accAshi` (including `accAshi_2` on COM3D2.5).
- **ShapeKey & ShapeKey Animation Support**:
  - Added `shapeKeyList` (set static ShapeKey values by voice) and `shapeKeyAnimationList` (start/stop ping-pong ShapeKey animations by voice) in `VoiceConfig.xml`.
  - Optimized animation playback with target `(TMorph, index)` caching, batched per-`TMorph` `FixBlendValues()` submission (zero per-frame GC allocation), and `FixBlendValues_Face()` support for face ShapeKeys.

### Requirements

- COM3D2 (2.x) or COM3D2.5 (3.x / Unity 2022.3)
- **UnityInjector** environment (e.g., BepInEx 5 + `BepInEx.SybarisLoader.Patcher`, or Sybaris)
- *(Optional)* `VibeYourMaid` (v2.1.0.0+) for VYM integration commands
- Building from source: .NET SDK 10+ and internet access to restore NuGet packages

### Installation

1. Download the matching release archive from the [Releases](../../releases) page:
   - **COM3D2 (2.x)**: `COM3D2.VoiceShortcutManager.Plugin-<version>.zip`
   - **COM3D2.5 (3.x)**: `COM3D25.VoiceShortcutManager.Plugin-<version>.zip`
2. Extract directly into your game root directory:
   - Plugin DLL: `Sybaris/UnityInjector/COM3D2.VoiceShortcutManager.Plugin.dll` (or `COM3D25.VoiceShortcutManager.Plugin.dll`)
   - Gear Menu Icons: `Sybaris/UnityInjector/Config/VoiceShortcutManager/*.png`
3. Launch the game once to automatically generate the default XML configs under `Sybaris/UnityInjector/Config/VoiceShortcutManager/`:
   - `VoiceShortcutManager.xml`
   - `VoiceConfig.xml`
   - `VymConfig.xml`

> **Note**: Release archives intentionally omit `.xml` files so updating the plugin will not overwrite your existing custom voice configurations.

### Usage Example

<details>
<summary>ShapeKey &amp; ShapeKey Animation Example (VoiceConfig.xml)</summary>

Use voice to control my [facehugger mod](https://mega.nz/folder/U6Jy0a6a#Pv5G9G_J5zoYc46TVmz6iA): say `butt facehugger` to equip it, then say `Facehugger ready` and `Facehugger animation` to animate it.

```xml
    <propVoiceList>
        <PropVoiceInfo>
            <voice>
                <string>butt facehugger</string>
            </voice>
            <props>
                <PropInfo>
                    <mpn>accanl</mpn>
                    <filename>InoryS_FaceHugger_蟲姦_accanl_z1.menu</filename>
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

    <!-- Features added in this fork -->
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

### Build

```bash
# COM3D2 (2.x, Unity 5.6.4, net35)
dotnet build COM3D2.VoiceShortcutManager.Plugin.sln -c Release

# COM3D2.5 (3.x, Unity 2022.3, net48)
dotnet build COM3D2.VoiceShortcutManager.Plugin.sln -c Release_2_5
```

Artifacts:
- COM3D2: `bin/Release/net35/COM3D2.VoiceShortcutManager.Plugin.dll`
- COM3D2.5: `bin/Release/net48/COM3D25.VoiceShortcutManager.Plugin.dll`

### Credits & Notice

This plugin was originally created by [@ankokusamochi](https://x.com/ankokusamochi) ([original release post](https://x.com/ankokusamochi/status/1857758072518705453)).

Original README license excerpt:
```text
## ソースコードについて
- ソースコードの流用、改変、再配布用は自由に行ってもらって構いません
- GearMenu.cs はラベル開業対応とアイコン画像の切替ができるように一部改修しています
- アイコン画像は以下のフリーアイコンを利用しています
  https://icooon-mono.com/license/
  https://icon-rainbow.com/
```

All rights belong to the original author [@ankokusamochi](https://x.com/ankokusamochi). If the original author prefers this repository not to be hosted here, please let me know and it will be removed.

---

# 简体中文

## COM3D2.VoiceShortcutManager

基于原作者 [@ankokusamochi](https://x.com/ankokusamochi) 的 **VoiceShortcutManager** 制作的个人修改版，为 **UnityInjector** 插件，现已同时兼容 **COM3D2（2.x / Unity 5.6.4）** 与 **COM3D2.5（3.x / Unity 2022.3）**。

支持通过 Windows 语音识别控制夜伽指令、服装与配饰穿脱、ShapeKey 变形与动画、VibeYourMaid 联动操作以及齿轮菜单快捷键，并附带屏幕数字小键盘。

### 本分支新增功能与改进

- **双版本兼容（COM3D2 & COM3D2.5）**：
  - 同时提供 `COM3D2.VoiceShortcutManager.Plugin.dll`（`net35` / Unity 5.6.4）与 `COM3D25.VoiceShortcutManager.Plugin.dll`（`net48` / Unity 2022.3）。
  - 运行时按名称解析并缓存 `TBody.SlotID` 与 `MPN`，避免不同游戏版本间枚举索引偏移（如 COM3D2.5 3.49+ 新增 `SlotID.outerwear` 等）。
  - 支持 COM3D2.5 新版 CRC/KCES 身体子槽位（`goSlot[i, j]`）、新增服装/配饰槽位（`outerwear`、`jacket`、`vest`、`shirt`、`mizugi_top`、`mizugi_buttom`、`slip`、`accUde_2`、`accHead_2`、`accHat_2`、`accAshi_2`、`accKoshi`）以及半脱（`mekureController`）。
  - VibeYourMaid 联动改为纯反射解耦，可自动查找已加载程序集中的 `CM3D2.VibeYourMaid.Plugin.API`。
- **更多配饰槽位语音穿脱**：
  - 新增 `accXXX`、`accShippo`、`accVag`、`accAnl`、`accSenaka`、`accHeso`、`accHana`、`accAshi`（COM3D2.5 同步支持 `accAshi_2`）的语音穿脱控制。
- **ShapeKey 与 ShapeKey 动画支持**：
  - 在 `VoiceConfig.xml` 中新增 `shapeKeyList`（语音设定静态 ShapeKey 数值）与 `shapeKeyAnimationList`（语音启动/停止往复循环的 ShapeKey 动画）。
  - 动画执行内置 `(TMorph, index)` 目标缓存、同一 `TMorph` 每帧合并一次 `FixBlendValues()` 提交（消除每帧 GC 分配）以及脸部 `FixBlendValues_Face()` 支持。

### 环境要求

- COM3D2（2.x）或 COM3D2.5（3.x / Unity 2022.3）
- **UnityInjector** 插件环境（通常为 BepInEx 5 + `BepInEx.SybarisLoader.Patcher`，或 Sybaris）
- *（可选）* `VibeYourMaid`（2.1.0.0 及以上，用于 VYM 语音联动）
- 从源码编译需要：.NET SDK 10+ 及联网还原 NuGet 包

### 安装与使用

1. 前往 [Releases](../../releases) 页面下载对应游戏版本的压缩包：
   - **COM3D2（2.x）**：`COM3D2.VoiceShortcutManager.Plugin-<版本号>.zip`
   - **COM3D2.5（3.x）**：`COM3D25.VoiceShortcutManager.Plugin-<版本号>.zip`
2. 直接解压至游戏根目录：
   - 插件主文件：`Sybaris/UnityInjector/COM3D2.VoiceShortcutManager.Plugin.dll`（或 `COM3D25.VoiceShortcutManager.Plugin.dll`）
   - 齿轮菜单图标：`Sybaris/UnityInjector/Config/VoiceShortcutManager/*.png`
3. 启动游戏一次，插件会自动在 `Sybaris/UnityInjector/Config/VoiceShortcutManager/` 下生成默认 XML 配置文件：
   - `VoiceShortcutManager.xml`（主配置与齿轮菜单快捷按钮）
   - `VoiceConfig.xml`（语音指令、配饰、夜伽别名及 ShapeKey / 动画配置）
   - `VymConfig.xml`（VibeYourMaid 联动语音配置）

> **注意**：发布压缩包刻意不包含 `.xml` 文件，覆盖更新插件时不会冲掉你已修改的自定义语音配置。

### 使用示例

<details>
<summary>ShapeKey 与 ShapeKey 动画配置示例（VoiceConfig.xml）</summary>

以语音控制 [facehugger mod](https://mega.nz/folder/U6Jy0a6a#Pv5G9G_J5zoYc46TVmz6iA) 为例：说出 `butt facehugger` 穿戴，再说出 `Facehugger ready` 与 `Facehugger animation` 即可驱动其循环变形。

```xml
    <propVoiceList>
        <PropVoiceInfo>
            <voice>
                <string>butt facehugger</string>
            </voice>
            <props>
                <PropInfo>
                    <mpn>accanl</mpn>
                    <filename>InoryS_FaceHugger_蟲姦_accanl_z1.menu</filename>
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

    <!-- 本分支新增功能 -->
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

```bash
# 构建 COM3D2 版本 (2.x, Unity 5.6.4, net35)
dotnet build COM3D2.VoiceShortcutManager.Plugin.sln -c Release

# 构建 COM3D2.5 版本 (3.x, Unity 2022.3, net48)
dotnet build COM3D2.VoiceShortcutManager.Plugin.sln -c Release_2_5
```

输出产物路径：
- COM3D2：`bin/Release/net35/COM3D2.VoiceShortcutManager.Plugin.dll`
- COM3D2.5：`bin/Release/net48/COM3D25.VoiceShortcutManager.Plugin.dll`

### 致谢与声明

本插件原作者为 [@ankokusamochi](https://x.com/ankokusamochi)（[原发布地址](https://x.com/ankokusamochi/status/1857758072518705453)）。

原版 README 授权说明：
```text
## ソースコードについて
- ソースコードの流用、改変、再配布用は自由に行ってもらって構いません
- GearMenu.cs はラベル開業対応とアイコン画像の切替ができるように一部改修しています
- アイコン画像は以下のフリーアイコンを利用しています
  https://icooon-mono.com/license/
  https://icon-rainbow.com/
```

所有原始版权归原作者 [@ankokusamochi](https://x.com/ankokusamochi) 所有。如原作者不希望本仓库继续公开，请联系移除。
