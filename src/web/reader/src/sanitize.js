import DOMPurify from 'dompurify';

DOMPurify.addHook('afterSanitizeAttributes', (node) => {
  if (node.tagName === 'INPUT') {
    const type = (node.getAttribute('type') || '').toLowerCase();
    if (type !== 'checkbox') {
      node.remove();
      return;
    }

    node.setAttribute('disabled', '');
  }

  if (node.tagName === 'A') {
    node.removeAttribute('target');
  }
});

const HTML_CONFIG = {
  USE_PROFILES: { html: true, svg: true, mathMl: true },
  FORBID_TAGS: ['style', 'script', 'iframe', 'object', 'embed', 'form', 'textarea', 'select', 'link', 'meta', 'button'],
  ADD_TAGS: ['details', 'summary'],
  ADD_ATTR: ['disabled'],
};

const SVG_CONFIG = {
  USE_PROFILES: { svg: true, svgFilters: true },
  FORBID_TAGS: ['foreignObject'],
  FORBID_ATTR: ['style'],
};

export function sanitizeHtml(html) {
  return DOMPurify.sanitize(html, HTML_CONFIG);
}

export function sanitizeSvg(svg) {
  return DOMPurify.sanitize(svg, SVG_CONFIG);
}
