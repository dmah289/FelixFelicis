# pile.py <dir> <name> [zoom]   Grid of pile close-ups: one row per variant, one column per captured frame.
import glob
import os
import sys
from PIL import Image

folder, name = sys.argv[1], sys.argv[2]
zoom = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
view = [float(x) for x in sys.argv[4].split(",")] if len(sys.argv) > 4 else [-3.2, -3.1, 3.2, -0.3]
files = sorted(glob.glob(os.path.join(folder, f"P_{name}_*.png")))
cells = {}
for path in files:
    variant, frame = os.path.basename(path)[:-4].split("_")[-2:]
    image = Image.open(path).convert("RGB")
    # Camera: orthographic size 5.8027 centred on the board; keep the funnel floor, x -3.2..3.2, y -4.3..-1.5.
    scale = image.height / (2 * 5.8027)
    cx, cy = image.width / 2, image.height / 2
    box = (int(cx + view[0] * scale), int(cy - view[3] * scale), int(cx + view[2] * scale), int(cy - view[1] * scale))
    crop = image.crop(box)
    width = int(640 * zoom)
    cells[(int(variant), int(frame))] = crop.resize((width, int(crop.height * width / crop.width)))
rows = max(k[0] for k in cells) + 1
cols = max(k[1] for k in cells) + 1
w, h = next(iter(cells.values())).size
sheet = Image.new("RGB", (cols * w, rows * h))
for (r, c), cell in cells.items():
    sheet.paste(cell, (c * w, r * h))
out = os.path.join(folder, f"W_{name}.png")
sheet.save(out)
print(out, sheet.size)
