"""Draws the Sambient app icon (1024x1024 PNG) with the standard library only: a dark rounded square, a soft glow and
three layered sine waves. Run: python3 -I make_icon.py out.png"""
import math, struct, sys, zlib

N = 1024
MARGIN, RADIUS = 100, 185          # macOS icon grid: 824 px body, ~185 px corner radius

def clamp(v): return 0.0 if v < 0 else 1.0 if v > 1 else v

def rounded_rect_alpha(x, y):
    lo, hi = MARGIN, N - MARGIN
    cx = min(max(x, lo + RADIUS), hi - RADIUS)
    cy = min(max(y, lo + RADIUS), hi - RADIUS)
    d = math.hypot(x - cx, y - cy) - RADIUS
    return clamp(0.5 - d)

WAVES = [  # (amplitude, cycles, phase, y offset, thickness, rgb)
    (120, 1.0, 0.0, 0.0, 15, (110, 231, 214)),
    (80, 1.5, 1.3, 30.0, 11, (139, 156, 255)),
    (50, 2.0, 2.6, -40.0, 8, (232, 178, 255)),
]

def wave_alpha(x, y, amp, cyc, ph, off, thick):
    lo, hi = MARGIN + 90, N - MARGIN - 90
    if x < lo - thick or x > hi + thick: return 0.0
    t = (x - lo) / (hi - lo)
    env = math.sin(math.pi * clamp(t))                     # waves fade out at both ends
    k = 2 * math.pi * cyc / (hi - lo)
    yy = N / 2 + off - amp * env * math.sin(k * (x - lo) + ph)
    slope = amp * env * k                                   # distance to the curve, approx.
    d = abs(y - yy) / math.sqrt(1 + slope * slope)
    return clamp(thick / 2 + 0.5 - d) * env ** 0.6

rows = []
for y in range(N):
    row = bytearray([0])
    for x in range(N):
        a = rounded_rect_alpha(x + 0.5, y + 0.5)
        if a == 0:
            row += b"\0\0\0\0"; continue
        # background: vertical gradient + radial glow
        g = math.hypot(x - N / 2, y - N * 0.52) / (N * 0.45)
        glow = clamp(1 - g) ** 2
        r = 16 + 30 * glow; gg = 18 + 50 * glow; b = 30 + 70 * glow + 14 * (y / N)
        for amp, cyc, ph, off, th, (cr, cg, cb) in WAVES:
            wa = wave_alpha(x + 0.5, y + 0.5, amp, cyc, ph, off, th)
            if wa:
                r += (cr - r) * wa; gg += (cg - gg) * wa; b += (cb - b) * wa
        row += bytes([int(clamp(r / 255) * 255), int(clamp(gg / 255) * 255), int(clamp(b / 255) * 255), int(a * 255)])
    rows.append(bytes(row))

def chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xffffffff)

png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", N, N, 8, 6, 0, 0, 0)) \
    + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b"")
open(sys.argv[1], "wb").write(png)
