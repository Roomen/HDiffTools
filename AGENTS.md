# Repository Guidelines

## 项目结构与模块组织

这是一个紧凑的 C# Windows Forms 应用，源码文件位于仓库根目录：

- `HDiffTools.csproj` 定义 `net10.0-windows8.0` WinForms 可执行程序，并启用可空引用类型和隐式 using。
- `HDiffTools.slnx` 是解决方案入口。
- `Program.cs` 包含应用启动逻辑。
- `Form1.cs` 包含主窗体逻辑和自定义布局代码。
- `Form1.Designer.cs` 与 `Form1.resx` 是 `Form1` 的设计器和资源文件。
- `App.config` 保存应用配置。

`bin/`、`obj/` 等构建输出不应提交。完整手工测试可能需要将 `hdiffi.exe` 或 `BLANK.bin` 放在生成的可执行文件旁。

## 构建、测试与开发命令

在仓库根目录执行：

- `dotnet restore HDiffTools.csproj`：还原 NuGet 与 SDK 依赖。
- `dotnet build HDiffTools.csproj`：编译 WinForms 应用。
- `dotnet publish HDiffTools.csproj -c Release`：按项目配置生成发布输出。
- `dotnet run --project HDiffTools.csproj`：在支持 Windows 桌面的 .NET 环境中运行应用。

## 编码风格与命名约定

沿用项目现有 C# 风格：类型和方法使用 PascalCase，局部变量使用 camelCase，私有控件字段采用 `txtNewPath`、`chkCompress`、`btnBlank` 这类 WinForms 命名。项目已启用 `<Nullable>enable</Nullable>`，新增代码应保持可空标注清晰。使用 4 空格缩进，UI 事件绑定尽量靠近相关控件配置。除非 UI 修改确有需要，不要大范围改动设计器或资源文件。

## 测试指南

当前仓库没有自动化测试项目。涉及核心逻辑变更时，建议新增独立测试项目，例如 `HDiffTools.Tests`，测试文件按被测单元命名，如 `PkgHeaderInfoTests.cs`。在测试覆盖建立前，至少手工验证构建成功和关键 UI 流程：选择新旧固件、切换压缩/差分选项，以及生成预期输出文件名。

## 提交与 Pull Request 规范

当前历史提交较简短，例如 `init`、`update`。后续提交建议使用更明确的祈使句，例如 `Add firmware package header validation`。Pull Request 应包含简要说明、构建/测试结果、受影响的 UI 路径；若有可见 WinForms 改动，应附截图。关联相关 issue 或需求，并说明是否依赖 `hdiffi.exe`、`BLANK.bin` 等外部运行文件。

## 任务完成后的自动流程

每次完成功能或修复任务后，必须自动执行以下步骤：

1. **更新版本号**（`Directory.Build.props`）：patch 号 +1（如 `2.0.1` → `2.0.2`）
2. **发布二进制到 `bin/<version>/`**：
   ```bash
   dotnet publish HDiffTools.App/HDiffTools.App.csproj -c Release -r <rid> --self-contained -p:DebugType=None -p:DebugSymbols=false -o bin/<version>/<rid>
   ```
   三个目标 RID：`osx-arm64`、`win-x64`、`win-arm64`
   
   输出结构：
   ```
   bin/2.0.2/
     osx-arm64/HDiffTools.app/...
     win-x64/HDiffTools.App.exe
     win-arm64/HDiffTools.App.exe
   ```
3. **创建 GitHub Release**：
   ```bash
   git tag -a v<version> -m "v<version>: <简述>"
   git push github v<version>
   gh release create v<version> --title "v<version> - <简述>" --notes "<详细说明>" bin/<version>/HDiffTools_v<version>_*.zip
   ```
4. **漏洞扫描**：
   ```bash
   dotnet list HDiffTools.App/HDiffTools.App.csproj package --vulnerable --include-transitive
   ```

## 安全与配置提示

不要提交私有签名密钥、本地 `.csproj.user` 设置、生成的固件包或机器相关路径。固件输入和生成的二进制文件应视为构建/测试产物，而不是源码。
