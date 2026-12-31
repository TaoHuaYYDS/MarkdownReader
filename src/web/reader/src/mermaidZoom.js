const MIN_PERCENT = 10;
const MAX_PERCENT = 200;
const STEP_PERCENT = 5;
const DEFAULT_PERCENT = 100;
const MAX_REMEMBERED = 200;

const remembered = new Map();

function sourceOf(block) {
  return block.querySelector('.mr-mermaid-source')?.textContent ?? '';
}

function remember(source, percent) {
  if (remembered.has(source)) {
    remembered.delete(source);
  }
  remembered.set(source, percent);
  if (remembered.size > MAX_REMEMBERED) {
    remembered.delete(remembered.keys().next().value);
  }
}

function clampPercent(value) {
  const numeric = Number(value);
  if (!Number.isFinite(numeric)) {
    return DEFAULT_PERCENT;
  }
  const rounded = Math.round(numeric / STEP_PERCENT) * STEP_PERCENT;
  return Math.min(MAX_PERCENT, Math.max(MIN_PERCENT, rounded));
}

function readPercent(block) {
  const value = Number(block.dataset.zoom);
  return Number.isFinite(value) && value > 0 ? clampPercent(value) : DEFAULT_PERCENT;
}

function createZoomButton(action, label, text) {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'mr-zoom-btn';
  button.dataset.zoomAction = action;
  button.setAttribute('aria-label', label);
  button.title = label;
  button.textContent = text;
  return button;
}

function ensureToolbar(block) {
  const existing = block.querySelector(':scope > .mr-mermaid-toolbar');
  if (existing) {
    return existing;
  }

  const toolbar = document.createElement('div');
  toolbar.className = 'mr-mermaid-toolbar';
  toolbar.setAttribute('role', 'group');
  toolbar.setAttribute('aria-label', '图形缩放');

  const out = createZoomButton('out', '缩小图形', '−');
  const value = createZoomButton('reset', '重置缩放为 100%', '100%');
  value.classList.add('mr-zoom-value');
  const zoomIn = createZoomButton('in', '放大图形', '+');
  toolbar.append(out, value, zoomIn);

  const scroll = block.querySelector(':scope > .mr-mermaid-scroll');
  if (scroll) {
    block.insertBefore(toolbar, scroll);
  } else {
    block.append(toolbar);
  }
  return toolbar;
}

function updateControls(block, percent) {
  const value = block.querySelector('.mr-zoom-value');
  if (value) {
    value.textContent = `${percent}%`;
    value.setAttribute('aria-label', `当前缩放 ${percent}%，点击重置为 100%`);
    value.title = '点击重置为 100%';
  }

  const out = block.querySelector('[data-zoom-action="out"]');
  if (out) {
    out.disabled = percent <= MIN_PERCENT;
  }

  const zoomIn = block.querySelector('[data-zoom-action="in"]');
  if (zoomIn) {
    zoomIn.disabled = percent >= MAX_PERCENT;
  }
}

function applyPercent(block, percent) {
  const next = clampPercent(percent);
  block.dataset.zoom = String(next);
  block.style.setProperty('--mr-zoom', String(next / 100));
  ensureToolbar(block);
  updateControls(block, next);
  return next;
}

export function decorateMermaidZoom(root) {
  if (!root) {
    return;
  }

  for (const block of root.querySelectorAll('.mr-mermaid')) {
    const source = sourceOf(block);
    const percent = clampPercent(remembered.has(source) ? remembered.get(source) : readPercent(block));
    block.dataset.zoom = String(percent);
    block.style.setProperty('--mr-zoom', String(percent / 100));
    ensureToolbar(block);
    updateControls(block, percent);
  }
}

export function handleMermaidZoomClick(button) {
  const block = button && typeof button.closest === 'function' ? button.closest('.mr-mermaid') : null;
  if (!block) {
    return false;
  }

  const action = button.dataset.zoomAction;
  const current = readPercent(block);
  let next = current;
  if (action === 'in') {
    next = clampPercent(current + STEP_PERCENT);
  } else if (action === 'out') {
    next = clampPercent(current - STEP_PERCENT);
  } else if (action === 'reset') {
    next = DEFAULT_PERCENT;
  } else {
    return false;
  }

  applyPercent(block, next);
  remember(sourceOf(block), next);
  return true;
}

export function clearMermaidZoom() {
  remembered.clear();
}
