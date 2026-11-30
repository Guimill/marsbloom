"""Bakes the ice (comet) and nitrate versions of the scanned Poly Haven boulders: the colours are painted into a
copy of each rock's own albedo, so every crack and grain of the scan is kept.

The masks are computed in 3D, on the rock itself (each texel's position and normal, from the UV layout of the
mesh): patches follow the volume, more ice / salt on the top faces, no seam at the UV island borders.

  ice     : a comet chunk - dark, dusty rock, most of it sheathed in dirty blue-white ice, cracks in the ice
  nitrate : the same rock under a pale yellow-green salt crust, brighter crystalline grains

python Tools/bake_rock_tints.py      (AI3D venv: numpy, opencv, trimesh)
Writes Assets/Resources/RockTints/<rock>_ice.png and <rock>_nitrate.png; the game loads them by name (Gameplay/Ice.cs).
"""
import os

import cv2
import numpy as np
import trimesh

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "Art", "ThirdParty", "PolyHaven", "Models", "Rocks")
OUT = os.path.join(ROOT, "Assets", "Resources", "RockTints")
# single boulders only (the clusters would not read as one block to mine)
ROCKS = ["namaqualand_boulder_02", "namaqualand_boulder_03", "namaqualand_boulder_04", "namaqualand_boulder_05",
         "namaqualand_boulder_06", "moon_rock_01", "moon_rock_03", "moon_rock_05"]


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def load(rock):
    d = os.path.join(SRC, rock)
    tex = os.path.join(d, "textures")
    diff = [f for f in os.listdir(tex) if "_diff_" in f and f.endswith(".jpg")][0]
    img = cv2.imread(os.path.join(tex, diff), cv2.IMREAD_COLOR)[:, :, ::-1].astype(np.float32) / 255.0
    scene = trimesh.load(os.path.join(d, [f for f in os.listdir(d) if f.endswith(".gltf")][0]))
    mesh = max(scene.geometry.values(), key=lambda g: len(g.faces))          # LOD0
    return img, mesh


def texel_geometry(mesh, W):
    """Position and normal of the surface under every texel (NaN where no triangle covers it)."""
    uv = np.asarray(mesh.visual.uv, np.float64)
    px = np.stack([uv[:, 0] * W - 0.5, (1 - uv[:, 1]) * W - 0.5], 1)
    ids = np.full((W, W), -1, np.int32)
    tri = np.round(px[mesh.faces] * 16).astype(np.int32)
    for i, t in enumerate(tri):
        cv2.fillConvexPoly(ids, t, int(i), lineType=cv2.LINE_8, shift=4)
    ys, xs = np.nonzero(ids >= 0)
    f = mesh.faces[ids[ys, xs]]
    a, b, c = px[f[:, 0]], px[f[:, 1]], px[f[:, 2]]
    p = np.stack([xs, ys], 1).astype(np.float64)
    v0, v1, v2 = b - a, c - a, p - a
    d = v0[:, 0] * v1[:, 1] - v1[:, 0] * v0[:, 1]
    d = np.where(np.abs(d) < 1e-12, 1e-12, d)
    w1 = (v2[:, 0] * v1[:, 1] - v1[:, 0] * v2[:, 1]) / d
    w2 = (v0[:, 0] * v2[:, 1] - v2[:, 0] * v0[:, 1]) / d
    w0 = 1 - w1 - w2
    bary = np.clip(np.stack([w0, w1, w2], 1), 0, 1)
    bary /= bary.sum(1, keepdims=True)
    V, N = np.asarray(mesh.vertices), np.asarray(mesh.vertex_normals)
    pos = np.full((W, W, 3), np.nan); nrm = np.full((W, W, 3), np.nan)
    pos[ys, xs] = (V[f] * bary[:, :, None]).sum(1)
    n = (N[f] * bary[:, :, None]).sum(1)
    nrm[ys, xs] = n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
    return pos, nrm


def noise3(p, seed, freq):
    """Smooth 3D noise (sum of random plane waves), roughly unit variance."""
    rng = np.random.default_rng(seed)
    out = np.zeros(p.shape[:-1])
    for octave, amp in ((1, 1.0), (2, 0.5), (4, 0.25)):
        for _ in range(6):
            k = rng.normal(size=3); k /= np.linalg.norm(k)
            out += amp * np.sin(p @ (k * freq * octave) + rng.uniform(0, 6.283))
    return out / np.sqrt(6 * (1 + 0.25 + 0.0625) / 2)


