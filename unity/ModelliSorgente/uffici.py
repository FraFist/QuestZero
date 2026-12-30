"""Oggetti di ufficio, soppalco e montacarichi, tutti con pochi triangoli. Uso: python uffici.py [nome ...]"""
import sys, math
import qz
from qz import *
from imballaggi import mat_comuni, etichetta_uv
from ambiente import ral
from magazzino import adesivo, ruota, T, Ro

qz.LEGGERO = True


def nuovo(nome, tex=512): pulisci(); return Asset(nome, tex), mat_comuni()
def cassa(a, n, dim, pos, m, p=.7, r=0): a.add(n, box(dim, pos, r), m, p)


def postazione():
    """Monitor, tastiera, mouse e cartellina. Origine sul piano della scrivania; chi lavora sta davanti (-Y). Schermo e' un pezzo a parte: spento resta il vetro nero sotto."""
    a, m = nuovo("Postazione_Computer", 1024); vet = Mat("vetro", "#08090a", 0, .12, var=.01, sporco=.05); gri = Mat("grigio", "#3a3d40", 0, .5, sporco=.3)
    a.nodo("Monitor"); a.add("Monitor", lastra(rett(.24, .17, .02, 3), .010, (0, .08, 0), "z", r=0), m["nero"]); a.add("Monitor", lastra([(.085, .008), (.120, .008), (.105, .27), (.085, .27)], .055, (-.0275, 0, 0), "x"), m["nero"])
    cassa(a, "Monitor", (.53, .026, .32), (0, .070, .335), m["nero"], .8, .010); cassa(a, "Monitor", (.30, .030, .19), (0, .092, .335), m["nero"], .5, .012); cassa(a, "Monitor", (.505, .001, .286), (0, .0565, .342), vet, .5); cassa(a, "Monitor", (.010, .002, .004), (.235, .0565, .186), Mat("led", "#2cae55", 0, .2, sporco=0), 1)
    a.nodo("Schermo", (0, .0552, .342), "Monitor"); s = Mat("schermo", "#ffffff", 0, .15, var=0, sporco=0); q = box((.505, .0010, .286), (0, 0, 0)); etichetta_uv(q, s, "schermo1", .505, .286); q.data.transform(T((0, .0552, .342))); a.add("Schermo", q, s, 1.8)
    a.nodo("Tastiera", (0, -.20, 0)); M = T((0, -.20, .010)) @ Ro(math.radians(3), 4, "X"); a.add("Tastiera", trasforma(box((.42, .15, .016), (0, 0, 0), .010), M), m["nero"], .7)
    t = Mat("tasti", "#ffffff", 0, .5, var=.02, sporco=.15); q = box((.405, .0008, .138), (0, 0, 0)); etichetta_uv(q, t, "tastiera", .405, .138); q.data.transform(M @ T((0, 0, .0086)) @ Ro(-math.pi / 2, 4, "X")); a.add("Tastiera", q, t, 1.9)
    a.nodo("Mouse", (.29, -.20, 0)); qz.LEGGERO = False; b = box((.062, .108, .036), (0, 0, .018), .017, 3); qz.LEGGERO = True
    for v in b.data.vertices: v.co.z *= 1 - .35 * max(0, -v.co.y / .054)
    b.data.transform(T((.29, -.20, 0))); a.add("Mouse", b, m["nero"]); cassa(a, "Mouse", (.008, .022, .008), (.29, -.234, .027), gri)
    a.nodo("Cartellina", (-.42, -.12, 0)); C = T((-.42, -.12, 0)) @ Ro(math.radians(12), 4, "Z"); a.add("Cartellina", trasforma(box((.235, .325, .005), (0, 0, .0025)), C), Mat("cartella", "#2b5a8c", 0, .55, sporco=.3)); 
    for i, g in enumerate((-2.5, 1.2)): a.add("Cartellina", trasforma(box((.21, .297, .0012), (0, -.006, .0060 + i * .0012)), C @ Ro(math.radians(g), 4, "Z")), Mat("carta%d" % i, "#f2f2ee", 0, .75, sporco=.1), .5)
    f = Mat("foglio", "#ffffff", 0, .7, var=.01, sporco=.06); q = box((.21, .0008, .297), (0, 0, 0)); etichetta_uv(q, f, "foglio_ordini", .21, .297); q.data.transform(C @ Ro(math.radians(1.2), 4, "Z") @ T((0, -.006, .0082)) @ Ro(-math.pi / 2, 4, "X")); a.add("Cartellina", q, f, 1.7)
    cassa(a, "Cartellina", (.09, .022, .010), tuple(C @ Vector((0, .148, .012))), m["acc"]); a.add("Cartellina", trasforma(cil(.0045, .14, (.075, -.07, .013), "y", 12), C), Mat("penna", "#1b4fa0", 0, .3, sporco=0))
    a.tutto(ao_dist=.06, viste=[dict(az=-24, el=26), dict(az=160, el=18)])


