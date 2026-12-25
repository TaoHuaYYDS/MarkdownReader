# 第三方组件声明（THIRD-PARTY-NOTICES.md）

本项目以 MIT 协议发布（`LICENSE`），但它依赖并随构建产物分发了以下第三方开源组件。
各组件版权归原作者所有，分别遵循各自许可证。以下按使用位置列出版本与许可证链接。

## 1. 随 Web 阅读器构建产物分发（`src/MarkdownReader.App/Assets/Reader/`）

构建产物 `reader.js`、`mermaid-lazy.js`、`reader.css` 与 `fonts/` 中打包或复制了以下库：

| 组件 | 版本 | 许可证 | 许可证原文 |
|---|---|---|---|
| KaTeX | 0.16.11 | MIT | https://github.com/KaTeX/KaTeX/blob/main/LICENSE |
| markdown-it | 14.1.0 | MIT | https://github.com/markdown-it/markdown-it/blob/master/LICENSE |
| markdown-it-abbr | 2.0.0 | MIT | https://github.com/markdown-it/markdown-it-abbr/blob/master/LICENSE |
| markdown-it-container | 4.0.0 | MIT | https://github.com/markdown-it/markdown-it-container/blob/master/LICENSE |
| markdown-it-deflist | 4.0.0 | MIT | https://github.com/markdown-it/markdown-it-deflist/blob/master/LICENSE |
| markdown-it-emoji | 3.1.0 | MIT | https://github.com/markdown-it/markdown-it-emoji/blob/master/LICENSE |
| markdown-it-footnote | 4.0.0 | MIT | https://github.com/markdown-it/markdown-it-footnote/blob/master/LICENSE |
| markdown-it-front-matter | 0.2.4 | MIT | https://github.com/benrbray/markdown-it-front-matter/blob/master/LICENSE |
| markdown-it-ins | 4.0.0 | MIT | https://github.com/markdown-it/markdown-it-ins/blob/master/LICENSE |
| markdown-it-mark | 4.0.0 | MIT | https://github.com/markdown-it/markdown-it-mark/blob/master/LICENSE |
| markdown-it-sub | 2.0.0 | MIT | https://github.com/markdown-it/markdown-it-sub/blob/master/LICENSE |
| markdown-it-sup | 2.0.0 | MIT | https://github.com/markdown-it/markdown-it-sup/blob/master/LICENSE |
| markdown-it-task-lists | 2.1.1 | ISC | https://github.com/revin/markdown-it-task-lists/blob/master/LICENSE |
| Mermaid | 11.4.1 | MIT | https://github.com/mermaid-js/mermaid/blob/develop/LICENSE |
| highlight.js | 11.10.0 | BSD-3-Clause | https://github.com/highlightjs/highlight.js/blob/main/LICENSE |
| DOMPurify | 3.2.4 | Apache-2.0 OR MPL-2.0 | https://github.com/cure53/DOMPurify/blob/main/LICENSE |

其中 highlight.js（BSD-3-Clause）、DOMPurify（Apache-2.0 / MPL-2.0 双许可）与
markdown-it-task-lists（ISC）要求在再分发时保留版权与许可声明；上表即本项目的声明，
完整条款可通过对应链接查阅。

## 2. .NET 依赖（NuGet 包）

运行时与构建期使用的 NuGet 包（版本集中在 `src/Directory.Packages.props`）：

| 组件 | 版本 | 许可证 |
|---|---|---|
| Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent | 12.1.6 | MIT（https://github.com/AvaloniaUI/Avalonia/blob/master/license.md） |
| Avalonia.Controls.WebView | 12.1.2 | MIT（https://github.com/AvaloniaUI/Avalonia/blob/master/license.md） |
| CommunityToolkit.Mvvm | 8.4.2 | MIT（https://github.com/CommunityToolkit/dotnet/blob/main/LICENSE） |
| Microsoft.Extensions.DependencyInjection | 10.0.0 | MIT（https://github.com/dotnet/runtime/blob/main/LICENSE.TXT） |
| xunit / xunit.runner.visualstudio | 2.9.3 / 2.8.2 | Apache-2.0（https://github.com/xunit/xunit/blob/main/license.txt） |
| Microsoft.NET.Test.Sdk | 17.14.1 | MIT（https://github.com/microsoft/vstest/blob/main/LICENSE） |
| Kyle.Logger | 1.0.0.2 | 由本项目版权人 TaoHua 本人发布于 nuget.org（包元数据作者名 `Kyle`，未填写许可证字段），非第三方组件；随本项目按 `LICENSE` 的 MIT 条款授权使用 |

