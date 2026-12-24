# Propositions pour la barre du bas (rien dans le jeu) : python Tools/UI/barre/make.py -> index.html (tout est dedans)
# Fond : capture de l'accueil (accueil.jpg), sans la bosse dorée d'aujourd'hui.
import base64, io, os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, "../../../Assets/Art/UI/")
def uri(im, fmt, **k):
    b = io.BytesIO(); im.save(b, fmt, **k); return f"data:image/{fmt.lower()};base64," + base64.b64encode(b.getvalue()).decode()

home = Image.open(os.path.join(HERE, "accueil.jpg")).convert("RGB")
a = np.asarray(home).astype(float); x0, x1, y0, y1 = 385, 695, 1636, 1724
patch = a[y0:y1, x0 - 310:x1 - 310][:, ::-1]                       # la bosse est couverte par le ciel d'à côté, en miroir
m = np.clip(np.minimum(np.arange(x1 - x0), np.arange(x1 - x0)[::-1]) / 12, 0, 1)[None, :, None] * np.clip(np.arange(y1 - y0) / 10, 0, 1)[:, None, None]
clean = a.copy(); clean[y0:y1, x0:x1] = clean[y0:y1, x0:x1] * (1 - m) + patch * m
bg0, bg = uri(home, "JPEG", quality=88), uri(Image.fromarray(clean.astype(np.uint8)), "JPEG", quality=88)

INK, GOLD, GREY = "1a1205", "efbb55", "b2b5bf"
def icon(n, c):
    im = Image.open(f"{ART}Icone_{n}.png").convert("RGBA"); r = Image.new("RGBA", im.size, "#" + c); r.putalpha(im.getchannel("A")); return uri(r, "PNG")
def ic(n, c, x, y, s): return f'<image href="{icon(n, c)}" x="{x - s / 2}" y="{y - s / 2}" width="{s}" height="{s}"/>'
def tx(s, c, x, y, z): return f'<text x="{x}" y="{y}" font-size="{z}" fill="#{c}" font-family="CP" font-weight="700" text-anchor="middle">{s}</text>'
def tabs(xs=(104, 297, 783, 976), z=34):
    return "".join(ic(n, GREY, x, 1792, 70) + tx(s, GREY, x, 1875, z) for x, n, s in zip(xs, ("cards", "fight", "quiz", "check"), ("Collection", "Combat", "Quiz", "Missions"))) \
        + "".join(f'<circle cx="{x + 44}" cy="1760" r="12" fill="#{GOLD}"/>' for x in (xs[0], xs[3]))
BAR = '<rect y="1724" width="1080" height="196" fill="#07080c"/><rect y="1722" width="1080" height="3" fill="#23252e"/>'

