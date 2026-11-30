// Replays sort traces recorded in C#. Every lane advances the same number of steps per second,
// so the race is decided by how many comparisons and writes each algorithm needs.
import { ramp, fitCanvas, layoutPanels, toInt32, formatNumber, roundRect, bindKeys } from "./common.js";
export { setFocus } from "./common.js";
import * as audio from "./audio.js";

const OP_COMPARE = 0, OP_SWAP = 1, OP_WRITE = 2;
const MEDALS = ["#f5c451", "#c9d1e0", "#d58b55"];
const SWEEP_SECONDS = 0.9;

export function create(canvas, dotnet) {
    return new SortStage(canvas, dotnet);
}

class SortStage {
    constructor(canvas, dotnet) {
        this.canvas = canvas;
        this.dotnet = dotnet;
        this.lanes = [];
        this.rects = [];
        this.speed = 600;
        this.view = "bars";
        this.sound = false;
        this.playing = false;
        this.finished = 0;
        this.dirty = true;
        this.last = performance.now();
        this.size = { w: 0, h: 0 };
        const fit = fitCanvas(canvas, (w, h) => {
            this.size = { w, h };
            this.rects = layoutPanels(this.lanes.length, w, h);
            this.dirty = true;
        });
        this.ctx = fit.ctx;
        this.disposeFit = fit.dispose;
        this.unbindKeys = bindKeys(dotnet);
        this.frame = requestAnimationFrame((t) => this.tick(t));
    }

    load(count) {
        this.lanes = new Array(count);
        this.rects = layoutPanels(count, this.size.w, this.size.h);
        this.playing = false;
        this.dirty = true;
    }

    setLane(index, name, color, input, stepBytes) {
        this.lanes[index] = {
            name,
            color,
            input: Int32Array.from(input),
            steps: toInt32(stepBytes),
            max: Math.max(...input),
        };
        this.resetLane(this.lanes[index]);
    }

    resetLane(lane) {
        lane.values = Int32Array.from(lane.input);
        lane.pos = 0;
        lane.acc = 0;
        lane.comparisons = 0;
        lane.writes = 0;
        lane.hiA = lane.hiB = -1;
        lane.hiOp = -1;
        lane.rank = 0;
        lane.doneAt = 0;
    }

    reset() {
        this.playing = false;
        this.finished = 0;
        this.lanes.forEach((l) => l && this.resetLane(l));
        this.dirty = true;
    }

    play() {
        if (this.sound) audio.unlock();
        this.last = performance.now();
        this.playing = true;
    }

    pause() {
        this.playing = false;
    }

    setSpeed(stepsPerSecond) {
        this.speed = stepsPerSecond;
    }

    setView(view) {
        this.view = view;
        this.dirty = true;
    }

    setSound(on) {
        this.sound = on;
        if (on) audio.unlock();
    }

    /** One step on every unfinished lane, for stepping through while paused. */
    stepOnce() {
        const now = performance.now();
        this.lanes.forEach((lane, i) => lane && this.advance(lane, i, 1, now));
        this.dirty = true;
    }

    /** Jumps every lane to its end, keeping the finishing order by remaining steps. */
    finishAll() {
        const now = performance.now();
        const pending = this.lanes
            .map((lane, i) => ({ lane, i }))
            .filter(({ lane }) => lane && lane.pos < lane.steps.length)
            .sort((a, b) => (a.lane.steps.length - a.lane.pos) - (b.lane.steps.length - b.lane.pos));
        for (const { lane, i } of pending) this.advance(lane, i, Infinity, now);
        this.dirty = true;
    }

