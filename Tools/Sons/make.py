# Propositions de sons pour Supernova TCG : 5 ambiances x 29 sons, fabriqués par code (Python + numpy), accordés à la musique (ré majeur).
# Usage : python Tools/Sons/make.py <dossier_wav>   -> <ambiance>_<son>.wav ; la page d'écoute se fait ensuite avec page.py
import sys, os, wave
import numpy as np
SR = 32000
rng = np.random.default_rng(7)
TAU = 2 * np.pi

# ---------- Boîte à outils ----------
def T(d): return np.arange(int(d * SR)) / SR
def m(n): return 440.0 * 2 ** ((n - 69) / 12)
def noise(d): return rng.standard_normal(int(d * SR))
def ph(f): return TAU * np.cumsum(f) / SR                      # phase d'une fréquence qui bouge
def ad(t, a, k): return np.minimum(1, t / a) * np.exp(-t * k)   # attaque a, décroissance k
def bump(t, p=1.5): return np.maximum(0, np.sin(np.pi * t / t[-1])) ** p
def glide(t, a, b, d=None): return a * (b / a) ** np.clip(t / (d or t[-1]), 0, 1)
def mix(d, *parts):
    out = np.zeros(int(d * SR))
    for s, x, g in parts:
        i = int(s * SR); x = x[:max(0, len(out) - i)]; out[i:i + len(x)] += g * x
    return out
