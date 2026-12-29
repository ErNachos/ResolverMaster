"""Prepare the Cami drawings made with Gemini for the game (CM-001).

Input (read only, never modified):
    ArtSource/CM/CM_Cami.png    4 poses side by side on white: normal, worried, happy (hidden), scared; GREEN body
    ArtSource/CM/CM_Bird.png    3 poses side by side on white: flying, looking down, flying away disappointed
    ArtSource/Cards/CM.png      the Home card (also found as ArtSource/CM/CM.png); a full illustration loses the plain
                                bands at the top and bottom (CARD_KEEP) and gets rounded corners
Output (same names as the placeholders drawn by Editor/Chameleon/ChameleonPlaceholderArt.cs, which they replace):
    Assets/Art/Chameleon/Cami_<Pose>_Body.png / _Details.png, Bird_<Pose>.png, Assets/Art/Cards/card_chameleon.png
CM-002:
    ArtSource/CM/CM_Stone.png   one stone on white -> Assets/Art/Chameleon/Stone.png (192x192, transparent)
    ArtSource/CM/CM_Bg_*.png    the 7 chapter backgrounds -> Assets/Art/Backdrops/Chameleon/ at 1080x2520: centre cut to the
                                3:7 shape, then resized, never stretched
A file that is not there yet is skipped (its placeholders stay, or the background drawn by code).

Two cleanups on top of the common cutting (the sheets are anti-aliased on white):
    edges   the outer EDGE pixels of a silhouette are a mix of the black outline and the white sheet: they become black with the
            matching transparency (no light speckles around the drawing on a dark square);
    gaps    white closed in by the drawing (between Cami's legs) is background too: every closed white area in the lower part of a
            pose (below GAP_BELOW of its height: the eyes are higher) is removed.

Cami changes color in the game, so every pose is split in two layers of one canvas (the body paint, as for the cars of TJ-003,
is found by its hue):
    _Body      the green paint as a grey shading (1 = the flat paint), which the game multiplies by the zone color;
    _Details   everything else (black outline, eyes, mouth, belly, sweat drops), drawn over the body.
All the poses of one sheet get the same scale and canvas, so Cami does not grow or shrink when the pose changes. Nothing is scaled
up: the canvas is only as big as the largest pose (square for Cami, 4:3 for the bird, never over CAMI_CANVAS / BIRD_CANVAS), so the
character fills it and is as big on screen as intended. The game expects every drawing to face right (MIRRORED: the ones that do not).

Usage (from the project root):  python Tools/Art/make_chameleon_art.py    then in Unity: Resolver Master > Cami > Importa disegni
"""
import argparse
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_trafficjam_art import paint_weight, srgb_to_lin  # noqa: E402  (the paint mask of TJ-003)
from sprite_cut import PAD, WHITE_MIN, crop, load_sheet, save_safe, split_columns  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CAMI_POSES = ["Normal", "Worried", "Happy", "Scared"]
BIRD_POSES = ["Fly", "Look", "Leave"]
CAMI_CANVAS = (384, 384)        # keep in sync with ChameleonArt
BIRD_CANVAS = (512, 384)
CARD_MAX = 960
STONE_SIZE = 192
STONE_MARGIN = 3
BACKDROP = (1080, 2520)
BACKDROPS = ["Prato", "Bosco", "Torrente", "Giungla", "Mercato", "Barriera", "Tempio"]
CARD_KEEP = (0.10, 0.89)        # an opaque card: the rows kept (share of the height), so it is about square like the other cards
CARD_CORNER = 0.06              # corner radius of an opaque card, as a share of its shorter side
EDGE = 2.0                      # pixels from the background that are outline fading into the sheet
EDGE_DARK = 40.0                # a pixel this dark (or darker) on the edge is fully outline
GAP_BELOW = 0.7                 # Cami: closed white lower than this share of the pose is a gap between the legs
GAP_MIN_PX = 30
MIRRORED = {"Leave"}            # CM_Bird.png: the bird flying away is drawn facing left
MARGIN = 6
BODY_SHADE = 0.95               # the flat paint in the grey body layer (a little room for the drawing's own highlights)


