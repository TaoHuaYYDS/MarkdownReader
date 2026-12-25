const ALERT_TITLES = {
  note: 'Note',
  tip: 'Tip',
  important: 'Important',
  warning: 'Warning',
  caution: 'Caution',
};

const ALERT_PATTERN = /^\[!(NOTE|TIP|IMPORTANT|WARNING|CAUTION)\][ \t]*(?:\r?\n|$)/i;

function findMatchingClose(tokens, openIndex) {
  let depth = 0;
  for (let i = openIndex; i < tokens.length; i++) {
    if (tokens[i].type === 'blockquote_open') {
      depth++;
    } else if (tokens[i].type === 'blockquote_close') {
      depth--;
      if (depth === 0) {
        return i;
      }
    }
  }

  return -1;
}

/**
 * GitHub Alerts: 把首行带 [!TYPE] 的 blockquote 转成 .mr-callout 容器。
 * 规则跑在 core 的 inline 之前：修改 inline.content 后由后续原生 inline 规则重新解析剩余正文。
 */
export function alertsPlugin(md) {
  md.core.ruler.before('inline', 'mr_alerts', (state) => {
    const tokens = state.tokens;
    for (let i = 0; i < tokens.length; i++) {
      if (tokens[i].type !== 'blockquote_open') {
        continue;
      }

      const pOpenIndex = i + 1;
      const inlineIndex = i + 2;
      const pCloseIndex = i + 3;
      if (tokens[pOpenIndex]?.type !== 'paragraph_open'
        || tokens[inlineIndex]?.type !== 'inline'
        || tokens[pCloseIndex]?.type !== 'paragraph_close') {
        continue;
      }

      const inlineToken = tokens[inlineIndex];
      const match = ALERT_PATTERN.exec(inlineToken.content || '');
      if (!match) {
        continue;
      }

      const type = match[1].toLowerCase();
      const closeIndex = findMatchingClose(tokens, i);
      if (closeIndex < 0) {
        continue;
      }

      const remaining = inlineToken.content.slice(match[0].length);
      inlineToken.content = remaining;

      const alertOpen = new state.Token('mr_alert_open', 'div', 1);
      alertOpen.meta = { type };
      const alertTitle = new state.Token('mr_alert_title', 'div', 0);
      alertTitle.block = true;
      alertTitle.meta = { title: ALERT_TITLES[type] || 'Note' };
      const alertClose = new state.Token('mr_alert_close', 'div', -1);

      tokens[i] = alertOpen;
      tokens[closeIndex] = alertClose;
      if (remaining.trim().length > 0) {
        tokens.splice(pOpenIndex, 3, alertTitle, tokens[pOpenIndex], inlineToken, tokens[pCloseIndex]);
      } else {
        // [!TYPE] 单独一段（如后面接空行段落）时去掉空 <p>，保留后续段落。
        tokens.splice(pOpenIndex, 3, alertTitle);
      }
    }
  });

  md.renderer.rules.mr_alert_open = (tokens, idx) => {
    const type = tokens[idx].meta?.type || 'note';
    return `<div class="mr-callout mr-callout-${type}" role="note">\n`;
  };

  md.renderer.rules.mr_alert_title = (tokens, idx) => {
    const title = tokens[idx].meta?.title || 'Note';
    const escaped = String(title).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    return `<div class="mr-callout-title">${escaped}</div>\n`;
  };

  md.renderer.rules.mr_alert_close = () => '</div>\n';
}
