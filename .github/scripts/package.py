#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Function: 组装单个目标（COM3D2 / COM3D25）的发布 zip / Assemble the release zip for one target
"""组装发布 zip。

解压到游戏根目录后，直接放入 UnityInjector 插件与图标目录：

    Sybaris/UnityInjector/COM3D2.VoiceShortcutManager.Plugin.dll   (或 COM3D25.VoiceShortcutManager.Plugin.dll)
    Sybaris/UnityInjector/Config/VoiceShortcutManager/*.png
    README.md

不包含 *.xml 配置文件，避免覆盖用户已有的自定义语音配置；首次启动插件时会自动生成最新默认 XML。
XML config files are intentionally omitted so existing user configs are not overwritten;
the plugin auto-generates default XML files on first launch.
"""

import argparse
import os
import sys
import time
import zipfile

# 目标定义 / Target definitions
TARGETS = {
    "COM3D2": {
        "plugin_dll": "COM3D2.VoiceShortcutManager.Plugin.dll",
        "build_dir": "net35",
        "zip_name": "COM3D2.VoiceShortcutManager.Plugin",
    },
    "COM3D25": {
        "plugin_dll": "COM3D25.VoiceShortcutManager.Plugin.dll",
        "build_dir": "net48",
        "zip_name": "COM3D25.VoiceShortcutManager.Plugin",
    },
}


def zip_date_time(path=None):
    """zip 条目时间戳：文件用自己的修改时间，目录用打包时刻。
    Timestamp for a zip entry: a file keeps its own modification time, a directory gets
    the packaging time."""
    stamp = os.path.getmtime(path) if path else time.time()
    local = time.localtime(stamp)
    # zip 的时间字段最早只能表示 1980 年 / the zip timestamp cannot represent years before 1980
    if local.tm_year < 1980:
        return (1980, 1, 1, 0, 0, 0)
    return local[:6]


def add_dir(zf, name):
    info = zipfile.ZipInfo(name.rstrip("/") + "/", date_time=zip_date_time())
    info.external_attr = (0o40755 << 16) | 0x10
    info.compress_type = zipfile.ZIP_STORED
    zf.writestr(info, b"")


def add_file(zf, src, arcname):
    info = zipfile.ZipInfo(arcname, date_time=zip_date_time(src))
    info.external_attr = 0o100644 << 16
    info.compress_type = zipfile.ZIP_DEFLATED
    with open(src, "rb") as f:
        zf.writestr(info, f.read(), compresslevel=9)


def main():
    parser = argparse.ArgumentParser(description="Assemble a release zip")
    parser.add_argument("--target", required=True, choices=sorted(TARGETS))
    parser.add_argument("--version", required=True, help="例如 2.3.1 / e.g. 2.3.1")
    parser.add_argument("--build-root", required=True,
                        help="dotnet build 的输出根目录（bin/Release）/ dotnet build output root")
    parser.add_argument("--repo-root", default=".", help="仓库根目录 / repository root")
    parser.add_argument("--output-dir", default="dist", help="zip 输出目录 / output directory")
    args = parser.parse_args()

    target = TARGETS[args.target]
    repo_root = os.path.abspath(args.repo_root)
    build_dir = os.path.join(os.path.abspath(args.build_root), target["build_dir"])

    if not os.path.isdir(build_dir):
        sys.exit(f"::error::build output not found: {build_dir}")

    plugin_dll_name = target["plugin_dll"]
    plugin_dll_path = os.path.join(build_dir, plugin_dll_name)
    if not os.path.isfile(plugin_dll_path):
        sys.exit(f"::error::{plugin_dll_name} not found in {build_dir}")

    readme_md = os.path.join(repo_root, "README.md")
    if not os.path.isfile(readme_md):
        sys.exit(f"::error::missing file: {readme_md}")

    conf_dir = os.path.join(repo_root, "conf")
    icon_files = []
    if os.path.isdir(conf_dir):
        for name in sorted(os.listdir(conf_dir)):
            if name.lower().endswith(".png"):
                icon_files.append((os.path.join(conf_dir, name), name))

    out_dir = os.path.join(repo_root, args.output_dir)
    os.makedirs(out_dir, exist_ok=True)
    zip_path = os.path.join(out_dir, f"{target['zip_name']}-{args.version}.zip")

    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        add_dir(zf, "Sybaris")
        add_dir(zf, "Sybaris/UnityInjector")
        add_file(zf, plugin_dll_path, f"Sybaris/UnityInjector/{plugin_dll_name}")

        if icon_files:
            add_dir(zf, "Sybaris/UnityInjector/Config")
            add_dir(zf, "Sybaris/UnityInjector/Config/VoiceShortcutManager")
            for src, name in icon_files:
                add_file(zf, src, f"Sybaris/UnityInjector/Config/VoiceShortcutManager/{name}")

        add_file(zf, readme_md, "README.md")

        license_file = os.path.join(repo_root, "LICENSE")
        if os.path.isfile(license_file):
            add_file(zf, license_file, "LICENSE")

    # 自检：不允许出现 pdb 或误打包 xml / Sanity check: no pdb or xml
    with zipfile.ZipFile(zip_path) as zf:
        names = zf.namelist()
    bad = [n for n in names if n.lower().endswith((".pdb", ".xml"))]
    if bad:
        sys.exit(f"::error::unexpected entries in {zip_path}: {bad}")

    size = os.path.getsize(zip_path)
    print(f"built {zip_path} ({len(names)} entries, {size} bytes)")
    print(f"  plugin dll: {plugin_dll_name}")
    print(f"  icons: {len(icon_files)}")


if __name__ == "__main__":
    main()