def stampante():
    """Stampante di etichette da banco, 25 x 23 x 21 cm, con l'etichetta che esce. Origine sul piano."""
    a, m = nuovo("Stampante_Etichette"); gri = Mat("guscio", "#c3c6c5", 0, .5, var=.04, sporco=.35, grana=.2, scala_grana=700); a.nodo("Corpo")
    a.add("Corpo", lastra([(-.115, 0), (.115, 0), (.115, .13), (.075, .205), (-.045, .205), (-.115, .125)], .25, (-.125, 0, 0), "x", r=.014), gri, .9); cassa(a, "Corpo", (.252, .180, .006), (0, .015, .112), m["nero"], .6)
    cassa(a, "Corpo", (.15, .014, .030), (0, -.113, .070), m["nero"], .8); cassa(a, "Corpo", (.12, .006, .003), (0, -.121, .064), m["acc"], .8)
    e = Mat("etichetta", "#ffffff", 0, .55, var=.01, sporco=.05); q = box((.10, .0008, .07), (0, 0, 0)); etichetta_uv(q, e, "cartone_et1", .10, .07); q.data.transform(T((0, -.146, .058)) @ Ro(math.radians(-72), 4, "X")); a.add("Corpo", q, e, 2.0)
    for i, c in enumerate(("#2cae55", "#4d86c6")): a.add("Corpo", cil(.006, .004, (.075 + i * .022, -.086, .158), (0, -.75, .66), 16), Mat("tasto%d" % i, c, 0, .3, sporco=0), 1.2)
    a.nodo("Rotolo", (0, .02, .205), "Corpo"); cassa(a, "Corpo", (.13, .10, .002), (0, .012, .2055), Mat("vetrino", "#1c2023", 0, .1, sporco=.1), .8); a.nodi.pop("Rotolo")
    a.tutto(ao_dist=.05, viste=[dict(az=-28, el=20)])


def bilancia():
    """Bilancia da banco, piatto 39 x 32 cm, display davanti. Origine sul piano."""
    a, m = nuovo("Bilancia_Banco"); gri = Mat("guscio", "#c3c6c5", 0, .5, var=.04, sporco=.35, grana=.2, scala_grana=700); a.nodo("Corpo")
    cassa(a, "Corpo", (.36, .30, .050), (0, .035, .037), m["nero"], .7, .012); cassa(a, "Corpo", (.39, .32, .014), (0, .040, .082), Mat("piatto", "#c2c6c8", 1, .30, var=.06, sporco=.25), 1.0, .010); cassa(a, "Corpo", (.10, .10, .020), (0, .04, .067), m["nero"], .4)
    for x in (-.15, .15):
        for y in (-.08, .15): a.add("Corpo", cil(.018, .013, (x, y, 0), "z", 16), m["nero"], .5)
    a.add("Corpo", lastra([(-.20, .010), (-.115, .010), (-.115, .092), (-.150, .092), (-.20, .045)], .24, (-.12, 0, 0), "x", r=.010), gri, 1.0)
    M = T((0, -.1762, .0700)) @ Ro(math.radians(-46.8), 4, "X"); a.nodo("Display", tuple(M.translation), "Corpo"); d = Mat("lcd", "#ffffff", 0, .15, var=0, sporco=0); q = box((.11, .0014, .034), (0, 0, 0)); etichetta_uv(q, d, "bilancia_lcd", .11, .034); q.data.transform(M @ T((-.03, 0, 0))); a.add("Display", q, d, 2.4)
    for i in range(3): a.add("Corpo", trasforma(cil(.0075, .004, (.050 + i * .022, .001, 0), "-y", 16), M), Mat("t%d" % i, ("#4d86c6", "#5b6064", "#2cae55")[i], 0, .4, sporco=.1), 1.2)
    a.tutto(ao_dist=.05, viste=[dict(az=-28, el=24)])


