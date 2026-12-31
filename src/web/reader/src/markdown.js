import MarkdownIt from 'markdown-it';
import footnote from 'markdown-it-footnote';
import taskLists from 'markdown-it-task-lists';
import deflist from 'markdown-it-deflist';
import abbr from 'markdown-it-abbr';
import mark from 'markdown-it-mark';
import ins from 'markdown-it-ins';
import sub from 'markdown-it-sub';
import sup from 'markdown-it-sup';
import { full as emojiFull } from 'markdown-it-emoji';
import frontMatter from 'markdown-it-front-matter';
import katex from 'katex';
import hljs from './languages.js';
import { alertsPlugin } from './plugins/alerts.js';
import { registerContainers } from './plugins/containers.js';
import { tocPlugin } from './plugins/toc.js';

let currentDocId = '';

const LINE_ATTR_BLOCK_TYPES = new Set([
  'heading_open', 'paragraph_open', 'blockquote_open',
  'bullet_list_open', 'ordered_list_open', 'list_item_open',
]);

function sourceLineAttr(token) {
  return token.map && token.map.length >= 1 ? ` data-source-line="${token.map[0]}"` : '';
}

export function setCurrentDocId(docId) {
  currentDocId = typeof docId === 'string' ? docId : '';
}

export function escapeHtml(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function attr(value) {
  return escapeHtml(value).replace(/'/g, '&#39;');
}

function slugify(text, used) {
  let slug = String(text ?? '')
    .trim()
    .toLowerCase()
    .replace(/[\s\u3000]+/g, '-')
    .replace(/[^\p{L}\p{N}_-]/gu, '')
    .replace(/-+/g, '-')
    .replace(/^-+|-+$/g, '');

  if (!slug) {
    slug = 'section';
  }

  let candidate = slug;
  let index = 1;
  while (used.has(candidate)) {
    candidate = `${slug}-${index++}`;
  }

  used.add(candidate);
  return candidate;
}

function collectInlineText(token) {
  let text = '';
  for (const child of token.children || []) {
    if (child.type === 'text' || child.type === 'code_inline') {
      text += child.content;
    } else if (child.type === 'softbreak' || child.type === 'hardbreak') {
      text += ' ';
    } else if (child.type === 'image') {
      text += child.content || '';
    } else if (child.children) {
      text += collectInlineText(child);
    }
  }

  return text;
}

function anchorsPlugin(md) {
  md.core.ruler.after('inline', 'mr_anchors', (state) => {
    const used = new Set();
    const outline = [];
    const tokens = state.tokens;

    for (let i = 0; i < tokens.length; i++) {
      if (LINE_ATTR_BLOCK_TYPES.has(tokens[i].type) && tokens[i].map) {
        tokens[i].attrSet('data-source-line', String(tokens[i].map[0]));
      }

      if (tokens[i].type !== 'heading_open') {
        continue;
      }

      const level = Number(tokens[i].tag.slice(1)) || 1;
      const next = tokens[i + 1];
      const text = next && next.type === 'inline' ? collectInlineText(next) : '';
      const id = slugify(text, used);
      tokens[i].attrSet('id', id);
      outline.push({ id, level, text: text.slice(0, 512) });
    }

    state.env.outline = outline;
  });
}

function mathPlugin(md) {
  md.block.ruler.before('fence', 'math_block', (state, startLine, endLine, silent) => {
    if (state.sCount[startLine] - state.blkIndent >= 4) {
      return false;
    }

    const start = state.bMarks[startLine] + state.tShift[startLine];
    const firstLine = state.src.slice(start, state.eMarks[startLine]).trim();
    if (!firstLine.startsWith('$$')) {
      return false;
    }

    let content = '';
    let closeLine = -1;
    const rest = firstLine.slice(2);
    if (rest.length > 2 && rest.endsWith('$$')) {
      content = rest.slice(0, -2);
      closeLine = startLine;
    } else {
      const parts = [];
      if (rest.length > 0) {
        parts.push(rest);
      }

      for (let line = startLine + 1; line < endLine; line++) {
        const lineText = state.src.slice(state.bMarks[line] + state.tShift[line], state.eMarks[line]);
        if (lineText.trim().endsWith('$$')) {
          parts.push(lineText.trim().slice(0, -2));
          closeLine = line;
          break;
        }

        parts.push(lineText);
      }

      content = parts.join('\n');
    }

    if (closeLine < 0) {
      return false;
    }

    if (!silent) {
      const token = state.push('math_block', 'math', 0);
      token.block = true;
      token.content = content.trim();
      token.map = [startLine, closeLine + 1];
    }

    state.line = closeLine + 1;
    return true;
  }, { alt: ['paragraph', 'reference', 'blockquote', 'list'] });

  md.inline.ruler.before('escape', 'math_inline', (state, silent) => {
    const src = state.src;
    const start = state.pos;
    if (src[start] !== '$' || src[start + 1] === '$') {
      return false;
    }

    if (start > 0 && src[start - 1] === '\\') {
      return false;
    }

    let end = start + 1;
    while (end < src.length) {
      if (src[end] === '$' && src[end - 1] !== '\\') {
        break;
      }

      end++;
    }

    if (end >= src.length || end === start + 1) {
      return false;
    }

    const content = src.slice(start + 1, end);
    if (/^\s/.test(content) || /\s$/.test(content)) {
      return false;
    }

    if (!silent) {
      const token = state.push('math_inline', 'math', 0);
      token.content = content;
      token.markup = '$';
    }

    state.pos = end + 1;
    return true;
  });

  md.renderer.rules.math_inline = (tokens, idx) => {
    const content = tokens[idx].content;
    try {
      return katex.renderToString(content, { throwOnError: false, displayMode: false, strict: 'ignore', trust: false });
    } catch {
      return `<span class="katex-error">${escapeHtml(content)}</span>`;
    }
  };

  md.renderer.rules.math_block = (tokens, idx) => {
    const content = tokens[idx].content;
    try {
      return `<div class="katex-block"${sourceLineAttr(tokens[idx])}>${katex.renderToString(content, { throwOnError: false, displayMode: true, strict: 'ignore', trust: false })}</div>\n`;
    } catch {
      return `<pre class="katex-error"${sourceLineAttr(tokens[idx])}>${escapeHtml(content)}</pre>\n`;
    }
  };
}

function highlightCode(code, language) {
  if (!language || !hljs.getLanguage(language)) {
    return null;
  }

  try {
    return hljs.highlight(code, { language, ignoreIllegals: true }).value;
  } catch {
    return null;
  }
}

function renderFence(tokens, idx) {
  const token = tokens[idx];
  const info = (token.info || '').trim();
  const language = (info.split(/\s+/)[0] || '').replace(/[^a-z0-9_+#.-]/gi, '').toLowerCase().slice(0, 32);
  const code = token.content || '';

  if (language === 'mermaid') {
    return `<div class="mr-mermaid"${sourceLineAttr(token)} data-state="pending"><pre class="mr-mermaid-source">${escapeHtml(code)}</pre><div class="mr-mermaid-scroll"><div class="mr-mermaid-output"></div></div></div>\n`;
  }

  const highlighted = highlightCode(code, language) ?? escapeHtml(code);
  const languageHtml = language ? `<span class="mr-code-lang">${escapeHtml(language)}</span>` : '';
  const codeClass = language ? `hljs language-${attr(language)}` : 'hljs';
  return `<div class="mr-code-block"${sourceLineAttr(token)} data-lang="${attr(language)}"><div class="mr-code-toolbar">${languageHtml}</div><pre><code class="${codeClass}">${highlighted}</code></pre></div>\n`;
}

function resolveImageSrc(raw) {
  const src = String(raw ?? '').trim();
  if (!src) {
    return null;
  }

  if (/^https?:\/\//i.test(src)) {
    return src;
  }

  if (/^data:image\/(png|jpeg|gif|webp);/i.test(src)) {
    return src;
  }

  if (/^[a-z][a-z0-9+.-]*:/i.test(src)) {
    return null;
  }

  if (!currentDocId) {
    return null;
  }

  try {
    return new URL(
      `../api/asset/${encodeURIComponent(currentDocId)}?href=${encodeURIComponent(src)}`,
      window.location.href,
    ).href;
  } catch {
    return null;
  }
}

function renderImage(tokens, idx) {
  const token = tokens[idx];
  const src = token.attrGet('src') || '';
  const alt = token.content || '';
  const title = token.attrGet('title');
  const resolved = resolveImageSrc(src);
  if (!resolved) {
    return `<span class="mr-image-error">${escapeHtml(alt || '图片不可用')}</span>`;
  }

  const titleHtml = title ? ` title="${attr(title)}"` : '';
  return `<img src="${attr(resolved)}" alt="${attr(alt)}"${titleHtml} loading="lazy" decoding="async" data-mr-original-src="${attr(src)}">`;
}

export function createMarkdownEngine() {
  const md = new MarkdownIt({
    html: false,
    linkify: true,
    breaks: false,
    typographer: false,
  });

  md.use(frontMatter, () => {})
    .use(footnote)
    .use(deflist)
    .use(abbr)
    .use(taskLists, { enabled: false, label: true, labelAfter: true })
    .use(mark)
    .use(ins)
    .use(sub)
    .use(sup)
    .use(emojiFull, { shortcuts: {} })
    .use(mathPlugin)
    .use(alertsPlugin)
    .use(tocPlugin);
  registerContainers(md);
  md.use(anchorsPlugin);

  md.renderer.rules.fence = renderFence;
  md.renderer.rules.code_block = renderFence;
  md.renderer.rules.image = renderImage;
  md.renderer.rules.table_open = (tokens, idx) => `<div class="mr-table-wrap"><table${sourceLineAttr(tokens[idx])}>\n`;
  md.renderer.rules.table_close = () => '</table></div>\n';

  return md;
}
