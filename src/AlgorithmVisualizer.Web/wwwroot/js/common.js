// Shared helpers for the two stages: palette, HiDPI canvas sizing, lane layout and keyboard shortcuts.


const STOPS = [
    [0.0, [72, 118, 255]],
    [0.35, [150, 104, 255]],
    [0.65, [236, 104, 196]],
    [1.0, [255, 176, 102]],
];

/** Colour for t in 0..1 along a blue → violet → pink → amber ramp. */
export function ramp(t, alpha = 1) {
    t = Math.min(1, Math.max(0, t));
    let i = 0;
    while (i < STOPS.length - 2 && t > STOPS[i + 1][0]) i++;
    const [t0, c0] = STOPS[i];
    const [t1, c1] = STOPS[i + 1];
    const k = (t - t0) / (t1 - t0);
    const c = c0.map((v, j) => Math.round(v + (c1[j] - v) * k));
    return alpha === 1 ? `rgb(${c[0]},${c[1]},${c[2]})` : `rgba(${c[0]},${c[1]},${c[2]},${alpha})`;
}

/** Keeps the canvas backing store at device resolution and calls onResize(width, height) in CSS pixels. */
export function fitCanvas(canvas, onResize) {
    const ctx = canvas.getContext("2d");
    const apply = () => {
        const r = canvas.getBoundingClientRect();
        const dpr = window.devicePixelRatio || 1;
        canvas.width = Math.max(1, Math.round(r.width * dpr));
        canvas.height = Math.max(1, Math.round(r.height * dpr));
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        onResize(r.width, r.height);
    };
    const observer = new ResizeObserver(apply);
    observer.observe(canvas);
    apply();
    return { ctx, dispose: () => observer.disconnect() };
}

/** Splits the area into a grid of panels, preferring wide panels on wide screens. */
export function layoutPanels(count, width, height, gap = 10, pad = 12) {
    if (count <= 0) return [];
    let best = null;
    for (let cols = 1; cols <= count; cols++) {
        const rows = Math.ceil(count / cols);
        const w = (width - pad * 2 - gap * (cols - 1)) / cols;
        const h = (height - pad * 2 - gap * (rows - 1)) / rows;
        // Score panels by how close they are to 16:9 and by how much area they use.
        const aspect = w / h;
        const score = Math.min(aspect / 1.9, 1.9 / aspect) * (w * h * count) / (width * height);
        if (!best || score > best.score) best = { cols, rows, w, h, score };
    }
    const rects = [];
    for (let i = 0; i < count; i++) {
        const c = i % best.cols;
        const r = Math.floor(i / best.cols);
        // Centre an incomplete last row.
        const inRow = r === best.rows - 1 ? count - r * best.cols : best.cols;
        const offset = ((best.cols - inRow) * (best.w + gap)) / 2;
        rects.push({ x: pad + offset + c * (best.w + gap), y: pad + r * (best.h + gap), w: best.w, h: best.h });
    }
    return rects;
}

export function toInt32(bytes) {
    const copy = bytes instanceof Uint8Array ? bytes.slice() : new Uint8Array(bytes);
    return new Int32Array(copy.buffer);
}

export function formatNumber(n) {
    return Math.round(n).toLocaleString("en-US");
}

export function roundRect(ctx, x, y, w, h, r) {
    ctx.beginPath();
    ctx.roundRect(x, y, w, h, r);
}

/** Space, R, N, F, S shortcuts, ignored while typing in a form control. */
export function bindKeys(dotnet) {
    const handler = (e) => {
        if (e.target instanceof HTMLInputElement || e.target instanceof HTMLSelectElement || e.ctrlKey || e.metaKey || e.altKey) return;
        const key = e.key === " " ? "Space" : e.key.length === 1 ? e.key.toUpperCase() : e.key;
        if (["Space", "R", "N", "F", "S", "Escape", "ArrowRight"].includes(key)) {
            e.preventDefault();
            dotnet.invokeMethodAsync("OnKey", key);
        }
    };
    window.addEventListener("keydown", handler);
    return () => window.removeEventListener("keydown", handler);
}

/** Presentation mode: hides everything but the stage, handy for screen recordings. */
export function setFocus(on) {
    document.body.classList.toggle("focus", on);
}
