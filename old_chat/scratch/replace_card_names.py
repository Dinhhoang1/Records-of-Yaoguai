import ast
import glob
import os
import re
import shutil
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONT_PATH = r"C:\Windows\Fonts\segoeuib.ttf"
BACKUP_NOSTAR_DIR = r"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\card_backups_nostar"

def load_hero_card_map():
    guid_map = {}
    for m in glob.glob(r"Assets/**/*.meta", recursive=True):
        with open(m, "r", encoding="utf-8", errors="ignore") as f:
            txt = f.read()
        mm = re.search(r"guid:\s*([0-9a-f]+)", txt)
        if mm:
            guid_map[mm.group(1)] = m[:-5]

    items = []
    for h in sorted(glob.glob(r"Assets/Resources/Data/Heroes/*.asset")):
        with open(h, "r", encoding="utf-8", errors="ignore") as f:
            txt = f.read()
        hid = re.search(r"heroId:\s*(\S+)", txt).group(1)
        nm = re.search(r"heroName:\s*(.+)", txt).group(1).strip()
        if nm.startswith('"') and nm.endswith('"'):
            nm = nm[1:-1]
        nm = ast.literal_eval(f'"{nm}"')
        cs = re.search(r"cardSprite:\s*\{fileID:\s*[^,]+,\s*guid:\s*([0-9a-f]+)", txt).group(1)
        items.append((hid, nm, guid_map[cs]))
    return items

def find_white_box(arr):
    H, W = arr.shape[:2]
    col = arr[int(H * 0.78):int(H * 0.96), int(W * 0.13), :3]
    is_white = (col.min(axis=1) >= 232) & ((col.max(axis=1) - col.min(axis=1)) <= 12)
    ys = np.where(is_white)[0]
    splits = np.where(np.diff(ys) > 3)[0]
    first_run = ys[:splits[0] + 1] if len(splits) > 0 else ys
    y_top = int(H * 0.78) + int(first_run[0])
    y_bot = int(H * 0.78) + int(first_run[-1])

    y_mid = (y_top + y_bot) // 2
    row = arr[y_mid, :, :3]
    row_white = (row.min(axis=1) >= 232) & ((row.max(axis=1) - row.min(axis=1)) <= 12) & (np.arange(W) > int(W * 0.05)) & (np.arange(W) < int(W * 0.95))
    xs = np.where(row_white)[0]
    x_left = int(xs[0])
    x_right = int(xs[-1])
    return x_left, x_right, y_top, y_bot

def replace_nameplate(arr, hero_name):
    H, W = arr.shape[:2]
    x_left, x_right, y_top, y_bot = find_white_box(arr)

    # 1. Clean interior of white nameplate box safely inside rounded corners
    arr[y_top + 6 : y_bot - 5, x_left + 32 : x_right - 32, :3] = 255

    # 2. Clean any stray black calligraphy strokes touching top/bottom lip of nameplate
    y_e0 = max(0, y_top - 8)
    y_e1 = min(H, y_bot + 24)
    x_e0 = x_left + 80
    x_e1 = x_right - 80
    patch = arr[y_e0:y_e1, x_e0:x_e1, :3]
    chroma = patch.max(axis=2) - patch.min(axis=2)
    lum = patch.mean(axis=2)
    raw_ink = (chroma < 55) & (lum < 215)
    # Dilate slightly to include anti-aliased edge halo
    ink_mask = np.array(Image.fromarray((raw_ink.astype(np.uint8) * 255)).filter(ImageFilter.MaxFilter(5))) > 128

    for py in range(y_e1 - y_e0):
        abs_y = y_e0 + py
        xs_ink = np.where(ink_mask[py])[0]
        if len(xs_ink) == 0:
            continue
        if y_top <= abs_y <= y_bot:
            arr[abs_y, x_e0 + xs_ink, :3] = 255
        else:
            splits = np.where(np.diff(xs_ink) > 1)[0] + 1
            for run in np.split(xs_ink, splits):
                lx = max(x_e0, x_e0 + int(run[0]) - 2)
                rx = min(x_e1 - 1, x_e0 + int(run[-1]) + 2)
                lc = arr[abs_y, lx, :3].astype(np.float32)
                rc = arr[abs_y, rx, :3].astype(np.float32)
                n = len(run)
                for k, px in enumerate(run):
                    t = (k + 1) / (n + 1)
                    arr[abs_y, x_e0 + int(px), :3] = np.clip((1 - t) * lc + t * rc, 0, 255).astype(np.uint8)

    img = Image.fromarray(arr)
    draw = ImageDraw.Draw(img)
    max_w = (x_right - x_left) * 0.80
    font_size = 116
    font = ImageFont.truetype(FONT_PATH, font_size)
    while font_size > 72:
        font = ImageFont.truetype(FONT_PATH, font_size)
        bbox = draw.textbbox((0, 0), hero_name, font=font)
        if (bbox[2] - bbox[0]) <= max_w:
            break
        font_size -= 4

    cx = (x_left + x_right) // 2
    cy = (y_top + y_bot) // 2
    draw.text((cx, cy), hero_name, font=font, fill=(32, 28, 26, 255), anchor="mm")
    return np.array(img), (x_left, x_right, y_top, y_bot, font_size)

if __name__ == "__main__":
    os.makedirs(BACKUP_NOSTAR_DIR, exist_ok=True)
    items = load_hero_card_map()
    for hid, nm, path in items:
        bak = os.path.join(BACKUP_NOSTAR_DIR, os.path.basename(path))
        if not os.path.exists(bak):
            shutil.copy2(path, bak)
        arr = np.array(Image.open(bak).convert("RGBA"))
        out, info = replace_nameplate(arr, nm)
        Image.fromarray(out).save(path)
        if hid == "hero_yeuho":
            Image.fromarray(out).crop((0, info[2] - 200, out.shape[1], out.shape[0])).save(
                rf"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\name_preview_hero_yeuho.png"
            )
        print(f"Updated {hid:16s} ({nm:15s}) -> font={info[4]} box={info[:4]} | {os.path.basename(path)}")
