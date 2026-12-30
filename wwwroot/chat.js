window.chatStore = {
  get: (key) => localStorage.getItem(key),
  set: (key, value) => localStorage.setItem(key, value),
  remove: (key) => localStorage.removeItem(key)
};

window.chatUi = {
  scrollToBottom: (el, force) => {
    if (!el) return;
    const near = (el.scrollHeight - el.scrollTop - el.clientHeight) < 140;
    if (force || near) el.scrollTop = el.scrollHeight;
  },
  isNearBottom: (el) => {
    if (!el) return true;
    return (el.scrollHeight - el.scrollTop - el.clientHeight) < 140;
  },
  autoResize: (el) => {
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = Math.min(el.scrollHeight, 220) + 'px';
  },
  focus: (el) => { try { el?.focus(); } catch { } },
  copyText: async (text) => {
    try {
      await navigator.clipboard.writeText(text ?? '');
      return true;
    } catch {
      try {
        const t = document.createElement('textarea');
        t.value = text ?? '';
        t.style.position = 'fixed';
        t.style.opacity = '0';
        document.body.appendChild(t);
        t.select();
        document.execCommand('copy');
        t.remove();
        return true;
      } catch {
        return false;
      }
    }
  },
  bindCodeCopy: (root) => {
    if (!root || root.__codeCopyBound) return;
    root.__codeCopyBound = true;
    root.addEventListener('click', async (e) => {
      const btn = e.target.closest('.code-copy-btn');
      if (!btn) return;
      const block = btn.closest('.code-block');
      const code = block ? block.querySelector('pre code') : null;
      const text = code ? code.innerText : (btn.getAttribute('data-copy') ?? '');
      try {
        await navigator.clipboard.writeText(text);
        const old = btn.textContent;
        btn.textContent = 'Copied';
        setTimeout(() => { btn.textContent = old; }, 1200);
      } catch { }
    });
  }
};
