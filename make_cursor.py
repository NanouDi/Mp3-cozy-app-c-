from PIL import Image
'''Construit le curseur Windows de l’application à partir de ui/Assets/mouse.png.'''

import struct
from pathlib import Path

assets = Path(__file__).resolve().parent / "ui" / "Assets"
size = 64
img = Image.open(assets / "mouse.png").convert("RGBA").resize((size, size), Image.Resampling.LANCZOS)
pixels = img.load()
xor_mask = bytearray()
and_mask = bytearray()
row_bytes = ((size + 31) // 32) * 4

for y in range(size - 1, -1, -1):
    row_mask = bytearray(row_bytes)
    for x in range(size):
        red, green, blue, alpha = pixels[x, y]
        xor_mask.extend((blue, green, red, alpha))
        if alpha == 0:
            row_mask[x // 8] |= 1 << (7 - x % 8)
    and_mask.extend(row_mask)

image_data = (
    struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, len(xor_mask), 0, 0, 0, 0)
    + xor_mask
    + and_mask
)
header = struct.pack("<HHH", 0, 2, 1)
entry = struct.pack("<BBBBHHII", size, size, 0, 0, 45, 11, len(image_data), 22)
(assets / "mouse.cur").write_bytes(header + entry + image_data)
print(assets / "mouse.cur", "créé")