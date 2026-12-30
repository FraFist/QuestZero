"""Gruppi di arredo per riempire il magazzino con poco peso: ogni gruppo e' un solo modello con un solo materiale. Uso: python riempimento.py [nome ...]
I gruppi da parete hanno l'origine a terra sul filo del muro (y = 0) e guardano -Y; gli altri hanno l'origine a terra al centro."""
import sys, math, random
import qz
from qz import *
from imballaggi import mat_comuni, etichetta_uv, mat_cartone
from ambiente import ral, m_legno
from magazzino import adesivo, T, Ro
from uffici import nuovo, cassa

qz.LEGGERO = True
def zinco(): return Mat("zincato", "#9aa0a2", .85, .42, var=.12, sporco=.35)
def pannello(a, nodo, file, w, h, pos, peso=1.6, ruvido=.35): adesivo(a, nodo, file, w, h, pos, peso=peso, ruvido=ruvido)


def distributori():
    """Distributore di snack, macchina del caffe', boccione dell'acqua e cestino. Largo 2,35 m."""
    a, m = nuovo("Distributori", 2048); neri = ral("nero", "#1d2024", ruvido=.4); gri = ral("grigio", "#aeb3b5"); a.nodo("Corpo")
    for x, w, d in ((-.70, .90, .80), (.12, .65, .70)):
        cassa(a, "Corpo", (w, d, 1.74), (x, -d / 2, .97), neri, .6, .012); cassa(a, "Corpo", (w - .06, d - .08, .10), (x, -d / 2, .05), m["nero"], .3)
    a.nodo("Luce_Snack", (-.78, -.806, 1.12), "Corpo"); pannello(a, "Luce_Snack", "dist_snack", .68, 1.36, (-.78, -.806, 1.12), 1.5, .12)
    cassa(a, "Corpo", (.13, .012, .34), (-.335, -.806, 1.20), gri); cassa(a, "Corpo", (.62, .012, .16), (-.78, -.806, .30), m["nero"])
    for i in range(3): cassa(a, "Corpo", (.09, .006, .040), (-.335, -.814, 1.31 - i * .075), m["nero"] if i else Mat("lcd", "#5fae7a", 0, .2, sporco=0), 1)
    a.nodo("Luce_Caffe", (.12, -.706, 1.18), "Corpo"); pannello(a, "Luce_Caffe", "dist_caffe", .55, 1.20, (.12, -.706, 1.18), 1.4, .2)
    cassa(a, "Corpo", (.30, .014, .30), (.12, -.706, .39), gri); cassa(a, "Corpo", (.22, .006, .22), (.12, -.715, .39), m["nero"])
    cassa(a, "Corpo", (.32, .32, .98), (.70, -.19, .49), ral("bianco", "#d6d8d6"), .8, .012); cassa(a, "Corpo", (.22, .008, .20), (.70, -.352, .74), m["nero"])
    a.add("Corpo", tornio([(0, 0), (.055, 0), (.06, .05), (.135, .11), (.135, .36), (.12, .39), (0, .39)], (.70, -.19, .97), "z", 28), Mat("boccione", "#7fb2cf", 0, .1, var=.03, sporco=.05), .8)
    for x, c in ((.655, "#2c62a8"), (.745, "#a5201a")): cassa(a, "Corpo", (.030, .045, .030), (x, -.37, .80), ral("rub" + c, c))
    a.add("Corpo", tornio([(0, 0), (.15, 0), (.18, .60), (.16, .60), (.155, .50), (0, .50)], (1.08, -.22, 0), "z", 28), gri, .7)
    a.tutto(ao_dist=.2, viste=[dict(az=-22, el=10)])