def band(x, lo, hi):   # filtre fixe, bords doux (silence ajouté à la fin : sinon le début déborde sur la fin)
    n = len(x); x = np.pad(x, (0, SR // 4)); X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6
    return np.fft.irfft(X / np.sqrt(1 + (lo / f) ** 6) / np.sqrt(1 + (f / hi) ** 6), len(x))[:n]
def sweep(d, fc, w=0.6):   # souffle dont la hauteur bouge ; fc = fonction de k (0..1), w = largeur en octaves
    n, W, H = int(d * SR), 1024, 256
    x = rng.standard_normal(n + 2 * W); out = np.zeros(n + 2 * W); win = np.hanning(W); f = np.fft.rfftfreq(W, 1 / SR) + 1
    for i in range(0, n + W, H):
        c = fc(min(1, max(0, (i - W / 2) / n)))
        out[i:i + W] += np.fft.irfft(np.fft.rfft(x[i:i + W] * win) * np.exp(-0.5 * (np.log2(f / c) / w) ** 2)) * win
    y = out[W:W + n]; return y / (np.abs(y).max() + 1e-9)
def verb(x, size, wet, damp=5000):   # salle : bruit qui s'éteint, replié sur le son
    ir = band(noise(size) * np.exp(-T(size) * 6.5 / size), 200, damp); ir /= np.sqrt((ir ** 2).sum())
    n = len(x) + len(ir); L = 1 << int(np.ceil(np.log2(n)))
    y = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L)[:n]; y[:len(x)] += x / max(wet, 1e-3)
    return y * wet
def modal(d, f, ratios, amps, decays):
    t = T(d); return sum(a * np.sin(TAU * f * r * t + 0.3 * i) * np.exp(-t * k) for i, (r, a, k) in enumerate(zip(ratios, amps, decays)) if f * r < SR / 2) * np.minimum(1, t * 1500)
def sub(d, a, b, k): t = T(d); return np.sin(ph(glide(t, a, b, d * 0.5))) * ad(t, 0.004, k) * np.minimum(1, (t[-1] - t) * 25)
def sat(x, g): return np.tanh(x * g) / np.tanh(g)
def crackle(d, rate, lo, hi):   # papier, étincelles : petits claquements au hasard ; rate = fonction de k
    n = int(d * SR); k = np.arange(n) / n
    return band((rng.random(n) < rate(k) / SR) * rng.standard_normal(n), lo, hi) * 8

# ---------- Instruments ----------
def glass(f, d=1.6, soft=1): return modal(d, f, [1, 2.76, 5.4, 8.93], [1, .28 / soft, .12 / soft, .04 / soft], [3.2, 6, 11, 18])
def celesta(f, d=1.4): return modal(d, f, [1, 2, 4, 6.7], [1, .35, .18, .05], [4, 5.5, 9, 22])
def beep(f, d=.09, fm=.6): t = T(d); return np.sin(TAU * f * t + fm * np.sin(TAU * 2 * f * t)) * np.minimum(1, np.minimum(t, t[-1] - t) * 250)
def ping(f, d=1.2): t = T(d); return np.sin(TAU * f * t + 1.2 * np.exp(-t * 9) * np.sin(TAU * 2 * f * t)) * ad(t, .003, 4.5)
def saw(f, d, bright, a=.02, r=.15, det=.004):   # cuivres et nappes : harmoniques qui s'ouvrent ; bright = fonction de t
    t = T(d); b = bright(t); y = np.zeros(len(t))
    for dt in (-det, 0, det):
        for h in range(1, int(min(26, SR * .45 / f)) + 1): y += np.sin(TAU * f * (1 + dt) * h * t + h * h * (1 + 90 * dt)) / h * np.exp(-h / b)
    return y / 3 * np.minimum(1, t / a) * np.minimum(1, (t[-1] - t) / r + 1e-4)
def brass(f, d): return saw(f, d, lambda t: 2 + 7 * np.exp(-t * 3) * np.minimum(1, t / .05), .03, min(.3, d * .4))
def pad(notes, d, a=.3, r=.8, b=5): return sum(saw(m(n), d, lambda t: 1 + b * np.minimum(1, t / d * 2), a, r, .006) for n in notes) / len(notes)
def choir(notes, d, a=.2):
    x = pad(notes, d, a, d * .5, 14); return band(x, 500, 900) + .6 * band(x, 1000, 1400) + .25 * band(x, 2500, 3200)
def kalimba(f, d=1.2): return modal(d, f, [1, 2.0, 5.9, 11.2], [1, .12, .1, .04], [5, 9, 30, 60]) + .25 * np.pad(band(noise(.02), 300, 2500) * np.exp(-T(.02) * 250), (0, int(d * SR) - int(.02 * SR)))
def wood(f, d=.25): return modal(d, f, [1, 2.57, 4.9], [1, .5, .2], [28, 45, 80])
def paper(d, rate, lo=900, hi=9000): return crackle(d, rate, lo, hi) + .35 * band(noise(d), lo * 1.5, hi) * bump(T(d), 1)
def sq(f, d, duty=.5, k=3, steps=16):   # carré 8-bit, volume par marches
    t = T(d); f = np.broadcast_to(f, t.shape); p = np.cumsum(f) / SR % 1
    return np.where(p < duty, 1., -1.) * np.round(np.exp(-np.floor(t * 60) / 60 * k) * steps) / steps
def tri(f, d, k=3): t = T(d); p = np.cumsum(np.broadcast_to(f, t.shape)) / SR % 1; return np.round((4 * np.abs(p - .5) - 1) * 8) / 8 * np.exp(-t * k)
def nes(d, rate, k): n = int(d * SR); r = np.broadcast_to(rate, n); i = np.cumsum(r) / SR; return np.sign(rng.standard_normal(int(i[-1]) + 2))[i.astype(int)] * np.exp(-np.floor(T(d) * 60) / 60 * k)
def run(ins, notes, step, d, start=0, g=1., rise=0.): return mix(d, *[(start + i * step, ins(m(n)), g * (1 + rise * i)) for i, n in enumerate(notes)])
def chord(ins, notes, d, start=0, g=.5, roll=.0): return mix(d, *[(start + i * roll, ins(m(n)), g) for i, n in enumerate(notes)])
def sparkle(ins, d, n, lo=86, start=0, g=.15):   # poussière d'étoiles, toujours dans la gamme
    P = [0, 2, 4, 7, 9]; return mix(d, *[(start + rng.random() ** 1.4 * (d - start) * .7, ins(m(lo + 12 * rng.integers(0, 2) + P[rng.integers(0, 5)])), g * (.4 + .6 * rng.random())) for _ in range(n)])

# Gamme de ré pentatonique : D4=62 E4=64 F#4=66 A4=69 B4=71 D5=74 E5=76 F#5=78 A5=81 B5=83 D6=86 E6=88 F#6=90 A6=93 D7=98

def cristal():
    s = {}; V = lambda x, z=1.6, w=.25: verb(x, z, w, 9000)
    air = lambda d, a, b, w=.7: sweep(d, lambda k: a * (b / a) ** k, w) * bump(T(d))
    # Révélations : un seul accord frappé + un souffle de lumière. Jamais de notes qui montent l'une après l'autre :
    # l'ancien « ré-la » (puis « la-ré » de ding) rappelait une série à l'utilisateur (25/12/2026).
    eclat = lambda d, a, b: sweep(d, lambda k: b * (a / b) ** k, .8) * np.exp(-T(d) * 3.5 / d) * np.minimum(1, T(d) / .008)
    warm = lambda f, d=1.7: modal(d, f, [1, 2, 3.01, 5.4], [1, .4, .16, .05], [2.6, 4, 7, 14])
    s['click'] = V(modal(.12, 2349, [1, 2.4, 4.1], [1, .3, .1], [55, 80, 120]), .4, .12)
    s['whoosh'] = V(mix(.6, (0, air(.55, 1200, 5000, .5), .5), (.05, sparkle(glass, .5, 6, 86), .5)), 1.2, .3)
    s['ding'] = V(run(glass, [81, 86], .09, 1.4))
    s['error'] = V(mix(.6, (0, glass(m(62), .5, 3), .9), (.09, glass(m(61), .5, 3), .9)), .6, .15)
    s['dust'] = V(sparkle(glass, .9, 12, 91, g=.6), 1.2, .3)
    s['slash'] = V(mix(.6, (0, air(.22, 2500, 9000, .35), .5), (.04, sum(np.sin(ph(glide(T(.5), f, f * 1.02))) * ad(T(.5), .01, 7) for f in (3520, 3551, 5274)), .22)), 1.2, .3)
    s['open'] = V(mix(1.2, (0, air(.5, 3000, 700, 1), .45), *[(rng.random() ** 2 * .35, glass(1800 + 3500 * rng.random(), .6), .22) for _ in range(22)], (0, sub(.5, 130, 55, 9), .7)), 1.6, .25)
    s['flip'] = V(mix(.35, (0, air(.16, 1500, 6000, .5), .5), (.12, glass(m(98), .2), .18)), .6, .15)
    s['riser'] = mix(2, (0, sum(np.sin(ph(m(n) * (1 + .0025 * np.sin(TAU * (4 + i) * T(2))))) for i, n in enumerate((74, 78, 81, 88))) * (T(2) / 2) ** 2.2, .25), (0, sweep(2, lambda k: 800 * 9 ** k, .5) * (T(2) / 2) ** 2.5, .5), *[(2 * (1 - (1 - i / 22) ** 1.7), glass(m([86, 90, 93, 98][i % 4]), .3), .05 + .012 * i) for i in range(22)])
    s['step'] = V(glass(m(74), 1.2), 1.4, .25)
    s['reveal0'] = V(glass(m(74), 1), 1, .2)
    s['reveal1'] = V(mix(1.7, (0, eclat(.32, 1500, 8000), .5), (0, chord(warm, [57, 62, 69], 1.7, 0, .5), 1), (0, sub(.35, 150, 73, 10), .5), (.05, chord(glass, [86, 93], 1.2, 0, .1), 1)), 1.6, .25)
    s['reveal2'] = V(mix(2.2, (0, eclat(.42, 1200, 9000), .6), (0, chord(warm, [50, 57, 62, 66, 69], 2.2, 0, .45), 1), (0, sub(.5, 150, 65, 8), .7), (.02, pad([62, 66, 69], 1.9, .12, 1.4, 3), .35), (.05, chord(glass, [81, 86, 90], 1.5, 0, .12), 1), (.15, sparkle(glass, 1.6, 9, 90, g=.1), 1)), 2, .28)
    s['reveal3'] = V(mix(2.8, (0, eclat(.6, 900, 9000), .6), (0, sat(sub(1.2, 130, 49, 4.5), 1.6), 1), (0, chord(warm, [50, 57, 62, 66, 69, 74], 2.8, 0, .4), 1), (.03, choir([62, 66, 69, 74], 2.6, .12), 1.1), (.25, sparkle(glass, 2.2, 16, 88, g=.13), 1)), 2.6, .32)
    s['reveal4'] = V(mix(4, (0, eclat(.9, 600, 10000), .8), (0, sat(sub(2.4, 120, 37, 2.4), 2), 1.5), (0, chord(warm, [38, 50, 57, 62, 66, 69, 74], 3.6, 0, .4), 1), (.02, brass(m(50), 1.8), .3), (.02, brass(m(57), 1.8), .3), (.05, choir([57, 62, 66, 69, 74, 78], 3.8, .15), 1.5), (.35, sparkle(glass, 3.2, 40, 88, g=.14), 1)), 3.2, .35)
    s['prism'] = V(sum(run(glass, [n, n + 7], .12, 2, k * .11, .5) for k, n in enumerate((74, 78, 81, 86, 90))) + sparkle(glass, 2, 26, 93), 2.4, .35)
    s['zap'] = V(mix(.25, (0, crackle(.2, lambda k: 900 * (1 - k), 3000, 14000) * ad(T(.2), .001, 14), .8), (0, glass(3951, .2), .3)), .5, .15)
    s['hyper'] = V(mix(3.6, (0, sub(2.2, 98, 27, 1.7), 1.6), *[(rng.random() ** 2 * .6, glass(1500 + 5000 * rng.random(), .8), .3) for _ in range(40)], (.15, chord(glass, [74, 78, 81, 85, 88, 93, 98], 3.4, 0, .45, .02), 1), (.15, pad([62, 69, 73, 78, 81], 3.3, .05, 2.4, 6), .6)) + sparkle(glass, 3.6, 45, 91, .3), 3.6, .38)
    s['thud'] = V(mix(.4, (0, sub(.2, 190, 80, 24), .9), (0, glass(m(69), .4, 2), .35)), .6, .15)
    s['power'] = V(mix(2.2, (0, air(.5, 500, 6000), .5), (.45, chord(glass, [62, 69, 74, 78, 81, 86], 1.7, 0, .4), 1), (.45, sub(1.2, 110, 41, 4), 1.2)) + sparkle(glass, 2.2, 22, start=.45), 2.2, .3)
    s['ko'] = V(mix(1.3, (0, sub(.8, 150, 38, 6), 1.3), (0, band(noise(.4), 1500, 12000) * ad(T(.4), .001, 13), .3), *[(rng.random() ** 2.2 * .6, glass(1200 + 5200 * rng.random(), .5), .3) for _ in range(40)]), 1.6, .25)
    s['victory'] = V(run(celesta, [74, 78, 81, 86, 81, 86, 90], .12, 3) + chord(glass, [74, 81, 86, 90, 93], 3, .86, .45, .03) + mix(3, (.84, pad([62, 69, 74, 78], 2.1, .1, 1.5, 3), .5)) + sparkle(glass, 3, 22, start=.9), 2.6, .3)
    s['defeat'] = V(run(lambda f: glass(f, 1.8, 2), [78, 74, 71, 66], .3, 2.8) + mix(2.8, (.9, pad([47, 54, 62], 1.8, .3, 1.2, 1), .5)), 2.8, .35)
    s['hit'] = V(mix(.4, (0, sub(.2, 210, 65, 20), 1), (0, band(noise(.08), 2000, 10000) * ad(T(.08), .001, 60), .35), (0, glass(m(83), .35), .3)), .5, .14)
    s['swing'] = V(air(.22, 900, 4500, .45), .5, .14)
    s['dodge'] = V(mix(.35, (0, air(.18, 3000, 9000, .35), .5), (.03, np.sin(ph(glide(T(.16), 1400, 3500))) * bump(T(.16)), .25)), .6, .18)
    s['heal'] = V(run(glass, [74, 78, 81, 86], .1, 1.5, g=.7) + mix(1.5, (0, pad([62, 69], 1.3, .3, .7, 1), .4)), 1.8, .3)
    s['revive'] = V(mix(1.7, (0, air(.6, 500, 7000), .35), (0, np.sin(ph(glide(T(.55), 293, 1174))) * bump(T(.55)), .3), (.5, chord(glass, [81, 86, 90, 93], 1.2, 0, .45, .04), 1)), 2, .3)
    s['round'] = V(modal(1.6, m(62), [1, 2.0, 2.99, 4.2], [1, .5, .3, .15], [2.5, 3.5, 5, 8]), 2, .3)
    return s

def cockpit():
    s = {}; V = lambda x, z=.5, w=.12: verb(x, z, w, 6000)
    tick = lambda f, g=1: g * mix(.05, (0, band(noise(.05), f * .7, f * 1.6) * ad(T(.05), .0004, 170), .6), (0, modal(.05, f, [1, 1.7], [1, .5], [130, 200]), .8))
    motor = lambda d, a, b: band(np.sign(np.sin(ph(glide(T(d), a, b)))) * (1 + .5 * np.sin(ph(glide(T(d), a, b) / 4))), 150, 1800) * bump(T(d), .6)
    clunk = lambda f=95, k=16: mix(.35, (0, sub(.3, f * 1.8, f * .8, k), 1), (0, modal(.3, f * 5.3, [1, 1.51, 2.34, 3.8], [.5, .4, .3, .2], [30, 36, 44, 60]), .5), (0, tick(1700), .7))
    gas = lambda d, k=6: band(noise(d), 1800, 11000) * ad(T(d), .01, k)
    s['click'] = mix(.09, (0, tick(2600), 1), (.032, tick(1500), .55))
    s['whoosh'] = V(mix(.5, (0, sweep(.42, lambda k: 350 + 2600 * np.sin(np.pi * k), .6) * bump(T(.42)), .7), (0, motor(.4, 70, 190), .22), (.4, tick(1200), .45)))
    s['ding'] = V(mix(.5, (0, beep(m(81), .075), .8), (.095, beep(m(86), .16), .9)), .7, .16)
    s['error'] = V(mix(.36, *[(i * .15, sat(np.sin(TAU * 146.8 * T(.11)) + .6 * np.sin(TAU * 155.6 * T(.11)), 4) * np.minimum(1, (T(.11)[-1] - T(.11)) * 90), .6) for i in range(2)]), .3, .08)
    s['dust'] = V(mix(.55, *[(i * .032, beep(m([81, 86, 83, 88, 86, 90, 88, 93, 90, 95, 93, 98][i]), .024, .2), .45 + .04 * i) for i in range(12)]), .6, .14)
    s['slash'] = V(mix(.5, (0, np.sin(ph(glide(T(.3), 5200, 420)) + 2.2 * np.sin(ph(glide(T(.3), 2600, 160)))) * ad(T(.3), .004, 9), .6), (.02, sweep(.32, lambda k: 9000 - 6500 * k, .5) * ad(T(.32), .005, 8), .6)), .8, .18)
    s['open'] = V(mix(1.1, (0, clunk(85), 1), (.05, gas(.9, 5), .55), (.02, motor(.5, 150, 55), .25), (.62, tick(1400), .5)), .9, .18)
    s['flip'] = V(mix(.24, (0, motor(.13, 160, 420), .3), (0, sweep(.13, lambda k: 1500 + 3000 * k, .5) * bump(T(.13)), .5), (.13, tick(2100), .8)), .3, .08)
    t = T(2); k = t / 2
    s['riser'] = mix(2, (0, saw(55, 2, lambda t: 1 + 11 * (t / 2) ** 2, .3, .02) * (.3 + .7 * k), .5), (0, np.sin(ph(110 * 6 ** (k ** 1.6))) * k ** 1.5, .35), (0, sweep(2, lambda k: 300 * 18 ** k, .5) * k ** 2, .5), *[(2 * (1 - (1 - i / 26) ** 1.8), beep(m(86), .03, .3), .1 + .012 * i) for i in range(26)])
    s['step'] = V(ping(m(74), .9), 1.2, .28)
    s['reveal0'] = V(mix(.4, (0, tick(1800), .5), (.01, beep(m(74), .12, .3), .7)), .6, .15)
    s['reveal1'] = V(mix(.7, (0, tick(1800), .5), (.01, ping(m(74), .5), .7), (.11, ping(m(81), .55), .8)), .8, .18)
    arp = lambda notes, st, d, g=.6: mix(d, *[(i * st, saw(m(n), .3, lambda t: 1.5 + 6 * np.exp(-t * 14), .004, .12), g) for i, n in enumerate(notes)])
    s['reveal2'] = V(arp([62, 69, 74, 78, 81], .07, 1.5) + mix(1.5, (0, clunk(), .5), (.35, chord(lambda f: ping(f, 1.1), [81, 86, 90], 1.1), 1)), 1.2, .22)
    s['reveal3'] = V(mix(2.5, (0, clunk(), .8), (0, arp([50, 57, 62, 66, 69, 74, 78, 81], .06, 1), 1), (.48, pad([50, 62, 69, 74, 78], 1.9, .02, 1.3, 9), 1.1), (.48, sub(1.3, 120, 36, 3.4), 1.1), (.48, gas(1.2, 4), .3), (.48, chord(lambda f: ping(f, 1.5), [86, 90, 93], 1.6), .6)), 1.8, .25)
    s['reveal4'] = V(mix(3.8, (0, arp([50, 57, 62, 66, 69, 74, 78, 81, 86, 90], .05, 1), 1), (0, clunk(75, 9), 1.1), (0, sat(sub(.8, 140, 38, 5), 2), .9), (0, sweep(.7, lambda k: 300 * 25 ** k, .5) * (T(.7) / .7) ** 2, .6), (.7, sat(pad([38, 50, 57, 62, 66, 69, 74], 3, .01, 2, 14), 1.6), 1.2), (.7, sat(sub(2.2, 130, 30, 1.8), 2), 1.2), (.7, gas(2, 2.4), .35), (.72, chord(lambda f: ping(f, 2.4), [81, 86, 90, 93, 98], 2.6, 0, .4, .05), .9), *[(1.5 + i * .09, beep(m([86, 90, 93, 98][i % 4]), .04, .2), .22 - .012 * i) for i in range(16)]), 2.4, .28)
    s['prism'] = V(mix(1.7, *[(i * .055, ping(m([74, 81, 78, 86, 81, 90, 86, 93, 90, 98, 93, 102][i]), .8), .45) for i in range(12)], (0, sweep(1.2, lambda k: 1500 + 7000 * k, .3) * bump(T(1.2)), .25)), 1.6, .28)
    s['zap'] = V(crackle(.18, lambda k: 1500 * (1 - k), 1500, 13000) * ad(T(.18), .001, 14) + .35 * np.sign(np.sin(TAU * 100 * T(.18))) * (rng.random(int(.18 * 60) + 1)[(T(.18) * 60).astype(int)] > .5) * ad(T(.18), .001, 16), .3, .08)
    a = T(.55)
    s['hyper'] = V(mix(4, (0, np.sin(ph(3000 * np.exp(-a * 7) + 60) + 2 * np.sin(ph(np.full(len(a), 47.)))) * ad(a, .003, 3), .5), (0, crackle(1.6, lambda k: 700 * (1 - k) ** 2, 1500, 13000), .5), (.3, sat(sub(3, 105, 25, 1.3), 2.5), 1.6), (.3, sat(pad([38, 45, 50, 57, 61, 66, 69, 76], 3.6, .01, 2.6, 16), 2), 1.2), (.32, chord(lambda f: ping(f, 3), [85, 90, 93, 97, 102], 3.4, 0, .4, .04), 1), (.3, gas(2.6, 1.6), .4)), 2.8, .3)
    s['thud'] = V(clunk(105, 20), .35, .1)
    s['power'] = V(mix(2.2, (0, motor(.5, 60, 480), .35), (0, sweep(.5, lambda k: 300 * 20 ** k, .5) * (T(.5) / .5) ** 2, .7), (.5, sat(sub(1.4, 130, 34, 3), 2), 1.3), (.5, sat(pad([50, 57, 62, 66, 74], 1.6, .01, 1.1, 14), 1.6), 1), (.5, gas(1.2, 4), .4)), 1.6, .22)
    s['ko'] = V(mix(1.4, (0, sat(sub(1.1, 160, 28, 3.8), 3), 1.3), (0, sat(band(noise(1.2), 60, 1800) * ad(T(1.2), .002, 4.5), 2), .8), (0, gas(.8, 7), .5), (.15, crackle(1, lambda k: 160 * (1 - k), 1200, 9000), .35)), 1.2, .2)
    hn = lambda n, d: sat(brass(m(n), d), 1.2)
    s['victory'] = V(mix(2.8, *[(i * .13, hn(n, .14), .6) for i, n in enumerate((62, 62, 69))], (.42, hn(74, .3), .7), *[(.78, hn(n, 1.8), .45) for n in (62, 69, 74, 78, 81)], (.78, sub(1, 110, 37, 4), .8), *[(.9 + i * .07, beep(m([86, 90, 93, 98][i % 4]), .04, .2), .25) for i in range(12)]), 1.8, .24)
    p = T(1.9)
    s['defeat'] = V(mix(2.2, (0, sat(np.sin(ph(glide(p, 293, 38, 1.7))) + .5 * np.sin(ph(glide(p, 440, 57, 1.7))), 1.6) * np.minimum(1, (p[-1] - p) * 2) * (.75 + .25 * np.sin(ph(glide(p, 22, 3, 1.8)))), .8), (1.75, clunk(70), .8)), 1.4, .22)
    s['hit'] = V(mix(.35, (0, sat(sub(.25, 260, 50, 17), 2.5), 1), (0, np.sin(ph(glide(T(.12), 2600, 200))) * ad(T(.12), .001, 30), .5), (0, band(noise(.1), 900, 9000) * ad(T(.1), .0006, 45), .5)), .4, .1)
    s['swing'] = V(sweep(.24, lambda k: 250 + 1800 * k, .8) * bump(T(.24)) + .3 * motor(.24, 80, 260), .3, .08)
    s['dodge'] = V(gas(.2, 14) * .7 + .5 * np.sin(ph(glide(T(.2), 500, 2600))) * bump(T(.2)), .4, .12)
    s['heal'] = V(mix(1.1, *[(i * .1, ping(m(n), .7), .6) for i, n in enumerate((69, 74, 78, 81))], (0, motor(.4, 220, 330), .12), (.46, tick(1700), .4)), .9, .2)
    s['revive'] = V(mix(1.6, (0, tick(900), .8), (.02, motor(.6, 40, 330), .4), (0, np.sin(ph(glide(T(.62), 73, 587))) * (T(.62) / .62), .4), (.62, chord(lambda f: ping(f, .9), [74, 78, 81, 86], .95, 0, .5), 1), (.62, clunk(), .6)), 1, .2)
    s['round'] = V(mix(.8, *[(i * .2, saw(m(62), .16, lambda t: 5 + 0 * t, .008, .04) + saw(m(69), .16, lambda t: 5 + 0 * t, .008, .04), .5) for i in range(2)]), 1, .22)
    return s

def cinema():
    s = {}; V = lambda x, z=2.6, w=.35: verb(x, z, w, 4500)
    boom = lambda d=2, k=2.4, f=95: sat(sub(d, f, 27, k), 2) + .5 * band(noise(d), 40, 700) * ad(T(d), .002, k * 2.4)
    taiko = lambda f=80, d=.7: sub(d, f * 2, f * .75, 9) + .3 * band(noise(d), 150, 2200) * ad(T(d), .001, 38)
    rise = lambda d, a, b, p=2: sweep(d, lambda k: a * (b / a) ** k, .8) * (T(d) / d) ** p
    braam = lambda d, notes=(26, 38, 45, 50): sat(sum(saw(m(n), d, lambda t: 2 + 12 * np.exp(-t * 1.6) * np.minimum(1, t / .06), .03, d * .6, .008) for n in notes) / 2, 2)
    s['click'] = V(mix(.12, (0, sub(.1, 240, 130, 45), .8), (0, band(noise(.03), 1200, 6000) * ad(T(.03), .0005, 160), .4)), .6, .14)
    s['whoosh'] = V(mix(.8, (0, sweep(.75, lambda k: 180 + 1500 * np.sin(np.pi * k) ** 2, 1) * bump(T(.75), 2), .9), (0, np.sin(TAU * 55 * T(.75)) * bump(T(.75), 2), .35)), 1.4, .25)
    s['ding'] = V(chord(lambda f: modal(1.5, f, [1, 2, 3.01, 4.1], [1, .4, .2, .1], [3, 4, 6, 9]), [74, 81], 1.5, 0, .7, .1), 2.2, .35)
    s['error'] = V(mix(.5, (0, taiko(60, .4), .9), (0, saw(m(38), .3, lambda t: 3 + 0 * t, .01, .15) + saw(m(39), .3, lambda t: 3 + 0 * t, .01, .15), .3)), .8, .15)
    s['dust'] = V(sparkle(lambda f: celesta(f, .8), 1, 14, 86, g=.5) + mix(1, (0, rise(.4, 2000, 8000, 1) * .3, 1)), 2, .35)
    s['slash'] = V(mix(.9, (0, sweep(.28, lambda k: 900 + 7000 * k, .7) * bump(T(.28), 1), .8), (.1, modal(.8, 1900, [1, 1.47, 2.09, 2.9, 3.7], [.5, .5, .4, .3, .2], [5, 6, 7, 9, 12]), .35)), 1.6, .25)
    s['open'] = V(mix(1.8, (0, boom(1.6, 3.4), 1.2), (0, paper(.6, lambda k: 900 * (1 - k) ** 2 + 20, 700, 8000) * ad(T(.6), .002, 5), .7), (.05, choir([62, 69, 74], 1.6, .15), .5)), 2.4, .28)
    s['flip'] = V(mix(.3, (0, sweep(.2, lambda k: 400 + 2600 * k, .8) * bump(T(.2)), .8), (.18, sub(.1, 170, 90, 40), .6)), .8, .16)
    q = T(2) / 2
    s['riser'] = mix(2, (0, rise(2, 150, 6000, 2.4), .7), (0, sum(np.sin(ph(m(n) * 2 ** (q ** 2 * 1.0))) for n in (50, 50.15, 57, 57.12, 62, 61.9)) * q ** 1.8 * (.75 + .25 * np.sin(ph(4 + 14 * q))), .18), *[(2 * (1 - (1 - i / 13) ** 1.6), taiko(62, .4), .2 + .04 * i) for i in range(13)])
    s['step'] = V(mix(1.2, (0, taiko(66, .8), 1), (0, modal(1.2, m(62), [1, 2, 3.01], [.5, .3, .15], [4, 6, 9]), .5)), 1.8, .28)
    s['reveal0'] = V(modal(1.1, m(62), [1, 2, 3], [1, .4, .15], [5, 7, 10]), 1.8, .3)
    s['reveal1'] = V(run(lambda f: modal(1.2, f, [1, 2, 3], [1, .4, .15], [4, 6, 9]), [62, 69], .14, 1.4) + mix(1.4, (.1, pad([50, 57], 1.2, .2, .8, 2), .35)), 2, .32)
    horn = lambda n, d: brass(m(n), d)
    s['reveal2'] = V(mix(2, (0, taiko(70), .8), (0, run(celesta, [74, 78, 81, 86], .08, 1.4), .6), (.3, sum(horn(n, 1.5) for n in (50, 57, 62, 66)), .35)), 2.4, .3)
    s['reveal3'] = V(mix(3, (0, boom(2, 2.6), 1.3), (0, sum(horn(n, 2.6) for n in (50, 57, 62, 66, 69)), .4), (0, choir([62, 66, 69, 74, 78], 2.8), 1.2), (.1, sparkle(lambda f: celesta(f, 1), 2.4, 22, 86), 1)), 3, .32)
    s['reveal4'] = V(mix(4.4, (0, boom(3.4, 1.5), 1.9), (0, braam(3.4), .8), *[(0, horn(n, 1), .3) for n in (62, 69, 74)], *[(.6 + i * .12, taiko(62 + 6 * i, .5), .5 + .15 * i) for i in range(3)], *[(.96, horn(n, 2.8), .32) for n in (57, 62, 66, 69, 74, 78)], (.96, taiko(70, .9), 1.3), (.05, choir([62, 69, 74, 78, 81, 86], 4, .4), 1.6), (.1, sparkle(lambda f: celesta(f, 1.2), 3.4, 40, 86), 1)), 3.8, .34)
    s['prism'] = V(mix(2.4, (0, choir([74, 78, 81, 86, 90], 2.3, .3), 1.2), (0, sum(run(celesta, [n, n + 7], .12, 2, k * .1, .4) for k, n in enumerate((74, 78, 81, 86, 90))), .9)), 3, .38)
    s['zap'] = V(mix(.3, (0, crackle(.25, lambda k: 1000 * (1 - k), 700, 9000) * ad(T(.25), .001, 11), 1), (0, sub(.2, 120, 45, 18), .6)), .9, .18)
    s['hyper'] = V(mix(5, (0, boom(4.2, 1.1, 120), 2.4), (0, braam(4, (26, 33, 38, 45, 50, 57)), 1), (0, crackle(1.8, lambda k: 420 * (1 - k) ** 2, 800, 9000), .4), (.25, choir([61, 66, 69, 74, 78, 81, 85, 90], 4.2, .5), 1.9), *[(1.05, horn(n, 3), .26) for n in (57, 62, 66, 69, 73, 78)], (.9, sparkle(lambda f: celesta(f, 1.4), 3.4, 44, 90), 1)), 4.2, .36)
    s['thud'] = V(taiko(85, .4), .9, .18)
    s['power'] = V(mix(2.8, (0, rise(.5, 200, 6000), .8), (.5, boom(2, 2.2), 1.6), (.5, sum(horn(n, 1.9) for n in (50, 57, 62, 66, 69)), .4), (.5, choir([62, 69, 74, 78], 2.1, .1), 1)), 2.8, .3)
    s['ko'] = V(mix(1.9, (0, boom(1.8, 2.8, 110), 1.8), (0, band(noise(.9), 300, 6000) * ad(T(.9), .001, 7), .5), (.1, crackle(1.3, lambda k: 90 * (1 - k), 400, 5000), .5)), 2.2, .26)
    s['victory'] = V(mix(4, *[(i * .15, horn(n, .16), .5) for i, n in enumerate((57, 62, 66))], (.45, horn(69, .5), .55), *[(1, horn(n, 2.6), .33) for n in (50, 57, 62, 66, 69, 74)], (0, taiko(70), .8), (.45, taiko(70), .8), (1, boom(2.4, 2.4), 1.2), (1, choir([62, 69, 74, 78], 2.7, .2), 1)), 3, .32)
    s['defeat'] = V(mix(3.4, *[(t0, sum(saw(m(n), d, lambda t: 2.5 + 0 * t, .15, d * .5) for n in ns), .4) for t0, d, ns in ((0, .9, (59, 66)), (.7, .9, (57, 64)), (1.4, 1.9, (47, 54, 62)))], (1.4, taiko(50, 1), 1)), 3.2, .36)
    s['hit'] = V(mix(.6, (0, sat(taiko(95, .5), 2), 1), (0, band(noise(.12), 900, 7000) * ad(T(.12), .0006, 40), .5)), .9, .16)
    s['swing'] = V(sweep(.3, lambda k: 200 + 1300 * k, .9) * bump(T(.3), 2), .8, .16)
    s['dodge'] = V(sweep(.24, lambda k: 3500 - 2700 * k, .7) * bump(T(.24), 1.5), .8, .18)
    s['heal'] = V(mix(1.8, (0, choir([62, 69, 74, 78], 1.6, .35), 1), (.1, run(celesta, [74, 78, 81], .12, 1.4), .5)), 2.4, .36)
    s['revive'] = V(mix(2.2, (0, rise(.7, 200, 4000), .6), (.65, taiko(72, .8), 1), (.65, sum(horn(n, 1.4) for n in (62, 69, 74, 78)), .35), (.2, choir([62, 69, 74, 81], 1.9, .6), 1)), 2.6, .33)
    s['round'] = V(mix(1.8, (0, taiko(60, .9), 1), (0, modal(1.8, 147, [1, 1.48, 2.1, 2.72, 3.6, 4.7], [.6, .5, .4, .3, .25, .15], [2, 2.4, 3, 3.8, 5, 7]), .6)), 2.4, .3)
    return s

def matiere():
    s = {}; V = lambda x, z=.45, w=.12: verb(x, z, w, 6500)
    knock = lambda f=210, d=.2: wood(f, d) + .4 * np.pad(band(noise(.02), 400, 3500) * np.exp(-T(.02) * 200), (0, int(d * SR) - int(.02 * SR)))
    slide = lambda d, a=1800, b=4200: sweep(d, lambda k: a + (b - a) * k, .9) * bump(T(d)) * (.7 + .3 * band(noise(d), 5, 60) / .1).clip(0, 1.4)
    card = lambda: mix(.16, (0, slide(.08), .5), (.07, band(noise(.05), 900, 7000) * ad(T(.05), .0006, 90), 1), (.07, sub(.08, 230, 130, 50), .4))
    s['click'] = mix(.1, (0, wood(620, .09), .8), (0, band(noise(.02), 1500, 7000) * ad(T(.02), .0005, 200), .3))
    s['whoosh'] = V(mix(.5, (0, slide(.4, 900, 3200), .8), (.05, paper(.35, lambda k: 90 + 0 * k, 1200, 7000), .35)))
    s['ding'] = V(run(kalimba, [74, 81], .1, 1.1), .9, .16)
    s['error'] = V(mix(.35, (0, knock(130), 1), (.13, knock(110), .9)))
    s['dust'] = V(mix(.9, (0, crackle(.7, lambda k: 420 * (1 - k), 3500, 13000), .8), (0, sparkle(lambda f: kalimba(f, .5), .9, 9, 86, g=.35), 1)), .8, .15)
    s['slash'] = V(mix(.45, (0, slide(.1, 3000, 7000), .4), (.05, paper(.3, lambda k: 2600 * (1 - k) + 300, 1500, 12000) * ad(T(.3), .01, 6), 1)), .3, .08)
    s['open'] = V(mix(.95, (0, paper(.75, lambda k: 1500 * (1 - k) ** 1.4 + 60, 800, 11000) * (.5 + .5 * np.abs(np.sin(ph(np.full(int(.75 * SR), 11.))))) , 1), (.02, crackle(.8, lambda k: 260 * (1 - k), 2500, 14000), .6), (0, sub(.2, 150, 80, 20), .5)), .5, .12)
    s['flip'] = V(card(), .25, .07)
    kk = T(2) / 2
    s['riser'] = mix(2, *[(2 * (1 - (1 - i / 40) ** 1.6), card(), .12 + .012 * i) for i in range(40)], *[(2 * (1 - (1 - i / 20) ** 1.6), wood(200 + 18 * i, .12), .2 + .03 * i) for i in range(20)], (0, sweep(2, lambda k: 700 * 6 ** k, .8) * kk ** 2.5, .5))
    s['step'] = V(kalimba(m(74), 1), .8, .15)
    s['reveal0'] = V(mix(.5, (0, card(), .5), (.02, kalimba(m(74), .5), .8)), .5, .12)
    s['reveal1'] = V(mix(1, (0, card(), .5), (.02, run(kalimba, [74, 78], .1, .9), .8)), .7, .14)
    harp = lambda f: sum(np.sin(TAU * f * h * T(1.8)) / h ** 1.5 * np.exp(-T(1.8) * (2.2 + 1.3 * h)) for h in range(1, 9)) * np.minimum(1, T(1.8) * 700)
    s['reveal2'] = V(run(harp, [62, 66, 69, 74, 78, 81], .06, 2, g=.6) + mix(2, (0, card(), .4), (.36, chord(kalimba, [81, 86, 90], 1.3), 1)), 1.1, .18)
    s['reveal3'] = V(run(harp, [57, 62, 64, 66, 69, 71, 74, 76, 78, 81], .045, 2.8, g=.55) + mix(2.8, (.46, chord(harp, [50, 57, 62, 69, 74, 78, 86], 2.2, 0, .45, .012), 1.2), (.46, sub(.8, 130, 62, 7), .9), (.5, sparkle(lambda f: glass(f, .9), 2, 14, 86), .8)), 1.6, .22)
    s['reveal4'] = V(run(harp, [50, 54, 57, 62, 64, 66, 69, 71, 74, 76, 78, 81, 83, 86], .042, 4, g=.5) + mix(4, (0, sub(.8, 135, 58, 6), 1.1), *[(i * .075, wood(180 + 22 * i, .15), .2 + .05 * i) for i in range(9)], (.68, chord(harp, [38, 50, 57, 62, 66, 69, 74, 78, 81, 86], 2.6, 0, .45, .01), 1.4), (.68, sub(1.3, 130, 50, 3.6), 1.3), (.7, crackle(1.6, lambda k: 260 * (1 - k), 3000, 13000), .5), (1.3, run(kalimba, [81, 86, 90, 93, 98], .1, 1.8), .7), (.7, sparkle(lambda f: glass(f, 1.2), 3, 26, 86), .9)), 2, .24)
    s['prism'] = V(sum(run(kalimba, [n, n + 7], .1, 1.6, k * .09, .5) for k, n in enumerate((74, 78, 81, 86, 90))) + mix(1.6, (0, crackle(1.3, lambda k: 320 * (1 - k), 4000, 14000), .7)), 1.4, .2)
    s['zap'] = crackle(.16, lambda k: 1700 * (1 - k), 1200, 12000) * ad(T(.16), .001, 14)
    s['hyper'] = V(mix(4.2, (0, paper(.6, lambda k: 2200 * (1 - k), 600, 11000), .8), (.25, sat(sub(2.4, 120, 33, 1.7), 1.6), 1.7), (.25, chord(harp, [38, 45, 50, 57, 61, 66, 69, 74, 78, 85, 90], 3, 0, .5, .02), 1.4), (.5, run(harp, [98, 93, 90, 86, 85, 81, 78, 74, 78, 81, 85, 86, 90, 93, 98], .05, 3, g=.4), 1), (.3, crackle(2.4, lambda k: 420 * (1 - k), 2500, 14000), .6), (.5, sparkle(lambda f: glass(f, 1.4), 3.4, 30, 86), 1)), 2.6, .28)
    s['thud'] = V(mix(.28, (0, knock(165, .25), 1), (0, card()[int(.06 * SR):], .5), (0, sub(.15, 140, 75, 26), .6)), .3, .08)
    drum = lambda f=75, d=.8: sub(d, f * 1.9, f, 7) + .35 * band(noise(d), 200, 2600) * ad(T(d), .001, 32)
    s['power'] = V(mix(2.2, *[(.42 * (1 - (1 - i / 9) ** 1.5), knock(150 + 14 * i), .25 + .07 * i) for i in range(9)], (.45, drum(68, 1.2), 1.3), (.45, chord(harp, [50, 57, 62, 66, 69, 74, 81], 1.7, 0, .45, .012), 1.2), (.48, crackle(1, lambda k: 240 * (1 - k), 2500, 12000), .5)), 1.4, .2)
    s['ko'] = V(mix(1, (0, drum(62, .8), 1.3), (0, paper(.6, lambda k: 1700 * (1 - k) ** 2, 500, 9000) * ad(T(.6), .001, 5), 1), *[(.04 + rng.random() * .4, wood(250 + 700 * rng.random(), .12), .3) for _ in range(12)]), .7, .15)
    s['victory'] = V(run(kalimba, [74, 78, 81, 86, 83, 86, 90], .12, 2.9, g=.8) + mix(2.9, *[(i * .24, drum(85, .4), .5) for i in range(4)], (.86, chord(harp, [50, 62, 69, 74, 78, 86], 2, 0, .45, .015), 1.2), (.86, drum(70), 1)), 1.4, .2)
    s['defeat'] = V(run(harp, [66, 62, 59, 54], .32, 2.8, g=.8) + mix(2.8, (.96, drum(55, .9), .7), (1.5, slide(.5, 2000, 700), .25)), 1.4, .22)
    s['hit'] = V(mix(.3, (0, sat(drum(105, .28), 1.8), 1), (0, knock(300, .15), .7)), .3, .08)
    s['swing'] = slide(.2, 800, 3500)
    s['dodge'] = V(mix(.2, (0, slide(.14, 4500, 1500), .8), (.1, wood(900, .08), .25)), .25, .07)
    s['heal'] = V(run(kalimba, [69, 74, 78, 81], .1, 1.4, g=.7), 1.2, .2)
    s['revive'] = V(run(harp, [50, 57, 62, 66, 69, 74, 78, 81, 86], .05, 2, g=.5) + mix(2, (.45, chord(kalimba, [81, 86, 90], 1.2), 1), (0, slide(.45, 700, 4000), .35)), 1.3, .2)
    s['round'] = V(mix(.6, (0, drum(80, .5), 1), (.18, drum(95, .4), .8)), .7, .15)
    return s

def retro():
    s = {}
    def arp(notes, d, duty=.5, k=3, hz=30):   # accord 8-bit : notes jouées très vite l'une après l'autre
        i = (T(d) * hz).astype(int) % len(notes); return sq(np.array([m(n) for n in notes])[i], d, duty, k)
    line = lambda notes, st, last, duty=.5, k=5: mix(len(notes) * st + last, *[(i * st, sq(m(n), st if i < len(notes) - 1 else last, duty, k if i < len(notes) - 1 else 3), .5) for i, n in enumerate(notes)])
    drop = lambda d, a, b, k: tri(glide(T(d), a, b), d, k)
    s['click'] = sq(m(86), .035, .25, 12)
    s['whoosh'] = nes(.3, glide(T(.3), 2500, 14000), 0) * bump(T(.3)) * .7
    s['ding'] = line([83, 90], .07, .35, .5, 1)
    s['error'] = mix(.3, (0, sq(m(45), .1, .5, 1), .5), (.13, sq(m(44), .16, .5, 3), .5))
    s['dust'] = line([86, 90, 93, 98, 102], .035, .12, .25, 1)
    s['slash'] = mix(.3, (0, sq(glide(T(.18), 3200, 180), .18, .25, 6), .5), (0, nes(.22, glide(T(.22), 15000, 3000), 9), .4))
    s['open'] = mix(.6, (0, nes(.5, glide(T(.5), 12000, 700), 5), .8), (0, drop(.4, 220, 40, 5), .9), (.12, line([74, 78, 81, 86], .05, .2, .25, 1), .4))
    s['flip'] = sq(glide(T(.09), 400, 1500), .09, .5, 8) * .6
    kk = T(2) / 2
    s['riser'] = mix(2, *[(i / 32 * 2, sq(m(50 + [0, 4, 7, 12][i % 4] + 12 * (i // 11)), 2 / 32, .25 if i % 2 else .5, 2), .2 + .011 * i) for i in range(32)], (0, nes(2, 800 + 13000 * kk ** 2, 0) * kk ** 2, .22))
    s['step'] = sq(m(74), .3, .5, 9)
    s['reveal0'] = sq(m(74), .16, .5, 10)
    s['reveal1'] = line([74, 81], .08, .25, .5, 4)
    s['reveal2'] = mix(.95, (0, line([74, 78, 81, 86], .07, .6, .5, 2), 1), (.28, line([90, 93], .07, .3, .25, 3), .4))
    s['reveal3'] = mix(1.9, (0, line([62, 66, 69, 74, 78, 81, 86], .055, .1, .25, 1), 1), (.42, arp([74, 78, 81, 86], 1.4, .5, 1.8), .5), (.42, tri(m(50), 1.3, 1.6), .7), (.42, nes(.5, 5000, 8), .4))
    s['reveal4'] = mix(3.3, (0, line([50, 54, 57, 62, 66, 69, 74, 78, 81, 86, 90], .045, .08, .25, 1), 1), (0, nes(.3, 7000, 9), .6), (0, drop(.35, 260, 50, 6), .8), (.55, nes(.9, glide(T(.9), 9000, 500), 4), .7), (.55, drop(.5, 260, 36, 3), .8), (.6, line([78, 78, 78, 81, 85, 86], .12, 1.4, .5, 2), .8), (.6, mix(2.4, *[(i * .12, tri(m([50, 57, 62, 57][i % 4]), .12, 3), .7) for i in range(12)]), .8), (1.2, arp([86, 90, 93, 98], 1.9, .25, 1.5), .4))
    s['prism'] = mix(1.3, *[(i * .045, sq(m([86, 93, 90, 98, 93, 102][i % 6]), .1, [.125, .25, .5][i % 3], 9), .4 * (1 - i / 34)) for i in range(26)])
    s['zap'] = nes(.14, 9000 * (rng.random(9)[(T(.14) * 60).astype(int)] + .2), 12)
    s['hyper'] = mix(3.8, (0, sq(glide(T(.5), 4000, 60), .5, .125, 2), .6), (.3, nes(2, glide(T(2), 13000, 250), 2), .8), (.3, drop(1.2, 300, 28, 2), .9), (.6, arp([74, 78, 81, 85, 90, 93], 3, .25, 1, 40), .5), (.6, arp([62, 66, 69, 73], 3, .5, 1, 24), .5), *[(.7 + i * .06, sq(m([98, 102, 105, 97][i % 4]), .07, .125, 6), .3 * (1 - i / 44)) for i in range(40)])
    s['thud'] = mix(.14, (0, drop(.13, 260, 60, 14), 1), (0, nes(.05, 3000, 30), .4))
    s['power'] = mix(1.7, (0, sq(glide(T(.42), 120, 1900) * (1 + .1 * np.sign(np.sin(TAU * 24 * T(.42)))), .42, .25, 0), .4), (.42, nes(.8, glide(T(.8), 11000, 600), 4), .7), (.42, drop(.6, 240, 38, 3), .9), (.45, arp([62, 69, 74, 78, 81], 1.2, .5, 2.2), .5))
    s['ko'] = mix(.95, (0, nes(.9, glide(T(.9), 9000, 260), 3.6), 1), (0, drop(.6, 300, 30, 4), .8))
    s['victory'] = mix(2.3, (0, line([74, 74, 74, 78, 76, 78, 81], .12, 1.2, .5, 2), .8), (0, mix(2.2, *[(i * .12, tri(m([50, 50, 57, 57, 52, 57, 50, 57, 62, 57, 50, 50][i]), .12, 4), .7) for i in range(12)]), .8), (.72, arp([74, 78, 81, 86], 1.4, .25, 2), .35))
    s['defeat'] = mix(1.8, (0, line([74, 73, 71, 69, 66], .16, .8, .5, 2), .8), (0, mix(1.7, *[(i * .32, tri(m([50, 47, 42, 38][i]), .32 if i < 3 else .7, 1.5), .8) for i in range(4)]), .8))
    s['hit'] = mix(.18, (0, nes(.15, glide(T(.15), 9000, 1500), 14), .8), (0, drop(.16, 420, 70, 12), .8))
    s['swing'] = nes(.14, glide(T(.14), 3000, 12000), 0) * bump(T(.14)) * .6
    s['dodge'] = sq(glide(T(.13), 700, 2400), .13, .25, 4) * .6
    s['heal'] = line([74, 78, 81, 86, 90], .06, .3, .5, 2)
    s['revive'] = mix(1.1, (0, sq(glide(T(.4), 150, 1200), .4, .5, 0), .35), (.4, line([81, 86, 90, 93], .06, .45, .5, 2), .9))
    s['round'] = mix(.4, (0, sq(m(62), .1, .5, 2), .5), (.14, sq(m(69), .22, .5, 4), .5))
    return {k: band(v, 40, 13000) for k, v in s.items()}

# Sons actuels du jeu, extraits de Unity dans <src> (*.f32, 44100 Hz), mélangés comme le fait Sfx.cs
def actuel(src):
    def r(n, p=1.):
        x = np.fromfile(os.path.join(src, n + '.f32'), dtype='<f4').astype(float); n2 = int(len(x) / 44100 / p * SR)
        return np.interp(np.arange(n2) * 44100 * p / SR, np.arange(len(x)), x)
    j = lambda *p: mix(max(len(x) for x, _ in p) / SR, *[(0, x, g) for x, g in p])
    s = {k: r(v) for k, v in dict(click='click', whoosh='whoosh', ding='ding', error='error', dust='dust', flip='flip', riser='riserClip', step='ding', zap='zap', thud='thud', power='power', ko='ko', victory='victory', defeat='defeat', hit='hit', swing='swing', dodge='dodge', heal='heal', revive='revive', round='round', reveal0='revealChimes0', reveal1='revealChimes1').items()}
    s['slash'] = r('whoosh', 1.5); s['open'] = j((r('tearBig'), 1), (r('boom', 1.4), .5))
    s['reveal2'] = j((r('revealChimes2'), .8), (r('shimmer'), .55)); s['reveal3'] = j((r('revealChimes3'), .8), (r('shimmer'), .7), (r('boom'), .6)); s['reveal4'] = j((r('revealChimes4'), .8), (r('shimmer'), .85), (r('boom'), .8))
    s['prism'] = j((r('shimmer', 1.5), .8), (r('revealChimes4', 1.5), .5)); s['hyper'] = j((r('hyperBlast'), 1), (r('revealChimes4', 1.26), .55))
    return s

# Volume ressenti visé pour chaque son (dB, sur les 100 ms les plus fortes) : le même dans toutes les ambiances, pour comparer honnêtement
LEVEL = dict(click=-22, whoosh=-23, ding=-18, error=-19, dust=-20, slash=-18, open=-14, flip=-20, riser=-15, step=-17, reveal0=-18, reveal1=-17, reveal2=-16, reveal3=-13, reveal4=-11, prism=-15, zap=-21, hyper=-10,
             thud=-18, power=-12, ko=-12, victory=-13, defeat=-15, hit=-16, swing=-21, dodge=-20, heal=-18, revive=-16, round=-17)

def loud(x):   # moyenne quadratique la plus forte sur 100 ms, graves un peu moins comptés (comme l'oreille)
    y = band(x, 150, 15000) ** 2; w = min(len(y), int(.1 * SR)); c = np.concatenate([[0], np.cumsum(y)]); return np.sqrt((c[w:] - c[:-w]).max() / (.1 * SR))
def phone(x):   # rend les basses audibles sur un petit haut-parleur : ajoute leurs harmoniques
    p = np.abs(x).max(); return x + .55 * p * band(np.tanh(4 * band(x, 30, 200) / p) ** 3, 260, 1700)
def finish(x, db):
    x = band(x, 25, 15500); end = np.nonzero(np.abs(x) > np.abs(x).max() * .004)[0][-1] + 1; x = x[:end].copy()
    x *= 10 ** (db / 20) / loud(x); p = np.abs(x)
    x = np.where(p > .6, np.sign(x) * (.6 + .36 * np.tanh((p - .6) / .36)), x)   # adoucit les pointes au lieu de couper
    f = min(len(x) // 4, int(.02 * SR)); x[-f:] *= np.linspace(1, 0, f); return x

# ---------- Création d'une Supernova : une seule piste, calée sur la vidéo Explosion.mp4 (mêmes temps que Tools/Blender/ExplosionSupernova/explosion.py) ----------
def supernova():   # aucune saturation (retour d'un testeur sur la 1.31) : les graves ont de vraies harmoniques, la crête reste à 0,78
    D = 7.4; t = T(D); lis = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
    def grave(d, a, b, k, haut=(1, .55, .34, .2, .1)):   # basse audible sur un petit haut-parleur
        u = T(d); p = ph(glide(u, a, b, d * .5)); return sum(g * np.sin(p * (i + 1)) for i, g in enumerate(haut)) * ad(u, .006, k) * np.minimum(1, (u[-1] - u) * 12)
    cristal = lambda f: glass(f, 1.5, 2.5)
    # 1. la poussière arrive, l'étoile grossit : souffle, nappe de ré qui s'ouvre et bat de plus en plus vite
    u = T(2.62); monte = lis((u - .3) / 2.0); bat = 1 - .35 * monte * (.5 + .5 * np.sin(ph(3 + 11 * (u / 2.3).clip(0, 1) ** 2)))
    etoile = (pad([38, 45, 50, 57], 2.62, .5, .05, 5) * 1.0 + pad([62, 66, 69], 2.62, 1.4, .05, 6) * .5 * monte) * monte * bat
    vent = sweep(1.5, lambda k: 500 + 2200 * k, .7) * bump(T(1.5)) * .30
    aspire = sweep(.34, lambda k: 5200 * .06 ** k, .6) * (T(.34) / .34) ** 1.5 * .55
    avant = mix(D, (0, vent, 1), (0, etoile, 2.1), (2.28, aspire, 1.5), (0, sparkle(cristal, 2.4, 26, 86, .1, .16), 1))
    avant *= 1 - lis((t - 2.57) / .05)                     # vrai silence jusqu'à l'explosion (2,80 s)
    # 2. l'explosion : coup grave, souffle qui s'assombrit, accord de ré qui s'ouvre
    d = 3.2; q = T(d); feu = sum(band(noise(d), lo, hi) * np.exp(-q * k) * g for lo, hi, k, g in ((60, 400, 1.7, 2.2), (300, 1500, 2.8, 1.0), (1200, 5000, 6.5, .55))) * np.minimum(1, q / .008)
    boum = mix(D, (2.80, grave(3.0, 105, 36.7, 1.35), .85), (2.80, feu, .75), (2.84, choir([50, 57, 62, 66, 69, 74], 3.0, .12), .75), (2.95, sparkle(cristal, 2.2, 30, 88, 0, .13), 1))
    boum *= 1 - .42 * np.exp(-np.maximum(t - 2.80, 0) / .16)      # adoucit le tout premier choc : le corps de l'explosion peut être plus fort, sans saturer
    # 3. les débris reviennent, puis la carte se forme : notes qui montent dans la gamme, de plus en plus serrées
    retour = sweep(1.0, lambda k: 350 + 2600 * k ** 2, .7) * (T(1.0) ** 2.2) * np.minimum(1, (1.0 - T(1.0)) * 14) * .34
    gamme = [62, 66, 69, 74, 76, 78, 81, 83, 86, 88, 90, 93, 95, 98]; quand = 4.15 + 1.72 * (np.arange(14) / 13) ** .82
    v = T(1.85); nappe = pad([50, 57, 62, 66, 69], 1.85, .9, .10, 7) * lis(v / 1.7)
    forme = mix(D, (3.25, retour, 1), (4.12, nappe, .55), *[(s, cristal(m(n)), .20 + .012 * i) for i, (s, n) in enumerate(zip(quand, gamme))])
    x = verb(avant, 1.2, .16)[:len(t)] * (1 - lis((t - 2.60) / .10)) + verb(boum + forme, 2.4, .22)[:len(t)]
    x = band(x, 28, 14000) * (1 - .86 * lis((t - 5.92) / .16)) * (1 - lis((t - 6.4) / .95))   # la place est libre pour le son de révélation (6,0 s)
    x[int(2.70 * SR):int(2.795 * SR)] = 0
    return x / np.abs(x).max() * .78

if __name__ == '__main__':
    if sys.argv[2:] == ['supernova']:                       # python Tools/Sons/make.py Assets/Audio/Sfx supernova
        with wave.open(os.path.join(sys.argv[1], 'Cristal_supernova.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((supernova() * 32767).astype('<i2').tobytes())
        sys.exit()
    out = sys.argv[1]; which = sys.argv[2:] or ['cristal', 'cockpit', 'cinema', 'matiere', 'retro', 'actuel']; os.makedirs(out, exist_ok=True)
    for name in which:
        bank = actuel(out) if name == 'actuel' else globals()[name]()
        assert set(bank) == set(LEVEL), (name, set(LEVEL) ^ set(bank))
        for k, x in bank.items():
            y = finish(x if name == 'actuel' else phone(x), LEVEL[k]); assert np.isfinite(y).all() and np.abs(y).max() <= .97, (name, k)
            with wave.open(os.path.join(out, name + '_' + k + '.wav'), 'wb') as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
        print(name, len(bank), 'sons', round(sum(len(x) for x in bank.values()) / SR), 's')
