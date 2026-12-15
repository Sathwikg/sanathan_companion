// The festival greeting: draws the card the popup shows and shares, and runs the celebration over it.
// Loaded on demand by FestivalGreeting.razor as an ES module; nothing here runs at page load.
//
// What the popup shows IS the picture that goes out, so the seeker sees exactly what a friend will
// receive. It is drawn on a canvas in fixed units of 1080×1920 (the 9:16 frame of a WhatsApp status
// or a story) and exported at 1.5×, which stays sharp on any phone without a 4K canvas's memory.

const W = 1080;
const H = 1920;
const SCALE = 1.5;
const CX = W / 2;

const FONT_HEAD = 'Georgia, "Noto Serif", "Times New Roman", serif';
const FONT_BODY = 'system-ui, "Segoe UI", "Noto Sans", sans-serif';
const FONT_NAME = '"Cinzel", Georgia, "Noto Serif", serif';

const C = {
    gold: '#F3C766', goldLight: '#FFF0C2', goldDeep: '#B97A22',
    cream: '#FFF3DA', creamSoft: 'rgba(255, 238, 208, 0.86)',
    maroon: '#4A0C10', leaf: '#3F7A34', leafDark: '#28551F',
    marigold: ['#FFB21F', '#F7861B'], marigoldCore: ['#E2760B', '#C4500B'],
};

/** Rendered cards by festival id, so switching between two festivals does not draw them twice. */
const cards = new Map();

// ---------------------------------------------------------------- public API

/** Draws the card for one festival, keeps its JPEG in memory and returns a preview as a data URL. */
export async function render(key, p) {
    if (cards.has(key)) return cards.get(key).preview;

    await loadFonts();
    const [logo, ...pictures] = await Promise.all(
        [p.logoUrl, ...(p.deities || []).slice(0, 3).map(d => d.imageUrl)].map(loadImage));
    const deities = (p.deities || []).slice(0, 3)
        .map((d, i) => ({ name: d.name, img: pictures[i] }))
        .filter(d => d.img);

    const canvas = document.createElement('canvas');
    canvas.width = W * SCALE;
    canvas.height = H * SCALE;
    const ctx = canvas.getContext('2d');
    ctx.scale(SCALE, SCALE);
    ctx.imageSmoothingQuality = 'high';

    drawBackground(ctx);
    const headBottom = drawHeading(ctx, p);
    drawDeities(ctx, deities, p.logoGlyph || 'ॐ', headBottom + 36, 1400);
    drawWishes(ctx, p, logo);
    drawDiya(ctx, 148, 1806, 1);
    drawDiya(ctx, W - 148, 1806, 1);
    drawFrame(ctx);
    drawToran(ctx);

    const blob = await new Promise((resolve, reject) =>
        canvas.toBlob(b => b ? resolve(b) : reject(new Error('The picture could not be encoded.')), 'image/jpeg', 0.92));

    const small = document.createElement('canvas');
    small.width = 810;
    small.height = 1440;
    const sc = small.getContext('2d');
    sc.imageSmoothingQuality = 'high';
    sc.drawImage(canvas, 0, 0, small.width, small.height);
    const preview = small.toDataURL('image/jpeg', 0.88);

    cards.set(key, { blob, preview });
    return preview;
}

/** The full-size JPEG, for a host that shares natively (the MAUI app). */
export async function getImageBytes(key) {
    return new Uint8Array(await card(key).blob.arrayBuffer());
}

/** Whether this browser can put a file on the system share sheet. */
export function canShareFiles() {
    try {
        const probe = new File([new Blob(['x'])], 'probe.jpg', { type: 'image/jpeg' });
        return !!(navigator.canShare && navigator.canShare({ files: [probe] }));
    } catch {
        return false;
    }
}

/** The browser's share sheet where it can take a file, otherwise a download. */
export async function shareOrDownload(key, fileName, title, text) {
    const file = new File([card(key).blob], fileName, { type: 'image/jpeg' });
    if (navigator.canShare && navigator.canShare({ files: [file] })) {
        try {
            await navigator.share({ files: [file], title, text });
            return 'shared';
        } catch (e) {
            if (e && e.name === 'AbortError') return 'cancelled';
            // Anything else (a refused share target, an expired gesture): fall through to download.
        }
    }
    download(key, fileName);
    return 'downloaded';
}