    advance(lane, index, count, now) {
        const s = lane.steps;
        let touched = -1;
        while (count-- > 0 && lane.pos < s.length) {
            const op = s[lane.pos], a = s[lane.pos + 1], b = s[lane.pos + 2];
            lane.pos += 3;
            if (op === OP_COMPARE) {
                lane.comparisons++;
            } else if (op === OP_SWAP) {
                const t = lane.values[a];
                lane.values[a] = lane.values[b];
                lane.values[b] = t;
                lane.writes += 2;
            } else {
                lane.values[a] = b;
                lane.writes++;
                lane.hiB = -1;
            }
            lane.hiOp = op;
            lane.hiA = a;
            lane.hiB = op === OP_WRITE ? -1 : b;
            touched = a;
        }
        if (touched >= 0 && this.sound && count !== Infinity) {
            audio.tone(lane.values[touched] / lane.max, 1 / Math.sqrt(this.lanes.length));
        }
        if (lane.pos >= s.length && !lane.rank) {
            lane.rank = ++this.finished;
            lane.doneAt = now;
            lane.hiA = lane.hiB = -1;
            this.dotnet.invokeMethodAsync("OnLaneFinished", index, lane.rank);
            if (this.finished === this.lanes.length) {
                this.playing = false;
                this.dotnet.invokeMethodAsync("OnRaceFinished");
            }
        }
    }

    tick(now) {
        const dt = Math.min(0.05, (now - this.last) / 1000);
        this.last = now;
        audio.newFrame(6);
        if (this.playing) {
            this.lanes.forEach((lane, i) => {
                if (!lane || lane.rank) return;
                lane.acc += this.speed * dt;
                const k = Math.floor(lane.acc);
                lane.acc -= k;
                if (k > 0) this.advance(lane, i, k, now);
            });
        }
        const sweeping = this.lanes.some((l) => l && l.rank && now - l.doneAt < SWEEP_SECONDS * 1000 + 50);
        if (this.playing || sweeping || this.dirty) {
            this.draw(now);
            this.dirty = false;
        }
        this.frame = requestAnimationFrame((t) => this.tick(t));
    }

    draw(now) {
        const { ctx } = this;
        const { w, h } = this.size;
        ctx.clearRect(0, 0, w, h);
        if (!this.lanes.length) {
            ctx.fillStyle = "#5c6377";
            ctx.font = "500 15px Inter, sans-serif";
            ctx.textAlign = "center";
            ctx.fillText("Pick at least one algorithm above", w / 2, h / 2);
            ctx.textAlign = "left";
            return;
        }
        this.lanes.forEach((lane, i) => lane && this.rects[i] && this.drawLane(lane, this.rects[i], now));
    }

    drawLane(lane, r, now) {
        const { ctx } = this;
        const n = lane.values.length;
        const compact = r.h < 170;
        const headerH = compact ? 26 : 34;

        ctx.fillStyle = "#0d1016";
        roundRect(ctx, r.x, r.y, r.w, r.h, 10);
        ctx.fill();
        ctx.lineWidth = 1;
        ctx.strokeStyle = lane.rank === 1 ? "rgba(245,196,81,.55)" : "#1d2230";
        ctx.stroke();

        // Header: name, counters, medal.
        const pad = 12;
        let x = r.x + pad;
        const cy = r.y + headerH / 2 + 2;
        if (lane.rank) {
            const medal = MEDALS[lane.rank - 1] ?? "#2a3040";
            ctx.fillStyle = medal;
            ctx.beginPath();
            ctx.arc(x + 9, cy, 9, 0, Math.PI * 2);
            ctx.fill();
            ctx.fillStyle = lane.rank <= 3 ? "#14161c" : "#c4c9d6";
            ctx.font = "700 11px Inter, sans-serif";
            ctx.textAlign = "center";
            ctx.fillText(String(lane.rank), x + 9, cy + 4);
            ctx.textAlign = "left";
            x += 26;
        } else {
            ctx.fillStyle = lane.color;
            ctx.beginPath();
            ctx.arc(x + 4, cy, 4, 0, Math.PI * 2);
            ctx.fill();
            x += 16;
        }
        ctx.fillStyle = "#e8eaf0";
        ctx.font = `600 ${compact ? 12.5 : 14}px Inter, sans-serif`;
        ctx.fillText(lane.name, x, cy + 5);

        ctx.font = `500 ${compact ? 11 : 12}px "JetBrains Mono", monospace`;
        ctx.textAlign = "right";
        ctx.fillStyle = "#8b92a5";
        const stats = r.w > 330
            ? `${formatNumber(lane.comparisons)} cmp · ${formatNumber(lane.writes)} writes`
            : `${formatNumber(lane.comparisons + lane.writes)} ops`;
        ctx.fillText(stats, r.x + r.w - pad, cy + 4);
        ctx.textAlign = "left";

        // Progress through the trace.
        const progress = lane.steps.length ? lane.pos / lane.steps.length : 1;
        ctx.fillStyle = "#1a1f2b";
        ctx.fillRect(r.x + pad, r.y + headerH + 2, r.w - pad * 2, 2);
        ctx.fillStyle = lane.color;
        ctx.fillRect(r.x + pad, r.y + headerH + 2, (r.w - pad * 2) * progress, 2);

        const plot = { x: r.x + pad, y: r.y + headerH + 12, w: r.w - pad * 2, h: r.h - headerH - 12 - pad };
        const sweep = lane.rank ? Math.min(1, (now - lane.doneAt) / (SWEEP_SECONDS * 1000)) : -1;
        if (sweep >= 0 && sweep < 1 && this.sound && lane.rank === 1) {
            audio.tone(sweep, 0.6, 0.05);
        }

        if (this.view === "circle") this.drawCircle(lane, plot, sweep);
        else this.drawBars(lane, plot, sweep, this.view === "dots");
    }

