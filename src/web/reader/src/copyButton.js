const SVG_NS = 'http://www.w3.org/2000/svg';
const STATE_SYMBOLS = { pending: '…', ok: '✓', fail: '✕' };

function buildCopyIcon() {
  const svg = document.createElementNS(SVG_NS, 'svg');
  svg.setAttribute('class', 'mr-copy-icon');
  svg.setAttribute('viewBox', '0 0 16 16');
  svg.setAttribute('width', '14');
  svg.setAttribute('height', '14');
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('focusable', 'false');

  const back = document.createElementNS(SVG_NS, 'rect');
  back.setAttribute('x', '5.5');
  back.setAttribute('y', '2.5');
  back.setAttribute('width', '8');
  back.setAttribute('height', '10');
  back.setAttribute('rx', '1.5');

  const front = document.createElementNS(SVG_NS, 'rect');
  front.setAttribute('class', 'mr-copy-front');
  front.setAttribute('x', '2.5');
  front.setAttribute('y', '5');
  front.setAttribute('width', '8');
  front.setAttribute('height', '9');
  front.setAttribute('rx', '1.5');

  svg.append(back, front);
  return svg;
}

export function renderCopySymbol(button, copyState) {
  if (!button) {
    return;
  }

  button.replaceChildren();
  const symbol = STATE_SYMBOLS[copyState];
  if (symbol) {
    const span = document.createElement('span');
    span.className = 'mr-copy-symbol';
    span.setAttribute('aria-hidden', 'true');
    span.textContent = symbol;
    button.append(span);
    return;
  }

  button.append(buildCopyIcon());
}
