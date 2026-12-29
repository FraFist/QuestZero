"""Esterno del magazzino sulla pianta Rev07 di Paola: facciata, piazzale, recinzione, cancello, punto di raccolta, arredi.
Coordinate della pianta: x verso est, d verso sud; qui x, y = -d, z in alto (in Unity x, y, z = -d). Origine: angolo nord-ovest dell'edificio."""
import os, sys, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import qz, numpy as np
from qz import *
D_ = os.environ.get("QZ_USCITA", "/home/user/lav/out") + "/Esterno"
X0, X1, Y0, Y1 = -.06, 34.86, .0, -34.82; H = 8.5                       # facce esterne dei muri
CX0, CX1, CY0, CY1 = -12., 42.8, 10., -43.                               # piazzale
CANC = (5.3, 10.0 - .1)                                                  # varco del cancello sul lato est (y), davanti alla corsia dei soccorsi
VUOTI = dict(O=[(-14.8, -13., 2.4)], E=[(-14.8, -13., 2.4)], N=[(10., 11.6, 2.4), (18.05, 19.65, 2.4), (27., 28.6, 2.4)], S=[(3., 4.7, 2.4), (21.5, 26., 3.8), (30.5, 32.2, 2.4)])
PASSO = dict(Asfalto=4., Vernice_Verde=4., Vernice_Gialla=4., Vernice_Bianca=4., Pannello_Facciata=2., Cemento_Esterno=2., Prato=4., Rete_Recinzione=.4)


class Foglio:
    """Superfici con texture ripetuta: quadrilateri con UV in metri."""
    def __init__(s, nome, mat): s.nome, s.mat, s.v, s.f, s.uv = nome, mat, [], [], []
    def quad(s, p, uv):
        n = len(s.v); s.v += [tuple(a) for a in p]; s.f.append(tuple(range(n, n + len(p)))); k = PASSO[s.mat]; s.uv += [(a / k, b / k) for a, b in uv]
    def terra(s, x0, y0, x1, y1, z): x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); p = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]; s.quad([(a, b, z) for a, b in p], p)
    def poli(s, P, z): s.quad([(a, b, z) for a, b in P], P)
    def muro(s, a, b, z0, z1, fuori):
        """a, b estremi in pianta; fuori = normale."""
        u = Vector((b[0] - a[0], b[1] - a[1])); L = u.length; dritto = u.normalized().cross(Vector(fuori[:2])) if False else u.x * fuori[1] - u.y * fuori[0]
        if dritto > 0: a, b = b, a
        o = (a[0] + a[1]); s.quad([(a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)], [(0 + o, z0), (L + o, z0), (L + o, z1), (0 + o, z1)])
    def scatola(s, x0, y0, x1, y1, z0, z1, sotto=False):
        for a, b, n in (((x0, y0), (x1, y0), (0, -1)), ((x1, y0), (x1, y1), (1, 0)), ((x1, y1), (x0, y1), (0, 1)), ((x0, y1), (x0, y0), (-1, 0))): s.muro(a, b, z0, z1, n)
        s.terra(x0, y0, x1, y1, z1)
    def oggetto(s, doppio=False):
        me = bpy.data.meshes.new(s.nome); me.from_pydata(s.v, [], s.f); me.uv_layers.new(name="UV").data.foreach_set("uv", np.array(s.uv, "f").ravel()); me.materials.append(tess(s.mat)); o = bpy.data.objects.new(s.nome, me); bpy.context.collection.objects.link(o); return o


