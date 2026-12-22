"""Generatore del logo QuestZero (direzione C, "Via di fuga").

Tutte le misure del simbolo e del logotipo stanno qui: si modifica un numero e si rigenera tutto con
    python brand/logo/build_logo.py
Le forme sono tracciati pieni (nessun <text>, nessuno stroke), con regola nonzero:
contorni esterni in senso orario, buchi in senso antiorario.
"""
import math
import os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "kit")

# ---------------------------------------------------------------- palette
PALETTE = {
    "blu": "#2B50FF",     # Blu Elettrico - colore primario
    "notte": "#0B1026",   # Notte - sfondi scuri, HUD, testo
    "luce": "#8FA2FF",    # Blu Luce - simbolo su sfondo scuro quando serve colore
    "verde": "#12C46B",   # Verde Uscita - solo accento (esito positivo, uscita)
    "bianco": "#FFFFFF",
}

R2 = math.sqrt(2)


def f(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


# ---------------------------------------------------------------- primitive (tutte in senso orario)
def rect(x, y, w, h):
    return f"M{f(x)} {f(y)}H{f(x + w)}V{f(y + h)}H{f(x)}Z"


def poly(pts):
    return "M" + "L".join(f"{f(x)} {f(y)}" for x, y in pts) + "Z"


def circle(cx, cy, r, cw=True):
    s = 1 if cw else 0
    return (f"M{f(cx - r)} {f(cy)}A{f(r)} {f(r)} 0 1 {s} {f(cx + r)} {f(cy)}"
            f"A{f(r)} {f(r)} 0 1 {s} {f(cx - r)} {f(cy)}Z")


def quarter(cx, cy, R, r, q):
    """Quarto di corona circolare. q: 'tl','tr','br','bl' (angolo del rettangolo che arrotonda)."""
    a0 = {"tr": -90, "br": 0, "bl": 90, "tl": 180}[q]
    a1 = a0 + 90
    p = lambda rad, a: (cx + rad * math.cos(math.radians(a)), cy + rad * math.sin(math.radians(a)))
    o0, o1, i1, i0 = p(R, a0), p(R, a1), p(r, a1), p(r, a0)
    return (f"M{f(o0[0])} {f(o0[1])}A{f(R)} {f(R)} 0 0 1 {f(o1[0])} {f(o1[1])}"
            f"L{f(i1[0])} {f(i1[1])}A{f(r)} {f(r)} 0 0 0 {f(i0[0])} {f(i0[1])}Z")


def rounded_triangle(pts, off):
    """Triangolo (vertici in senso orario) allargato di `off` con angoli tondi di raggio `off`."""
    n = len(pts)
    segs = []
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        dx, dy = b[0] - a[0], b[1] - a[1]
        L = math.hypot(dx, dy)
        nx, ny = dy / L * off, -dx / L * off  # normale esterna per percorso orario (y verso il basso)
        segs.append(((a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny)))
    d = f"M{f(segs[0][0][0])} {f(segs[0][0][1])}"
    for i in range(n):
        s, e = segs[i]
        d += f"L{f(e[0])} {f(e[1])}"
        nxt = segs[(i + 1) % n][0]
        d += f"A{f(off)} {f(off)} 0 0 1 {f(nxt[0])} {f(nxt[1])}"
    return d + "Z"


# ---------------------------------------------------------------- simbolo
def symbol_paths(w, T, B, L, xs, dot_cx, dot_r, ab, at, ah, rc):
    """Z a 45 gradi come percorso di fuga.
    w: spessore; T/B: asse barra alta/bassa; L: x dello spigolo basso-sinistro (asse);
    xs: inizio barra alta; dot: punto di partenza; ab/at/ah: base, punta e semialtezza della freccia; rc: raggio angoli freccia.
    Restituisce (path_Z, path_punto, path_freccia) per poter colorare separatamente."""
    n = w / 2
    R = L + (B - T)                      # diagonale esattamente a 45 gradi
    k = n / R2
    z = (f"M{f(xs)} {f(T - n)}H{f(R)}"
         f"A{f(n)} {f(n)} 0 0 1 {f(R + k)} {f(T + k)}"
         f"L{f(L + n * (1 + R2))} {f(B - n)}"
         f"H{f(ab)}V{f(B + n)}H{f(L)}"
         f"A{f(n)} {f(n)} 0 0 1 {f(L - k)} {f(B - k)}"
         f"L{f(R - n * (1 + R2))} {f(T + n)}H{f(xs)}Z")
    dot = circle(dot_cx, T, dot_r)
    arrow = rounded_triangle([(ab, B - ah), (at, B), (ab, B + ah)], rc)
    bbox = (dot_cx - dot_r, min(T - n, T - dot_r), at + rc, B + ah + rc)
    return z, dot, arrow, bbox


REGULAR = dict(w=28, T=57, B=185, L=64, xs=88, dot_cx=50, dot_r=18, ab=188, at=224, ah=32, rc=4)
# versione piccola (<= 32 px): tratto piu' spesso, meno dettagli, spazi piu' larghi
SMALL = dict(w=40, T=60, B=180, L=70, xs=94, dot_cx=42, dot_r=23, ab=180, at=224, ah=44, rc=5)


def centered(params, size=256, margin=16, optical=-3):
    z, dot, arrow, (x0, y0, x1, y1) = symbol_paths(**params)
    s = (size - 2 * margin) / max(x1 - x0, y1 - y0)
    tx = size / 2 - s * (x0 + x1) / 2
    ty = size / 2 - s * (y0 + y1) / 2 + optical  # centro ottico: poco sopra quello geometrico
    return z, dot, arrow, f"translate({f(tx)} {f(ty)}) scale({f(s)})", s


# ---------------------------------------------------------------- logotipo "QuestZero"
# Sistema: tratto 24, x-height 108, maiuscole 148, angoli esterni raggio 33 / interni 9.
W, XH, CAP, RO = 24, 108, 148, 33
RI = RO - W


def g_o(x):
    return [quarter(x + RO, -XH + RO, RO, RI, "tl"), quarter(x + 96 - RO, -XH + RO, RO, RI, "tr"),
            quarter(x + 96 - RO, -RO, RO, RI, "br"), quarter(x + RO, -RO, RO, RI, "bl"),
            rect(x + RO, -XH, 96 - 2 * RO, W), rect(x + RO, -W, 96 - 2 * RO, W),
            rect(x, -XH + RO, W, XH - 2 * RO), rect(x + 96 - W, -XH + RO, W, XH - 2 * RO)], 96


def g_e(x):
    mid = -XH / 2 - W / 2
    return [quarter(x + RO, -XH + RO, RO, RI, "tl"), quarter(x + 96 - RO, -XH + RO, RO, RI, "tr"),
            quarter(x + RO, -RO, RO, RI, "bl"),
            rect(x + RO, -XH, 96 - 2 * RO, W), rect(x + RO, -W, 92 - RO, W),
            rect(x, -XH + RO, W, XH - 2 * RO), rect(x + 96 - W, -XH + RO, W, mid + W - (-XH + RO)),
            rect(x, mid, 96, W)], 96


def g_u(x):
    return [rect(x, -XH, W, XH - RO), quarter(x + RO, -RO, RO, RI, "bl"),
            rect(x + RO, -W, 96 - W - RO, W), rect(x + 96 - W, -XH, W, XH)], 96


def g_s(x):
    # tre barre orizzontali unite da due curve a U: la stessa logica della Z
    r = 21 + W / 2  # raggio esterno delle curve
    ri = r - W
    y1, y2, y3 = -XH, -XH / 2 - W / 2, -W
    return [rect(x + r, y1, 92 - r, W),
            quarter(x + r, y1 + r, r, ri, "tl"), quarter(x + r, y2 + W - r, r, ri, "bl"),
            rect(x + r, y2, 92 - 2 * r, W),
            quarter(x + 92 - r, y2 + r, r, ri, "tr"), quarter(x + 92 - r, -r, r, ri, "br"),
            rect(x, y3, 92 - r, W)], 92


def g_t(x):
    st = x + 12
    return [rect(st, -136, W, 136 - RO), quarter(st + RO, -RO, RO, RI, "bl"),
            rect(st + RO, -W, 70 - 12 - RO, W), rect(x, -XH, 70, W)], 70


def g_r(x):
    return [rect(x, -XH + RO, W, XH - RO), quarter(x + RO, -XH + RO, RO, RI, "tl"),
            rect(x + RO, -XH, 78 - RO, W)], 78


def g_Q(x):
    wq, r0 = 128, 44
    ri = r0 - W
    parts = [quarter(x + r0, -CAP + r0, r0, ri, "tl"), quarter(x + wq - r0, -CAP + r0, r0, ri, "tr"),
             quarter(x + wq - r0, -r0, r0, ri, "br"), quarter(x + r0, -r0, r0, ri, "bl"),
             rect(x + r0, -CAP, wq - 2 * r0, W), rect(x + r0, -W, wq - 2 * r0, W),
             rect(x, -CAP + r0, W, CAP - 2 * r0), rect(x + wq - W, -CAP + r0, W, CAP - 2 * r0)]
    # coda a 45 gradi, come la diagonale del simbolo
    a, b = (x + 84, -40), (x + 126, 2)
    k = W / 2 / R2
    parts.append(poly([(a[0] + k, a[1] - k), (b[0] + k, b[1] - k), (b[0] - k, b[1] + k), (a[0] - k, a[1] + k)]))
    return parts, wq


def g_Z(x):
    # diagonale a ~51 gradi: a 45 la Z sarebbe troppo larga rispetto alle minuscole.
    # band = larghezza orizzontale della diagonale; 31 da' uno spessore reale di ~24, come le barre.
    wz, band = 112, 31
    return [rect(x, -CAP, wz, W), rect(x, -W, wz, W),
            poly([(x + wz - band, -CAP + W), (x + wz, -CAP + W), (x + band, -W), (x, -W)])], wz


# spaziatura ottica (unita' dopo ogni lettera)
WORD = [(g_Q, 20), (g_u, 18), (g_e, 18), (g_s, 18), (g_t, 22), (g_Z, 12), (g_e, 18), (g_r, 12), (g_o, 0)]


def wordmark():
    x, parts = 0, []
    for g, sp in WORD:
        p, adv = g(x)
        parts += p
        x += adv + sp
    return "".join(parts), x  # larghezza totale


# ---------------------------------------------------------------- scrittura file
def svg(vb_w, vb_h, body, title):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {f(vb_w)} {f(vb_h)}" '
            f'width="{f(vb_w)}" height="{f(vb_h)}">\n  <title>{title}</title>\n{body}</svg>\n')