def tavolo_pausa():
    """Tavolo rotondo con quattro sedie, due tazze e un giornale. Diametro d'ingombro 2,0 m."""
    a, m = nuovo("Tavolo_Pausa", 1024); a.nodo("Tavolo"); bia = Mat("piano", "#d9d6cd", 0, .4, var=.04, sporco=.2); blu = ral("scocca", "#2b5a8c", ruvido=.5)
    qz.LEGGERO = False; a.add("Tavolo", cil(.45, .030, (0, 0, .71), "z", 28), bia, .9); qz.LEGGERO = True
    a.add("Tavolo", cil(.035, .69, (0, 0, .02), "z", 20), m["acc"], .5); a.add("Tavolo", cil(.26, .020, (0, 0, 0), "z", 36), m["nero"], .5)
    for k, g in enumerate((38, 128, 217, 311)):
        M = Ro(math.radians(g), 4, "Z") @ T((0, .70 + .04 * (k % 2), 0)) @ Ro(math.radians((9, -14, 6, -4)[k]), 4, "Z")
        a.add("Tavolo", trasforma(lastra(rett(.42, .40, .07, 2), .022, (0, 0, .44), "z"), M), blu, .8)
        d = lastra(rett(.40, .30, .07, 2), .020, (0, .01, 0)); d.data.transform(M @ T((0, .215, .72)) @ Ro(math.radians(-9), 4, "X")); a.add("Tavolo", d, blu, .8)
        for s in (-1, 1):
            a.add("Tavolo", trasforma(tubo([(s * .18, -.17, .44), (s * .21, -.21, 0)], .011, 10, liscio=False), M), m["acc"], .4)
            a.add("Tavolo", trasforma(tubo([(s * .21, .22, 0), (s * .18, .17, .44), (s * .17, .225, .70)], .011, 10, liscio=False), M), m["acc"], .4)
    for x, y in ((.16, -.10), (-.20, .12)): a.add("Tavolo", tornio([(0, 0), (.028, 0), (.036, .085), (.032, .085), (.028, .012), (0, .012)], (x, y, .74), "z", 20), Mat("tazza%d" % (x > 0), "#e8e4da" if x > 0 else "#a3362a", 0, .3))
    b = box((.22, .30, .006), (0, 0, 0)); b.data.transform(T((-.05, -.20, .744)) @ Ro(.5, 4, "Z")); a.add("Tavolo", b, Mat("rivista", "#c9c6bb", 0, .6, sporco=.2)); a.tutto(ao_dist=.15, viste=[dict(az=-25, el=22)])


def spogliatoio():
    """Sei armadietti da parete con panca davanti. Largo 2,46 m, profondo 1,35."""
    a, m = nuovo("Spogliatoio", 1024); g = ral("scocca", "#8d9699", ruvido=.45); an = ral("anta", "#2f5f8f", ruvido=.42); ner = Mat("scuro", "#101112", 0, .8, var=0, sporco=0); a.nodo("Armadietti")
    cassa(a, "Armadietti", (2.46, .49, 1.70), (0, -.25, .95), g, .5); cassa(a, "Armadietti", (2.40, .44, .10), (0, -.25, .05), ner, .2)
    for i in range(6):
        x = -1.025 + i * .41; cassa(a, "Armadietti", (.392, .016, 1.66), (x, -.503, .95), an, .8); cassa(a, "Armadietti", (.018, .020, .10), (x + .15, -.518, .98), m["nero"], 1)
        for z in (1.62, 1.585, 1.55, .36, .325): cassa(a, "Armadietti", (.20, .002, .010), (x, -.5125, z), ner, .8)
        cassa(a, "Armadietti", (.075, .002, .035), (x, -.5125, 1.47), Mat("targhetta", "#e6e6df", 0, .5, sporco=.1), 1)
    cassa(a, "Armadietti", (.44, .34, .26), (-.72, -.26, 1.93), mat_cartone(1), .8); a.add("Armadietti", tornio([(0, .15), (.06, .145), (.115, .09), (.13, .02), (.165, .005), (.16, 0), (0, 0)], (.55, -.26, 1.80), "z", 28), ral("casco", "#d9a212", ruvido=.3), 1)
    a.nodo("Panca", (0, -1.16, 0), "Armadietti"); leg = m_legno()
    for y in (-1.27, -1.16, -1.05): cassa(a, "Panca", (2.0, .095, .028), (0, y, .436), leg, .8)
    for x in (-.80, .80): cassa(a, "Panca", (.04, .30, .03), (x, -1.16, .407), m["nero"], .5); [cassa(a, "Panca", (.04, .03, .39), (x, y, .195), m["nero"], .5) for y in (-1.29, -1.03)]; cassa(a, "Panca", (.04, .24, .03), (x, -1.16, .09), m["nero"], .4)
    a.tutto(ao_dist=.15, viste=[dict(az=-25, el=14)])


