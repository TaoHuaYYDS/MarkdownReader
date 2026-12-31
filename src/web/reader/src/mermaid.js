import { sanitizeSvg } from './sanitize.js';
import { renderCopySymbol } from './copyButton.js';

let mermaidApi = null;
let mermaidLoadPromise = null;
let currentTokens = null;
let currentIsDark = false;
let observer = null;
let queue = [];
let running = false;
let epoch = 0;
let sequence = 0;
let activeRoot = null;
let themeVersion = 0;
let lastThemeSig = '';
const svgCache = new Map();

function loadMermaidApi() {
  if (mermaidApi) {
    return Promise.resolve(mermaidApi);
  }
  if (!mermaidLoadPromise) {
    mermaidLoadPromise = new Promise((resolve, reject) => {
      if (globalThis.__mrMermaid) {
        mermaidApi = globalThis.__mrMermaid;
        resolve(mermaidApi);
        return;
      }
      const version = document.querySelector('meta[name="build-time"]')?.getAttribute('content') || '';
      const script = document.createElement('script');
      script.src = '/reader/mermaid-lazy.js' + (version ? `?v=${encodeURIComponent(version)}` : '');
      script.async = true;
      script.onload = () => {
        mermaidApi = globalThis.__mrMermaid || null;
        if (mermaidApi) {
          resolve(mermaidApi);
        } else {
          mermaidLoadPromise = null;
          reject(new Error('Mermaid module export missing'));
        }
      };
      script.onerror = () => {
        mermaidLoadPromise = null;
        reject(new Error('Mermaid module script load failed'));
      };
      document.head.appendChild(script);
    });
  }
  return mermaidLoadPromise;
}

function readVariable(name, fallback) {
  const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  return value || fallback;
}

function configure(tokens, isDark) {
  const themeSig = `${isDark ? '1' : '0'}|${tokens ? tokens['--mr-accent'] : ''}|${tokens ? tokens['--mr-bg-reader'] : ''}|${tokens ? tokens['--mr-text'] : ''}|${tokens ? tokens['--mr-border-strong'] : ''}`;
  if (themeSig !== lastThemeSig) {
    themeVersion += 1;
    lastThemeSig = themeSig;
  }
  const value = (name, fallback) => (tokens && tokens[name]) || readVariable(name, fallback);
  if (!mermaidApi) {
    return;
  }
  mermaidApi.initialize({
    startOnLoad: false,
    securityLevel: 'strict',
    htmlLabels: false,
    theme: 'base',
    darkMode: !!isDark,
    themeVariables: {
      darkMode: !!isDark,
      background: value('--mr-bg-reader', '#ffffff'),
      primaryColor: value('--mr-bg-active', '#dce7fb'),
      primaryTextColor: value('--mr-text', '#1f2328'),
      primaryBorderColor: value('--mr-accent', '#2458c4'),
      lineColor: value('--mr-border-strong', '#cbd1d9'),
      secondaryColor: value('--mr-bg-elevated', '#ffffff'),
      tertiaryColor: value('--mr-bg-sidebar', '#f7f8fa'),
      mainBkg: value('--mr-bg-active', '#dce7fb'),
      nodeBorder: value('--mr-accent', '#2458c4'),
      clusterBkg: value('--mr-bg-sidebar', '#f7f8fa'),
      clusterBorder: value('--mr-border', '#e3e6ea'),
      titleColor: value('--mr-text', '#1f2328'),
      edgeLabelBackground: value('--mr-bg-reader', '#ffffff'),
      fontFamily: value('--mr-font-family', 'system-ui, sans-serif'),
    },
    flowchart: { htmlLabels: false },
  });
}

function buildErrorCard(source, error) {
  const wrapper = document.createElement('div');
  wrapper.className = 'mr-mermaid-error';

  const title = document.createElement('div');
  title.className = 'mr-mermaid-error-title';
  title.textContent = '图表渲染失败';

  const detail = document.createElement('div');
  detail.className = 'mr-mermaid-error-detail';
  detail.textContent = String(error && error.message ? error.message : error || '未知错误').slice(0, 300);

  const copy = document.createElement('button');
  copy.type = 'button';
  copy.className = 'mr-copy-btn mr-copy-source-btn';
  copy.dataset.copyState = 'idle';
  copy.setAttribute('aria-label', '复制源码');
  copy.title = '复制源码';
  renderCopySymbol(copy, 'idle');

  const pre = document.createElement('pre');
  pre.className = 'mr-mermaid-error-source';
  const code = document.createElement('code');
  code.textContent = source;
  pre.append(code);

  wrapper.append(title, detail, copy, pre);
  return wrapper;
}

