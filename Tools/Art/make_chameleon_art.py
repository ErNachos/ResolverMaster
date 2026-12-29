"""Prepare the Cami drawings made with Gemini for the game (CM-001).

Input (read only, never modified):
    ArtSource/CM/CM_Cami.png    4 poses side by side on white: normal, worried, happy (hidden), scared; GREEN body
    ArtSource/CM/CM_Bird.png    3 poses side by side on white: flying, looking down, flying away disappointed
    ArtSource/Cards/CM.png      the Home card
Output (same names and canvas sizes as the placeholders drawn by Editor/Chameleon/ChameleonPlaceholderArt.cs, which they replace):
    Assets/Art/Chameleon/Cami_<Pose>_Body.png / _Details.png, Bird_<Pose>.png, Assets/Art/Cards/card_chameleon.png
A file that is not there yet is skipped (its placeholders stay).

Cami changes color in the game, so every pose is split in two layers of one canvas (the body paint, as for the cars of TJ-003,
is found by its hue):
    _Body      the green paint as a grey shading (1 = the flat paint), which the game multiplies by the zone color;
    _Details   everything else (black outline, eyes, mouth, belly, sweat drops), drawn over the body.
All the poses of one sheet get the same scale, so Cami does not grow or shrink when the pose changes. Nothing is scaled up.

Usage (from the project root):  python Tools/Art/make_chameleon_art.py    then in Unity: Resolver Master > Cami > Importa disegni
"""
import argparse
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_trafficjam_art import paint_weight, srgb_to_lin  # noqa: E402  (the paint mask of TJ-003)
from sprite_cut import crop, load_sheet, save_safe, split_columns  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CAMI_POSES = ["Normal", "Worried", "Happy", "Scared"]
BIRD_POSES = ["Fly", "Look", "Leave"]
CAMI_CANVAS = (384, 384)        # keep in sync with ChameleonArt
BIRD_CANVAS = (512, 384)
CARD_MAX = 960
MARGIN = 6
BODY_SHADE = 0.95               # the flat paint in the grey body layer (a little room for the drawing's own highlights)


def poses(path, names):
    sheet, alpha = load_sheet(path)
    ranges = split_columns(alpha)
    if len(ranges) != len(names):
        sys.exit(f"{os.path.basename(path)}: {len(ranges)} objects found, {len(names)} expected (side by side, apart)")
    return [crop(sheet[:, x0:x1]) for x0, x1 in ranges]


def common_scale(objects, canvas):
    w = max(o.shape[1] for o in objects)
    h = max(o.shape[0] for o in objects)
    return min(1.0, (canvas[0] - 2 * MARGIN) / w, (canvas[1] - 2 * MARGIN) / h)


def on_canvas(obj, scale, canvas, bottom):
    """The object scaled down and placed on a transparent canvas, centred across (and standing on the bottom for Cami)."""
    if scale < 1.0:
        size = (max(1, round(obj.shape[1] * scale)), max(1, round(obj.shape[0] * scale)))
        obj = np.asarray(Image.fromarray(obj, "RGBA").convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA"))
    h, w = obj.shape[:2]
    out = np.zeros((canvas[1], canvas[0], 4), dtype=np.uint8)
    x = (canvas[0] - w) // 2
    y = canvas[1] - MARGIN - h if bottom else (canvas[1] - h) // 2
    out[y:y + h, x:x + w] = obj
    return out


def body_paint(rgba):
    """The flat green of the drawing: the median of its clearly green, lit pixels."""
    rgb = rgba[..., :3].astype(np.float64)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    green = (rgba[..., 3] > 200) & (g > 70) & (g > r * 1.15) & (g > b * 1.15)
    if green.sum() < 500:
        sys.exit("Cami: no green body found (the body must be green: the game recolors it)")
    return np.median(rgb[green], axis=0)


def split_body(rgba, base):
    """(body as grey shading, details): composited (details over body) they give the drawing again, with a grey body."""
    w = paint_weight(rgba, base)
    alpha = rgba[..., 3].astype(np.float64)
    lum = srgb_to_lin(rgba[..., :3].astype(np.float64)) @ np.array([0.2126, 0.7152, 0.0722])
    base_lum = float(srgb_to_lin(np.array(base, dtype=np.float64)) @ np.array([0.2126, 0.7152, 0.0722]))
    # the tint multiplies in gamma space (UI vertex color), so the shading is converted back to gamma
    shade = np.clip((lum / max(base_lum, 1e-6)) ** (1 / 2.2) * BODY_SHADE, 0.0, 1.0) * 255.0
    body = np.zeros_like(rgba)
    body[..., :3] = shade[..., None].round().astype(np.uint8)
    body[..., 3] = np.where(w > 0.01, alpha, 0).astype(np.uint8)
    details = rgba.copy()
    details[..., 3] = (alpha * (1.0 - w)).round().astype(np.uint8)
    return body, details


def make_cami(source, out):
    objects = poses(source, CAMI_POSES)
    scale = common_scale(objects, CAMI_CANVAS)
    base = body_paint(objects[0])
    for name, obj in zip(CAMI_POSES, objects):
        body, details = split_body(on_canvas(obj, scale, CAMI_CANVAS, True), base)
        save_safe(body, os.path.join(out, f"Cami_{name}_Body.png"))
        save_safe(details, os.path.join(out, f"Cami_{name}_Details.png"))
    print(f"Cami: 4 poses, scale {scale:.2f}, paint #{int(base[0]):02X}{int(base[1]):02X}{int(base[2]):02X}")


def make_bird(source, out):
    objects = poses(source, BIRD_POSES)
    scale = common_scale(objects, BIRD_CANVAS)
    for name, obj in zip(BIRD_POSES, objects):
        save_safe(on_canvas(obj, scale, BIRD_CANVAS, False), os.path.join(out, f"Bird_{name}.png"))
    print(f"Bird: 3 poses, scale {scale:.2f}")


def make_card(source, out_path):
    sheet, _ = load_sheet(source)
    obj = crop(sheet)
    scale = min(1.0, CARD_MAX / max(obj.shape[0], obj.shape[1]))
    size = (round(obj.shape[1] * scale), round(obj.shape[0] * scale))
    if scale < 1.0:
        obj = np.asarray(Image.fromarray(obj, "RGBA").convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA"))
    save_safe(obj, out_path)
    print(f"Card: {obj.shape[1]}x{obj.shape[0]}")


def main():
    args = argparse.ArgumentParser()
    args.add_argument("--source", default=os.path.join(ROOT, "ArtSource"), help="folder holding CM/ and Cards/")
    args.add_argument("--assets", default=os.path.join(ROOT, "Assets", "Art"), help="folder receiving Chameleon/ and Cards/")
    a = args.parse_args()
    out = os.path.join(a.assets, "Chameleon")
    jobs = [
        (os.path.join(a.source, "CM", "CM_Cami.png"), lambda s: make_cami(s, out)),
        (os.path.join(a.source, "CM", "CM_Bird.png"), lambda s: make_bird(s, out)),
        (os.path.join(a.source, "Cards", "CM.png"), lambda s: make_card(s, os.path.join(a.assets, "Cards", "card_chameleon.png"))),
    ]
    for source, job in jobs:
        if os.path.isfile(source):
            job(source)
        else:
            print(f"not there yet, placeholders kept: {os.path.relpath(source, a.source)}")


if __name__ == "__main__":
    main()
