"""Prepare the Traffic jam vehicles and obstacles drawn with Gemini for the game (TJ-002).

Input (read only, never modified): ArtSource/TJ/1.png .. 4.png, white background, objects side by side:
    1: red car worried, red car happy, blue car worried, blue car happy   (target cars)
    2: yellow car, lilac car, grey car, beige car
    3: dark grey truck, yellow truck, lilac truck
    4: barrier, manhole, rock, trash   (obstacles)
In the originals the front of every vehicle points DOWN.
Output: Assets/Art/TrafficJam/<Name>.png (names in NAMES below; the game reads them from the TrafficJamArt sprite library).

For every object:
  1. the white background is removed starting from the borders only (flood fill): the white inside (eyes, stripes, the truck's puff,
     paper) stays; the anti-aliased fringe between the outline and the background gets a partial alpha and stays dark (no white halo);
  2. the objects of a sheet are separated by the empty columns between them and cropped to their pixels (mirrors, wheels, the
     manhole lid that leaves its base: all kept whole);
  3. vehicles are turned by 180 degrees: in the game every vehicle is drawn with its front UP (the board turns it towards its way);
  4. vehicles are lengthened to their slot on the grid (car 2 cells, truck 3 cells, minus the gap around a vehicle) WITHOUT scaling:
     the rows of one flat band are repeated (cars: the roof between the windows, at most +CAR_MAX_STRETCH; trucks: the flat cargo
     box, as much as needed), so the cab, the face and the outline stay exactly as drawn. Never scaled up or down.
  5. TJ-003, more colors: the other vehicles come in the 7 paints of PAINTS. Only the body is recolored, starting from the yellow,
     lilac and beige drawings: a pixel is "paint" when its hue is the base paint's hue and it is colored enough for its lightness
     (black outline, grey windows, white eyes, wheels, mouths and sweat drops are never touched; the dark anti-aliased fringe of the
     outline follows the new paint). Shading is kept: a pixel darker than the base paint multiplies the new paint by the same
     lightness ratio (shadows, the fringe towards the outline), a lighter one gets the same ratio and only the part past full
     brightness turns towards white (highlights).
     Trucks: the long flat cargo box gets soft seams (a darker line with a thin light edge) so it reads as one vehicle in cartoon style.
Writes are safe (temporary file, then replace); the script can be run again at any time.
Usage (from the project root):  python Tools/Art/make_trafficjam_art.py
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sprite_cut import crop, load_sheet, save_safe, split_columns  # noqa: E402  (shared with every minigame, PG-002)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "ArtSource", "TJ")
OUT = os.path.join(ROOT, "Assets", "Art", "TrafficJam")

# Slot of a vehicle on the grid, in cells: the vehicle is drawn inside (length - 2 * GAP) x (1 - 2 * GAP); keep in sync with
# TrafficJamConfig.vehicleGap (the game fits the sprite uniformly, so a small difference only leaves a little more room).
GAP = 0.06
CAR_MAX_STRETCH = 0.18  # cars: at most +18% of length (prompt: 15-20%)
BAND_DIFF = 6.0         # a row of a flat band differs from the next by at most this (mean over the object, 0..255)

NAMES = {
    "1": ["Target_Red_Worried", "Target_Red_Happy", "Target_Blue_Worried", "Target_Blue_Happy"],
    "2": ["base_Car_Yellow", "base_Car_Lilac", None, "base_Car_Beige"],
    "3": [None, "base_Truck_Yellow", "base_Truck_Lilac"],
    "4": ["Obstacle_Barrier", "Obstacle_Manhole", "Obstacle_Rock", "Obstacle_Trash"],
}








def flat_band(rgba, lo, hi):
    """The longest run of rows in [lo, hi) where every row is almost equal to the next one (a flat part of the drawing).
    Returns (start, end) of the run."""
    rgb = rgba[..., :3].astype(np.float32)
    a = rgba[..., 3:4].astype(np.float32) / 255.0
    best, run_start = (lo, lo), None
    for r in range(lo, hi):
        d = np.abs(rgb[r] * a[r] - rgb[r + 1] * a[r + 1]).mean() if r + 1 < len(rgb) else 999.0
        flat = d <= BAND_DIFF
        if flat and run_start is None:
            run_start = r
        if (not flat or r == hi - 1) and run_start is not None:
            end = r if not flat else r + 1
            if end - run_start > best[1] - best[0]:
                best = (run_start, end)
            run_start = None
    return best


def lengthen(rgba, band, extra):
    """Repeats the rows of band = (start, end) so the image gets `extra` rows longer (nearest-row resampling of the band only)."""
    s, e = band
    n = e - s
    if extra <= 0 or n <= 0:
        return rgba
    idx = np.floor(np.arange(n + extra) * n / (n + extra)).astype(int) + s
    return np.concatenate([rgba[:s], rgba[idx], rgba[e:]], axis=0)


# TJ-003: paint name -> (hex, car base drawing, truck base drawing). Keep in sync with TrafficLook.PaintNames and
# TrafficJamConfig.vehicleColors. Red and blue are reserved for the target cars: no paint may recall them (validator).
PAINTS = [
    ("Yellow",   "F6C52E", "Yellow", "Yellow"),
    ("Green",    "4FAE52", "Beige",  "Lilac"),
    ("Purple",   "7B52AB", "Lilac",  "Lilac"),
    ("Pink",     "EFA9D2", "Lilac",  "Yellow"),
    ("Orange",   "F5922F", "Yellow", "Lilac"),
    ("Teal",     "26A69A", "Beige",  "Yellow"),   # instead of white (F4F4F0): white vanished on the light cells (delta E 6-8)
    ("DarkGrey", "59626B", "Yellow", "Lilac"),
]
HUE_TOLERANCE = 32.0     # degrees of Lab hue around the base paint
MIN_CHROMA_SHARE = 0.30  # chroma/lightness of a paint pixel, as a share of the base paint's (below: neutral, never recolored)
FULL_CHROMA_SHARE = 0.55
SEAMS = 3                # truck cargo box: seams across it
SEAM_DARK = 0.80
SEAM_LIGHT = 1.10


def srgb_to_lin(c):
    c = c / 255.0
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055) * 255.0


def lab(rgb):
    """CIE Lab (D65) of sRGB values 0..255, shape (..., 3)."""
    lin = srgb_to_lin(np.asarray(rgb, dtype=np.float64))
    m = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = lin @ m.T / np.array([0.95047, 1.0, 1.08883])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], axis=-1)


def paint_weight(rgba, base):
    """0..1 per pixel: how much a pixel is body paint of the drawing whose paint is `base` (see the module doc, step 5)."""
    L = lab(rgba[..., :3])
    bL = lab(np.array(base, dtype=np.float64))
    hue = np.degrees(np.arctan2(L[..., 2], L[..., 1]))
    bhue = np.degrees(np.arctan2(bL[2], bL[1]))
    dh = np.abs((hue - bhue + 180.0) % 360.0 - 180.0)
    chroma = np.hypot(L[..., 1], L[..., 2])
    share = chroma / np.maximum(L[..., 0], 1.0) / (np.hypot(bL[1], bL[2]) / bL[0])
    w = np.clip((share - MIN_CHROMA_SHARE) / (FULL_CHROMA_SHARE - MIN_CHROMA_SHARE), 0.0, 1.0)
    w *= np.clip((HUE_TOLERANCE + 8.0 - dh) / 8.0, 0.0, 1.0)
    w *= (L[..., 0] > 12.0) & (rgba[..., 3] > 0)
    return w


def recolor(rgba, base, target_hex):
    """The drawing with its paint `base` turned into `target_hex`, shading kept (see the module doc, step 5)."""
    target = np.array([int(target_hex[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float64)
    w = paint_weight(rgba, base)[..., None]
    lin = srgb_to_lin(rgba[..., :3].astype(np.float64))
    lum = lin @ np.array([0.2126, 0.7152, 0.0722])
    blum = float(srgb_to_lin(np.array(base, dtype=np.float64)) @ np.array([0.2126, 0.7152, 0.0722]))
    tlin = srgb_to_lin(target)
    ratio = (lum / max(blum, 1e-6))[..., None]
    light = ((lum - blum) / max(1.0 - blum, 1e-6))[..., None]
    # lighter than the base paint: the same ratio, and only what goes past full brightness turns towards white (highlights)
    scaled = tlin * ratio
    spill = np.clip(scaled.max(axis=-1, keepdims=True) - 1.0, 0.0, None)
    lighter = np.clip(scaled, 0.0, 1.0) + (1.0 - np.clip(scaled, 0.0, 1.0)) * np.clip(spill * np.clip(light, 0.0, 1.0) * 4.0, 0.0, 1.0)
    new = np.where(ratio <= 1.0, scaled, lighter)
    out = rgba.copy().astype(np.float64)
    out[..., :3] = lin_to_srgb(w * new + (1.0 - w) * lin)
    return np.clip(np.round(out), 0, 255).astype(np.uint8)


def add_seams(rgba, base, band):
    """TJ-003: soft seams across a truck's cargo box (rows of `band`), on the paint only: a darker line and a light edge below it."""
    out = rgba.astype(np.float64).copy()
    w = paint_weight(rgba, base)
    s, e = band
    for k in range(1, SEAMS + 1):
        r = s + (e - s) * k // (SEAMS + 1)
        for rr, f in ((r - 1, SEAM_DARK), (r, SEAM_DARK), (r + 1, SEAM_LIGHT)):
            if 0 <= rr < out.shape[0]:
                row = out[rr, :, :3]
                out[rr, :, :3] = row * (1 - w[rr, :, None]) + np.clip(row * f, 0, 255) * w[rr, :, None]
    return np.clip(np.round(out), 0, 255).astype(np.uint8)


