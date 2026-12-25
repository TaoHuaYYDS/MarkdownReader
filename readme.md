# Markdown Reader

> 当前版本 **0.0.1**　|　许可证：[MIT](LICENSE)（Copyright © 2026 TaoHua）　|　预编译包：Windows 10/11 x64

一款轻量、干净的 Markdown 阅读与编辑器：Avalonia 原生桌面窗口 + 本地 Web 渲染内核（markdown-it / KaTeX / Mermaid / highlight.js / DOMPurify）。支持不先选文件夹直接打开单个文档、命令行路径参数启动、边改边看实时预览，以及 Windows 资源管理器右键菜单打开。

> 当前已在 **Windows 10 / 11** 上完整开发与实测；代码层保留了 macOS / Linux 平台分支与路径抽象，但未做真机验收。

---

## 功能亮点

- **完整的 Markdown 渲染（22 项功能矩阵）**
  - CommonMark 块级/行内语法、GFM 表格、删除线、任务列表
  - 代码块语法高亮与一键复制（highlight.js）、数学公式（KaTeX，行内与块级）
  - Mermaid 图表（视口内懒渲染 + 主题感知 SVG 缓存，切主题自动重绘）
  - 脚注、定义列表、缩写（abbr）、标记/插入/上下标、Emoji
  - GitHub Alerts（Note/Tip/Important/Warning/Caution）、自定义提示容器（note/tip/info/warning/danger）、`<details>` 折叠块、`[[toc]]` 目录
  - DOMPurify 白名单安全净化；原始 HTML 按纯文本显示（`html: false`）；相对链接与本地图片安全路径解析
- **四套主题与个性排版**
  - 主题：**浅色、深色、绿豆沙护眼、纸张**（四套共 39 个色板 token，文字对比度 ≥ 4.5:1，首屏主题预注入避免暗色闪白）
  - 设置页可调字体、字号、行高、阅读宽度（Fluid / Comfortable 等档位），宽屏左菜单设置弹窗带主题模拟预览卡
- **灵活的侧栏与文件浏览**
  - 4 种侧栏布局：左文件右目录、左目录右文件、左侧上下、右侧上下；上下分栏支持上下顺序互换
  - 文件树与文档目录支持拖拽调宽并持久化；左上/右上侧栏按钮按屏幕位置控制
  - 文件树只显示 Markdown（`.md` / `.markdown` / `.mdown`），按自然排序；支持小刷新按钮刷新文件树（保留展开与选中状态）
  - 文档大纲点击跳转、滚动联动高亮；文档内锚点与跨 Markdown 文件相对链接跳转
- **便捷的打开与刷新**
  - 支持**直接打开单个 Markdown 文件**（不强制先打开文件夹），也可通过“打开文件”按钮跨目录选择文件
  - 支持**启动路径参数**：传入文件夹路径或 `.md` 文件路径（含空格路径可直接带引号传入）
  - 切换文件夹时复用已运行的阅读页，不重复创建 WebView；支持“刷新当前文档（保留滚动位置）”与“打开当前文件所在文件夹”
  - 标题栏居中显示：未打开显示 `Markdown Reader`，打开后只显示文件名，鼠标悬停 Tooltip 显示完整路径
- **启动与资源加载优化**：阅读器主脚本从 3.88MB 精简至约 0.68MB（缩小约 83%），Mermaid 独立包仅在文档含图表时按需加载；静态资源走稳定 `/reader/` 路径 + `immutable` 缓存 + 构建版本参数，配合优先固定回环端口（被占自动回退随机）让 WebView2 二次启动直接命中磁盘缓存，文档与图片接口继续受会话 token 保护
- **边改边看（实时 Markdown 编辑）**
  - 阅读区切为上下两栏：上方实时渲染预览，下方原始 Markdown 源码输入，中间分割线可拖动比例
  - 编辑后 300ms 防抖实时更新预览（保留阅读位置）；上下栏**按比例双向同步滚动**；点大纲跳转两边同步定位
  - 未保存修改显示标题 `*` 标记；退出编辑、切换文档、切换目录、打开新文件、关闭窗口前弹出「保存 / 不保存 / 取消」提醒
  - 按原文件编码与 BOM 写回（UTF-8、UTF-8 BOM、UTF-16 LE/BE、UTF-32 LE/BE、GB18030 等），临时文件原子替换防止写坏
  - 保存入口：`Ctrl+S` 快捷键 + 编辑态工具栏保存图标按钮（设计约定：除 `Ctrl+S` 外不绑定其他键盘快捷键）
