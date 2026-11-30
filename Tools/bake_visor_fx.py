"""Bakes the helmet visor overlays into Assets/Resources/Visor (loaded by Player/HelmetView.cs):

  visor_dust.png          Martian dust from the CC0 "Smudges 01" scan (cgbookcase.com, CC0): real smudges, specks and
                          scratches; luminance -> alpha, tinted sand
  visor_condensation.png  fogged glass: fine mist from the edges, made of tiny droplets, with larger beads catching
                          the light (rendered at 2x and downsampled: smooth, anti-aliased edges)
  visor_soap.png          a faint iridescent soap film in soft patches (no ring, no drips)

python Tools/bake_visor_fx.py SMUDGES01_1K.png     (AI3D venv: numpy, opencv, PIL)
"""
import os
import sys

import cv2
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Visor")
rng = np.random.default_rng(7)


def fbm(h, w, scale, octaves=4, seed=0):
    r = np.random.default_rng(seed)
    out = np.zeros((h, w), np.float32)
    amp, tot = 1.0, 0.0
    for o in range(octaves):
        gh, gw = max(2, int(h / scale * 2 ** o)), max(2, int(w / scale * 2 ** o))
        g = r.random((gh, gw)).astype(np.float32)
        out += amp * cv2.resize(g, (w, h), interpolation=cv2.INTER_CUBIC)
        tot += amp
        amp *= 0.5
    out /= tot
    return (out - out.min()) / (out.max() - out.min() + 1e-6)


def save(rgba, name):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, name))
    print("ok", name, rgba.shape)


def dust(src):
    im = np.asarray(Image.open(src).convert("L")).astype(np.float32) / 255.0
    a = np.clip((im - 0.07) * 1.7, 0, 1) ** 1.15
    h, w = a.shape
    tint = fbm(h, w, 260, 3, 1)[..., None]
    col = np.array([0.62, 0.43, 0.3], np.float32) * (1 - tint) + np.array([0.86, 0.66, 0.48], np.float32) * tint
    col = col * (0.8 + 0.35 * a[..., None])
    save(np.concatenate([col, a[..., None] * 0.95], -1), "visor_dust.png")


def condensation(W=1280, H=720, ss=2):
    w, h = W * ss, H * ss
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = xx / (w - 1) * 2 - 1, yy / (h - 1) * 2 - 1
    e = np.sqrt(u * u * 0.75 + v * v * 1.1)
    n = fbm(h, w, 500, 5, 3)
    mist = np.clip(cv2.GaussianBlur(np.clip((e + (n - 0.5) * 0.55 - 0.3) / 0.75, 0, 1), (0, 0), 6 * ss), 0, 1) ** 1.4
    # mist is made of tiny droplets: fine speckle
    speck = cv2.GaussianBlur((rng.random((h, w)) > 0.82).astype(np.float32), (0, 0), 0.9 * ss)
    alpha = mist * (0.32 + 0.45 * speck / (speck.max() + 1e-6))
    rgb = np.ones((h, w, 3), np.float32) * np.array([0.9, 0.94, 0.98], np.float32)
    # larger beads, mostly where the mist is
    for _ in range(1600):
        cx, cy = rng.random() * w, rng.random() * h
        m = mist[int(cy), int(cx)]
        if rng.random() > m * 1.3:
            continue
        r = (1.4 + rng.random() ** 3.5 * 9.0) * ss
        ry = r * (1.0 + rng.random() * 0.2)
        x0, x1 = int(max(cx - r - 3, 0)), int(min(cx + r + 3, w))
        y0, y1 = int(max(cy - ry - 3, 0)), int(min(cy + ry + 3, h))
        if x1 <= x0 or y1 <= y0:
            continue
        X, Y = xx[y0:y1, x0:x1] - cx, yy[y0:y1, x0:x1] - cy
        d = np.sqrt((X / r) ** 2 + (Y / ry) ** 2)
        inside = np.clip((1.0 - d) * r / 1.2, 0, 1)                    # anti-aliased disc
        rim = np.exp(-((d - 0.86) * 7.0) ** 2) * inside
        lower = np.clip(-Y / ry, 0, 1)                                 # image y down: positive Y = lower part
        lower = np.clip(Y / ry, 0, 1)
        hl = np.clip(1 - np.sqrt((X + r * 0.32) ** 2 + (Y + ry * 0.36) ** 2) / (r * 0.28 + 0.8), 0, 1)
        a_old = alpha[y0:y1, x0:x1]
        # the bead clears the mist inside, has a bright rim on top, a soft shadow below, a highlight
        a_new = a_old * (1 - inside * 0.85) + inside * (0.1 + rim * 0.5 + hl * 0.75)
        c_old = rgb[y0:y1, x0:x1]
        shade = (1 - lower[..., None] * rim[..., None] * 0.55)
        c_new = c_old * (1 - inside[..., None]) + inside[..., None] * np.array([0.95, 0.98, 1.0]) * shade
        c_new = c_new * (1 - hl[..., None]) + hl[..., None]
        alpha[y0:y1, x0:x1] = a_new
        rgb[y0:y1, x0:x1] = c_new
    rgba = np.concatenate([rgb, alpha[..., None]], -1)
    rgba = cv2.resize(rgba, (W, H), interpolation=cv2.INTER_AREA)
    save(rgba, "visor_condensation.png")


def soap(W=1024, H=576):
    n = fbm(H, W, 380, 4, 11)
    warp = fbm(H, W, 600, 3, 12)
    blot = fbm(H, W, 420, 3, 13)
    film = np.clip((blot - 0.52) / 0.25, 0, 1) ** 1.5
    phase = (n * 2.2 + warp * 1.4) % 1.0
    hsv = np.stack([phase * 179, np.full_like(phase, 0.42 * 255), np.full_like(phase, 255)], -1).astype(np.uint8)
    rgb = cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB).astype(np.float32) / 255.0
    bands = 0.5 + 0.5 * np.sin(n * 14 + warp * 6)
    a = cv2.GaussianBlur(film * (0.06 + 0.14 * bands ** 2), (0, 0), 1.5)
    save(np.concatenate([rgb, a[..., None]], -1), "visor_soap.png")


if __name__ == "__main__":
    dust(sys.argv[1])
    condensation()
    soap()
