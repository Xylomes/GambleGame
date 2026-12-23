# Drapeaux pour le choix de la langue : python Tools/Lang/make_flags.py -> Assets/Art/UI/Drapeaux/<code>.png
import math, os
import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Art", "UI", "Drapeaux")
FW, FH = 1200, 800                             # drapeaux à plat, 3:2
WHITE, GOLD = (236, 232, 224), np.array((226, 184, 104), np.float32)


def bands(cols, vertical, parts=(1, 1, 1)):
    im = Image.new("RGB", (FW, FH)); d = ImageDraw.Draw(im); n = FW if vertical else FH; y = 0
    for c, p in zip(cols, parts):
        a, b = n * y / sum(parts), n * (y + p) / sum(parts); d.rectangle([a, 0, b, FH] if vertical else [0, a, FW, b], fill=c); y += p
    return im


def uk():                                      # vrai Union Jack : croix rouge en diagonale décalée
    im = Image.new("RGB", (FW, FH), (14, 32, 92)); d = ImageDraw.Draw(im); r = (186, 22, 44); cx, cy = FW / 2, FH / 2; L = math.hypot(cx, cy); u = FH / 30
    def bar(ang, r0, r1, a, b, col):           # barre partant du centre, entre les écarts a et b
        c, s = math.cos(ang), math.sin(ang); d.polygon([(cx + c * r_ - s * o, cy + s * r_ + c * o) for r_, o in ((r0, a), (r1, a), (r1, b), (r0, b))], fill=col)
    t = math.atan2(FH, FW)
    for ang in (t, math.pi - t, math.pi + t, -t): bar(ang, 0, L * 1.2, -3 * u, 3 * u, WHITE)
    for ang in (t, math.pi - t, math.pi + t, -t): bar(ang, 0, L * 1.2, 0, 2 * u, r)
    for col, w in ((WHITE, 5), (r, 3)): d.rectangle([0, cy - w * u, FW, cy + w * u], fill=col); d.rectangle([cx - w * u, 0, cx + w * u, FH], fill=col)
    return im


def spain():
    im = bands([(168, 18, 30), (242, 182, 22), (168, 18, 30)], False, (1, 2, 1)); d = ImageDraw.Draw(im); x, y = 420, 405; r, g, w = (160, 20, 32), (206, 150, 30), (232, 228, 220)
    for q in (-1, 1):
        d.rectangle([x + q * 112 - 13, y - 85, x + q * 112 + 13, y + 95], fill=w); d.rectangle([x + q * 112 - 20, y + 95, x + q * 112 + 20, y + 110], fill=g); d.rectangle([x + q * 112 - 20, y - 100, x + q * 112 + 20, y - 85], fill=g)
    d.rounded_rectangle([x - 78, y - 85, x + 78, y + 100], 70, fill=r, outline=g, width=7); d.rectangle([x - 74, y - 85, x + 74, y - 10], fill=r)
    d.rectangle([x + 2, y - 80, x + 72, y + 2], fill=w); d.rectangle([x - 70, y + 6, x, y + 62], fill=(214, 160, 40)); d.ellipse([x - 20, y - 24, x + 20, y + 24], fill=(26, 52, 130), outline=g, width=5)
    d.polygon([(x - 78, y - 92), (x - 92, y - 150), (x - 44, y - 122), (x, y - 172), (x + 44, y - 122), (x + 92, y - 150), (x + 78, y - 92)], fill=g)
    return im


def brazil():
    im = Image.new("RGB", (FW, FH), (0, 118, 56)); d = ImageDraw.Draw(im); c, m, R = (FW / 2, FH / 2), 95, 205
    d.polygon([(m, c[1]), (c[0], m), (FW - m, c[1]), (c[0], FH - m)], fill=(246, 200, 24)); d.ellipse([c[0] - R, c[1] - R, c[0] + R, c[1] + R], fill=(12, 36, 104))
    disc = Image.new("L", im.size, 0); ImageDraw.Draw(disc).ellipse([c[0] - R, c[1] - R, c[0] + R, c[1] + R], fill=255)
    band = Image.new("L", im.size, 0); q = 460; ImageDraw.Draw(band).ellipse([c[0] - 90 - q, c[1] - 85, c[0] - 90 + q, c[1] - 85 + 2 * q], outline=255, width=44)
    im.paste(WHITE, mask=Image.composite(band, Image.new("L", im.size, 0), disc))
    for x, y, s in ((-120, 60, 9), (-75, 120, 7), (-20, 95, 9), (30, 140, 7), (60, 80, 10), (-30, 45, 6), (110, 105, 7), (20, 170, 6), (70, -110, 8), (-150, 20, 6)): d.ellipse([c[0] + x - s, c[1] + y - s, c[0] + x + s, c[1] + y + s], fill=WHITE)
    return im


