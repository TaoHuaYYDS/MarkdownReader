import container from 'markdown-it-container';

const CALLOUT_NAMES = [
  { name: 'note', defaultTitle: 'Note' },
  { name: 'tip', defaultTitle: 'Tip' },
  { name: 'info', defaultTitle: 'Info' },
  { name: 'warning', defaultTitle: 'Warning' },
  { name: 'danger', defaultTitle: 'Danger' },
];

function escapeText(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function extractTitle(info, prefix, fallback) {
  const rest = String(info || '').trim().slice(prefix.length).trim();
  return rest || fallback;
}

function createRender(openBuilder, closeBuilder) {
  return (tokens, idx) => {
    if (tokens[idx].nesting === 1) {
      return openBuilder(tokens[idx].info || '');
    }

    return closeBuilder();
  };
}

export function registerContainers(md) {
  for (const item of CALLOUT_NAMES) {
    md.use(container, item.name, {
      render: createRender(
        (info) => `<div class="mr-callout mr-callout-${item.name}" role="note">\n`
          + `<div class="mr-callout-title">${escapeText(extractTitle(info, item.name, item.defaultTitle))}</div>\n`
          + '<div class="mr-callout-body">\n',
        () => '</div>\n</div>\n',
      ),
    });
  }

  md.use(container, 'details', {
    render: createRender(
      (info) => `<details class="mr-container-details">\n<summary class="mr-container-summary">${escapeText(extractTitle(info, 'details', 'Details'))}</summary>\n`
        + '<div class="mr-container-body">\n',
      () => '</div>\n</details>\n',
    ),
  });
}
