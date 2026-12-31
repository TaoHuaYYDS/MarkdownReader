# Markdown Reader

> 当前版本 **0.0.3**　|　许可证：[MIT](LICENSE)（Copyright © 2026 TaoHua）　|　预编译包：Windows 10/11 x64

Markdown Reader 是一款轻量、干净的 Markdown 阅读与编辑工具。界面外壳由 Avalonia 构建，正文交给本地 Web 阅读器渲染（markdown-it / KaTeX / Mermaid / highlight.js / DOMPurify），在宽屏下提供安静、舒展的阅读体验。既可以只打开一个 Markdown 文档，也可以打开整个文件夹按目录浏览；支持边改边看的实时编辑，并可在 Windows 资源管理器中通过右键菜单直接打开。

项目已在 **Windows 10 / 11** 上完成开发与实测。代码保留了 macOS / Linux 的平台分支与路径抽象，但尚未在对应系统上做真机验收。

---

## 主要功能

### 阅读与渲染

- 完整支持 CommonMark 块级与行内语法，并扩展支持 GFM 表格、删除线、任务列表。
- 代码块提供语法高亮与一键复制；数学公式由 KaTeX 渲染（行内与块级）；Mermaid 图表在进入视口后才开始渲染，切换主题时自动重绘。
- 支持脚注、定义列表、缩写、标记、插入、上下标与 Emoji。
- 支持 GitHub Alerts（Note / Tip / Important / Warning / Caution）、自定义提示容器（note / tip / info / warning / danger）、`<details>` 折叠块与 `[[toc]]` 目录。
- 原始 HTML 按纯文本处理，正文经 DOMPurify 白名单净化；相对链接与本地图片只在当前文件夹范围内安全解析。

### 主题与排版

- 提供浅色、深色、绿豆沙护眼、纸张四套主题，共用 39 个色板 token，正文对比度不低于 4.5:1。打开文档时预先注入当前主题，避免深色主题下首屏闪白。
- 设置页可调整字体、字号、行距和阅读宽度（自适应全宽或舒适宽度），并提供主题预览卡片，修改后即时生效并自动保存。
- 设置页包含外观主题、面板布局、字体与排版、右键与关联、关于五个分类，其中“关于”页展示程序名称和当前版本号。

### 文件、目录与侧栏

- 支持打开单个 Markdown 文档，也支持打开整个文件夹。打开外部位置的文档时，文件浏览器会自动切换到该文档所在文件夹并选中它。文件夹内的文档可以随时切换，切换文件夹时会复用已运行的阅读页，不重复创建 WebView。
- 文件浏览器标题栏右侧提供「最近打开」时钟按钮：点击后弹出单列列表，上半部分为最近打开的文件夹，中间以分隔线隔开，下半部分为最近打开的文件（每类最多保留 10 条）。条目以图标加完整路径单行显示，路径过长时省略，悬停可查看完整路径；点击即跳转，路径失效时会提示并从历史中移除，底部「清空历史」可一次清空两类记录。
- 文件浏览器只列出 `.md`、`.markdown`、`.mdown` 文件，按自然顺序排列；刷新文件列表后保留展开与选中状态。
- 文档目录根据当前文档的标题生成，点击可跳转到对应章节，滚动时自动高亮当前章节；支持文档内锚点与跨 Markdown 文件的相对链接跳转。
- 提供四种侧栏布局：左文件右目录、左目录右文件、左侧上下分栏、右侧上下分栏。上下分栏可互换顺序；侧栏宽度与上下分栏的比例都可拖动调整并自动保存。
- 文件浏览器和文档目录中，名称过长时会省略显示；鼠标悬停在省略项上会立即显示完整名称，未省略的条目不会弹出提示。
- 顶部标题栏居中显示当前文件名，悬停可查看完整路径；未打开文档时显示 `Markdown Reader`。

### 打开方式与系统集成

- 可通过“打开文件”按钮选择任意位置的文档，也支持启动时传入路径参数：文件夹或 Markdown 文件均可，含空格的路径加引号即可。
- 提供“刷新当前文档（保留滚动位置）”和“打开当前文件所在文件夹”两个快捷操作。
- Windows 下可在「设置 → 右键与关联」中分别开启三项功能。它们都只写入当前用户配置（HKCU），无需管理员权限，切换后会立即通知资源管理器刷新：
  - 在文件夹空白处右键，选择“通过 Markdown Reader 打开”，以该文件夹作为工作目录打开阅读器；
  - 在 `.md` / `.markdown` / `.mdown` 文件上右键，选择“Markdown Reader”直接打开该文件；
  - 将 Markdown Reader 注册为“打开方式”候选，使其出现在文件右键的「打开方式 → 选择其他应用」以及系统「设置 → 应用 → 默认应用」中；设置页提供“打开系统默认应用设置”按钮。
