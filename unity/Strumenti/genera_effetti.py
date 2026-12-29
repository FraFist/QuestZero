"""Genera texture e suoni di fuoco, fumo ed estinguenti. Nessun file esterno: tutto calcolato qui, senza licenze da citare.

Uso, dalla radice del repository: python3 unity/Strumenti/genera_effetti.py   (servono numpy e Pillow)
"""
import wave
from pathlib import Path

import numpy as np
from PIL import Image

FUORI = Path(__file__).resolve().parents[1] / "Assets/QuestZero/Incendio"
caso = np.random.default_rng(7)
HZ = 24000


def rumore(n, passi, ottave=4, seme=0, periodico=True):
    """Rumore morbido da 0 a 1, ripetibile ai bordi."""
    r = np.random.default_rng(seme)
    tot, peso, somma = np.zeros((n, n)), 1.0, 0.0
    for o in range(ottave):
        k = passi * 2 ** o
        g = r.random((k, k))
        x = np.arange(n) * k / n
        i = x.astype(int)
        f = x - i
        f = f * f * (3 - 2 * f)
        j = (i + 1) % k
        fy, fx = f[:, None], f[None, :]
        tot += peso * ((g[np.ix_(i, i)] * (1 - fx) + g[np.ix_(i, j)] * fx) * (1 - fy)
                       + (g[np.ix_(j, i)] * (1 - fx) + g[np.ix_(j, j)] * fx) * fy)
        somma += peso
        peso /= 2
    tot /= somma
    return (tot - tot.min()) / (tot.max() - tot.min())


