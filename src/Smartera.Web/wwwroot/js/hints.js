// ONB-1: keeps a hint's callout next to its target. The callout is fixed on the page and follows resizing, scrolling
// and the target moving. Escape closes the hint shown (escape.js then leaves the key alone). It hides while a dialog is open (the privacy notice and the welcome pages come first) or
// while the target is not on the page; a target still missing after 3 s is reported, so the page shows its next hint.
const gap = 12;
let timer = null;

export function track(callout, selector, side, page) {
    untrack();
    const started = Date.now();
    let reported = false;
    const update = () => {
        const target = document.querySelector(selector);
        const modal = document.querySelector('[aria-modal="true"]');
        if (!target || modal) {
            callout.dataset.open = 'false';
            if (!target && !reported && Date.now() - started > 3000) {
                reported = true;
                page.invokeMethodAsync('Missing');
            }
            return;
        }
        const t = target.getBoundingClientRect();
        const c = callout.getBoundingClientRect();
        let left, top;
        if (side === 'left') { left = t.left - c.width - gap; top = t.top + t.height / 2 - c.height / 2; }
        else if (side === 'bottom') { left = t.left + t.width / 2 - c.width / 2; top = t.bottom + gap; }
        else if (side === 'top') { left = t.left + t.width / 2 - c.width / 2; top = t.top - c.height - gap; }
        else { left = t.right + gap; top = t.top + t.height / 2 - c.height / 2; }
        left = Math.max(8, Math.min(left, window.innerWidth - c.width - 8));
        top = Math.max(8, Math.min(top, window.innerHeight - c.height - 8));
        callout.style.left = `${left}px`;
        callout.style.top = `${top}px`;
        callout.dataset.open = 'true';
    };
    const key = e => {
        if (e.key !== 'Escape' || e.defaultPrevented || callout.dataset.open !== 'true') return;
        if (document.querySelector('[aria-modal="true"], .menu')) return;
        page.invokeMethodAsync('Close');
    };
    update();
    window.addEventListener('resize', update);
    window.addEventListener('scroll', update, true);
    window.addEventListener('keydown', key, true);
    timer = { interval: setInterval(update, 200), update, key };
}

export function untrack() {
    if (!timer) return;
    clearInterval(timer.interval);
    window.removeEventListener('resize', timer.update);
    window.removeEventListener('scroll', timer.update, true);
    window.removeEventListener('keydown', timer.key, true);
    timer = null;
}