- Windows 10 / 11 对默认应用（`UserChoice`）有哈希保护，第三方程序无法静默修改。首次设为默认时，需要手动选择并勾选“始终”。关闭开关只会删除本程序写入的注册表项，不会影响其他软件，也不会改动 `UserChoice`。如果移动了程序文件的位置，请关闭再重新开启对应开关，以更新注册路径。

### 实时编辑

- 编辑模式下，阅读区分为上下两栏：上方是实时预览，下方是 Markdown 源码，中间分隔条可拖动调整两栏比例。
- 停止输入约 300ms 后更新预览，并尽量保持当前阅读位置；上下两栏按比例双向同步滚动，点击目录也会同时定位两边。
- 有未保存的修改时，标题会显示 `*`。退出编辑、切换文档、切换文件夹、打开新文件或关闭窗口前，都会弹出“保存 / 不保存 / 取消”提示。
- 保存时按原文件的编码与 BOM 写回（UTF-8、UTF-8 BOM、UTF-16 LE/BE、UTF-32 LE/BE、GB18030 等），并通过临时文件原子替换，避免保存中断导致文件损坏。
- 可通过 `Ctrl+S` 或编辑态工具栏中的保存按钮保存；除 `Ctrl+S` 外不绑定其他键盘快捷键。

### 窗口与资源加载

- 采用无边框窗口，支持 DWM 圆角与阴影、八方向拖拽缩放以及高 DPI 适配，关闭按钮悬停时变红。
- 右上角工具栏按“当前文档操作 / 界面控制 / 窗口控制”分组，图标风格统一；浅色与深色主题下的原生滚动条统一为 10px 圆角样式。
- 阅读器主脚本约 0.68MB，Mermaid 单独打包且只在文档包含图表时加载。静态资源走稳定的 `/reader/` 路径并启用 immutable 缓存，同时优先使用固定回环端口（被占用时自动换用随机端口），让 WebView2 二次启动直接命中磁盘缓存。
- 本地静态服务只绑定 `127.0.0.1`，文档与图片接口继续受会话 token 保护。

---

## 技术栈

| 层 | 技术 / 包 | 版本 | 说明 |
|---|---|---|---|
| 运行时 | .NET / C# | `net10.0` / C# 14（SDK `10.0.401`） | SDK 版本由 `src/global.json` 锁定 |
| 桌面 UI | Avalonia（Desktop / Fluent） | `12.1.6` | 原生窗口、设置弹窗与工具栏 |
| 内嵌浏览器 | Avalonia.Controls.WebView（`NativeWebView`） | `12.1.2` | Windows 使用 Edge WebView2 内核 |
| MVVM / DI | CommunityToolkit.Mvvm / Microsoft.Extensions.DependencyInjection | `8.4.2` / `10.0.0` | 组合根在 `ServiceRegistration` |
| 日志 | Kyle.Logger | `1.0.0.2` | 统一封装在 `AppLog` 中，Info 及以上写入文件 |
| 单元测试 | xUnit / Microsoft.NET.Test.Sdk | `2.9.3` / `17.14.1` | Core 纯逻辑测试，共 69 个用例 |
| Web 渲染 | markdown-it 及社区扩展插件 | `14.1.0` 等 | 定义列表、缩写、脚注、任务列表、标记、上下标、Emoji、front-matter 等 |
| 公式 / 图表 | KaTeX / Mermaid | `0.16.11` / `11.4.1` | 数学公式与图表渲染 |
| 高亮 / 净化 | highlight.js / DOMPurify | `11.10.0` / `3.2.4` | 代码高亮与安全白名单清洗 |
| Web 打包 | Node.js + esbuild | Node 20+ / esbuild `0.25.0` | 仅在修改阅读器前端时需要，普通运行不需要 Node.js |

---

## 目录结构

