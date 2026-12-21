// Unity: ViewManager's Cancel key clicks the view's back button (NavigationBackButton) wherever the focus is.
// The key is left alone while something else uses it: a dialog, an open menu (account, SIP card), a hexagon being
// placed, a hexagon's description on screen, a first-use hint (ONB-1: hints.js closes it), or a text field. The card drawer is not a menu: Escape goes back with it open, as in Unity.
let listener = null;

export function watch(page) {
    unwatch();
    listener = e => {
        if (e.key !== 'Escape' || e.defaultPrevented) return;
        if (document.querySelector('[aria-modal="true"], .menu, .placing, .hint[data-open="true"]')) return;
        // A hexagon's description on screen: this Escape hides it (InstanceTile), the next one goes back.
        if ([...document.querySelectorAll('.grid .description')].some(d => getComputedStyle(d).visibility === 'visible')) return;
        if (e.target instanceof Element && e.target.closest('input, textarea, select, [contenteditable="true"]')) return;
        page.invokeMethodAsync('Back');
    };
    // Capture: decided before the key closes anything, so one press never does two things.
    window.addEventListener('keydown', listener, true);
}

export function unwatch() {
    if (listener) window.removeEventListener('keydown', listener, true);
    listener = null;
}