def body_color(rgba):
    """The most common opaque color of a vehicle (its paint), for TrafficJamConfig.vehicleColors."""
    px = rgba[rgba[..., 3] > 250][:, :3].astype(int)
    lum = px.mean(axis=1)
    px = px[(lum > 60) & (lum < 245)]
    q = (px // 8) * 8 + 4
    keys, counts = np.unique(q[:, 0] * 65536 + q[:, 1] * 256 + q[:, 2], return_counts=True)
    k = keys[counts.argmax()]
    sel = px[(q[:, 0] * 65536 + q[:, 1] * 256 + q[:, 2]) == k]
    return tuple(int(round(v)) for v in sel.mean(axis=0))




def main():
    problems = []
    bases = {}
    for sheet, names in NAMES.items():
        path = os.path.join(SRC, sheet + ".png")
        if not os.path.exists(path):
            problems.append(f"missing {os.path.relpath(path, ROOT)}")
            continue
        rgba_sheet, alpha = load_sheet(path)
        ranges = split_columns(alpha)
        print(f"{os.path.relpath(path, ROOT)} {alpha.shape[1]}x{alpha.shape[0]}: {len(ranges)} object(s) at columns {ranges}")
        if len(ranges) != len(names):
            problems.append(f"sheet {sheet}: expected {len(names)} objects, found {len(ranges)}")
            continue
        for (x0, x1), name in zip(ranges, names):
            if name is None:
                continue   # TJ-003: grey drawings are not used (their paint is too close to the windows to recolor cleanly)
            obj = crop(rgba_sheet[:, x0:x1])
            h0, w0 = obj.shape[:2]
            line = f"  {name}: {w0}x{h0}"
            if sheet != "4":
                obj = np.ascontiguousarray(obj[::-1, ::-1])   # front up
                cells = 3 if "Truck" in name else 2
                want = int(round(w0 * (cells - 2 * GAP) / (1 - 2 * GAP)))   # length that fills the slot at the same width
                extra = want - h0
                if cells == 2:
                    extra = min(extra, int(h0 * CAR_MAX_STRETCH))
                    band = flat_band(obj, int(h0 * 0.30), int(h0 * 0.75))   # the roof (front is up: the face is in the top part)
                else:
                    band = flat_band(obj, int(h0 * 0.45), int(h0 * 0.97))   # the cargo box (behind the cab)
                if extra > 0 and band[1] - band[0] < 6:
                    problems.append(f"{name}: no flat band to lengthen (found rows {band})")
                obj = lengthen(obj, band, extra)
                h1 = obj.shape[0]
                grown = (band[0], band[1] + max(0, extra))
                line += f" -> {w0}x{h1} (band rows {band[0]}-{band[1]}, +{max(0, extra)} rows = +{100.0 * max(0, extra) / h0:.0f}%," \
                        f" aspect {h1 / w0:.2f}, slot {(cells - 2 * GAP) / (1 - 2 * GAP):.2f}), paint #{'%02X%02X%02X' % body_color(obj)}"
            if name.startswith("base_"):
                bases[name[5:]] = (obj, body_color(obj), grown)
            else:
                save_safe(obj, os.path.join(OUT, name + ".png"))
            print(line)
    # TJ-003: the 7 paints of the other vehicles, from the yellow, lilac and beige drawings
    for paint, hexa, car, truck in PAINTS:
        for kind, base_name in (("Car", car), ("Truck", truck)):
            key = kind + "_" + base_name
            if key not in bases:
                problems.append(f"{kind}_{paint}: base drawing {key} missing")
                continue
            obj, base, band = bases[key]
            if kind == "Truck":
                obj = add_seams(obj, base, band)
            out = recolor(obj, base, hexa)
            save_safe(out, os.path.join(OUT, f"{kind}_{paint}.png"))
            print(f"  {kind}_{paint}: from {key} (paint #{'%02X%02X%02X' % base}) -> #{hexa}, painted pixels "
                  f"{100.0 * float((paint_weight(obj, base) > 0.5).sum()) / max(1, int((obj[..., 3] > 0).sum())):.0f}%")
    if problems:
        print("PROBLEMS:")
        for p in problems:
            print("  - " + p)
        sys.exit(1)
    print("OK")


if __name__ == "__main__":
    main()
