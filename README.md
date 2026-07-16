# HDiffTools

HPatchLite (hdiffi) 固件差分工具 — 跨平台桌面上位机。

## 功能

- **原始包**：固件二进制 + 包头封装
- **压缩包**：基于 BLANK.bin 的固件压缩，减小 OTA 包体
- **双向差分包**：新旧固件互为差分，支持增量升级和回滚

## 架构

```
HDiffTools.sln
├── HDiffTools.Core/        # 共享核心库 (net10.0)
│   ├── FirmwarePackageBuilder   # 固件打包逻辑
│   ├── HdiffiRunner             # hdiffi CLI 封装
│   ├── PkgHeaderSerializer      # 包头序列化
│   └── Crc32                    # CRC 校验
├── HDiffTools.App/         # Avalonia 跨平台 UI
│   └── MainWindow               # macOS / Windows 双端界面
└── HDiffTools/             # WinForms (Windows 旧版保留)
    └── Form1
```

## 下载

当前源码版本：**v2.0.1**。下表为最近一次已发布版本：

| 平台 | 版本 | 链接 |
|------|------|------|
| macOS (Apple Silicon) | v2.0.0 | [下载](https://git.logan825.org/logan/HDiffTools/releases/download/v2.0.0/HDiffTools_v2.0.0_macos-arm64.zip) |
| Windows (x64) | v2.0.0 | [下载](https://git.logan825.org/logan/HDiffTools/releases/download/v2.0.0/HDiffTools_v2.0.0_win-x64.zip) |
| Windows (ARM64) | 构建后提供 | — |

> macOS 版解压后得到 `HDiffTools.app`，双击运行。Windows 版解压后运行 `HDiffTools.App.exe`。

## 构建

### 环境要求

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- macOS / Windows / Linux

### 编译

```bash
git clone https://git.logan825.org/logan/HDiffTools.git
cd HDiffTools

# 还原依赖
dotnet restore

# 构建
dotnet build -c Release
```

### 发布单文件

```bash
# macOS
dotnet publish HDiffTools.App -c Release -r osx-arm64 -o bin/2.0.1/osx-arm64

# Windows x64
dotnet publish HDiffTools.App -c Release -r win-x64 -o bin/2.0.1/win-x64

# Windows ARM64
dotnet publish HDiffTools.App -c Release -r win-arm64 -o bin/2.0.1/win-arm64
```

Windows 的两个发布目标均为自包含单文件 EXE，运行时无需另行放置 `hdiffi.exe`。
正式打包 x64 与 ARM64 两个 ZIP 可执行：

```bash
scripts/release-windows.sh --version 2.0.1
```

脚本按版本保存二进制程序，默认目录结构为：

```text
bin/2.0.1/
├── osx-arm64/HDiffTools.app
├── win-x64/HDiffTools.App.exe
├── win-arm64/HDiffTools.App.exe
├── HDiffTools_v2.0.1_win-x64.zip
└── HDiffTools_v2.0.1_win-arm64.zip
```

`bin/` 是构建输出目录，已由 Git 忽略。

macOS 发布后自动生成 `.app` bundle。该 bundle 仅适合本机开发测试；发给其他用户前，
必须进行 Developer ID 签名与 Apple 公证：

```bash
scripts/release-macos.sh \
  --version 2.0.1 \
  --identity "Developer ID Application: Your Name (TEAMID)" \
  --notary-profile "HDiffTools-notary"
```

证书申请、钥匙串凭据配置和 Intel 构建方式见
[`docs/cross-platform-build.md`](docs/cross-platform-build.md)。

仅供少量可信用户使用且没有 Apple Developer 证书时，可以生成带首次打开说明的内部包：

```bash
scripts/package-macos-internal.sh --version 2.0.0
```

## 使用

1. 选择 **新固件**（`*_Release.bin`）
2. 选择 **旧固件**（可选，用于差分）
3. 输入自定义信息（可选，最长 48 字节）
4. 压缩包默认使用软件内置的 `BLANK.bin`；如需替换，可另选文件
5. 勾选需要的包类型：原始包 / 压缩包 / 差分包
6. 点击 **开始生成**

## 依赖

- [HPatchLite](https://github.com/sisong/HPatchLite) v0.4.3 — 已内置，无需额外安装
- BLANK.bin — 已内置的空白固件模板，用于压缩包生成

## License

MIT
