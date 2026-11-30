// Grid editor and replay of search traces recorded in C#. Several panels can share the same grid,
// each replaying a different algorithm at the same pace.
import { ramp, fitCanvas, layoutPanels, toInt32, formatNumber, roundRect, bindKeys } from "./common.js";
export { setFocus } from "./common.js";

const EMPTY = 0, WALL = 1, MUD = 2;
const MUD_COST = 5; // Grid.MudCost in AlgorithmVisualizer.Core
const OP_OPEN = 0, OP_CLOSE = 1, OP_PATH = 2, OP_WALL = 3, OP_CLEAR = 4, OP_MUD = 5, OP_FILL = 6;
const S_NONE = 0, S_OPEN = 1, S_CLOSED = 2, S_PATH = 3;
const MEDALS = ["#f5c451", "#c9d1e0", "#d58b55"];

export function create(canvas, dotnet, width, height, start, target) {
    return new GridStage(canvas, dotnet, width, height, start, target);
}

class GridStage {
    constructor(canvas, dotnet, width, height, start, target) {
        this.canvas = canvas;
        this.dotnet = dotnet;
        this.w = width;
        this.h = height;
        this.cells = new Uint8Array(width * height);
        this.start = start;
        this.target = target;
        this.panels = [];
        this.rects = [];
        this.speed = 400;
        this.brush = "wall";
        this.playing = false;
        this.finished = 0;
        this.maze = null;
        this.drag = null;
        this.dirty = true;
        this.last = performance.now();
        this.size = { w: 0, h: 0 };
        const fit = fitCanvas(canvas, (w, h) => {
            this.size = { w, h };
            this.rects = layoutPanels(this.panels.length, w, h);
            this.dirty = true;
        });
        this.ctx = fit.ctx;
        this.disposeFit = fit.dispose;
        this.unbindKeys = bindKeys(dotnet);
        this.bindPointer();
        this.frame = requestAnimationFrame((t) => this.tick(t));
    }

    // ---------- state from .NET ----------

    setPanels(list) {
        this.panels = list.map((p) => this.newPanel(p.name, p.color));
        this.rects = layoutPanels(this.panels.length, this.size.w, this.size.h);
        this.playing = false;
        this.finished = 0;
        this.dirty = true;
    }

    newPanel(name, color) {
        return {
            name,
            color,
            steps: new Int32Array(0),
            state: new Uint8Array(this.w * this.h),
            order: new Float32Array(this.w * this.h),
            pos: 0,
            acc: 0,
            closes: 1,
            visited: 0,
            path: [],
            rank: 0,
            found: true,
        };
    }

    setRun(index, stepBytes, found) {
        const p = this.panels[index];
        p.steps = toInt32(stepBytes);
        p.closes = 0;
        for (let i = 0; i < p.steps.length; i += 2) if (p.steps[i] === OP_CLOSE) p.closes++;
        p.found = found;
        this.clearPanel(p);
    }

    clearPanel(p) {
        p.state.fill(S_NONE);
        p.pos = 0;
        p.acc = 0;
        p.visited = 0;
        p.path = [];
        p.cost = 0;
        p.rank = 0;
    }

    getCells() {
        return this.cells;
    }

    getEndpoints() {
        return [this.start, this.target];
    }

    setSpeed(stepsPerSecond) {
        this.speed = stepsPerSecond;
    }

    setBrush(brush) {
        this.brush = brush;
    }

    play() {
        this.last = performance.now();
        this.playing = true;
    }

    pause() {
        this.playing = false;
    }

    /** Removes search overlays but keeps the traces, so the same run can be replayed. */
    reset() {
        this.playing = false;
        this.finished = 0;
        this.panels.forEach((p) => this.clearPanel(p));
        this.dirty = true;
    }

    /** Removes overlays and traces: the grid changed, so old results no longer apply. */
    invalidate() {
        this.reset();
        this.panels.forEach((p) => (p.steps = new Int32Array(0)));
    }

    finishAll() {
        const now = performance.now();
        const pending = this.panels
            .map((p, i) => ({ p, i }))
            .filter(({ p }) => p.pos < p.steps.length)
            .sort((a, b) => (a.p.steps.length - a.p.pos) - (b.p.steps.length - b.p.pos));
        for (const { p, i } of pending) this.advance(p, i, Infinity, now);
        this.dirty = true;
    }