export function download(key, fileName) {
    const url = URL.createObjectURL(card(key).blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 15000);
}

/** Drops the cards from memory once the greeting is closed. */
export function clear() {
    stopCelebration();
    cards.clear();
}

function card(key) {
    const c = cards.get(key);
    if (!c) throw new Error('Nothing has been rendered yet.');
    return c;
}

// ---------------------------------------------------------------- the celebration

let running = 0;       // the requestAnimationFrame handle; 0 when nothing is on screen

const SPARKS = ['#FFD76A', '#FF9F2E', '#FF5D5D', '#FFF3C4', '#8FE388', '#FF8AC4'];
const BURSTS_AT = [0.15, 0.6, 1.15, 1.9, 2.7, 3.6, 4.6];      // seconds
const PETALS_UNTIL = 5.5;
const LASTS = 11;

/**
 * Fireworks over a fall of marigold petals for a few seconds, then nothing: it ends by itself, so an
 * open greeting left on the table is not a battery drain. Skipped when the device asks for less motion.
 */
export function celebrate(canvas) {
    stopCelebration();
    if (!canvas || matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const w = canvas.clientWidth, h = canvas.clientHeight;
    canvas.width = Math.round(w * dpr);
    canvas.height = Math.round(h * dpr);
    const ctx = canvas.getContext('2d');
    ctx.scale(dpr, dpr);

    const petalEvery = 1 / Math.min(16, Math.max(8, w / 60));   // more on a wide screen
    let petals = [], sparks = [];
    let burst = 0, nextPetal = 0, last = 0, start = 0;

    const frame = now => {
        if (!start) start = last = now;
        const t = (now - start) / 1000;
        // Capped: after a moment in the background the first step must not throw everything off screen.
        const dt = Math.min((now - last) / 1000, 0.05);
        last = now;

        while (burst < BURSTS_AT.length && t >= BURSTS_AT[burst]) {
            sparks.push(...firework(w, h, burst++));
        }
        while (t < PETALS_UNTIL && t >= nextPetal) {
            petals.push(petal(w));
            nextPetal += petalEvery;
        }

        ctx.clearRect(0, 0, w, h);

        for (const p of petals) {
            p.y += p.vy * dt;
            p.phase += p.sway * dt;
            p.angle += p.spin * dt;
            ctx.save();
            ctx.translate(p.x + Math.sin(p.phase) * 26, p.y);
            ctx.rotate(p.angle);
            ctx.scale(1, 0.45 + 0.55 * Math.abs(Math.cos(p.phase)));   // turning over as it falls
            ctx.fillStyle = p.color;
            ctx.beginPath();
            ctx.moveTo(0, -p.r);
            ctx.quadraticCurveTo(p.r, -p.r * 0.2, 0, p.r);
            ctx.quadraticCurveTo(-p.r, -p.r * 0.2, 0, -p.r);
            ctx.fill();
            ctx.restore();
        }

        ctx.lineCap = 'round';
        for (const s of sparks) {
            s.age += dt;
            const drag = Math.pow(0.25, dt);
            s.vx *= drag;
            s.vy = s.vy * drag + 90 * dt;
            s.x += s.vx * dt;
            s.y += s.vy * dt;
            const left = 1 - s.age / s.life;
            if (left <= 0) continue;
            ctx.globalAlpha = left;
            ctx.strokeStyle = s.color;
            ctx.lineWidth = s.size * (0.4 + 0.6 * left);
            ctx.beginPath();
            ctx.moveTo(s.x, s.y);
            ctx.lineTo(s.x - s.vx * 0.05, s.y - s.vy * 0.05);
            ctx.stroke();
        }
        ctx.globalAlpha = 1;

        petals = petals.filter(p => p.y < h + 30);
        sparks = sparks.filter(s => s.age < s.life);

        const done = t > LASTS || (burst >= BURSTS_AT.length && t > PETALS_UNTIL && !petals.length && !sparks.length);
        if (done) {
            ctx.clearRect(0, 0, w, h);
            running = 0;
            return;
        }
        running = requestAnimationFrame(frame);
    };
    running = requestAnimationFrame(frame);
}

export function stopCelebration() {
    if (running) cancelAnimationFrame(running);
    running = 0;
}

function petal(w) {
    return {
        x: Math.random() * w, y: -20, r: 6 + Math.random() * 7,
        vy: 90 + Math.random() * 90, sway: 1.2 + Math.random() * 1.6, phase: Math.random() * 6.3,
        angle: Math.random() * 6.3, spin: (Math.random() - 0.5) * 3,
        color: ['#FFB21F', '#F7861B', '#FFCF5A', '#E8542B', '#F9A8C0'][Math.floor(Math.random() * 5)]
    };
}

function firework(w, h, i) {
    // Alternating sides, so the bursts frame the card rather than hide the deity's face.
    const side = i % 2 === 0 ? 0.08 + Math.random() * 0.22 : 0.70 + Math.random() * 0.22;
    const x = w * side, y = h * (0.10 + Math.random() * 0.28);
    const color = SPARKS[i % SPARKS.length];
    const reach = Math.min(420, Math.max(220, w * 0.5));
    return Array.from({ length: 52 }, (_, k) => {
        const a = (k / 52) * Math.PI * 2 + Math.random() * 0.1;
        const v = reach * (0.45 + Math.random() * 0.75);
        return {
            x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, age: 0, life: 1.1 + Math.random() * 0.7,
            size: 2.2 + Math.random() * 1.4, color: k % 4 === 0 ? '#FFF6D8' : color
        };
    });
}

// ---------------------------------------------------------------- the card

function drawBackground(ctx) {
    const g = ctx.createRadialGradient(CX, 860, 60, CX, 900, 1250);
    g.addColorStop(0, '#B23A1E');
    g.addColorStop(0.42, '#7A1616');
    g.addColorStop(1, '#2C0609');
    ctx.fillStyle = g;
    ctx.fillRect(0, 0, W, H);

    // Light spreading from behind the deity, and the mandala it sits in.
    ctx.save();
    ctx.translate(CX, 900);
    ctx.fillStyle = 'rgba(255, 205, 110, 0.055)';
    for (let i = 0; i < 36; i++) {
        ctx.rotate(Math.PI / 18);
        ctx.beginPath();
        ctx.moveTo(0, 0);
        ctx.lineTo(-52, -1250);
        ctx.lineTo(52, -1250);
        ctx.closePath();
        ctx.fill();
    }
    ctx.strokeStyle = 'rgba(243, 199, 102, 0.20)';
    ctx.lineWidth = 2.5;
    for (const r of [455, 475, 560]) {
        ctx.beginPath();
        ctx.arc(0, 0, r, 0, Math.PI * 2);
        ctx.stroke();
    }
    for (let i = 0; i < 32; i++) {
        ctx.rotate(Math.PI / 16);
        ctx.beginPath();
        ctx.moveTo(0, -475);
        ctx.quadraticCurveTo(46, -520, 0, -560);
        ctx.quadraticCurveTo(-46, -520, 0, -475);
        ctx.stroke();
    }
    ctx.restore();
    radial(ctx, CX, 880, 620, 'rgba(255, 190, 80, 0.34)');

    // Gold dust. A fixed sequence, so the same festival always gives the same card.
    let seed = 7;
    const next = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
    for (let i = 0; i < 130; i++) {
        ctx.fillStyle = `rgba(255, 221, 140, ${0.12 + next() * 0.4})`;
        ctx.beginPath();
        ctx.arc(60 + next() * (W - 120), 240 + next() * (H - 320), 1 + next() * 2.6, 0, Math.PI * 2);
        ctx.fill();
    }
}

function drawFrame(ctx) {
    ctx.save();
    ctx.strokeStyle = C.gold;
    ctx.lineWidth = 5;
    roundRect(ctx, 28, 28, W - 56, H - 56, 38);
    ctx.stroke();
    ctx.strokeStyle = 'rgba(243, 199, 102, 0.5)';
    ctx.lineWidth = 2;
    roundRect(ctx, 42, 42, W - 84, H - 84, 28);
    ctx.stroke();
    ctx.restore();
}

/** The doorway garland of marigolds and mango leaves that a home hangs for a festival. */
function drawToran(ctx) {
    const flowers = C.marigold.map((c, i) => flowerSprite(c, C.marigoldCore[i]));
    const swags = 5, left = 28, top = 30, sag = 78;
    const span = (W - 2 * left) / swags;

    const flower = (x, y, i, size) => ctx.drawImage(flowers[i % 2], x - size / 2, y - size / 2, size, size);

    for (let s = 0; s < swags; s++) {
        const steps = 11;
        for (let i = 0; i <= steps; i++) {
            const t = i / steps;
            flower(left + span * (s + t), top + 22 + sag * 4 * t * (1 - t), i, 42);
        }
    }
    for (let s = 0; s <= swags; s++) {
        // The two outermost strings hang just inside the frame.
        const x = Math.min(W - left - 22, Math.max(left + 22, left + span * s));
        const long = s === 0 || s === swags ? 5 : 3;
        for (let i = 0; i < long; i++) flower(x, top + 26 + i * 33, i + s, 40);
        leaf(ctx, x, top + 26 + long * 33 - 10, 0);
        leaf(ctx, x - 5, top + 26 + long * 33 - 16, 0.5);
        leaf(ctx, x + 5, top + 26 + long * 33 - 16, -0.5);
    }
}

function flowerSprite(color, core) {
    const size = 96;
    const c = document.createElement('canvas');
    c.width = c.height = size;
    const g = c.getContext('2d');
    g.translate(size / 2, size / 2);
    g.shadowColor = 'rgba(0, 0, 0, 0.35)';
    g.shadowBlur = 5;
    for (const [r, n, petal, fill] of [[29, 12, 14, core], [22, 11, 13, color], [12, 8, 10, '#FFD15C']]) {
        g.fillStyle = fill;
        for (let i = 0; i < n; i++) {
            const a = (i / n) * Math.PI * 2;
            g.beginPath();
            g.arc(Math.cos(a) * r, Math.sin(a) * r, petal, 0, Math.PI * 2);
            g.fill();
        }
        g.shadowBlur = 0;
    }
    g.fillStyle = core;
    g.beginPath();
    g.arc(0, 0, 7, 0, Math.PI * 2);
    g.fill();
    return c;
}

function leaf(ctx, x, y, angle) {
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(angle);
    const g = ctx.createLinearGradient(0, 0, 0, 56);
    g.addColorStop(0, C.leafDark);
    g.addColorStop(1, C.leaf);
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.quadraticCurveTo(17, 24, 0, 58);
    ctx.quadraticCurveTo(-17, 24, 0, 0);
    ctx.fill();
    ctx.strokeStyle = 'rgba(220, 240, 170, 0.5)';
    ctx.lineWidth = 1.5;
    ctx.beginPath();
    ctx.moveTo(0, 4);
    ctx.lineTo(0, 50);
    ctx.stroke();
    ctx.restore();
}

/** "Festival Greetings", the festival's name in gold, and the date. Returns the y below them. */
function drawHeading(ctx, p) {
    ctx.save();
    ctx.textAlign = 'center';
    ctx.textBaseline = 'alphabetic';

    ctx.fillStyle = C.creamSoft;
    fitFont(ctx, upperIfLatin(p.kicker), 780, 700, 34, 24, FONT_BODY);
    spaced(ctx, upperIfLatin(p.kicker), CX, 282, 7);

    // One line when the name fits at a generous size, otherwise two.
    const maxW = 900;
    const name = String(p.festivalName || '');
    let size = 104, lines = [name];
    ctx.font = font(700, size, FONT_HEAD);
    while (size > 78 && ctx.measureText(name).width > maxW) ctx.font = font(700, size -= 2, FONT_HEAD);
    if (ctx.measureText(name).width > maxW) {
        lines = wrap(ctx, name, maxW);
        while (size > 44 && (lines.length > 2 || lines.some(l => ctx.measureText(l).width > maxW))) {
            ctx.font = font(700, size -= 2, FONT_HEAD);
            lines = wrap(ctx, name, maxW);
        }
    }

    let y = 282 + 26;
    for (const line of lines) {
        y += size * 1.12;
        goldText(ctx, line, CX, y, size);
    }

    if (p.dateLabel) {
        y += isLatin(name) ? 58 : 82;              // Indic letters hang signs well below the line
        ctx.fillStyle = C.creamSoft;
        fitFont(ctx, p.dateLabel, 760, 500, 32, 24, FONT_BODY);
        ctx.fillText(p.dateLabel, CX, y);
    }
    ctx.restore();
    return y;
}

/** One, two or three deities in temple arches; a lamp-lit ॐ when the festival has no picture. */
function drawDeities(ctx, deities, glyph, top, bottom) {
    const plate = 40;                              // the name plate hangs this far below its arch
    const room = bottom - top - plate;
    if (!deities.length) {
        drawMedallion(ctx, glyph, CX, top + room / 2 + 10, Math.min(room * 0.42, 290));
        return;
    }

    if (deities.length === 1) {
        const h = Math.min(room, 840), w = h * 0.75;
        drawArch(ctx, deities[0], CX - w / 2, bottom - plate - h, w, h);
        return;
    }
    if (deities.length === 2) {
        const w = 438, h = Math.min(room, w / 0.74), gap = 44;
        const y = bottom - plate - h - (room - h) / 2;
        drawArch(ctx, deities[0], CX - gap / 2 - w, y, w, h);
        drawArch(ctx, deities[1], CX + gap / 2, y, w, h);
        return;
    }
    // The festival's own deity tall in the middle, the other two beside it.
    const w = 410, h = Math.min(room, 600), sw = 248, sh = sw / 0.7, gap = 20;
    const y = bottom - plate - h - (room - h) / 2;
    drawArch(ctx, deities[1], CX - w / 2 - gap - sw, y + h - sh, sw, sh);
    drawArch(ctx, deities[2], CX + w / 2 + gap, y + h - sh, sw, sh);
    drawArch(ctx, deities[0], CX - w / 2, y, w, h);
}

function drawArch(ctx, deity, x, y, w, h) {
    const t = Math.max(8, w * 0.022);

    // Gold doorway with a glow behind it.
    ctx.save();
    ctx.shadowColor = 'rgba(255, 190, 80, 0.65)';
    ctx.shadowBlur = 60 * SCALE;
    const gold = ctx.createLinearGradient(x, y, x + w, y + h);
    gold.addColorStop(0, C.goldLight);
    gold.addColorStop(0.35, C.gold);
    gold.addColorStop(0.7, C.goldDeep);
    gold.addColorStop(1, C.goldLight);
    archPath(ctx, x, y, w, h);
    ctx.fillStyle = gold;
    ctx.fill();
    ctx.restore();

    ctx.save();
    archPath(ctx, x + t, y + t * 1.7, w - 2 * t, h - 2.7 * t);
    ctx.clip();
    // Behind a picture with a transparent background.
    const back = ctx.createRadialGradient(x + w / 2, y + h * 0.45, 10, x + w / 2, y + h * 0.5, h * 0.7);
    back.addColorStop(0, '#FFE3A6');
    back.addColorStop(1, '#A5481B');
    ctx.fillStyle = back;
    ctx.fillRect(x, y, w, h);

    // Covers the arch; what has to go is taken mostly from the foot, never from the face or crown.
    const img = deity.img;
    const s = Math.max(w / img.naturalWidth, h / img.naturalHeight);
    const dw = img.naturalWidth * s, dh = img.naturalHeight * s;
    ctx.drawImage(img, x + (w - dw) / 2, y + (h - dh) * 0.15, dw, dh);

    const foot = ctx.createLinearGradient(0, y + h * 0.76, 0, y + h);
    foot.addColorStop(0, 'rgba(60, 8, 8, 0)');
    foot.addColorStop(1, 'rgba(60, 8, 8, 0.6)');
    ctx.fillStyle = foot;
    ctx.fillRect(x, y, w, h);
    ctx.restore();

    // A row of pearls just outside the arch.
    ctx.save();
    archPath(ctx, x - t * 1.3, y - t * 1.8, w + 2.6 * t, h + 3.1 * t);
    ctx.strokeStyle = 'rgba(255, 236, 185, 0.85)';
    ctx.lineWidth = t * 0.62;
    ctx.lineCap = 'round';
    ctx.setLineDash([0, t * 1.9]);
    ctx.stroke();
    ctx.restore();

    // The name plate over the arch's foot.
    ctx.save();
    const ph = Math.max(50, Math.min(72, w * 0.15));
    fitFont(ctx, deity.name, w * 0.86, 700, ph * 0.56, 18, FONT_HEAD);
    const pw = Math.min(w * 1.02, Math.max(w * 0.6, ctx.measureText(deity.name).width + ph));
    const px = x + w / 2 - pw / 2, py = y + h - ph * 0.5;
    const pg = ctx.createLinearGradient(0, py, 0, py + ph);
    pg.addColorStop(0, '#FFEDB8');
    pg.addColorStop(1, '#E2A63C');
    ctx.shadowColor = 'rgba(0, 0, 0, 0.45)';
    ctx.shadowBlur = 16;
    roundRect(ctx, px, py, pw, ph, ph / 2);
    ctx.fillStyle = pg;
    ctx.fill();
    ctx.shadowBlur = 0;
    ctx.strokeStyle = 'rgba(122, 22, 22, 0.55)';
    ctx.lineWidth = 2;
    roundRect(ctx, px + 5, py + 5, pw - 10, ph - 10, (ph - 10) / 2);
    ctx.stroke();
    ctx.fillStyle = C.maroon;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(deity.name, x + w / 2, py + ph / 2 + 2);
    ctx.restore();
}

/** A pointed temple arch standing on a flat sill. */
function archPath(ctx, x, y, w, h) {
    const spring = y + h * 0.30, r = w * 0.05;
    ctx.beginPath();
    ctx.moveTo(x, y + h - r);
    ctx.lineTo(x, spring);
    ctx.bezierCurveTo(x, y + h * 0.13, x + w * 0.30, y + h * 0.085, x + w / 2, y);
    ctx.bezierCurveTo(x + w * 0.70, y + h * 0.085, x + w, y + h * 0.13, x + w, spring);
    ctx.lineTo(x + w, y + h - r);
    ctx.arcTo(x + w, y + h, x + w - r, y + h, r);
    ctx.lineTo(x + r, y + h);
    ctx.arcTo(x, y + h, x, y + h - r, r);
    ctx.closePath();
}

function drawMedallion(ctx, glyph, cx, cy, r) {
    ctx.save();
    ctx.translate(cx, cy);
    for (const [len, width, n, fill] of [[1.45, 0.30, 16, 'rgba(247, 134, 27, 0.85)'], [1.28, 0.26, 16, 'rgba(255, 190, 70, 0.95)']]) {
        ctx.fillStyle = fill;
        for (let i = 0; i < n; i++) {
            ctx.rotate(Math.PI * 2 / n);
            ctx.beginPath();
            ctx.moveTo(0, -r * 0.8);
            ctx.quadraticCurveTo(r * width, -r * 1.05, 0, -r * len);
            ctx.quadraticCurveTo(-r * width, -r * 1.05, 0, -r * 0.8);
            ctx.fill();
        }
        ctx.rotate(Math.PI / n);
    }
    ctx.restore();

    const g = ctx.createRadialGradient(cx, cy - r * 0.3, 10, cx, cy, r);
    g.addColorStop(0, '#FFF6DC');
    g.addColorStop(1, '#F2B84B');
    ctx.save();
    ctx.shadowColor = 'rgba(255, 200, 90, 0.8)';
    ctx.shadowBlur = 80;
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.arc(cx, cy, r, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();

    ctx.save();
    ctx.strokeStyle = '#8D2A12';
    ctx.lineWidth = 4;
    ctx.beginPath();
    ctx.arc(cx, cy, r * 0.88, 0, Math.PI * 2);
    ctx.stroke();
    ctx.fillStyle = '#8D2A12';
    ctx.font = font(700, r * 0.95, FONT_HEAD);
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(glyph, cx, cy + r * 0.05);
    ctx.restore();
}

/** The blessing, then who sends it: the seeker by name, and the app at the foot. */
function drawWishes(ctx, p, logo) {
    ctx.save();
    ctx.textAlign = 'center';
    ctx.textBaseline = 'alphabetic';

    ctx.fillStyle = C.cream;
    let size = 38, lines;
    do {
        ctx.font = font(400, size, FONT_HEAD);
        lines = wrap(ctx, p.blessing || '', 860);
        size -= 2;
    } while (lines.length > 3 && size > 26);
    const lineH = size * 1.46;
    let y = 1452 + (3 - lines.length) * lineH * 0.4;
    for (const line of lines) {
        ctx.fillText(line, CX, y);
        y += lineH;
    }

    // A gold rule with a diamond.
    const oy = 1594;
    ctx.fillStyle = C.gold;
    ctx.fillRect(CX - 190, oy, 162, 2);
    ctx.fillRect(CX + 28, oy, 162, 2);
    ctx.save();
    ctx.translate(CX, oy + 1);
    ctx.rotate(Math.PI / 4);
    ctx.fillRect(-9, -9, 18, 18);
    ctx.restore();

    if (p.userName) {
        ctx.fillStyle = C.creamSoft;
        fitFont(ctx, upperIfLatin(p.fromLabel), 620, 600, 26, 20, FONT_BODY);
        spaced(ctx, upperIfLatin(p.fromLabel), CX, isLatin(p.userName) ? 1646 : 1638, 5);
        // Between the two lamps: smaller when the name is long, on two lines when it is very long.
        const room = 650;
        fitFont(ctx, p.userName, room, 700, 68, 44, FONT_NAME);
        if (ctx.measureText(p.userName).width <= room) {
            goldText(ctx, p.userName, CX, isLatin(p.userName) ? 1726 : 1732, 68);
        } else {
            let rows = wrap(ctx, p.userName, room), size = 44;
            while (size > 26 && (rows.length > 2 || rows.some(r => ctx.measureText(r).width > room))) {
                ctx.font = font(700, size -= 2, FONT_NAME);
                rows = wrap(ctx, p.userName, room);
            }
            rows.slice(0, 2).forEach((r, i) => goldText(ctx, r, CX, 1702 + i * size * 1.16, size));
        }
    }

    // The app, between the two lamps. With no seeker to name (a guest) it is the sender, and larger.
    const by = p.userName ? 1816 : 1752;
    const mark = p.userName ? 56 : 84;
    ctx.fillStyle = C.gold;
    fitFont(ctx, p.appName || '', 440, 700, p.userName ? 38 : 56, 24, FONT_NAME);
    ctx.textAlign = 'left';
    ctx.textBaseline = 'middle';
    const nameW = ctx.measureText(p.appName || '').width;
    const x = CX - (nameW + (logo ? mark + 16 : 0)) / 2;
    if (logo) drawContained(ctx, logo, x, by - mark / 2, mark, mark);
    ctx.fillText(p.appName || '', x + (logo ? mark + 16 : 0), by + 2);
    ctx.restore();
}

/** A clay lamp with its flame. */
function drawDiya(ctx, cx, cy, s) {
    ctx.save();
    ctx.translate(cx, cy);
    ctx.scale(s, s);
    radial(ctx, 0, -58, 150, 'rgba(255, 180, 60, 0.55)');

    const flame = ctx.createLinearGradient(0, -110, 0, -14);
    flame.addColorStop(0, '#FFE98A');
    flame.addColorStop(0.5, '#FFB02E');
    flame.addColorStop(1, '#F2611B');
    ctx.fillStyle = flame;
    ctx.beginPath();
    ctx.moveTo(0, -112);
    ctx.bezierCurveTo(12, -78, 26, -58, 22, -38);
    ctx.bezierCurveTo(19, -20, -19, -20, -22, -38);
    ctx.bezierCurveTo(-26, -58, -8, -76, 0, -112);
    ctx.fill();
    ctx.fillStyle = 'rgba(255, 250, 220, 0.95)';
    ctx.beginPath();
    ctx.ellipse(0, -42, 8, 17, 0, 0, Math.PI * 2);
    ctx.fill();

    const clay = ctx.createLinearGradient(0, -20, 0, 42);
    clay.addColorStop(0, '#D9772E');
    clay.addColorStop(1, '#7C3110');
    ctx.fillStyle = clay;
    ctx.beginPath();
    ctx.moveTo(-74, -16);
    ctx.quadraticCurveTo(-58, 42, 0, 42);
    ctx.quadraticCurveTo(58, 42, 74, -16);
    ctx.quadraticCurveTo(0, 6, -74, -16);
    ctx.fill();
    ctx.fillStyle = C.gold;
    for (let i = -2; i <= 2; i++) {
        ctx.beginPath();
        ctx.arc(i * 21, 17 - Math.abs(i) * 4, 4.5, 0, Math.PI * 2);
        ctx.fill();
    }
    ctx.restore();
}

// ---------------------------------------------------------------- helpers

/** Gold lettering: a soft shadow for legibility, then a top-lit gradient. */
function goldText(ctx, text, x, y, size) {
    ctx.save();
    const g = ctx.createLinearGradient(0, y - size * 0.85, 0, y + size * 0.2);
    g.addColorStop(0, '#FFF6D6');
    g.addColorStop(0.5, '#F9D06C');
    g.addColorStop(1, '#D5912C');
    ctx.shadowColor = 'rgba(30, 2, 2, 0.75)';
    ctx.shadowBlur = 16;
    ctx.shadowOffsetY = 5;
    ctx.fillStyle = g;
    ctx.fillText(text, x, y);
    ctx.restore();
}

function font(weight, size, family) {
    return `${weight} ${Math.round(size)}px ${family}`;
}

/** Latin letters, figures and punctuation only; anything else is an Indic script. */
function isLatin(text) {
    return /^[\u0000-ɏ -⁯]*$/.test(String(text));
}

// Capitals only where the script has them; Telugu or Hindi passes through untouched.
function upperIfLatin(text) {
    const t = String(text || '');
    return isLatin(t) ? t.toUpperCase() : t;
}

/** Sets ctx.font to the largest size in [min, start] at which text fits maxWidth. */
function fitFont(ctx, text, maxWidth, weight, start, min, family) {
    let size = start;
    ctx.font = font(weight, size, family);
    while (size > min && ctx.measureText(text).width > maxWidth) {
        size -= 2;
        ctx.font = font(weight, size, family);
    }
}

/** Letter-spaced for Latin only: tracking pulls an Indic word's conjuncts apart. */
function spaced(ctx, text, x, y, spacing) {
    if ('letterSpacing' in ctx && isLatin(text)) {
        ctx.letterSpacing = `${spacing}px`;
        ctx.fillText(text, x, y);
        ctx.letterSpacing = '0px';
    } else {
        ctx.fillText(text, x, y);
    }
}

function wrap(ctx, text, maxWidth) {
    const lines = [];
    let line = '';
    for (const word of String(text).split(/\s+/).filter(Boolean)) {
        const next = line ? `${line} ${word}` : word;
        if (!line || ctx.measureText(next).width <= maxWidth) {
            line = next;
        } else {
            lines.push(line);
            line = word;
        }
    }
    if (line) lines.push(line);
    return lines;
}

function roundRect(ctx, x, y, w, h, r) {
    ctx.beginPath();
    ctx.moveTo(x + r, y);
    ctx.arcTo(x + w, y, x + w, y + h, r);
    ctx.arcTo(x + w, y + h, x, y + h, r);
    ctx.arcTo(x, y + h, x, y, r);
    ctx.arcTo(x, y, x + w, y, r);
    ctx.closePath();
}

function radial(ctx, x, y, r, color) {
    const g = ctx.createRadialGradient(x, y, 0, x, y, r);
    g.addColorStop(0, color);
    g.addColorStop(1, 'rgba(255, 190, 80, 0)');
    ctx.fillStyle = g;
    ctx.fillRect(x - r, y - r, r * 2, r * 2);
}

/** Draws img inside the box, scaled to fit without cropping and centred. */
function drawContained(ctx, img, x, y, w, h) {
    const scale = Math.min(w / img.naturalWidth, h / img.naturalHeight);
    const dw = img.naturalWidth * scale, dh = img.naturalHeight * scale;
    ctx.drawImage(img, x + (w - dw) / 2, y + (h - dh) / 2, dw, dh);
}

async function loadFonts() {
    try {
        await document.fonts.load('700 68px Cinzel');
        await document.fonts.ready;
    } catch { /* the fallback face draws instead */ }
}

/** A picture ready to draw, or null when it cannot be had. See panchangamShare.js for the why. */
async function loadImage(url) {
    if (!url) return null;
    let objectUrl = null;
    try {
        if (!url.startsWith('data:')) {
            const res = await fetch(url, { mode: 'cors', cache: 'no-store' });
            if (!res.ok) return null;
            objectUrl = URL.createObjectURL(await res.blob());
        }
        const img = new Image();
        img.decoding = 'async';
        img.src = objectUrl || url;
        await img.decode();
        return img;
    } catch {
        return null;
    } finally {
        if (objectUrl) setTimeout(() => URL.revokeObjectURL(objectUrl), 0);
    }
}