def sedia():
    """Sedia da ufficio girevole. Origine a terra sotto lo stelo; chi siede guarda -Y. Seduta gira su Y di Unity."""
    a, m = nuovo("Sedia_Ufficio", 1024); a.liscio = 62; tes = Mat("tessuto", "#2a3542", 0, .9, var=.10, sporco=.35, grana=.5, scala_grana=900); pla = Mat("plastica", "#1c1d1f", 0, .5, sporco=.4, grana=.2, scala_grana=600); a.nodo("Base")
    for k in range(5):
        g = math.radians(72 * k + 90); R_ = Ro(g, 4, "Z"); b = box((.215, .046, .034), (.125, 0, .092))
        for v in b.data.vertices:
            if v.co.x > .15: v.co.y *= .60; v.co.z = v.co.z * .5 + .020
        a.add("Base", trasforma(b, R_), pla, .8); a.add("Base", trasforma(cil(.027, .042, (.222, -.021, .027), "y", 20), R_), pla, .8)
    a.add("Base", cil(.040, .060, (0, 0, .068), "z", 20), pla); a.add("Base", cil(.026, .16, (0, 0, .12), "z", 20), pla, .8); a.add("Base", cil(.014, .16, (0, 0, .27), "z", 16), m["acc"], .8)
    a.nodo("Seduta", (0, 0, .42), "Base"); cassa(a, "Seduta", (.20, .24, .030), (0, .01, .425), pla, .7)
    qz.LEGGERO = False
    s = lastra(rett(.45, .42, .09, 6), .070, (0, 0, .440), "z", r=.024, seg=1)
    for v in s.data.vertices: v.co.z += (-.022 * max(0, (-v.co.y - .10) / .11) ** 2 + .010 * (abs(v.co.x) / .225) ** 2) * (v.co.z > .46)
    a.add("Seduta", s, tes, 1.0)
    d = lastra(rett(.43, .42, .10, 6), .050, (0, .025, 0), r=.018, seg=1)
    for v in d.data.vertices: v.co.y += -.055 * (abs(v.co.x) / .215) ** 2 - .020 * math.cos(v.co.z * 7)
    d.data.transform(T((0, .235, .745)) @ Ro(math.radians(-7), 4, "X")); a.add("Seduta", d, tes, 1.0); qz.LEGGERO = True
    a.add("Seduta", spazza(rett(.060, .014), [(0, .08, .418), (0, .225, .418), (0, .272, .455), (0, .288, .60), (0, .300, .76)], su=(1, 0, 0)), pla, .8)
    a.add("Seduta", tubo([(.09, .02, .420), (.27, .02, .415)], .006, 10, liscio=False), m["acc"], .6); cassa(a, "Seduta", (.045, .018, .012), (.285, .02, .415), pla)
    a.tutto(ao_dist=.12, viste=[dict(az=-32, el=16), dict(az=150, el=16)])