FLAGS = {"fr": bands([(10, 36, 112), WHITE, (196, 24, 40)], True), "en": uk(), "es": spain(),
         "de": bands([(20, 18, 20), (190, 14, 22), (240, 184, 20)], False), "it": bands([(0, 112, 58), WHITE, (184, 28, 42)], True), "pt": brazil()}   # portugais du Brésil


def sample(flag, u, v):
    a = np.asarray(flag, np.float32); return a[np.clip(v * FH, 0, FH - 1).astype(int), np.clip(u * FW, 0, FW - 1).astype(int)]


def smooth(d, w=1.5): return np.clip(.5 - d / w, 0, 1)      # bord lissé : 1 dedans, 0 dehors


def over(rgb, a, col, m): return rgb * (1 - m[..., None]) + np.asarray(col, np.float32) * m[..., None], a + (1 - a) * m


def tissu(flag, x, y, hw, hh):                  # le drapeau entier qui ondule dans un rectangle
    w = np.sin(x * 5.2 / hw + y * 1.5 + .6) * .55 + np.sin(x * 9.5 / hw - y * 2.2 + 1.4) * .28; dw = np.cos(x * 5.2 / hw + y * 1.5 + .6) * .62 + np.cos(x * 9.5 / hw - y * 2.2 + 1.4) * .50
    col = sample(flag, .5 + x / hw / 2.04, .5 + y / hh / 2.12 + w * .026) * (.86 + .26 * dw)[..., None] + 255 * (np.clip(dw - .62, 0, 1) ** 2 * .65)[..., None]
    return np.clip(col * (1.10 - .38 * np.clip((x / hw + y / hh) * .35 + .5, 0, 1) ** 1.5)[..., None], 0, 255)


def grille(n):
    y, x = (np.mgrid[0:n, 0:n] - n / 2 + .5) / (n / 2); return x, y, np.clip(GOLD * (.64 + .62 * np.clip(.55 - (x * .5 + y * .7), 0, 1))[..., None], 0, 255)


def boite(x, y, hw, hh, c): return np.hypot(np.maximum(np.abs(x) - hw + c, 0), np.maximum(np.abs(y) - hh + c, 0)) + np.minimum(np.maximum(np.abs(x) - hw + c, np.abs(y) - hh + c), 0) - c


def hublot(flag, n=512):                        # tissu + cadran : le drapeau encadré passe devant le cadran rond
    x, y, g = grille(n); k = n / 2; r = np.hypot(x, y); th = np.arctan2(y, x); px = lambda q: (r - q) * k; rgb = np.zeros((n, n, 3), np.float32); a = np.zeros((n, n))
    rgb, a = over(rgb, a, (18, 15, 24), smooth(px(.96), 2)); rgb, a = over(rgb, a, g, smooth(np.abs(px(.945)) - 3.5, 2)); rgb, a = over(rgb, a, g, smooth(np.abs(px(.74)) - 3, 2))
    s = np.abs((th / math.tau * 24) % 1 - .5) * math.tau / 24 * r * k; big = (np.floor(th / math.tau * 24) % 3) == 0
    rgb, a = over(rgb, a, g, smooth(s - np.where(big, 4.5, 2.5), 2) * smooth(np.abs(px(.845)) - np.where(big, 18, 9), 2))
    q = lambda d, c: boite(x, y, .90 - d, .60 - d, c) * k; shade = np.clip(1 - np.clip(boite(x, y - .04, .90, .60, .13) * k, 0, 99) / 26, 0, 1) * .75
    rgb = rgb * (1 - (shade * (a > .5)))[..., None]
    rgb, a = over(rgb, a, g, smooth(q(0, .13), 2)); rgb, a = over(rgb, a, (12, 10, 16), smooth(q(.035, .11), 2)); return over(rgb, a, tissu(flag, x, y, .85, .55), smooth(q(.05, .10), 2))


def image(code, size=160):
    rgb, a = hublot(FLAGS[code]); im = np.dstack([rgb * a[..., None], a[..., None] * 255])      # couleurs prémultipliées le temps de réduire
    s = [Image.fromarray(im[..., i].astype(np.float32)).resize((size, size), Image.LANCZOS) for i in range(4)]; al = np.clip(np.asarray(s[3]), 0, 255)
    return Image.fromarray(np.dstack([np.clip(np.asarray(c) * 255 / np.maximum(al, 1), 0, 255) for c in s[:3]] + [al]).astype(np.uint8), "RGBA")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for code in FLAGS: image(code).save(os.path.join(OUT, code + ".png"))
