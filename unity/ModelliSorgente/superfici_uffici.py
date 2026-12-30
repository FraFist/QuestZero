"""Superfici per uffici e servizi, e foglio delle decalcomanie (segni a terra e usura). Uso: python superfici_uffici.py <cartella>
Le prime si ripetono; il foglio Decalcomanie ha la trasparenza da ritaglio (Alpha Clipping 0,5) e lo usa Decalcomanie.fbx, fatto da estetica.py."""
import os
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "superfici.py")).read().split("\nfor f in (cemento")[0])


def moquette():
    """Quadrotte da 50 cm a verso alternato: 2,00 x 2,00 m."""
    N = 1024; p = 2 / N; Y, X = np.mgrid[:N, :N]; q = N // 4; pari = ((X // q + Y // q) % 2).astype(float); f, g = rumore(N, N, .004, 1.1), rumore(N, N, .3)
    rig = lerp(np.sin(X * 2 * np.pi / 8), np.sin(Y * 2 * np.pi / 8), pari); e = np.minimum(np.minimum(X % q, q - 1 - X % q), np.minimum(Y % q, q - 1 - Y % q)); j = cl(1 - e / 1.6)
    c = tinta("#3c4650", "#56616b", .42 + .16 * pari + .10 * f + .07 * rig + .05 * g); filo = rumore(N, N, .003, 3) > 2.3; c[filo] = c[filo] * .6 + col("#7d95a8") * .4; c *= (1 - .30 * j)[..., None]
    salva("Moquette_Ufficio", c, .06 + .02 * f, .0009 * f + .0008 * rig - .0015 * j, p, occ=1 - .3 * j, forza=.8)


def controsoffitto():
    """Pannelli minerali 60 x 60 su profilo bianco: 1,20 x 1,20 m."""
    N = 1024; p = 1.2 / N; Y, X = np.mgrid[:N, :N]; q = N // 2; e = np.minimum(np.minimum(X % q, q - 1 - X % q), np.minimum(Y % q, q - 1 - Y % q)) * p; f, g = rumore(N, N, .006, 1.6), rumore(N, N, .25)
    t = cl(1 - (e - .012) / .0015); buchi = cl((rumore(N, N, .010, 3) - 1.75) * 2.5) * (1 - t); om = np.exp(-((e - .012) / .006) ** 2) * (1 - t)
    c = tinta("#cfd0ca", "#dcdcd6", .5 + .12 * f + .10 * g); c *= (1 - .42 * buchi - .28 * om)[..., None]; c = lerp(c, col("#e6e7e4"), (t * .9)[..., None])
    salva("Controsoffitto", c, .10 + .30 * t, .0004 * f - .0018 * buchi + .005 * t, p, occ=1 - .35 * om)


def muro_ufficio():
    """Pittura a due colori con battiscopa: 4,00 m in larghezza x 2,70 in altezza (una volta sola in altezza)."""
    W, H = 2048, 1382; p = 4 / W; y = np.linspace(2.7, 0, H)[:, None] * np.ones((1, W)); f, g, m = rumore(H, W, .004, 1.4), rumore(H, W, .3), rumore(H, W, .03, 1.6)
    c = tinta("#d9d7cd", "#e4e2d9", .5 + .08 * f + .12 * g); k = cl((1.02 - y) / .003); c = lerp(c, tinta("#6f8796", "#7b93a2", .5 + .08 * f + .12 * g), k[..., None]); riga = (np.abs(y - 1.03) < .012); c[riga] = col("#c9c7bd")
    segni = cl((rumore(H, W, .02, 1.5, sx=.10) - 2.1) * .8) * np.exp(-((y - .55) / .30) ** 2); c *= (1 - .22 * segni - .10 * cl(m) * np.exp(-y / .25))[..., None]; b = y < .09; c[b] = (tinta("#3a4046", "#474e55", .5 + .1 * g))[b]
    alt = .00025 * f + .006 * b; bordo = np.exp(-((y - .09) / .008) ** 2) * ~b; salva("Muro_Ufficio", c, .16 + .20 * k * ~b + .25 * b, alt, p, occ=1 - .4 * bordo, forza=.9)


def vinile():
    """Pavimento vinilico del soppalco in teli saldati: 2,00 x 2,00 m."""
    N = 1024; p = 2 / N; f, g, m = rumore(N, N, .003, 1.0), rumore(N, N, .35), rumore(N, N, .06); x = np.arange(N) * p; j = cl(1 - (np.minimum(x % 2, 2 - x % 2) - .003) / .002) * np.ones((N, 1))
    sc = rumore(N, N, .007, 3.5); c = tinta("#7f8a8d", "#8f999b", .5 + .14 * g + .08 * m); c = lerp(c, col("#b4bcbd"), (cl((sc - 1.5) * 3) * .55)[..., None]); c = lerp(c, col("#566165"), (cl((-sc - 1.6) * 3) * .6)[..., None])
    pas = cl((rumore(N, N, .10, 1.3, sx=.2) - 1.4) * .6); c *= (1 - .10 * pas - .25 * j)[..., None]; salva("Pavimento_Vinile", c, .44 + .05 * g - .10 * pas, .0001 * f - .0005 * j, p, occ=1 - .2 * j)


