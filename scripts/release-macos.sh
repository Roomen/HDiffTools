#!/bin/bash

set -euo pipefail

usage() {
    cat <<'EOF'
用法：
  scripts/release-macos.sh --version <版本> --identity <Developer ID> --notary-profile <钥匙串配置名> [选项]

必需参数：
  --version <版本>          发布版本，例如 2.0.1
  --identity <证书名称>     Developer ID Application 证书的完整名称
  --notary-profile <名称>   由 xcrun notarytool store-credentials 保存的钥匙串配置名

可选参数：
  --runtime <RID>           osx-arm64（默认）或 osx-x64
  --output <目录>           输出目录，默认 artifacts/macos-<架构>-v<版本>
  --build-version <版本>    CFBundleVersion，默认与 --version 相同
  -h, --help                显示帮助

也可以使用环境变量 MACOS_SIGNING_IDENTITY 和 MACOS_NOTARY_PROFILE 提供对应参数。
EOF
}

fail() {
    echo "错误：$*" >&2
    exit 1
}

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
PROJECT="$REPO_ROOT/HDiffTools.App/HDiffTools.App.csproj"
ENTITLEMENTS="$REPO_ROOT/HDiffTools.App/HDiffTools.entitlements"

VERSION=""
BUILD_VERSION=""
RUNTIME="osx-arm64"
OUTPUT_DIR=""
IDENTITY="${MACOS_SIGNING_IDENTITY:-}"
NOTARY_PROFILE="${MACOS_NOTARY_PROFILE:-}"
DOTNET_CMD="${DOTNET_CMD:-}"

