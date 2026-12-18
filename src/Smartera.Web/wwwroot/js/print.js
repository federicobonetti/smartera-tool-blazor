// Prints a self-contained HTML page (SESAM and SIP reports) from a frame, so no window opens (Unity: HTMLFile.Output,
// LibPDFBlob.jslib). Unity REPORT-1: the frame is off-screen but A4-sized, because a 0x0 frame can print blank or
// squeezed in Firefox and Safari; and printing waits for the pictures (the board picture) to load.
export function printHtml(html) {
    const frame = document.createElement('iframe');
    frame.setAttribute('aria-hidden', 'true');
    frame.tabIndex = -1;
    frame.style.cssText = 'position:fixed;top:0;left:-10000px;width:794px;height:1123px;border:0';
    let printed = false;
    let removed = false;
    const remove = () => {
        if (removed) return;
        removed = true;
        setTimeout(() => frame.remove(), 500);
    };
    const print = () => {
        if (printed) return;
        printed = true;
        const win = frame.contentWindow;
        // Registered before print(): in Chrome print() blocks and afterprint fires before it returns.
        win.addEventListener('afterprint', remove, { once: true });
        // A safety net for browsers without afterprint.
        setTimeout(remove, 600000);
        win.focus();
        win.print();
    };
    frame.onload = () => {
        const waiting = [...frame.contentDocument.images].filter(img => !img.complete);
        let left = waiting.length;
        if (left === 0) { print(); return; }
        // A picture that fails still lets the page print.
        const one = () => { if (--left === 0) print(); };
        waiting.forEach(img => { img.addEventListener('load', one, { once: true }); img.addEventListener('error', one, { once: true }); });
        // Unity's fallback: print anyway after 3 seconds.
        setTimeout(print, 3000);
    };
    frame.srcdoc = html;
    document.body.appendChild(frame);
}
