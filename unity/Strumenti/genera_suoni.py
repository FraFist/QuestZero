"""Genera i suoni del magazzino in Assets/QuestZero/Suoni (fuoco e getti stanno in genera_effetti.py).

Uso, dalla radice del repository: python3 unity/Strumenti/genera_suoni.py [cartella]   (servono numpy e scipy)

Quasi tutto è calcolato qui. Tosse e passi sono registrazioni libere: si rifanno solo dando la cartella con i pacchetti
Ubuntu "scratch" e "cdogs-sdl-data" già estratti (dpkg-deb -x) e ffmpeg installato. Fonti e licenze in Suoni/LEGGIMI.md.
"""
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np
from scipy.signal import resample_poly

FUORI = Path(__file__).resolve().parents[1] / "Assets/QuestZero/Suoni"
HZ = 24000
caso = np.random.default_rng(11)


def tempo(sec):
    return np.arange(int(HZ * sec)) / HZ


def bianco(sec):
    return caso.standard_normal(int(HZ * sec))


def filtra(s, basso, alto, morbido=0.3):
    """Passa banda in frequenza: un segmento intero si ripete senza scatti."""
    f = np.log2(np.maximum(np.fft.rfftfreq(len(s), 1 / HZ), 1))
    w = np.clip((f - np.log2(basso)) / morbido + 0.5, 0, 1) * np.clip((np.log2(alto) - f) / morbido + 0.5, 0, 1)
    return np.fft.irfft(np.fft.rfft(s) * w, len(s))


def rumore(sec, basso, alto):
    s = filtra(bianco(sec), basso, alto)
    return s / s.std()


def seno(f, t, fase=0.0):
    return np.sin(2 * np.pi * f * t + fase)


def curva(sec, *punti):
    """Volume a tratti: coppie (secondo, valore)."""
    return np.interp(tempo(sec), [p[0] for p in punti], [p[1] for p in punti])


def onda(sec, giri, quanto):
    """Volume che ondeggia e si ricollega alla fine."""
    t = tempo(sec) / sec
    return 1 + quanto * sum(np.sin(2 * np.pi * (t * k + caso.random())) for k in giri) / len(giri)


def aggiungi(s, dove, pezzo, quanto=1.0):
    i = int(dove * HZ)
    n = min(len(pezzo), len(s) - i)
    if n > 0:
        s[i:i + n] += pezzo[:n] * quanto


def aggiungi_in_giro(s, dove, pezzo, quanto=1.0):
    """Come aggiungi, ma la coda che esce rientra dall'inizio: per i suoni che si ripetono."""
    i = (np.arange(len(pezzo)) + int(dove * HZ)) % len(s)
    np.add.at(s, i, pezzo * quanto)


def colpo(frequenze, cala, sec, scocco=0.3, banda=(800, 8000)):
    """Un oggetto battuto: risonanze che si spengono, le più acute per prime, più lo scocco dell'urto."""
    t = tempo(sec)
    s = sum(seno(f, t, caso.uniform(0, 6)) * np.exp(-t * cala * (f / frequenze[0]) ** 0.5) / (i + 1) ** 0.5
            for i, f in enumerate(frequenze))
    s = s / np.abs(s).max() + scocco * rumore(sec, *banda) * np.exp(-t * 180) / 2
    return s * np.minimum(1, t / 0.0015)


def tonfo(f, cala, sec):
    """Colpo sordo che scende di tono."""
    t = tempo(sec)
    return np.sin(2 * np.pi * f * (t + 0.25 * (1 - np.exp(-t * 30)) / 30)) * np.exp(-t * cala) * np.minimum(1, t / 0.002)


