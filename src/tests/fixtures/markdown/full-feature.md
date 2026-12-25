---
title: MarkdownReader 22 项全功能验收样例
author: MarkdownReader
tags: [sample, markdown, 验收]
---

# MarkdownReader 全功能验收样例

> 本文件顶部 front matter 已剥离：如果最上方正文出现 `---` 或 `title:` 元数据块，则说明第 16 项失败。
> 验收时请用“打开文件夹”选择 `src/tests/fixtures/markdown` 作为根目录。

[[toc]]

## CommonMark 块级

ATX 标题见本文结构，下面是一个三级标题与引用嵌套：

### 三级小标题

> 外层引用
> > 内层嵌套引用，带 **加粗** 与 `行内代码`。

无序与嵌套列表：

- 一级条目 A
  - 二级条目 A1
  - 二级条目 A2
- 一级条目 B

起始序号列表（从 3 开始）：

3. 第三项
4. 第四项
5. 第五项

分割线：

---

缩进代码块（四空格缩进，不做语法高亮）：

    function plainBlock() {
        return "indented code";
    }

硬换行（行尾两个空格）  
第二行紧接上一行。HTML 实体：&amp; &copy; &#169;；反斜杠转义：\*不是斜体\*。

## CommonMark 行内与原始 HTML

**加粗**、*斜体*、`code`、行内链接 [引用式链接][ref-link]。

![引用式图片](images/sample.png "引用式图片 title")

<https://example.com> 自动链接；软换行后接普通文本。

以下原始 HTML **必须按纯文本转义显示**，不得变成按钮、换行或脚本：
`<script>alert('xss')</script>`、`<b>粗体?</b>`、`<br>`、`<div>div块</div>`、`<iframe src="https://example.com"></iframe>`。

裸代码段之外的原始 HTML（例如本行中的 <span style="color:red">红字?</span> 与 <u>下划线?</u>）也应原样按字符显示标签名。

## GFM 表格删除线与任务列表

| 左对齐 | 居中 | 右对齐 | 说明 |
| :--- | :---: | ---: | :--- |
| A1 | B1 | 10 | **粗体**单元格 |
| A2 | B2 | 200 | `code` 与 `~~删除~~` |

普通删除线：~~这是被划掉的文字~~，以及相邻下标测试：水的化学式 H~2~O，不应把单个波浪号误判成删除线。

- [x] 已完成的任务项（只读，不可勾选）
- [ ] 未完成的任务项（只读，不可勾选）
- [x] 嵌套任务
  - [ ] 子任务

## 脚注

这里引用一个脚注[^note1]，另一个位置再次引用[^note2]，下面还有第三个引用[^note1]（多次引用同一脚注）。