async function runQueue() {
  if (running) {
    return;
  }

  running = true;
  const runEpoch = epoch;
  try {
    if (!mermaidApi) {
      try {
        mermaidApi = await loadMermaidApi();
        configure(currentTokens, currentIsDark);
      } catch (error) {
        for (const pendingEl of queue) {
          const out = pendingEl?.querySelector('.mr-mermaid-output');
          const src = pendingEl?.querySelector('.mr-mermaid-source')?.textContent ?? '';
          if (out) {
            out.replaceChildren(buildErrorCard(src, error));
          }
          if (pendingEl) {
            pendingEl.dataset.state = 'error';
          }
        }
        queue = [];
        return;
      }
    }

    while (queue.length > 0) {
      const element = queue.shift();
      if (!element || runEpoch !== epoch || element.dataset.state !== 'pending' || !element.isConnected) {
        continue;
      }

      const source = element.querySelector('.mr-mermaid-source')?.textContent ?? '';
      const output = element.querySelector('.mr-mermaid-output');
      if (!output) {
        continue;
      }

      element.dataset.state = 'rendering';
      try {
        if (!source.trim()) {
          throw new Error('图表源码为空');
        }

        const cacheKey = `${themeVersion}|${source}`;
        if (svgCache.has(cacheKey)) {
          output.innerHTML = svgCache.get(cacheKey);
          element.dataset.state = 'done';
          continue;
        }

        const rendered = await mermaidApi.render(`mr-mermaid-${++sequence}`, source);
        if (runEpoch !== epoch || !element.isConnected) {
          continue;
        }

        const cleanSvg = sanitizeSvg(rendered.svg);
        output.innerHTML = cleanSvg;
        if (svgCache.size >= 100) {
          svgCache.delete(svgCache.keys().next().value);
        }
        svgCache.set(cacheKey, cleanSvg);
        element.dataset.state = 'done';
      } catch (error) {
        if (runEpoch !== epoch) {
          continue;
        }

        output.replaceChildren(buildErrorCard(source, error));
        element.dataset.state = 'error';
      }
    }
  } finally {
    running = false;
    if (queue.length > 0 && runEpoch === epoch) {
      void runQueue();
    }
  }
}

function startObserver(root) {
  if (observer) {
    observer.disconnect();
    observer = null;
  }

  const pending = Array.from(root.querySelectorAll('.mr-mermaid[data-state="pending"]'));
  if (pending.length === 0) {
    return;
  }

  if (typeof IntersectionObserver === 'function') {
    observer = new IntersectionObserver((entries) => {
      for (const entry of entries) {
        if (!entry.isIntersecting) {
          continue;
        }

        if (observer) {
          observer.unobserve(entry.target);
        }

        if (entry.target.dataset.state === 'pending') {
          queue.push(entry.target);
          void runQueue();
        }
      }
    }, { rootMargin: '400px 0px', threshold: 0 });

    for (const element of pending) {
      observer.observe(element);
    }
    return;
  }

  queue.push(...pending);
  void runQueue();
}

export function resetMermaid(root, tokens, isDark) {
  epoch += 1;
  queue = [];
  running = false;
  activeRoot = root;
  currentTokens = tokens;
  currentIsDark = isDark;
  configure(tokens, isDark);
  if (!root) {
    return;
  }

  startObserver(root);
}

export function rerenderForTheme(tokens, isDark) {
  if (!activeRoot) {
    return;
  }

  epoch += 1;
  queue = [];
  running = false;
  currentTokens = tokens;
  currentIsDark = isDark;
  configure(tokens, isDark);

  for (const block of Array.from(activeRoot.querySelectorAll('.mr-mermaid'))) {
    const state = block.dataset.state;
    if (state === 'done' || state === 'error' || state === 'rendering') {
      block.dataset.state = 'pending';
      const output = block.querySelector('.mr-mermaid-output');
      if (output) {
        output.replaceChildren();
      }
    }
  }

  startObserver(activeRoot);
}