def scrivi(nome, s, picco, ciclo=False):
    s = s - s.mean()
    if not ciclo:
        n = min(int(HZ * 0.004), len(s) // 4)
        s[:n] *= np.linspace(0, 1, n)
        s[-n:] *= np.linspace(1, 0, n)
    s = s / np.abs(s).max() * picco
    with wave.open(str(FUORI / f"{nome}.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(HZ)
        f.writeframes((s * 32767).astype("<i2").tobytes())


# --- Telefono: toni della rete italiana, nella banda stretta di una cornetta ---

def telefono():
    def tono(sec, *f):
        t = tempo(sec)
        return sum(seno(x, t) for x in f) * np.minimum(1, np.minimum(t, sec - t) / 0.006)

    def vuoto(sec):
        return np.zeros(int(HZ * sec))

    fruscio = 0.012
    scrivi("telefono-tasto", tono(0.12, 770, 1336), 0.4)
    libero = np.concatenate([tono(1, 425), vuoto(0.4)])
    scrivi("telefono-libero", libero + fruscio * rumore(1.4, 300, 3400), 0.4)
    occupato = np.concatenate([tono(0.5, 425), vuoto(0.5)] * 2)
    scrivi("telefono-occupato", occupato, 0.4, ciclo=True)
    inesistente = np.concatenate([tono(0.33, 950), tono(0.33, 1400), tono(0.33, 1800), vuoto(0.1)])
    scrivi("telefono-inesistente", inesistente, 0.35)
    # Linea che cade: un attimo di scariche, lo scatto, poi il tono veloce.
    scariche = rumore(0.22, 300, 3400) * (caso.random(int(HZ * 0.22)) > 0.4) * 0.35
    caduta = np.concatenate([scariche, filtra(colpo([900, 1700, 2600], 60, 0.08, 0.8), 300, 3400), vuoto(0.35)]
                            + [tono(0.2, 425), vuoto(0.2)] * 5)
    scrivi("telefono-caduta", caduta, 0.45)
    chiudi = np.zeros(int(HZ * 0.16))
    aggiungi(chiudi, 0, colpo([1500, 2900], 90, 0.1, 0.6))
    aggiungi(chiudi, 0.05, colpo([900, 2100], 80, 0.1, 0.5), 0.6)
    scrivi("telefono-chiudi", chiudi, 0.4)


# --- Oggetti ---

def oggetti():
    s = np.zeros(int(HZ * 0.4))
    aggiungi(s, 0, colpo([1100, 2300, 3700], 55, 0.2, 0.9))
    for _ in range(9):  # il vetrino scricchiola
        f = caso.uniform(3000, 6500)
        aggiungi(s, 0.015 + caso.random() * 0.09, colpo([f, f * 1.6], 110, 0.08, 0.4, (3000, 11000)), caso.uniform(0.15, 0.4))
    aggiungi(s, 0.13, colpo([700, 1500], 70, 0.15, 0.6), 0.7)
    scrivi("allarme-vetrino", s, 0.6)

    s = np.zeros(int(HZ * 0.7))
    aggiungi(s, 0, colpo([1300, 2600], 70, 0.12, 0.8), 0.7)  # serratura
    cigolio = sum(seno(1, np.cumsum(410 * k + 45 * k * np.sin(tempo(0.45) * 9)) / HZ) / k for k in (1, 2, 3, 5))
    aggiungi(s, 0.12, cigolio * curva(0.45, (0, 0), (0.1, 1), (0.35, 0.6), (0.45, 0)), 0.07)
    aggiungi(s, 0.52, colpo([240, 530, 890, 1450], 28, 0.18, 0.4), 0.6)
    scrivi("quadro-sportello", s, 0.5)

    s = np.zeros(int(HZ * 0.45))
    aggiungi(s, 0, colpo([1900, 3100], 90, 0.08, 0.6), 0.3)
    aggiungi(s, 0.07, colpo([320, 760, 1350, 2400], 30, 0.35, 0.9))
    aggiungi(s, 0.07, tonfo(110, 25, 0.3), 0.8)
    scrivi("quadro-leva", s, 0.75)

    s = np.zeros(int(HZ * 0.3))
    aggiungi(s, 0, rumore(0.09, 500, 3500) * curva(0.09, (0, 0), (0.07, 0.35), (0.09, 0)), 0.4)
    aggiungi(s, 0.09, colpo([620, 1400, 2300], 60, 0.2, 0.8))
    scrivi("spina-corrente", s, 0.5)

    sec = 0.7
    grana = rumore(sec, 250, 4500) * (0.5 + 0.5 * np.abs(rumore(sec, 8, 60)))
    s = grana * curva(sec, (0, 0), (0.08, 0.8), (0.4, 0.5), (0.6, 0)) * 0.4
    aggiungi(s, 0.5, tonfo(130, 32, 0.2), 1.6)
    aggiungi(s, 0.5, rumore(0.15, 200, 1800) * np.exp(-tempo(0.15) * 45), 0.6)
    scrivi("scatola", s, 0.5)

    s = np.zeros(int(HZ * 0.35))
    raschio = rumore(0.16, 300, 2500) * (0.6 + 0.4 * np.sign(seno(70, tempo(0.16)))) * curva(0.16, (0, 0), (0.04, 1), (0.16, 0.3))
    aggiungi(s, 0, raschio, 0.3)
    aggiungi(s, 0.17, colpo([480, 1150, 1900], 65, 0.17, 0.6))
    scrivi("cuneo", s, 0.45)

    sec = 0.3
    scrivi("pennarello", rumore(sec, 1800, 7500) * (0.6 + 0.4 * seno(17, tempo(sec)))
           * curva(sec, (0, 0), (0.03, 1), (0.12, 0.7), (0.15, 0.1), (0.18, 1), (0.3, 0)), 0.3)

    sec = 0.55
    s = rumore(sec, 1500, 10000) * 0.12 * curva(sec, (0, 0), (0.1, 1), (0.4, 0.5), (0.55, 0))
    for _ in range(26):  # la carta scrocchia
        aggiungi(s, caso.random() * 0.45, rumore(0.012, 1500, 10500) * np.exp(-tempo(0.012) * 300), caso.uniform(0.2, 0.9))
    scrivi("foglio", s, 0.35)

    sec = 0.55
    s = rumore(sec, 500, 7000) * curva(sec, (0, 0), (0.02, 1), (0.12, 0.45), (0.35, 0.12), (0.55, 0))
    scrivi("estintore-sbuffo", s, 0.45)

    sec = 1.3  # l'aria che si accende: cresce, poi rotola via
    giu = filtra(bianco(sec), 35, 220)
    s = giu / giu.std() * curva(sec, (0, 0), (0.12, 1), (0.35, 0.7), (1.3, 0)) \
        + rumore(sec, 250, 2600) * 0.45 * curva(sec, (0, 0), (0.1, 1), (0.3, 0.35), (0.9, 0), (1.3, 0))
    scrivi("vampata", s, 0.8)


# --- Porte ---

def porte():
    s = np.zeros(int(HZ * 1.1))
    aggiungi(s, 0, colpo([420, 980, 1700, 2900], 38, 0.3, 0.9))  # maniglione
    aggiungi(s, 0.09, colpo([650, 1500], 60, 0.2, 0.6), 0.6)
    aggiungi(s, 0.1, rumore(0.9, 90, 700) * curva(0.9, (0, 0), (0.25, 1), (0.9, 0)), 0.12)
    scrivi("porta-apre", s, 0.55)

    s = np.zeros(int(HZ * 1.3))
    aggiungi(s, 0, rumore(0.3, 90, 900) * curva(0.3, (0, 0), (0.28, 1), (0.3, 0.4)), 0.12)
    aggiungi(s, 0.28, tonfo(72, 9, 0.9), 1)
    aggiungi(s, 0.28, colpo([155, 262, 415, 690, 1120], 11, 0.9, 0.7, (300, 4000)), 0.55)
    aggiungi(s, 0.34, colpo([1200, 2500], 70, 0.15, 0.7), 0.35)  # scrocco
    scrivi("porta-chiude", s, 0.8)

    sec = 2  # serranda a motore: ronzio e lamelle che passano nella guida
    t = tempo(sec)
    s = 0.25 * sum(seno(50 * k, t, k) / k for k in (1, 2, 3, 4, 6)) + 0.1 * rumore(sec, 200, 2500) * onda(sec, [3, 7], 0.3)
    for i in range(22):
        f = caso.uniform(330, 420)
        aggiungi_in_giro(s, i * sec / 22 + caso.uniform(0, 0.012), colpo([f, f * 2.3, f * 4.1, f * 6.7], 45, 0.16, 0.6), caso.uniform(0.35, 0.6))
    scrivi("serranda-corsa", s, 0.6, ciclo=True)

    s = np.zeros(int(HZ * 1.1))
    aggiungi(s, 0, tonfo(85, 13, 0.7), 0.9)
    for d, q in ((0, 1), (0.05, 0.5), (0.11, 0.3), (0.2, 0.15)):
        aggiungi(s, d, colpo([210, 390, 720, 1300, 2300], 13, 0.8, 0.8), q * 0.7)
    scrivi("serranda-fine", s, 0.75)

    s = np.zeros(int(HZ * 1.6))  # pugni su una porta di metallo, senza voce
    for d, q in ((0, 0.8), (0.24, 1), (0.47, 0.9), (0.92, 0.85), (1.13, 1)):
        aggiungi(s, d, tonfo(95, 24, 0.4), q)
        aggiungi(s, d, colpo([170, 310, 520], 20, 0.45, 0.5, (200, 2200)), q * 0.5)
    scrivi("collega-bussa", s, 0.7)


# --- Montacarichi ---

def montacarichi():
    sec = 2
    t = tempo(sec)
    s = sum(seno(50 * k, t, k) * a for k, a in ((1, 0.8), (2, 1), (3, 0.35), (4, 0.4), (6, 0.2), (12, 0.06))) * onda(sec, [2, 5], 0.12) \
        + 0.22 * rumore(sec, 80, 900) * onda(sec, [3, 8], 0.25)
    scrivi("montacarichi-motore", s, 0.5, ciclo=True)
    sec = 1.1  # quanto dura la corsa delle porte
    s = (0.5 * rumore(sec, 120, 1500) + 0.3 * seno(100, tempo(sec))) * curva(sec, (0, 0), (0.12, 1), (0.9, 0.8), (1.02, 0), (1.1, 0)) * 0.35
    aggiungi(s, 0.97, colpo([230, 520, 980], 35, 0.13, 0.8), 0.9)
    scrivi("montacarichi-porte", s, 0.55)
    t = tempo(1.4)
    scrivi("montacarichi-arrivo", (seno(784, t) + 0.35 * seno(1568, t) + 0.15 * seno(2352, t)) * np.exp(-t * 4) * np.minimum(1, t / 0.004), 0.4)
    s = np.zeros(int(HZ * 1.6))  # strappo, colpo, motore che si spegne
    t = tempo(1.1)
    giu = 2 * np.pi * np.cumsum(100 * np.exp(-t * 2.2)) / HZ
    aggiungi(s, 0.12, (np.sin(giu) + 0.5 * np.sin(2 * giu)) * np.exp(-t * 2.5), 0.45)
    aggiungi(s, 0.1, tonfo(60, 8, 1), 1)
    aggiungi(s, 0.1, colpo([180, 340, 610, 1100], 14, 0.9, 0.9), 0.6)
    aggiungi(s, 0.42, colpo([260, 480], 22, 0.5, 0.5), 0.3)
    scrivi("montacarichi-blocco", s, 0.75)


# --- Vigili del Fuoco ---

def vigili():
    # Due note alternate da tromba. Un giro dura 1,2 s: ogni nota fa un numero intero di onde, quindi si ripete pulita.
    mezzo = 0.6
    t = tempo(2 * mezzo)
    alta = np.clip(np.minimum(t - mezzo, 2 * mezzo - t) / 0.012 + 0.5, 0, 1)
    s = 0
    for f, quota in ((390, 1 - alta), (660, alta)):
        s = s + quota * sum(seno(f * k, t) * a for k, a in ((1, 0.7), (2, 1), (3, 0.8), (4, 0.5), (5, 0.35), (6, 0.2), (8, 0.1)))
    scrivi("vigili-sirena", np.tanh(s), 0.6, ciclo=True)

    sec = 2  # diesel: 30 scoppi al secondo, uno su sei più forte
    s = 0.12 * rumore(sec, 60, 1800) * onda(sec, [4, 9], 0.2)
    for i in range(60):
        aggiungi_in_giro(s, i * sec / 60 + caso.uniform(0, 0.0012), tonfo(68, 38, 0.14), (1.15 if i % 6 == 0 else 0.85) * caso.uniform(0.9, 1.1))
        aggiungi_in_giro(s, i * sec / 60, rumore(0.03, 400, 3200) * np.exp(-tempo(0.03) * 150), 0.13)
    scrivi("vigili-motore", s, 0.6, ciclo=True)

    sec = 1.5
    s = rumore(sec, 900, 9000) * curva(sec, (0, 0), (0.03, 1), (0.35, 0.6), (0.4, 0.05), (0.6, 0.05), (0.63, 0.7), (1.5, 0))
    scrivi("vigili-freno", s, 0.55)


# --- Fondo ---

def ambiente():
    sec = 8
    t = tempo(sec)
    s = rumore(sec, 45, 400) * onda(sec, [1, 3], 0.15) + 0.25 * rumore(sec, 400, 2500) \
        + 0.35 * seno(100, t) + 0.15 * seno(200, t) + 0.05 * seno(300, t)
    scrivi("ambiente-magazzino", s, 0.4, ciclo=True)
    s = rumore(sec, 60, 600) * onda(sec, [1, 2, 3], 0.5) + 0.2 * rumore(sec, 600, 3000) * onda(sec, [2, 3, 5], 0.6)
    scrivi("ambiente-esterno", s, 0.4, ciclo=True)


# --- Registrazioni libere ---

def registrati(cartella):
    def leggi(percorso):
        dati = subprocess.run(["ffmpeg", "-v", "error", "-i", str(percorso), "-ac", "1", "-ar", str(HZ), "-f", "f32le", "-"],
                              check=True, capture_output=True).stdout
        return np.frombuffer(dati, "<f4").astype(float)

    def trova(fine):
        return next(p for p in sorted(cartella.rglob(Path(fine).name)) if str(p).endswith(fine))

    def tono(s, su):
        """Più acuto e più breve se su > 1: così lo stesso colpo di tosse non torna mai uguale."""
        return resample_poly(s, 100, round(100 * su))

    for nome, file, taglio in (("grave", "Human/Cough-male.wav", 0.36), ("acuta", "Human/Cough-female.wav", 0.34)):
        s = leggi(trova(file))
        s = s / np.abs(s).max()
        primo, secondo = s[:int(HZ * taglio)].copy(), s[int(HZ * (taglio - 0.03)):].copy()
        for p in (primo, secondo):
            p[-480:] *= np.linspace(1, 0, 480)
            p[:120] *= np.linspace(0, 1, 120)
        if nome == "acuta":
            primo = primo[int(HZ * 0.1):]
        versioni = (
            ((0, s, 1, 1),),
            ((0, s, 0.95, 1), (0.95, secondo, 1.04, 0.8)),
            ((0, primo, 1.05, 0.8), (0.42, s, 0.97, 1), (1.4, secondo, 0.93, 0.6)),
        )
        for i, v in enumerate(versioni, 1):
            fuori = np.zeros(int(HZ * 2.4))
            for quando, pezzo, su, quanto in v:
                aggiungi(fuori, quando, tono(pezzo, su), quanto)
            fine = np.nonzero(np.abs(fuori) > 0.004)[0][-1] + 480
            scrivi(f"tosse-{nome}-{i}", filtra(fuori[:fine], 90, 9000), 0.7)

    for nome, da, quanti in (("cemento", "tile", 6), ("metallo", "metal", 6)):
        for i in range(quanti):
            s = leggi(trova(f"footsteps/{da}/{i}.ogg"))
            scrivi(f"passo-{nome}-{i + 1}", filtra(s, 60, 9000), 0.5)


if __name__ == "__main__":
    FUORI.mkdir(parents=True, exist_ok=True)
    for gruppo in (telefono, oggetti, porte, montacarichi, vigili, ambiente):
        gruppo()
    if len(sys.argv) > 1:
        registrati(Path(sys.argv[1]))