def poses(path, names):
    sheet, alpha = load_sheet(path)
    ranges = split_columns(alpha)
    if len(ranges) != len(names):
        sys.exit(f"{os.path.basename(path)}: {len(ranges)} objects found, {len(names)} expected (side by side, apart)")
    return [crop(sheet[:, x0:x1]) for x0, x1 in ranges]


def clear_gaps(obj):
    """Makes transparent the white closed in by the lower part of a pose."""
    white = (obj[..., 3] > 0) & np.all(obj[..., :3] >= WHITE_MIN, axis=2)
    labels, count = ndimage.label(white)
    for i in range(1, count + 1):
        ys, xs = np.nonzero(labels == i)
        if len(ys) >= GAP_MIN_PX and ys.mean() > GAP_BELOW * obj.shape[0]:
            obj[ys, xs, 3] = 0
    return obj


def soften_edges(obj):
    """The outer pixels of the silhouette as black outline with the transparency that matches how light they are."""
    alpha = obj[..., 3].astype(np.float64)
    edge = (alpha > 0) & (ndimage.distance_transform_edt(alpha > 127) <= EDGE)
    lum = obj[..., :3].astype(np.float64).mean(axis=2)
    cover = np.clip((255.0 - lum) / (255.0 - EDGE_DARK), 0.0, 1.0)
    obj[..., 3] = np.where(edge, np.minimum(alpha, 255.0 * cover), alpha).round().astype(np.uint8)
    obj[..., :3][edge] = 0
    return obj


def common_scale(objects, canvas):
    w = max(o.shape[1] for o in objects)
    h = max(o.shape[0] for o in objects)
    return min(1.0, (canvas[0] - 2 * MARGIN) / w, (canvas[1] - 2 * MARGIN) / h)


def fitted_canvas(objects, scale, ratio, largest):
    """The smallest canvas of width / height = ratio holding every scaled object with its margin, never over the largest."""
    w = max(round(o.shape[1] * scale) for o in objects) + 2 * MARGIN
    h = max(round(o.shape[0] * scale) for o in objects) + 2 * MARGIN
    height = min(largest[1], int(np.ceil(max(h, w / ratio) / 3.0)) * 3)
    return (round(height * ratio), height)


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
    objects = [soften_edges(clear_gaps(o)) for o in poses(source, CAMI_POSES)]
    scale = common_scale(objects, CAMI_CANVAS)
    base = body_paint(objects[0])
    canvas = fitted_canvas(objects, scale, 1.0, CAMI_CANVAS)
    for name, obj in zip(CAMI_POSES, objects):
        body, details = split_body(on_canvas(obj, scale, canvas, True), base)
        save_safe(body, os.path.join(out, f"Cami_{name}_Body.png"))
        save_safe(details, os.path.join(out, f"Cami_{name}_Details.png"))
    print(f"Cami: 4 poses, scale {scale:.2f}, canvas {canvas[0]}x{canvas[1]}, paint #{int(base[0]):02X}{int(base[1]):02X}{int(base[2]):02X}")


def make_bird(source, out):
    objects = [soften_edges(o) for o in poses(source, BIRD_POSES)]
    scale = common_scale(objects, BIRD_CANVAS)
    canvas = fitted_canvas(objects, scale, 4.0 / 3.0, BIRD_CANVAS)
    for name, obj in zip(BIRD_POSES, objects):
        if name in MIRRORED:
            obj = obj[:, ::-1].copy()
        save_safe(on_canvas(obj, scale, canvas, False), os.path.join(out, f"Bird_{name}.png"))
    print(f"Bird: 3 poses, scale {scale:.2f}, canvas {canvas[0]}x{canvas[1]}")


def round_corners(rgba, radius):
    """Anti-aliased rounded corners (inside the transparent margin of crop)."""
    h, w = rgba.shape[0] - 2 * PAD, rgba.shape[1] - 2 * PAD
    y, x = np.mgrid[0:h, 0:w] + 0.5
    dx = np.maximum(np.maximum(radius - x, x - (w - radius)), 0.0)
    dy = np.maximum(np.maximum(radius - y, y - (h - radius)), 0.0)
    cover = np.clip(radius - np.hypot(dx, dy) + 0.5, 0.0, 1.0)
    inner = rgba[PAD:PAD + h, PAD:PAD + w, 3]
    inner[:] = (inner * cover).round().astype(np.uint8)


