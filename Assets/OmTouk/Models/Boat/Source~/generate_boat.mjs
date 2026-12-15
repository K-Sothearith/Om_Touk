#!/usr/bin/env node
/**
 * Procedural 3D Traditional Cambodian Racing Boat (Om Touk / Touk Ngo) Generator
 * Outputs:
 *   - Assets/OmTouk/Models/Boat/Textures/OmTouk_Boat_Albedo.png (2048x2048)
 *   - Assets/OmTouk/Models/Boat/Textures/OmTouk_Boat_MetallicSmoothness.png (2048x2048)
 *   - Assets/OmTouk/Models/Boat/OmTouk_RacingBoat.fbx (ASCII FBX 7.4, Unity-ready)
 *
 * Conventions (Unity Space):
 *   - Units: 1 unit = 1 meter
 *   - Forward: +Z (Naga bow at +1.50m, Stern tail at -1.50m)
 *   - Up: +Y (Waterline at Y=0.0m, keel at -0.09m, Naga crown & stern finial at +0.31m)
 *   - Right: +X (Starboard +X, Port -X, max hull beam 0.70m: -0.35m to +0.35m)
 */

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const BOAT_DIR = path.resolve(__dirname, '..');
const TEX_DIR = path.join(BOAT_DIR, 'Textures');

fs.mkdirSync(TEX_DIR, { recursive: true });

// ============================================================================
// 1. PNG & 2D CANVAS RASTERIZER (Zero external dependencies)
// ============================================================================

