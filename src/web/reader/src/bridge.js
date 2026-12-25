let handler = () => {};

export function installBridge(onMessage) {
  if (typeof onMessage === 'function') {
    handler = onMessage;
  }

  window.markdownReader = {
    receive(message) {
      try {
        const data = typeof message === 'string' ? JSON.parse(message) : message;
        handler(data);
      } catch (error) {
        console.error('[MarkdownReader] failed to handle host message', error);
      }
    },
  };
}

export function sendToHost(message) {
  const json = JSON.stringify(message);
  if (typeof window.invokeCSharpAction === 'function') {
    window.invokeCSharpAction(json);
    return true;
  }

  console.warn('[MarkdownReader] host bridge is unavailable; dropped message', message && message.type);
  return false;
}