- **Windows 集成：右键菜单与默认打开方式候选（设置页三个独立开关）**
  - 在文件夹空白处右键：**「通过 Markdown Reader 打开」**（以该文件夹作为工作根目录）
  - 在 `.md` / `.markdown` / `.mdown` 文件上右键：**「Markdown Reader」**（直接阅读/编辑该文件）
  - **默认打开方式候选**：开启后可出现在文件右键「打开方式 → 选择其他应用」列表与系统「设置 → 应用 → 默认应用」中（设置页提供「打开系统默认应用设置」一键跳转按钮）
  - 三个开关互相独立，位于「设置 → 右键与关联」；只写当前用户 `HKCU`（含 `Software\Classes\...`、`Software\RegisteredApplications` 等），**无需管理员权限**，操作后自动调用 `SHChangeNotify` 立即刷新资源管理器
  - **Windows 限制**：Windows 10/11 对默认应用（`UserChoice`）有哈希保护，第三方程序不能静默强设默认；需手动在「打开方式」勾选“始终”或在系统默认应用页选择一次。取消注册只删除本程序写入的键和值，不影响其他软件关联，也不篡改 `UserChoice`
- **精致桌面窗口体验**
  - 无边框窗口 + DWM 圆角与阴影，8 方向手柄拖拽缩放，最大化/还原与 DPI 适配正常，关闭按钮悬停变红
  - 右上角工具栏按「当前文档操作 | 界面控制 | 窗口控制」分组，线条图标风格统一；浅色/深色主题与上下栏原生滚动条统一为 10px 圆角风格

---

## 技术栈

| 层 | 技术 / 包 | 版本 | 说明 |
|---|---|---|---|
| 运行时 | .NET / C# | `net10.0` / C# 14（SDK `10.0.401`） | SDK 版本由 `src/global.json` 锁定 |
| 桌面 UI | Avalonia（含 Desktop / Fluent） | `12.1.6` | 原生窗口、设置弹窗、工具栏 |
| 内嵌浏览器 | Avalonia.Controls.WebView（`NativeWebView`） | `12.1.2` | Windows 使用 Edge WebView2 内核 |
| MVVM / DI | CommunityToolkit.Mvvm / Microsoft.Extensions.DependencyInjection | `8.4.2` / `10.0.0` | 组合根在 `ServiceRegistration` |
| 日志 | Kyle.Logger | `1.0.0.2` | 统一封装于 `AppLog`（Info 落盘） |
| 单元测试 | xUnit + Microsoft.NET.Test.Sdk | `2.9.3` / `17.14.1` | Core 纯逻辑测试（69 个用例） |
| Web 渲染 | markdown-it + 官方/社区扩展插件 | `14.1.0` 等 | 定义列表、缩写、脚注、任务列表、标记/上下标、Emoji、front-matter 等 |
| 公式 / 图表 | KaTeX / Mermaid | `0.16.11` / `11.4.1` | 数学公式与图表渲染 |
| 高亮 / 净化 | highlight.js / DOMPurify | `11.10.0` / `3.2.4` | 代码高亮与安全白名单清洗 |
| Web 打包 | Node.js + esbuild | Node 20+ / esbuild `0.25.0` | 仅修改阅读器前端时需要，运行程序不需要 |

---

## 目录结构

