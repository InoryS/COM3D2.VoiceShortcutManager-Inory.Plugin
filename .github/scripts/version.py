#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Function: 读取插件版本号 / Print the plugin version
"""打印插件版本号。

唯一来源是插件主类 `COM3D2.VoiceShortcutManagerRE.Plugin/COM3D2.VoiceShortcutManagerRE.Plugin.cs` 中的
`public const string PluginVersion` 常量：
- .csproj 自动从该常量推导 AssemblyVersion / FileVersion / MyPluginInfo.PLUGIN_VERSION。

发版时只需要改这一处，再打一个同名 tag。本脚本把它和 tag 比对，
避免漏改版本号却照样发出包。

为了兼容对旧版 UnityInjector tag 的手动补发，若默认新文件不存在且未显式传入路径，
会回退检查旧版 `COM3D2.VoiceShortcutManager.Plugin.cs` 中的 `VERSION` 常量。

The single source of truth is the `PluginVersion` constant in
`COM3D2.VoiceShortcutManagerRE.Plugin/Plugin.cs`. A release compares it against
the git tag so a forgotten bump fails the build instead of shipping a wrong version.
Falls back to the legacy `VERSION` constant when invoked on older tags.
"""

import os
import re
import sys

DEFAULT_SOURCE = os.path.join("COM3D2.VoiceShortcutManagerRE.Plugin", "COM3D2.VoiceShortcutManagerRE.Plugin.cs")
LEGACY_SOURCE = "COM3D2.VoiceShortcutManager.Plugin.cs"

PLUGIN_VERSION_PATTERN = re.compile(
    r'(?:public\s+)?const\s+string\s+PluginVersion\s*=\s*"([0-9][0-9.]*)"'
)
LEGACY_VERSION_PATTERN = re.compile(
    r'(?:public\s+)?const\s+string\s+VERSION\s*=\s*"([0-9][0-9.]*)"'
)


def main():
    if len(sys.argv) > 1:
        source = sys.argv[1]
    elif os.path.isfile(DEFAULT_SOURCE):
        source = DEFAULT_SOURCE
    elif os.path.isfile(LEGACY_SOURCE):
        source = LEGACY_SOURCE
    else:
        sys.exit(f"::error::source not found: {DEFAULT_SOURCE}")

    if not os.path.isfile(source):
        sys.exit(f"::error::source not found: {source}")

    with open(source, encoding="utf-8-sig") as f:
        text = f.read()

    match = PLUGIN_VERSION_PATTERN.search(text) or LEGACY_VERSION_PATTERN.search(text)
    if not match:
        sys.exit(f"::error::PluginVersion constant not found in {source}")

    print(match.group(1))


if __name__ == "__main__":
    main()