def piastrelle():
    """Piastrelle bianche 20 x 20 dei servizi: 1,20 x 1,20 m."""
    N = 1024; p = 1.2 / N; Y, X = np.mgrid[:N, :N] * p; e = np.minimum(np.minimum(X % .2, .2 - X % .2), np.minimum(Y % .2, .2 - Y % .2)); j = cl(1 - (e - .0015) / .0012); g, m = rumore(N, N, .3), rumore(N, N, .04)
    tono = np.repeat(np.repeat(rng.uniform(-1, 1, (6, 6)), 171, 0), 171, 1)[:N, :N]; c = tinta("#d5dad9", "#e6eae8", .5 + .30 * tono + .05 * g); c = lerp(c, tinta("#8d9190", "#a5a8a5", .5 + .3 * m), j[..., None])
    salva("Piastrelle_Servizi", c, .82 - .55 * j - .04 * cl(m), -.0022 * j + .0010 * cl(e / .012) + .00005 * g, p, occ=1 - .35 * j)


def fogliame():
    """Fogliame fitto della siepe: 1,00 x 1,00 m, si ripete."""
    N = 1024; p = 1 / N; c = np.zeros((N, N, 3)) + col("#16220f"); alt = np.zeros((N, N)); luc = np.full((N, N), .10); Y, X = np.mgrid[:N, :N]
    for i in range(3600):
        z = i / 3600; x, y, g = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(0, np.pi); l, w = rng.uniform(17, 27), rng.uniform(7, 11); k = 30; xs, ys = np.arange(int(x) - k, int(x) + k), np.arange(int(y) - k, int(y) + k); U, V = np.meshgrid(xs - x, ys - y)
        a, b = U * np.cos(g) + V * np.sin(g), -U * np.sin(g) + V * np.cos(g); q = np.abs(b) / w + (a / l) ** 2; m = q < 1; I = np.ix_(ys % N, xs % N); t = rng.uniform(-.2, .2); f = tinta("#29441f", "#5f8541", z * .75 + t + .15 * np.sign(b) * (np.abs(b) > 1) * .5) * (1 - .30 * q ** 3)[..., None]
        c[I] = np.where(m[..., None], f, c[I]); alt[I] = np.where(m, .012 * z + .003 * (1 - q) + .002 * a / l, alt[I]); luc[I] = np.where(m, .30, luc[I])
    salva("Siepe", c, luc, alt, p, occ=.45 + .55 * cl(alt / .010), forza=.6)


# nome: (x, y, larghezza, altezza) in pixel nel foglio da 2048 e misura vera in metri; "muro" = in verticale
DECAL = {"Freccia": (0, 0, 384, 1024, .75, 2.0, 0), "Stop": (384, 0, 768, 384, 1.6, .8, 0), "Limite_5": (1152, 0, 512, 512, 1.0, 1.0, 0), "Pedone": (1664, 0, 384, 512, .75, 1.0, 0), "Tratteggio": (384, 384, 768, 512, 1.5, 1.0, 0), "Toppa": (1216, 1344, 512, 512, 1.4, 1.4, 0), "Macchia_Passi": (1728, 1344, 320, 320, .9, .9, 0),
         "Colatura": (0, 1344, 256, 704, .6, 1.65, 1), "Strisciate": (256, 1344, 900, 256, 2.2, .62, 1), "Scrostature": (256, 1600, 900, 224, 2.2, .55, 1), "Sporco_Basso": (256, 1860, 1792, 188, 4.0, .42, 1), **{"Baia_%d" % (i + 1): (i * 320, 1024, 320, 320, .8, .8, 0) for i in range(6)}}
