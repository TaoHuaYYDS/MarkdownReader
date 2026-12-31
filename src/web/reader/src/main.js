import 'katex/dist/katex.min.css';
import './styles.css';
import './plugins.css';
import './mermaid.css';
import { installBridge, sendToHost } from './bridge.js';
import { createMarkdownEngine, setCurrentDocId } from './markdown.js';
import { sanitizeHtml } from './sanitize.js';
import { resetMermaid, rerenderForTheme } from './mermaid.js';
import { decorateMermaidZoom, handleMermaidZoomClick, clearMermaidZoom } from './mermaidZoom.js';
import { renderCopySymbol } from './copyButton.js';
import { initPreviewSync, handlePreviewUpdate, setEditSyncMode, scrollPreviewToRatio, notifyHeadingEditorScroll } from './previewSync.js';

const PROTOCOL_VERSION = 1;
const MAX_CLIPBOARD_TEXT = 2 * 1024 * 1024;
const COPY_TIMEOUT_MS = 2000;
const COPY_FEEDBACK_MS = 1500;

const content = document.getElementById('mr-content');
const md = createMarkdownEngine();

const state = {
  docId: '',
  requestId: 0,
  activeHeadingId: null,
  theme: {},
  isDark: false,
  reading: false,
  editMode: false,
};

let abortController = null;
let headings = [];
let scrollScheduled = false;
let copySequence = 0;
let clientErrorCount = 0;
const pendingCopies = new Map();
const copyTimers = new Map();

function safeDecode(value) {
  try {
    return decodeURIComponent(value);
  } catch {
    return value;
  }
}

function reportClientError(message) {
  if (clientErrorCount >= 20) {
    return;
  }

  clientErrorCount += 1;
  sendToHost({ type: 'clientError', message: String(message || 'Unknown error').slice(0, 500) });
}

function applyTheme(message) {
  const tokens = message && message.tokens && typeof message.tokens === 'object' ? message.tokens : {};
  const root = document.documentElement;
  for (const [key, value] of Object.entries(tokens)) {
    if (/^--mr-[a-z0-9-]+$/.test(key) && typeof value === 'string' && /^#[0-9a-fA-F]{6}$/.test(value)) {
      root.style.setProperty(key, value);
    }
  }

  const theme = typeof message.theme === 'string' ? message.theme : 'light';
  const isDark = !!message.isDark;
  root.dataset.mrTheme = theme;
  root.classList.toggle('mr-dark', isDark);
  state.theme = tokens;
  state.isDark = isDark;
  if (content && content.querySelector('.mr-mermaid')) {
    rerenderForTheme(tokens, isDark);
  }
}