INOX = lambda: Mat("inox", "#b2b7bb", .9, .36, var=.06, scala_var=6, sporco=.25, grana=.06)
def cabina():
    """Cabina del montacarichi: 1,60 m di larghezza, 1,23 di profondita', 2,26 di altezza interna. Aperta davanti (-Y). Origine al centro del pavimento, alla quota di calpestio."""
    a, m = nuovo("Montacarichi_Cabina", 2048); ino = INOX(); gom = Mat("gomma", "#1f2326", 0, .75, sporco=.4); ant = ral("antracite", "#3a4247", ruvido=.5); a.nodo("Cabina")
    pav = Mat("mandorlata", "#ffffff", .5, .42, var=.05, sporco=.6); q = box((1.60, .012, 1.23), (0, 0, 0)); etichetta_uv(q, pav, "mandorlata", 2.4, 1.23); q.data.transform(Ro(-math.pi / 2, 4, "X")); q.data.transform(T((0, 0, -.006))); a.add("Cabina", q, pav, 1.0); cassa(a, "Cabina", (1.60, 1.23, .090), (0, 0, -.057), ant, .3)
    for s in (-1, 1):
        cassa(a, "Cabina", (.055, 1.23, 2.26), (s * .7725, 0, 1.13), ino, .7)
        for y in (-.27, .22): cassa(a, "Cabina", (.004, .006, 1.50), (s * .7445, y, 1.40), ant, .5)
        for z in (.20, .57): cassa(a, "Cabina", (.030, 1.08, .085), (s * .730, -.03, z), gom, .6, .010)
        cassa(a, "Cabina", (.008, 1.14, .11), (s * .741, -.01, .055), m["acc"], .4)
        cassa(a, "Cabina", (.050, .030, 2.26), (s * .765, -.620, 1.13), ant, .4)
    cassa(a, "Cabina", (1.49, .095, 2.26), (0, .5675, 1.13), ino, .7)
    for x in (-.372, 0, .372): cassa(a, "Cabina", (.006, .004, 1.50), (x, .5195, 1.40), ant, .5)
    for z in (.20, .57): cassa(a, "Cabina", (1.42, .030, .085), (0, .506, z), gom, .6, .010)
    a.add("Cabina", spazza(cerchio(.019, 10), [(-.60, .455, .95), (.60, .455, .95)]), m["acc"], .8)
    for x in (-.50, .50): cassa(a, "Cabina", (.030, .070, .030), (x, .488, .95), m["acc"], .6)
    cassa(a, "Cabina", (1.60, 1.23, .040), (0, 0, 2.28), ino, .4); cassa(a, "Cabina", (.70, .34, .024), (0, 0, 2.250), ant, .5)
    a.nodo("Luce", (0, 0, 2.236), "Cabina", extra="QZ_Luce_Bianca"); a.add("Luce", box((.64, .28, .008), (0, 0, 2.236), 0))
    cassa(a, "Cabina", (1.49, .045, .006), (0, -.592, .003), m["acc"], .5)
    for y in (-.605, -.592, -.579): cassa(a, "Cabina", (1.44, .003, .0012), (0, y, .0062), gom, .3)
    a.punto("Pulsantiera_Qui", (.60, .52, 1.25), (0, -1, 0), "Cabina"); a.tutto(ao_dist=.35, viste=[dict(az=-14, el=6), dict(az=0, el=4, su=(0, .2, 1.1), r=.8, mm=28)])


def anta():
    """Una delle sei ante telescopiche, 26 x 219 cm. Origine in basso al centro; scorre su X."""
    a, m = nuovo("Montacarichi_Anta"); ino = INOX(); a.nodo("Anta"); a.add("Anta", lastra([(-.13, -.012), (-.13, .012), (-.122, .016), (.122, .016), (.13, .012), (.13, -.012), (.122, -.016), (-.122, -.016)], 2.17, (0, 0, .010), "z"), ino, .9)
    for s in (-1, 1): cassa(a, "Anta", (.006, .034, 2.17), (s * .118, 0, 1.095), ino, .5)
    cassa(a, "Anta", (.012, .020, 2.17), (.130, 0, 1.095), Mat("guarnizione", "#1a1c1e", 0, .8, sporco=.3), .5); cassa(a, "Anta", (.24, .012, .012), (0, 0, .006), m["nero"], .5); cassa(a, "Anta", (.244, .035, .16), (0, 0, .10), m["acc"], .7); a.tutto(ao_dist=.03, viste=[dict(az=-25, el=6)])


def tasto(a, nome, padre, x, z, y, r, col, m):
    a.add(padre, cil(r + .007, .006, (x, y, z), "-y", 32), m["acc"], 1.0); a.nodo(nome, (x, y - .010, z), padre); a.add(nome, cil(r, .012, (x, y - .003, z), "-y", 32), ral("c" + nome, col, ruvido=.35, usura=None, sporco=.2), 1.2)


