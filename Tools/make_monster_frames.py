"""
Draws the placeholder monster animation frames (no libraries needed):
    python3 Tools/make_monster_frames.py

Writes Rooms/Assets/Resources/Monster/frame0.png ... frame3.png.
To use your own monster instead, just replace those PNGs (keep a transparent background).
Any number of frames works; they play in name order.
"""
import math
import os
import random
import struct
import zlib

W, H = 272, 448
FRAMES = 4
OUT = os.path.join(os.path.dirname(__file__), "..", "Rooms", "Assets", "Resources", "Monster")


def write_png(path, pixels):
    raw = bytearray()
    for y in range(H):
        raw.append(0)
        raw.extend(pixels[y * W * 4:(y + 1) * W * 4])

    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    png += chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)


def seg_dist(px, py, ax, ay, bx, by):
    abx, aby = bx - ax, by - ay
    t = ((px - ax) * abx + (py - ay) * aby) / max(1e-6, abx * abx + aby * aby)
    t = max(0.0, min(1.0, t))
    cx, cy = ax + abx * t, ay + aby * t
    return math.hypot(px - cx, py - cy), t


def lerp_table(y, table):
    for (y0, v0), (y1, v1) in zip(table, table[1:]):
        if y0 <= y <= y1:
            return v0 + (v1 - v0) * (y - y0) / (y1 - y0)
    return None


def frame(f):
    rnd = random.Random(100 + f)
    ph = f / FRAMES * math.tau
    tilt = 5 * math.sin(ph)
    hx, hy = 136 + tilt, 82
    mouth_open = 6 + 6 * (0.5 + 0.5 * math.sin(ph * 2))

    # Arms: shoulder -> elbow -> hand, swinging.
    arms = []
    for side in (-1, 1):
        sx, sy = 136 + side * 56, 158
        ex, ey = 136 + side * (92 + 10 * math.sin(ph + side)), 270 + 10 * math.cos(ph)
        hx2, hy2 = 136 + side * (80 + 16 * math.sin(ph * 1.5 + side)), 372 + 14 * math.sin(ph + 1)
        arms.append((sx, sy, ex, ey, 10, 8))
        arms.append((ex, ey, hx2, hy2, 8, 5))
        for k in range(4):
            ang = math.radians(70 + side * (k * 16 - 24) + 8 * math.sin(ph + k)) * (1 if side > 0 else 1)
            dx = math.cos(ang) * 38 * (1 if side > 0 else -1)
            dy = math.sin(ang) * 38
            arms.append((hx2, hy2, hx2 + dx * 0.6, hy2 + dy, 4, 1.5))

    body_hw = [(118, 26), (150, 62), (220, 50), (300, 42), (380, 54), (448, 64)]
    px = bytearray(W * H * 4)
    for y in range(H):
        for x in range(W):
            jx, jy = x + rnd.uniform(-2, 2), y + rnd.uniform(-2, 2)
            inside = False

            # head
            if ((jx - hx) / 54) ** 2 + ((jy - hy) / 64) ** 2 <= 1:
                inside = True
            # body (ragged bottom edge)
            hw = lerp_table(jy, body_hw)
            if hw is not None and abs(jx - 136 - tilt * (1 - jy / H)) < hw:
                bottom = 392 + 46 * abs(math.sin(jx * 0.11 + ph * 0.7))
                if jy < bottom:
                    inside = True
            # arms
            if not inside:
                for (ax, ay, bx, by, t0, t1) in arms:
                    d, t = seg_dist(jx, jy, ax, ay, bx, by)
                    if d < t0 + (t1 - t0) * t:
                        inside = True
                        break
            if not inside:
                continue

            shade = 10 + int(10 * (y / H)) + rnd.randint(0, 6)
            r, g, b, a = shade + 2, shade, shade + 6, 255

            # face details
            fx, fy = x - hx, y - hy
            for (ex, ey, rx, ry) in ((-21, -14, 10, 13), (22, -12, 8, 11)):
                ex += rnd.uniform(-0.6, 0.6)
                if ((fx - ex) / rx) ** 2 + ((fy - ey) / ry) ** 2 <= 1:
                    r, g, b = 240, 236, 225
                    if ((fx - ex - 1.5 * math.sin(ph)) / 3) ** 2 + ((fy - ey) / 4) ** 2 <= 1:
                        r, g, b = 150, 0, 0
            # grin: inside a low ellipse but outside a higher one
            in_low = (fx / 40) ** 2 + ((fy - 14) / (20 + mouth_open)) ** 2 <= 1
            in_high = (fx / 46) ** 2 + ((fy + 2) / 22) ** 2 <= 1
            if in_low and not in_high:
                r, g, b = 232, 226, 210
                if int(x + 1000) % 9 < 2:        # gaps between teeth
                    r, g, b = 40, 6, 6
                mid = 14 + (20 + mouth_open) * 0.55
                if abs(fy - mid) < mouth_open * 0.35:  # open throat
                    r, g, b = 70, 0, 4

            i = (y * W + x) * 4
            px[i:i + 4] = bytes((min(255, r), min(255, g), min(255, b), a))
    return px


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in range(FRAMES):
        path = os.path.join(OUT, "frame%d.png" % f)
        write_png(path, frame(f))
        print("wrote", os.path.normpath(path))


if __name__ == "__main__":
    main()