function applyTypography(message) {
  const root = document.documentElement;
  const fontSize = Number(message.fontSize);
  if (Number.isFinite(fontSize)) {
    root.style.setProperty('--mr-font-size', `${Math.min(28, Math.max(13, fontSize))}px`);
  }

  const lineHeight = Number(message.lineHeight);
  if (Number.isFinite(lineHeight)) {
    root.style.setProperty('--mr-line-height', String(Math.min(2.2, Math.max(1.3, lineHeight))));
  }

  const rawFamily = typeof message.fontFamily === 'string' ? message.fontFamily.replace(/["\\\r\n]/g, '').trim() : '';
  if (rawFamily) {
    root.style.setProperty('--mr-font-family', `"${rawFamily}"`);
  } else {
    root.style.removeProperty('--mr-font-family');
  }

  const comfortable = message.readingWidth === 'comfortable';
  if (content) {
    content.classList.toggle('mr-width-comfortable', comfortable);
    content.classList.toggle('mr-width-fluid', !comfortable);
  }
}

function makeMessageElement(text, className = 'mr-loading-message') {
  const element = document.createElement('div');
  element.className = className;
  element.textContent = text;
  return element;
}

function clearPendingCopies() {
  for (const { button } of pendingCopies.values()) {
    if (button) {
      button.dataset.copyState = 'idle';
    }
  }

  pendingCopies.clear();
  for (const timer of copyTimers.values()) {
    clearTimeout(timer);
  }

  copyTimers.clear();
  copySequence = 0;
}

function decorateDocument(root) {
  for (const block of root.querySelectorAll('.mr-code-block')) {
    const toolbar = block.querySelector('.mr-code-toolbar');
    if (!toolbar || toolbar.querySelector('.mr-copy-btn')) {
      continue;
    }

    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'mr-copy-btn';
    button.dataset.copyState = 'idle';
    button.setAttribute('aria-label', '复制代码');
    button.title = '复制代码';
    renderCopySymbol(button, 'idle');
    toolbar.append(button);
  }

  decorateMermaidZoom(root);
}

function makeCopyLabel(button) {
  return button.classList.contains('mr-copy-source-btn') ? '复制源码' : '复制代码';
}

function setCopyState(button, copyState) {
  button.dataset.copyState = copyState;
  const label = copyState === 'pending'
    ? '复制中…'
    : copyState === 'ok'
      ? '已复制'
      : copyState === 'fail'
        ? '复制失败'
        : makeCopyLabel(button);
  button.setAttribute('aria-label', label);
  button.title = label;
  renderCopySymbol(button, copyState);
}

function handleCopyClick(button) {
  const host = button.closest('.mr-code-block, .mr-mermaid-error');
  const text = host ? host.querySelector('pre code')?.textContent ?? '' : '';
  if (!text || text.length > MAX_CLIPBOARD_TEXT) {
    setCopyState(button, 'fail');
    return;
  }

  const requestId = ++copySequence;
  const existingTimer = copyTimers.get(button);
  if (existingTimer) {
    clearTimeout(existingTimer);
  }

  setCopyState(button, 'pending');
  pendingCopies.set(requestId, { button, text });
  const timeout = setTimeout(() => finishCopy(requestId, false), COPY_TIMEOUT_MS);
  copyTimers.set(button, timeout);
  const sent = sendToHost({ type: 'copyText', requestId, text });
  if (!sent) {
    finishCopy(requestId, false);
  }
}

function finishCopy(requestId, success) {
  const entry = pendingCopies.get(requestId);
  if (!entry) {
    return;
  }

  pendingCopies.delete(requestId);
  const { button } = entry;
  const timer = copyTimers.get(button);
  if (timer) {
    clearTimeout(timer);
    copyTimers.delete(button);
  }

  setCopyState(button, success ? 'ok' : 'fail');
  const resetTimer = setTimeout(() => {
    if (button.dataset.copyState === 'ok' || button.dataset.copyState === 'fail') {
      setCopyState(button, 'idle');
    }
    copyTimers.delete(button);
  }, COPY_FEEDBACK_MS);
  copyTimers.set(button, resetTimer);
}

function scrollToHeading(id, smooth) {
  if (!id) {
    return;
  }

  let element = null;
  try {
    element = document.getElementById(id);
  } catch {
    element = null;
  }

  if (!element) {
    return;
  }

  const reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  element.scrollIntoView({ block: 'start', behavior: smooth && !reduceMotion ? 'smooth' : 'auto' });
  setActiveHeading(id);
  notifyHeadingEditorScroll(element);
}

function setActiveHeading(id) {
  if (state.activeHeadingId === id) {
    return;
  }

  state.activeHeadingId = id;
  if (state.docId) {
    sendToHost({ type: 'activeHeadingChanged', docId: state.docId, id });
  }
}

function updateActiveHeading() {
  if (!state.docId || state.reading) {
    return;
  }

  if (headings.length === 0) {
    setActiveHeading(null);
    return;
  }

  let active = headings[0].id;
  for (const heading of headings) {
    if (heading.getBoundingClientRect().top <= 96) {
      active = heading.id;
    } else {
      break;
    }
  }

  const atBottom = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
  if (atBottom) {
    active = headings[headings.length - 1].id;
  }

  setActiveHeading(active);
}

function onScroll() {
  if (scrollScheduled) {
    return;
  }

  scrollScheduled = true;
  requestAnimationFrame(() => {
    scrollScheduled = false;
    updateActiveHeading();
  });
}

function failRender(docId, requestId, message) {
  state.reading = false;
  content.classList.add('mr-loading');
  content.setAttribute('aria-busy', 'true');
  content.replaceChildren(makeMessageElement('无法渲染文档'));
  sendToHost({ type: 'renderFailed', docId, requestId, message: String(message || '文档渲染失败').slice(0, 500) });
}

async function loadDocument(message) {
  const docId = typeof message.docId === 'string' ? message.docId : '';
  const requestId = Number(message.requestId);
  if (!docId || !Number.isFinite(requestId) || requestId < state.requestId) {
    return;
  }

  if (abortController) {
    abortController.abort();
  }

  const controller = new AbortController();
  abortController = controller;
  const now = performance.now();
  const previousScrollY = message.preserveScroll === true ? window.scrollY : 0;

  state.docId = docId;
  state.requestId = requestId;
  state.activeHeadingId = null;
  state.reading = true;
  headings = [];
  setCurrentDocId(docId);
  clearPendingCopies();
  clearMermaidZoom();

  content.classList.add('mr-loading');
  content.setAttribute('aria-busy', 'true');
  content.replaceChildren(makeMessageElement('正在加载…'));

  let documentUrl;
  try {
    documentUrl = new URL(`../api/document/${encodeURIComponent(docId)}`, window.location.href).href;
  } catch {
    failRender(docId, requestId, '无效的文档地址');
    return;
  }

  try {
    const response = await fetch(documentUrl, { signal: controller.signal, cache: 'no-store' });
    if (!response.ok) {
      throw new Error(`无法加载文档（HTTP ${response.status}）`);
    }

    const payload = await response.json();
    if (state.requestId !== requestId || state.docId !== docId) {
      return;
    }

    const markdown = typeof payload.markdown === 'string' ? payload.markdown : '';
    const renderStarted = performance.now();
    if (markdown.length > 250000) {
      content.replaceChildren(makeMessageElement('文档较大，正在渲染…'));
      await new Promise((resolve) => setTimeout(resolve, 0));
      if (state.requestId !== requestId) {
        return;
      }
    }

    const env = {};
    const rendered = md.render(markdown, env);
    const safeHtml = sanitizeHtml(rendered);
    content.classList.remove('mr-loading');
    content.removeAttribute('aria-busy');
    content.innerHTML = safeHtml;
    decorateDocument(content);

    const outline = Array.isArray(env.outline)
      ? env.outline.slice(0, 2000).map((item) => ({
        id: String(item.id),
        level: Math.min(6, Math.max(1, Number(item.level) || 1)),
        text: String(item.text || '').slice(0, 512),
      }))
      : [];

    headings = Array.from(content.querySelectorAll('h1[id], h2[id], h3[id], h4[id], h5[id], h6[id]'));
    sendToHost({ type: 'outlineChanged', docId, requestId, items: outline });
    resetMermaid(content, state.theme, state.isDark);
    const fragment = typeof message.fragment === 'string' && message.fragment ? safeDecode(message.fragment) : '';
    if (message.preserveScroll === true) {
      const maxScroll = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
      window.scrollTo(0, Math.min(previousScrollY, maxScroll));
    } else if (fragment) {
      const target = headings.find((heading) => heading.id === fragment);
      if (target) {
        target.scrollIntoView({ block: 'start', behavior: 'auto' });
        state.activeHeadingId = target.id;
      } else {
        window.scrollTo(0, 0);
      }
    } else {
      window.scrollTo(0, 0);
    }

    requestAnimationFrame(updateActiveHeading);
    state.reading = false;
    sendToHost({
      type: 'renderCompleted',
      docId,
      requestId,
      durationMs: Math.max(0, Math.round(performance.now() - renderStarted)),
    });
  } catch (error) {
    if (error && error.name === 'AbortError') {
      return;
    }

    if (state.requestId !== requestId || state.docId !== docId) {
      return;
    }

    const detail = error && error.message ? error.message : '文档加载失败';
    console.warn('[MarkdownReader] render failed', { docId, requestId, elapsedMs: Math.round(performance.now() - now), error });
    failRender(docId, requestId, detail);
  }
}

function handleLinkClick(event) {
  const target = event.target instanceof Element ? event.target.closest('a[href]') : null;
  if (!target || !content.contains(target)) {
    return;
  }

  const href = target.getAttribute('href') || '';
  if (!href) {
    return;
  }

  if (href.startsWith('#')) {
    event.preventDefault();
    scrollToHeading(safeDecode(href.slice(1)), true);
    return;
  }

  event.preventDefault();
  sendToHost({ type: 'openLink', href });
}

function onDocumentClick(event) {
  const target = event.target instanceof Element ? event.target : null;
  if (!target) {
    return;
  }

  const zoomButton = target.closest('.mr-zoom-btn');
  if (zoomButton && content.contains(zoomButton)) {
    event.preventDefault();
    handleMermaidZoomClick(zoomButton);
    return;
  }

  const copyButton = target.closest('.mr-copy-btn');
  if (copyButton && content.contains(copyButton)) {
    event.preventDefault();
    handleCopyClick(copyButton);
    return;
  }

  handleLinkClick(event);
}

function onAuxClick(event) {
  if (event.button !== 1) {
    return;
  }

  const target = event.target instanceof Element ? event.target.closest('a[href]') : null;
  if (!target || !content.contains(target)) {
    return;
  }

  const href = target.getAttribute('href') || '';
  if (href && !href.startsWith('#')) {
    event.preventDefault();
    sendToHost({ type: 'openLink', href });
  }
}

function onMediaError(event) {
  const target = event.target;
  if (!(target instanceof HTMLImageElement)) {
    return;
  }

  const placeholder = document.createElement('span');
  placeholder.className = 'mr-image-error';
  placeholder.textContent = target.getAttribute('alt') || '图片不可用';
  target.replaceWith(placeholder);
}

function onHostMessage(message) {
  if (!message || typeof message !== 'object') {
    return;
  }

  switch (message.type) {
    case 'themeChanged':
      applyTheme(message);
      break;
    case 'typographyChanged':
      applyTypography(message);
      break;
    case 'loadDocument':
      void loadDocument(message);
      break;
    case 'previewUpdate':
      handlePreviewUpdate(typeof message.markdown === 'string' ? message.markdown : '');
      break;
    case 'editModeChanged':
      state.editMode = !!message.enabled;
      setEditSyncMode(!!message.enabled);
      break;
    case 'previewScrollRatio':
      scrollPreviewToRatio(Number(message.ratio));
      break;
    case 'scrollToHeading':
      if (typeof message.id === 'string') {
        scrollToHeading(message.id, true);
      }
      break;
    case 'clipboardResult':
      finishCopy(Number(message.requestId), !!message.success);
      break;
    default:
      break;
  }
}

function initialize() {
  initPreviewSync({
    content,
    md,
    sanitizeHtml,
    decorate: decorateDocument,
    onAfterDomUpdate: () => resetMermaid(content, state.theme, state.isDark),
    sendOutline: (outlineItems) => {
      const items = outlineItems.slice(0, 2000).map((item) => ({
        id: String(item.id),
        level: Math.min(6, Math.max(1, Number(item.level) || 1)),
        text: String(item.text || '').slice(0, 512),
      }));
      sendToHost({ type: 'outlineChanged', docId: state.docId, requestId: state.requestId, items });
    },
    scrollSpyUpdate: updateActiveHeading,
    sendToHost,
  });
  installBridge(onHostMessage);
  window.addEventListener('keydown', (event) => {
    if (state.editMode && (event.ctrlKey || event.metaKey) && String(event.key).toLowerCase() === 's') {
      event.preventDefault();
      event.stopPropagation();
      sendToHost({ type: 'saveRequested' });
    }
  }, true);
  document.addEventListener('click', onDocumentClick);
  document.addEventListener('auxclick', onAuxClick);
  content.addEventListener('error', onMediaError, true);
  window.addEventListener('scroll', onScroll, { passive: true });
  window.addEventListener('error', (event) => reportClientError(event.message));
  window.addEventListener('unhandledrejection', (event) => {
    reportClientError(event.reason && event.reason.message ? event.reason.message : event.reason);
  });
  sendToHost({ type: 'ready', protocolVersion: PROTOCOL_VERSION });
}

initialize();