```text
MarkdownReader/
├── .gitignore                    # 忽略 bin/obj、src/.tmp、node_modules、.workbuddy 等
├── LICENSE                       # MIT 许可证（Copyright © 2026 TaoHua）
├── THIRD-PARTY-NOTICES.md        # 第三方组件与许可证说明
├── readme.md                     # 本说明
└── src/                          # 代码、测试、Web 前端与 .NET 工程配置
    ├── MarkdownReader.sln
    ├── global.json               # 锁定 .NET SDK 10.0.401（在 src/ 下执行 dotnet 时生效）
    ├── NuGet.Config              # 将包缓存指向 src/.tmp/nuget
    ├── Directory.Build.props     # 公共编译属性与版本号
    ├── Directory.Packages.props  # NuGet 包版本统一管理
    ├── .editorconfig             # 代码格式约定
    ├── MarkdownReader.Core/      # 纯业务核心（不依赖 Avalonia）：文档与编码、文件树、设置、链接与图片解析、主题 token、协议 DTO
    ├── MarkdownReader.App/       # Avalonia 桌面宿主：窗口与视图、ViewModel、服务、WebView 桥接、本地回环资源服务
    │   └── Assets/Reader/        # Web 阅读器构建产物（随仓库提交，请勿加入 .gitignore）
    ├── tests/
    │   ├── MarkdownReader.Core.Tests/  # Core xUnit 单元测试
    │   └── fixtures/markdown/         # 功能样例、图片、链接与边界测试文件
    ├── web/reader/               # Web 阅读器源码与 esbuild 构建脚本
    └── .tmp/                     # 隔离的 NuGet / npm / 临时缓存（不提交）
```

---

## 环境准备与构建运行

### 1. 前置条件

- **.NET 10 SDK**：`src/global.json` 指定 `10.0.401`，允许同族 `latestFeature` 滚动。
- **Windows 10 / 11 与 Microsoft Edge WebView2 Runtime**：Windows 11 通常已自带；若启动失败，请安装微软官方 WebView2 Evergreen Runtime。
- **Node.js 20+**：仅在修改 `src/web/reader` 下的源码时需要。仓库已提交构建好的 `src/MarkdownReader.App/Assets/Reader/`，普通构建运行无需安装 npm 依赖。

### 2. 重建 Web 阅读器前端（可选）

只有修改了 `src/web/reader` 时才需要执行：

```bash
cd src/web/reader
npm ci
npm run build
```

`npm run build` 调用 `build.mjs`，使用 esbuild 本地打包并压缩，把 `reader.js`（主包，包含 35 种常用代码高亮语言）、`mermaid-lazy.js`（按需加载的 Mermaid 独立包）、`reader.css`、KaTeX 字体与 `index.html` 输出到 `src/MarkdownReader.App/Assets/Reader/`，不会删除该目录下的其他文件。

### 3. 构建并运行桌面程序

生成的可执行文件名为 **`Markdown Reader.exe`**（程序集名为 `Markdown Reader`，项目文件名与代码命名空间仍为 `MarkdownReader.App`）。

请在 `src/` 目录下执行命令，以确保 `global.json`（SDK 版本）和 `NuGet.Config`（包缓存位置）生效：

```bash
cd src
dotnet restore MarkdownReader.sln
dotnet build MarkdownReader.sln -c Debug
dotnet run --project MarkdownReader.App/MarkdownReader.App.csproj -c Debug
```

启动时可以传入文件夹或 Markdown 文件路径：

```bash
# 在 src/ 下执行，把路径替换为实际位置
dotnet run --project MarkdownReader.App/MarkdownReader.App.csproj -c Debug -- "D:/Notes/example.md"
```

也可以直接运行生成的可执行文件：

```bash
./MarkdownReader.App/bin/Debug/net10.0/Markdown Reader.exe "D:/Notes/example.md"
```

> 日常开发建议使用增量 `dotnet build`；没有清理需求时不必频繁删除 `bin/`、`obj/` 后全量重建。

### 4. 运行单元测试

```bash
cd src
dotnet test MarkdownReader.sln -c Debug
```

测试覆盖路径安全解析、多编码读写及保存时的编码保留、文件树过滤与自然排序、设置读写与损坏恢复、字段范围夹紧、四主题 39 个 token 与 WCAG 对比度、协议 DTO 等。测试临时文件都放在 `src/.tmp/unit-test-runs/` 下，并在结束时永久清理，不会触碰真实用户配置。

### 5. 发布便携版（zip）

发布产物不做单文件（避免 Avalonia 图标与 `Assets/Reader` 静态资源加载异常），输出到 `src/publish/` 下，提供两种形态：