def lavabo():
    """Lavello di servizio con specchio, sapone e carta. Largo 1,30 m."""
    a, m = nuovo("Lavabo_Servizi"); bia = Mat("ceramica", "#dfe2e1", 0, .15, var=.02, sporco=.15); gri = ral("mobile", "#737b7f"); a.nodo("Lavabo")
    cassa(a, "Lavabo", (1.20, .46, .70), (0, -.24, .45), gri, .6); cassa(a, "Lavabo", (1.14, .40, .10), (0, -.24, .05), m["nero"], .2)
    for s in (-1, 1): cassa(a, "Lavabo", (.585, .014, .66), (s * .297, -.475, .45), gri, .7); cassa(a, "Lavabo", (.014, .018, .14), (s * .05, -.49, .60), m["acc"])
    w, d = .27, .16   # piano con la vasca incassata
    a.add("Lavabo", lastra([(-.65, -.52), (.65, -.52), (.65, 0), (-.65, 0)], .040, (0, 0, .80), "z", fori=[[(x, y - .27) for x, y in rett(2 * w, 2 * d, .06, 2)]]), bia, .8)
    a.add("Lavabo", box((2 * w + .02, 2 * d + .02, .006), (0, -.27, .70)), bia, .6)
    a.add("Lavabo", tubo([(0, -.07, .84), (0, -.07, 1.06), (0, -.10, 1.11), (0, -.20, 1.10), (0, -.22, 1.05)], .013, 14, 14), m["acc"]); cassa(a, "Lavabo", (.014, .07, .014), (.045, -.08, .89), m["acc"])
    cassa(a, "Lavabo", (.84, .018, .64), (0, -.010, 1.58), m["acc"], .4); a.nodo("Specchio", (0, -.021, 1.58), "Lavabo", extra="QZ_Specchio"); a.add("Specchio", box((.80, .002, .60), (0, -.021, 1.58)))
    cassa(a, "Lavabo", (.27, .11, .34), (.60, -.055, 1.42), bia, .8, .012); cassa(a, "Lavabo", (.20, .07, .05), (.60, -.065, 1.225), Mat("carta", "#cfc8b6", 0, .9), .8); cassa(a, "Lavabo", (.09, .09, .18), (-.52, -.045, 1.24), bia, .9, .010)
    a.tutto(ao_dist=.12, viste=[dict(az=-22, el=16)])


def pianta(a, nodo, x, y, m, R):
    a.add(nodo, tornio([(0, 0), (.13, 0), (.175, .32), (.155, .32), (.150, .28), (0, .28)], (x, y, 0), "z", 28), Mat("vaso", "#b9b4a8", 0, .6, var=.06, sporco=.3), .7)
    fo = [Mat("foglia%d" % k, c, 0, .45, var=.18, scala_var=9, sporco=.1) for k, c in enumerate(("#2f5a2c", "#456f33"))]
    for i in range(15):
        g = i * 2.4 + R.uniform(-.2, .2); l = R.uniform(.55, 1.0); ap = R.uniform(.25, .75); lar = R.uniform(.05, .075)
        bm = bmesh.new(); an = []   # foglia chiusa: due bordi e una costola 1 cm piu' sotto
        for t, k in ((0, .15), (.35, .8), (.7, 1)):
            r = .04 + ap * l * t * t * .9; z = .28 + l * (t - .30 * ap * t * t)
            an.append([bm.verts.new((x + r * math.cos(g) - q * lar * k * math.sin(g), min(y + r * math.sin(g) + q * lar * k * math.cos(g), -.02), z - b)) for q, b in ((-1, 0), (1, 0), (0, .012))])
        r = .04 + ap * l * .9; pu = bm.verts.new((x + r * math.cos(g), min(y + r * math.sin(g), -.02), .28 + l * (1 - .30 * ap))); bm.faces.new(an[0][::-1])
        for u, v in zip(an, an[1:]): [bm.faces.new((u[q], u[(q + 1) % 3], v[(q + 1) % 3], v[q])) for q in range(3)]
        for q in range(3): bm.faces.new((an[2][q], an[2][(q + 1) % 3], pu))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        a.add(nodo, qz._obj(bm), fo[i % 2], .9)


