let deps = null;
let editMode = false;
let suppressUntil = 0;
let rafPending = false;

function currentScrollRatio() {
  const maxY = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
  if (maxY <= 0) {
    return 0;
  }
  return Math.min(1, Math.max(0, window.scrollY / maxY));
}

function onWindowScroll() {
  if (!editMode || performance.now() < suppressUntil || rafPending) {
    return;
  }

  rafPending = true;
  requestAnimationFrame(() => {
    rafPending = false;
    if (!editMode || performance.now() < suppressUntil) {
      return;
    }
    deps.sendToHost({ type: 'editorScrollSync', ratio: currentScrollRatio() });
  });
}

export function initPreviewSync(options) {
  deps = options;
  window.addEventListener('scroll', onWindowScroll, { passive: true });
}

export function setEditSyncMode(enabled) {
  editMode = !!enabled;
  suppressUntil = performance.now() + 200;
  if (editMode) {
    setTimeout(() => {
      if (editMode && deps) {
        deps.sendToHost({ type: 'editorScrollSync', ratio: currentScrollRatio() });
      }
    }, 150);
  }
}

export function handlePreviewUpdate(markdown) {
  if (!deps || typeof markdown !== 'string') {
    return;
  }

  suppressUntil = performance.now() + 280;
  const prevScrollY = window.scrollY;
  const env = {};
  const rendered = deps.md.render(markdown, env);
  const safeHtml = deps.sanitizeHtml(rendered);
  deps.content.innerHTML = safeHtml;
  deps.decorate(deps.content);
  deps.onAfterDomUpdate();
  deps.sendOutline(Array.isArray(env.outline) ? env.outline : []);
  window.scrollTo(0, prevScrollY);
  requestAnimationFrame(() => deps.scrollSpyUpdate());
}

export function scrollPreviewToRatio(ratio) {
  if (!deps || !Number.isFinite(ratio)) {
    return;
  }

  suppressUntil = performance.now() + 220;
  const maxY = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
  window.scrollTo({ top: Math.min(1, Math.max(0, ratio)) * maxY, behavior: 'instant' });
}

export function notifyHeadingEditorScroll(element) {
  if (!editMode || !element || !element.hasAttribute('data-source-line')) {
    return;
  }

  const line = Number(element.getAttribute('data-source-line')) || 0;
  deps.sendToHost({ type: 'editorScrollSync', line });
}