def tess(n):
    if n in bpy.data.materials: return bpy.data.materials[n]
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links.new
    def t(k, cs): a = nt.nodes.new("ShaderNodeTexImage"); a.image = bpy.data.images.load(f"{D_}/{n}_{k}.png"); a.image.colorspace_settings.name = cs; a.image.alpha_mode = "CHANNEL_PACKED"; return a
    c = t("Colore", "sRGB"); L(c.outputs[0], p.inputs["Base Color"]); q = t("Maschera", "Non-Color"); i = nt.nodes.new("ShaderNodeMath"); i.operation = "SUBTRACT"; i.inputs[0].default_value = 1; L(q.outputs[1], i.inputs[1]); L(i.outputs[0], p.inputs["Roughness"]); g = t("Normali", "Non-Color"); b = nt.nodes.new("ShaderNodeNormalMap"); L(g.outputs[0], b.inputs["Color"]); L(b.outputs[0], p.inputs["Normal"])
    if n == "Rete_Recinzione": L(c.outputs[1], p.inputs["Alpha"])
    return m


def superfici():
    F = {}
    def f(nome, mat): return F.setdefault(nome, Foglio(nome, mat))
    # terreno: piazzale, strada a est, prato attorno (il buco dell'edificio resta alla scena)
    a = f("Piazzale", "Asfalto"); z = 0.
    for x0, x1, y0, y1 in ((CX0, X0, CY1, CY0), (X1, CX1, CY1, CY0), (X0, X1, Y0, CY0), (X0, X1, CY1, Y1)): a.terra(x0, y0, x1, y1, z)
    a = f("Strada", "Asfalto"); a.terra(CX1, CANC[0] - 1.2, CX1 + 4.2, CANC[1] + .6, z); a.terra(CX1 + 4.2, -120, CX1 + 11.2, 120, z)
    a = f("Prato", "Prato"); r = 120; z = -.05
    for x0, x1, y0, y1 in ((-r, CX0, -r, r), (CX0, CX1, CY0, r), (CX0, CX1, -r, CY1), (CX1, CX1 + 4.2, -r, CANC[0] - 1.2), (CX1, CX1 + 4.2, CANC[1] + .6, r), (CX1 + 11.2, r + 40, -r, r)): a.terra(x0, y0, x1, y1, z)
    # segnaletica a terra, sopra le fasce della pianta
    v, b, g = f("Percorsi_Verdi", "Vernice_Verde"), f("Strisce_Bianche", "Vernice_Bianca"), f("Strisce_Gialle", "Vernice_Gialla"); zv, zb = .006, .010
    R = [(-4, -4, 42.8, 2), (-4, -2, 2, 38.8), (36.8, -2, 2, 38.8), (-4, 36.8, 9, 2), (30.3, 36.8, 8.5, 2), (-8, -7, 6, 3), (-2, 13., 1.94, 1.8), (34.86, 13., 1.94, 1.8), (3., 34.82, 1.7, 1.98), (30.5, 34.82, 1.7, 1.98), (10., -2, 1.6, 2), (18.05, -2, 1.6, 2), (27., -2, 1.6, 2)]
    for x, d, w, h in R: v.terra(x, -d - h, x + w, -d, zv)
    v.terra(-11, 3, -5, 9, zv + .001); s = .12
    def lin(p, q, w=s, z=zb, k=b):
        p, q = Vector(p), Vector(q); n = (q - p).normalized(); n = Vector((-n.y, n.x)) * w / 2; k.poli([p - n, q - n, q + n, p + n], z)
    # bordi bianchi dei percorsi, interrotti agli incroci
    for x in (-3.94, 36.86): lin((x, 1.94 if x < 0 else 4), (x, -38.74))
    for x, ta in ((-2.06, [(13., 14.8)]), (38.74, [])):
        y = -.0
        lin((x, 1.94), (x, -12.9)) if ta else lin((x, 4), (x, -38.74)); 
        if ta: lin((x, -14.9), (x, -36.74))
    lin((36.86, 1.94), (36.86, -12.9)); b.f.pop(1); b.v = b.v; 
    lin((-3.94, -38.74), (5., -38.74)); lin((-2.06, -36.86), (2.9, -36.86)); lin((4.76, -36.86), (4.94, -36.86)); lin((4.94, -36.86), (4.94, -38.74)); lin((30.36, -38.74), (38.74, -38.74)); lin((32.26, -36.86), (36.9, -36.86)); lin((30.36, -36.86), (30.36, -38.74))
    lin((-2, 3.94), (38.74, 3.94)); xs = [-2.06, 9.94, 11.66, 17.99, 19.71, 26.94, 28.66, 36.86]
    for i in range(0, 8, 2): lin((xs[i], 2.06), (xs[i + 1], 2.06))
    for x in xs[1:-1]: lin((x, .02), (x, 2.0))
    for x in (2.94, 4.76, 30.44, 32.26): lin((x, -34.86), (x, -36.8))
    # quadrato del punto di raccolta
    for p, q in (((-11, 9), (-5, 9)), ((-11, 3), (-11, 9)), ((-11, 3), (-5, 3)), ((-5, 7.06), (-5, 9)), ((-5, 3), (-5, 4))): u = (Vector(q) - Vector(p)).normalized() * .075; lin(Vector(p) - u, Vector(q) + u, .15, zb + (.002 if p[1] == q[1] else .003))
    # frecce verso il punto di raccolta
    def freccia(x, y, a, L=1.1):
        c_, s_ = math.cos(a), math.sin(a); P = [(-L / 2, -.09), (.05, -.09), (.05, -.30), (L / 2, 0), (.05, .30), (.05, .09), (-L / 2, .09)]; P = [(x + p * c_ - q * s_, y + p * s_ + q * c_) for p, q in P]; b.quad([(p, q, zb + .001) for p, q in (P[0], P[1], P[5], P[6])], [P[0], P[1], P[5], P[6]]); b.quad([(p, q, zb + .001) for p, q in (P[2], P[3], P[4])], [P[2], P[3], P[4]])
    for x in (33, 23, 14.5, 5, .5): freccia(x, 3, math.pi)
    for y in (-33, -25, -18, -9, -2): freccia(-3, y, math.pi / 2)
    for y in (-33, -25, -18, -9, -2): freccia(37.8, y, math.pi / 2)
    freccia(.5, -37.8, math.pi); freccia(34.5, -37.8, 0)
    # zona di manovra merci: cornice e zebratura gialla
    x0, x1, y0, y1 = 19., 29., -43., -34.9
    for p, q in (((x0, y1), (x0, y0)), ((x1, y1), (x1, y0)), ((x0, y0 + .1), (x1, y0 + .1))): lin(p, q, .2, zb, g)
    def zebra(ax, bx, ay, by, passo=1.0, w=.16):
        k = ay - (bx - ax) + passo * .5
        while k < by:
            p, q = Vector((ax, k)), Vector((bx, k + bx - ax)); 
            if p.y < ay: p = Vector((ax + ay - k, ay))
            if q.y > by: q = Vector((ax + by - k, by))
            if (q - p).length > .15: lin(p, q, w, zb - .001, g)
            k += passo
    zebra(19.1, 21.3, -42.8, -34.95); zebra(26.2, 28.9, -42.8, -34.95)
    lin((21.35, -34.95), (21.35, -42.9), .15, zb, b); lin((26.15, -34.95), (26.15, -42.9), .15, zb, b)
    # corsia dei soccorsi a nord e posti auto a ovest
    for i in range(12): lin((41.5 - i * 3.2, 5.0), (40.0 - i * 3.2, 5.0), .12, zb, b)
    for i in range(7): y = -10 - i * 2.6; lin((-11.7, y), (-6.9, y), .12, zb, b)
    lin((-6.9, -10), (-6.9, -25.6), .12, zb, b)
    # cordoli
    c = f("Cordoli_Zoccolo", "Cemento_Esterno")
    for x0, y0, x1, y1 in ((CX0 - .15, CY1 - .15, CX0 + .05, CY0 + .15), (CX0, CY0 - .05, CX1, CY0 + .15), (CX0, CY1 - .15, CX1, CY1 + .05), (CX1 - .05, CY1 - .15, CX1 + .15, CANC[0] - .15), (CX1 - .05, CANC[1] + .0, CX1 + .15, CY0 + .15)): c.scatola(x0, y0, x1, y1, -.06, .14)
    # facciata: zoccolo in cemento, pannelli grecati, scossalina; aperture come in pianta
    w = f("Facciata", "Pannello_Facciata"); o_ = .035
    lati = dict(O=lambda t, k: (X0 - k, t), E=lambda t, k: (X1 + k, t), N=lambda t, k: (t, Y0 + k), S=lambda t, k: (t, Y1 - k)); nor = dict(O=(-1, 0), E=(1, 0), N=(0, 1), S=(0, -1)); est = dict(O=(Y1, Y0), E=(Y1, Y0), N=(X0, X1), S=(X0, X1))
    for l, p in lati.items():
        t0, t1 = est[l]; t0 -= o_; t1 += o_; tg = [(t0, t0, 0)] + VUOTI[l] + [(t1, t1, 0)]
        for (a0, a1, ha), (b0, b1, hb) in zip(tg, tg[1:]):
            c.muro(p(a1 - (0 if ha else .025), o_ + .025), p(b0 + (0 if hb else .025), o_ + .025), 0, .45, nor[l]); q0, q1 = p(a1, o_), p(b0, o_ + .025); w.muro(p(a1, o_), p(b0, o_), .45, H + .28, nor[l]); xs_ = sorted((p(a1, 0)[0], p(b0, o_ + .025)[0])); ys_ = sorted((p(a1, 0)[1], p(b0, o_ + .025)[1])); c.terra(xs_[0], ys_[0], xs_[1], ys_[1], .45)
            for t, (vh, sg) in ((a1, (ha, 1)), (b0, (hb, -1))):          # spallette
                if vh:
                    n_ = (0, -sg) if l in "OE" else (-sg, 0); (w.muro(p(t, 0), p(t, o_), .45, vh, n_), c.muro(p(t, 0), p(t, o_ + .025), 0, .45, n_))
        for a0, a1, h in VUOTI[l]: w.muro(p(a0, o_), p(a1, o_), h, H + .28, nor[l])
    return F


