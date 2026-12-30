"""Texture ripetibili per l'esterno: asfalto, vernici consumate, pannello di facciata, cemento, prato, rete. Tutte originali, calcolate."""
import os, sys, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
OUT = os.environ.get("QZ_USCITA", "/home/user/lav/out") + "/Esterno"; os.makedirs(OUT, exist_ok=True); R = np.random.RandomState(5)
def onde(T, basso, alto, b=1.6, seme=0):
    """Rumore che si ripete senza giunte: banda di frequenze (cicli per tessera)."""
    r = np.random.RandomState(seme); f = np.hypot(np.fft.fftfreq(T)[:, None] * T, np.fft.rfftfreq(T)[None] * T); a = np.where((f >= basso) & (f <= alto), 1 / np.maximum(f, 1) ** b, 0)
    x = np.fft.irfft2(a * np.exp(2j * np.pi * r.rand(*f.shape)), (T, T)); x = (x - x.mean()) / x.std(); return x
sf = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mix = lambda a, b, k: a + (b - a) * k[..., None]
col = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
def salva(n, c, h, passo, ruv, met=0, occ=None, alfa=None):
    T = c.shape[0]; gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2 / passo; gy = -(np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2 / passo; N = np.dstack([-gx, -gy, np.ones_like(h)]); N /= np.linalg.norm(N, axis=2, keepdims=True)
    f = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype("uint8")); c = np.dstack([c, alfa]) if alfa is not None else c; f(c).save(f"{OUT}/{n}_Colore.png", optimize=True); f(N * .5 + .5).save(f"{OUT}/{n}_Normali.png", optimize=True)
    u = np.ones((T, T)); f(np.dstack([u * met, u if occ is None else occ, u * 0, 1 - np.clip(u * ruv, 0, 1)])).save(f"{OUT}/{n}_Maschera.png", optimize=True)
def asfalto(T, L=4.):
    p = L / T; g = onde(T, 40, T / 2.2, .25, 1); g2 = onde(T, 90, T / 2, 0, 2); gr = onde(T, 1, 14, 1.3, 3); st = sf(g, .7, 1.7); sc = sf(-g, .5, 1.6)
    c = np.ones((T, T, 1)) * col("#6b6c6c"); c = c * (1 + .06 * gr + .035 * g2)[..., None]; c = mix(c, col("#908e88"), st * .55); c = mix(c, col("#3c3d3f"), sc * .6); m = sf(onde(T, 1, 9, 1.8, 4), 1.1, 2.3); c = mix(c, col("#4a4a4a"), m * .45)
    z = onde(T, 2, 40, 1.35, 5); cr = np.exp(-(z / .018) ** 2) * sf(onde(T, 1, 5, 1.5, 6), .5, 1.3); c = mix(c, col("#2c2d2e"), cr * .8); h = g * .0011 - cr * .004; return np.clip(c, 0, 1), h, .86 + .05 * g2 - m * .12, p, g, cr
