# Musique de fond de Supernova TCG : nappes spatiales douces qui bouclent sans coupure.
# Python + numpy seulement. Usage : python -I Tools/Music/make_music.py <fichier.wav>
# Puis copier le fichier fini dans Assets/Audio/Music/ (Unity n'aime pas les fichiers à moitié écrits).
# Pour changer l'ambiance : CHORDS (accords), SECONDS_PER_CHORD, les volumes en bas de render().
import sys, wave
import numpy as np

SR = 44100
SECONDS_PER_CHORD = 12.0
FADE = 4.5            # fondu entre deux accords (secondes)
TAIL = 9.0            # traîne de la réverbération (repliée au début : la boucle est parfaite)
rng = np.random.default_rng(42)

def midi(n): return 440.0 * 2 ** ((n - 69) / 12)

# Accords (notes MIDI) : ambiance « espace », lumineuse et un peu mystérieuse (ré lydien / si mineur)
CHORDS = [
    [50, 57, 61, 64, 66],      # Dmaj9
    [47, 54, 57, 62, 64],      # Bm11
    [43, 50, 54, 61, 62],      # Gmaj7(#11)
    [52, 55, 59, 62, 66],      # Em9
    [50, 57, 61, 64, 69],      # Dmaj9 (ouvert)
    [42, 54, 57, 61, 64],      # F#m7
    [43, 55, 59, 62, 69],      # Gmaj9
    [45, 57, 62, 64, 66],      # A6sus
]
L = int(len(CHORDS) * SECONDS_PER_CHORD * SR)
N = L + int(TAIL * SR)
out = np.zeros((N, 2))

def pad_note(freq, n, phase_seed):
    t = np.arange(n) / SR
    left = np.zeros(n); right = np.zeros(n)
    for d, pan in ((-6, 0.2), (0, 0.5), (6, 0.8)):          # 3 voix légèrement désaccordées
        f = freq * 2 ** (d / 1200)
        lfo = 0.5 + 0.5 * np.sin(2 * np.pi * (0.05 + 0.02 * pan) * t + phase_seed)   # « filtre » qui s'ouvre et se ferme
        v = np.zeros(n)
        for h in range(1, 7):
            amp = (1.0 / h ** 1.6) * (1.0 if h == 1 else 0.35 + 0.65 * lfo)
            v += amp * np.sin(2 * np.pi * f * h * t + rng.uniform(0, 2 * np.pi))
        left += v * np.cos(pan * np.pi / 2); right += v * np.sin(pan * np.pi / 2)
    return left, right

def envelope(n, fade_n):
    e = np.ones(n)
    ramp = 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, fade_n))
    e[:fade_n] = ramp; e[-fade_n:] = ramp[::-1]
    return e

def render():
    seg = int((SECONDS_PER_CHORD + FADE) * SR)
    fade_n = int(FADE * SR)
    for i, chord in enumerate(CHORDS):
        start = int(i * SECONDS_PER_CHORD * SR)
        env = envelope(seg, fade_n)
        for j, note in enumerate(chord):
            l, r = pad_note(midi(note + 12 if note < 48 else note), seg, i + j)
            out[start:start + seg, 0] += l * env * 0.11
            out[start:start + seg, 1] += r * env * 0.11
        # basse douce (fondamentale, une octave en dessous)
        t = np.arange(seg) / SR
        b = np.sin(2 * np.pi * midi(chord[0] - 12) * t) * env * 0.22
        out[start:start + seg, 0] += b; out[start:start + seg, 1] += b

    # Clochettes lointaines : notes de l'accord en cours, au hasard
    t = 0.8
    while t < L / SR - 1:
        chord = CHORDS[int(t // SECONDS_PER_CHORD)]
        note = rng.choice(chord[1:]) + 12 * rng.integers(1, 3)
        f = midi(note)
        n = int(3.5 * SR); s = int(t * SR)
        tt = np.arange(n) / SR
        bell = (np.sin(2 * np.pi * f * tt) + 0.25 * np.sin(2 * np.pi * f * 2.76 * tt) * np.exp(-tt * 3)) * np.exp(-tt * 1.4) * np.minimum(1, tt * 200)
        pan = rng.uniform(0.15, 0.85); amp = rng.uniform(0.05, 0.11)
        out[s:s + n, 0] += bell * amp * np.cos(pan * np.pi / 2)
        out[s:s + n, 1] += bell * amp * np.sin(pan * np.pi / 2)
        t += rng.uniform(0.9, 2.6)

def reverb(x):
    n = int(4.0 * SR)
    tt = np.arange(n) / SR
    wet = np.zeros_like(x)
    size = 1 << int(np.ceil(np.log2(len(x) + n)))
    for c in range(2):
        ir = rng.standard_normal(n) * np.exp(-tt * 1.6)
        ir = np.convolve(ir, np.ones(8) / 8, mode="same")    # un peu plus sourde
        ir[:int(0.02 * SR)] *= np.linspace(0, 1, int(0.02 * SR))
        ir /= np.sqrt(np.sum(ir ** 2))
        y = np.fft.irfft(np.fft.rfft(x[:, c], size) * np.fft.rfft(ir, size), size)
        wet[:, c] = y[:len(x)]
    return x * 0.7 + wet * 0.55

render()
mix = reverb(out)
mix[:N - L] += mix[L:]          # la fin (traîne) est repliée sur le début : boucle sans coupure
mix = mix[:L]
mix /= np.max(np.abs(mix)) / 0.7
data = (mix * 32767).astype(np.int16)
with wave.open(sys.argv[1], "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(data.tobytes())
print("ok", round(L / SR, 1), "s")