teeth = "M400 1662 " + " ".join(f"L{400 + 10 * i + 5} {1650} L{400 + 10 * i + 10} {1662}" for i in range(28))
hexa = lambda r: " ".join(f"{540 + r * np.sin(np.pi / 3 * i):.1f},{1744 - r * np.cos(np.pi / 3 * i):.1f}" for i in range(6))
step = "M0 1724 H346 L408 1662 H672 L734 1724 H1080"
P = [
 ("Actuelle", "La bosse toute ronde d’aujourd’hui, pour comparer.", ""),
 ("1. Pan coupé", "Même place et même or, mais avec des coins coupés comme les lettres de Chakra Petch.",
  BAR + tabs() + '<path d="M391 1920 V1703 L440 1654 H640 L689 1703 V1920Z" fill="#07080c"/><path d="M397 1920 V1706 L443 1660 H637 L683 1706 V1920Z" fill="url(#or)"/><path d="M405 1920 V1709 L446 1668 H634 L675 1709 V1920" fill="none" stroke="url(#filet)" stroke-width="3"/>'
  + ic("pack", INK, 540, 1754, 112) + tx("Boosters", INK, 540, 1861, 42)),
 ("2. Petit booster", "L’onglet est un vrai petit booster qui dépasse de la barre : bande dorée striée, sachet noir et filet d’or.",
  BAR + tabs() + f'<rect x="392" y="1656" width="296" height="270" fill="#000" opacity=".45"/><path d="{teeth} V1708 H400Z" fill="url(#stries)"/><path d="{teeth} V1708 H400Z" fill="url(#ombre)"/><rect x="400" y="1708" width="280" height="212" fill="#0d0b13"/><rect x="400" y="1706" width="280" height="3" fill="#6d4d1b"/><path d="M412 1920 V1730 a10 10 0 0 1 10 -10 H658 a10 10 0 0 1 10 10 V1920" fill="none" stroke="#c9973f" stroke-width="2.5"/>'
  + ic("pack", GOLD, 540, 1782, 104) + tx("Boosters", GOLD, 540, 1879, 42)),
 ("3. Barre plate", "Plus rien ne dépasse : cinq onglets égaux, celui où tu es s’allume en or.",
  BAR + '<path d="M432 1725 H648 L622 1920 H458Z" fill="url(#lueur)"/><path d="M432 1719 H648 L640 1728 H440Z" fill="#efbb55"/>' + tabs((108, 324, 756, 972)) + ic("pack", GOLD, 540, 1790, 84) + tx("Boosters", GOLD, 540, 1875, 36)),
 ("4. Hexagone", "Un écusson à six côtés posé sur la barre, avec le nom en dessous.",
  BAR + tabs() + f'<polygon points="{hexa(116)}" fill="#07080c"/><polygon points="{hexa(109)}" fill="none" stroke="#efbb55" stroke-width="3"/><polygon points="{hexa(98)}" fill="url(#or)"/>'
  + ic("pack", INK, 540, 1744, 104) + tx("Boosters", GOLD, 540, 1897, 36)),
 ("5. Cockpit", "La barre elle-même monte au milieu, comme un tableau de bord, soulignée d’un trait d’or.",
  f'<path d="{step} V1920 H0Z" fill="#07080c"/><path d="{step} V1920 H0Z" fill="url(#lueur2)"/><path d="{step}" fill="none" stroke="url(#trait)" stroke-width="4"/><path d="M470 1662 H610 L602 1672 H478Z" fill="#efbb55"/>' + tabs()
  + ic("pack", GOLD, 540, 1748, 108) + tx("Boosters", GOLD, 540, 1861, 42)),
]
OPEN = '<path d="M85 1460 H995 L1025 1490 V1590 L995 1620 H85 L55 1590 V1490Z" fill="#ebb653"/>' + tx("Ouvrir un booster", INK, 540, 1561, 58)
font = base64.b64encode(open(ART + "ChakraPetch-Bold.ttf", "rb").read()).decode()
syms = "".join(f'<g id="p{i}"><image href="{bg if i else bg0}" width="1080" height="1920"/>{s}</g>' if i < 2 else f'<g id="p{i}"><use href="#fond"/>{s}</g>' for i, (_, _, s) in enumerate(P)).replace(f'<image href="{bg}"', f'<image id="fond" href="{bg}"')
html = f'''<!doctype html><html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Barre du bas : propositions</title>
<style>@font-face{{font-family:CP;src:url(data:font/ttf;base64,{font});font-weight:700}}
*{{box-sizing:border-box;margin:0}}body{{background:#101116;color:#eee;font:16px/1.4 system-ui;padding:16px}}
main{{display:flex;gap:24px;justify-content:center;align-items:flex-start;max-width:1200px;margin:auto}}
#tel{{flex:0 0 auto;height:calc(100vh - 32px);aspect-ratio:9/16;border-radius:14px;position:sticky;top:16px}}
#liste{{flex:1;min-width:0;display:grid;gap:12px;grid-template-columns:repeat(auto-fill,minmax(270px,1fr))}}
button{{font:inherit;color:inherit;text-align:left;background:#1b1d25;border:2px solid #1b1d25;border-radius:10px;padding:0 0 10px;overflow:hidden;cursor:pointer;display:flex;flex-direction:column;justify-content:flex-start}}
button[aria-pressed=true]{{border-color:#eee}}button svg{{width:100%;display:block}}b,button span{{display:block;padding:8px 12px 0}}button span{{padding-top:2px;font-size:14px;color:#b9bcc6}}
label{{grid-column:1/-1;padding:4px 2px;cursor:pointer}}
@media(max-width:760px){{main{{flex-direction:column;align-items:center}}#tel{{position:static;height:auto;width:100%;max-width:420px}}#liste{{width:100%}}}}</style>
<svg width="0" height="0" style="position:absolute"><defs>
<linearGradient id="or" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#ffde8a"/><stop offset="1" stop-color="#cf8f35"/></linearGradient>
<linearGradient id="filet" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fff3d0"/><stop offset=".8" stop-color="#fff3d0" stop-opacity="0"/></linearGradient>
<linearGradient id="ombre" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fff" stop-opacity=".12"/><stop offset="1" stop-opacity=".35"/></linearGradient>
<linearGradient id="lueur" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#efbb55" stop-opacity=".32"/><stop offset="1" stop-color="#efbb55" stop-opacity="0"/></linearGradient>
<radialGradient id="lueur2" gradientUnits="userSpaceOnUse" cx="540" cy="1670" r="230"><stop stop-color="#efbb55" stop-opacity=".28"/><stop offset="1" stop-color="#efbb55" stop-opacity="0"/></radialGradient>
<linearGradient id="trait" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="1080" y2="0"><stop stop-color="#efbb55" stop-opacity=".15"/><stop offset=".35" stop-color="#efbb55"/><stop offset=".65" stop-color="#efbb55"/><stop offset="1" stop-color="#efbb55" stop-opacity=".15"/></linearGradient>
<linearGradient id="strie" x1="0" x2="1" y1="0" y2="0"><stop stop-color="#7d5a22"/><stop offset=".45" stop-color="#e9c06c"/><stop offset="1" stop-color="#7d5a22"/></linearGradient>
<pattern id="stries" x="400" width="10" height="70" patternUnits="userSpaceOnUse"><rect width="10" height="70" fill="url(#strie)"/></pattern>
{syms}<g id="ouvrir">{OPEN}</g></defs></svg>
<main><svg id="tel" viewBox="0 0 1080 1920"></svg><div id="liste">{"".join(f'<button onclick="go({i})"><svg viewBox="0 1430 1080 490"><use href="#p{i}"/><use href="#ouvrir" class="o"/></svg><b>{n}</b><span>{d}</span></button>' for i, (n, d, _) in enumerate(P))}
<label><input type="checkbox" onchange="go(n)"> Couper aussi les coins du bouton « Ouvrir un booster »</label></div></main>
<script>let n=1;const q=document.querySelectorAll.bind(document);function go(i){{n=i;const c=q('input')[0].checked;q('#tel')[0].innerHTML='<use href="#p'+i+'"/><use href="#ouvrir" class="o"/>';q('.o').forEach(e=>e.style.display=c?'':'none');q('button').forEach((b,j)=>b.setAttribute('aria-pressed',j==i))}}go(1)</script></html>'''
open(os.path.join(HERE, "index.html"), "w", encoding="utf-8").write(html); print(len(html) // 1024, "Ko")
