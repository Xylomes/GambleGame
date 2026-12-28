# Page de démos « créer une carte avec la poussière » : met dans index.html les photos, le dos, la police et les sons du jeu.
# Lancer depuis la racine du projet : python -P Tools/UI/creation/make.py
import base64, io, json, shutil, subprocess
from PIL import Image
D = 'Tools/UI/creation/'
b64 = lambda b, m: f'data:{m};base64,' + base64.b64encode(b).decode()
raw = lambda p: open(p, 'rb').read()

def img(p, n):
    i = Image.open(p); i.thumbnail((n, n)); o = io.BytesIO()
    i.convert('RGBA' if 'Back' in p else 'RGB').save(o, 'WEBP', quality=84); return b64(o.getvalue(), 'image/webp')

def son(n):
    p = f'Assets/Audio/Sfx/Cristal_{n}.wav'
    if not shutil.which('ffmpeg'): return b64(raw(p), 'audio/wav')
    return b64(subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-b:a', '80k', '-f', 'mp3', '-'], capture_output=True, check=True).stdout, 'audio/mpeg')

d = json.load(open('Assets/Resources/Cards/cards.json', encoding='utf-8'))
d = {c['key']: c for c in (d if isinstance(d, list) else d['cards'])}
import glob
cards = []
for k in ['moon:rhea', 'moon:europa', 'dwarf:pluto', 'planet:saturn', 'star:sun']:   # une carte par rareté, photos du domaine public
    c = d[k]; cards.append({**{a: c[a] for a in ('name', 'family', 'flavor', 'stats')},
        'img': img([p for p in glob.glob(f"Assets/Resources/Cards/Photos/**/{c['photo']}.*", recursive=True) if not p.endswith('.meta')][0], 640)})
# les 40 images de la naissance d'étoile (Tools/Blender/NaissanceEtoile), en WebP dans film/
film = [b64(raw(p), 'image/webp') for p in sorted(glob.glob(D + 'film/*.webp'))]
# la carte en poussière (Tools/Blender/CarteEnPoussiere)
grains = [b64(raw(p), 'image/webp') for p in sorted(glob.glob(D + 'grains/*.webp'))]
h = open(D + 'modele.html', encoding='utf-8').read()
for a, b in {'@FONT_R@': b64(raw('Assets/Art/UI/ChakraPetch-Regular.ttf'), 'font/ttf'), '@FONT_B@': b64(raw('Assets/Art/UI/ChakraPetch-Bold.ttf'), 'font/ttf'),
             '@CARDS@': json.dumps(cards, ensure_ascii=False), '@BACK@': img('Assets/Art/CardBacks/Back_solar.png', 716),
             '@FILM@': json.dumps(film), '@GRAINS@': json.dumps(grains), '@ORDRE@': b64(raw(D + 'grains/ordre.png'), 'image/png'), '@SND@': json.dumps({n: son(n) for n in ['dust', 'riser', 'flip', 'step', 'whoosh', 'zap'] + [f'reveal{i}' for i in range(5)]})}.items(): h = h.replace(a, b)
open(D + 'index.html', 'w', encoding='utf-8', newline='\n').write(h); print(len(h) // 1024, 'Ko')