    clearBoard(keepWalls) {
        for (let i = 0; i < this.cells.length; i++) {
            if (!keepWalls || this.cells[i] === MUD) this.cells[i] = EMPTY;
        }
        this.edited();
    }

    playMaze(stepBytes, start, target) {
        this.invalidate();
        this.start = start;
        this.target = target;
        const steps = toInt32(stepBytes);
        // Aim for about two seconds regardless of grid size.
        this.maze = { steps, pos: 0, rate: Math.max(1, Math.ceil(steps.length / 2 / 120)) };
    }

    // ---------- animation ----------

    advance(p, index, count, now) {
        const s = p.steps;
        while (count-- > 0 && p.pos < s.length) {
            const op = s[p.pos], cell = s[p.pos + 1];
            p.pos += 2;
            if (op === OP_OPEN) {
                if (p.state[cell] === S_NONE) p.state[cell] = S_OPEN;
            } else if (op === OP_CLOSE) {
                p.state[cell] = S_CLOSED;
                p.order[cell] = p.visited++ / Math.max(1, p.closes - 1);
            } else if (op === OP_PATH) {
                p.state[cell] = S_PATH;
                // The start cell is free; every later cell costs what it takes to enter it.
                if (p.path.length) p.cost += this.cells[cell] === MUD ? MUD_COST : 1;
                p.path.push(cell);
            }
        }
        if (p.pos >= s.length && s.length && !p.rank) {
            p.rank = ++this.finished;
            this.dotnet.invokeMethodAsync("OnPanelFinished", index, p.rank);
            if (this.panels.every((q) => q.rank || !q.steps.length)) {
                this.playing = false;
                this.dotnet.invokeMethodAsync("OnRunFinished");
            }
        }
    }

    stepMaze() {
        const m = this.maze;
        for (let k = 0; k < m.rate && m.pos < m.steps.length; k++) {
            const op = m.steps[m.pos], cell = m.steps[m.pos + 1];
            m.pos += 2;
            if (op === OP_FILL) this.cells.fill(WALL);
            else if (op === OP_WALL) this.cells[cell] = WALL;
            else if (op === OP_MUD) this.cells[cell] = MUD;
            else if (op === OP_CLEAR) this.cells[cell] = EMPTY;
        }
        if (m.pos >= m.steps.length) {
            this.maze = null;
            this.dotnet.invokeMethodAsync("OnMazeDone");
        }
    }

    tick(now) {
        const dt = Math.min(0.05, (now - this.last) / 1000);
        this.last = now;
        let active = this.dirty;
        if (this.maze) {
            this.stepMaze();
            active = true;
        } else if (this.playing) {
            this.panels.forEach((p, i) => {
                if (p.rank || !p.steps.length) return;
                p.acc += this.speed * dt;
                const k = Math.floor(p.acc);
                p.acc -= k;
                if (k > 0) this.advance(p, i, k, now);
            });
            active = true;
        }
        if (active) {
            this.draw();
            this.dirty = false;
        }
        this.frame = requestAnimationFrame((t) => this.tick(t));
    }

    // ---------- drawing ----------

    geometry(r) {
        const headerH = this.panels.length > 1 ? (r.h < 200 ? 26 : 32) : 0;
        const pad = this.panels.length > 1 ? 10 : 0;
        const aw = r.w - pad * 2;
        const ah = r.h - headerH - pad * 2;
        const cs = Math.min(aw / this.w, ah / this.h);
        const gw = cs * this.w, gh = cs * this.h;
        return { headerH, cs, gx: r.x + pad + (aw - gw) / 2, gy: r.y + headerH + pad + (ah - gh) / 2, gw, gh };
    }

    draw() {
        const { ctx } = this;
        ctx.clearRect(0, 0, this.size.w, this.size.h);
        this.panels.forEach((p, i) => this.rects[i] && this.drawPanel(p, this.rects[i]));
    }

