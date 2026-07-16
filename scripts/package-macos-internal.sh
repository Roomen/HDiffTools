#!/bin/bash

set -euo pipefail

usage() {
    cat <<'EOF'
用法：
  scripts/package-macos-internal.sh --version <版本> [选项]

选项：
  --app <路径>       待打包的 .app，默认 bin/osx-arm64/HDiffTools.app
  --arch <架构>      arm64（默认）或 x64，仅用于输出文件名
  --output <目录>    输出目录，默认 artifacts/internal-macos-<架构>-v<版本>
  -h, --help         显示帮助

这是少量可信用户使用的免费内部分发方案，不包含 Developer ID 签名或 Apple 公证。
EOF
}

fail() {
    echo "错误：$*" >&2
    exit 1
}

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
ENTITLEMENTS="$REPO_ROOT/HDiffTools.App/HDiffTools.entitlements"

VERSION=""
ARCH="arm64"
SOURCE_APP="$REPO_ROOT/bin/osx-arm64/HDiffTools.app"
OUTPUT_DIR=""

while [[ $# -gt 0 ]]; do
    case "$1" in
        --version)
            [[ $# -ge 2 ]] || fail "--version 缺少参数"
            VERSION="$2"
            shift 2
            ;;
        --app)
            [[ $# -ge 2 ]] || fail "--app 缺少参数"
            SOURCE_APP="$2"
            shift 2
            ;;
        --arch)
            [[ $# -ge 2 ]] || fail "--arch 缺少参数"
            ARCH="$2"
            shift 2
            ;;
        --output)
            [[ $# -ge 2 ]] || fail "--output 缺少参数"
            OUTPUT_DIR="$2"
            shift 2
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        *)
            fail "未知参数：$1"
            ;;
    esac
done

[[ "$(uname -s)" == "Darwin" ]] || fail "此脚本只能在 macOS 上执行"
[[ -n "$VERSION" ]] || fail "必须提供 --version"
[[ "$VERSION" =~ ^[0-9]+([.][0-9]+){1,2}$ ]] || fail "版本必须是 1.2 或 1.2.3 形式"
[[ "$ARCH" == "arm64" || "$ARCH" == "x64" ]] || fail "仅支持 arm64 和 x64"
[[ -d "$SOURCE_APP" ]] || fail "找不到应用：$SOURCE_APP"
[[ -f "$ENTITLEMENTS" ]] || fail "找不到 entitlements 文件：$ENTITLEMENTS"

for command_name in codesign ditto lipo plutil xattr; do
    command -v "$command_name" >/dev/null 2>&1 || fail "找不到命令：$command_name"
done
[[ -x /usr/libexec/PlistBuddy ]] || fail "找不到命令：/usr/libexec/PlistBuddy"

OUTPUT_DIR="${OUTPUT_DIR:-$REPO_ROOT/artifacts/internal-macos-$ARCH-v$VERSION}"
PACKAGE_NAME="HDiffTools_v${VERSION}_macos-${ARCH}_internal"
PACKAGE_DIR="$OUTPUT_DIR/$PACKAGE_NAME"
APP_PATH="$PACKAGE_DIR/HDiffTools.app"
FINAL_ZIP="$OUTPUT_DIR/$PACKAGE_NAME.zip"

[[ ! -e "$OUTPUT_DIR" ]] || fail "输出目录已存在，请移走后重试或使用新的 --output：$OUTPUT_DIR"

echo "[1/5] 复制应用"
mkdir -p "$PACKAGE_DIR"
ditto "$SOURCE_APP" "$APP_PATH"

[[ -x "$APP_PATH/Contents/MacOS/HDiffTools" ]] || fail "应用主程序不存在或不可执行"
[[ -x "$APP_PATH/Contents/MacOS/hdiffi" ]] || fail "hdiffi 不存在或不可执行"
EXPECTED_ARCH="$ARCH"
if [[ "$ARCH" == "x64" ]]; then
    EXPECTED_ARCH="x86_64"
fi
lipo -archs "$APP_PATH/Contents/MacOS/HDiffTools" | tr ' ' '\n' | grep -Fxq "$EXPECTED_ARCH" \
    || fail "应用主程序不包含 $EXPECTED_ARCH 架构，请检查 --app 和 --arch"

echo "[2/5] 写入版本并清理扩展属性"
/usr/libexec/PlistBuddy -c "Set :CFBundleShortVersionString $VERSION" "$APP_PATH/Contents/Info.plist"
/usr/libexec/PlistBuddy -c "Set :CFBundleVersion $VERSION" "$APP_PATH/Contents/Info.plist"
plutil -lint "$APP_PATH/Contents/Info.plist"
xattr -cr "$APP_PATH"

echo "[3/5] 执行 ad-hoc 内部签名"
codesign --force --sign - "$APP_PATH/Contents/MacOS/hdiffi"
codesign --force --options runtime \
    --entitlements "$ENTITLEMENTS" \
    --sign - \
    "$APP_PATH"
codesign --verify --deep --strict --verbose=2 "$APP_PATH"

echo "[4/5] 写入首次打开说明"
cat > "$PACKAGE_DIR/首次打开说明.txt" <<'EOF'
HDiffTools 是未经过 Apple 公证的内部工具，只应在确认文件来自可信发送者时打开。

首次打开：
1. 将 HDiffTools.app 拖到“应用程序”文件夹。
2. 双击一次；如果 macOS 阻止运行，关闭提示。
3. 打开“系统设置”→“隐私与安全性”，找到 HDiffTools 提示并点击“仍要打开”。
4. 按系统提示确认密码或 Touch ID，之后可以正常双击打开。

如果没有出现“仍要打开”，并且你已经确认文件来源可信，可在“终端”执行：
xattr -dr com.apple.quarantine "/Applications/HDiffTools.app"

每次收到新版本后，可能需要重新确认一次。
EOF

echo "[5/5] 创建内部分享包"
ditto -c -k --sequesterRsrc --keepParent "$PACKAGE_DIR" "$FINAL_ZIP"

echo "完成：$FINAL_ZIP"
echo "注意：这是未公证的内部包，接收者首次打开时仍需手动确认。"