def ufficio():
    """Parete d'ufficio: scaffale con faldoni, stampante multifunzione, pianta e appendiabiti con giacca. Larga 3,5 m."""
    a, m = nuovo("Parete_Ufficio", 2048); R = random.Random(4); g = ral("scocca", "#b9bdbc", ruvido=.5); a.nodo("Parete")
    W, H = 1.40, 1.98; x0 = -1.0
    for s in (-1, 1): cassa(a, "Parete", (.025, .40, H), (x0 + s * (W / 2 - .0125), -.20, H / 2), g, .6)
    cassa(a, "Parete", (W - .05, .008, H - .04), (x0, -.006, H / 2), g, .4)
    for i, z in enumerate((.05, .43, .81, 1.19, 1.57, H - .013)):
        cassa(a, "Parete", (W - .05, .38, .024), (x0, -.195, z), g, .5)
        if i < 5 and i != 3: cassa(a, "Parete", (W - .07, .26, .30), (x0, -.170, z + .163), m["nero"], .2); pannello(a, "Parete", "faldoni%d" % (i % 3), W - .07, .315, (x0, -.302, z + .170), 1.3, .5)
    cassa(a, "Parete", (.36, .28, .24), (x0 - .42, -.20, 1.323), mat_cartone(0), .8); cassa(a, "Parete", (.30, .22, .10), (x0 + .02, -.20, 1.253), Mat("carta", "#e2e0d6", 0, .8), .8); cassa(a, "Parete", (.30, .22, .06), (x0 + .03, -.21, 1.333), Mat("risma", "#2b6aa8", 0, .5), .8)
    a.add("Parete", tornio([(0, 0), (.05, 0), (.075, .20), (.05, .24), (.045, .24), (0, .10)], (x0 + .46, -.20, 1.203), "z", 24), Mat("vasetto", "#a4552e", 0, .6))
    b = Mat("plastica", "#d3d6d5", 0, .45, var=.03, sporco=.2); s = Mat("scura", "#35393d", 0, .4, sporco=.2); x = .25   # multifunzione
    cassa(a, "Parete", (.60, .60, .62), (x, -.34, .35), b, .8, .012); cassa(a, "Parete", (.56, .56, .04), (x, -.34, .02), m["nero"], .2)
    for k in range(3): cassa(a, "Parete", (.55, .012, .165), (x, -.643, .17 + k * .185), b, .8); cassa(a, "Parete", (.20, .006, .022), (x, -.651, .21 + k * .185), s, .8)
    cassa(a, "Parete", (.52, .50, .10), (x, -.31, .71), s, .6); cassa(a, "Parete", (.60, .60, .16), (x, -.34, .84), b, .8, .012); cassa(a, "Parete", (.58, .52, .11), (x, -.30, .975), s, .8, .015); cassa(a, "Parete", (.44, .30, .004), (x, -.40, .765), Mat("fogli", "#eceae2", 0, .7), .8)
    q = box((.28, .012, .15), (0, 0, 0)); q.data.transform(T((x + .10, -.665, .94)) @ Ro(math.radians(-38), 4, "X")); a.add("Parete", q, s); q = box((.17, .004, .10), (0, 0, 0)); q.data.transform(T((x + .10, -.671, .945)) @ Ro(math.radians(-38), 4, "X") @ T((0, -.002, 0))); a.add("Parete", q, Mat("lcd", "#5b9bd0", 0, .15, sporco=0))
    pianta(a, "Parete", .88, -.42, m, R)
    x = 1.42; a.add("Parete", cil(.018, 1.75, (x, -.30, .02), "z", 16), m["nero"], .6); a.add("Parete", cil(.18, .025, (x, -.30, 0), "z", 32), m["nero"], .5)
    for k in range(4):
        v = Ro(math.radians(45 + 90 * k), 4, "Z"); M = T((x, -.30, 0)) @ v; a.add("Parete", trasforma(tubo([(0, 0, 1.64), (.11, 0, 1.62), (.16, 0, 1.70)], .009, 10, liscio=False), M), m["nero"], .7)
    gi = lastra([(-.20, 1.02), (.20, 1.02), (.225, 1.40), (.17, 1.62), (.05, 1.685), (-.05, 1.685), (-.17, 1.62), (-.225, 1.40)], .11, (x + .02, -.36, 0), r=.03, seg=1); a.add("Parete", gi, Mat("giacca", "#cf6a1c", 0, .85, var=.08, scala_var=14, sporco=.35), 1)
    for q in (-1, 1): a.add("Parete", spazza([(.055 * math.cos(k * math.pi / 4), .055 * math.sin(k * math.pi / 4)) for k in range(8)], [(x + .02 + q * .16, -.415, 1.60), (x + .02 + q * .235, -.415, 1.42), (x + .02 + q * .245, -.415, 1.08)], su=(0, 1, 0)), Mat("giacca", "#cf6a1c"), .8)
    cassa(a, "Parete", (.43, .116, .045), (x + .02, -.415, 1.20), Mat("riflesso", "#cfd3d2", 0, .3), 1)
    a.tutto(ao_dist=.18, viste=[dict(az=-20, el=10)])


def lavagna():
    """Lavagna dei turni con orologio. Da parete: origine al centro della lavagna."""
    a, m = nuovo("Lavagna_Turni", 1024); a.nodo("Lavagna"); cassa(a, "Lavagna", (1.56, .022, 1.02), (0, -.011, 0), m["acc"], .5); pannello(a, "Lavagna", "lavagna", 1.50, .97, (0, -.0230, 0), 1.2, .15); cassa(a, "Lavagna", (.70, .07, .016), (0, -.055, -.505), m["acc"], .6)
    for i, c in enumerate(("#1f3d78", "#a8261c", "#2b6b46")): a.add("Lavagna", cil(.009, .13, (-.25 + i * .16, -.06, -.488), "x", 12), ral("penna" + c, c), .8)
    qz.LEGGERO = False; a.add("Lavagna", cil(.17, .04, (1.10, 0, .28), "-y", 28), m["nero"], .7); q = cil(.155, .003, (1.10, -.040, .28), "-y", 28); qz.LEGGERO = True
    o = Mat("quadrante", "#ffffff", 0, .3, var=0, sporco=0); etichetta_uv(q, o, "orologio", .31, .31); a.add("Lavagna", q, o, 1.4); a.tutto(ao_dist=.05, viste=[dict(az=-16, el=4)])