    drawPanel(p, r) {
        const { ctx } = this;
        const multi = this.panels.length > 1;
        const g = this.geometry(r);
        if (multi) {
            ctx.fillStyle = "#0d1016";
            roundRect(ctx, r.x, r.y, r.w, r.h, 10);
            ctx.fill();
            ctx.strokeStyle = p.rank === 1 ? "rgba(245,196,81,.55)" : "#1d2230";
            ctx.lineWidth = 1;
            ctx.stroke();
            this.drawHeader(p, r, g.headerH);
        }

        const { cs, gx, gy, gw, gh } = g;
        ctx.fillStyle = "#0a0d13";
        ctx.fillRect(gx, gy, gw, gh);
        const inset = cs > 9 ? 1 : 0;
        for (let y = 0; y < this.h; y++) {
            for (let x = 0; x < this.w; x++) {
                const i = y * this.w + x;
                const c = this.cells[i];
                const s = p.state[i];
                let fill = null;
                if (c === WALL) fill = "#3a4258";
                else if (s === S_PATH) fill = "#ffd166";
                else if (s === S_CLOSED) fill = ramp(p.order[i], c === MUD ? 0.55 : 0.9);
                else if (s === S_OPEN) fill = "rgba(124,156,255,.35)";
                else if (c === MUD) fill = "#4a3a22";
                else if (inset) fill = "#141924";
                if (fill) {
                    ctx.fillStyle = fill;
                    ctx.fillRect(gx + x * cs + inset / 2, gy + y * cs + inset / 2, cs - inset, cs - inset);
                }
                if (c === MUD && s !== S_NONE && s !== S_PATH && cs > 6) {
                    ctx.fillStyle = "rgba(74,58,34,.75)";
                    ctx.fillRect(gx + x * cs + cs * 0.3, gy + y * cs + cs * 0.3, cs * 0.4, cs * 0.4);
                }
            }
        }

        if (p.path.length > 1) {
            ctx.strokeStyle = "#fff3c4";
            ctx.lineWidth = Math.max(1.5, cs * 0.22);
            ctx.lineJoin = ctx.lineCap = "round";
            ctx.beginPath();
            p.path.forEach((cell, k) => {
                const px = gx + (cell % this.w + 0.5) * cs, py = gy + (Math.floor(cell / this.w) + 0.5) * cs;
                k ? ctx.lineTo(px, py) : ctx.moveTo(px, py);
            });
            ctx.stroke();
        }

        this.drawEndpoint(this.start, g, "#3ddc97", false);
        this.drawEndpoint(this.target, g, "#ff6b81", true);

        if (p.rank && !p.found) {
            ctx.fillStyle = "rgba(11,13,18,.72)";
            ctx.fillRect(gx, gy, gw, gh);
            ctx.fillStyle = "#ff6b81";
            ctx.font = "600 15px Inter, sans-serif";
            ctx.textAlign = "center";
            ctx.fillText("No path: the target is walled off", gx + gw / 2, gy + gh / 2);
            ctx.textAlign = "left";
        }
    }