def arredi():
    """Pezzi ripetuti: disegnati una volta, cotti insieme, poi copiati ai loro posti."""
    a = Asset("Arredi_Esterni", 2048); T = dict(sporco=.45, col_sporco="#3a352c"); P = []
    zin = Mat("zincato", "#9a9fa1", .85, .45, var=.12, scala_var=6, **T); ver = Mat("verde", "#2f4a3b", 0, .45, var=.08, usura=(.2, "#6d6f6c", .5, .6), **T); gri = Mat("grigio", "#5a6166", 0, .45, var=.06, scala_var=4, **T); gia = Mat("giallo", "#d6a90f", 0, .45, var=.06, usura=(.45, "#4a4a48", .4, .6), spigolo=.004, **T); ner = Mat("nero", "#17181a", 0, .7, var=.12, **T); blu = Mat("blu", "#25476b", 0, .4, var=.05, scala_var=3, **T)
    vet = Mat("vetro", "#1a242b", 0, .06, var=.05, sporco=.2); cem = Mat("cemento", "#8f8e87", 0, .9, var=.15, grana=.3, scala_grana=150, **T); bia = Mat("bianco", "#dedfda", 0, .4, var=.05, **T); lamp = Mat("diffusore", "#e9ecea", 0, .3, var=.02, sporco=.2); ros = Mat("rosso", "#a4170f", 0, .4, var=.05, **T); plv = Mat("plastica_verde", "#2f6b3c", 0, .5, var=.08, scala_var=4, **T)
    n = 0
    def nuovo(nome):
        nonlocal n; n += 1; a.nodo(nome, (n * 14., 0, 0)); return nome, Matrix.Translation((n * 14., 0, 0))
    def add(nd, ob, m):
        ob = ob if isinstance(ob, list) else [ob]; trasforma(ob, nd[1]); a.add(nd[0], ob, m)
    # pensilina sopra le uscite: fronte +y, attacco a y=0
    N = nuovo("Pensilina"); add(N, box((2.1, 1.1, .05), (0, .55, 0), .008, 1), gri); add(N, box((2.1, .05, .12), (0, 1.09, .005), .008, 1), gri); add(N, [tubo([(s * .85, .02, .55), (s * .85, .95, .04)], .012, 6, 1) for s in (1, -1)], zin); add(N, [box((.10, .02, .12), (s * .85, .01, .55), 0) for s in (1, -1)], zin)
    N = nuovo("Lampada_Uscita"); add(N, box((.30, .09, .14), (0, .045, 0), .015, 2), gri); add(N, box((.24, .05, .10), (0, .10, -.005), .02, 2), lamp)
    N = nuovo("Faro_Parete"); add(N, box((.10, .22, .08), (0, .11, 0), .008, 1), gri); o = box((.42, .30, .10), (0, .0, 0), .015, 1); trasforma(o, Matrix.Translation((0, .36, .02)) @ Matrix.Rotation(math.radians(-22), 4, "X")); add(N, o, gri); o = box((.36, .24, .012), (0, 0, -.055), 0); trasforma(o, Matrix.Translation((0, .36, .02)) @ Matrix.Rotation(math.radians(-22), 4, "X")); add(N, o, lamp)
    N = nuovo("Dissuasore"); add(N, cil(.085, 1.05, (0, 0, 0), "z", 16, .03), gia); add(N, [cil(.0865, .13, (0, 0, h), "z", 16) for h in (.30, .68)], ner)
    N = nuovo("Pluviale"); add(N, cil(.055, 8.3, (0, .08, .12), "z", 10), gri); add(N, [box((.16, .10, .03), (0, .05, h), .004, 1) for h in (1.2, 4.2, 7.2)], zin); add(N, box((.26, .20, .24), (0, .10, 8.42), .01, 1), gri); add(N, tubo([(0, .08, .22), (0, .09, .10), (0, .20, .05)], .055, 10, 4), gri)
    N = nuovo("Finestra_Nastro"); add(N, box((4.0, .05, 1.0), (0, .015, 0), .008, 1), gri); add(N, [box((.93, .012, .86), (x, .040, 0), 0) for x in (-1.47, -.49, .49, 1.47)], vet)
    N = nuovo("Portale_Merci"); add(N, [box((.62, .42, 4.05), (s * 2.60, .21, 2.025), .06, 2) for s in (1, -1)] + [box((5.82, .42, .75), (0, .21, 4.42), .06, 2)], ner); add(N, [box((.12, .012, 3.1), (s * 2.60, .424, 2.0), 0) for s in (1, -1)], gia); add(N, box((.34, .10, .30), (3.25, .05, 1.35), .01, 1), gri); add(N, [cil(.026, .02, (3.25, .10, 1.35 + d), "y", 10) for d in (.07, -.07)], plv); add(N, [cil(.05, .06, (-3.20, .02, 2.85 + d), "y", 14, .01) for d in (.0, .15)], ros); add(N, box((.16, .05, .36), (-3.20, .02, 2.92), .01, 1), ner)
    N = nuovo("Paracolpo"); add(N, box((.26, .14, .60), (0, .07, 0), .025, 2), ner)
    N = nuovo("Palo_Recinzione"); add(N, box((.06, .06, 2.10), (0, 0, 1.18), .004, 1), ver); add(N, box((.066, .066, .02), (0, 0, 2.235), .004, 1), ner)
    N = nuovo("Pilastro_Cancello"); add(N, box((.40, .40, 2.25), (0, 0, 1.125), .02, 2), cem); add(N, box((.50, .50, .08), (0, 0, 2.29), .02, 2), cem)
    N = nuovo("Cancello_Scorrevole"); L = 4.9; add(N, [box((.07, L, .09), (0, 0, .16), .004, 1), box((.06, L, .06), (0, 0, 1.92), .004, 1), box((.05, L, .05), (0, 0, 1.0), .004, 1)] + [box((.06, .06, 1.8), (0, s * (L / 2 - .03), 1.03), .004, 1) for s in (1, -1)] + [box((.026, .026, 1.72), (0, -L / 2 + .16 + i * .147, 1.04), 0) for i in range(32)], ver); add(N, [cil(.06, .03, (-.015, s * 1.9, .07), "x", 14) for s in (1, -1)], zin)
    N = nuovo("Lampione"); add(N, [cil(.085, 7.0, (0, 0, 0), "z", 12, 0, .045)], zin); add(N, tubo([(0, 0, 6.9), (0, .35, 7.12), (0, 1.0, 7.22)], .032, 8, 5), zin); add(N, box((.26, .62, .09), (0, 1.25, 7.22), .025, 2), gri); add(N, box((.20, .50, .012), (0, 1.25, 7.171), 0), lamp); add(N, cil(.24, .12, (0, 0, 0), "z", 16, .02), cem)
    N = nuovo("Palo_Punto_Raccolta"); add(N, [cil(.030, 2.75, (0, 0, 0), "z", 14, .004)], zin); add(N, cil(.16, .06, (0, 0, 0), "z", 16, .015), cem); add(N, [box((.075, .05, .035), (0, .02, h), .004, 1) for h in (2.38, 2.60)], zin)
    N = nuovo("Cassonetto"); o = box((1.30, .95, .95), (0, 0, .68), .05, 2)
    for v_ in o.data.vertices: k = .84 + .16 * (v_.co.z - .2) / .96; v_.co.x *= k; v_.co.y *= k
    add(N, o, plv); add(N, box((1.38, 1.05, .10), (0, 0, 1.20), .04, 2), plv); add(N, [cil(.09, .05, (sx * .48 - .025, sy * .32, .09), "x", 12, .01) for sx in (1, -1) for sy in (1, -1)], ner); add(N, [tubo([(-.5, s * .53, 1.05), (.5, s * .53, 1.05)], .018, 6, 1) for s in (1, -1)], ner)
    N = nuovo("Portabici"); add(N, [tubo([(x, -.25, 0), (x, -.25, .55), (x, 0, .72), (x, .25, .55), (x, .25, 0)], .02, 8, 9) for x in (-1.0, -.5, 0, .5, 1.0)] + [box((2.3, .05, .04), (0, s * .25, .03), .004, 1) for s in (1, -1)], zin)
    N = nuovo("Unita_Esterna"); add(N, box((1.0, .42, 1.25), (0, .32, .78), .02, 2), bia); add(N, [cil(.24, .02, (0, .525, .5 + d), "y", 20) for d in (.0, .55)], ner); add(N, [tubo(cerchio3(r, (0, .55, .5 + d)), .005, 4, 16, chiuso=True) for d in (.0, .55) for r in (.08, .16, .235)], gri); add(N, [box((.05, .5, .12), (s * .4, .3, .06), 0) for s in (1, -1)], zin)
    return a