def avvisi():
    """Bacheca della sicurezza. Da parete: origine al centro."""
    a, m = nuovo("Bacheca_Sicurezza", 1024); a.nodo("Bacheca"); cassa(a, "Bacheca", (1.66, .030, 1.06), (0, -.015, 0), m["acc"], .5); pannello(a, "Bacheca", "avvisi", 1.60, 1.0, (0, -.0312, 0), 1.2, .7); a.tutto(ao_dist=.05, viste=[dict(az=-16, el=4)])


def imballo():
    """Scaffale leggero con materiale da imballo e tre rotoli di pluriball a terra. Largo 3,5 m."""
    a, m = nuovo("Materiale_Imballo", 1024); z = zinco(); a.nodo("Scaffale"); ca = [mat_cartone(k) for k in range(4)]; x0 = -.50; R = random.Random(8)
    for x in (-1.2, 0, 1.2):
        for y in (-.62, -.05): cassa(a, "Scaffale", (.035, .035, 2.05), (x0 + x, y, 1.025), z, .6)
    for h in (.12, .72, 1.32, 1.95): cassa(a, "Scaffale", (2.42, .62, .030), (x0, -.335, h), z, .5)
    for k in range(5): cassa(a, "Scaffale", (.95, .50, .085), (x0 - .60 + R.uniform(-.02, .02), -.33 + R.uniform(-.02, .02), .18 + k * .09), ca[k % 4], .7)   # cartoni piegati
    for k in range(4): cassa(a, "Scaffale", (.85, .48, .07), (x0 + .62 + R.uniform(-.03, .03), -.33, .172 + k * .074), ca[(k + 1) % 4], .7)
    for i, (x, w, h) in enumerate(((-.95, .40, .34), (-.50, .38, .28), (.22, .44, .36), (.72, .36, .24), (1.02, .20, .40))): cassa(a, "Scaffale", (w, .42, h), (x0 + x, -.34 - .02 * (i % 2), .737 + h / 2), ca[i % 4], .8); cassa(a, "Scaffale", (w, .002, .05), (x0 + x, -.552 - .02 * (i % 2), .737 + h * .55), Mat("nastro", "#8d6a35", 0, .25), .7)
    na = Mat("nastri", "#a87d3d", 0, .3, sporco=.1); fi = Mat("film", "#aeb9bd", 0, .15, var=.05, sporco=.1)
    for i in range(6): a.add("Scaffale", cil(.065, .05 + .05 * (i % 3), (x0 - 1.0 + i * .16, -.42, 1.337), "z", 20), na, .7)
    for i in range(5): a.add("Scaffale", cil(.055, .50, (x0 + .22 + i * .118, -.58, 1.392), "y", 20), fi, .7)
    for i in range(4): a.add("Scaffale", cil(.055, .50, (x0 + .28 + i * .118, -.58, 1.494), "y", 20), fi, .7)
    for x in (-.75, .55): cassa(a, "Scaffale", (.80, .50, .26), (x0 + x, -.33, 2.095), ca[2 if x > 0 else 0], .7)
    qz.LEGGERO = False
    for i, (x, y, r, h) in enumerate(((.98, -.30, .24, 1.20), (1.47, -.27, .22, 1.50), (1.28, -.66, .19, 1.0))): a.add("Scaffale", tornio([(0, .01), (.045, .01), (.045, 0), (r, 0), (r, h), (.045, h), (.045, h - .06), (0, h - .06)], (x, y, 0), "z", 22), Mat("bolle%d" % (i % 2), ("#cbd6d9", "#c79a63")[i % 2], 0, (.22, .8)[i % 2], var=.08, scala_var=60, sporco=.15, grana=.5, scala_grana=90), .8)
    qz.LEGGERO = True; a.tutto(ao_dist=.2, viste=[dict(az=-24, el=14)])


def cartoni():
    """Pallet di scatole piegate, legate con la reggia: 1,20 x 0,80 x 1,05 m."""
    a, m = nuovo("Pallet_Cartoni_Piegati"); L = m_legno(); a.nodo("Pallet"); R = random.Random(3)
    for y in (-.33, 0, .33): cassa(a, "Pallet", (1.2, .10, .022), (0, y, .011), L, .6); [cassa(a, "Pallet", (.13, .10, .078), (x, y, .061), L, .6) for x in (-.53, 0, .53)]
    for i in range(7): cassa(a, "Pallet", (.10, .80, .022), (-.55 + i * .1833, 0, .111), L, .6)
    for i in range(6): cassa(a, "Pallet", (1.12, .74, .146), (R.uniform(-.02, .02), R.uniform(-.015, .015), .196 + i * .150), mat_cartone(i % 4), .8)
    re = Mat("reggia", "#1b1d20", 0, .3, sporco=.05)
    for x in (-.32, .32): cassa(a, "Pallet", (.016, .785, .004), (x, 0, 1.022), re, .8); [cassa(a, "Pallet", (.016, .004, .90), (x, s * .391, .573), re, .8) for s in (-1, 1)]
    a.tutto(ao_dist=.15, viste=[dict(az=-28, el=16)])