| 形态 | 输出目录 | 发布配置（Visual Studio） | 说明 |
|---|---|---|---|
| 独立部署（self-contained，win-x64） | `src/publish/win-x64` | `src/MarkdownReader.App/Properties/PublishProfiles/Win-x64.pubxml` | 自带 .NET 10 运行时，用户无需另外安装；体积较大 |
| 框架依赖（framework-dependent，不限 RID） | `src/publish/framework-dependent` | `src/MarkdownReader.App/Properties/PublishProfiles/FolderProfile.pubxml` | 有意不指定 RID，内置全平台原生库（win-x86/x64/arm64、linux、osx）；用户需已安装对应平台的 .NET 10 运行时 |

在 Visual Studio 中右键 `MarkdownReader.App` →「发布」，选择对应 `.pubxml` 即可。等价的命令行操作如下（在 `src/` 下执行）：

```bash
cd src

# ① 独立部署（win-x64）
dotnet publish MarkdownReader.App/MarkdownReader.App.csproj -c Release -r win-x64 --self-contained true -o ./publish/win-x64

# ② 框架依赖（不指定 -r，内置全平台原生库）
dotnet publish MarkdownReader.App/MarkdownReader.App.csproj -c Release -o ./publish/framework-dependent
```

- 两种形态在 Windows 上都需要 WebView2 Runtime。独立部署只免装 .NET 运行时，并不是完全免安装。
- 打包 zip 前先删除发布目录中的 `*.pdb`（Avalonia / SkiaSharp 的原生调试符号，运行不需要），只取对应 `publish/` 目录的内容，并附上仓库根目录的 `LICENSE`、`THIRD-PARTY-NOTICES.md` 和 `readme.md`。推荐命名：
  - `MarkdownReader-0.0.3-win-x64.zip`（独立部署）
  - `MarkdownReader-0.0.3-framework-dependent.zip`（框架依赖，含全平台原生库）
- 不要把 `.workbuddy/`、`src/.tmp/`、`bin/`、`obj/` 打进压缩包。
- 框架依赖版虽然带有全平台原生库，但 macOS / Linux 只保留了代码分支与路径抽象，未做真机验收；Windows 10 / 11 是目前唯一实测平台。

---

## 数据、配置与日志位置

| 项目 | 默认位置 | 说明 |
|---|---|---|
| 数据根目录 | `%APPDATA%\MarkdownReader\` | 可用环境变量 `MARKDOWNREADER_DATA_DIR`（绝对路径）覆盖 |
| 用户设置 | `<数据根目录>\settings.json` | 主题、字体 / 字号 / 行距 / 阅读宽度、布局、侧栏宽度与显隐、最近打开的文件夹、最近打开的文件 / 文件夹历史（`recentFiles` / `recentFolders`）等 |
| WebView2 数据 | `<数据根目录>\webview\` | 浏览器缓存与用户数据目录 |
| 日志文件 | `<程序输出目录>\Log\YYYY-MM-DD.log` | 由 `Kyle.Logger` 写入，关键状态以 Info / Error 级别记录 |

如需取消右键菜单或默认打开方式候选，进入程序「设置 → 右键与关联」关闭对应开关即可，本程序写入的注册表项会自动删除。

---

## 开发约定

- 接口放在各项目的 `Interfaces/` 目录，以 `I` 开头；实现放在 `Services/`；公共静态方法与全局常量放在 `Common/`，常量集中在 `BaseData.cs`。
- 单个手写源码文件的有效代码行（不含注释和空行）控制在 500 行以内；较大的类型用 `public partial` 按职责拆分。
- NuGet 包版本统一在 `src/Directory.Packages.props` 中精确锁定；依赖缓存放在项目内的 `src/.tmp/`，不要安装到系统全局环境。
- 修改 `src/web/reader/src/` 后，需要重新执行 `npm run build` 更新 `Assets/Reader/` 并一并提交。`.gitignore` 不会忽略该目录。
- 可以使用全功能样例 `src/tests/fixtures/markdown/full-feature.md` 检查渲染效果。

---

## 许可证

本项目采用 **MIT License** 开源，版权人为 **TaoHua**（2026），详见 [LICENSE](LICENSE)。

随构建产物分发的第三方开源组件（KaTeX、markdown-it 系列、Mermaid、highlight.js、DOMPurify 等）及其许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