def fill(img, valid):
    """Extends the values past the UV islands (mip-mapping and filtering read a few texels outside them)."""
    img = img.copy(); acc = valid.astype(np.float32)
    out = np.where(valid[..., None], img, 0).astype(np.float32)
    for r in (2, 4, 8, 16, 32, 64):
        blur = cv2.blur(out, (2 * r + 1, 2 * r + 1)); wa = cv2.blur(acc, (2 * r + 1, 2 * r + 1))
        hole = acc < 0.5
        out[hole] = blur[hole] / np.maximum(wa[hole, None], 1e-6) * (wa[hole, None] > 1e-3)
        acc = np.maximum(acc, (wa > 1e-3).astype(np.float32))
    return out


def paint(img, pos, nrm, kind, seed):
    valid = ~np.isnan(pos[..., 0])
    size = np.nanmax(pos[valid], 0) - np.nanmin(pos[valid], 0)
    p = (pos - np.nanmin(pos[valid], 0)) / size.max()                     # 0..1 over the rock
    p = np.where(valid[..., None], p, 0)
    up = np.where(valid, nrm[..., 1], 0)
    n_big = noise3(p, seed, 7.0)
    n_fine = noise3(p, seed + 1, 26.0)
    L = img @ np.array([0.299, 0.587, 0.114], np.float32)
    rel = (L / (cv2.GaussianBlur(L, (0, 0), 24) + 1e-3) - 1)[..., None]      # scan detail, relative
    grey = img.mean(2, keepdims=True)
    if kind == "ice":
        # most of the rock under ice, thicker on the top faces; bare, dusty rock on the flanks and underneath
        m = smoothstep(-0.35, 0.35, 0.55 * n_big + 0.2 * n_fine + 0.75 * up + 0.15)
        m = np.clip(m - smoothstep(0.08, 0.25, -rel[..., 0]) * 0.3, 0, 1)[..., None]
        rock = (img * 0.3 + grey * 0.7) * np.array([0.55, 0.55, 0.6], np.float32) * (1 + 0.6 * rel)
        dust = smoothstep(-0.2, 0.9, -n_fine)[..., None] * 0.45               # dust trapped in the ice
        col = np.array([0.80, 0.89, 0.97], np.float32) * (1 - dust) + np.array([0.52, 0.58, 0.66], np.float32) * dust
        icec = col * (0.86 + 0.7 * np.clip(rel, -0.25, 0.25))
        out = rock * (1 - m) + icec * m
        crack = smoothstep(0.1, 0.3, -rel) * m                                 # the scan's cracks show blue
        out = out * (1 - crack * 0.6) + np.array([0.30, 0.46, 0.62], np.float32) * crack * 0.6
    else:
        m = smoothstep(-0.4, 0.35, 0.6 * n_big + 0.25 * n_fine + 0.55 * up + 0.05)
        m = np.clip(m - smoothstep(0.08, 0.25, -rel[..., 0]) * 0.35, 0, 1)[..., None]
        rock = img * np.array([0.78, 0.72, 0.55], np.float32) * (1 + 0.4 * rel)        # olive-brown host rock
        hue = smoothstep(-0.8, 0.8, n_fine)[..., None] * 0.7                             # sulphur-yellow, faintly green
        col = np.array([0.93, 0.89, 0.64], np.float32) * (1 - hue) + np.array([0.80, 0.85, 0.60], np.float32) * hue
        crust = col * (0.86 + 0.9 * np.clip(rel, -0.25, 0.25))
        out = rock * (1 - m) + crust * m
        grains = smoothstep(0.12, 0.3, rel) * m                                         # bright salt grains
        out = out + grains * np.array([0.1, 0.1, 0.06], np.float32)
    return fill(np.clip(out, 0, 1), valid)


def main():
    os.makedirs(OUT, exist_ok=True)
    for i, rock in enumerate(ROCKS):
        img, mesh = load(rock)
        pos, nrm = texel_geometry(mesh, img.shape[0])
        for kind in ("ice", "nitrate"):
            out = paint(img, pos, nrm, kind, 17 + i)
            cv2.imwrite(os.path.join(OUT, f"{rock}_{kind}.png"), (out[:, :, ::-1] * 255).astype(np.uint8))
        print("ok", rock, len(mesh.faces), "triangles")


if __name__ == "__main__":
    main()