def avvolgitrice():
    """Avvolgipallet: piatto girevole da 1,5 m e colonna con il rullo del film. Il pallet da avvolgere va al centro del piatto (origine), 8 cm piu' su."""
    a, m = nuovo("Avvolgitrice_Pallet", 1024); g = ral("macchina", "#2b5f8a", ruvido=.4); sc = ral("scuro", "#26292d"); z = zinco(); a.nodo("Base")
    cassa(a, "Base", (.60, 1.25, .07), (0, .95, .035), sc, .5); qz.LEGGERO = False; a.add("Base", cil(.80, .045, (0, 0, 0), "z", 32), sc, .4); a.nodo("Piatto", (0, 0, .045), "Base"); a.add("Piatto", cil(.75, .035, (0, 0, .045), "z", 32), z, .7); qz.LEGGERO = True
    cassa(a, "Base", (.40, .34, 2.25), (0, 1.35, 1.125), g, .8, .015); cassa(a, "Base", (.12, .02, 2.05), (0, 1.172, 1.14), sc, .6); cassa(a, "Base", (.30, .10, .40), (.0, 1.55, 1.30), sc, .8)
    a.nodo("Carrello", (0, 1.10, .95), "Base"); cassa(a, "Carrello", (.34, .16, .62), (.05, 1.09, .95), sc, .8, .010); a.add("Carrello", cil(.095, .50, (-.24, 1.02, .70), "z", 28), Mat("film", "#b4c3c9", 0, .12, var=.05, sporco=.05), .8); [cassa(a, "Carrello", (.30, .20, .018), (-.20, 1.05, h), sc, .7) for h in (.69, 1.21)]
    cassa(a, "Base", (.26, .012, .34), (.0, 1.606, 1.32), Mat("pannello", "#c9cccb", 0, .4), .8)
    for i, c in enumerate(("#2f8a4a", "#c9a017", "#a5201a")): a.add("Base", cil(.018, .016, (-.07 + i * .07, 1.612, 1.24), "y", 16), ral("t" + c, c))
    cassa(a, "Base", (.14, .004, .08), (0, 1.614, 1.38), Mat("lcd", "#5fae7a", 0, .2, sporco=0)); q = box((1.0, .0012, .06), (0, 0, 0)); et = Mat("strisce", "#ffffff", 0, .5, sporco=.35); etichetta_uv(q, et, "strisce", 1.08, .09); q.data.transform(T((.301, .95, .035)) @ Ro(math.pi / 2, 4, "Z")); a.add("Base", q, et)
    a.tutto(ao_dist=.25, viste=[dict(az=-140, el=16), dict(az=35, el=16)])


def rollo():
    """Roll container con scatole: 0,80 x 0,72 x 1,75 m. Aperto sul fronte."""
    a, m = nuovo("Roll_Container"); z = zinco(); a.nodo("Roll"); cassa(a, "Roll", (.80, .72, .035), (0, 0, .185), z, .6); f = lambda p, r=.010: a.add("Roll", tubo(p, r, 8, liscio=False), z, .4)
    for x in (-.33, .33):
        for y in (-.28, .28): a.add("Roll", cil(.055, .032, (x - .016, y, .057), "x", 20), m["nero"], .7); cassa(a, "Roll", (.05, .06, .07), (x, y, .135), z, .5)
    for s in (-1, 1):
        x = s * .385; [f([(x, y, .20), (x, y, 1.752)], .013) for y in (-.34, .34)]; f([(x, -.34, 1.74), (x, .34, 1.74)], .012)
        for y in (-.17, 0, .17): f([(x, y, .20), (x, y, 1.74)], .006)
        for h in (.60, 1.0, 1.40): f([(x, -.34, h), (x, .34, h)], .006)
    for h in (.60, 1.0, 1.40, 1.72): f([(-.385, .34, h), (.385, .34, h)], .007)
    for x in (-.19, 0, .19): f([(x, .34, .20), (x, .34, 1.72)], .006)
    et = Mat("etichetta", "#e4e3dc", 0, .5, sporco=.1)
    for i, (x, y, h, w, d, k) in enumerate(((-.18, 0, .203, .36, .56, .34), (.19, .02, .203, .34, .52, .40), (-.17, .01, .544, .37, .52, .303), (.19, .0, .604, .33, .50, .243), (-.02, .02, .848, .60, .46, .28))):
        cassa(a, "Roll", (w, d, k), (x, y, h + k / 2), mat_cartone(i % 4), .9); cassa(a, "Roll", (w + .001, .05, k + .001), (x, y, h + k / 2), Mat("nastro", "#8d6a35", 0, .25), .6); cassa(a, "Roll", (.10, .001, .07), (x + w * .2, y - d / 2 - .0006, h + k * .6), et, 1.2)
    a.tutto(ao_dist=.15, viste=[dict(az=-28, el=16)])