[^note1]: 第一个脚注的定义，支持 **加粗** 与 [链接](https://example.com)。
[^note2]: 第二个脚注的定义，包含说明文字，点击脚注区返回箭头应滚回正文引用处。

## 定义列表

HTML
: HyperText Markup Language，网页结构标记语言。
: 也可以有第二条定义段落。

Markdown
: 轻量级纯文本标记语言，由 John Gruber 创建。

## 缩写

我们在正文中使用 HTML 和 CSS，它们应当显示为带虚线下划线的 `abbr`，鼠标悬停显示全称。

*[HTML]: HyperText Markup Language
*[CSS]: Cascading Style Sheets

## 行内扩展

- 高亮：==这段文字应当带底色高亮==
- 插入：++这段文字应当带下划线++
- 下标：H~2~O、化学式 C~6~H~12~O~6~
- 上标：2^10^ = 1024、面积单位 m^2^
- emoji 短代码：:smile: :rocket: :tada: :+1:
- 未识别的短代码应保持原文：:this-emoji-does-not-exist:，代码段里的 `:not-emoji:` 也不替换

## GitHub Alerts

> [!NOTE]
> 这是一个 Note 提示块，默认英文标题为 Note，正文支持 **加粗**。

> [!TIP]
> 这是一个 Tip 提示块，默认标题 Tip。

> [!IMPORTANT]
> 这是一个 Important 提示块，默认标题 Important。

> [!WARNING]
> 这是一个 Warning 提示块，默认标题 Warning。

> [!CAUTION]
> 这是一个 Caution 提示块，默认标题 Caution。

> [!NOTE] 紧贴说明
> 首行带额外说明的 Alert（以 `[!NOTE]` 加尾随文字开头，不匹配我们的正则），保持普通 blockquote。

> [!NOTE]
> 单行 `>` 后紧接正文测试已在上例覆盖；普通引用 `[!UNKNOWN]`：

> [!UNKNOWN]
> 未注册的 Alert 类型 [!UNKNOWN] 应当保持普通 blockquote 外观，不转换。

## 容器

::: note 自定义容器标题
容器内部可以放 **Markdown 正文**、列表：
- 容器列表项 1
- 容器列表项 2
:::

::: tip
不带自定义标题的 tip 容器使用默认英文标题 Tip。
:::

::: warning 注意依赖版本
升级依赖前请先在测试环境验证。
:::

::: details 点击展开查看折叠详情（details 容器）
默认折叠，点击标题展开。里面可以放代码：

```csharp
var answer = 42;
```

- 折叠块内列表项 A
- 折叠块内列表项 B
:::

下面测试未注册的容器类型（应显示原始 `:::` 标记文本，不生成提示框）：

\:\:\: unknown 未注册容器
内容
\:\:\:

## 数学公式

行内公式：质能方程 $E = mc^2$，以及勾股定理 $a^2 + b^2 = c^2$。转义美元符号 \$100 不是公式。

块级公式：

$$
\int_{0}^{1} x^2 \, dx = \frac{1}{3}, \quad \sum_{n=1}^{\infty} \frac{1}{n^2} = \frac{\pi^2}{6}
$$

错误公式降级样例（应当显示 `.katex-error` 样式源码且不影响下文渲染）：$\frac{1}{未闭合$。

## Mermaid 图

正常流程图（支持懒渲染与主题切换重绘）：

```mermaid
flowchart LR
  A[选择 Markdown] --> B{阅读页已就绪?}
  B -- 是 --> C[直接 loadDocument 渲染]
  B -- 否 --> D[导航 reader 页面并握手]
  D --> C
  C --> E[生成大纲与高亮]
```

错误语法样例（仅这一张图显示错误卡片与源码，不应影响整篇文档渲染完成）：

```mermaid
flowchart LR
  A[未闭合括号 --> B[Broken]
  this is === invalid mermaid syntax [[[%%%
```

## 代码高亮

C# 代码块（含 HTML 字符串，验证代码块内按代码显示）：

```csharp
using System;

// 注释颜色与关键字颜色随主题变化
public class Demo
{
    public string Html => "<div class=\"card\">hello</div>";
    public int Calculate(int a, int b) => a + b * 2;
}
```

Python 与未知语言纯文本：

```python
def greet(name: str) -> str:
    return f"Hello, {name}!"
```

```not-a-real-lang
<keep>这行未知语言应保持纯文本原样，不高亮</keep>
```

无语言代码块：

```
plain text block 123
```

## 图片

本地相对 PNG 图片（应正常显示）：

![本地样例图](images/sample.png)

本地 SVG 图片：

![本地矢量图](images/diagram.svg)

损坏图片文件（触发 onerror 后应替换为占位文字）：

![这张图片数据已损坏](images/corrupted.png)

缺失图片（HTTP 404 → 占位文字）：

![缺失的图片](images/missing-image.png)

越界图片（`../` 超出根目录 → 显示“不可用”占位文本，不读取外部文件）：

![越界图片](../outside-note.md)

非法 data 类型图片（只允许位图格式，SVG data 应被拒绝）：

![非法data图片](data:image/svg+xml;base64,PHN2ZyBvbmxvYWQ9YWxlcnQoMSk+PC9zdmc+)

## 链接策略

- 页内锚点跳转（应平滑滚动到“数学公式”一节）：[跳到数学公式](#数学公式)
- 文内目录锚点（重复标题去重 `id` 与 `-1` 见最下方“重复标题测试”）：[跳到重复小节 2](#重复小节-1)
- 阅读器内打开相对 Markdown：[打开 links/target.md](./links/target.md)
- 带锚点的相对 Markdown（应打开新文档并滚到目标标题）：[打开 target.md 的子标题示例](./links/target.md#子标题示例)
- 嵌套目录相对 Markdown：[打开 links/nested/inner.md](./links/nested/inner.md)
- 根目录内白名单图片文件链接（用系统默认程序打开）：[用系统程序打开 sample.png](images/sample.png)
- 白名单内 PDF 链接（用系统默认阅读器打开）：[打开 sample.pdf](./links/sample.pdf)
- 白名单外可执行扩展链接（必须阻止并弹通知条）：[越权打开 blocked.exe](./links/blocked.exe)
- **越界 Markdown 链接**（文件真实存在但在根目录之外 `fixtures/`，必须阻止并弹通知条）：[越界打开 outside-note.md](../outside-note.md)
- 外部链接（用系统默认浏览器打开，阅读器不跳走）：[example.com](https://example.com)
- 邮箱链接：[发送邮件](mailto:reader@example.com)
- 危险协议（markdown-it 默认已拦截或宿主阻止）：[javascript 链接](javascript:alert(1))

## 安全净化负向样例

1. `<img src=x onerror="alert(1)">` —— 原始 HTML 关闭，按纯文本显示。
2. `<a href="javascript:alert(1)" onclick="alert(1)">点我</a>` —— 按纯文本显示。
3. `<svg><foreignObject><div>html</div></foreignObject></svg>` —— 按纯文本显示。
4. 链接型危险属性校验已通过上方链接策略样例覆盖；XSS 代码片段放在围栏代码块中则正常作为代码文本展示：

```html
<script>alert('in-code-block-should-only-display')</script>
```

## 重复标题测试

### 重复小节

本标题是第一个“重复小节”，锚点 `id` 应为 `重复小节`。

### 重复小节

本标题是第二个“重复小节”，锚点 `id` 应为 `重复小节-1`，上方链接应能跳到此处。

[[toc]]

[ref-link]: https://example.com/reference "引用式链接标题"