def decalcomanie():
    N = 2048; c = np.zeros((N, N, 3)) + col("#8a8a86"); a = np.zeros((N, N)); luc = np.full((N, N), .35)
    font = lambda s: ImageFont.truetype(next(q for q in ("/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf") if os.path.exists(q)), s)
    def zona(n): x, y, w, h, *_ = DECAL[n]; return np.s_[y:y + h, x:x + w], w, h
    def dipinto(n, colore, disegna, forte=.80):
        s, w, h = zona(n); im = Image.new("L", (w, h), 0); d = ImageDraw.Draw(im); disegna(d, w, h); al = np.asarray(im) / 255. * (usura(h, w, forte) > .45); t = rumore(h, w, .2); a[s] = al; c[s] = tinta(colore, colore, .5 * t)* (1 - .07 * cl(t))[..., None]; luc[s] = .42
    B, G = "#d9d9d0", "#d3a014"
    dipinto("Freccia", B, lambda d, w, h: (d.rectangle([w * .39, h * .36, w * .61, h * .97], fill=255), d.polygon([(w * .5, h * .03), (w * .93, h * .40), (w * .07, h * .40)], fill=255)))
    dipinto("Stop", B, lambda d, w, h: (d.text((w / 2, h * .42), "STOP", font=font(270), fill=255, anchor="mm"), d.rectangle([w * .03, h * .84, w * .97, h * .97], fill=255)))
    dipinto("Limite_5", B, lambda d, w, h: (d.ellipse([10, 10, w - 10, h - 10], fill=255), d.ellipse([62, 62, w - 62, h - 62], fill=0), d.text((w / 2, h / 2), "5", font=font(320), fill=255, anchor="mm")))
    dipinto("Pedone", B, lambda d, w, h: pedone(d, w * .48, h * .95, h * .90, 255))
    def tr(d, w, h):
        for k in range(-h, w, 96): d.polygon([(k, h), (k + 46, h), (k + 46 + h, 0), (k + h, 0)], fill=255)
        for q in range(26): d.rectangle([q, q, w - 1 - q, h - 1 - q], outline=255)
    dipinto("Tratteggio", G, tr)
    for i in range(6): dipinto("Baia_%d" % (i + 1), G, lambda d, w, h, i=i: (d.rounded_rectangle([8, 8, w - 8, h - 8], 26, outline=255, width=20), d.text((w / 2, h / 2), str(i + 1), font=font(230), fill=255, anchor="mm")))
    s, w, h = zona("Toppa"); X, Y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(-1, 1, h)); r = rumore(h, w, .15, 1.8); q = np.maximum(np.abs(X), np.abs(Y)) + .012 * r; a[s] = q < .93; t = rumore(h, w, .08); c[s] = tinta("#a5a39b", "#b6b4ab", .5 + .15 * t + .1 * r); c[s][q > .915] = col("#5a5954"); luc[s] = .30 + .04 * t
    s, w, h = zona("Macchia_Passi"); q = np.zeros((h, w)); X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); f = rumore(h, w, .02, 1.5)
    for x, y, g in ((.30, .74, .15), (.50, .40, .10), (.72, .78, .2)):
        for dy, ry, rx in ((0, .085, .040), (.125, .042, .032)): u = X - x - (y - Y) * g; q = np.maximum(q, (np.hypot(u / rx, (Y - y - dy) / ry) < 1) * (np.sin(Y * 260) > -.35))
    a[s] = q * (f > -.35); c[s] = col("#4b4843"); luc[s] = .2
    def righe(n, colore, quante, disegna, l):   # tratti sottili interrotti, non puntini: da lontano non sfarfallano
        s, w, h = zona(n); im = Image.new("L", (w, h), 0); d = ImageDraw.Draw(im); [disegna(d, w, h) for _ in range(quante)]; a[s] = (np.asarray(im) > 0) * (rumore(h, w, .10, 1.6) > -.9); c[s] = tinta(colore[0], colore[1], .5 + .3 * rumore(h, w, .1)); luc[s] = l
    def cola(d, w, h): x = float(cl(rng.normal(.5, .19), .06, .94)) * w; l = h * rng.uniform(.25, 1) * (1 - 1.5 * abs(x / w - .5)); g = int(rng.integers(3, 11)); d.polygon([(x - g, 0), (x + g, 0), (x + g * .35, l), (x - g * .35, l)], fill=255)
    def striscio(d, w, h): x, y, l = rng.uniform(.05, .6) * w, float(cl(rng.normal(.5, .17), .08, .92)) * h, rng.uniform(.08, .38) * w; dy = rng.uniform(-6, 6); d.line([(x, y), (x + l / 2, y + dy), (x + l, y + dy * .4)], fill=255, width=int(rng.integers(2, 8)))
    righe("Colatura", ("#85735c", "#a09684"), 26, cola, .3); righe("Strisciate", ("#2a2a2a", "#55534f"), 30, striscio, .4)
    s, w, h = zona("Scrostature"); X, Y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(-1, 1, h)); f = rumore(h, w, .16, 2.6, sx=.4); a[s] = f - 1.05 - np.abs(X) ** 3 * 1.5 - .9 * Y ** 2 > 0; c[s] = tinta("#77756e", "#929087", .5 + .3 * rumore(h, w, .1)); luc[s] = .18
    s, w, h = zona("Sporco_Basso"); X, Y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(0, 1, h)); f = rumore(h, w, .05, 1.4, sx=.4); a[s] = (cl(Y ** 2.2 + .10 * f) * cl((1 - np.abs(X)) * 6)) > .66 + .16 * rumore(h, w, .10, 1.9, sx=.5); c[s] = col("#5b554a"); luc[s] = .2
    salva("Decalcomanie", c, luc, np.zeros((N, N)), 1 / 512, alfa=a.astype(float))


if __name__ == "__main__":
    for f in (moquette, controsoffitto, muro_ufficio, vinile, piastrelle, fogliame, decalcomanie): f(); print("OK", f.__name__)