    colorFor(lane, i, sweep) {
        const n = lane.values.length;
        if (i === lane.hiA || i === lane.hiB) {
            return lane.hiOp === OP_COMPARE ? "#ffffff" : "#ff5c7a";
        }
        if (sweep >= 0 && sweep < 1 && Math.abs(i / n - sweep) < 0.04) return "#ffffff";
        return ramp((lane.values[i] - 1) / Math.max(1, lane.max - 1));
    }

    drawBars(lane, p, sweep, dots) {
        const { ctx } = this;
        const n = lane.values.length;
        const bw = p.w / n;
        const gap = bw > 4 ? 1 : 0;
        for (let i = 0; i < n; i++) {
            const v = lane.values[i] / lane.max;
            const x = p.x + i * bw;
            ctx.fillStyle = this.colorFor(lane, i, sweep);
            if (dots) {
                const rad = Math.max(1.4, Math.min(4, bw * 0.42));
                ctx.beginPath();
                ctx.arc(x + bw / 2, p.y + p.h - v * (p.h - rad * 2) - rad, rad, 0, Math.PI * 2);
                ctx.fill();
            } else {
                const bh = Math.max(1, v * p.h);
                ctx.fillRect(x, p.y + p.h - bh, Math.max(1, bw - gap), bh);
            }
        }
    }

    drawCircle(lane, p, sweep) {
        const { ctx } = this;
        const n = lane.values.length;
        const cx = p.x + p.w / 2;
        const cy = p.y + p.h / 2;
        const outer = Math.min(p.w, p.h) / 2;
        const inner = outer * 0.38;
        const step = (Math.PI * 2) / n;
        for (let i = 0; i < n; i++) {
            const a0 = -Math.PI / 2 + i * step;
            const a1 = a0 + step + 0.004;
            // Distance from its sorted slot pulls the wedge inwards, so disorder is visible as a ragged edge.
            const off = Math.abs(lane.values[i] - 1 - i * ((lane.max - 1) / Math.max(1, n - 1))) / lane.max;
            const ro = outer - off * (outer - inner) * 0.85;
            ctx.fillStyle = this.colorFor(lane, i, sweep);
            ctx.beginPath();
            ctx.arc(cx, cy, ro, a0, a1);
            ctx.arc(cx, cy, inner, a1, a0, true);
            ctx.closePath();
            ctx.fill();
        }
    }

    dispose() {
        cancelAnimationFrame(this.frame);
        this.disposeFit();
        this.unbindKeys();
    }
}
