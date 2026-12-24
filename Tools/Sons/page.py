# Assemble les sons pour la page d'écoute. 1) python Tools/Sons/page.py bandes <dossier>  2) conversion MP3 (mp3.ps1)  3) python Tools/Sons/page.py page <dossier>
import sys, os, json, base64
from make import *
D = ['cristal', 'cockpit', 'cinema', 'matiere', 'retro', 'actuel']; src = sys.argv[2]
def rd(p, sr=None):
    w = wave.open(p); x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).mean(1) / 32768; return x, w.getframerate()
def wr(p, x):
    with wave.open(p, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(44100); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
if sys.argv[1] == 'bandes':
    pos = {}
    for d in D:   # une bande par ambiance : un repère au début (pour retrouver le décalage du MP3), puis les sons séparés par un silence
        out = [np.zeros(4410), np.sin(TAU * 1000 * np.arange(441) / 44100) * .9, np.zeros(22050)]; n = sum(map(len, out)); pos[d] = {}
        for k in LEVEL:
            x, sr = rd(f'{src}/{d}_{k}.wav'); x = np.interp(np.arange(int(len(x) * 44100 / sr)) * sr / 44100, np.arange(len(x)), x)
            pos[d][k] = [round((n - 4410) / 44100, 4), round(len(x) / 44100, 4)]; out += [x, np.zeros(6615)]; n += len(x) + 6615
        wr(f'{src}/bande_{d}.wav', np.concatenate(out))
    x, sr = rd('Assets/Audio/Music/SpaceAmbient.wav'); x = x[:sr * 40].copy(); f = sr * 2; x[:f] *= np.linspace(0, 1, f); x[-f:] *= np.linspace(1, 0, f); wr(f'{src}/bande_musique.wav', x)
    json.dump(pos, open(f'{src}/pos.json', 'w'))
else:
    b = {d: base64.b64encode(open(f'{src}/bande_{d}.mp3', 'rb').read()).decode() for d in D + ['musique']}
    h = open('Tools/Sons/modele.html', encoding='utf-8').read().replace('/*POS*/', open(f'{src}/pos.json').read()).replace('/*MP3*/', json.dumps(b))
    open('Tools/Sons/index.html', 'w', encoding='utf-8', newline='\n').write(h); print(round(len(h) / 1e6, 1), 'Mo')
