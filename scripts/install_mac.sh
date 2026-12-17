#!/usr/bin/env bash
# AVProZoom macOS 安装 / 卸载脚本（BepInEx 5.4.23.6 macos_universal）
# 来源：limit-x | https://github.com/limit-x/AVProZoom
# 注意：开发机为 Windows，本脚本与 macOS 路径均未实机验证，请按 README 的 macOS 说明操作并反馈日志。
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
MAC_ZIP="$ROOT/third_party/BepInEx_macos_universal_5.4.23.6.zip"
MAC_SHA="2e711e21f6570da964fce4654b1976500dbe043f61778bce0008500078564638"
DLL="$ROOT/dist/AVProZoom.dll"
MOD_DIR="AVProZoom"

usage() {
    echo "用法: $0 [/path/to/Game.app] [--uninstall]"
    echo "  不传路径时尝试在 Steam 库中查找 你好！我们还有场恋爱没谈 目录下的 .app"
    exit 1
}

APP=""
UNINSTALL=0
while [ $# -gt 0 ]; do
    case "$1" in
        --uninstall|-u) UNINSTALL=1 ;;
        -h|--help) usage ;;
        *) APP="$1" ;;
    esac
    shift
done

if [ -z "$APP" ]; then
    CAND="$HOME/Library/Application Support/Steam/steamapps/common/你好！我们还有场恋爱没谈"
    if [ -d "$CAND" ]; then
        APP="$(find "$CAND" -maxdepth 1 -name '*.app' -type d | head -n 1 || true)"
    fi
fi
[ -n "$APP" ] || { echo "未找到游戏 .app，请把 .app 路径作为参数传入。"; usage; }

if [ -d "$APP" ] && [ "${APP##*.}" != "app" ]; then
    APP="$(find "$APP" -maxdepth 2 -name '*.app' -type d | head -n 1 || true)"
fi
[ -d "$APP" ] || { echo "错误：找不到 .app：$APP"; exit 1; }
APP="$(cd "$(dirname "$APP")" && pwd)/$(basename "$APP")"
APP_NAME="$(basename "$APP")"
GAME_ROOT="$(dirname "$APP")"

echo "游戏目录：$GAME_ROOT"
echo "App：$APP_NAME"

# 校验是 Unity Mono + AVProVideo 游戏
if ! find "$APP" -path '*Managed/AVProVideo.Extensions.UnityUI.dll' | grep -q .; then
    echo "错误：该 .app 内未找到 Managed/AVProVideo.Extensions.UnityUI.dll"
    exit 1
fi
if ! find "$APP" -path '*Managed/Assembly-CSharp.dll' | grep -q .; then
    echo "错误：该 .app 内未找到 Managed/Assembly-CSharp.dll（可能是 IL2CPP 构建，当前不支持）"
    exit 1
fi

if [ "$UNINSTALL" = "1" ]; then
    PLUG_DIR="$GAME_ROOT/BepInEx/plugins/$MOD_DIR"
    INSTALLED_BY_MOD=0
    if [ -f "$PLUG_DIR/install_manifest.txt" ]; then
        if grep -q '^bepinex_installed_by_mod=True' "$PLUG_DIR/install_manifest.txt"; then
            INSTALLED_BY_MOD=1
        fi
    fi
    rm -rf "$PLUG_DIR"
    rm -f "$GAME_ROOT/BepInEx/config/com.limit-x.avprozoom.cfg"
    if [ "$INSTALLED_BY_MOD" = "1" ]; then
        REMAIN="$(find "$GAME_ROOT/BepInEx/plugins" -mindepth 1 -maxdepth 1 2>/dev/null | wc -l | tr -d ' ')"
        PATChers="$(find "$GAME_ROOT/BepInEx/patchers" -mindepth 1 -maxdepth 1 2>/dev/null | wc -l | tr -d ' ')"
        if [ "$REMAIN" = "0" ] && [ "$PATChers" = "0" ]; then
            rm -rf "$GAME_ROOT/BepInEx"
            rm -f "$GAME_ROOT/libdoorstop.dylib" "$GAME_ROOT/run_bepinex.sh" "$GAME_ROOT/.doorstop_version" "$GAME_ROOT/changelog.txt"
            echo "已移除随本 Mod 安装的 BepInEx（未改动任何游戏原文件）。"
        else
            echo "检测到 BepInEx 中还有其他插件/补丁，已保留加载器，仅移除 AVProZoom。"
        fi
    fi
    echo "卸载完成。"
    exit 0