def puls_cabina():
    """Pulsantiera interna, 39 x 52 cm. Origine sulla parete, al centro."""
    a, m = nuovo("Montacarichi_Pulsantiera_Cabina", 1024); a.nodo("Piastra"); cassa(a, "Piastra", (.39, .028, .52), (0, -.014, 0), INOX(), .7, .010); f = Mat("fronte", "#ffffff", .3, .38, var=.02, sporco=.15); q = box((.374, .0012, .504), (0, 0, 0)); etichetta_uv(q, f, "mont_interna", .374, .504); q.data.transform(T((0, -.0286, 0))); a.add("Piastra", q, f, 1.7)
    cassa(a, "Piastra", (.23, .006, .078), (0, -.031, .200), m["nero"], .8); a.nodo("Display", (0, -.0345, .200), "Piastra"); a.add("Display", box((.21, .0012, .060), (0, -.0345, .200)), Mat("display", "#120706", 0, .1, var=0, sporco=0), 1)
    for n, z, c in (("Tasto_Soppalco", .062, "#d9dcdb"), ("Tasto_Terra", -.006, "#d9dcdb"), ("Tasto_Apri", -.074, "#148255")): tasto(a, n, "Piastra", -.115, z, -.029, .021, c, m)
    a.tutto(ao_dist=.03, viste=[dict(az=-22, el=8)])


def puls_piano():
    """Pulsantiera di piano, 15 x 27 cm. Origine sul muro, al centro."""
    a, m = nuovo("Montacarichi_Pulsantiera_Piano"); a.nodo("Piastra"); cassa(a, "Piastra", (.15, .025, .27), (0, -.0125, 0), INOX(), .8, .010); f = Mat("fronte", "#ffffff", .3, .38, var=.02, sporco=.15); q = box((.138, .0012, .258), (0, 0, 0)); etichetta_uv(q, f, "mont_piano", .138, .258); q.data.transform(T((0, -.0256, 0))); a.add("Piastra", q, f, 1.7)
    tasto(a, "Tasto_Chiama", "Piastra", 0, .010, -.026, .020, "#148255", m); a.nodo("Display", (0, -.0275, .100), "Piastra"); a.add("Display", box((.070, .003, .034), (0, -.0272, .100)), Mat("display", "#120706", 0, .1, var=0, sporco=0), 1.2); a.tutto(ao_dist=.03, viste=[dict(az=-22, el=8)])


def parapetto():
    """Tratto di parapetto da 1,15 m, alto 1,10. Si ripete su X; Montante_Finale solo sull'ultimo tratto. Origine a terra al centro."""
    a, m = nuovo("Parapetto_Modulo"); g = ral("giallo", "#d9a212", usura=(.4, "#5d5a50", .5, .5), sporco=.45); a.nodo("Tratto"); a.nodo("Montante_Finale", (.575, 0, 0), "Tratto", scosta=(1, 0, 0))
    for n, x in (("Tratto", -.575), ("Montante_Finale", .575)): cassa(a, n, (.045, .045, 1.075), (x, 0, .5375), g, .8); cassa(a, n, (.11, .11, .010), (x, 0, .005), g, .8)
    for z, r in ((1.0775, .0225), (.58, .017)): a.add("Tratto", spazza(cerchio(r, 8), [(-.575, 0, z), (.575, 0, z)], tappi=z > 1), g, .8)
    cassa(a, "Tratto", (1.15, .006, .15), (0, -.0255, .085), g, .7); a.tutto(ao_dist=.06, viste=[dict(az=-26, el=12)])


def gradino():
    """Gradino di lamiera mandorlata, 1,50 x 0,30, alzata 0,17. Origine a terra al centro, chi sale arriva da -Y."""
    a, m = nuovo("Gradino_Metallo"); f = ral("ferro", "#5c6468", ruvido=.55, sporco=.5); a.nodo("Gradino")
    a.add("Gradino", lastra([(-.150, .115), (-.144, .115), (-.144, .160), (.144, .160), (.144, 0), (.150, 0), (.150, .166), (-.150, .166)], 1.50, (-.75, 0, 0), "x"), f, .7)
    p = Mat("mandorlata", "#ffffff", .5, .45, var=.05, sporco=.55); q = box((1.496, .003, .255), (0, 0, 0)); etichetta_uv(q, p, "mandorlata", 1.5, .75); q.data.transform(T((0, .020, .1675)) @ Ro(-math.pi / 2, 4, "X")); a.add("Gradino", q, p, 1.0)
    cassa(a, "Gradino", (1.50, .042, .005), (0, -.1295, .1675), Mat("bordo", "#d9a212", 0, .6, sporco=.6, grana=.5, scala_grana=600), 1.0); a.tutto(ao_dist=.06, viste=[dict(az=-28, el=24)])