while [[ $# -gt 0 ]]; do
    case "$1" in
        --version)
            [[ $# -ge 2 ]] || fail "--version 缺少参数"
            VERSION="$2"
            shift 2
            ;;
        --build-version)
            [[ $# -ge 2 ]] || fail "--build-version 缺少参数"
            BUILD_VERSION="$2"
            shift 2
            ;;
        --runtime)
            [[ $# -ge 2 ]] || fail "--runtime 缺少参数"
            RUNTIME="$2"
            shift 2
            ;;
        --output)
            [[ $# -ge 2 ]] || fail "--output 缺少参数"
            OUTPUT_DIR="$2"
            shift 2
            ;;
        --identity)
            [[ $# -ge 2 ]] || fail "--identity 缺少参数"
            IDENTITY="$2"
            shift 2
            ;;
        --notary-profile)
            [[ $# -ge 2 ]] || fail "--notary-profile 缺少参数"
            NOTARY_PROFILE="$2"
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

[[ "$(uname -s)" == "Darwin" ]] || fail "签名和公证只能在 macOS 上执行"
[[ -n "$VERSION" ]] || fail "必须提供 --version"
[[ "$VERSION" =~ ^[0-9]+([.][0-9]+){1,2}$ ]] || fail "版本必须是 1.2 或 1.2.3 形式"
[[ "$RUNTIME" == "osx-arm64" || "$RUNTIME" == "osx-x64" ]] || fail "仅支持 osx-arm64 和 osx-x64"
[[ -n "$IDENTITY" ]] || fail "必须提供 --identity 或 MACOS_SIGNING_IDENTITY"
[[ -n "$NOTARY_PROFILE" ]] || fail "必须提供 --notary-profile 或 MACOS_NOTARY_PROFILE"
[[ "$IDENTITY" == "Developer ID Application:"* ]] || fail "公开分发必须使用 Developer ID Application 证书"

BUILD_VERSION="${BUILD_VERSION:-$VERSION}"
[[ "$BUILD_VERSION" =~ ^[0-9]+([.][0-9]+)*$ ]] || fail "build version 只能包含数字和点"
OUTPUT_DIR="${OUTPUT_DIR:-$REPO_ROOT/artifacts/macos-${RUNTIME#osx-}-v$VERSION}"
PUBLISH_DIR="$OUTPUT_DIR/publish"
APP_PATH="$PUBLISH_DIR/HDiffTools.app"
SUBMISSION_ZIP="$OUTPUT_DIR/HDiffTools-notary-submission.zip"
FINAL_ZIP="$OUTPUT_DIR/HDiffTools_v${VERSION}_macos-${RUNTIME#osx-}.zip"

if [[ -z "$DOTNET_CMD" ]]; then
    if command -v dotnet >/dev/null 2>&1; then
        DOTNET_CMD="$(command -v dotnet)"
    elif [[ -x "$HOME/.dotnet/dotnet" ]]; then
        DOTNET_CMD="$HOME/.dotnet/dotnet"
    else
        fail "找不到 dotnet；请加入 PATH 或通过 DOTNET_CMD 指定路径"
    fi
fi
[[ -x "$DOTNET_CMD" ]] || fail "dotnet 不可执行：$DOTNET_CMD"

for command_name in codesign security ditto xcrun plutil spctl; do
    command -v "$command_name" >/dev/null 2>&1 || fail "找不到命令：$command_name"
done
[[ -x /usr/libexec/PlistBuddy ]] || fail "找不到命令：/usr/libexec/PlistBuddy"
[[ -f "$ENTITLEMENTS" ]] || fail "找不到 entitlements 文件：$ENTITLEMENTS"
[[ ! -e "$OUTPUT_DIR" ]] || fail "输出目录已存在，请移走后重试或使用新的 --output：$OUTPUT_DIR"

security find-identity -v -p codesigning | grep -Fq "\"$IDENTITY\"" \
    || fail "钥匙串中找不到签名证书：$IDENTITY"

echo "[1/7] 发布 $RUNTIME 自包含应用"
mkdir -p "$PUBLISH_DIR"
"$DOTNET_CMD" publish "$PROJECT" -c Release -r "$RUNTIME" -o "$PUBLISH_DIR" \
    -p:Version="$VERSION" \
    -p:DebugType=None \
    -p:DebugSymbols=false

[[ -d "$APP_PATH" ]] || fail "发布完成后没有生成 $APP_PATH"
[[ -x "$APP_PATH/Contents/MacOS/HDiffTools" ]] || fail "应用主程序不存在或不可执行"
[[ -x "$APP_PATH/Contents/MacOS/hdiffi" ]] || fail "hdiffi 不存在或不可执行"

echo "[2/7] 写入应用版本"
/usr/libexec/PlistBuddy -c "Set :CFBundleShortVersionString $VERSION" "$APP_PATH/Contents/Info.plist"
/usr/libexec/PlistBuddy -c "Set :CFBundleVersion $BUILD_VERSION" "$APP_PATH/Contents/Info.plist"
plutil -lint "$APP_PATH/Contents/Info.plist"

echo "[3/7] 使用 Developer ID 签名"
codesign --force --timestamp --options runtime \
    --sign "$IDENTITY" \
    "$APP_PATH/Contents/MacOS/hdiffi"
codesign --force --timestamp --options runtime \
    --entitlements "$ENTITLEMENTS" \
    --sign "$IDENTITY" \
    "$APP_PATH"
codesign --verify --deep --strict --verbose=2 "$APP_PATH"

echo "[4/7] 创建公证提交包"
ditto -c -k --keepParent "$APP_PATH" "$SUBMISSION_ZIP"

echo "[5/7] 提交 Apple 公证并等待结果"
xcrun notarytool submit "$SUBMISSION_ZIP" \
    --keychain-profile "$NOTARY_PROFILE" \
    --wait

echo "[6/7] 装订公证票据并验证 Gatekeeper"
xcrun stapler staple "$APP_PATH"
xcrun stapler validate "$APP_PATH"
spctl --assess --type execute --verbose=2 "$APP_PATH"

echo "[7/7] 创建最终分发包"
rm -f "$SUBMISSION_ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP_PATH" "$FINAL_ZIP"

echo "完成：$FINAL_ZIP"
