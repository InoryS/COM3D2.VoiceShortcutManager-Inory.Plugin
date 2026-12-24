#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Function: 读取插件版本号 / Print the plugin version
"""打印插件版本号。

唯一来源是插件主类里的 `public const string VERSION` 常量：
- AssemblyVersion、PluginVersion 特性和运行时配置文件版本都直接引用该常量。

所以发版时只需要改这一处，再打一个同名 tag。本脚本把它和 tag 比对，
避免漏改版本号却照样发出包。

The single source is the VERSION constant in the plugin class: AssemblyVersion,
PluginVersion, and the runtime config version all reference it directly. A release
compares it against the tag so a forgotten bump fails the build instead of shipping
a wrong version.
"""

import os
import re
import sys

DEFAULT_SOURCE = "COM3D2.VoiceShortcutManager.Plugin.cs"

PATTERN = re.compile(
    r'(?:public\s+)?const\s+string\s+VERSION\s*=\s*"([0-9][0-9.]*)"')


def main():
    source = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_SOURCE
    if not os.path.isfile(source):
        sys.exit(f"::error::source not found: {source}")

    with open(source, encoding="utf-8-sig") as f:
        match = PATTERN.search(f.read())

    if not match:
        sys.exit(f"::error::VERSION constant not found in {source}")

    print(match.group(1))


if __name__ == "__main__":
    main()