def paracolonna():
    """Protezione gialla e nera attorno ai pilastri da 40 cm: 46 cm di lato, alta 1,20. Origine a terra al centro del pilastro."""
    a, m = nuovo("Paracolonna"); a.nodo("Protezione"); L = .46
    for k in range(4):
        w = L / 2 - .0292 * (k % 2); q = lastra([(-w, 0), (w, 0), (w, 1.2), (-w, 1.2)], .029, (0, -L / 2 + .029, 0)); q.data.transform(Ro(k * math.pi / 2, 4, "Z")); a.add("Protezione", q, Mat("fianco", "#c9960f", 0, .5, sporco=.4), .4)
        et = Mat("strisce%d" % k, "#ffffff", 0, .5, usura=(.3, "#6d6a60", .3, .6), sporco=.45); q = box((1.2, .0012, L), (0, 0, 0)); etichetta_uv(q, et, "strisce", 1.2, .10 * L / .10 / 1.0)
        q.data.transform(Ro(k * math.pi / 2, 4, "Z") @ T((0, -L / 2 - .0008, .60)) @ Ro(math.pi / 2, 4, "Y")); a.add("Protezione", q, et, .9)
    a.tutto(ao_dist=.1, viste=[dict(az=-28, el=16)])


def aerotermo():
    """Aerotermo da parete con mensola e due tubi che salgono. Origine sul muro, al centro della macchina."""
    a, m = nuovo("Aerotermo"); g = ral("cassa", "#c3c7c6", ruvido=.45); ner = Mat("dentro", "#15171a", 0, .7, var=0, sporco=.2); a.nodo("Corpo")
    cassa(a, "Corpo", (.80, .42, .74), (0, -.44, 0), g, .9, .015); cassa(a, "Corpo", (.68, .004, .60), (0, -.652, 0), ner, .5)
    for i in range(8): q = box((.68, .075, .006), (0, 0, 0)); q.data.transform(T((0, -.675, -.265 + i * .076)) @ Ro(math.radians(32), 4, "X")); a.add("Corpo", q, g, .6)
    for s in (-1, 1): cassa(a, "Corpo", (.03, .66, .03), (s * .33, -.33, .39), m["nero"], .5); cassa(a, "Corpo", (.05, .012, .40), (s * .33, -.006, .24), m["nero"], .5)
    for x, c in ((-.20, "#a33a2a"), (-.10, "#2f5f8f")): a.add("Corpo", tubo([(x, -.34, .37), (x, -.34, .60), (x, -.09, .60), (x, -.09, 3.2)], .020, 14, liscio=False), ral("tubo" + c, c), .5)
    a.tutto(ao_dist=.12, viste=[dict(az=-28, el=-12)])


def pulizia():
    """Attrezzi per la pulizia appesi, con secchio su ruote e bidone. Largo 1,7 m."""
    a, m = nuovo("Angolo_Pulizia"); a.nodo("Attrezzi"); cassa(a, "Attrezzi", (1.10, .025, .09), (-.25, -.0125, 1.52), m["acc"], .6); leg = m_legno(); b = ral("blu", "#2b6aa8", ruvido=.5); g = ral("giallo", "#d9a514", ruvido=.45); s = Mat("setole", "#2f3a2c", 0, .95, var=.2, scala_var=60, sporco=.3)
    for i, x in enumerate((-.68, -.42, -.12, .16)):
        a.add("Attrezzi", cil(.013, 1.36, (x, -.055, .32), "z", 14), leg if i % 2 == 0 else b, .6); cassa(a, "Attrezzi", (.05, .06, .03), (x, -.045, 1.52), m["nero"])
        if i == 0: cassa(a, "Attrezzi", (.32, .07, .05), (x, -.055, .30), leg, .7); cassa(a, "Attrezzi", (.32, .08, .09), (x, -.055, .23), s, .8)
        elif i == 1: cassa(a, "Attrezzi", (.24, .035, .07), (x, -.055, .29), g, .8); cassa(a, "Attrezzi", (.22, .012, .045), (x, -.055, .235), m["nero"])
        elif i == 2: a.add("Attrezzi", lastra([(-.13, .02), (.13, .02), (.14, .30), (.03, .37), (-.03, .37), (-.14, .30)], .008, (x, -.045, 0)), m["acc"], .8)
        else: cassa(a, "Attrezzi", (.26, .05, .035), (x, -.055, .31), b, .8); cassa(a, "Attrezzi", (.25, .06, .16), (x, -.055, .22), Mat("mop", "#c9c6bb", 0, .95, var=.15, scala_var=50, sporco=.4), .9)
    a.add("Attrezzi", tornio([(0, .06), (.15, .06), (.19, .38), (.175, .38), (.14, .12), (0, .12)], (-.45, -.36, 0), "z", 28), g, .8); cassa(a, "Attrezzi", (.20, .16, .14), (-.45, -.30, .44), g, .8)
    for x, y in ((-.56, -.46), (-.34, -.46), (-.56, -.25), (-.34, -.25)): a.add("Attrezzi", cil(.028, .022, (x - .011, y, .028), "x", 16), m["nero"], .6)
    qz.LEGGERO = False; a.add("Attrezzi", tornio([(0, 0), (.20, 0), (.25, .72), (.265, .72), (.265, .76), (.20, .83), (0, .85)], (.56, -.29, 0), "z", 20), ral("bidone", "#4a5157", ruvido=.55), .8); qz.LEGGERO = True; a.tutto(ao_dist=.12, viste=[dict(az=-24, el=14)])