const CRC_TABLE = (() => {
    const t = new Uint32Array(256);
    for (let n = 0; n < 256; n++) {
        let c = n;
        for (let k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
        t[n] = c >>> 0;
    }
    return t;
})();

function crc32(buf) {
    let c = 0xffffffff;
    for (let i = 0; i < buf.length; i++) c = CRC_TABLE[(c ^ buf[i]) & 0xff] ^ (c >>> 8);
    return (c ^ 0xffffffff) >>> 0;
}

function pngChunk(type, data) {
    const typeBuf = Buffer.from(type, 'ascii');
    const lenBuf = Buffer.alloc(4);
    lenBuf.writeUInt32BE(data.length, 0);
    const crcBuf = Buffer.alloc(4);
    const body = Buffer.concat([typeBuf, data]);
    crcBuf.writeUInt32BE(crc32(body), 0);
    return Buffer.concat([lenBuf, body, crcBuf]);
}

function encodePNG(width, height, rgba) {
    const raw = Buffer.alloc(height * (1 + width * 4));
    for (let y = 0; y < height; y++) {
        const rowStart = y * (1 + width * 4);
        raw[rowStart] = 0; // filter None
        rgba.copy(raw, rowStart + 1, y * width * 4, (y + 1) * width * 4);
    }
    const ihdr = Buffer.alloc(13);
    ihdr.writeUInt32BE(width, 0);
    ihdr.writeUInt32BE(height, 4);
    ihdr[8] = 8; // bit depth
    ihdr[9] = 6; // RGBA
    ihdr[10] = 0;
    ihdr[11] = 0;
    ihdr[12] = 0;

    const idat = zlib.deflateSync(raw, { level: 6 });
    return Buffer.concat([
        Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
        pngChunk('IHDR', ihdr),
        pngChunk('IDAT', idat),
        pngChunk('IEND', Buffer.alloc(0)),
    ]);
}

class TextureCanvas {
    constructor(size) {
        this.size = size;
        this.albedo = Buffer.alloc(size * size * 4);
        this.metalSmooth = Buffer.alloc(size * size * 4);
        // Default background: dark teak, non-metallic low smoothness
        this.fillRectUV(0, 0, 1, 1, [72, 39, 21, 255], [0, 0, 0, 75]);
    }

    uvToPx(u, v) {
        const x = Math.round(u * (this.size - 1));
        const y = Math.round((1 - v) * (this.size - 1));
        return [x, y];
    }

    setPixel(px, py, col, ms = null) {
        if (px < 0 || px >= this.size || py < 0 || py >= this.size) return;
        const idx = (py * this.size + px) * 4;
        const a = (col[3] ?? 255) / 255;
        if (a >= 0.999) {
            this.albedo[idx] = col[0];
            this.albedo[idx + 1] = col[1];
            this.albedo[idx + 2] = col[2];
            this.albedo[idx + 3] = 255;
        } else if (a > 0) {
            const inv = 1 - a;
            this.albedo[idx] = Math.round(this.albedo[idx] * inv + col[0] * a);
            this.albedo[idx + 1] = Math.round(this.albedo[idx + 1] * inv + col[1] * a);
            this.albedo[idx + 2] = Math.round(this.albedo[idx + 2] * inv + col[2] * a);
            this.albedo[idx + 3] = 255;
        }
        if (ms) {
            if (a >= 0.999) {
                this.metalSmooth[idx] = ms[0];
                this.metalSmooth[idx + 1] = ms[0];
                this.metalSmooth[idx + 2] = ms[0];
                this.metalSmooth[idx + 3] = ms[3];
            } else if (a > 0) {
                const inv = 1 - a;
                const m = Math.round(this.metalSmooth[idx] * inv + ms[0] * a);
                const s = Math.round(this.metalSmooth[idx + 3] * inv + ms[3] * a);
                this.metalSmooth[idx] = m;
                this.metalSmooth[idx + 1] = m;
                this.metalSmooth[idx + 2] = m;
                this.metalSmooth[idx + 3] = s;
            }
        }
    }

    fillRectUV(u0, v0, u1, v1, col, ms = null) {
        const x0 = Math.max(0, Math.floor(Math.min(u0, u1) * this.size));
        const x1 = Math.min(this.size - 1, Math.ceil(Math.max(u0, u1) * this.size));
        const y0 = Math.max(0, Math.floor((1 - Math.max(v0, v1)) * this.size));
        const y1 = Math.min(this.size - 1, Math.ceil((1 - Math.min(v0, v1)) * this.size));
        for (let py = y0; py <= y1; py++) {
            for (let px = x0; px <= x1; px++) {
                this.setPixel(px, py, col, ms);
            }
        }
    }

    fillCircleUV(uc, vc, ru, rv, col, ms = null) {
        const x0 = Math.max(0, Math.floor((uc - ru) * this.size) - 1);
        const x1 = Math.min(this.size - 1, Math.ceil((uc + ru) * this.size) + 1);
        const y0 = Math.max(0, Math.floor((1 - (vc + rv)) * this.size) - 1);
        const y1 = Math.min(this.size - 1, Math.ceil((1 - (vc - rv)) * this.size) + 1);
        for (let py = y0; py <= y1; py++) {
            const v = 1 - (py + 0.5) / this.size;
            for (let px = x0; px <= x1; px++) {
                const u = (px + 0.5) / this.size;
                const du = (u - uc) / ru;
                const dv = (v - vc) / rv;
                const d = Math.sqrt(du * du + dv * dv);
                if (d <= 1.0) {
                    const edge = Math.min(1, (1.0 - d) * Math.min(ru, rv) * this.size);
                    this.setPixel(px, py, [col[0], col[1], col[2], Math.round((col[3] ?? 255) * edge)], ms);
                }
            }
        }
    }

    fillDiamondUV(uc, vc, ru, rv, col, ms = null) {
        const x0 = Math.max(0, Math.floor((uc - ru) * this.size) - 1);
        const x1 = Math.min(this.size - 1, Math.ceil((uc + ru) * this.size) + 1);
        const y0 = Math.max(0, Math.floor((1 - (vc + rv)) * this.size) - 1);
        const y1 = Math.min(this.size - 1, Math.ceil((1 - (vc - rv)) * this.size) + 1);
        for (let py = y0; py <= y1; py++) {
            const v = 1 - (py + 0.5) / this.size;
            for (let px = x0; px <= x1; px++) {
                const u = (px + 0.5) / this.size;
                const d = Math.abs(u - uc) / ru + Math.abs(v - vc) / rv;
                if (d <= 1.0) {
                    const edge = Math.min(1, (1.0 - d) * Math.min(ru, rv) * this.size * 0.8);
                    this.setPixel(px, py, [col[0], col[1], col[2], Math.round((col[3] ?? 255) * edge)], ms);
                }
            }
        }
    }

    fillPolyUV(pts, col, ms = null) {
        let minU = 1, maxU = 0, minV = 1, maxV = 0;
        for (const [u, v] of pts) {
            if (u < minU) minU = u; if (u > maxU) maxU = u;
            if (v < minV) minV = v; if (v > maxV) maxV = v;
        }
        const x0 = Math.max(0, Math.floor(minU * this.size) - 1);
        const x1 = Math.min(this.size - 1, Math.ceil(maxU * this.size) + 1);
        const y0 = Math.max(0, Math.floor((1 - maxV) * this.size) - 1);
        const y1 = Math.min(this.size - 1, Math.ceil((1 - minV) * this.size) + 1);
        for (let py = y0; py <= y1; py++) {
            const v = 1 - (py + 0.5) / this.size;
            for (let px = x0; px <= x1; px++) {
                const u = (px + 0.5) / this.size;
                if (pointInPoly(u, v, pts)) {
                    this.setPixel(px, py, col, ms);
                }
            }
        }
    }

    drawLineUV(u0, v0, u1, v1, thicknessUV, col, ms = null) {
        const steps = Math.max(8, Math.ceil(Math.hypot(u1 - u0, v1 - v0) * this.size * 1.5));
        for (let i = 0; i <= steps; i++) {
            const t = i / steps;
            this.fillCircleUV(u0 + (u1 - u0) * t, v0 + (v1 - v0) * t, thicknessUV, thicknessUV, col, ms);
        }
    }

    addWoodPlanks(u0, v0, u1, v1, plankRows, baseCol, seamCol, msBase, horizontal = true) {
        const x0 = Math.max(0, Math.floor(u0 * this.size));
        const x1 = Math.min(this.size - 1, Math.ceil(u1 * this.size));
        const y0 = Math.max(0, Math.floor((1 - v1) * this.size));
        const y1 = Math.min(this.size - 1, Math.ceil((1 - v0) * this.size));
        for (let py = y0; py <= y1; py++) {
            const v = 1 - (py + 0.5) / this.size;
            const tv = (v - v0) / (v1 - v0);
            for (let px = x0; px <= x1; px++) {
                const u = (px + 0.5) / this.size;
                const tu = (u - u0) / (u1 - u0);
                const coord = horizontal ? tv : tu;
                const along = horizontal ? tu : tv;
                const plankId = Math.floor(coord * plankRows);
                const frac = coord * plankRows - plankId;
                const grain = Math.sin(along * 48 + plankId * 3.7 + Math.sin(coord * 90) * 1.4) * 0.5 + 0.5;
                const shade = ((plankId * 37) % 5) - 2; // subtle plank-to-plank variation
                const isSeam = frac < 0.045 || frac > 0.955;
                if (isSeam) {
                    this.setPixel(px, py, seamCol, [msBase[0], 0, 0, Math.max(20, msBase[3] - 30)]);
                } else {
                    const delta = Math.round((grain - 0.5) * 14 + shade * 4);
                    const r = Math.min(255, Math.max(0, baseCol[0] + delta));
                    const g = Math.min(255, Math.max(0, baseCol[1] + Math.round(delta * 0.75)));
                    const b = Math.min(255, Math.max(0, baseCol[2] + Math.round(delta * 0.55)));
                    this.setPixel(px, py, [r, g, b, 255], msBase);
                }
            }
        }
    }
}

function pointInPoly(x, y, pts) {
    let inside = false;
    for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
        const xi = pts[i][0], yi = pts[i][1];
        const xj = pts[j][0], yj = pts[j][1];
        if (((yi > y) !== (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi)) {
            inside = !inside;
        }
    }
    return inside;
}

// ============================================================================
// 2. PAINT KHMER BOAT TEXTURE ATLAS (2048x2048)
// ============================================================================

function buildBoatTextures() {
    const S = 2048;
    const tex = new TextureCanvas(S);

    // Palette
    const C_DARK_WOOD = [66, 36, 18, 255];
    const C_MID_WOOD = [106, 58, 29, 255];
    const C_LIGHT_WOOD = [132, 76, 38, 255];
    const C_SEAM_WOOD = [40, 21, 10, 255];
    const C_KEEL_WET = [45, 24, 13, 255];

    const C_RED = [188, 28, 34, 255];
    const C_RED_DEEP = [128, 16, 22, 255];
    const C_BLUE = [22, 62, 126, 255];
    const C_BLUE_DEEP = [14, 40, 88, 255];
    const C_TEAL_ACCENT = [44, 152, 168, 255];
    const C_GOLD = [238, 184, 42, 255];
    const C_GOLD_BRIGHT = [252, 212, 86, 255];
    const C_GOLD_DARK = [166, 114, 18, 255];
    const C_IVORY = [248, 240, 218, 255];
    const C_BLACK = [20, 16, 16, 255];
    const C_AMBER = [245, 160, 26, 255];

    // Metallic / Smoothness presets (R=Metallic, A=Smoothness)
    const MS_MATTE_WOOD = [0, 0, 0, 62];
    const MS_SATIN_WOOD = [0, 0, 0, 88];
    const MS_WET_WOOD = [0, 0, 0, 140];
    const MS_PAINT = [0, 0, 0, 122];
    const MS_GOLD = [108, 0, 0, 148]; // Rich stylized temple gold (stays warm without reflection probes)
    const MS_CUSHION = [0, 0, 0, 48];

    // ------------------------------------------------------------------------
    // REGION 1: Exterior Hull Side Band (u: 0.01..0.99, v: 0.61..0.99)
    // u=0.01 is Stern (-Z), u=0.99 is Bow (+Z)
    // ------------------------------------------------------------------------
    // Keel underbody (v: 0.61..0.69)
    tex.addWoodPlanks(0.01, 0.61, 0.99, 0.695, 3, C_KEEL_WET, [26, 13, 7, 255], MS_WET_WOOD, true);

    // Royal blue lower hull waterline band (v: 0.695..0.785)
    tex.fillRectUV(0.01, 0.695, 0.99, 0.785, C_BLUE, MS_PAINT);
    tex.fillRectUV(0.01, 0.695, 0.99, 0.712, C_BLUE_DEEP, MS_PAINT);

    // Repeating Khmer Naga wave / scale pattern along the blue band
    const waveCount = 26;
    for (let i = 0; i < waveCount; i++) {
        const uCenter = 0.04 + (i + 0.5) * (0.92 / waveCount);
        const halfW = 0.92 / waveCount * 0.44;
        // Stylized triangular Naga scale chevron
        tex.fillDiamondUV(uCenter, 0.742, halfW, 0.024, C_BLUE_DEEP, MS_PAINT);
        tex.fillDiamondUV(uCenter, 0.742, halfW * 0.66, 0.015, C_TEAL_ACCENT, MS_PAINT);
        tex.fillDiamondUV(uCenter, 0.742, halfW * 0.30, 0.008, C_GOLD, MS_GOLD);
    }

    // Gold divider belt (v: 0.785..0.812)
    tex.fillRectUV(0.01, 0.785, 0.99, 0.812, C_RED_DEEP, MS_PAINT);
    tex.fillRectUV(0.01, 0.790, 0.99, 0.807, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.01, 0.797, 0.99, 0.802, C_GOLD_BRIGHT, MS_GOLD);

    // Main Royal Crimson Red Sheer Band (v: 0.812..0.912)
    tex.fillRectUV(0.01, 0.812, 0.99, 0.912, C_RED, MS_PAINT);
    // Subtle lower & upper crimson shading
    tex.fillRectUV(0.01, 0.812, 0.99, 0.824, C_RED_DEEP, MS_PAINT);
    tex.fillRectUV(0.01, 0.900, 0.99, 0.912, C_RED_DEEP, MS_PAINT);

    // Repeating Khmer Kbach Angkor geometric lotus-diamond border along red band (u: 0.14..0.77)
    const kbachCount = 18;
    for (let i = 0; i < kbachCount; i++) {
        const uc = 0.155 + (i + 0.5) * (0.60 / kbachCount);
        const rw = 0.60 / kbachCount * 0.42;
        // Dark red shadow backing
        tex.fillDiamondUV(uc, 0.862, rw * 1.05, 0.036, C_RED_DEEP, MS_PAINT);
        // Gold diamond lotus outer
        tex.fillDiamondUV(uc, 0.862, rw * 0.85, 0.030, C_GOLD, MS_GOLD);
        // Inner blue jewel diamond
        tex.fillDiamondUV(uc, 0.862, rw * 0.44, 0.017, C_BLUE, MS_PAINT);
        // Gold center dot
        tex.fillDiamondUV(uc, 0.862, rw * 0.18, 0.008, C_GOLD_BRIGHT, MS_GOLD);
        // Upper/lower tiny gold petals between diamonds
        if (i < kbachCount - 1) {
            const uMid = uc + 0.60 / kbachCount * 0.5;
            tex.fillDiamondUV(uMid, 0.888, rw * 0.25, 0.009, C_GOLD, MS_GOLD);
            tex.fillDiamondUV(uMid, 0.836, rw * 0.25, 0.009, C_GOLD, MS_GOLD);
        }
    }

    // Stern Flame Scrollwork (u: 0.03..0.145)
    for (let k = 0; k < 3; k++) {
        const ub = 0.055 + k * 0.032;
        tex.fillPolyUV([
            [ub - 0.015, 0.835],
            [ub + 0.018, 0.862],
            [ub - 0.005, 0.892],
            [ub - 0.020, 0.862],
        ], C_GOLD, MS_GOLD);
        tex.fillDiamondUV(ub - 0.005, 0.862, 0.007, 0.012, C_BLUE, MS_PAINT);
    }

    // Bow Flame Scrollwork + Iconic Cambodian "Boat Eye" (Phnek Touk) at u ~ 0.845
    // Swept gold flame crest behind the eye (u: 0.76..0.81)
    for (let k = 0; k < 2; k++) {
        const ub = 0.772 + k * 0.024;
        tex.fillPolyUV([
            [ub, 0.835],
            [ub + 0.022, 0.862],
            [ub + 0.006, 0.892],
            [ub - 0.010, 0.862],
        ], C_GOLD, MS_GOLD);
    }
    // Traditional Phnek Touk (Boat Eye) at u = 0.855, v = 0.862 (bow side cheek)
    const eyeU = 0.855, eyeV = 0.862;
    // Gold almond eye frame + swept tail
    tex.fillPolyUV([
        [eyeU - 0.050, eyeV],
        [eyeU - 0.012, eyeV + 0.032],
        [eyeU + 0.032, eyeV + 0.018],
        [eyeU + 0.055, eyeV],
        [eyeU + 0.032, eyeV - 0.018],
        [eyeU - 0.012, eyeV - 0.032],
    ], C_GOLD, MS_GOLD);
    // Black outer liner
    tex.fillPolyUV([
        [eyeU - 0.041, eyeV],
        [eyeU - 0.010, eyeV + 0.024],
        [eyeU + 0.026, eyeV + 0.013],
        [eyeU + 0.044, eyeV],
        [eyeU + 0.026, eyeV - 0.013],
        [eyeU - 0.010, eyeV - 0.024],
    ], C_BLACK, MS_PAINT);
    // White sclera
    tex.fillPolyUV([
        [eyeU - 0.034, eyeV],
        [eyeU - 0.008, eyeV + 0.019],
        [eyeU + 0.022, eyeV + 0.010],
        [eyeU + 0.036, eyeV],
        [eyeU + 0.022, eyeV - 0.010],
        [eyeU - 0.008, eyeV - 0.019],
    ], C_IVORY, MS_PAINT);
    // Blue/amber iris & black pupil & white glint
    tex.fillCircleUV(eyeU + 0.003, eyeV, 0.015, 0.017, C_BLUE, MS_PAINT);
    tex.fillCircleUV(eyeU + 0.004, eyeV, 0.0085, 0.010, C_BLACK, MS_PAINT);
    tex.fillCircleUV(eyeU + 0.008, eyeV + 0.005, 0.003, 0.0035, C_IVORY, MS_PAINT);
    // Bow tip gold flame forward of eye
    tex.fillPolyUV([
        [0.915, 0.840],
        [0.968, 0.862],
        [0.915, 0.884],
        [0.928, 0.862],
    ], C_GOLD, MS_GOLD);

    // Upper Sheer Gold Trim Rail (v: 0.912..0.942)
    tex.fillRectUV(0.01, 0.912, 0.99, 0.942, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.01, 0.935, 0.99, 0.942, C_GOLD_DARK, MS_GOLD);
    // Tiny Kbach tooth motif along top gold rail
    for (let i = 0; i < 44; i++) {
        const u = 0.02 + (i + 0.5) * (0.96 / 44);
        tex.fillDiamondUV(u, 0.924, 0.005, 0.006, C_RED_DEEP, MS_PAINT);
    }

    // Outer & Top Gunwale Cap Wood (v: 0.942..0.99)
    tex.addWoodPlanks(0.01, 0.942, 0.99, 0.99, 2, C_DARK_WOOD, C_SEAM_WOOD, MS_SATIN_WOOD, true);

    // ------------------------------------------------------------------------
    // REGION 2: Interior Wooden Hull, Floor Planks & Fore/Aft Decks (u: 0.01..0.99, v: 0.33..0.59)
    // ------------------------------------------------------------------------
    // Main floor & inner hull planks (v: 0.41..0.59)
    tex.addWoodPlanks(0.01, 0.41, 0.99, 0.59, 9, C_MID_WOOD, C_SEAM_WOOD, MS_MATTE_WOOD, true);
    // Center keel plank stripe (v: 0.485..0.515) slightly darker warm teak
    tex.addWoodPlanks(0.01, 0.485, 0.99, 0.515, 1, [82, 43, 21, 255], C_SEAM_WOOD, MS_MATTE_WOOD, true);

    // Structural ribs & fore/aft deck wood (v: 0.33..0.41)
    tex.addWoodPlanks(0.01, 0.33, 0.72, 0.41, 4, C_DARK_WOOD, C_SEAM_WOOD, MS_SATIN_WOOD, true);
    // Fore/aft deck decorative gold-bordered red center inlay strip (u: 0.73..0.99, v: 0.33..0.41)
    tex.fillRectUV(0.73, 0.33, 0.99, 0.41, C_RED, MS_PAINT);
    tex.fillRectUV(0.73, 0.335, 0.99, 0.348, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.73, 0.392, 0.99, 0.405, C_GOLD, MS_GOLD);
    for (let i = 0; i < 5; i++) {
        tex.fillDiamondUV(0.76 + i * 0.05, 0.37, 0.016, 0.018, C_GOLD, MS_GOLD);
        tex.fillDiamondUV(0.76 + i * 0.05, 0.37, 0.008, 0.009, C_BLUE, MS_PAINT);
    }

    // ------------------------------------------------------------------------
    // REGION 3: Seats & Cushions (u: 0.01..0.49, v: 0.16..0.31)
    // ------------------------------------------------------------------------
    // Bench wood (u: 0.01..0.25)
    tex.addWoodPlanks(0.01, 0.16, 0.25, 0.31, 4, C_LIGHT_WOOD, C_SEAM_WOOD, MS_SATIN_WOOD, true);
    // Crimson Cushion with Gold Khmer Border (u: 0.27..0.49, v: 0.16..0.31)
    tex.fillRectUV(0.27, 0.16, 0.49, 0.31, C_RED, MS_CUSHION);
    tex.fillRectUV(0.275, 0.165, 0.485, 0.180, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.275, 0.290, 0.485, 0.305, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.275, 0.165, 0.290, 0.305, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.470, 0.165, 0.485, 0.305, C_GOLD, MS_GOLD);
    tex.fillDiamondUV(0.38, 0.235, 0.055, 0.042, C_GOLD, MS_GOLD);
    tex.fillDiamondUV(0.38, 0.235, 0.032, 0.024, C_BLUE, MS_CUSHION);
    tex.fillDiamondUV(0.38, 0.235, 0.014, 0.010, C_GOLD_BRIGHT, MS_GOLD);

    // ------------------------------------------------------------------------
    // REGION 4: Naga Head, Crown, Stern Tail Swatches (u: 0.51..0.99, v: 0.16..0.31)
    // ------------------------------------------------------------------------
    // Gold (u: 0.51..0.63)
    tex.fillRectUV(0.51, 0.16, 0.63, 0.31, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.51, 0.16, 0.63, 0.195, C_GOLD_DARK, MS_GOLD);
    tex.fillRectUV(0.51, 0.275, 0.63, 0.31, C_GOLD_BRIGHT, MS_GOLD);
    for (let i = 0; i < 3; i++) {
        tex.fillDiamondUV(0.53 + i * 0.04, 0.235, 0.014, 0.022, C_GOLD_DARK, MS_GOLD);
    }

    // Crimson Red (u: 0.635..0.75)
    tex.fillRectUV(0.635, 0.16, 0.75, 0.31, C_RED, MS_PAINT);
    tex.fillRectUV(0.635, 0.16, 0.75, 0.19, C_RED_DEEP, MS_PAINT);
    tex.fillDiamondUV(0.692, 0.235, 0.026, 0.034, C_GOLD, MS_GOLD);

    // Royal Blue (u: 0.755..0.84)
    tex.fillRectUV(0.755, 0.16, 0.84, 0.31, C_BLUE, MS_PAINT);
    tex.fillRectUV(0.755, 0.16, 0.84, 0.19, C_BLUE_DEEP, MS_PAINT);
    tex.fillDiamondUV(0.797, 0.235, 0.018, 0.028, C_TEAL_ACCENT, MS_PAINT);

    // Ivory / Fangs (u: 0.845..0.90)
    tex.fillRectUV(0.845, 0.16, 0.90, 0.31, C_IVORY, [0, 0, 0, 145]);

    // Naga Eye (u: 0.905..0.99, v: 0.16..0.31)
    tex.fillRectUV(0.905, 0.16, 0.99, 0.31, C_GOLD_DARK, MS_GOLD);
    tex.fillCircleUV(0.9475, 0.235, 0.036, 0.056, C_AMBER, MS_GOLD);
    tex.fillCircleUV(0.9475, 0.235, 0.021, 0.034, C_BLACK, MS_PAINT);
    tex.fillCircleUV(0.955, 0.252, 0.008, 0.012, C_IVORY, MS_PAINT);

    // ------------------------------------------------------------------------
    // REGION 5: Paddles (u: 0.01..0.99, v: 0.01..0.14)
    // ------------------------------------------------------------------------
    // Shaft & T-grip wood (u: 0.01..0.48)
    tex.addWoodPlanks(0.01, 0.01, 0.48, 0.14, 3, C_LIGHT_WOOD, C_SEAM_WOOD, MS_SATIN_WOOD, false);
    // Gold grip collar bands
    tex.fillRectUV(0.01, 0.095, 0.48, 0.115, C_GOLD, MS_GOLD);
    tex.fillRectUV(0.01, 0.030, 0.48, 0.045, C_RED, MS_PAINT);

    // Painted Paddle Blade (u: 0.51..0.99, v mapped along blade: v=0.01 tip -> v=0.14 neck)
    tex.addWoodPlanks(0.51, 0.01, 0.99, 0.14, 4, C_MID_WOOD, C_SEAM_WOOD, MS_SATIN_WOOD, false);
    // Neck collar
    tex.fillRectUV(0.51, 0.122, 0.99, 0.140, C_GOLD, MS_GOLD);
    // Crimson V chevron near blade center
    tex.fillRectUV(0.51, 0.055, 0.99, 0.088, C_RED, MS_PAINT);
    tex.fillRectUV(0.51, 0.084, 0.99, 0.093, C_GOLD, MS_GOLD);
    // Royal blue lower blade & gold tip
    tex.fillRectUV(0.51, 0.018, 0.99, 0.052, C_BLUE, MS_PAINT);
    tex.fillRectUV(0.51, 0.010, 0.99, 0.022, C_GOLD, MS_GOLD);

    const albedoPath = path.join(TEX_DIR, 'OmTouk_Boat_Albedo.png');
    const msPath = path.join(TEX_DIR, 'OmTouk_Boat_MetallicSmoothness.png');
    fs.writeFileSync(albedoPath, encodePNG(S, S, tex.albedo));
    fs.writeFileSync(msPath, encodePNG(S, S, tex.metalSmooth));
    console.log(`[Textures] Wrote ${albedoPath} and ${msPath} (${S}x${S})`);
}

// ============================================================================
// 3. 3D VECTOR & MESH BUILDER UTILITIES
// ============================================================================

const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
const scale = (a, s) => [a[0] * s, a[1] * s, a[2] * s];
const lerp = (a, b, t) => a + (b - a) * t;
const lerp3 = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
const cross = (a, b) => [
    a[1] * b[2] - a[2] * b[1],
    a[2] * b[0] - a[0] * b[2],
    a[0] * b[1] - a[1] * b[0],
];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
function norm(v) {
    const l = Math.hypot(v[0], v[1], v[2]);
    return l > 1e-8 ? [v[0] / l, v[1] / l, v[2] / l] : [0, 1, 0];
}

// Solid UV swatches inside Region 3/4/5
const UV_PATCH = {
    GOLD:         [0.54, 0.21, 0.60, 0.27],
    RED:          [0.65, 0.19, 0.73, 0.28],
    BLUE:         [0.77, 0.19, 0.82, 0.28],
    IVORY:        [0.86, 0.18, 0.89, 0.29],
    EYE:          [0.91, 0.17, 0.985, 0.30],
    DARK_WOOD:    [0.05, 0.35, 0.68, 0.40],
    MID_WOOD:     [0.05, 0.43, 0.95, 0.56],
    DECK_INLAY:   [0.74, 0.34, 0.98, 0.40],
    BENCH_WOOD:   [0.03, 0.18, 0.23, 0.29],
    CUSHION:      [0.275, 0.165, 0.485, 0.305],
    PADDLE_SHAFT: [0.03, 0.02, 0.46, 0.13],
    PADDLE_BLADE: [0.53, 0.012, 0.97, 0.138],
};

class MeshBuilder {
    constructor(name, lclTranslation = [0, 0, 0], lclRotation = [0, 0, 0]) {
        this.name = name;
        this.lclTranslation = lclTranslation;
        this.lclRotation = lclRotation; // degrees XYZ
        this.positions = []; // flat array of [x, y, z]
        this.tris = [];      // array of { i0, i1, i2, n, uv0, uv1, uv2 }
    }

    addVert(p) {
        const idx = this.positions.length;
        this.positions.push([p[0], p[1], p[2]]);
        return idx;
    }

    /**
     * Adds triangle in Unity winding (clockwise when looking from front/outside?
     * Wait: in Unity left-handed coords, CCW from outside or CW from outside?
     * Let's keep standard right-handed math: (p1 - p0) x (p2 - p0) = outward normal in RH,
     * AND when writing FBX (which is right-handed with x_fbx = -x_unity),
     * let's compute exact Unity-space outward normal AND convert cleanly to FBX!).
     *
     * Here in Unity-space (X right, Y up, Z forward = LEFT-HANDED):
     * Cross(p1 - p0, p2 - p0) points OUTWARD for CLOCKWISE winding when viewed from outside!
     * Let's verify: p0=(0,0,0), p1=(0,1,0), p2=(1,0,0) -> viewed from -Z (looking toward +Z):
     * p0 bottom-left, p1 top-left, p2 bottom-right -> CLOCKWISE!
     * And Cross(p1-p0, p2-p0) = (0,1,0) x (1,0,0) = (0, 0, -1) -> points toward -Z (OUTWARD toward viewer)!
     * YES! In Unity (left-handed), CW winding from outside gives Cross(p1-p0, p2-p0) = OUTWARD normal!
     */
    addTriIdx(i0, i1, i2, uv0, uv1, uv2) {
        const p0 = this.positions[i0], p1 = this.positions[i1], p2 = this.positions[i2];
        const cr = cross(sub(p1, p0), sub(p2, p0));
        if (Math.hypot(cr[0], cr[1], cr[2]) < 1e-10) return;
        this.tris.push({ i0, i1, i2, n: norm(cr), uv0, uv1, uv2 });
    }

    addQuadIdx(i0, i1, i2, i3, uv0, uv1, uv2, uv3) {
        this.addTriIdx(i0, i1, i2, uv0, uv1, uv2);
        this.addTriIdx(i0, i2, i3, uv0, uv2, uv3);
    }

    addTri(p0, p1, p2, uv0, uv1, uv2) {
        const i0 = this.addVert(p0), i1 = this.addVert(p1), i2 = this.addVert(p2);
        this.addTriIdx(i0, i1, i2, uv0, uv1, uv2);
    }

    addQuad(p0, p1, p2, p3, uv0, uv1, uv2, uv3) {
        const i0 = this.addVert(p0), i1 = this.addVert(p1), i2 = this.addVert(p2), i3 = this.addVert(p3);
        this.addQuadIdx(i0, i1, i2, i3, uv0, uv1, uv2, uv3);
    }

    // Adds a convex box from minPt to maxPt mapped to a UV patch
    addBox(minPt, maxPt, patch) {
        const [x0, y0, z0] = minPt;
        const [x1, y1, z1] = maxPt;
        const [u0, v0, u1, v1] = patch;
        const uv = [[u0, v0], [u0, v1], [u1, v1], [u1, v0]];

        const p000 = this.addVert([x0, y0, z0]);
        const p100 = this.addVert([x1, y0, z0]);
        const p110 = this.addVert([x1, y1, z0]);
        const p010 = this.addVert([x0, y1, z0]);
        const p001 = this.addVert([x0, y0, z1]);
        const p101 = this.addVert([x1, y0, z1]);
        const p111 = this.addVert([x1, y1, z1]);
        const p011 = this.addVert([x0, y1, z1]);

        // CW from outside in Unity LH space:
        // Front (+Z): looking from +Z toward origin: left is +X, right is -X
        this.addQuadIdx(p101, p111, p011, p001, ...uv);
        // Back (-Z): looking from -Z toward origin: left is -X, right is +X
        this.addQuadIdx(p000, p010, p110, p100, ...uv);
        // Top (+Y): looking from +Y down: left is -X, top is +Z
        this.addQuadIdx(p010, p011, p111, p110, ...uv);
        // Bottom (-Y)
        this.addQuadIdx(p001, p000, p100, p101, ...uv);
        // Right (+X)
        this.addQuadIdx(p100, p110, p111, p101, ...uv);
        // Left (-X)
        this.addQuadIdx(p001, p011, p010, p000, ...uv);
    }

    /**
     * Sweeps a sequence of 3D cross-section rings (rings[r] = array of [x,y,z], closed or open).
     * Outward normal direction is verified against expected center/ring order!
     */
    addLoft(rings, closedRing, patch, uAlong = false, capStart = false, capEnd = false) {
        const R = rings.length;
        const C = rings[0].length;
        const [u0, v0, u1, v1] = patch;
        const grid = [];
        for (let r = 0; r < R; r++) {
            const row = [];
            for (let c = 0; c < C; c++) row.push(this.addVert(rings[r][c]));
            grid.push(row);
        }
        const segC = closedRing ? C : C - 1;
        for (let r = 0; r < R - 1; r++) {
            const tr0 = r / (R - 1), tr1 = (r + 1) / (R - 1);
            for (let c = 0; c < segC; c++) {
                const cNext = (c + 1) % C;
                const tc0 = c / segC, tc1 = (c + 1) / segC;
                const uvA = uAlong ? [lerp(u0, u1, tr0), lerp(v0, v1, tc0)] : [lerp(u0, u1, tc0), lerp(v0, v1, tr0)];
                const uvB = uAlong ? [lerp(u0, u1, tr0), lerp(v0, v1, tc1)] : [lerp(u0, u1, tc1), lerp(v0, v1, tr0)];
                const uvC = uAlong ? [lerp(u0, u1, tr1), lerp(v0, v1, tc1)] : [lerp(u0, u1, tc1), lerp(v0, v1, tr1)];
                const uvD = uAlong ? [lerp(u0, u1, tr1), lerp(v0, v1, tc0)] : [lerp(u0, u1, tc0), lerp(v0, v1, tr1)];
                this.addQuadIdx(grid[r][c], grid[r][cNext], grid[r + 1][cNext], grid[r + 1][c], uvA, uvB, uvC, uvD);
            }
        }
        const uc = (u0 + u1) * 0.5, vc = (v0 + v1) * 0.5;
        if (capStart && closedRing) {
            let cx = 0, cy = 0, cz = 0;
            for (const p of rings[0]) { cx += p[0]; cy += p[1]; cz += p[2]; }
            const ci = this.addVert([cx / C, cy / C, cz / C]);
            for (let c = 0; c < C; c++) {
                const cNext = (c + 1) % C;
                this.addTriIdx(ci, grid[0][cNext], grid[0][c], [uc, vc], [u1, v0], [u0, v0]);
            }
        }
        if (capEnd && closedRing) {
            let cx = 0, cy = 0, cz = 0;
            for (const p of rings[R - 1]) { cx += p[0]; cy += p[1]; cz += p[2]; }
            const ci = this.addVert([cx / C, cy / C, cz / C]);
            for (let c = 0; c < C; c++) {
                const cNext = (c + 1) % C;
                this.addTriIdx(ci, grid[R - 1][c], grid[R - 1][cNext], [uc, vc], [u0, v1], [u1, v1]);
            }
        }
    }

    bounds() {
        let min = [Infinity, Infinity, Infinity], max = [-Infinity, -Infinity, -Infinity];
        for (const p of this.positions) {
            for (let k = 0; k < 3; k++) {
                if (p[k] < min[k]) min[k] = p[k];
                if (p[k] > max[k]) max[k] = p[k];
            }
        }
        return { min, max, size: [max[0] - min[0], max[1] - min[1], max[2] - min[2]] };
    }
}

// ============================================================================
// 4. DESIGN PARAMETERS & HULL PROFILE FUNCTIONS
// ============================================================================

const SEATS_Z = [0.75, 0.00, -0.75]; // CrewSeat_01, CrewSeat_02, CrewSeat_03 (meters)

// Hull station span: -1.28 m (aft stem) to +1.16 m (fore stem)
const HULL_Z_MIN = -1.28;
const HULL_Z_MAX = 1.16;

function hullHalfWidth(z) {
    // Normalized s in [-1, 1] centered around -0.06m
    const s = Math.max(-1, Math.min(1, (z - (-0.06)) / 1.22));
    const core = Math.pow(Math.max(0, 1 - Math.pow(Math.abs(s), 2.7)), 0.65);
    // Max outer lip adds +0.014m, so core half-width = 0.336m -> total max width = 0.700m
    return Math.max(0.012, 0.336 * core);
}

function hullKeelY(z) {
    const s = (z - (-0.06)) / 1.22;
    return -0.150 + 0.145 * s * s + 0.055 * Math.pow(s, 4);
}

function hullSheerY(z) {
    const s = (z - (-0.06)) / 1.22;
    return 0.135 + 0.035 * s * s + 0.015 * Math.pow(s, 4);
}

// ============================================================================
// 5. BUILD MESH PARTS
// ============================================================================

function buildBoatHull() {
    const m = new MeshBuilder('Boat_Hull');

    // Longitudinal stations (inclusive of cockpit bulkheads at -0.96 and +0.94)
    const zStations = [
        -1.28, -1.20, -1.08, -0.96, // Aft decked prow (-1.28 to -0.96)
        -0.86, -0.75, -0.60, -0.45, -0.30, -0.15, 0.00, 0.15, 0.30, 0.45, 0.60, 0.75, 0.86, 0.94, // Open cockpit (-0.96 to +0.94)
        1.02, 1.10, 1.16 // Fore decked prow (+0.94 to +1.16)
    ];

    const COCKPIT_AFT = -0.96;
    const COCKPIT_FORE = 0.94;

    // Cross-section builder per station:
    // Returns 19 points from Port Inner Center -> Port Outer -> Keel -> Starboard Outer -> Starboard Inner Center
    // Actually let's separate Outer Hull (clean single continuous loft, UV mapped to Region 1!)
    // and Inner Cockpit + Fore/Aft Deck (UV mapped to Region 2 wood planks!).
    // Keeping Outer Hull & Inner Shell cleanly welded at the Gunwale Cap means 0 UV distortion and razor-sharp motifs!

    // --- A) OUTER HULL SHELL + GUNWALE LIP ---
    // Profile points (right/starboard half, mirrored for port):
    // 0: Keel Center (0, ky)                       -> v = 0.615
    // 1: Lower Chine (0.58*w, lerp(ky, sy, 0.24))  -> v = 0.695 (waterline start of blue)
    // 2: Mid Chine   (0.89*w, lerp(ky, sy, 0.56))  -> v = 0.790 (gold divider)
    // 3: Upper Sheer (0.98*w, sy - 0.026)          -> v = 0.912 (top of red band / gold trim)
    // 4: Lip Under   (w + 0.014, sy - 0.024)       -> v = 0.938
    // 5: Lip Outer   (w + 0.014, sy)               -> v = 0.962
    // 6: Lip Inner   (max(0.004, w - 0.036), sy)   -> v = 0.988
    const outerV = [0.615, 0.695, 0.795, 0.912, 0.938, 0.964, 0.988];

    function outerHalfProfile(z) {
        const w = hullHalfWidth(z);
        const ky = hullKeelY(z);
        const sy = hullSheerY(z);
        const lipW = z <= -1.24 || z >= 1.12 ? w + 0.005 : w + 0.014;
        const innerLipX = Math.max(0.003, w - 0.036);
        return [
            [0.0, ky],
            [0.58 * w, lerp(ky, sy, 0.24)],
            [0.89 * w, lerp(ky, sy, 0.56)],
            [0.98 * w, sy - 0.026],
            [lipW, sy - 0.022],
            [lipW, sy],
            [innerLipX, sy],
        ];
    }

    const outerPortIdx = [];
    const outerStbdIdx = [];
    for (let r = 0; r < zStations.length; r++) {
        const z = zStations[r];
        const half = outerHalfProfile(z);
        const pRow = [];
        const sRow = [];
        for (let c = 0; c < half.length; c++) {
            const [x, y] = half[c];
            sRow.push(m.addVert([x, y, z]));
            pRow.push(c === 0 ? sRow[0] : m.addVert([-x, y, z]));
        }
        outerStbdIdx.push(sRow);
        outerPortIdx.push(pRow);
    }

    for (let r = 0; r < zStations.length - 1; r++) {
        const u0 = lerp(0.02, 0.98, (zStations[r] - HULL_Z_MIN) / (HULL_Z_MAX - HULL_Z_MIN));
        const u1 = lerp(0.02, 0.98, (zStations[r + 1] - HULL_Z_MIN) / (HULL_Z_MAX - HULL_Z_MIN));
        for (let c = 0; c < outerV.length - 1; c++) {
            const va = outerV[c], vb = outerV[c + 1];
            // Starboard (+X): looking from +X: r->r+1 is +Z (left->right? looking from +X toward origin, +Z is LEFT, -Z is RIGHT!)
            // Wait: verify outward normal on Starboard:
            // p0=(sRow[r][c]), p1=(sRow[r][c+1]) (+Y up), p2=(sRow[r+1][c+1]) (+Z forward, +Y up)
            // p1 - p0 ≈ (0, +dy, 0); p2 - p0 ≈ (0, +dy, +dz)
            // Cross((0, +dy, 0), (0, +dy, +dz)) = (+dy*dz, 0, 0) -> points +X (OUTWARD on Starboard)!
            m.addQuadIdx(
                outerStbdIdx[r][c], outerStbdIdx[r][c + 1], outerStbdIdx[r + 1][c + 1], outerStbdIdx[r + 1][c],
                [u0, va], [u0, vb], [u1, vb], [u1, va]
            );

            // Port (-X): reverse winding so outward normal points -X!
            m.addQuadIdx(
                outerPortIdx[r][c], outerPortIdx[r + 1][c], outerPortIdx[r + 1][c + 1], outerPortIdx[r][c + 1],
                [u0, va], [u1, va], [u1, vb], [u0, vb]
            );
        }
    }

    // Close tiny bow & stern vertical stem end-caps cleanly
    function capEndStem(rIdx, isFore) {
        const s = outerStbdIdx[rIdx], p = outerPortIdx[rIdx];
        const uv = UV_PATCH.GOLD;
        const ua = [uv[0], uv[1]], ub = [uv[0], uv[3]], uc = [uv[2], uv[3]], ud = [uv[2], uv[1]];
        for (let c = 0; c < s.length - 1; c++) {
            if (c === 0) {
                // triangle from keel center p[0]==s[0] to s[1], p[1]
                if (isFore) m.addTriIdx(s[0], p[1], s[1], ua, ub, uc);
                else m.addTriIdx(s[0], s[1], p[1], ua, uc, ub);
            } else {
                if (isFore) m.addQuadIdx(p[c], p[c + 1], s[c + 1], s[c], ua, ub, uc, ud);
                else m.addQuadIdx(s[c], s[c + 1], p[c + 1], p[c], ua, ub, uc, ud);
            }
        }
    }
    capEndStem(0, false);
    capEndStem(zStations.length - 1, true);

    // --- B) OPEN COCKPIT INTERIOR (Z from -0.90 to +0.84) ---
    // Connect inner gunwale lip edge down along interior hull wall to flat wooden floor!
    const cockpitStations = zStations.filter(z => z >= COCKPIT_AFT - 1e-4 && z <= COCKPIT_FORE + 1e-4);
    const innerStbd = [], innerPort = [];
    const innerV = [0.585, 0.545, 0.515, 0.495]; // top-wall -> mid-wall -> floor-edge -> floor-center

    for (let r = 0; r < cockpitStations.length; r++) {
        const z = cockpitStations[r];
        const w = hullHalfWidth(z);
        const ky = hullKeelY(z);
        const sy = hullSheerY(z);
        const floorY = ky + 0.048;

        const pts = [
            [Math.max(0.01, w - 0.036), sy],                           // 0: inner rim top
            [Math.max(0.01, 0.87 * w - 0.032), lerp(floorY, sy, 0.54)], // 1: inner chine
            [Math.max(0.01, 0.52 * w - 0.022), floorY],                 // 2: floor side edge
            [0.0, floorY],                                              // 3: floor center
        ];
        const sRow = [], pRow = [];
        for (let c = 0; c < pts.length; c++) {
            sRow.push(m.addVert([pts[c][0], pts[c][1], z]));
            pRow.push(c === pts.length - 1 ? sRow[c] : m.addVert([-pts[c][0], pts[c][1], z]));
        }
        innerStbd.push(sRow);
        innerPort.push(pRow);
    }

    for (let r = 0; r < cockpitStations.length - 1; r++) {
        const u0 = lerp(0.04, 0.96, (cockpitStations[r] - COCKPIT_AFT) / (COCKPIT_FORE - COCKPIT_AFT));
        const u1 = lerp(0.04, 0.96, (cockpitStations[r + 1] - COCKPIT_AFT) / (COCKPIT_FORE - COCKPIT_AFT));
        for (let c = 0; c < 3; c++) {
            const va = innerV[c], vb = innerV[c + 1];
            // Starboard inner wall faces -X and +Y:
            // p0 = s[r][c] (top), p1 = s[r+1][c] (+Z, top), p2 = s[r+1][c+1] (+Z, lower), p3 = s[r][c+1] (lower)
            // Cross(p1-p0=(0,0,+dz), p2-p0=(-dx,-dy,+dz)) = (0+0, -dz*(-dx), 0) -> Wait:
            // (0,0,+dz) x (-dx, -dy, +dz) = (+dz*dy, -dz*dx, 0) -> WRONG! Wait:
            // i*(0 - (-dz*-dy)) = -dy*dz (faces -X!), j*(+dz*(-dx)) = -dx*dz? No! Wait:
            // On floor (dy=0, dx=-0.20, dz=+0.14): p1-p0=(0,0,+0.14), p2-p0=(-0.20,0,+0.14):
            // Cross = (0, 0.14*(-0.20), 0) = (0, -0.028, 0) -> DOWNWARD! So reverse it!
            // With p0=s[r][c], p1=s[r][c+1], p2=s[r+1][c+1], p3=s[r+1][c]:
            // (p1-p0)=(-0.20, -dy, 0) x (p2-p0)=(-0.20, -dy, +0.14) -> (-0.14*dy, +0.14*0.20, 0) -> (-X, +Y)! INWARD & UPWARD!
            m.addQuadIdx(
                innerStbd[r][c], innerStbd[r][c + 1], innerStbd[r + 1][c + 1], innerStbd[r + 1][c],
                [u0, va], [u0, vb], [u1, vb], [u1, va]
            );
            // Port inner wall faces +X and +Y: reverse!
            m.addQuadIdx(
                innerPort[r][c], innerPort[r + 1][c], innerPort[r + 1][c + 1], innerPort[r][c + 1],
                [u0, va], [u1, va], [u1, vb], [u0, vb]
            );
        }
    }

    // --- C) FORE DECK & AFT DECK CAPS (Enclosed tapered prow & stern decks) ---
    function buildDeckRange(zList, isFore) {
        const sRows = [], pRows = [];
        for (const z of zList) {
            const w = hullHalfWidth(z);
            const sy = hullSheerY(z);
            const innerX = Math.max(0.003, w - 0.036);
            // Slight crowned deck ridge along centerline
            const midX = innerX * 0.42;
            const deckEdgeY = sy - 0.006;
            const deckCenterY = sy + 0.012;
            const s0 = m.addVert([innerX, deckEdgeY, z]);
            const s1 = m.addVert([midX, deckCenterY - 0.003, z]);
            const ctr = m.addVert([0, deckCenterY, z]);
            const p1 = m.addVert([-midX, deckCenterY - 0.003, z]);
            const p0 = m.addVert([-innerX, deckEdgeY, z]);
            sRows.push([s0, s1, ctr]);
            pRows.push([p0, p1, ctr]);
        }
        const [du0, dv0, du1, dv1] = UV_PATCH.DARK_WOOD;
        const [iu0, iv0, iu1, iv1] = UV_PATCH.DECK_INLAY;
        for (let r = 0; r < zList.length - 1; r++) {
            const t0 = r / (zList.length - 1), t1 = (r + 1) / (zList.length - 1);
            // Outer wood deck strip (c=0..1)
            m.addQuadIdx(sRows[r][0], sRows[r][1], sRows[r + 1][1], sRows[r + 1][0],
                [lerp(du0, du1, t0), dv0], [lerp(du0, du1, t0), dv1], [lerp(du0, du1, t1), dv1], [lerp(du0, du1, t1), dv0]);
            m.addQuadIdx(pRows[r][0], pRows[r + 1][0], pRows[r + 1][1], pRows[r][1],
                [lerp(du0, du1, t0), dv0], [lerp(du0, du1, t1), dv0], [lerp(du0, du1, t1), dv1], [lerp(du0, du1, t0), dv1]);
            // Decorative inlaid center strip (c=1..2)
            m.addQuadIdx(sRows[r][1], sRows[r][2], sRows[r + 1][2], sRows[r + 1][1],
                [lerp(iu0, iu1, t0), iv0], [lerp(iu0, iu1, t0), (iv0 + iv1) * 0.5], [lerp(iu0, iu1, t1), (iv0 + iv1) * 0.5], [lerp(iu0, iu1, t1), iv0]);
            m.addQuadIdx(pRows[r][1], pRows[r + 1][1], pRows[r + 1][2], pRows[r][2],
                [lerp(iu0, iu1, t0), iv1], [lerp(iu0, iu1, t1), iv1], [lerp(iu0, iu1, t1), (iv0 + iv1) * 0.5], [lerp(iu0, iu1, t0), (iv0 + iv1) * 0.5]);
        }

        // Vertical cockpit bulkhead wall closing off the hollow under the deck!
        const bIdx = isFore ? 0 : zList.length - 1;
        const bz = zList[bIdx];
        const w = hullHalfWidth(bz);
        const ky = hullKeelY(bz);
        const sy = hullSheerY(bz);
        const floorY = ky + 0.048;
        const innerX = Math.max(0.01, w - 0.036);
        const wallX = Math.max(0.01, 0.52 * w - 0.022);
        const topY = sy + 0.012;
        const [wu0, wv0, wu1, wv1] = UV_PATCH.DARK_WOOD;
        const uv = [[wu0, wv0], [wu0, wv1], [wu1, wv1], [wu1, wv0]];
        if (isFore) {
            // Faces -Z (into cockpit)
            m.addQuad([-innerX, sy, bz], [-innerX * 0.4, topY, bz], [innerX * 0.4, topY, bz], [innerX, sy, bz], ...uv);
            m.addQuad([-wallX, floorY, bz], [-innerX, sy, bz], [innerX, sy, bz], [wallX, floorY, bz], ...uv);
        } else {
            // Faces +Z (into cockpit)
            m.addQuad([innerX, sy, bz], [innerX * 0.4, topY, bz], [-innerX * 0.4, topY, bz], [-innerX, sy, bz], ...uv);
            m.addQuad([wallX, floorY, bz], [innerX, sy, bz], [-innerX, sy, bz], [-wallX, floorY, bz], ...uv);
        }
    }

    buildDeckRange(zStations.filter(z => z <= COCKPIT_AFT + 1e-4), false);
    buildDeckRange(zStations.filter(z => z >= COCKPIT_FORE - 1e-4), true);

    // --- D) INTERIOR STRUCTURAL RIBS, KEEL WALKWAY & FOOTRESTS ---
    // Center keel batten along cockpit floor
    for (let i = 0; i < cockpitStations.length - 1; i++) {
        const za = cockpitStations[i], zb = cockpitStations[i + 1];
        const ya = hullKeelY(za) + 0.048, yb = hullKeelY(zb) + 0.048;
        const w = 0.036, h = 0.014;
        const [u0, v0, u1, v1] = UV_PATCH.DARK_WOOD;
        const uv = [[u0, v0], [u0, v1], [u1, v1], [u1, v0]];
        m.addQuad([-w, ya + h, za], [-w, ya + h, zb], [w, yb + h, zb], [w, yb + h, za], ...uv);
        m.addQuad([w, ya, za], [w, ya + h, za], [w, yb + h, zb], [w, yb, zb], ...uv);
        m.addQuad([-w, yb, zb], [-w, yb + h, zb], [-w, ya + h, za], [-w, ya, za], ...uv);
    }

    // 4 U-shaped interior structural wooden ribs (frames) clear of CrewSeats (-0.75, 0, +0.75)
    const ribZs = [-0.88, -0.38, 0.38, 0.88];
    for (const rz of ribZs) {
        const w = hullHalfWidth(rz);
        const ky = hullKeelY(rz);
        const sy = hullSheerY(rz);
        const fy = ky + 0.048;
        const hw = 0.013; // half thickness along Z
        const th = 0.016; // radial height proud of interior
        const xWall = Math.max(0.04, 0.76 * w - 0.042);
        const xFloor = Math.max(0.025, 0.24 * w);
        // Bottom crossbar across flat floor only (strictly inside outer hull shell)
        m.addBox([-xFloor, fy, rz - hw], [xFloor, fy + th, rz + hw], UV_PATCH.DARK_WOOD);
        // Left & right angled side ribs hugging the interior wall strictly above floor chine
        const [u0, v0, u1, v1] = UV_PATCH.DARK_WOOD;
        const uv = [[u0, v0], [u0, v1], [u1, v1], [u1, v0]];
        for (const side of [-1, 1]) {
            const x0 = side * (xFloor + 0.005), x1 = side * xWall;
            const y0 = fy + 0.014, y1 = lerp(fy, sy, 0.78);
            const inset = -side * th;
            const pA0 = [x0, y0, rz - hw], pA1 = [x1, y1, rz - hw];
            const pB0 = [x0 + inset, y0 + th, rz - hw], pB1 = [x1 + inset, y1, rz - hw];
            const qA0 = [x0, y0, rz + hw], qA1 = [x1, y1, rz + hw];
            const qB0 = [x0 + inset, y0 + th, rz + hw], qB1 = [x1 + inset, y1, rz + hw];
            if (side > 0) {
                m.addQuad(pB0, pB1, qB1, qB0, ...uv);
                m.addQuad(pA0, pA1, pB1, pB0, ...uv);
                m.addQuad(qB0, qB1, qA1, qA0, ...uv);
            } else {
                m.addQuad(qB0, qB1, pB1, pB0, ...uv);
                m.addQuad(pB0, pB1, pA1, pA0, ...uv);
                m.addQuad(qA0, qA1, qB1, qB0, ...uv);
            }
        }
    }

    // Gold decorative arch molding trims at fore & aft deck edges
    for (const tz of [COCKPIT_AFT, COCKPIT_FORE]) {
        const w = hullHalfWidth(tz) - 0.02;
        const sy = hullSheerY(tz);
        m.addBox([-w, sy - 0.002, tz - 0.014], [w, sy + 0.018, tz + 0.014], UV_PATCH.GOLD);
    }

    return m;
}

// Helper to create an octagonal ring in YZ plane or arbitrary frame along a 3D spine
function makeFrameRing(center, tangent, rx, ry, sides = 8, angleOffset = Math.PI / 8) {
    const t = norm(tangent);
    const upRef = Math.abs(dot(t, [0, 1, 0])) > 0.95 ? [0, 0, 1] : [0, 1, 0];
    const right = norm(cross(upRef, t));
    const up = norm(cross(t, right));
    const ring = [];
    for (let i = 0; i < sides; i++) {
        // Go CW around +t when viewed from +t? Wait: let's check loft winding!
        // In addLoft: grid[r][c], grid[r][c+1], grid[r+1][c+1], grid[r+1][c]
        // p1-p0 = ring direction; p2-p0 = +tangent.
        // Cross(ringDir, +tangent) = outward when ringDir goes CCW around +tangent in LH!
        // Wait: right=(1,0,0), up=(0,1,0), t=(0,0,1):
        // theta=0 -> +right; theta=pi/2 -> +up. ringDir = (0, +1, 0). Cross((0,1,0), (0,0,1)) = (+1, 0, 0) = +right (OUTWARD)!
        const th = angleOffset + (i / sides) * Math.PI * 2;
        const ox = Math.cos(th) * rx;
        const oy = Math.sin(th) * ry;
        ring.push([
            center[0] + right[0] * ox + up[0] * oy,
            center[1] + right[1] * ox + up[1] * oy,
            center[2] + right[2] * ox + up[2] * oy,
        ]);
    }
    return ring;
}

function buildNagaHead() {
    // Origin at (0, 0.160, 1.12) so child sits cleanly at bow joint, reaching Z=+1.500m, Y=+0.250m
    const pivot = [0, 0.160, 1.12];
    const m = new MeshBuilder('Boat_NagaHead', pivot);
    const toLocal = (p) => [p[0] - pivot[0], p[1] - pivot[1], p[2] - pivot[2]];

    // 1. Sweeping Naga Neck (Z = +1.08 .. +1.28)
    const neckPts = [
        { p: [0, 0.162, 1.08], rx: 0.056, ry: 0.040 },
        { p: [0, 0.175, 1.15], rx: 0.062, ry: 0.048 },
        { p: [0, 0.190, 1.22], rx: 0.058, ry: 0.050 },
        { p: [0, 0.196, 1.28], rx: 0.066, ry: 0.052 },
    ];
    const neckRings = neckPts.map((s, i) => {
        const prev = neckPts[Math.max(0, i - 1)].p;
        const next = neckPts[Math.min(neckPts.length - 1, i + 1)].p;
        return makeFrameRing(toLocal(s.p), sub(next, prev), s.rx, s.ry, 8);
    });
    m.addLoft(neckRings, true, UV_PATCH.RED, false, true, true);

    // Two stepped Khmer Gold Collar Rings around neck
    for (const [cz, cy, rx, ry] of [[1.145, 0.173, 0.070, 0.054], [1.205, 0.187, 0.067, 0.056]]) {
        const cRings = [
            makeFrameRing(toLocal([0, cy - 0.004, cz - 0.015]), [0, 0.22, 1], rx, ry, 8),
            makeFrameRing(toLocal([0, cy, cz]), [0, 0.22, 1], rx + 0.008, ry + 0.007, 8),
            makeFrameRing(toLocal([0, cy + 0.004, cz + 0.015]), [0, 0.22, 1], rx, ry, 8),
        ];
        m.addLoft(cRings, true, UV_PATCH.GOLD, false, true, true);
    }

    // Ceremonial Blue Bow Ribbon Wings flanking neck base
    for (const side of [-1, 1]) {
        const rRings = [
            makeFrameRing(toLocal([side * 0.055, 0.172, 1.15]), [side * 0.4, -0.2, -1], 0.011, 0.022, 4, Math.PI / 4),
            makeFrameRing(toLocal([side * 0.082, 0.162, 1.07]), [side * 0.2, -0.2, -1], 0.008, 0.017, 4, Math.PI / 4),
            makeFrameRing(toLocal([side * 0.092, 0.148, 0.99]), [0, -0.3, -1], 0.003, 0.007, 4, Math.PI / 4),
        ];
        m.addLoft(rRings, true, UV_PATCH.BLUE, false, true, true);
    }

    // 2. Sculpted Naga Cranium & Upper Snout (extending to Z=+1.500m, Y=+0.244m)
    const snoutPts = [
        { p: [0, 0.198, 1.25], rx: 0.076, ry: 0.044 }, // Cranium back
        { p: [0, 0.200, 1.32], rx: 0.070, ry: 0.040 }, // Cheek / eye ridge
        { p: [0, 0.196, 1.39], rx: 0.050, ry: 0.030 }, // Snout bridge
        { p: [0, 0.206, 1.45], rx: 0.036, ry: 0.022 }, // Upturned muzzle
        { p: [0, 0.228, 1.49], rx: 0.022, ry: 0.016 }, // Curled Naga nose
        { p: [0, 0.242, 1.50], rx: 0.006, ry: 0.006 }, // Nose tip at exact Z=+1.500m!
    ];
    const snoutRings = snoutPts.map((s, i) => {
        const prev = snoutPts[Math.max(0, i - 1)].p;
        const next = snoutPts[Math.min(snoutPts.length - 1, i + 1)].p;
        return makeFrameRing(toLocal(s.p), sub(next, prev), s.rx, s.ry, 8);
    });
    m.addLoft(snoutRings, true, UV_PATCH.GOLD, false, true, true);

    // Crimson Snout Ridge Crest along top of muzzle
    const ridgePts = [
        { p: [0, 0.228, 1.28], rx: 0.018, ry: 0.012 },
        { p: [0, 0.225, 1.36], rx: 0.016, ry: 0.014 },
        { p: [0, 0.232, 1.44], rx: 0.012, ry: 0.014 },
        { p: [0, 0.247, 1.48], rx: 0.004, ry: 0.005 },
    ];
    const ridgeRings = ridgePts.map((s, i) => {
        const prev = ridgePts[Math.max(0, i - 1)].p;
        const next = ridgePts[Math.min(ridgePts.length - 1, i + 1)].p;
        return makeFrameRing(toLocal(s.p), sub(next, prev), s.rx, s.ry, 6);
    });
    m.addLoft(ridgeRings, true, UV_PATCH.RED, false, true, true);

    // 3. Open Lower Jaw + Chin Scroll
    const jawPts = [
        { p: [0, 0.165, 1.26], rx: 0.054, ry: 0.020 },
        { p: [0, 0.148, 1.34], rx: 0.042, ry: 0.016 },
        { p: [0, 0.140, 1.41], rx: 0.028, ry: 0.012 },
        { p: [0, 0.146, 1.445], rx: 0.013, ry: 0.009 },
    ];
    const jawRings = jawPts.map((s, i) => {
        const prev = jawPts[Math.max(0, i - 1)].p;
        const next = jawPts[Math.min(jawPts.length - 1, i + 1)].p;
        return makeFrameRing(toLocal(s.p), sub(next, prev), s.rx, s.ry, 6);
    });
    m.addLoft(jawRings, true, UV_PATCH.GOLD, false, true, true);

    // Crimson Mouth Tongue / Interior Accent
    m.addBox(toLocal([-0.024, 0.158, 1.31]), toLocal([0.024, 0.176, 1.39]), UV_PATCH.RED);

    // 4. Stylized Ivory Fangs (2 upper + 2 lower)
    for (const side of [-1, 1]) {
        const fx = side * 0.026;
        const uFang = [
            makeFrameRing(toLocal([fx, 0.186, 1.405]), [0, -1, 0.2], 0.009, 0.009, 4, Math.PI / 4),
            makeFrameRing(toLocal([fx, 0.156, 1.412]), [0, -1, 0.2], 0.0018, 0.0018, 4, Math.PI / 4),
        ];
        m.addLoft(uFang, true, UV_PATCH.IVORY, false, true, true);
        const lFang = [
            makeFrameRing(toLocal([fx * 0.85, 0.148, 1.395]), [0, 1, 0.1], 0.007, 0.007, 4, Math.PI / 4),
            makeFrameRing(toLocal([fx * 0.85, 0.168, 1.398]), [0, 1, 0.1], 0.0015, 0.0015, 4, Math.PI / 4),
        ];
        m.addLoft(lFang, true, UV_PATCH.IVORY, false, true, true);
    }

    // 5. Fanned Khmer Naga Crown / Hood (Phlet Neak) — 5 faceted rays (max Y = +0.250m)
    const rayAngles = [-42, -21, 0, 21, 42];
    const rayHeights = [0.056, 0.064, 0.072, 0.064, 0.056];
    const crownBase = [0, 0.200, 1.265];
    for (let k = 0; k < rayAngles.length; k++) {
        const ang = rayAngles[k] * Math.PI / 180;
        const dir = norm([Math.sin(ang) * 0.78, Math.cos(ang) * 0.80, -0.54]);
        const len = rayHeights[k];
        const p0 = add(crownBase, [Math.sin(ang) * 0.026, 0.003, 0]);
        const p1 = add(p0, scale(dir, len * 0.55));
        const p2 = add(p0, scale(dir, len));
        // Clamp crown max Y to exact 0.250m per shared specification
        p2[1] = Math.min(0.250, p2[1]);
        const rGold = [
            makeFrameRing(toLocal(p0), dir, 0.017, 0.009, 4, 0),
            makeFrameRing(toLocal(p1), dir, 0.020, 0.010, 4, 0),
            makeFrameRing(toLocal(p2), dir, 0.003, 0.003, 4, 0),
        ];
        m.addLoft(rGold, true, k % 2 === 0 ? UV_PATCH.GOLD : UV_PATCH.RED, false, true, true);
    }

    // 6. Faceted Naga Eyes + Brow Ridges
    for (const side of [-1, 1]) {
        const eyeC = toLocal([side * 0.068, 0.204, 1.325]);
        const ex = 0.008, ey = 0.013, ez = 0.018;
        const [u0, v0, u1, v1] = UV_PATCH.EYE;
        const uc = (u0 + u1) * 0.5, vc = (v0 + v1) * 0.5;
        const tip = [eyeC[0] + side * ex, eyeC[1], eyeC[2]];
        const top = [eyeC[0], eyeC[1] + ey, eyeC[2]];
        const bot = [eyeC[0], eyeC[1] - ey, eyeC[2]];
        const fwd = [eyeC[0], eyeC[1], eyeC[2] + ez];
        const bck = [eyeC[0], eyeC[1], eyeC[2] - ez];
        if (side > 0) {
            m.addTri(tip, top, fwd, [uc, vc], [uc, v1], [u1, vc]);
            m.addTri(tip, fwd, bot, [uc, vc], [u1, vc], [uc, v0]);
            m.addTri(tip, bot, bck, [uc, vc], [uc, v0], [u0, vc]);
            m.addTri(tip, bck, top, [uc, vc], [u0, vc], [uc, v1]);
        } else {
            m.addTri(tip, fwd, top, [uc, vc], [u1, vc], [uc, v1]);
            m.addTri(tip, bot, fwd, [uc, vc], [uc, v0], [u1, vc]);
            m.addTri(tip, bck, bot, [uc, vc], [u0, vc], [uc, v0]);
            m.addTri(tip, top, bck, [uc, vc], [uc, v1], [u0, vc]);
        }

        const browPts = [
            makeFrameRing(toLocal([side * 0.064, 0.220, 1.34]), [side * 0.3, 0.32, -1], 0.009, 0.007, 4, Math.PI / 4),
            makeFrameRing(toLocal([side * 0.080, 0.230, 1.27]), [side * 0.3, 0.32, -1], 0.007, 0.006, 4, Math.PI / 4),
            makeFrameRing(toLocal([side * 0.088, 0.236, 1.22]), [side * 0.3, 0.32, -1], 0.002, 0.002, 4, Math.PI / 4),
        ];
        m.addLoft(browPts, true, UV_PATCH.GOLD, false, true, true);
    }

    return m;
}

function buildSternTail() {
    // Origin at (0, 0.165, -1.24), extending to exact Z = -1.500m, Y = +0.250m
    const pivot = [0, 0.165, -1.24];
    const m = new MeshBuilder('Boat_SternTail', pivot);
    const toLocal = (p) => [p[0] - pivot[0], p[1] - pivot[1], p[2] - pivot[2]];

    // Upturned pointed Khmer stern horn
    const tailPts = [
        { p: [0, 0.165, -1.22], rx: 0.044, ry: 0.032 },
        { p: [0, 0.180, -1.30], rx: 0.040, ry: 0.030 },
        { p: [0, 0.204, -1.38], rx: 0.028, ry: 0.022 },
        { p: [0, 0.228, -1.45], rx: 0.015, ry: 0.013 },
        { p: [0, 0.250, -1.50], rx: 0.003, ry: 0.003 }, // Exact Z=-1.500m, Y=+0.250m!
    ];
    const tailRings = tailPts.map((s, i) => {
        const prev = tailPts[Math.max(0, i - 1)].p;
        const next = tailPts[Math.min(tailPts.length - 1, i + 1)].p;
        return makeFrameRing(toLocal(s.p), sub(next, prev), s.rx, s.ry, 6);
    });
    m.addLoft(tailRings, true, UV_PATCH.RED, false, true, true);

    // Gold base collar & tip ornament
    for (const [tz, ty, rx, ry] of [[-1.26, 0.172, 0.050, 0.038], [-1.43, 0.222, 0.022, 0.018]]) {
        const cRings = [
            makeFrameRing(toLocal([0, ty - 0.004, tz + 0.014]), [0, 0.32, -1], rx, ry, 6),
            makeFrameRing(toLocal([0, ty, tz]), [0, 0.32, -1], rx + 0.006, ry + 0.006, 6),
            makeFrameRing(toLocal([0, ty + 0.004, tz - 0.014]), [0, 0.32, -1], rx, ry, 6),
        ];
        m.addLoft(cRings, true, UV_PATCH.GOLD, false, true, true);
    }

    // Ceremonial gold & blue trailing ribbon streamers
    for (const side of [-1, 1]) {
        const rib = [
            makeFrameRing(toLocal([side * 0.034, 0.184, -1.32]), [side * 0.25, -0.2, -1], 0.008, 0.018, 4, Math.PI / 4),
            makeFrameRing(toLocal([side * 0.052, 0.168, -1.40]), [side * 0.15, -0.25, -1], 0.006, 0.016, 4, Math.PI / 4),
            makeFrameRing(toLocal([side * 0.058, 0.148, -1.47]), [0, -0.35, -1], 0.002, 0.007, 4, Math.PI / 4),
        ];
        m.addLoft(rib, true, side > 0 ? UV_PATCH.GOLD : UV_PATCH.BLUE, false, true, true);
    }

    return m;
}

function buildSeat(name, zCenter) {
    // Crew anchor & top cushion surface at exact (0, 0.12, zCenter) facing +Z!
    const seatTopY = 0.120;
    const m = new MeshBuilder(name, [0, seatTopY, zCenter]);

    // Calculate inner cockpit span at this Z station
    const hw = hullHalfWidth(zCenter);
    const spanHalf = Math.max(0.14, hw - 0.044);
    const plankHalfD = 0.072; // 14.4 cm deep bench
    const plankThick = 0.020;
    const padThick = 0.012;

    // Cushion top at local y = 0.000 (world y = +0.120m); wood bench directly underneath (-0.032 to -0.012)
    m.addBox([-spanHalf, -padThick - plankThick, -plankHalfD], [spanHalf, -padThick, plankHalfD], UV_PATCH.BENCH_WOOD);

    // Under-bench side mounting cleats tucked well inside the slanted inner wall
    const cleatW = 0.022;
    const cleatInset = 0.042;
    m.addBox([-spanHalf + cleatInset, -padThick - plankThick - 0.012, -plankHalfD * 0.6], [-spanHalf + cleatInset + cleatW, -padThick - plankThick, plankHalfD * 0.6], UV_PATCH.DARK_WOOD);
    m.addBox([spanHalf - cleatInset - cleatW, -padThick - plankThick - 0.012, -plankHalfD * 0.6], [spanHalf - cleatInset, -padThick - plankThick, plankHalfD * 0.6], UV_PATCH.DARK_WOOD);

    // Traditional crimson & gold-bordered crew cushion pad centered on top (top at local Y = 0)
    const padHalfW = Math.min(0.110, spanHalf * 0.56);
    const padHalfD = 0.062;
    m.addBox([-padHalfW, -padThick, -padHalfD], [padHalfW, 0.0, padHalfD], UV_PATCH.CUSHION);

    return m;
}

function buildPaddle(name, side, zStation) {
    // Local pivot (0, 0, 0) at top hand-grip center!
    // Total length = 0.78m, angled rx=66 deg aft and rz=side*16 deg outward so:
    // - Top grip stays <= +0.245m (below highest hull point +0.25m)
    // - Blade tip stays >= -0.075m (above lowest hull point -0.15m) and Z >= -1.36m (inside -1.50m)
    const rx = 66;
    const rz = side * 16;
    const m = new MeshBuilder(name, [side * 0.21, 0.232, zStation + 0.04], [rx, 0, rz]);

    // 1. T-Grip Handle centered at local (0, 0, 0)
    const gripHalfW = 0.048;
    const gripR = 0.012;
    const gripRings = [
        makeFrameRing([-gripHalfW, 0, 0], [1, 0, 0], gripR * 0.85, gripR * 0.85, 6),
        makeFrameRing([0, 0, 0], [1, 0, 0], gripR, gripR, 6),
        makeFrameRing([gripHalfW, 0, 0], [1, 0, 0], gripR * 0.85, gripR * 0.85, 6),
    ];
    m.addLoft(gripRings, true, UV_PATCH.PADDLE_SHAFT, true, true, true);

    // 2. Slender Wooden Shaft from y = 0 down to y = -0.49m
    const shaftRings = [
        makeFrameRing([0, 0.0, 0], [0, -1, 0], 0.011, 0.011, 6),
        makeFrameRing([0, -0.45, 0], [0, -1, 0], 0.010, 0.010, 6),
        makeFrameRing([0, -0.49, 0], [0, -1, 0], 0.014, 0.009, 6),
    ];
    m.addLoft(shaftRings, true, UV_PATCH.PADDLE_SHAFT, false, true, false);

    // 3. Leaf/Teardrop Khmer Paddle Blade from y = -0.49m down to y = -0.78m
    const bladeStations = [
        { y: -0.49, w: 0.015, t: 0.009 },
        { y: -0.54, w: 0.042, t: 0.008 },
        { y: -0.61, w: 0.058, t: 0.007 },
        { y: -0.70, w: 0.052, t: 0.006 },
        { y: -0.755, w: 0.028, t: 0.005 },
        { y: -0.780, w: 0.004, t: 0.003 },
    ];
    const bladeRings = bladeStations.map(s => [
        [s.w, s.y, 0],
        [0, s.y, s.t],
        [-s.w, s.y, 0],
        [0, s.y, -s.t],
    ]);
    const [bu0, bv0, bu1, bv1] = UV_PATCH.PADDLE_BLADE;
    m.addLoft(bladeRings, true, [bu0, bv1, bu1, bv0], false, false, true);

    return m;
}

function buildColliderHull() {
    // Ultra-clean 7-station convex octagonal hull envelope (~96 tris)
    // Encloses main hull body (3.00 x 0.70 x 0.30 m) cleanly without protruding paddles or fragile crest tips.
    const m = new MeshBuilder('Boat_Collider');
    const colStations = [-1.45, -1.18, -0.70, 0.00, 0.70, 1.16, 1.45];
    const colRings = colStations.map(z => {
        const hw = Math.max(0.025, z < -1.25 || z > 1.14 ? 0.055 : hullHalfWidth(z) + 0.014);
        const ky = z < -1.25 || z > 1.14 ? 0.10 : hullKeelY(z);
        const sy = z < -1.25 || z > 1.14 ? 0.25 : hullSheerY(z) + 0.015;
        return [
            [0, ky, z],
            [0.62 * hw, lerp(ky, sy, 0.25), z],
            [hw, lerp(ky, sy, 0.65), z],
            [0.92 * hw, sy, z],
            [-0.92 * hw, sy, z],
            [-hw, lerp(ky, sy, 0.65), z],
            [-0.62 * hw, lerp(ky, sy, 0.25), z],
        ];
    });
    m.addLoft(colRings, true, UV_PATCH.DARK_WOOD, false, true, true);
    return m;
}

// ============================================================================
// 6. ASCII FBX 7.4 EXPORTER
// ============================================================================

/**
 * Converts Unity LH coordinates (X right, Y up, Z forward) to standard FBX RH coordinates
 * (X left = -X_unity, Y up = Y_unity, Z forward = Z_unity) so Unity's FBX importer
 * mirrors X back to exact +X/+Y/+Z with localScale=(1,1,1) and localRotation=identity!
 *
 * Notice: For rotation Euler angles [rx, ry, rz] under X -> -X reflection:
 * Reflection flips rotations around Y and Z: [rx, -ry, -rz] in FBX -> [rx, ry, rz] in Unity!
 * And flipping X flips triangle winding in RH back to standard CCW outside!
 */
function toFbxPos(p) { return [-p[0], p[1], p[2]]; }
function toFbxNorm(n) { return [-n[0], n[1], n[2]]; }
function toFbxRot(r) {
    // Convert Unity ZXY Euler (in Unity LH) to FBX XYZ Euler under X -> -X reflection
    const rad = Math.PI / 180;
    const [ax, ay, az] = [r[0] * rad, r[1] * rad, r[2] * rad];
    const [cx, sx] = [Math.cos(ax), Math.sin(ax)];
    const [cy, sy] = [Math.cos(ay), Math.sin(ay)];
    const [cz, sz] = [Math.cos(az), Math.sin(az)];
    // Unity R = Ry(ay) * Rx(ax) * Rz(az)
    const R = [
        [cy * cz + sy * sx * sz, -cy * sz + sy * sx * cz, sy * cx],
        [cx * sz,                 cx * cz,                -sx],
        [-sy * cz + cy * sx * sz, sy * sz + cy * sx * cz, cy * cx],
    ];
    // Reflect X: R_fbx = diag(-1,1,1) * R * diag(-1,1,1)
    const F = [
        [ R[0][0], -R[0][1], -R[0][2]],
        [-R[1][0],  R[1][1],  R[1][2]],
        [-R[2][0],  R[2][1],  R[2][2]],
    ];
    // Extract XYZ Euler: Rz(fz) * Ry(fy) * Rx(fx)
    const fsy = Math.max(-1, Math.min(1, -F[2][0]));
    const fy = Math.asin(fsy);
    let fx, fz;
    if (Math.abs(Math.cos(fy)) > 1e-5) {
        fx = Math.atan2(F[2][1], F[2][2]);
        fz = Math.atan2(F[1][0], F[0][0]);
    } else {
        fx = Math.atan2(-F[1][2], F[1][1]);
        fz = 0;
    }
    const deg = 180 / Math.PI;
    return [fx * deg, fy * deg, fz * deg];
}

function formatNumList(arr, perLine = 12) {
    const lines = [];
    for (let i = 0; i < arr.length; i += perLine) {
        lines.push(arr.slice(i, i + perLine).join(','));
    }
    return lines.join('\n\t\t\t');
}

function writeAsciiFbx(outPath, meshes) {
    let nextId = 100000000;
    const allocId = () => ++nextId;

    const rootModelId = allocId();
    const matId = allocId();
    const texId = allocId();
    const vidId = allocId();

    const parts = meshes.map(m => ({
        mesh: m,
        modelId: allocId(),
        geomId: allocId(),
    }));

    const objectsOut = [];
    const connsOut = [];

    // Root Null node: OmTouk_RacingBoat at (0,0,0)
    objectsOut.push(`\tModel: ${rootModelId}, "Model::OmTouk_RacingBoat", "Null" {
\t\tVersion: 232
\t\tProperties70:  {
\t\t\tP: "Lcl Translation", "Lcl Translation", "", "A",0,0,0
\t\t\tP: "Lcl Rotation", "Lcl Rotation", "", "A",0,0,0
\t\t\tP: "Lcl Scaling", "Lcl Scaling", "", "A",1,1,1
\t\t}
\t\tShading: Y
\t\tCulling: "CullingOff"
\t}`);
    connsOut.push(`\tC: "OO",${rootModelId},0`);

    for (const part of parts) {
        const m = part.mesh;
        const posFlat = [];
        for (const p of m.positions) {
            const fp = toFbxPos(p);
            posFlat.push(+fp[0].toFixed(6), +fp[1].toFixed(6), +fp[2].toFixed(6));
        }

        const polyIdx = [];
        const normFlat = [];
        const uvFlat = [];
        const uvIdx = [];

        for (const tri of m.tris) {
            // Unity's FBX importer negates X AND flips triangle index order [i0, i1, i2] -> [i0, i2, i1].
            // Outputting [i0, i2, i1] in FBX produces the exact intended Unity CW winding [i0, i1, i2]!
            polyIdx.push(tri.i0, tri.i2, -(tri.i1 + 1));
            const fn = toFbxNorm(tri.n);
            for (let k = 0; k < 3; k++) {
                normFlat.push(+fn[0].toFixed(6), +fn[1].toFixed(6), +fn[2].toFixed(6));
            }
            const uvs = [tri.uv0, tri.uv2, tri.uv1];
            for (const uv of uvs) {
                const idx = uvFlat.length / 2;
                uvFlat.push(+uv[0].toFixed(6), +uv[1].toFixed(6));
                uvIdx.push(idx);
            }
        }

        objectsOut.push(`\tGeometry: ${part.geomId}, "Geometry::${m.name}", "Mesh" {
\t\tVertices: *${posFlat.length} {
\t\t\ta: ${formatNumList(posFlat, 12)}
\t\t}
\t\tPolygonVertexIndex: *${polyIdx.length} {
\t\t\ta: ${formatNumList(polyIdx, 18)}
\t\t}
\t\tGeometryVersion: 124
\t\tLayerElementNormal: 0 {
\t\t\tVersion: 101
\t\t\tName: ""
\t\t\tMappingInformationType: "ByPolygonVertex"
\t\t\tReferenceInformationType: "Direct"
\t\t\tNormals: *${normFlat.length} {
\t\t\t\ta: ${formatNumList(normFlat, 12)}
\t\t\t}
\t\t}
\t\tLayerElementUV: 0 {
\t\t\tVersion: 101
\t\t\tName: "UVMap"
\t\t\tMappingInformationType: "ByPolygonVertex"
\t\t\tReferenceInformationType: "IndexToDirect"
\t\t\tUV: *${uvFlat.length} {
\t\t\t\ta: ${formatNumList(uvFlat, 12)}
\t\t\t}
\t\t\tUVIndex: *${uvIdx.length} {
\t\t\t\ta: ${formatNumList(uvIdx, 18)}
\t\t\t}
\t\t}
\t\tLayerElementMaterial: 0 {
\t\t\tVersion: 101
\t\t\tName: ""
\t\t\tMappingInformationType: "AllSame"
\t\t\tReferenceInformationType: "IndexToDirect"
\t\t\tMaterials: *1 {
\t\t\t\ta: 0
\t\t\t}
\t\t}
\t\tLayer: 0 {
\t\t\tVersion: 100
\t\t\tLayerElement:  {
\t\t\t\tType: "LayerElementNormal"
\t\t\t\tTypedIndex: 0
\t\t\t}
\t\t\tLayerElement:  {
\t\t\t\tType: "LayerElementMaterial"
\t\t\t\tTypedIndex: 0
\t\t\t}
\t\t\tLayerElement:  {
\t\t\t\tType: "LayerElementUV"
\t\t\t\tTypedIndex: 0
\t\t\t}
\t\t}
\t}`);

        const ft = toFbxPos(m.lclTranslation);
        const fr = toFbxRot(m.lclRotation);
        objectsOut.push(`\tModel: ${part.modelId}, "Model::${m.name}", "Mesh" {
\t\tVersion: 232
\t\tProperties70:  {
\t\t\tP: "Lcl Translation", "Lcl Translation", "", "A",${ft[0].toFixed(6)},${ft[1].toFixed(6)},${ft[2].toFixed(6)}
\t\t\tP: "Lcl Rotation", "Lcl Rotation", "", "A",${fr[0].toFixed(6)},${fr[1].toFixed(6)},${fr[2].toFixed(6)}
\t\t\tP: "Lcl Scaling", "Lcl Scaling", "", "A",1,1,1
\t\t}
\t\tShading: T
\t\tCulling: "CullingOff"
\t}`);

        connsOut.push(`\tC: "OO",${part.modelId},${rootModelId}`);
        connsOut.push(`\tC: "OO",${part.geomId},${part.modelId}`);
        connsOut.push(`\tC: "OO",${matId},${part.modelId}`);
    }

    // Material, Texture & Video
    objectsOut.push(`\tMaterial: ${matId}, "Material::OmTouk_Boat_Main", "" {
\t\tVersion: 102
\t\tShadingModel: "phong"
\t\tMultiLayer: 0
\t\tProperties70:  {
\t\t\tP: "DiffuseColor", "Color", "", "A",1,1,1
\t\t\tP: "SpecularColor", "Color", "", "A",0.2,0.2,0.2
\t\t\tP: "ShininessExponent", "Number", "", "A",20
\t\t}
\t}`);

    objectsOut.push(`\tTexture: ${texId}, "Texture::OmTouk_Boat_Albedo", "" {
\t\tType: "TextureVideoClip"
\t\tVersion: 202
\t\tTextureName: "Texture::OmTouk_Boat_Albedo"
\t\tProperties70:  {
\t\t\tP: "UseMaterial", "bool", "", "",1
\t\t}
\t\tMedia: "Video::OmTouk_Boat_Albedo"
\t\tFileName: "Textures/OmTouk_Boat_Albedo.png"
\t\tRelativeFilename: "Textures/OmTouk_Boat_Albedo.png"
\t\tModelUVTranslation: 0,0
\t\tModelUVScaling: 1,1
\t\tTexture_Alpha_Source: "None"
\t\tCropping: 0,0,0,0
\t}`);

    objectsOut.push(`\tVideo: ${vidId}, "Video::OmTouk_Boat_Albedo", "Clip" {
\t\tType: "Clip"
\t\tProperties70:  {
\t\t\tP: "Path", "KString", "XRefUrl", "", "Textures/OmTouk_Boat_Albedo.png"
\t\t}
\t\tUseMipMap: 0
\t\tFilename: "Textures/OmTouk_Boat_Albedo.png"
\t\tRelativeFilename: "Textures/OmTouk_Boat_Albedo.png"
\t}`);

    connsOut.push(`\tC: "OP",${texId},${matId},"DiffuseColor"`);
    connsOut.push(`\tC: "OO",${vidId},${texId}`);

    const modelCount = 1 + parts.length;
    const geomCount = parts.length;

    const fbx = `; FBX 7.4.0 project file
; Generated for Om Touk (Traditional Cambodian Racing Boat)
FBXHeaderExtension:  {
\tFBXHeaderVersion: 1003
\tFBXVersion: 7400
\tCreationTimeStamp:  {
\t\tVersion: 1000
\t\tYear: 2026
\t\tMonth: 12
\t\tDay: 9
\t\tHour: 23
\t\tMinute: 10
\t\tSecond: 0
\t\tMillisecond: 0
\t}
\tCreator: "OmTouk Procedural Boat Generator"
}

GlobalSettings:  {
\tVersion: 1000
\tProperties70:  {
\t\tP: "UpAxis", "int", "Integer", "",1
\t\tP: "UpAxisSign", "int", "Integer", "",1
\t\tP: "FrontAxis", "int", "Integer", "",2
\t\tP: "FrontAxisSign", "int", "Integer", "",1
\t\tP: "CoordAxis", "int", "Integer", "",0
\t\tP: "CoordAxisSign", "int", "Integer", "",1
\t\tP: "OriginalUpAxis", "int", "Integer", "",1
\t\tP: "OriginalUpAxisSign", "int", "Integer", "",1
\t\tP: "UnitScaleFactor", "double", "Number", "",100
\t\tP: "OriginalUnitScaleFactor", "double", "Number", "",100
\t}
}

Documents:  {
\tCount: 1
\tDocument: 1000001, "", "Scene" {
\t\tProperties70:  {
\t\t\tP: "SourceObject", "object", "", ""
\t\t\tP: "ActiveAnimStackName", "KString", "", "", ""
\t\t}
\t\tRootNode: 0
\t}
}

References:  {
}

Definitions:  {
\tVersion: 100
\tCount: ${modelCount + geomCount + 4}
\tObjectType: "GlobalSettings" {
\t\tCount: 1
\t}
\tObjectType: "Model" {
\t\tCount: ${modelCount}
\t}
\tObjectType: "Geometry" {
\t\tCount: ${geomCount}
\t}
\tObjectType: "Material" {
\t\tCount: 1
\t}
\tObjectType: "Texture" {
\t\tCount: 1
\t}
\tObjectType: "Video" {
\t\tCount: 1
\t}
}

Objects:  {
${objectsOut.join('\n')}
}

Connections:  {
${connsOut.join('\n')}
}
`;

    fs.writeFileSync(outPath, fbx, 'utf8');
    console.log(`[FBX] Wrote ${outPath}`);
}

// ============================================================================
// 7. MAIN GENERATION PIPELINE
// ============================================================================

buildBoatTextures();

const meshes = [
    buildBoatHull(),
    buildNagaHead(),
    buildSternTail(),
    buildSeat('CrewSeat_01', SEATS_Z[0]),
    buildSeat('CrewSeat_02', SEATS_Z[1]),
    buildSeat('CrewSeat_03', SEATS_Z[2]),
    buildPaddle('Paddle_01_Front', +1, SEATS_Z[0]),
    buildPaddle('Paddle_02_Mid', -1, SEATS_Z[1]),
    buildPaddle('Paddle_03_Rear', +1, SEATS_Z[2]),
];

let totalTris = 0;
let totalVerts = 0;
let gMin = [Infinity, Infinity, Infinity];
let gMax = [-Infinity, -Infinity, -Infinity];

for (const m of meshes) {
    const b = m.bounds();
    const ox = m.lclTranslation[0], oy = m.lclTranslation[1], oz = m.lclTranslation[2];
    console.log(`  - ${m.name.padEnd(18)} | tris: ${String(m.tris.length).padStart(4)} | verts: ${String(m.positions.length).padStart(4)} | local size: (${b.size.map(v => v.toFixed(3)).join(', ')}) | offset: (${ox.toFixed(2)}, ${oy.toFixed(2)}, ${oz.toFixed(2)})`);
    if (m.name !== 'Boat_Collider') {
        totalTris += m.tris.length;
        totalVerts += m.positions.length;
    }
    if (!m.name.startsWith('Paddle_') && m.name !== 'Boat_Collider') {
        for (let k = 0; k < 3; k++) {
            gMin[k] = Math.min(gMin[k], b.min[k] + m.lclTranslation[k]);
            gMax[k] = Math.max(gMax[k], b.max[k] + m.lclTranslation[k]);
        }
    }
}

console.log(`[Summary] Visual triangles (excl. collider): ${totalTris}, verts: ${totalVerts}`);
console.log(`[Summary] Hull+Naga+Stern+Seats world bounds: X=[${gMin[0].toFixed(3)}, ${gMax[0].toFixed(3)}] (W=${(gMax[0]-gMin[0]).toFixed(3)}m), Y=[${gMin[1].toFixed(3)}, ${gMax[1].toFixed(3)}] (H=${(gMax[1]-gMin[1]).toFixed(3)}m), Z=[${gMin[2].toFixed(3)}, ${gMax[2].toFixed(3)}] (L=${(gMax[2]-gMin[2]).toFixed(3)}m)`);

const fbxPath = path.join(BOAT_DIR, 'OmTouk_RacingBoat.fbx');
writeAsciiFbx(fbxPath, meshes);