```text
MarkdownReader/
├── .gitignore                    # Git 忽略规则（忽略 bin/obj、src/.tmp、node_modules、.workbuddy、本地文档等）
├── LICENSE                       # MIT 许可证（Copyright © 2026 TaoHua）
├── THIRD-PARTY-NOTICES.md        # 第三方组件与许可证声明
├── readme.md                     # 本说明（Git 仓库首页介绍）
├── Prompt.md / docs/             # 仅本地保留的交接与设计文档（已 gitignore，不进入公开仓库）
├── .workbuddy/                   # WorkBuddy 工作区内部数据（已 gitignore，不提交）
└── src/                          # 所有代码、测试、Web 源码与 .NET 工程配置
    ├── MarkdownReader.sln
    ├── global.json               # 锁定 .NET SDK 10.0.401（在 src/ 下执行 dotnet 时生效）
    ├── NuGet.Config              # globalPackagesFolder 指向 src/.tmp/nuget（包缓存隔离）
    ├── Directory.Build.props     # 公共编译属性
    ├── Directory.Packages.props  # NuGet 中央包版本锁定
    ├── .editorconfig             # 代码格式规范
    ├── MarkdownReader.Core/      # 纯业务核心（不依赖 Avalonia）：文档/编码、文件树、设置、链接与图片解析、主题 token、协议 DTO
    ├── MarkdownReader.App/       # Avalonia 桌面宿主：窗口与 View、ViewModel、服务、WebView 桥接、本地回环资源服务
    │   └── Assets/Reader/        # Web 阅读器构建产物（随仓库提交，请勿加入 .gitignore）
    ├── tests/
    │   ├── MarkdownReader.Core.Tests/  # Core xUnit 单元测试工程
    │   └── fixtures/markdown/         # 全功能 Markdown 样例、图片、链接与边界测试文件
    ├── web/reader/               # Web 阅读器前端源码与 esbuild 构建脚本（package-lock 锁定依赖）
    └── .tmp/                     # 隔离的 NuGet/npm/临时缓存（已 gitignore，不提交）
```

---

## 环境准备与构建运行

### 1. 前置条件
- **.NET 10 SDK**（仓库 `src/global.json` 指定 `10.0.401`，带 `latestFeature` 同族滚动）。
- **Windows 10 / 11 + Microsoft Edge WebView2 Runtime**（Windows 11 通常已自带；若启动 WebView 失败，请安装微软官方 WebView2 Evergreen Runtime）。
- **Node.js 20+（仅修改 Web 阅读器源码时需要）**：仓库已提交编译好的 `src/MarkdownReader.App/Assets/Reader/`，普通构建运行无需安装 npm 依赖。

### 2. 重建 Web 阅读器前端（可选，仅改了 `src/web/reader` 时执行）

```bash
cd src/web/reader
npm ci
npm run build
```

`npm run build` 调用 `build.mjs`（esbuild 本地打包、minify，原地覆盖不删目录），把 `reader.js`（主包，含 `languages.js` 注册的 35 种主流代码高亮语言）、`mermaid-lazy.js`（按需懒加载的 Mermaid 独立包）、`reader.css`、KaTeX 字体与 `index.html` 输出到 `src/MarkdownReader.App/Assets/Reader/`。

### 3. 构建与运行 .NET 应用

生成的可执行文件为 **`Markdown Reader.exe`**（程序集名 `Markdown Reader`，项目文件名与代码命名空间仍保持 `MarkdownReader.App`）。

请在 `src/` 目录下执行命令，以确保 `global.json`（SDK 锁定）和 `NuGet.Config`（缓存指向 `src/.tmp/nuget`）生效：

```bash
cd src
dotnet restore MarkdownReader.sln
dotnet build MarkdownReader.sln -c Debug
dotnet run --project MarkdownReader.App/MarkdownReader.App.csproj -c Debug
```

支持启动时传入路径参数（文件夹或单个 Markdown 文件）：

```bash
# 在 src/ 下：把路径替换成你自己的 .md 文件或文件夹
dotnet run --project MarkdownReader.App/MarkdownReader.App.csproj -c Debug -- "D://Notes//example.md"
```

直接运行生成的可执行文件也可以带参数：

```bash
./MarkdownReader.App/bin/Debug/net10.0/Markdown Reader.exe "D://Notes//example.md"
```

> 建议日常编译使用增量 `dotnet build`；没有 Clean 需求时不必频繁全量删除重建（会删掉 `bin/`、`obj/` 触发大量文件删除操作）。

### 4. 运行单元测试

```bash
cd src
dotnet test MarkdownReader.sln -c Debug
```

测试覆盖路径安全解析、多编码读写与 `SaveAsync` 编码保留、文件树过滤与自然排序、设置读写/损坏恢复/字段夹紧、四主题 39 token 与 WCAG 对比度、协议 DTO 等。测试临时目录全部生成在 `src/.tmp/unit-test-runs/` 并在测试结束时永久清理，不触碰真实用户配置。

### 5. 发布便携版（zip）

两种形态均**不做单文件**（避免 Avalonia 图标与 `Assets/Reader` 静态资源加载问题），输出目录位于 `src/publish/`：

