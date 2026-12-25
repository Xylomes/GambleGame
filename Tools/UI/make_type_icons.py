# Icônes des 12 types de cartes pour le combat (Assets/Art/UI/Type_1.png … Type_12.png, ordre de CardDatabase.Kinds).
# Dessin blanc sur fond transparent, teinté dans Unity. Lancer : python Tools/UI/make_type_icons.py
import math, random
from PIL import Image, ImageDraw, ImageFilter
S = 1024; C = S // 2; W = (255, 255, 255, 255); NO = (0, 0, 0, 0)

def new(): im = Image.new('RGBA', (S, S), NO); return im, ImageDraw.Draw(im)
def disc(d, x, y, r, c=W): d.ellipse((x - r, y - r, x + r, y + r), fill=c)
def line(d, pts, w):
    d.line(pts, fill=W, width=w, joint='curve')
    for x, y in pts: disc(d, x, y, w / 2)
def star(d, x, y, r, inner=.38, n=4, rot=-90):
    d.polygon([(x + (r if i % 2 == 0 else r * inner) * math.cos(math.radians(rot + i * 180 / n)), y + (r if i % 2 == 0 else r * inner) * math.sin(math.radians(rot + i * 180 / n))) for i in range(2 * n)], fill=W)

def planet():
    im, d = new(); disc(d, C, C, 265)
    r = Image.new('RGBA', (S, S), NO); e = ImageDraw.Draw(r); e.ellipse((40, C - 135, S - 40, C + 135), outline=W, width=62)
    cut = Image.new('RGBA', (S, S), NO); e = ImageDraw.Draw(cut); e.ellipse((5, C - 172, S - 5, C + 172), outline=W, width=136)
    # l'anneau passe devant la planète en bas, derrière en haut
    half = Image.new('L', (S, S), 0); ImageDraw.Draw(half).rectangle((0, C, S, S), fill=255)
    a = im.getchannel('A'); a.paste(0, (0, 0), Image.composite(cut.getchannel('A'), Image.new('L', (S, S), 0), half)); im.putalpha(a)
    top = r.getchannel('A'); body = Image.new('L', (S, S), 0); ImageDraw.Draw(body).ellipse((C - 300, C - 300, C + 300, C + 300), fill=255)
    top.paste(0, (0, 0), Image.composite(body, Image.new('L', (S, S), 0), half.point(lambda v: 255 - v))); r.putalpha(top)
    im.alpha_composite(r); return im.rotate(20, Image.BICUBIC)
def comet():
    im, d = new(); x, y = 330, 690
    for a, l, w in ((-45, 760, 215), (-62, 560, 120), (-28, 560, 120)):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); d.polygon([(x - s * w, y + c * w), (x + s * w, y - c * w), (x + c * l, y + s * l)], fill=W)
    disc(d, x, y, 262, NO); disc(d, x, y, 215); return im
def galaxy():
    im, d = new()
    for o in (0, 180):
        for i in range(260):
            t = i / 259; a = math.radians(o + 20 + t * 285); r = 120 + 330 * t; disc(d, C + r * math.cos(a), C + r * math.sin(a), 74 * (1 - t) ** .7 + 14)
    disc(d, C, C, 150); return im.resize((S, int(S * .8)), Image.LANCZOS).crop((0, -102, S, S - 102)).rotate(20, Image.BICUBIC)
def nebula():
    im, d = new()
    for x, y, r in ((300, 600, 205), (500, 430, 245), (720, 580, 215), (510, 660, 200)): disc(d, x, y, r)
    star(d, 505, 545, 200, .3); a = im.getchannel('A'); m = Image.new('RGBA', (S, S), NO); star(ImageDraw.Draw(m), 505, 545, 205, .28); a.paste(0, (0, 0), m.getchannel('A')); im.putalpha(a)
    star(d, 850, 240, 120, .3); return im