def save(rel, text):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)
    print("scritto", os.path.relpath(p, HERE))


def symbol_group(params, color, accent=None):
    z, dot, arrow, tr, _ = centered(params)
    if accent:
        return (f'  <g transform="{tr}">\n    <path fill="{color}" d="{z}{dot}"/>\n'
                f'    <path fill="{accent}" d="{arrow}"/>\n  </g>\n')
    return f'  <g transform="{tr}">\n    <path fill="{color}" d="{z}{dot}{arrow}"/>\n  </g>\n'


VARIANTS = {  # nome: (colore principale, accento freccia o None)
    "blu": (PALETTE["blu"], None),
    "nero": ("#000000", None),
    "bianco": (PALETTE["bianco"], None),
    "notte": (PALETTE["notte"], None),
    "luce": (PALETTE["luce"], None),
}


def main():
    # simbolo, normale e piccolo
    for name, (c, acc) in VARIANTS.items():
        save(f"simbolo/questzero-simbolo-{name}.svg",
             svg(256, 256, symbol_group(REGULAR, c, acc), "QuestZero"))
        save(f"simbolo/questzero-simbolo-piccolo-{name}.svg",
             svg(256, 256, symbol_group(SMALL, c, acc), "QuestZero"))

    wm, wm_w = wordmark()
    pad = 24
    # logotipo da solo
    for name, (c, _) in VARIANTS.items():
        body = f'  <path fill="{c}" transform="translate({pad} {CAP + pad})" d="{wm}"/>\n'
        save(f"logotipo/questzero-logotipo-{name}.svg",
             svg(wm_w + 2 * pad + 10, CAP + 2 * pad + 20, body, "QuestZero"))

    # lockup orizzontale: simbolo alto 1,65 x maiuscola, centrato sulla maiuscola, distanza = x-height
    z, dot, arrow, (x0, y0, x1, y1) = symbol_paths(**REGULAR)
    sh = CAP * 1.65
    s = sh / (y1 - y0)
    sym_w = (x1 - x0) * s
    gap = XH * 0.8
    H = 256
    base = H / 2 + CAP / 2
    sx, sy = pad - x0 * s, base - CAP / 2 - (y0 + y1) / 2 * s
    W_h = pad + sym_w + gap + wm_w + pad + 10
    for name, (c, _) in VARIANTS.items():
        body = (f'  <path fill="{c}" transform="translate({f(sx)} {f(sy)}) scale({f(s)})" d="{z}{dot}{arrow}"/>\n'
                f'  <path fill="{c}" transform="translate({f(pad + sym_w + gap)} {f(base)})" d="{wm}"/>\n')
        save(f"lockup/questzero-orizzontale-{name}.svg", svg(W_h, H, body, "QuestZero"))

    # lockup verticale: simbolo sopra, centrato
    sh2 = CAP * 2.2
    s2 = sh2 / (y1 - y0)
    sw2 = (x1 - x0) * s2
    Wv = wm_w + 2 * pad + 10
    top = pad + 8
    gap2 = XH * 0.75
    Hv = top + sh2 + gap2 + CAP + pad + 20
    for name, (c, _) in VARIANTS.items():
        body = (f'  <path fill="{c}" transform="translate({f(Wv / 2 - sw2 / 2 - x0 * s2)} {f(top - y0 * s2)}) '
                f'scale({f(s2)})" d="{z}{dot}{arrow}"/>\n'
                f'  <path fill="{c}" transform="translate({pad + 5} {f(top + sh2 + gap2 + CAP)})" d="{wm}"/>\n')
        save(f"lockup/questzero-verticale-{name}.svg", svg(Wv, Hv, body, "QuestZero"))

    # contrasti (WCAG) per la guida
    def lum(h):
        r, g, b = (int(h[i:i + 2], 16) / 255 for i in (1, 3, 5))
        lin = lambda c: c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
        return 0.2126 * lin(r) + 0.7152 * lin(g) + 0.0722 * lin(b)

    def cr(a, b):
        la, lb = sorted((lum(a), lum(b)), reverse=True)
        return (la + 0.05) / (lb + 0.05)

    for fg, bg in [("blu", "bianco"), ("blu", "notte"), ("luce", "notte"), ("bianco", "notte"),
                   ("verde", "notte"), ("verde", "bianco"), ("notte", "bianco")]:
        print(f"contrasto {fg} su {bg}: {cr(PALETTE[fg], PALETTE[bg]):.2f}:1")


if __name__ == "__main__":
    main()
