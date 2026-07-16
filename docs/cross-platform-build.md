# Cross-platform build notes

## Shared implementation

`HDiffTools.Core` owns the package-generation behavior used by both UI projects:

- firmware name parsing
- output file naming
- `PkgHeaderInfo` layout and serialization
- CRC32 calculation
- `hdiffi` invocation
- origin, compressed, and bidirectional diff package generation

Keep compatibility-sensitive changes in the core project so Windows and macOS use the same implementation.

## hdiffi version

The required tool version is:

```text
HPatchLite::hdiffi v0.4.3
```

macOS 仍需将平台工具放在应用内。Windows 版本会把 `hdiffi.exe` 嵌入单文件 EXE，
并在实际生成包时释放到临时目录：

- macOS: `hdiffi`

The core runner validates `hdiffi -v` before generating compressed or diff packages.

## Windows 单文件发布

Windows 同时支持 x64 与 ARM64 自包含单文件发布：

```sh
dotnet publish HDiffTools.App -c Release -r win-x64 -o bin/2.0.1/win-x64
dotnet publish HDiffTools.App -c Release -r win-arm64 -o bin/2.0.1/win-arm64
```

也可一次生成两个只包含主 EXE 的 ZIP 包：

```sh
scripts/release-windows.sh --version 2.0.1
```

默认输出按版本归档到 `bin/<版本>/`，每个运行架构使用独立子目录：

```text
bin/2.0.1/
├── osx-arm64/HDiffTools.app
├── win-x64/HDiffTools.App.exe
├── win-arm64/HDiffTools.App.exe
├── HDiffTools_v2.0.1_win-x64.zip
└── HDiffTools_v2.0.1_win-arm64.zip
```

如需改变 `bin` 根目录，可使用 `--output-root <目录>`。

ARM64 主程序为原生 ARM64；当前内置 `hdiffi.exe` 为 x64，因此差分与压缩操作依赖
Windows on ARM 的 x64 应用兼容能力。

## macOS 发布、签名与公证

`dotnet publish` 生成的 `.app` 只适合本机开发测试。直接把未签名或 ad-hoc
签名的应用发给其他用户，会被 macOS Gatekeeper 拦截。公开分发包必须完成：

1. 使用 Apple Developer Program 提供的 `Developer ID Application` 证书签名；
2. 提交 Apple 公证服务；
3. 将公证票据装订到 `.app`；
4. 在装订后重新创建 ZIP 分发包。

### 首次配置

在“钥匙串访问”中安装 `Developer ID Application` 证书后，查看它的完整名称：

```sh
security find-identity -v -p codesigning
```

不要把证书私钥、`.p12` 文件、Apple ID 密码或 App Store Connect API 私钥提交到仓库。
使用 `notarytool` 将公证凭据安全保存到当前 Mac 的钥匙串；下面命令会交互式询问凭据：

```sh
xcrun notarytool store-credentials "HDiffTools-notary"
```

### 正式发布

```sh
scripts/release-macos.sh \
  --version 2.0.1 \
  --identity "Developer ID Application: Your Name (TEAMID)" \
  --notary-profile "HDiffTools-notary"
```

脚本默认发布 Apple Silicon 版本，并依次完成 `hdiffi`、主应用签名、公证、票据装订、
Gatekeeper 验证和最终 ZIP 打包。Intel 版本增加 `--runtime osx-x64`。输出位于
`artifacts/macos-arm64-v<版本>/` 或指定的 `--output` 目录。为避免误覆盖已发布文件，
如果输出目录已经存在，脚本会停止并要求先移走旧目录或选择新目录。

CI 可通过 `MACOS_SIGNING_IDENTITY` 和 `MACOS_NOTARY_PROFILE` 环境变量提供这两个名称；
凭据本身仍应保存在 CI 的钥匙串或秘密存储中。

如果暂时没有 Apple Developer Program 账号，只能让接收者通过 Finder 右键“打开”手动确认，
或在其本人确认来源可信后绕过隔离。这不等同于可信发布，也不建议把关闭 Gatekeeper 作为解决方案。

### 少量可信用户内部分发（免费）

如果仅供几位固定用户使用，可以对已经构建好的 `.app` 做 ad-hoc 签名，并附带首次打开说明：

```sh
scripts/package-macos-internal.sh --version 2.0.0
```

脚本默认使用 `bin/osx-arm64/HDiffTools.app`，也可以通过 `--app` 指定其他构建结果。
生成的 ZIP 位于 `artifacts/internal-macos-arm64-v<版本>/`。这不会让应用获得 Apple 信任；
接收者仍需在“系统设置 → 隐私与安全性”中点击一次“仍要打开”。不要指导用户完全关闭 Gatekeeper。

## macOS 本地开发

本地发布后，构建过程会自动确保应用与内置 `hdiffi` 可执行。若单独替换了 `hdiffi`，执行：

```sh
chmod +x hdiffi
```