def cerchio3(r, c): return [(c[0] + r * math.cos(t), c[1], c[2] + r * math.sin(t)) for t in [2 * math.pi * k / 8 for k in range(8)]]


def posti():
    """nome del pezzo -> [(x, y, z, giro in gradi)]; giro 0 = fronte verso +y (nord)."""
    P = {}; g = dict(N=0, O=90, S=180, E=-90); o = .035
    def su(l, t, z, extra=0): return dict(N=(t, Y0 + o + extra), S=(t, Y1 - o - extra), O=(X0 - o - extra, t), E=(X1 + o + extra, t))[l] + (z, g[l])
    por = [("O", -13.9), ("E", -13.9), ("N", 10.8), ("N", 18.85), ("N", 27.8), ("S", 3.85), ("S", 31.35)]
    P["Pensilina"] = [su(l, t, 2.72) for l, t in por]; P["Lampada_Uscita"] = [su(l, t, 3.5) for l, t in por]
    P["Faro_Parete"] = [su("N", x, 6.2) for x in (4.5, 23.4)] + [su("O", y, 6.2) for y in (-6, -26)] + [su("E", y, 6.2) for y in (-6, -26)] + [su("S", x, 6.2) for x in (12, 20.6, 26.9)]
    P["Pluviale"] = [su(l, t, 0, .02) for l, t in (("N", .35), ("N", 14.8), ("N", 34.4), ("S", .35), ("S", 17.0), ("S", 34.4))]
    P["Finestra_Nastro"] = [su("N", x, 6.9) for x in (8.5, 14 + 4.9, 28.6)] + [su("O", y, 6.9) for y in (-10.5, -17.4, -31)] + [su("E", y, 6.9) for y in (-10.5, -17.4, -31)] + [su("S", x, 6.9) for x in (7.5, 14.2, 31)]
    P["Portale_Merci"] = [su("S", 23.75, 0)]; P["Paracolpo"] = []
    P["Dissuasore"] = [(x, Y1 - 1.0, 0, 0) for x in (20.35, 27.15)] + [(x, Y1 - .45, 0, 0) for x in (20.0, 27.5)] + [(CX1 - .7, CANC[0] - .75, 0, 0)]
    pal = []; pan = []
    def tratto(p, q):
        p, q = Vector(p), Vector(q); n = max(1, round((q - p).length / 2.5))
        for i in range(n + 1): a = p.lerp(q, i / n); pal.append((a.x, a.y, 0, 0))
        pan.append((p, q))
    e = .05; tratto((CX0 - e, CY0 + e), (CX1 + e, CY0 + e)); tratto((CX0 - e, CY1 - e), (CX1 + e, CY1 - e)); tratto((CX0 - e, CY1 - e), (CX0 - e, CY0 + e)); tratto((CX1 + e, CY1 - e), (CX1 + e, CANC[0] - .3))
    vis = {}; [vis.setdefault((round(p[0], 2), round(p[1], 2)), p) for p in pal]; P["Palo_Recinzione"] = list(vis.values()); P["_reti"] = pan
    P["Pilastro_Cancello"] = [(CX1 + .05, CANC[0] - .1, 0, 0)]; P["Cancello_Scorrevole"] = [(CX1 - .22, CANC[0] - 2.75, 0, 0)]
    P["Lampione"] = [(-11.4, -5.5, 0, -90), (-11.4, -30, 0, -90), (12, 9.5, 0, 180), (30, 9.5, 0, 180), (42.3, -14, 0, 90), (42.3, -34, 0, 90), (12, -42.5, 0, 0)]
    P["Palo_Punto_Raccolta"] = [(-10.55, 8.55, 0, 135)]; P["Cassonetto"] = [(8.2, -35.6, 0, 180), (9.8, -35.62, 0, 176)]; P["Portabici"] = [(-9.4, -28.2, 0, 0)]; P["Unita_Esterna"] = [su("O", -20.5, 0), su("O", -22.1, 0)]
    return P