def vernici(T):
    c, h, r, p, g, cr = asfalto(T); salva("Asfalto", c, h, p, r); f = lambda a: a[:T // 2, :T // 2]
    usura = onde(T, 2, 60, 1.1, 8); fine = onde(T, 60, T / 2.2, .3, 9); k = 1 - np.clip(sf(usura + .55 * fine - .35 * g, 1.15, 2.1) + cr * .9 + sf(-g, 1.4, 2.2) * .7, 0, 1); spor = sf(onde(T, 1, 12, 1.5, 10), -.4, 2)
    for n, h_ in (("Vernice_Verde", "#2f7d55"), ("Vernice_Gialla", "#d9ac1c"), ("Vernice_Bianca", "#dcdcd5")):
        v = col(h_) * (1 + .05 * fine)[..., None]; v = mix(v, v * .72 + col("#5a564e") * .12, spor * .75); salva(n, mix(c, v, k * .96), h * (1 - .55 * k) + k * .0006, p, r * (1 - k) + .58 * k)
def pannello(T=1024, L=2.):
    """Pannello sandwich grecato verticale, 2 x 2 m."""
    p = L / T; x = (np.arange(T) + .5) * p; m = np.mod(x, .25); prof = sf(m, .02, .045) * (1 - sf(m, .155, .18)); prof = prof * .022; gi = np.exp(-(np.minimum(np.mod(x, 1.), 1 - np.mod(x, 1.)) / .004) ** 2); H = np.tile(prof - gi * .006, (T, 1)); fi = onde(T, 20, 300, .5, 11)
    st = onde(T, 1, 60, 1.2, 12); st = np.real(np.fft.ifft(np.fft.fft(st, axis=0) * np.exp(-(np.fft.fftfreq(T)[:, None] * T / 6) ** 2), axis=0)); st = (st - st.mean()) / st.std(); c = np.ones((T, T, 1)) * col("#c3c9cc"); c = c * (1 + .012 * fi)[..., None]; c = mix(c, col("#8b8d88"), sf(st, .6, 2.6) * .30); oc = 1 - .28 * np.tile(1 - prof / .022, (T, 1)); c = c * (.90 + .10 * oc)[..., None]
    y = np.arange(T) * p; vi = np.zeros((T, T))
    for yy in (.5, 1.5):
        for xx in np.arange(.1, 2, .5): vi = np.maximum(vi, np.exp(-(np.hypot(x[None] - xx, y[:, None] - yy) / .008) ** 4))
    c = mix(c, col("#7f8386"), vi * .9); salva("Pannello_Facciata", c, H + vi * .004, p, .42 + .04 * fi + sf(st, .6, 2.6) * .15, .0, oc)
def cemento(T=512, L=2.):
    p = L / T; g = onde(T, 20, T / 2.2, .6, 21); n = onde(T, 1, 20, 1.3, 22); b = sf(onde(T, 30, 80, .2, 23), 2.3, 2.9); c = np.ones((T, T, 1)) * col("#97968f"); c = c * (1 + .05 * n + .03 * g)[..., None]; c = mix(c, col("#5e5d58"), b * .7); c = mix(c, col("#6f6e66"), sf(onde(T, 1, 8, 1.6, 24), .6, 2.2) * .5); salva("Cemento_Esterno", c, g * .0008 - b * .004, p, .88)
def prato(T=1024, L=4.):
    p = L / T; f = onde(T, 60, T / 2.1, .2, 31); f2 = np.real(np.fft.ifft(np.fft.fft(f, axis=0) * np.exp(-(np.fft.fftfreq(T)[:, None] * T / 130) ** 2), axis=0)); f2 /= f2.std(); n = onde(T, 1, 16, 1.2, 32); c = np.ones((T, T, 1)) * col("#566436"); c = mix(c, col("#8a8a55"), sf(f2, .2, 2.2) * .6); c = mix(c, col("#2b361b"), sf(-f2, .2, 2) * .75); c = c * (1 + .10 * n)[..., None]; c = mix(c, col("#7b6f4c"), sf(onde(T, 1, 7, 1.4, 33), .9, 2.2) * .5); salva("Prato", c, f2 * .006, p, .95)
def rete(T=256, L=.4):
    """Pannello di rete elettrosaldata: maglia 5 x 20 cm, fili di 5 mm. Alfa a taglio."""
    p = L / T; x = (np.arange(T) + .5) * p; y = x[:, None]; dx = np.abs(np.mod(x + .025, .05) - .025)[None]; dy = np.abs(np.mod(y + .1, .2) - .1); f = np.minimum(dx * np.ones((T, 1)), dy * np.ones((1, T))); a = sf(f, .0042, .0026); h = np.sqrt(np.maximum(.0032 ** 2 - f ** 2, 0)); c = np.ones((T, T, 1)) * col("#4d5b52"); salva("Rete_Recinzione", c, h * .6, p, .45, 0, None, a)
if __name__ == "__main__": vernici(1024); pannello(); cemento(); prato(); rete(); print("ok")
