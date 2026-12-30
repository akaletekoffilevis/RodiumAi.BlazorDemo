window.chatStore = {
  get: (key) => localStorage.getItem(key),
  set: (key, value) => localStorage.setItem(key, value),
  remove: (key) => localStorage.removeItem(key)
};

window.chatUi = {
  applyTheme: (theme) => {
    if (theme === 'dark') document.documentElement.dataset.theme = 'dark';
    else delete document.documentElement.dataset.theme;
  },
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
  saveFocus: () => { window.__rodiumLastFocus = document.activeElement; },
  restoreFocus: () => {
    try { window.__rodiumLastFocus?.focus?.(); } catch { }
    window.__rodiumLastFocus = null;
  },
  focusFirst: (root) => {
    if (!root) return;
    const el = root.querySelector('input:not([disabled]), select:not([disabled]), textarea:not([disabled]), button:not([disabled])');
    try { (el || root).focus(); } catch { }
  },
  handleModalKey: (root, key, shiftKey) => {
    if (!root) return '';
    if (key === 'Escape') return 'escape';
    if (key === 'Tab') {
      const focusables = Array.from(root.querySelectorAll(
        'button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
      )).filter(x => x.offsetParent !== null);
      if (focusables.length === 0) return '';
      const first = focusables[0];
      const last = focusables[focusables.length - 1];
      if (shiftKey && document.activeElement === first) { last.focus(); return 'trap'; }
      if (!shiftKey && document.activeElement === last) { first.focus(); return 'trap'; }
    }
    return '';
  },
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
      const text = code ? code.innerText : '';
      const ok = await window.chatUi.copyText(text);
      if (ok) {
        const old = btn.textContent;
        btn.textContent = 'Copied';
        setTimeout(() => { btn.textContent = old; }, 1200);
      }
    });
  },
  download: (filename, content, mime) => {
    const blob = new Blob([content ?? ''], { type: mime || 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
};
