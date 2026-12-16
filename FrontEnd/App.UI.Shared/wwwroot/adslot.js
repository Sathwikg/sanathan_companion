// Keeps the native banner of each <AdSlot> lined up with its placeholder on the page.
//
// The phone draws the ad as a native view laid over the WebView at the placeholder's position in
// the document, so it scrolls with the page by itself and nothing here runs per scroll frame for
// that. What this file reports is what the native side cannot see:
//   - where the placeholder is in the document (it moves when content above it grows or shrinks);
//   - the band between the top bar and the bottom navigation, outside which the ad is clipped;
//   - whether a sheet, dialog, popup or toast covers the placeholder, in which case it is hidden.
// It calls .NET only when one of those changes.

const watchers = new Map();

function band() {
    const top = document.querySelector('.scm-topbar');
    const nav = document.querySelector('.scm-bottomnav');
    const h = window.innerHeight;
    const bandTop = top ? Math.max(0, Math.min(h, top.getBoundingClientRect().bottom)) : 0;
    const bandBottom = nav ? Math.max(bandTop, Math.min(h, nav.getBoundingClientRect().top)) : h;
    return { bandTop, bandBottom };
}

// True when every sampled point of the placeholder that is on screen hits the placeholder itself.
// Points off screen or outside the band cannot be tested and do not count against it.
function uncovered(el, rect, b) {
    const xs = [0.1, 0.5, 0.9].map(f => rect.left + rect.width * f);
    const ys = [0.15, 0.5, 0.85].map(f => rect.top + rect.height * f);
    const w = window.innerWidth;
    for (const y of ys) {
        if (y < b.bandTop || y > b.bandBottom) continue;
        for (const x of xs) {
            if (x < 0 || x > w) continue;
            const hit = document.elementFromPoint(x, y);
            if (hit && hit !== el && !el.contains(hit)) return false;
        }
    }
    return true;
}

function measure(id) {
    const w = watchers.get(id);
    if (!w) return;
    w.frame = 0;

    const el = w.el;
    const rect = el.getBoundingClientRect();
    const b = band();
    const shown = el.isConnected && rect.width > 0 && rect.height > 0
        && document.visibilityState === 'visible';

    const frame = {
        left: Math.round(rect.left + window.scrollX),
        top: Math.round(rect.top + window.scrollY),
        width: Math.round(rect.width),
        height: Math.round(rect.height),
        bandTop: Math.round(b.bandTop),
        bandBottom: Math.round(b.bandBottom),
        viewportWidth: Math.round(window.innerWidth),
        visible: shown && uncovered(el, rect, b)
    };

    const key = JSON.stringify(frame);
    if (key === w.last) return;
    w.last = key;
    w.dotnet.invokeMethodAsync('OnFrame', frame).catch(() => { });
}

function schedule(id) {
    const w = watchers.get(id);
    if (!w || w.frame) return;
    w.frame = requestAnimationFrame(() => measure(id));
}

export function watch(id, el, dotnet) {
    unwatch(id);
    if (!el) return;

    const kick = () => schedule(id);
    const w = { el, dotnet, kick, last: null, frame: 0 };

    w.resize = new ResizeObserver(kick);
    w.resize.observe(el);
    w.resize.observe(document.body);

    // Sheets and dialogs open by being added to the page or by a class change; this is how the
    // banner learns it has been covered without polling.
    w.mutations = new MutationObserver(kick);
    w.mutations.observe(document.body, {
        childList: true, subtree: true, attributes: true,
        attributeFilter: ['class', 'style', 'open', 'hidden']
    });

    w.listeners = [
        [window, 'scroll'], [window, 'resize'], [document, 'visibilitychange'],
        [document, 'transitionend'], [document, 'animationend']
    ];
    for (const [target, type] of w.listeners) target.addEventListener(type, kick, { passive: true, capture: true });

    // A slow safety net for anything the observers miss (a transform animated by script, say).
    w.timer = setInterval(kick, 1500);

    watchers.set(id, w);
    measure(id);
}

export function unwatch(id) {
    const w = watchers.get(id);
    if (!w) return;
    watchers.delete(id);
    if (w.frame) cancelAnimationFrame(w.frame);
    clearInterval(w.timer);
    w.resize.disconnect();
    w.mutations.disconnect();
    for (const [target, type] of w.listeners) target.removeEventListener(type, w.kick, { capture: true });
}
