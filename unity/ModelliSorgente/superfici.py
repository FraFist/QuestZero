"""Superfici ripetibili di pavimento, muri, soffitto e segnaletica a terra. Uso: python superfici.py <cartella>
Colore (sRGB), Maschera (R metallo, G occlusione, A lucidita'), Normali (OpenGL). La striscia e i segni hanno la trasparenza nel Colore."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont
QUI = os.path.dirname(os.path.abspath(__file__)); D = sys.argv[1] if len(sys.argv) > 1 else "superfici"; rng = np.random.default_rng(7)


def rumore(h, w, scala, pot=2.0, sx=1.0, sy=1.0):
    """Rumore che si ripete senza giunta: spettro 1/f filtrato; scala = grandezza della macchia piu' larga, in frazione del lato."""
    fy = np.fft.fftfreq(h)[:, None] * h * sy; fx = np.fft.fftfreq(w)[None] * w * sx; f = np.sqrt(fx * fx + fy * fy); f0 = 1 / scala
    n = np.fft.ifft2(np.fft.fft2(rng.standard_normal((h, w))) * (1 / (1 + (f / f0) ** pot)) * (f > 0)).real; return n / n.std()


def lerp(a, b, t): return a + (b - a) * t
def cl(x, a=0., b=1.): return np.clip(x, a, b)
def col(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
def tinta(a, b, t): return lerp(col(a), col(b), cl(t)[..., None])


def salva(nome, colore, luc, alt, m_px, met=0., occ=1., alfa=None, forza=1.0):
    """alt = altezza in metri; m_px = metri per pixel."""
    h, w = luc.shape; o = lambda x: np.broadcast_to(x, (h, w))
    dx = (np.roll(alt, -1, 1) - np.roll(alt, 1, 1)) / (2 * m_px) * forza; dy = (np.roll(alt, -1, 0) - np.roll(alt, 1, 0)) / (2 * m_px) * forza
    n = np.stack([-dx, dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); q = lambda x: (cl(x) * 255 + .5).astype("u1"); u = os.path.join(D, nome); os.makedirs(D, exist_ok=True)
    c = q(colore) if alfa is None else np.dstack([q(colore), q(o(alfa))])
    Image.fromarray(c).save(u + "_Colore.png"); Image.fromarray(np.dstack([q(o(met)), q(o(occ)), q(o(0.)), q(luc)])).save(u + "_Maschera.png"); Image.fromarray(q(n * .5 + .5)).save(u + "_Normali.png")


def cemento():
    """5,80 x 5,80 m: il pavimento e' largo 34,80 m, quindi sei ripetizioni, con il giunto sul bordo."""
    N = 2048; L = 5.8; p = L / N; g, m, f, ff = rumore(N, N, .35), rumore(N, N, .08), rumore(N, N, .012, 2.4), rumore(N, N, .003, 1.2)
    c = tinta("#7d7c78", "#94938d", .5 + .16 * g + .12 * m + .05 * f); c *= (1 + .018 * ff + .010 * rng.standard_normal((N, N)))[..., None]
    pori = cl((rumore(N, N, .004, 3) - 2.7) * 1.2); c *= (1 - .35 * pori)[..., None]                       # vaiolature
    gr = rumore(N, N, .06, 1.6, sx=.12); gr2 = rumore(N, N, .06, 1.6, sy=.12); graffi = cl((np.abs(rumore(N, N, .2, 1.5, sx=.03)) < .012) * cl(g)); c += .05 * graffi[..., None]
    luc = .50 + .07 * g + .05 * m + .035 * gr + .035 * gr2 - .22 * pori - .06 * f                         # lucidato a elicottero: aloni
    e = np.minimum(np.arange(N), N - 1 - np.arange(N)) * p; e = np.minimum(e[:, None], e[None]); mezzo = np.minimum(np.abs(np.arange(N) - N / 2)[:, None], 1e9) * p
    j = cl(1 - (e - .0045) / .003); spor = np.exp(-(e / .05) ** 2) * cl(.5 + .4 * m)
    c = lerp(c, col("#3a3a38"), (j * .9)[..., None]) * (1 - .16 * spor)[..., None]; luc = luc * (1 - j * .6) - .08 * spor
    alt = .00035 * g + .00008 * f - .0003 * pori - .0025 * j
    salva("Pavimento_Cemento", c, luc, alt, p, occ=1 - .5 * j, forza=1.0)


def muro():
    """Pannelli coibentati: 2,00 m in larghezza (due pannelli da 1 m) x 2,00 m in altezza, micronervati in verticale."""
    N = 1024; L = 2.0; p = L / N; x = np.arange(N) * p; g, f = rumore(N, N, .4), rumore(N, N, .05)
    col_ = rumore(N, N, .10, 1.4, sx=1., sy=20.)                                                              # colature verticali
    ner = .5 - .5 * np.cos(2 * np.pi * x / .05); ner = .0012 * cl((ner - .5) * 4 + .5); e = np.minimum(x % 1.0, 1 - x % 1.0); j = cl(1 - (e - .005) / .003)
    a = np.broadcast_to((ner - .010 * j)[None], (N, N)).copy() + .0002 * g
    c = tinta("#b9beBf", "#c9cdcc", .5 + .10 * g + .06 * f); c *= (1 - .045 * cl(col_ - .8))[..., None]; c = lerp(c, col("#4a4d4e"), np.broadcast_to(j, (N, N))[..., None] * .75)
    vit = np.zeros((N, N)); Y, X = np.mgrid[:N, :N] * p
    for vx in (.04, .96, 1.04, 1.96):
        for vy in (.25, 1.25): r = np.hypot(X - vx, Y - vy); vit = np.maximum(vit, cl((.009 - r) / .002)); c *= (1 - .25 * np.exp(-((X - vx) / .006) ** 2) * cl(1 - (Y - vy) / .25) * (Y > vy))[..., None]
    a += .003 * vit; c = lerp(c, col("#8e9293"), (vit * .8)[..., None])
    salva("Muro_Pannelli", c, .46 + .03 * g - .05 * cl(col_), a, p, met=0., occ=1 - .55 * np.broadcast_to(j, (N, N)))


def zoccolo():
    """Zoccolo in calcestruzzo prefabbricato: 4,00 x 1,00 m, la parte bassa piu' sporca. Si ripete solo in larghezza."""
    W, H = 2048, 512; p = 4.0 / W; g, m, f = rumore(H, W, .3, sy=4), rumore(H, W, .06, sy=4), rumore(H, W, .008, 1.5, sy=4); y = np.linspace(1, 0, H)[:, None]
    c = tinta("#6f6f6b", "#85847f", .5 + .16 * g + .12 * m + .05 * f); c *= (1 - .42 * np.exp(-y / .10) * cl(.75 + .3 * m) - .12 * np.exp(-y / .35))[..., None]
    gomma = cl((rumore(H, W, .10, 1.7, sx=10, sy=2) - 1.5) * 1.4) * np.exp(-((y - .22) / .14) ** 2); c *= (1 - .55 * gomma)[..., None]
    x = np.arange(W) * p; j = np.broadcast_to(cl(1 - (np.minimum(x, 4 - x) - .006) / .003)[None], (H, W)); bolle = cl((rumore(H, W, .004, 3, sy=4) - 2.3) * 1.5); c = lerp(c, col("#33332f"), (cl(j + bolle * .5) * .8)[..., None])
    salva("Muro_Zoccolo", c, .22 + .04 * m, .0004 * g + .0001 * f - .004 * j - .0015 * bolle, p, occ=1 - .5 * j)


def lamiera():
    """Soffitto in lamiera grecata zincata: greca ogni 25 cm, 2,00 x 2,00 m; le greche corrono lungo V."""
    N = 1024; p = 2.0 / N; x = (np.arange(N) * p) % .25; t = cl((np.abs(x - .125) - .040) / .030); a = np.broadcast_to((.038 * t)[None], (N, N)) + .0002 * rumore(N, N, .1)
    fi = rumore(N, N, .03, 3); g = rumore(N, N, .3); c = tinta("#8b9092", "#a4a8a9", .5 + .10 * fi + .1 * g) * (.62 + .38 * np.broadcast_to(1 - t, (N, N)))[..., None]
    salva("Soffitto_Lamiera", c, .45 + .05 * fi, a, p, met=.6, occ=.55 + .45 * np.broadcast_to(1 - t, (N, N)))


def usura(h, w, forte, sx=1., sy=1.):
    """Copertura della vernice: consumata dai passaggi, scrostata ai bordi."""
    y = np.linspace(-1, 1, h)[:, None]; bordo = cl((1 - np.abs(y) - .03 + .03 * rumore(h, w, .02)) * 30); u = .55 * rumore(h, w, .25, 1.6, sx=sx, sy=sy) + .55 * rumore(h, w, .03, 1.4, sx=sx, sy=sy) + .25 * rng.standard_normal((h, w))
    return cl((2.3 - forte - u) * 1.6) * bordo


def striscia():
    """Striscia gialla: 4,00 m di lunghezza (si ripete su U) x 0,10 m."""
    W, H = 2048, 64; p = 4 / W; al = usura(H, W, 1.05, sx=2, sy=60); c = tinta("#c4931a", "#d9a92a", .5 + .2 * rumore(H, W, .1, sy=40)) * (1 - .10 * cl(rumore(H, W, .3, sy=40)))[..., None]
    salva("Striscia_Gialla", c, np.full((H, W), .42), .0003 * al, p, alfa=al * .97)


def pedone(d, cx, cy, s, colore):
    """Pedone stilizzato, disegnato da noi."""
    P = lambda *q: [(cx + x * s, cy - y * s) for x, y in q]; t = lambda a, b, w: (d.line(P(a, b), fill=colore, width=int(w * s)), [d.ellipse([cx + x * s - w * s / 2, cy - y * s - w * s / 2, cx + x * s + w * s / 2, cy - y * s + w * s / 2], fill=colore) for x, y in (a, b)])
    d.ellipse([cx - .02 * s, cy - .98 * s, cx + .18 * s, cy - .78 * s], fill=colore)
    for a, b, w in (((.04, .68), (.0, .40), .17), ((.0, .40), (.15, .22), .11), ((.15, .22), (.13, .0), .10), ((-.02, .38), (-.08, .20), .11), ((-.08, .20), (-.22, .04), .10), ((.05, .68), (.18, .54), .075), ((.18, .54), (.29, .56), .065), ((.0, .69), (-.13, .55), .075), ((-.13, .55), (-.12, .42), .065)): t(a, b, w)


def attraversamento():
    """Fascia verde per attraversamenti e uscite: 2,00 x 1,20 m, due righe bianche e il pedone al centro."""
    W, H = 1706, 1024; p = 2 / W; im = Image.new("L", (W, H), 0); d = ImageDraw.Draw(im); b = int(.08 / p)
    d.rectangle([0, int(.05 / p), W, int(.05 / p) + b], fill=255); d.rectangle([0, H - int(.05 / p) - b, W, H - int(.05 / p)], fill=255); pedone(d, W * .5, H * .78, .66 / p, 255); bi = np.asarray(im) / 255.
    al = usura(H, W, .95); c = tinta("#28704a", "#358558", .5 + .2 * rumore(H, W, .2)); c = lerp(c, col("#dcdcd4"), bi[..., None]) * (1 - .10 * cl(rumore(H, W, .3)))[..., None]
    salva("Passaggio_Verde", c, np.full((H, W), .40), .0003 * al, p, alfa=al * .97)


def gomme():
    """Segni di gomma dei carrelli in curva: 3,00 x 3,00 m, da posare sopra il pavimento."""
    N = 1024; p = 3 / N; Y, X = np.mgrid[:N, :N] * p; a = np.zeros((N, N)); g = rumore(N, N, .15, 1.5); f = rumore(N, N, .01, 1.2)
    for cx, cy, r, w, k in ((-.2, 3.2, 1.75, .055, .75), (-.2, 3.2, 2.30, .055, .6), (.1, 3.4, 2.05, .05, .45), (-.1, 3.3, 2.62, .05, .4), (3.6, 3.6, 2.6, .05, .35)):
        q = np.hypot(X - cx, Y - cy); s = cl(1 - np.abs(q - r) / w) ** .4 * (np.abs(q - r) < w); a = np.maximum(a, s * k * cl(.6 + .35 * g + .12 * f))
    b = np.minimum(np.minimum(X, 3 - X), np.minimum(Y, 3 - Y)); a *= cl(b / .5)
    salva("Segni_Gomme", np.ones((N, N, 3)) * col("#1c1b1a"), np.full((N, N), .45), np.zeros((N, N)), p, alfa=a * .75)


def macchie():
    """Due macchie d'olio e alone d'acqua asciugata: 1,50 x 1,50 m."""
    N = 1024; p = 1.5 / N; Y, X = np.mgrid[:N, :N] * p; g = rumore(N, N, .3); a = np.zeros((N, N))
    for cx, cy, r, k in ((.55, .60, .24, .6), (1.02, 1.0, .13, .7), (.95, .42, .07, .55), (.70, 1.08, .035, .7), (.40, 1.0, .025, .6)): q = np.hypot(X - cx, Y - cy) - r * (1 + .16 * g); a = np.maximum(a, k * cl(-q / (r * .35)) + .25 * k * np.exp(-(q / (r * .06)) ** 2))
    salva("Macchia_Olio", np.ones((N, N, 3)) * col("#2a2723"), cl(.45 + .35 * a), np.zeros((N, N)), p, alfa=a)


for f in (cemento, muro, zoccolo, lamiera, striscia, attraversamento, gomme, macchie): f(); print("OK", f.__name__)
