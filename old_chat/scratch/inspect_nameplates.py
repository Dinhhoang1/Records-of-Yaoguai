import ast
import glob
import os
import re
import numpy as np
from PIL import Image

guid_map = {}
for m in glob.glob(r"Assets/**/*.meta", recursive=True):
    with open(m, "r", encoding="utf-8", errors="ignore") as f:
        txt = f.read()
    mm = re.search(r"guid:\s*([0-9a-f]+)", txt)
    if mm:
        guid_map[mm.group(1)] = m[:-5]

for h in sorted(glob.glob(r"Assets/Resources/Data/Heroes/*.asset")):
    with open(h, "r", encoding="utf-8", errors="ignore") as f:
        txt = f.read()
    hid = re.search(r"heroId:\s*(\S+)", txt).group(1)
    nm = re.search(r"heroName:\s*(.+)", txt).group(1).strip()
    if nm.startswith('"') and nm.endswith('"'):
        nm = nm[1:-1]
    nm = ast.literal_eval(f'"{nm}"')
    cs = re.search(r"cardSprite:\s*\{fileID:\s*[^,]+,\s*guid:\s*([0-9a-f]+)", txt).group(1)
    path = guid_map[cs]

    arr = np.array(Image.open(path).convert("RGBA"))
    H, W = arr.shape[:2]
    # Scan vertical bright white strip at x = 0.22 * W in bottom 30%
    col = arr[int(H * 0.72):int(H * 0.96), int(W * 0.22), :3].sum(axis=1)
    ys = np.where(col > 670)[0]
    y_top = int(H * 0.72) + int(ys[0]) if len(ys) else -1
    y_bot = int(H * 0.72) + int(ys[-1]) if len(ys) else -1
    # Scan horizontal white nameplate width at y_mid = (y_top + y_bot)//2
    y_mid = (y_top + y_bot) // 2
    row = arr[y_mid, :, :3].sum(axis=1)
    xs = np.where((row > 670) & (np.arange(W) > int(W * 0.05)) & (np.arange(W) < int(W * 0.95)))[0]
    x_left = int(xs[0]) if len(xs) else -1
    x_right = int(xs[-1]) if len(xs) else -1
    bg_sample = tuple(int(v) for v in arr[y_mid, x_left + 40, :3]) if x_left > 0 else (255, 255, 255)
    print(f"{hid:16s} | {nm:18s} | {os.path.basename(path):20s} | x=[{x_left}..{x_right}] y=[{y_top}..{y_bot}] h={y_bot-y_top} bg={bg_sample}")
