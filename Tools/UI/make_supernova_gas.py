# Fabrique Assets/Card3D/Supernova/Gas.png : le gaz des cartes Supernova (shaders SupernovaBack et SupernovaSky).
# Image en gris qui se répète sans raccord : seulement les filaments (la déformation est calculée dans le shader,
# sinon on voit des petits carrés).
# Lancer : python Tools/UI/make_supernova_gas.py
import numpy as np
from PIL import Image
N, CELLS = 1024, 8
rng = np.random.default_rng(1987)   # année de la supernova SN 1987A

def noise(cells):
    g = rng.random((cells, cells)); t = np.arange(N) * cells / N; i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f); j = (i + 1) % cells
    a = g[np.ix_(i, i)] * (1 - f) + g[np.ix_(i, j)] * f
    b = g[np.ix_(j, i)] * (1 - f) + g[np.ix_(j, j)] * f
    return a * (1 - f[:, None]) + b * f[:, None]

ridge = sum(0.55 * 0.62 ** k * (1 - np.abs(2 * noise(CELLS * 2 ** k) - 1)) ** 7 for k in range(4))
Image.fromarray((np.clip(ridge / 1.3, 0, 1) * 255).round().astype(np.uint8), "L").save("Assets/Card3D/Supernova/Gas.png")
