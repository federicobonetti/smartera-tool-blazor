// MOB-1: the phone layout is for narrow touch screens. Tablets and narrow desktop windows keep the hexagon grids.
// Reports the current answer and every change (rotating the phone, resizing).
const phone = '(max-width: 700px) and (pointer: coarse)';
let query = null;
let listener = null;

export function watch(state) {
    unwatch();
    query = window.matchMedia(phone);
    listener = () => state.invokeMethodAsync('SetPhone', query.matches);
    query.addEventListener('change', listener);
    return query.matches;
}

export function unwatch() {
    if (query && listener) query.removeEventListener('change', listener);
    query = null;
    listener = null;
}