def liscio(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def salva(nome, rgb, alfa):
    dati = np.dstack([np.broadcast_to(np.asarray(c, float), alfa.shape) for c in rgb] + [alfa])
    Image.fromarray((np.clip(dati, 0, 1) * 255).astype("uint8"), "RGBA").save(FUORI / "Texture" / f"{nome}.png", optimize=True)


def griglia(n):
    c = (np.arange(n) + 0.5) / n * 2 - 1
    x, y = np.meshgrid(c, -c)
    return x, y, np.hypot(x, y)


def fiamme(lato=128, celle=4):
    """Foglio 4x4: una lingua di fuoco che sale; l'ultimo fotogramma si ricollega al primo."""
    x, y, _ = griglia(lato)
    alto = (y + 1) / 2
    base = rumore(256, 4, 4, 11)
    fine = rumore(256, 8, 3, 12)
    foglio = np.zeros((lato * celle, lato * celle, 4))
    n = celle * celle
    for k in range(n):
        def leggi(t, sx, sy, giri):
            u = ((x * 0.5 + 0.5) * sx * 256).astype(int) % 256
            v = ((alto * sy - giri * k / n) * 256).astype(int) % 256
            return t[v, u]
        r1, r2 = leggi(base, 0.5, 0.45, 1), leggi(fine, 0.7, 0.5, 2)
        piega = (r1 - 0.5) * 0.75 * alto
        larga = 0.62 * np.power(np.clip(1 - alto, 0, 1), 0.65) * liscio(-0.05, 0.22, alto) + 0.02
        corpo = 1 - np.abs(x + piega) / larga
        forza = corpo + (r2 - 0.55) * (0.5 + 1.5 * alto)
        a = liscio(0.0, 0.75, forza) * liscio(0, 0.12, alto) * (1 - liscio(0.8, 0.98, alto))
        a *= 1 - liscio(0.85, 1.0, np.abs(x))
        caldo = liscio(0.35, 1.1, forza) * (1 - 0.6 * alto)
        q = np.dstack([np.ones_like(a), 0.32 + 0.58 * caldo, 0.04 + 0.5 * caldo ** 2, a])
        riga, col = divmod(k, celle)
        foglio[riga * lato:(riga + 1) * lato, col * lato:(col + 1) * lato] = q
    Image.fromarray((np.clip(foglio, 0, 1) * 255).astype("uint8"), "RGBA").save(FUORI / "Texture/fiamme.png", optimize=True)


def texture():
    x, y, r = griglia(256)
    n = rumore(256, 4, 5, 3)
    fumo = np.clip(1 - r - (n - 0.5) * 0.9, 0, 1)
    luce = 0.62 + 0.38 * n
    salva("fumo", [luce] * 3, liscio(0, 0.75, fumo) * (1 - liscio(0.75, 1, r)))

    n = rumore(512, 4, 5, 5)
    salva("strato_fumo", [0.7 + 0.3 * n] * 3, 0.55 + 0.45 * n)

    x, y, r = griglia(64)
    salva("punto", [1, 1, 1], (1 - liscio(0, 1, r)) ** 1.5)
    salva("goccia", [1, 1, 1], (1 - liscio(0.5, 0.95, r)) * (0.55 + 0.45 * liscio(0.2, 0.8, r)))

    x, y, r = griglia(256)
    n = rumore(256, 6, 4, 9)
    bordo = r + (n - 0.5) * 0.5
    salva("bruciato", [0.03 + 0.05 * n, 0.03 + 0.045 * n, 0.03 + 0.04 * n], 1 - liscio(0.45, 0.85, bordo))
    salva("pozza", [0.5 + 0.5 * n] * 3, 1 - liscio(0.78, 0.82, r + (n - 0.5) * 0.16))

    bolle = np.zeros((128, 128))
    x, y, r = griglia(128)
    for _ in range(140):
        cx, cy, rr = caso.uniform(-0.75, 0.75), caso.uniform(-0.75, 0.75), caso.uniform(0.05, 0.2)
        if np.hypot(cx, cy) > 0.75:
            continue
        d = np.hypot(x - cx, y - cy) / rr
        bolle = np.maximum(bolle, np.sqrt(np.clip(1 - d * d, 0, 1)) * (0.7 + 0.3 * caso.random()))
    salva("schiuma", [0.78 + 0.22 * bolle] * 3, liscio(0.05, 0.4, bolle))


# --- suoni ---

def filtra(s, basso, alto, morbido=0.25):
    """Passa banda in frequenza: su un segmento intero il risultato si ripete senza scatti."""
    f = np.fft.rfftfreq(len(s), 1 / HZ)
    lf = np.log2(np.maximum(f, 1))
    w = np.clip((lf - np.log2(basso)) / morbido + 0.5, 0, 1) * np.clip((np.log2(alto) - lf) / morbido + 0.5, 0, 1)
    return np.fft.irfft(np.fft.rfft(s) * w, len(s))


def bianco(sec):
    return caso.standard_normal(int(HZ * sec))


def onda(sec, armoniche, quanto):
    """Volume che ondeggia piano e si ricollega."""
    t = np.arange(int(HZ * sec)) / HZ / sec * 2 * np.pi
    return 1 + quanto * sum(np.sin(t * k + caso.uniform(0, 6.28)) / len(armoniche) for k in armoniche)


def scrivi(nome, s, picco=0.8):
    s = s / np.abs(s).max() * picco
    with wave.open(str(FUORI / "Suoni" / f"{nome}.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(HZ)
        f.writeframes((s * 32767).astype("<i2").tobytes())


def suoni():
    s = 5
    fuoco = filtra(bianco(s), 40, 260) * onda(s, [3, 5, 9], 0.5)
    fuoco = fuoco / fuoco.std() * 0.12
    for _ in range(85):
        lungo = int(HZ * caso.uniform(0.004, 0.03))
        p = caso.integers(0, len(fuoco) - lungo)
        fuoco[p:p + lungo] += bianco(1)[:lungo] * np.exp(-np.linspace(0, 7, lungo)) * caso.uniform(0.05, 0.45)
    scrivi("fuoco", filtra(fuoco, 30, 7000))
    scrivi("getto_polvere", filtra(bianco(2), 500, 6500) * onda(2, [5, 11], 0.15), 0.6)
    scrivi("getto_co2", filtra(bianco(2), 180, 9000) * onda(2, [3, 7], 0.1) + filtra(bianco(2), 90, 300) * 2.5, 0.7)
    scrivi("getto_schiuma", filtra(bianco(2), 300, 3200) * onda(2, [9, 17, 23], 0.35), 0.6)
    scrivi("getto_acqua", filtra(bianco(2), 700, 9000) * onda(2, [7, 13], 0.12) + filtra(bianco(2), 150, 500), 0.6)
    scrivi("vapore", filtra(bianco(2), 2500, 10000) * onda(2, [4, 9], 0.3), 0.5)
    t = np.arange(int(HZ * 0.45)) / HZ
    ronzio = np.sign(np.sin(2 * np.pi * 100 * t)) * 0.4 + filtra(bianco(0.45), 1500, 9000)
    scrivi("scarica", ronzio * np.exp(-t * 7), 0.6)
    t = np.arange(int(HZ * 0.18)) / HZ
    scrivi("spina", (np.sin(2 * np.pi * 2900 * t) + 0.6 * np.sin(2 * np.pi * 4300 * t) + 0.3 * bianco(0.18)) * np.exp(-t * 38), 0.6)
    t = np.arange(int(HZ * 0.5)) / HZ
    scrivi("valvola", filtra(bianco(0.5), 200, 2200) * np.abs(np.sin(2 * np.pi * 5 * t)) * np.minimum(1, (0.5 - t) * 12), 0.5)


for d in ("Texture", "Suoni"):
    (FUORI / d).mkdir(parents=True, exist_ok=True)
fiamme()
texture()
suoni()