## 3. 传递依赖（非 MIT 许可证）

`reader.js` 与 `mermaid-lazy.js` 由 esbuild 打包，除第 1 节列出的直接依赖外，还包含前端依赖树中的传递依赖。
完整依赖树（共 149 个包）以 `src/web/reader/package-lock.json` 为准；其中 MIT 许可证 101 个，
其余 48 个非 MIT 包列于下表，版权归各原作者所有，完整许可证请查阅各包随附的 `LICENSE` 文件：

| 组件 | 版本 | 许可证 |
|---|---|---|
| @chevrotain/cst-dts-gen | 11.0.3 | Apache-2.0 |
| @chevrotain/gast | 11.0.3 | Apache-2.0 |
| @chevrotain/regexp-to-ast | 11.0.3 | Apache-2.0 |
| @chevrotain/types | 11.0.3 | Apache-2.0 |
| @chevrotain/utils | 11.0.3 | Apache-2.0 |
| argparse | 2.0.1 | Python-2.0 |
| chevrotain | 11.0.3 | Apache-2.0 |
| d3 | 7.9.2 | ISC |
| d3-array | 3.2.5 | ISC |
| d3-axis | 3.0.1 | ISC |
| d3-brush | 3.0.1 | ISC |
| d3-chord | 3.0.2 | ISC |
| d3-color | 3.1.1 | ISC |
| d3-contour | 4.0.3 | ISC |
| d3-delaunay | 6.0.6 | ISC |
| d3-dispatch | 3.0.2 | ISC |
| d3-drag | 3.0.1 | ISC |
| d3-dsv | 3.0.2 | ISC |
| d3-ease | 3.0.2 | BSD-3-Clause |
| d3-fetch | 3.0.2 | ISC |
| d3-force | 3.0.1 | ISC |
| d3-format | 3.1.3 | ISC |
| d3-geo | 3.1.2 | ISC |
| d3-hierarchy | 3.1.3 | ISC |
| d3-interpolate | 3.0.2 | ISC |
| d3-path | 3.1.1 | ISC |
| d3-polygon | 3.0.2 | ISC |
| d3-quadtree | 3.0.2 | ISC |
| d3-random | 3.0.2 | ISC |
| d3-sankey | 0.12.3 | BSD-3-Clause |
| d3-scale | 4.0.3 | ISC |
| d3-scale-chromatic | 3.1.1 | ISC |
| d3-selection | 3.0.1 | ISC |
| d3-shape | 3.2.1 | ISC |
| d3-time | 3.1.1 | ISC |
| d3-time-format | 4.1.1 | ISC |
| d3-timer | 3.0.2 | ISC |
| d3-transition | 3.0.2 | ISC |
| d3-zoom | 3.0.1 | ISC |
| delaunator | 5.1.0 | ISC |
| dompurify | 3.2.4 | MPL-2.0 OR Apache-2.0（与第 1 节同一包） |
| entities | 4.5.0 | BSD-2-Clause |
| highlight.js | 11.10.0 | BSD-3-Clause（与第 1 节同一包） |
| internmap | 2.0.3 | ISC |
| khroma | 2.1.0 | 包元数据未声明 `license` 字段（请向上游核实） |
| markdown-it-task-lists | 2.1.1 | ISC（与第 1 节同一包） |
| robust-predicates | 3.0.3 | Unlicense |
| rw | 1.3.3 | BSD-3-Clause |

## 4. 仅构建期使用、不随产物分发

| 组件 | 版本 | 许可证 |
|---|---|---|
| esbuild | 0.25.0 | MIT（https://github.com/evanw/esbuild/blob/main/LICENSE.md） |
| Node.js | 20+ | MIT（https://github.com/nodejs/node/blob/main/LICENSE） |
| .NET SDK | 10.0.401 | MIT（https://github.com/dotnet/sdk/blob/main/LICENSE.TXT） |

---

如发现声明遗漏，请提交 Issue 或 PR 补充。