def cluster():
    im, d = new()
    for x, y, r in ((C, C, 128), (C, 215, 86), (770, 365, 92), (790, 665, 76), (560, 820, 90), (285, 735, 84), (215, 440, 90), (345, 260, 54), (690, 200, 50), (905, 500, 46), (400, 620, 50), (660, 520, 44)): disc(d, x, y, r)
    return im
def probe():
    im, d = new(); d.rounded_rectangle((400, 330, 624, 694), 46, fill=W)
    for x0, x1 in ((40, 330), (694, 984)):
        d.rounded_rectangle((x0, 400, x1, 624), 24, fill=W); m = (x0 + x1) // 2; d.rectangle((m - 14, 400, m + 14, 624), fill=NO); d.rectangle((x0, 498, x1, 526), fill=NO)
    d.rectangle((330, 488, 694, 536), fill=W); d.pieslice((372, 100, 652, 380), 180, 360, fill=W); line(d, [(C, 240), (C, 340)], 40); line(d, [(C, 694), (C, 820)], 40); disc(d, C, 850, 52); return im.rotate(35, Image.BICUBIC)
def helmet():
    im, d = new(); d.ellipse((130, 90, 894, 830), fill=W); d.rounded_rectangle((230, 740, 794, 934), 80, fill=W)
    d.rounded_rectangle((225, 260, 799, 650), 190, fill=NO); d.rounded_rectangle((275, 310, 749, 600), 145, fill=W); d.polygon([(330, 600), (470, 310), (550, 310), (410, 600)], fill=NO); return im
def constellation():
    im, d = new(); p = [(130, 300), (365, 215), (520, 420), (700, 510), (640, 800), (905, 745), (700, 510)]
    line(d, p, 50)
    for (x, y), r in zip(p[:6], (78, 60, 68, 84, 66, 78)): disc(d, x, y, r)
    return im
def sun():
    im, d = new(); disc(d, C, C, 205)
    for i in range(8):
        a = math.radians(i * 45); r0, r1, w = 270, 480 if i % 2 == 0 else 400, 62; c, s = math.cos(a), math.sin(a)
        d.polygon([(C + r0 * c - w * s, C + r0 * s + w * c), (C + r0 * c + w * s, C + r0 * s - w * c), (C + r1 * c, C + r1 * s)], fill=W)
    return im
def rainbow():
    im, d = new(); y = 700
    for r in (470, 300): d.arc((C - r, y - r, C + r, y + r), 180, 360, fill=W, width=100)
    star(d, C, 700, 175, .36); return im
def mountains():
    im, d = new(); d.ellipse((C + 90, 130, C + 330, 370), fill=W)
    d.polygon([(40, 830), (400, 230), (600, 565), (690, 430), (984, 830)], fill=W); d.line([(560, 830), (690, 560)], fill=(0, 0, 0, 0), width=34)
    d.polygon([(400, 330), (318, 470), (368, 445), (412, 500), (450, 445), (490, 480)], fill=(0, 0, 0, 0)); return im
def blackhole():   # anneau de lumière entier, et le disque de gaz qui passe devant en pointe
    im, d = new(); disc(d, C, C, 350); disc(d, C, C, 262, NO); disc(d, C, C, 205); disc(d, C, C, 165, NO)
    lens = lambda h: [(C + q * (C - 10), C + s * h * (1 - abs(q)) ** 1.35) for s, r in ((-1, range(-50, 51)), (1, range(50, -51, -1))) for q in (k / 50 for k in r)]
    d.polygon(lens(150), fill=NO); d.polygon(lens(92), fill=W); return im.rotate(-18, Image.BICUBIC)
ALL = [planet, comet, galaxy, nebula, cluster, probe, helmet, constellation, sun, rainbow, mountains, blackhole]
if __name__ == '__main__':
    for i, f in enumerate(ALL, 1):
        a = f().getchannel('A').resize((128, 128), Image.LANCZOS); im = Image.new('RGBA', (128, 128), (255, 255, 255, 0)); im.putalpha(a); im.save(f'Assets/Art/UI/Type_{i}.png')
