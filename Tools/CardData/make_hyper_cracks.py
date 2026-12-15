# Fissures de lumière sur tout le dos de la carte Hyper (texture de données)
# Utilisation : python -I Tools/CardData/make_hyper_cracks.py Assets/Card3D/Hyper/HyperCracks.png
# R = trait, G = lueur, B = distance le long de la fissure depuis l'emblème (0 = centre, 1 = le plus loin)
import math, random, sys
from PIL import Image, ImageDraw, ImageFilter
random.seed(11)
W, H = 500, 700
CX, CY = 250, 330
segs = []   # (x0, y0, x1, y1, dist0, dist1, width)

def walk(x, y, ang, length, dist, width, depth):
    step = 7
    base = ang
    n = int(length / step)
    for k in range(n):
        ang += random.uniform(-0.55, 0.55)
        ang = ang * 0.65 + base * 0.35
        nx, ny = x + math.cos(ang) * step, y + math.sin(ang) * step
        if nx < -5 or nx > W + 5 or ny < -5 or ny > H + 5:
            return
        segs.append((x, y, nx, ny, dist, dist + step, width))
        x, y, dist = nx, ny, dist + step
        if depth < 3 and random.random() < (0.07 if depth == 0 else 0.05):
            side = random.choice((-1, 1))
            walk(x, y, ang + side * random.uniform(0.5, 1.1), length * random.uniform(0.25, 0.5), dist, max(1, width - 1), depth + 1)

# fissures principales vers tout le tour de la carte (bords et coins)
N = 22
for i in range(N):
    a = (i + random.uniform(-0.3, 0.3)) / N * 2 * math.pi
    # longueur jusqu'au bord dans cette direction
    dx, dy = math.cos(a), math.sin(a)
    tx = (W - CX if dx > 0 else CX) / max(abs(dx), 1e-3)
    ty = (H - CY if dy > 0 else CY) / max(abs(dy), 1e-3)
    L = min(tx, ty) * 1.25
    r0 = random.uniform(28, 40)   # part du bord de l'emblème
    walk(CX + dx * r0, CY + dy * r0, a, L, r0, 3, 0)

maxd = max(s[5] for s in segs)
R = Image.new('L', (W, H), 0)
B = Image.new('L', (W, H), 255)
dr, db = ImageDraw.Draw(R), ImageDraw.Draw(B)
for s in sorted(segs, key=lambda s: -s[4]):   # les plus proches du centre en dernier : B = le minimum
    v = int(255 * s[4] / maxd)
    db.line((s[0], s[1], s[2], s[3]), fill=v, width=16)
for s in segs:
    dr.line((s[0], s[1], s[2], s[3]), fill=255, width=s[6])
G = R.filter(ImageFilter.GaussianBlur(6))
G = G.point(lambda p: min(255, int(p * 3.2)))
img = Image.merge('RGB', (R, G, B))
img.transpose(Image.FLIP_TOP_BOTTOM).save(sys.argv[1]) if len(sys.argv) > 2 and sys.argv[2] == 'flip' else img.save(sys.argv[1])
prev = Image.new('RGB', (W, H), (10, 12, 30))
prev.paste((90, 150, 255), mask=G); prev.paste((235, 245, 255), mask=R)
prev.save(sys.argv[1].replace('.png', '_preview.png'))
print(len(segs), 'segments, max dist', int(maxd))