def monta(a, F, P):
    r = bpy.data.objects.new("Esterno", None); bpy.context.collection.objects.link(r); ob = []; conta = {}
    for s in F.values(): o = s.oggetto(); o.parent = r; ob.append(o)
    rt = Foglio("Rete", "Rete_Recinzione")
    for p, q in P["_reti"]: u = (q - p).normalized(); L = (q - p).length; rt.quad([(p.x, p.y, .16), (q.x, q.y, .16), (q.x, q.y, 2.16), (p.x, p.y, 2.16)], [(0, 0), (L, 0), (L, 2.0), (0, 2.0)])
    o = rt.oggetto(); o.parent = r; ob.append(o)
    for n, nd in a.nodi.items():
        b = nd["ob"]; b.data.transform(Matrix.Translation(-nd["perno"])); 
        if "pl" in b.data.attributes: b.data.attributes.remove(b.data.attributes["pl"])
        for i, (x, y, z, g) in enumerate(P[n]):
            c = bpy.data.objects.new(f"{n}_{i + 1:02d}", b.data); bpy.context.collection.objects.link(c); c.location = (x, y, z); c.rotation_euler = (0, 0, math.radians(g)); c.parent = r; ob.append(c); conta[n] = (len(b.data.polygons), i + 1)
        b.hide_render = True; bpy.context.collection.objects.unlink(b)
    return r, ob, conta