fi

# ---------- 安装 ----------
[ -f "$MAC_ZIP" ] || { echo "错误：缺少 $MAC_ZIP"; exit 1; }
[ -f "$DLL" ] || { echo "错误：缺少 $DLL"; exit 1; }

ACTUAL_SHA="$(shasum -a 256 "$MAC_ZIP" | awk '{print $1}')"
if [ "$ACTUAL_SHA" != "$MAC_SHA" ]; then
    echo "错误：BepInEx macOS 压缩包 SHA256 校验失败：$ACTUAL_SHA"
    exit 1
fi

INSTALLED_BY_MOD="False"
if [ -f "$GAME_ROOT/BepInEx/plugins/$MOD_DIR/install_manifest.txt" ] && grep -q '^bepinex_installed_by_mod=True' "$GAME_ROOT/BepInEx/plugins/$MOD_DIR/install_manifest.txt"; then
    INSTALLED_BY_MOD="True"
fi
if [ -d "$GAME_ROOT/BepInEx/core" ]; then
    echo "检测到已有 BepInEx：保留现有加载器，只安装 AVProZoom 插件。"
else
    unzip -q -o "$MAC_ZIP" -d "$GAME_ROOT"
    INSTALLED_BY_MOD="True"
    echo "已安装 BepInEx 5.4.23.6（macos_universal）。"
fi

mkdir -p "$GAME_ROOT/BepInEx/plugins/$MOD_DIR" "$GAME_ROOT/BepInEx/config"
cp -f "$DLL" "$GAME_ROOT/BepInEx/plugins/$MOD_DIR/AVProZoom.dll"

# 本游戏切首个场景时会清理未隐藏的 BepInEx 管理器，必须隐藏管理器对象。
CFG="$GAME_ROOT/BepInEx/config/BepInEx.cfg"
if [ ! -f "$CFG" ]; then
    printf '[Chainloader]\nHideManagerGameObject = true\n' > "$CFG"
else
    perl -0777 -pi -e 's/^HideManagerGameObject\s*=\s*\w+/HideManagerGameObject = true/m' "$CFG"
    if ! grep -q '^HideManagerGameObject' "$CFG"; then
        printf '\n[Chainloader]\nHideManagerGameObject = true\n' >> "$CFG"
    fi
fi

# 让 run_bepinex.sh 默认启动本游戏的 .app
RUN="$GAME_ROOT/run_bepinex.sh"
if [ -f "$RUN" ]; then
    chmod +x "$RUN" 2>/dev/null || true
    APP_NAME="$APP_NAME" perl -0777 -pi -e 's/^executable_name=.*$/executable_name="$ENV{APP_NAME}"/m' "$RUN"
fi

MANIFEST="$GAME_ROOT/BepInEx/plugins/$MOD_DIR/install_manifest.txt"
{
    echo "mod=AVProZoom"
    echo "version=1.0.0"
    echo "bepinex_installed_by_mod=$INSTALLED_BY_MOD"
    echo "installed_utc=$(date -u +%Y-%m-%dT%H:%M:%SZ)"
    echo "game_root=$GAME_ROOT"
    echo "app=$APP_NAME"
} > "$MANIFEST"

echo ""
echo "安装完成。"
echo "插件：$GAME_ROOT/BepInEx/plugins/$MOD_DIR/AVProZoom.dll"
echo "日志：~/Library/Logs/AVProZoom/zoom.log 与 $GAME_ROOT/BepInEx/LogOutput.log"
echo ""
echo "启动方法（任选其一）："
echo "  1) 在终端执行：cd \"$GAME_ROOT\" && ./run_bepinex.sh"
echo "  2) Steam 启动选项：\"$GAME_ROOT/run_bepinex.sh\" %command%"
echo ""
echo "如果 macOS 因签名/隔离限制阻止加载："
echo "  xattr -dr com.apple.quarantine \"$APP\""
echo "  （可能需要重新签名：codesign --force --deep --sign - \"$APP\"）"
echo "（macOS 路径未实机验证，遇到问题请附日志反馈到 GitHub Issues。）"
