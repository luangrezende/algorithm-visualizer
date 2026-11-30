// "Sound of sorting": each touched value plays a short tone whose pitch follows the value.

let ctx = null;
let master = null;
let budget = 0;

function ensure() {
    if (!ctx) {
        ctx = new AudioContext();
        const compressor = ctx.createDynamicsCompressor();
        compressor.threshold.value = -18;
        compressor.ratio.value = 6;
        master = ctx.createGain();
        master.gain.value = 0.22;
        master.connect(compressor).connect(ctx.destination);
    }
    if (ctx.state === "suspended") ctx.resume();
    return ctx;
}

export function unlock() {
    ensure();
}

/** Call once per animation frame; limits how many tones can start in that frame. */
export function newFrame(maxTones = 6) {
    budget = maxTones;
}

/** t in 0..1 → roughly 140 Hz .. 1.3 kHz on an exponential scale. */
export function tone(t, gain = 1, duration = 0.09) {
    if (!ctx || budget <= 0) return;
    budget--;
    const now = ctx.currentTime;
    const osc = ctx.createOscillator();
    const env = ctx.createGain();
    osc.type = "triangle";
    osc.frequency.value = 140 * Math.pow(2, t * 3.2);
    env.gain.setValueAtTime(0, now);
    env.gain.linearRampToValueAtTime(0.5 * gain, now + 0.005);
    env.gain.exponentialRampToValueAtTime(0.001, now + duration);
    osc.connect(env).connect(master);
    osc.start(now);
    osc.stop(now + duration + 0.02);
}
