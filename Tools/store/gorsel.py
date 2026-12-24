"""Mağaza görselleri: gerçek Unity kareleri (ham/) + başlık. python gorsel.py <çıktı> → <çıktı>/<dil>/1..6.png (1290x2796)"""
import os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from listing import CAP
R = os.path.dirname(os.path.abspath(__file__)); F = R + "/../../Unity/DevMutfak/Assets/DevMutfak/Resources/fonts/DM-Display.ttf"
W, H = 1290, 2796; BG = [("#7a45d6", "#4b2aa8"), ("#ff8fb1", "#e2447f"), ("#ff9f45", "#e8622c"), ("#27b0a4", "#0f7f86"), ("#3f7fe8", "#232c7d"), ("#ffc233", "#f08a1c")]
h2 = lambda s: tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))
def bg(a, b):
    g = Image.new("RGB", (1, H)); [g.putpixel((0, y), tuple(int(p + (q - p) * y / H) for p, q in zip(h2(a), h2(b)))) for y in range(H)]; im = g.resize((W, H))
    o = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(o)
    for x, y, r in ((120, 260, 210), (1190, 700, 300), (60, 1900, 330), (1220, 2350, 240)): d.ellipse((x - r, y - r, x + r, y + r), fill=(255, 255, 255, 22))
    im.paste(o, (0, 0), o); return im
def one(i, text):
    im = bg(*BG[i]); d = ImageDraw.Draw(im); size = 132
    while True:
        f = ImageFont.truetype(F, size)
        if max(d.textlength(l, font=f) for l in text.split("\n")) <= W - 120: break
        size -= 4
    y = 150
    for l in text.split("\n"):
        d.text((W / 2, y + 8), l, font=f, fill=(0, 0, 0, 60) and tuple(int(c * .55) for c in h2(BG[i][1])), anchor="ma"); d.text((W / 2, y), l, font=f, fill="white", anchor="ma"); y += int(size * 1.08)
    s = Image.open(f"{R}/ham/{i + 1}.png").convert("RGB"); w = 1040; h = round(s.height * w / s.width); s = s.resize((w, h), Image.LANCZOS); x0, y0 = (W - w) // 2, 540
    sh = Image.new("L", (W, H), 0); ImageDraw.Draw(sh).rounded_rectangle((x0 - 20, y0 + 20, x0 + w + 20, y0 + h + 60), 110, fill=110); im.paste((20, 10, 40), (0, 0), sh.filter(ImageFilter.GaussianBlur(40)))
    d.rounded_rectangle((x0 - 24, y0 - 24, x0 + w + 24, y0 + h + 24), 120, fill="#fffaf0"); m = Image.new("L", (w * 2, h * 2), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, w * 2 - 1, h * 2 - 1), 196, fill=255); im.paste(s, (x0, y0), m.resize((w, h))); return im
if __name__ == "__main__":
    for l, c in CAP.items():
        os.makedirs(f"{sys.argv[1]}/{l}", exist_ok=True)
        for i, t in enumerate(c): one(i, t).save(f"{sys.argv[1]}/{l}/{i + 1}.png")