| 形态 | 输出目录 | 发布配置（Visual Studio） | 说明 |
|---|---|---|---|
| 独立部署（self-contained，win-x64） | `src/publish/win-x64` | `src/MarkdownReader.App/Properties/PublishProfiles/Win-x64.pubxml` | 自带 .NET 10 运行时，用户无需安装；体积较大 |
| 框架依赖（framework-dependent，不限 RID） | `src/publish/framework-dependent` | `src/MarkdownReader.App/Properties/PublishProfiles/FolderProfile.pubxml` | 有意不指定 RID，内置全平台原生库（win-x86/x64/arm64、linux、osx）；用户需已安装对应平台的 .NET 10 运行时 |

在 Visual Studio 中右键 `MarkdownReader.App` →「发布」→ 选择对应 `.pubxml` 配置文件即可；等价命令行如下（在 `src/` 下执行）：

```bash
cd src

# ① 独立部署（win-x64）
dotnet publish MarkdownReader.App/MarkdownReader.App.csproj -c Release -r win-x64 --self-contained true -o ./publish/win-x64

# ② 框架依赖（不指定 -r，内置全平台原生库）
dotnet publish MarkdownReader.App/MarkdownReader.App.csproj -c Release -o ./publish/framework-dependent
```

- 两种形态在 Windows 上**都需要 WebView2 Runtime**（Windows 11 通常自带；Windows 10 如未安装，请装微软官方 WebView2 Evergreen Runtime）。独立部署只免装 .NET 运行时，不等于完全免安装。
- 打包 zip 前删除发布目录中的 `*.pdb`（含 Avalonia/SkiaSharp 原生调试符号，运行不需要）；再只取对应 `publish/` 目录内容，附上仓库根目录的 `LICENSE`、`THIRD-PARTY-NOTICES.md`、`readme.md`；推荐命名：
  - `MarkdownReader-0.0.1-win-x64.zip`（独立部署）
  - `MarkdownReader-0.0.1-framework-dependent.zip`（框架依赖，全平台原生库）
- 不要把 `.workbuddy/`、`src/.tmp/`、`bin/`、`obj/` 打进压缩包。
- 框架依赖版虽然内置全平台原生库，但 macOS / Linux 仅保留代码分支与路径抽象，未做真机验收；Windows 10/11 是唯一实测平台。

---

## 数据、配置与日志位置

| 项目 | 默认位置 | 说明 |
|---|---|---|
| 数据根目录 | `%APPDATA%\MarkdownReader\`（即 `C://Users//<用户名>//AppData//Roaming//MarkdownReader//`） | 可由环境变量 `MARKDOWNREADER_DATA_DIR`（绝对路径）覆盖 |
| 用户设置 | `<数据根目录>\settings.json` | 主题、字体/字号/行高/阅读宽度、四种布局与侧栏宽度/显隐、最近文件夹等 |
| WebView2 数据 | `<数据根目录>\webview\` | 浏览器缓存与用户数据目录 |
| 日志文件 | `<程序输出目录>\Log\YYYY-MM-DD.log`（例如 `bin/Debug/net10.0/Log/2026-12-25.log`） | 由 `Kyle.Logger` 写入（关键状态使用 Info/Error 级别落盘） |

取消方式：进入程序「设置 → 右键与关联」关闭对应开关即可自动删除对应注册表子键/值；不会触碰其他软件或系统 `UserChoice` 关联。

---

## 开发约定（给贡献者）

- 接口统一定义在各项目的 `Interfaces/` 目录并以 `I` 开头；实现放 `Services/`；公共静态方法与全局常量放 `Common/`（常量集中在 `BaseData.cs`）。
- 单文件手写源码有效行（不含注释和空行）控制在 **500 行以内**；大类型用 `public partial` 拆分到多个职责文件。
- 所有 NuGet 包版本集中在 `src/Directory.Packages.props` 精确锁定；依赖缓存统一放项目内 `src/.tmp/`，不要往系统全局环境安装工具或包。
- 修改 `src/web/reader/src/` 后需要重新执行 `npm run build` 更新 `Assets/Reader/` 并一并提交（`.gitignore` 不会忽略它）。
- 可直接用全功能样例验收渲染效果：`src/tests/fixtures/markdown/full-feature.md`。

---

## 许可证

本项目以 **MIT License** 开源，版权人 **TaoHua**（2026），详见 [LICENSE](LICENSE)。
随构建产物分发的第三方开源组件（KaTeX、markdown-it 系列、Mermaid、highlight.js、DOMPurify 等）及其许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