    drawEndpoint(cell, g, color, ring) {
        const { ctx } = this;
        const cx = g.gx + (cell % this.w + 0.5) * g.cs;
        const cy = g.gy + (Math.floor(cell / this.w) + 0.5) * g.cs;
        const rad = Math.max(3, g.cs * 0.62);
        ctx.fillStyle = color;
        ctx.beginPath();
        ctx.arc(cx, cy, rad, 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = "#0b0d12";
        ctx.beginPath();
        if (ring) ctx.arc(cx, cy, rad * 0.45, 0, Math.PI * 2);
        else {
            ctx.moveTo(cx - rad * 0.3, cy - rad * 0.45);
            ctx.lineTo(cx + rad * 0.5, cy);
            ctx.lineTo(cx - rad * 0.3, cy + rad * 0.45);
            ctx.closePath();
        }
        ctx.fill();
    }

    drawHeader(p, r, headerH) {
        const { ctx } = this;
        const compact = headerH < 30;
        const cy = r.y + headerH / 2 + 4;
        let x = r.x + 12;
        if (p.rank) {
            ctx.fillStyle = MEDALS[p.rank - 1] ?? "#2a3040";
            ctx.beginPath();
            ctx.arc(x + 9, cy, 9, 0, Math.PI * 2);
            ctx.fill();
            ctx.fillStyle = p.rank <= 3 ? "#14161c" : "#c4c9d6";
            ctx.font = "700 11px Inter, sans-serif";
            ctx.textAlign = "center";
            ctx.fillText(String(p.rank), x + 9, cy + 4);
            ctx.textAlign = "left";
            x += 26;
        } else {
            ctx.fillStyle = p.color;
            ctx.beginPath();
            ctx.arc(x + 4, cy, 4, 0, Math.PI * 2);
            ctx.fill();
            x += 16;
        }
        ctx.fillStyle = "#e8eaf0";
        ctx.font = `600 ${compact ? 12.5 : 14}px Inter, sans-serif`;
        ctx.fillText(p.name, x, cy + 5);
        const room = r.x + r.w - 12 - (x + ctx.measureText(p.name).width + 16);
        ctx.font = `500 ${compact ? 11 : 12}px "JetBrains Mono", monospace`;
        ctx.fillStyle = "#8b92a5";
        ctx.textAlign = "right";
        const visited = `${formatNumber(p.visited)} visited`;
        const stats = p.path.length
            ? [`${visited} · path ${p.path.length} · cost ${formatNumber(p.cost)}`,
               `${visited} · cost ${formatNumber(p.cost)}`,
               `cost ${formatNumber(p.cost)}`]
            : [visited];
        const label = stats.find((s) => ctx.measureText(s).width <= room) ?? stats[stats.length - 1];
        ctx.fillText(label, r.x + r.w - 12, cy + 4);
        ctx.textAlign = "left";
    }

    // ---------- editing ----------

    cellAt(clientX, clientY) {
        const b = this.canvas.getBoundingClientRect();
        const x = clientX - b.left, y = clientY - b.top;
        for (const r of this.rects) {
            if (x < r.x || y < r.y || x > r.x + r.w || y > r.y + r.h) continue;
            const g = this.geometry(r);
            const cx = Math.floor((x - g.gx) / g.cs), cy = Math.floor((y - g.gy) / g.cs);
            if (cx >= 0 && cy >= 0 && cx < this.w && cy < this.h) return cy * this.w + cx;
        }
        return -1;
    }

    bindPointer() {
        const c = this.canvas;
        this.onDown = (e) => {
            if (this.maze) return;
            const cell = this.cellAt(e.clientX, e.clientY);
            if (cell < 0) return;
            c.setPointerCapture(e.pointerId);
            if (cell === this.start) this.drag = { kind: "start" };
            else if (cell === this.target) this.drag = { kind: "target" };
            else {
                const want = this.brush === "erase" ? EMPTY : this.brush === "mud" ? MUD : WALL;
                // Dragging over the same material erases it, like a toggle brush.
                const value = this.cells[cell] === want ? EMPTY : want;
                this.drag = { kind: "paint", value };
                this.paint(cell, value);
            }
            this.edited();
        };
        this.onMove = (e) => {
            if (!this.drag) {
                const cell = this.cellAt(e.clientX, e.clientY);
                c.style.cursor = cell === this.start || cell === this.target ? "grab" : cell >= 0 ? "crosshair" : "default";
                return;
            }
            const cell = this.cellAt(e.clientX, e.clientY);
            if (cell < 0) return;
            if (this.drag.kind === "paint") {
                if (this.paint(cell, this.drag.value)) this.edited();
            } else if (this.cells[cell] !== WALL && cell !== this.start && cell !== this.target) {
                this[this.drag.kind] = cell;
                this.edited();
            }
        };
        this.onUp = () => (this.drag = null);
        c.addEventListener("pointerdown", this.onDown);
        c.addEventListener("pointermove", this.onMove);
        c.addEventListener("pointerup", this.onUp);
        c.addEventListener("pointercancel", this.onUp);
    }

    paint(cell, value) {
        if (cell === this.start || cell === this.target || this.cells[cell] === value) return false;
        this.cells[cell] = value;
        return true;
    }

    edited() {
        const hadResults = this.panels.some((p) => p.steps.length);
        this.invalidate();
        if (hadResults) this.dotnet.invokeMethodAsync("OnGridEdited");
    }

    dispose() {
        cancelAnimationFrame(this.frame);
        this.disposeFit();
        this.unbindKeys();
        this.canvas.removeEventListener("pointerdown", this.onDown);
        this.canvas.removeEventListener("pointermove", this.onMove);
        this.canvas.removeEventListener("pointerup", this.onUp);
        this.canvas.removeEventListener("pointercancel", this.onUp);
    }
}
