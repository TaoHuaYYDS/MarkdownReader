function escapeHtml(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function buildTree(items) {
  const root = [];
  const stack = [{ level: 0, children: root }];

  for (const item of items) {
    const level = Math.min(6, Math.max(1, Number(item.level) || 1));
    const id = String(item.id || '');
    const text = String(item.text || '');
    if (!id) {
      continue;
    }

    const node = { id, level, text, children: [] };
    while (stack.length > 1 && level <= stack[stack.length - 1].level) {
      stack.pop();
    }

    stack[stack.length - 1].children.push(node);
    stack.push(node);
  }

  return root;
}

function renderList(nodes) {
  let html = '<ul class="mr-toc-list">\n';
  for (const node of nodes) {
    html += `<li><a href="#${escapeHtml(node.id)}">${escapeHtml(node.text)}</a>`;
    if (node.children.length > 0) {
      html += renderList(node.children);
    }

    html += '</li>\n';
  }

  return html + '</ul>\n';
}

/**
 * 文内目录 [[toc]]：块规则只负责识别独立一行并放入占位 token；
 * 渲染阶段读取 state.env.outline（anchors 核心规则在 inline 后已写入），避免 token 树顺序依赖。
 */
export function tocPlugin(md) {
  md.block.ruler.before('paragraph', 'mr_toc_block', (state, startLine, endLine, silent) => {
    if (state.sCount[startLine] - state.blkIndent >= 4) {
      return false;
    }

    const start = state.bMarks[startLine] + state.tShift[startLine];
    const end = state.eMarks[startLine];
    const lineText = state.src.slice(start, end).trim();
    if (lineText.toLowerCase() !== '[[toc]]') {
      return false;
    }

    if (silent) {
      return true;
    }

    const token = state.push('mr_toc', 'nav', 0);
    token.block = true;
    token.markup = '[[toc]]';
    token.map = [startLine, startLine + 1];
    state.line = startLine + 1;
    return true;
  }, { alt: ['paragraph', 'reference', 'blockquote'] });

  md.renderer.rules.mr_toc = (tokens, idx, options, env) => {
    const outline = env && Array.isArray(env.outline) ? env.outline : [];
    const tree = buildTree(outline);
    if (tree.length === 0) {
      return '<p class="mr-toc-empty">（当前文档没有可生成的目录标题）</p>\n';
    }

    return `<nav class="mr-toc" aria-label="文内目录">\n${renderList(tree)}</nav>\n`;
  };
}
