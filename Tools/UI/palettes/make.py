# Propositions de couleurs (rien dans le jeu) : python Tools/UI/palettes/make.py <dossier des captures> -> index.html (tout est dedans)
# Captures : <palette>_<écran>.png, prises dans le jeu en remplaçant l'or, l'ivoire et le texte foncé.
import base64, io, os, sys
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = sys.argv[1]
P = [("Actuelle", "EFBB55", "F4F0E6", "L’or et l’ivoire d’aujourd’hui, pour comparer."),
     ("1. Blanc lune", "F2F5FA", "DCE1EA", "L’interface s’efface : l’or des boosters et les couleurs des raretés sont les seules à briller."),
     ("2. Vert comète", "C9EE4E", "F2F4EC", "Le vert des vraies comètes. La plus vive, on voit tout de suite où appuyer."),
     ("3. Aurore", "6FE3BF", "EAF3F0", "Le vert d’eau d’une aurore boréale. Fraîche et calme."),
     ("4. Rose nébuleuse", "FF86BE", "F8EEF3", "Le rose des nuages derrière les boosters. La plus joyeuse."),
     ("5. Or rose", "E3AC98", "F3EBE7", "Un cuivre doux. La plus proche d’aujourd’hui, bien assortie aux sachets dorés.")]
def shot(p, s):
    im = Image.open(os.path.join(SRC, f"{p}_{s}.png")).convert("RGB")
    if s == 0 and p:                                            # le point doré sous les boosters est animé par le jeu : recoloré ici
        a = np.asarray(im).astype(float).copy(); r = a[1180:1226, 340:390]; acc = np.array([int(P[p][1][i:i + 2], 16) for i in (0, 2, 4)])
        k = np.clip((r[..., 0] - r[..., 2] - 40) / 98, 0, 1)[..., None]; a[1180:1226, 340:390] = r * (1 - k) + acc * k; im = Image.fromarray(a.astype(np.uint8))
    b = io.BytesIO(); im.resize((720, 1280), Image.LANCZOS).save(b, "JPEG", quality=84); return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()
S = ("Accueil", "Collection", "Combat")
btn = "".join(f'<button onclick="go({i})"><i style="background:#{a}"></i><i style="background:#{t}"></i>{n}</button>' for i, (n, a, t, _) in enumerate(P))
views = "".join(f'<section><p>{d}</p><div>' + "".join(f'<img src="{shot(i, s)}" alt="{S[s]}, {n}">' for s in range(3)) + "</div></section>" for i, (n, a, t, d) in enumerate(P))
html = f'''<!doctype html><html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Couleurs : propositions</title>
<style>*{{box-sizing:border-box;margin:0}}body{{background:#16171c;color:#eee;font:16px/1.4 system-ui;padding:12px}}
nav{{display:flex;flex-wrap:wrap;gap:8px;justify-content:center;position:sticky;top:0;background:#16171c;padding:6px 0;z-index:1}}
button{{font:inherit;color:inherit;background:#24262e;border:2px solid #24262e;border-radius:6px;padding:9px 12px;cursor:pointer;display:flex;align-items:center;gap:5px}}button[aria-pressed=true]{{border-color:#fff}}
i{{width:16px;height:16px;border-radius:3px}}i+i{{margin-right:4px}}p{{text-align:center;padding:6px 0 12px;color:#c3c6cf}}section{{display:none}}section.on{{display:block}}
section div{{display:flex;gap:14px;justify-content:center}}img{{height:calc(100vh - 130px);min-height:420px;aspect-ratio:9/16;border-radius:10px}}
@media(max-width:900px){{section div{{overflow-x:auto;justify-content:flex-start;scroll-snap-type:x mandatory}}img{{height:auto;min-height:0;width:80vw;max-width:420px;flex:none;scroll-snap-align:center}}button{{padding:8px;font-size:14px}}}}</style>
<nav>{btn}</nav>{views}
<script>const b=[...document.querySelectorAll('button')],s=[...document.querySelectorAll('section')];function go(n){{const x=document.querySelector('.on div')?.scrollLeft||0;s.forEach((e,i)=>e.classList.toggle('on',i==n));b.forEach((e,i)=>e.setAttribute('aria-pressed',i==n));s[n].querySelector('div').scrollLeft=x}}go(1)</script></html>'''
open(os.path.join(HERE, "index.html"), "w", encoding="utf-8").write(html); print(len(html) // 1024, "Ko")