def make_card(source, out_path):
    sheet, _ = load_sheet(source)
    if (sheet[..., 3] == 255).all():   # a full illustration (no white around it)
        sheet = sheet[round(CARD_KEEP[0] * sheet.shape[0]):round(CARD_KEEP[1] * sheet.shape[0])]
    obj = crop(sheet)
    scale = min(1.0, CARD_MAX / max(obj.shape[0], obj.shape[1]))
    size = (round(obj.shape[1] * scale), round(obj.shape[0] * scale))
    if scale < 1.0:
        obj = np.asarray(Image.fromarray(obj, "RGBA").convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA"))
    obj = np.array(obj)
    if (obj[PAD:-PAD, PAD:-PAD, 3] == 255).all():   # no white background around it: a full illustration, its corners rounded
        round_corners(obj, CARD_CORNER * min(obj.shape[0] - 2 * PAD, obj.shape[1] - 2 * PAD))
    save_safe(obj, out_path)
    print(f"Card: {obj.shape[1]}x{obj.shape[0]}")


def make_stone(source, out_path):
    sheet, _ = load_sheet(source)
    obj = soften_edges(np.array(crop(sheet, 0)))
    scale = (STONE_SIZE - 2 * STONE_MARGIN) / max(obj.shape[0], obj.shape[1])
    size = (round(obj.shape[1] * scale), round(obj.shape[0] * scale))
    small = np.asarray(Image.fromarray(obj, "RGBA").convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA"))
    out = np.zeros((STONE_SIZE, STONE_SIZE, 4), dtype=np.uint8)
    x, y = (STONE_SIZE - size[0]) // 2, (STONE_SIZE - size[1]) // 2
    out[y:y + size[1], x:x + size[0]] = small
    save_safe(out, out_path)
    print(f"Stone: {STONE_SIZE}x{STONE_SIZE} from {obj.shape[1]}x{obj.shape[0]}")


def make_backdrop(source, out_path):
    image = Image.open(source).convert("RGB")
    ratio = BACKDROP[0] / BACKDROP[1]
    w, h = image.size
    cut_w, cut_h = (round(h * ratio), h) if w / h > ratio else (w, round(w / ratio))
    left, top = (w - cut_w) // 2, h - cut_h   # the ground (bottom) is the part that must stay
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    tmp = out_path + ".tmp"
    image.crop((left, top, left + cut_w, top + cut_h)).resize(BACKDROP, Image.LANCZOS).save(tmp, format="PNG", optimize=True)
    os.replace(tmp, out_path)
    print(f"Backdrop {os.path.basename(out_path)}: {w}x{h} cut to {cut_w}x{cut_h}, resized to {BACKDROP[0]}x{BACKDROP[1]}")


def main():
    args = argparse.ArgumentParser()
    args.add_argument("--source", default=os.path.join(ROOT, "ArtSource"), help="folder holding CM/ and Cards/")
    args.add_argument("--assets", default=os.path.join(ROOT, "Assets", "Art"), help="folder receiving Chameleon/ and Cards/")
    a = args.parse_args()
    out = os.path.join(a.assets, "Chameleon")
    card = os.path.join(a.source, "Cards", "CM.png")
    if not os.path.isfile(card):
        card = os.path.join(a.source, "CM", "CM.png")
    jobs = [
        (os.path.join(a.source, "CM", "CM_Cami.png"), lambda s: make_cami(s, out)),
        (os.path.join(a.source, "CM", "CM_Bird.png"), lambda s: make_bird(s, out)),
        (card, lambda s: make_card(s, os.path.join(a.assets, "Cards", "card_chameleon.png"))),
        (os.path.join(a.source, "CM", "CM_Stone.png"), lambda s: make_stone(s, os.path.join(out, "Stone.png"))),
    ]
    for name in BACKDROPS:
        target = os.path.join(a.assets, "Backdrops", "Chameleon", f"CM_bg_{name.lower()}.png")
        jobs.append((os.path.join(a.source, "CM", f"CM_Bg_{name}.png"), lambda s, t=target: make_backdrop(s, t)))
    for source, job in jobs:
        if os.path.isfile(source):
            job(source)
        else:
            print(f"not there yet, placeholders kept: {os.path.relpath(source, a.source)}")


if __name__ == "__main__":
    main()
