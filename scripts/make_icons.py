"""Mod icon (256x256, assets/icon.png) composed from the game's own sprites, on the game's item-card panel.

Needs UnityPy and Pillow: pip install UnityPy pillow, then python scripts/make_icons.py
Sprites are read straight from the installed game; nothing extracted is committed.
"""
import os
import sys
from pathlib import Path

import UnityPy
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
BUNDLES = Path(os.environ.get(
    "SULFUR_DIR", r"C:\Program Files (x86)\Steam\steamapps\common\SULFUR")) / "Sulfur_Data/StreamingAssets/aa/StandaloneWindows64"

S = 512  # working size, downsampled to 256 at the end (sprites stay at ~native resolution)

# Colours sampled from the game's ItemDescriptionPanel / BorderSlicedNarrow sprites.
PANEL = (46, 68, 76, 255)
PANEL_DARK = (33, 50, 56, 255)
BORDER = (255, 174, 66, 255)

WANTED = {"itemCookbookForest", "itemRecipe", "ItemMushroomSoup"}


def load_sprites():
    env = UnityPy.load(str(BUNDLES / "onstartup_assets_all.bundle"))
    out = {}
    for obj in env.objects:
        if obj.type.name != "Sprite":
            continue
        try:
            name = obj.peek_name().strip()
        except Exception:
            continue
        if name in WANTED and name not in out:
            out[name] = obj.read().image.convert("RGBA")
    missing = WANTED - out.keys()
    if missing:
        sys.exit(f"missing sprites: {missing}")
    return out


def panel():
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, S - 1, S - 1], radius=34, fill=BORDER)
    d.rounded_rectangle([6, 6, S - 7, S - 7], radius=29, fill=PANEL)
    # soft inner vignette, like the game's dark UI
    vig = Image.new("L", (S, S), 0)
    ImageDraw.Draw(vig).rounded_rectangle([60, 60, S - 60, S - 60], radius=80, fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(70))
    dark = Image.new("RGBA", (S, S), PANEL_DARK)
    inner = Image.new("L", (S, S), 0)
    ImageDraw.Draw(inner).rounded_rectangle([6, 6, S - 7, S - 7], radius=29, fill=255)
    mask = Image.composite(Image.new("L", (S, S), 0), inner, vig)
    img.paste(dark, (0, 0), mask)
    return img


def fit(sprite, height=None, width=None, angle=0):
    w, h = sprite.size
    k = height / h if height else width / w
    im = sprite.resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS)
    return im.rotate(angle, resample=Image.BICUBIC, expand=True) if angle else im


def put(canvas, sprite, cx, cy, shadow=True):
    x, y = round(cx - sprite.width / 2), round(cy - sprite.height / 2)
    if shadow:
        a = sprite.getchannel("A").filter(ImageFilter.GaussianBlur(6)).point(lambda v: v * 0.45)
        sh = Image.new("RGBA", sprite.size, (10, 16, 18, 255))
        sh.putalpha(a)
        canvas.alpha_composite(sh, (x + 6, y + 8))
    canvas.alpha_composite(sprite, (x, y))


def cookbook(sp):
    img = panel()
    put(img, fit(sp["itemRecipe"], height=250, angle=-12), 345, 205)
    put(img, fit(sp["itemCookbookForest"], height=330, angle=6), 215, 250)
    put(img, fit(sp["ItemMushroomSoup"], width=230), 350, 395)
    return img


def main():
    out = ROOT / "assets" / "icon.png"
    cookbook(load_sprites()).resize((256, 256), Image.LANCZOS).save(out, optimize=True)
    print("wrote", out)


if __name__ == "__main__":
    main()