def armadio():
    """Armadio metallico a due ante, 95 x 72 x 196 cm. Le ante si aprono verso il fronte."""
    a, m = nuovo("Armadio_Metallico", 1024); g = ral("scocca", "#7f888c", ruvido=.45); an = ral("anta", "#8c9599", ruvido=.42); ner = Mat("feritoie", "#101112", 0, .8, var=0, sporco=0); a.nodo("Corpo")
    for s in (-1, 1): cassa(a, "Corpo", (.018, .694, 1.884), (s * .466, .010, 1.0), g)
    cassa(a, "Corpo", (.95, .70, .018), (0, .010, 1.951), g); cassa(a, "Corpo", (.95, .70, .06), (0, .010, .030), m["nero"], .4); cassa(a, "Corpo", (.92, .016, 1.88), (0, .350, 1.0), g, .4)
    for z in (.50, .95, 1.40): cassa(a, "Corpo", (.912, .62, .020), (0, .02, z), g, .4)
    for s, n in ((-1, "Anta_Sinistra"), (1, "Anta_Destra")):
        a.nodo(n, (s * .470, -.342, 0), "Corpo", scosta=(s * 1.2, -1, 0)); cassa(a, n, (.466, .020, 1.875), (s * .236, -.350, 1.000), an, 1.0, .010)
        for z in (.18, .21, .24, 1.76, 1.79, 1.82): cassa(a, n, (.22, .001, .009), (s * .236, -.3603, z), ner, .6)
        if s > 0: cassa(a, n, (.028, .030, .15), (s * .045, -.373, 1.02), m["nero"], .9, .010); a.add(n, cil(.010, .004, (s * .045, -.387, 1.06), "-y", 16), m["acc"])
    a.tutto(ao_dist=.15, viste=[dict(az=-26, el=10)])


def archivio():
    """Armadio archivio con ante scorrevoli sui due lati lunghi: 4,00 m di larghezza, 1,33 di profondita', 1,98 di altezza."""
    a, m = nuovo("Armadio_Archivio", 1024); g = ral("scocca", "#9aa2a4", ruvido=.45); an = ral("anta", "#b4bab9", ruvido=.42); a.nodo("Corpo"); cassa(a, "Corpo", (3.92, 1.20, .06), (0, 0, .03), m["nero"], .2); cassa(a, "Corpo", (4.0, 1.25, 1.88), (0, 0, 1.0), g, .35); cassa(a, "Corpo", (4.0, 1.33, .04), (0, 0, 1.96), g, .4); cassa(a, "Corpo", (4.006, 1.33, .03), (0, 0, .075), g, .4)
    for l, f in ((-1, "A"), (1, "B")):
        for i in range(4):
            x = -1.5 + i; y = l * (.634 + .012 * (i % 2)); n = "Anta_%s%d" % (f, i + 1); a.nodo(n, (x, y, 0), "Corpo", scosta=(0, l * (1 + i % 2), 0)); cassa(a, n, (1.03, .012, 1.845), (x, y, 1.0135), an, .6); xm = x + (.44 if i % 2 == 0 else -.44); cassa(a, n, (.032, .004, .16), (xm, y + l * .0068, 1.02), m["nero"], 1)
        et = Mat("et" + f, "#f1f1ec", 0, .6, sporco=.15)
        for i in range(4): cassa(a, "Anta_%s%d" % (f, i + 1), (.12, .002, .05), (-1.5 + i, l * (.6405 + .012 * (i % 2)), 1.60), et, 1)
    a.tutto(ao_dist=.10, viste=[dict(az=-26, el=12)])


