// Focus handling for Shared/Dialog.razor: keeps Tab inside the open dialog and gives the focus back afterwards.
const focusable = 'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';
const opened = new Map();
let next = 1;

// Returns a handle for close(): the dialog's element may already be gone from the page when it closes.
export function open(box) {
    const previous = document.activeElement;
    const trap = e => {
        if (e.key !== 'Tab') return;
        const items = [...box.querySelectorAll(focusable)].filter(el => el.getClientRects().length > 0);
        if (items.length === 0) { e.preventDefault(); box.focus(); return; }
        const first = items[0], last = items[items.length - 1];
        if (e.shiftKey && (document.activeElement === first || document.activeElement === box)) { e.preventDefault(); last.focus(); }
        else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
    };
    box.addEventListener('keydown', trap);
    const handle = next++;
    opened.set(handle, { box, previous, trap });
    (box.querySelector('[data-autofocus]') ?? box.querySelector(focusable) ?? box).focus();
    return handle;
}

export function close(handle) {
    const state = opened.get(handle);
    if (!state) return;
    opened.delete(handle);
    state.box.removeEventListener('keydown', state.trap);
    if (state.previous instanceof HTMLElement && state.previous.isConnected) state.previous.focus();
}