def condotto():
    """Tratto da 6 m di canale tondo per l'aria, da appendere sotto le travi: i tratti si mettono in fila. Origine sull'asse, al centro; i tiranti salgono di 0,80 m."""
    a, m = nuovo("Condotto_Aria", 1024); z = Mat("lamiera", "#a7adaf", .85, .38, var=.06, sporco=.2); a.nodo("Condotto"); r = .30
    pr = []; n = 0
    for i in range(6):   # nervature leggere ogni metro
        x = -3 + i; pr += [(r, x), (r, x + .96), (r + .018, x + .965), (r + .018, x + .995)]
    pr.append((r, 3.0)); qz.LEGGERO = False; a.add("Condotto", tornio([(r + d - r, x + 3) for d, x in pr], (-3, 0, 0), "x", 20), z, .6)
    for s in (-1, 1): a.add("Condotto", cil(r - .001, .002, (s * 2.998 - .001, 0, 0), "x", 20), Mat("tappo", "#7d8386", .8, .45, sporco=.3), .2)
    qz.LEGGERO = True
    for x in (-2, 0, 2):   # bocchette rivolte in basso
        cassa(a, "Condotto", (.62, .22, .05), (x, 0, -r - .005), Mat("bocchetta", "#cfd3d2", 0, .4), .8)
        for k in range(4): cassa(a, "Condotto", (.56, .022, .004), (x, -.069 + k * .046, -r - .032), Mat("dentro", "#15171a", 0, .7), .8)
    for x in (-1.5, 1.5):
        cassa(a, "Condotto", (.03, 2 * r + .07, .03), (x, 0, r + .034), m["acc"], .5)
        for s in (-1, 1): a.add("Condotto", cil(.006, .75, (x, s * (r + .02), r + .05), "z", 8), m["acc"], .4)
    a.tutto(ao_dist=.2, viste=[dict(az=-28, el=-14)])


ZONE = ("Spedizioni", "Ricevimento", "Imballo", "Pallet", "Spogliatoio", "Pausa", "Ricarica", "Resi")
def zone():
    """Cartelli di zona da 2,00 x 0,375 m e cartello delle regole da 0,90 x 1,20. Si accende un solo pezzo per volta. Origine sul muro, al centro del cartello."""
    a, m = nuovo("Cartelli_Zona", 1024)
    for i, k in enumerate(ZONE): a.nodo(k, scosta=(0, -3 * i, 0)); cassa(a, k, (2.0, .018, .375), (0, -.009, 0), ral("retro", "#1d3a5c"), .15); pannello(a, k, "zona_" + k, 2.0, .375, (0, -.0190, 0), .8, .45)
    a.nodo("Regole", scosta=(0, 3, 0)); cassa(a, "Regole", (.90, .018, 1.20), (0, -.009, 0), ral("retro", "#1d3a5c"), .15); pannello(a, "Regole", "regole", .90, 1.20, (0, -.0190, 0), 1.0, .45)
    a.tutto(ao_dist=.03, viste=[dict(az=-16, el=4, nascondi=ZONE)])


TUTTI = dict(condotto=condotto, distributori=distributori, tavolo=tavolo_pausa, spogliatoio=spogliatoio, lavabo=lavabo, ufficio=ufficio, lavagna=lavagna, avvisi=avvisi, imballo=imballo, cartoni=cartoni, avvolgitrice=avvolgitrice, rollo=rollo, paracolonna=paracolonna, aerotermo=aerotermo, pulizia=pulizia, zone=zone)
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
