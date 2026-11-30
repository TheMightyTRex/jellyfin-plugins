# Jellyfin catalogue logo for Direct play advisor (16:9, 1280 by 720), on the same dark blue as the other plug-ins:
# a play button with a straight arrow (direct play) and a bent arrow (converted). Writes ../images/logo.png.
#   python3 direct-play-advisor/tools/make-logo.py [FONT]   (FONT defaults to the design system's Atkinson Hyperlegible Next)
import os, sys
from PIL import Image, ImageDraw, ImageFont
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "images", "logo.png")
W, H, S = 1280, 720, 3
img = Image.new("RGB", (W * S, H * S)); d = ImageDraw.Draw(img)
top, bot = (0x16, 0x2c, 0x5c), (0x0a, 0x14, 0x30)
for y in range(H * S):
    t = y / (H * S); d.line([(0, y), (W * S, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(top, bot)))
s = lambda *v: [int(x * S) for x in v]
WHITE, TEAL, AMBER = (255, 255, 255), (0x2a, 0x9d, 0x8f), (0xf2, 0x9a, 0x3c)
d.rounded_rectangle(s(90, 170, 470, 470), radius=24 * S, outline=WHITE, width=6 * S, fill=(0x10, 0x18, 0x2c))
d.polygon(s(230, 240, 230, 400, 350, 320), fill=WHITE)
d.line(s(520, 250, 760, 250), fill=TEAL, width=14 * S); d.polygon(s(760, 220, 760, 280, 810, 250), fill=TEAL)
d.line(s(520, 390, 640, 390, 700, 330, 760, 330), fill=AMBER, width=14 * S, joint="curve"); d.polygon(s(760, 300, 760, 360, 810, 330), fill=AMBER)
try:
    f = ImageFont.truetype(sys.argv[1] if len(sys.argv) > 1 else "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 70 * S)
except OSError:
    f = ImageFont.load_default()
d.text(s(90, 540), "Direct play advisor", font=f, fill=WHITE)
img.resize((W, H), Image.LANCZOS).save(OUT)