def scaffaletto():
    """Scaffaletto per minuteria, 1,94 x 0,87 x 1,50 m, con dodici contenitori da 40 x 74 x 32 cm."""
    a, m = nuovo("Scaffaletto_Minuteria", 1024); g = ral("zincato", "#8f979a", ruvido=.45); a.nodo("Scaffale")
    for x in (-.955, .955):
        for y in (-.42, .42): cassa(a, "Scaffale", (.030, .030, 1.50), (x, y, .75), g, .7)
    for z in (.12, .60, 1.08, 1.485): cassa(a, "Scaffale", (1.90, .86, .026), (0, 0, z), g, .5)
    col = [Mat("c%d" % i, c, 0, .5, var=.05, sporco=.4, grana=.2, scala_grana=500) for i, c in enumerate(("#c03a22", "#2c5f9c", "#d6a016"))]; dentro = Mat("minuteria", "#6e6a62", .5, .5, var=.5, scala_var=60, sporco=.6, grana=.9, scala_grana=140)
    et = Mat("et", "#f1f1ec", 0, .6, sporco=.1); w, h, d = .20, .32, .74
    for lv, z in enumerate((.133, .613, 1.093)):
        for i in range(4):
            x = -.70 + i * .4667; c = col[(i * 2 + lv) % 3]; n = "Scaffale"
            u = spazza([(-w, 0), (w, 0), (w, h), (w - .008, h), (w - .008, .010), (-w + .008, .010), (-w + .008, h), (-w, h)][::-1], [(x, -.40, z), (x, -.40 + d, z)], su=(0, 0, 1))
            f = box((2 * w, .010, h), (x, -.40 + d - .005, z + h / 2))              # parete di fondo: senza le facce coperte dal contenitore
            for o, via in ((u, lambda n: n.y > .9), (f, lambda n: abs(n.x) > .9 or n.z < -.9)):
                bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); bmesh.ops.delete(bm, geom=[q for q in bm.faces if via(q.normal)], context="FACES"); bm.to_mesh(o.data); bm.free(); a.add(n, o, c, .7)
            cassa(a, n, (.386, .010, .17), (x, -.396, z + .085), c, .9)
            bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in ((x - .192, -.391, z + .13), (x + .192, -.391, z + .13), (x + .192, .335, z + .20), (x - .192, .335, z + .20))]); o = qz._obj(bm)
            if o.data.polygons[0].normal.z < 0: o.data.flip_normals()
            a.add(n, o, dentro, .7)
    a.tutto(ao_dist=.15, viste=[dict(az=-26, el=14)])


def lavaocchi():
    """Lavaocchi a colonna, alto 1,82 m, vasca da 48 cm. Origine a terra sotto la colonna, contro la parete dietro; fronte -Y. Leva si abbassa ruotando su X."""
    a, m = nuovo("Lavaocchi"); ver = ral("vasca", "#1f8a56", ruvido=.35, usura=(.15, "#8fc4a8", 0, .5)); zin = Mat("zincato", "#a2a8aa", .9, .40, var=.1, sporco=.35); a.nodo("Colonna")
    a.add("Colonna", spazza(cerchio(.030, 12), [(0, 0, .02), (0, 0, 1.82)]), zin, .6); a.add("Colonna", cil(.11, .022, (0, 0, 0), "z", 32), zin, .7)
    a.add("Colonna", tornio([(.0, -.085), (.09, -.080), (.18, -.045), (.232, .020), (.24, .024), (.236, .030), (.222, .024), (.170, -.030), (.08, -.062), (0, -.066)], (0, -.245, 1.04), "z", 48), ver, 1.0)
    a.add("Colonna", spazza(cerchio(.018, 8), [(0, 0, .90), (0, -.245, .90), (0, -.245, .96)]), zin, .5)
    for s in (-1, 1): a.add("Colonna", spazza(cerchio(.010, 6), [(s * .012, -.235, .98), (s * .075, -.225, 1.03), (s * .075, -.225, 1.09)]), zin, .8); a.add("Colonna", cil(.026, .028, (s * .075, -.225, 1.088), "z", 24, r2=.030), Mat("coppa%d" % s, "#e0b020", 0, .45, sporco=.2), 1.2)
    a.nodo("Leva", (.20, -.06, 1.0), "Colonna"); a.add("Leva", spazza(cerchio(.008, 6), [(.03, -.03, 1.0), (.20, -.06, 1.0), (.255, -.26, 1.02)]), zin, .8); cassa(a, "Leva", (.075, .10, .010), (.265, -.30, 1.022), ver, 1.2)
    adesivo(a, "Colonna", "lavaocchi", .44, .14, (0, -.033, 1.62), peso=1.7); cassa(a, "Colonna", (.45, .003, .15), (0, -.0308, 1.62), zin, .4); a.tutto(ao_dist=.10, viste=[dict(az=-28, el=12)])


TUTTI = dict(postazione=postazione, stampante=stampante, bilancia=bilancia, sedia=sedia, cabina=cabina, anta=anta, puls_cabina=puls_cabina, puls_piano=puls_piano, parapetto=parapetto, gradino=gradino, armadio=armadio, archivio=archivio, scaffaletto=scaffaletto, lavaocchi=lavaocchi)
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