def esporta(objs, p):
    """Come qz.esporta, ma i pezzi condividono la mesh (convertita una volta sola) e hanno un giro proprio."""
    from types import SimpleNamespace
    from io_scene_fbx import export_fbx_bin
    C = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); me = {o.data for o in objs if o.type == "MESH"}; ang = {o: o.rotation_euler.z for o in objs}
    def gira(va):
        for m in me: m.transform(C)
        for o in objs: o.location = C @ o.location; o.rotation_euler = (0, ang[o], 0) if va else (0, 0, ang[o])
        bpy.context.view_layer.update()
    gira(True); bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    export_fbx_bin.save(SimpleNamespace(report=lambda *a: print(*a)), bpy.context, filepath=p, use_selection=True, axis_forward="Z", axis_up="Y", global_matrix=Matrix(), bake_space_transform=False, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP", object_types={"EMPTY", "MESH"}, use_custom_props=False)
    gira(False)


def finta_scena():
    """Muri e tetto semplici, solo per le foto."""
    F = Foglio("prova", "Cemento_Esterno"); F.scatola(X0 + .02, Y1 + .02, X1 - .02, Y0 - .02, 0, H + .1); o = F.oggetto(); return o


if __name__ == "__main__":
    bozza = "bozza" in sys.argv; pulisci(); F = superfici(); a = arredi(); a.chiudi(); print("TRI arredi", {k: len(n["ob"].data.polygons) for k, n in a.nodi.items()})
    if bozza:
        for m in a.mats.values(): p = m.bsdf; m.L(m.col, p.inputs["Base Color"]); m.L(p.outputs[0], m.out.inputs[0])
    else: a.dir = D_; a.cuoci(ao_dist=.4)
    P = posti(); r, ob, conta = monta(a, F, P); t = {o.name: len(o.data.polygons) * 2 for o in ob if o.data.materials and o.data.materials[0].name in PASSO}; print("superfici", t); print("arredi", conta, sum(x * y for x, y in conta.values()) + sum(t.values()))
    if not bozza:
        a.dir = D_; esporta([r] + ob, D_ + "/Esterno.fbx"); d = {}
        json.dump(dict(modello="Esterno", origine="angolo nord-ovest dell'edificio, come la pianta Rev07", triangoli=sum(x * y for x, y in conta.values()) + sum(t.values()), materiali=list(PASSO) + ["Arredi_Esterni"], pezzi={n: [dict(x=round(x, 3), y=round(z, 3), z=round(y, 3), giro_y=-g) for x, y, z, g in v] for n, v in P.items() if n[0] != "_"}), open(D_ + "/Esterno.json", "w"), indent=1, ensure_ascii=False)
        bpy.ops.wm.save_as_mainfile(filepath="/home/user/lav/out/esterno.blend")
    import foto_mie; finta_scena(); foto_mie.esterno(D_ + "/Esterno", sys.argv)
