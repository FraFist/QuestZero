"""Ultimi dettagli: ufficio vissuto, pareti e soffitti, piazzale. Uso: python estetica.py [nome ...]
Da parete: origine sul muro, al centro (o a terra, dove e' scritto); il resto ha l'origine a terra al centro. Fronte verso -Y."""
import os, sys, math, random
import numpy as np
import qz
from qz import *
from imballaggi import mat_comuni, etichetta_uv, mat_cartone
from ambiente import ral, m_legno
from magazzino import adesivo, T, Ro
from uffici import nuovo, cassa
from riempimento import pianta, pannello, zinco

qz.LEGGERO = True
def posa(ob, M): ob.data.transform(M); return ob
def foglio(a, n, file, w, h, x, y, z, giro=0, m=None, sp=.0015):
    """Foglio stampato appoggiato in piano."""
    q = box((w, h, sp), (0, 0, 0)); mt = m or Mat("f_" + file, "#ffffff", 0, .75, var=0, sporco=.1); q.data.transform(Ro(math.pi / 2, 4, "X")); etichetta_uv(q, mt, file, w, h); a.add(n, posa(q, T((x, y, z + sp / 2)) @ Ro(math.radians(giro), 4, "Z") @ Ro(-math.pi / 2, 4, "X")), mt, 1.2)
def tazza(a, n, x, y, z, c): a.add(n, tornio([(0, 0), (.036, 0), (.040, .092), (.035, .092), (.032, .012), (0, .012)], (x, y, z), "z", 20), Mat("tazza" + c, c, 0, .25, sporco=.1), 1); a.add(n, tubo([(x + .036, y, z + .075), (x + .066, y, z + .068), (x + .062, y, z + .030), (x + .036, y, z + .020)], .005, 8, 8), Mat("tazza" + c, c, 0, .25, sporco=.1), .8)


def sedia():
    """Sedia da ufficio con schienale alto a rete, braccioli e poggiatesta. Origine a terra sotto lo stelo; chi siede guarda -Y. Seduta gira su Y di Unity."""
    a, m = nuovo("Sedia_Operativa", 1024); a.liscio = 62; tes = Mat("tessuto", "#2c3a48", 0, .92, var=.10, sporco=.25, grana=.5, scala_grana=900); rete = Mat("rete", "#1f262d", 0, .8, var=.05, sporco=.2, grana=1.2, scala_grana=520); pla = Mat("plastica", "#1b1c1e", 0, .45, sporco=.35, grana=.2, scala_grana=600); a.nodo("Base")
    for k in range(5):
        R_ = Ro(math.radians(72 * k + 90), 4, "Z"); b = box((.27, .050, .036), (.155, 0, .100))
        for v in b.data.vertices:
            if v.co.x > .2: v.co.y *= .55; v.co.z = v.co.z * .5 + .025
        a.add("Base", posa(b, R_), m["acc"], .8); a.add("Base", posa(cil(.030, .048, (.280, -.024, .030), "y", 18), R_), pla, .7)
    a.add("Base", cil(.045, .06, (0, 0, .075), "z", 18), pla); a.add("Base", cil(.028, .16, (0, 0, .13), "z", 18), pla, .7); a.add("Base", cil(.016, .16, (0, 0, .28), "z", 14), m["acc"], .7)
    a.nodo("Seduta", (0, 0, .42), "Base"); cassa(a, "Seduta", (.24, .28, .045), (0, .02, .430), pla, .7, .008); qz.LEGGERO = False
    s = lastra(rett(.50, .48, .11, 6), .085, (0, -.01, .452), "z", r=.030, seg=2)
    for v in s.data.vertices: v.co.z += (-.030 * max(0, (-v.co.y - .10) / .15) ** 2 + .014 * (abs(v.co.x) / .25) ** 2) * (v.co.z > .48)
    a.add("Seduta", s, tes, 1.0); I = T((0, .255, .86)) @ Ro(math.radians(-9), 4, "X")
    def curvo(ob, k=.060):
        for v in ob.data.vertices: v.co.y += -k * (abs(v.co.x) / .23) ** 2 - .028 * math.cos((v.co.z + .10) * 6)
        return posa(ob, I)
    a.add("Seduta", curvo(lastra(rett(.47, .58, .10, 6), .028, (0, .0, 0), r=.010, seg=1, fori=[rett(.40, .50, .07, 5)])), pla, .9)
    g = bmesh.new(); vs = [[g.verts.new((-.205 + .0586 * i, 0, -.255 + .085 * j)) for i in range(8)] for j in range(7)]; [g.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i])) for j in range(6) for i in range(7)]
    r2 = bmesh.ops.duplicate(g, geom=list(g.faces) + list(g.edges) + list(g.verts)); [v.co.__setitem__(1, .010) for v in r2["geom"] if isinstance(v, bmesh.types.BMVert)]; bmesh.ops.reverse_faces(g, faces=[f for f in r2["geom"] if isinstance(f, bmesh.types.BMFace)]); o = qz._obj(g); [v.co.__setitem__(1, v.co.y - .019) for v in o.data.vertices]; a.add("Seduta", curvo(o), rete, 1)
    a.add("Seduta", curvo(lastra(rett(.30, .15, .05, 5, c=(0, .43)), .050, (0, .005, 0), r=.018, seg=1), .035), tes, .9); qz.LEGGERO = True
    for s in (-1, 1): a.add("Seduta", posa(box((.022, .016, .12), (s * .07, .0, .325)), I), pla, .5)
    a.add("Seduta", spazza(rett(.075, .020), [(0, .08, .435), (0, .195, .435), (0, .235, .475), (0, .218, .595), (0, .243, .76), (0, .262, .875)], su=(1, 0, 0)), pla, .8)   # segue lo schienale e lo tocca
    a.add("Seduta", spazza(rett(.050, .020), [(-.205, .204, .86), (-.11, .245, .86), (0, .259, .86), (.11, .245, .86), (.205, .204, .86)], su=(0, 0, 1)), pla, .8)
    for s in (-1, 1): a.add("Seduta", spazza(rett(.050, .018), [(s * .12, .03, .440), (s * .29, .03, .445), (s * .305, .03, .52), (s * .300, .03, .655)], su=(0, 1, 0)), pla, .7); cassa(a, "Seduta", (.085, .27, .030), (s * .300, .0, .668), pla, .9, .010)
    a.add("Seduta", tubo([(.10, -.06, .440), (.29, -.08, .432)], .006, 8, liscio=False), m["acc"], .5); a.tutto(ao_dist=.12, viste=[dict(az=-32, el=16), dict(az=150, el=16)])


def scrivania():
    """Oggetti da scrivania in tre composizioni (si tiene un solo pezzo). Origine sul piano, al centro; le cassettiere e i cavi scendono fino a terra, 0,91 m piu' giu'. Il centro resta libero per monitor, tastiera e mouse."""
    a, m = nuovo("Oggetti_Scrivania", 2048); R = random.Random(6); car = Mat("carta", "#ece9df", 0, .8, var=.05, sporco=.1); ner = Mat("plastica", "#25282b", 0, .4, sporco=.2); gri = ral("grigio", "#8d9598", ruvido=.5); leg = m_legno()
    def risma(n, x, y, z, k, file, giro):   # fogli un po' disordinati, con quello sopra stampato
        for i in range(k): a.add(n, posa(box((.21, .297, .012), (0, 0, .006)), T((x + R.uniform(-.008, .008), y + R.uniform(-.008, .008), z + i * .012)) @ Ro(math.radians(giro + R.uniform(-7, 7)), 4, "Z")), car, .6)
        foglio(a, n, file, .21, .297, x, y, z + k * .012, giro)
    def cassettiera(n, x):
        cassa(a, n, (.42, .56, .56), (x, .12, -.58), gri, .5, .006); cassa(a, n, (.36, .50, .04), (x, .12, -.88), ner, .2)
        for i, h in enumerate((.245, .145, .145)): z = -.860 + (.127, .327, .477)[i]; cassa(a, n, (.40, .014, h - .008), (x, -.167, z), gri, .7); cassa(a, n, (.12, .014, .014), (x, -.181, z + h * .28), m["acc"], .6)
    def cavi(n, x):
        for s, c in ((0, "#17181a"), (.035, "#d9d9d4")): a.add(n, tubo([(x + s, .42, .012), (x + s, .515, .004), (x + s, .525, -.12), (x + s * 2 - .05, .530, -.55), (x + s - .10, .56, -.80), (x + s + .10, .60, -.895), (x + s + .42, .62, -.900)], .0045, 8, 16), Mat("cavo" + c, c, 0, .5), .5)
        cassa(a, n, (.70, .10, .05), (x, .44, -.12), ner, .4)
    a.nodo("A"); n = "A"   # chi lavora tanto
    risma(n, -.86, -.02, .001, 3, "foglio_conti", 12); foglio(a, n, "foglio_ordini", .21, .297, -.80, -.30, .001, -9); tazza(a, n, .60, -.02, .001, "#a3362a")
    for z in (.02, .085, .150): cassa(a, n, (.26, .34, .010), (.86, .28, z), ner, .6); cassa(a, n, (.22, .29, .014 + .012 * (z < .1)), (.86, .27, z + .018), car, .6)
    [cassa(a, n, (.010, .34, .17), (.86 + s * .13, .28, .09), ner, .6) for s in (-1, 1)]; foglio(a, n, "postit", .15, .075, .46, -.34, .001, -6)
    a.add(n, tornio([(0, 0), (.038, 0), (.040, .10), (.036, .10), (.034, .008), (0, .008)], (.60, .28, .001), "z", 18), ner, .8)
    for i, c in enumerate(("#1f4f8c", "#a5201a", "#2c6b4a", "#d9a514")): g = i * 1.6 + .3; a.add(n, tubo([(.60 + .012 * math.cos(g), .28 + .012 * math.sin(g), .015), (.60 + .035 * math.cos(g), .28 + .035 * math.sin(g), .155 + .01 * i)], .0042, 8, liscio=False), ral("penna" + c, c), .6)
    a.add(n, cil(.075, .016, (-.86, .33, .001), "z", 24, .003), ner, .7); a.add(n, tubo([(-.86, .33, .015), (-.88, .37, .24), (-.80, .22, .43), (-.72, .10, .40)], .008, 8, 10), m["acc"], .6); a.add(n, posa(tornio([(0, .055), (.028, .05), (.060, -.03), (.055, -.03), (.024, .040), (0, .042)], (0, 0, 0), "z", 20), T((-.70, .07, .385)) @ Ro(math.radians(-24), 4, "X")), ral("lampada", "#c9a017", ruvido=.35), .8)
    cassettiera(n, .72); cavi(n, .05)
    a.nodo("B", scosta=(0, -4, 0)); n = "B"   # scrivania piu' ordinata
    for i, c in enumerate(("#1f4f8c", "#22262b", "#2c6b4a", "#8c1f18")): cassa(a, n, (.055, .28, .31), (.70 + i * .060, .30, .156), ral("dorso" + c, c, ruvido=.5), .7); cassa(a, n, (.034, .002, .11), (.70 + i * .060, .159, .20), car, .8)
    risma(n, .82, -.14, .001, 2, "foglio_ordini", -8); tazza(a, n, -.58, -.06, .001, "#2c5f8d")
    a.add(n, tornio([(0, 0), (.045, 0), (.060, .095), (.052, .095), (.048, .080), (0, .080)], (-.90, .30, .001), "z", 20), Mat("coccio", "#a8593a", 0, .7), .8)
    for i in range(9): g = i * 2.4; l = .13 + .03 * (i % 3); a.add(n, posa(lastra([(-.004, 0), (.004, 0), (.020, l * .55), (0, l), (-.020, l * .55)], .003, (0, 0, 0)), T((-.90, .30, .078)) @ Ro(g, 4, "Z") @ Ro(math.radians(18 + 9 * (i % 4)), 4, "X")), Mat("foglia%d" % (i % 2), ("#3c6b35", "#5b8a45")[i % 2], 0, .5, var=.15), .8)
    F = T((-.62, .30, .085)) @ Ro(math.radians(14), 4, "Z") @ Ro(math.radians(-12), 4, "X"); a.add(n, posa(box((.19, .014, .15), (0, 0, 0)), F), leg, .8); q = box((.16, .0015, .12), (0, 0, 0)); mt = Mat("cartolina", "#ffffff", 0, .2, var=0, sporco=0); etichetta_uv(q, mt, "cartolina", .16, .12); a.add(n, posa(q, F @ T((0, -.0082, 0))), mt, 1.4); a.add(n, posa(box((.05, .09, .004), (0, .045, -.045)), F), leg, .5)
    a.add(n, tornio([(0, 0), (.033, 0), (.034, .15), (.014, .185), (.014, .20), (0, .20)], (-.72, -.26, .001), "z", 18), Mat("bottiglia", "#7fb2cf", 0, .12, sporco=.05), .8); a.add(n, cil(.016, .018, (-.72, -.26, .200), "z", 14), ral("tappo", "#1f4f8c"), .8)
    cassa(a, n, (.13, .17, .030), (-.98, -.05, .016), ner, .8, .005); cassa(a, n, (.10, .035, .002), (-.98, .008, .0322), Mat("lcd", "#9fb09a", 0, .2, sporco=0)); [cassa(a, n, (.020, .016, .003), (-1.016 + .026 * (k % 4), -.030 - .024 * (k // 4), .0325), car if k % 4 < 3 else ral("tasto", "#b5702a"), .8) for k in range(16)]
    cassettiera(n, -.72); cavi(n, .05)
    a.nodo("C", scosta=(0, -8, 0)); n = "C"   # banco di controllo degli ordini, lungo 5,5 m
    risma(n, -1.70, -.10, .001, 4, "foglio_ordini", 8); risma(n, -1.35, .05, .001, 2, "foglio_conti", -14); foglio(a, n, "foglio_conti", .21, .297, 1.20, -.18, .001, 16); tazza(a, n, .82, .12, .001, "#e4ddcb"); foglio(a, n, "postit", .15, .075, -.62, -.30, .001, 8)
    for x, y, w, d, h, k, g in ((-2.25, .12, .46, .38, .30, 0, 5), (-2.22, .10, .34, .30, .22, 2, -9), (1.95, .15, .50, .40, .26, 1, -4)): a.add(n, posa(box((w, d, h), (0, 0, h / 2)), T((x, y, .001 + (.30 if k == 2 else 0))) @ Ro(math.radians(g), 4, "Z")), mat_cartone(k), .7); a.add(n, posa(box((w + .001, .05, .0012), (0, 0, h + .0006)), T((x, y, .001 + (.30 if k == 2 else 0))) @ Ro(math.radians(g), 4, "Z")), Mat("nastro", "#8d6a35", 0, .25), .6)
    a.add(n, posa(box((.085, .17, .055), (0, 0, .028), .012, 1), T((1.50, -.22, 0)) @ Ro(.5, 4, "Z")), ral("lettore", "#d9a514", ruvido=.4), .9); a.add(n, posa(box((.045, .085, .10), (0, -.02, .078), .008, 1), T((1.50, -.22, 0)) @ Ro(.5, 4, "Z")), ner, .8)
    a.add(n, tornio([(0, 0), (.05, 0), (.05, .035), (.035, .035), (.035, 0)], (-.95, .22, .001), "z", 20), Mat("nastro2", "#a87d3d", 0, .3), .8); a.tutto(ao_dist=.12, viste=[dict(az=-20, el=26, nascondi=("B", "C"))])


MANIFESTI = ("solleva", "ordine", "carrelli", "calendario", "persone", "quadro")
def manifesti():
    """Sei manifesti da 0,60 x 0,85 m in cornice; si tiene un solo pezzo. Origine sul muro, al centro."""
    a, m = nuovo("Manifesti", 2048); al = m["acc"]
    for i, k in enumerate(MANIFESTI):
        n = k.capitalize(); a.nodo(n, scosta=(0, -3 * i, 0)); cassa(a, n, (.64, .018, .89), (0, -.009, 0), ral("cornice", "#23262a") if k == "quadro" else al, .4); pannello(a, n, "manif_" + k, .60, .85, (0, -.0190, 0), 1.3, .4 if k != "quadro" else .7)
    a.tutto(ao_dist=.03, viste=[dict(az=-16, el=4, nascondi=[k.capitalize() for k in MANIFESTI if k != "solleva"])])


def vetrata():
    """Finestra interna con la veneziana chiusa, uguale dai due lati: 2,40 x 1,20 m. Origine al centro della parete (spessa 10 cm)."""
    a, m = nuovo("Vetrata_Veneziana", 1024); al = m["acc"]; a.nodo("Vetrata")
    for s in (-1, 1): cassa(a, "Vetrata", (.06, .13, 1.20), (s * 1.17, 0, 0), al, .5); cassa(a, "Vetrata", (2.28, .13, .06), (0, 0, s * .57), al, .5)
    cassa(a, "Vetrata", (.05, .122, 1.08), (0, 0, 0), al, .4)
    for s in (-1, 1):
        for x in (-.5825, .5825):
            q = box((1.115, .0012, 1.08), (0, 0, 0)); mt = Mat("ven", "#ffffff", 0, .35, var=0, sporco=.15); etichetta_uv(q, mt, "veneziana", 2.16, 1.08); a.add("Vetrata", posa(q, Ro(0 if s < 0 else math.pi, 4, "Z") @ T((x, -.0535, 0))), mt, .7)
    a.tutto(ao_dist=.06, viste=[dict(az=-18, el=6)])


def finestra():
    """Finestra a nastro vista da dentro, 4,00 x 1,00 m: sta dietro a quelle della facciata. Il pezzo Cielo e' il vetro illuminato. Origine sul muro, al centro."""
    a, m = nuovo("Finestra_Nastro_Interna", 1024); al = ral("telaio", "#70787c", ruvido=.4); a.nodo("Telaio")
    for s in (-1, 1): cassa(a, "Telaio", (4.0, .07, .07), (0, -.035, s * .465), al, .5); cassa(a, "Telaio", (.07, .07, .86), (s * 1.965, -.035, 0), al, .5)
    for x in (-.975, 0, .975): cassa(a, "Telaio", (.06, .06, .86), (x, -.030, 0), al, .4)
    cassa(a, "Telaio", (4.0, .12, .025), (0, -.060, -.512), al, .5); a.nodo("Cielo", (0, -.012, 0), "Telaio", scosta=(0, -2, 0)); q = box((3.88, .010, .86), (0, -.012, 0)); mt = Mat("cielo", "#ffffff", 0, .15, var=0, sporco=0); etichetta_uv(q, mt, "cielo_finestra", 3.88, .92); a.add("Cielo", q, mt, .8); a.tutto(ao_dist=.05, viste=[dict(az=-18, el=-8)])


def impianti():
    """Quadretto prese industriali con interruttore, tubi e scatole di derivazione che salgono sul muro. Largo 1,5 m, alto 3,6. Origine a terra sul filo del muro."""
    a, m = nuovo("Impianti_Parete", 1024); pv = Mat("pvc", "#9aa0a2", 0, .5, var=.06, sporco=.35); a.nodo("Impianto")
    cassa(a, "Impianto", (.36, .13, .47), (0, -.065, 1.30), pv, .6, .008); pannello(a, "Impianto", "cee", .33, .43, (0, -.1310, 1.30), 1.6, .45)
    qz.LEGGERO = False
    for x, c in ((-.092, "#a5201a"), (.076, "#1f5a9c")): a.add("Impianto", cil(.050, .050, (x, -.130, 1.387), "-y", 18), ral("cee" + c, c, ruvido=.4), .8)
    qz.LEGGERO = True
    cassa(a, "Impianto", (.12, .06, .18), (.42, -.030, 1.30), pv, .8); cassa(a, "Impianto", (.050, .020, .075), (.42, -.066, 1.30), ral("leva", "#2b2f33"), .8)
    cassa(a, "Impianto", (.20, .075, .20), (0, -.0375, 2.55), pv, .8, .006); cassa(a, "Impianto", (.14, .06, .14), (.42, -.030, 2.55), pv, .7); T_ = lambda *p: a.add("Impianto", tubo(list(p), .0125, 10, liscio=False), pv, .4)
    T_((-.04, -.03, 1.53), (-.04, -.03, 2.46)); T_((.04, -.03, 1.53), (.04, -.03, 2.46)); T_((.42, -.03, 1.39), (.42, -.03, 2.49)); T_((.10, -.03, 2.55), (.36, -.03, 2.55)); T_((0, -.03, 2.65), (0, -.03, 3.60)); T_((-.10, -.03, 2.55), (-.80, -.03, 2.55), (-.80, -.03, 3.60)); T_((0, -.03, 1.07), (0, -.03, .30)); cassa(a, "Impianto", (.09, .055, .09), (0, -.0275, .28), pv, .7)
    for x, z in ((-.04, 1.9), (.04, 1.9), (.42, 1.9), (0, 3.1), (-.80, 3.0), (-.45, 2.55)): cassa(a, "Impianto", (.055, .012, .02) if z != 2.55 else (.02, .012, .055), (x, -.006, z), m["acc"], .4)
    a.tutto(ao_dist=.08, viste=[dict(az=-24, el=6), dict(az=-20, el=8, su=(0, -.1, 1.35), r=.55)])


def passerella():
    """Passerella portacavi da 6 m con fasci di cavi, da appendere: i tratti si mettono in fila lungo X. Origine sul fondo, al centro; i tiranti salgono di 0,60 m."""
    a, m = nuovo("Passerella_Cavi", 1024); z = zinco(); a.nodo("Passerella")
    for s in (-1, 1): cassa(a, "Passerella", (6.0, .006, .06), (0, s * .15, .03), z, .5)
    for i in range(20): cassa(a, "Passerella", (.03, .294, .012), (-2.85 + i * .3, 0, .006), z, .4)
    for y, r, c in ((-.095, .026, "#1b1d20"), (-.03, .032, "#2a2c2f"), (.040, .024, "#8a2a20"), (.098, .028, "#44494d")): a.add("Passerella", tubo([(-3.0, y, .012 + r), (-1.5, y + .008, .012 + r), (0, y - .006, .012 + r), (1.5, y + .008, .012 + r), (3.0, y, .012 + r)], r, 8, liscio=False), Mat("cavo" + c, c, 0, .55, var=.12, scala_var=5, sporco=.4), .5)
    for x in (-2, 0, 2): cassa(a, "Passerella", (.03, .40, .025), (x, 0, -.0125), z, .5); [a.add("Passerella", cil(.005, .60, (x, s * .18, 0), "z", 6), m["acc"], .4) for s in (-1, 1)]
    a.tutto(ao_dist=.10, viste=[dict(az=-28, el=-16)])


def pianta_grande():
    """Pianta da ufficio in vaso, alta 1,4 m."""
    a, m = nuovo("Pianta_Ufficio", 512); a.nodo("Pianta"); pianta(a, "Pianta", 0, -.55, m, random.Random(11))
    a.nodi["Pianta"]["pezzi"] and [o.data.transform(T((0, .55, 0))) for o in a.nodi["Pianta"]["pezzi"]]; a.tutto(ao_dist=.2, viste=[dict(az=-25, el=14)])


def insegna():
    """Insegna sulla facciata, 8,00 x 1,30 m. Origine sul muro, al centro."""
    a, m = nuovo("Insegna_Facciata", 2048); a.nodo("Insegna"); cassa(a, "Insegna", (8.0, .10, 1.30), (0, -.05, 0), ral("bordo", "#14324f", ruvido=.4), .15); pannello(a, "Insegna", "insegna", 7.94, 1.29, (0, -.1010, 0), 1.0, .35); a.tutto(ao_dist=.05, viste=[dict(az=-22, el=-8)])


def auto():
    """Utilitaria parcheggiata, bianca: per farne altre si colora il materiale. 4,05 x 1,74 x 1,47 m. Origine a terra al centro, muso verso -Y."""
    a, m = nuovo("Auto_Parcheggiata", 1024); a.liscio = 50; car = Mat("carrozzeria", "#e4e6e6", .1, .22, var=.02, sporco=.18); vet = Mat("vetro", "#12181d", 0, .06, var=.02, sporco=.1); ner = Mat("nero", "#1a1b1d", 0, .6, sporco=.4); cer = Mat("cerchio", "#a5abae", .8, .35, sporco=.35); ros = Mat("fanale", "#8c120d", 0, .12, sporco=.05); luc = Mat("faro", "#d5dde0", .2, .08, sporco=.05); a.nodo("Auto")
    # sezioni lungo la macchina: y, z sotto, z cintura, z tetto, mezza larghezza sotto, cintura, tetto
    prof = [(-2.02, .34, .60, .62, .66, .68, .60), (-1.93, .22, .72, .76, .80, .81, .72), (-1.45, .20, .84, .90, .86, .86, .76), (-1.00, .20, .92, .985, .87, .87, .78), (-.20, .20, .95, 1.42, .87, .87, .62), (.25, .20, .96, 1.47, .87, .87, .62), (.95, .20, .98, 1.43, .87, .87, .60), (1.62, .20, 1.00, 1.16, .86, .86, .70), (1.93, .24, .96, 1.02, .82, .82, .70), (2.02, .36, .80, .82, .74, .76, .68)]
    g = bmesh.new(); an = [[g.verts.new(v) for v in ((-b, y, z0), (-w, y, (z0 + z1) / 2 + .02), (-w * .985, y, z1), (-t, y, z2), (0, y, z2 + .022), (t, y, z2), (w * .985, y, z1), (w, y, (z0 + z1) / 2 + .02), (b, y, z0))] for y, z0, z1, z2, b, w, t in prof]
    [g.faces.new((p[i], q[i], q[(i + 1) % 9], p[(i + 1) % 9])) for p, q in zip(an, an[1:]) for i in range(9)]; g.faces.new(an[0]); g.faces.new(an[-1][::-1]); bmesh.ops.recalc_face_normals(g, faces=g.faces); a.add("Auto", qz._obj(g), car, 1)
    def tra(i, t, f, lato, o=.018):   # punto sul fianco vetrato fra le sezioni i e i+1
        p = [prof[i][k] * (1 - t) + prof[i + 1][k] * t for k in range(7)]; z = p[2] * (1 - f) + p[3] * f; x = p[5] * .985 * (1 - f) + p[6] * f; return (lato * (x + o), p[0], z)
    def foglia(pts, mt, sp=.012):
        g = bmesh.new(); c = sum((Vector(p) for p in pts), Vector()) / len(pts); n = (Vector(pts[1]) - Vector(pts[0])).cross(Vector(pts[2]) - Vector(pts[1])).normalized(); n = n if n.dot(c - Vector((0, .3, .75))) > 0 else -n
        f = g.faces.new([g.verts.new(Vector(p)) for p in pts]); f.normal_update(); f.normal_flip() if f.normal.dot(n) < 0 else None; bmesh.ops.triangulate(g, faces=[f]); a.add("Auto", qz._obj(g), mt, .8)
    for s in (-1, 1):
        foglia([tra(3, .30, .14, s), tra(4, .92, .12, s), tra(4, .92, .88, s), tra(4, .10, .86, s)], vet); foglia([tra(5, .10, .12, s), tra(6, .28, .12, s), tra(6, .28, .80, s), tra(5, .10, .88, s)], vet)
        cassa(a, "Auto", (.14, .09, .10), (s * .95, -.72, 1.02), car, .8, .015); cassa(a, "Auto", (.012, 1.9, .05), (s * .878, .05, .42), ner, .4)
        for y in (-.30, .60): cassa(a, "Auto", (.02, .16, .022), (s * .872, y, .86), ner, .7)
        for y in (-1.27, 1.27):
            a.add("Auto", cil(.345, .06, (s * .845 - .03, y, .315), "x", 22), ner, .4); a.add("Auto", cil(.300, .20, (s * .80 - .10, y, .300), "x", 22, .02), ner, .5); a.add("Auto", cil(.195, .012, (s * .901 - .006, y, .300), "x", 18), cer, .9); a.add("Auto", cil(.05, .012, (s * .909 - .006, y, .300), "x", 12), ner)
            for k in range(5): q = box((.006, .032, .13), (0, 0, .115)); a.add("Auto", posa(q, T((s * .909, y, .300)) @ Ro(k * 2 * math.pi / 5, 4, "X")), ner, .5)
        cassa(a, "Auto", (.30, .10, .13), (s * .60, -1.945, .665), luc, .9, .02); cassa(a, "Auto", (.20, .08, .22), (s * .66, 1.965, .80), ros, .9, .02)
    v = lambda i, t, x: (x, prof[i][0] * (1 - t) + prof[i + 1][0] * t, prof[i][3] * (1 - t) + prof[i + 1][3] * t + .016 + .022 * (1 - abs(x) / (prof[i][6] * (1 - t) + prof[i + 1][6] * t)))
    for i, t0, t1, w0, w1 in ((3, .05, .93, .73, .60), (6, .10, .92, .57, .65)):
        for s in (-1, 1): foglia([v(i, t0, 0), v(i, t0, s * w0), v(i, t1, s * w1), v(i, t1, 0)], vet)
    cassa(a, "Auto", (1.0, .05, .14), (0, -2.005, .42), ner, .7, .01); cassa(a, "Auto", (1.30, .06, .16), (0, 2.005, .40), ner, .5, .01)
    for y, g_ in ((-2.034, 0), (2.024, math.pi)): q = box((.50, .008, .11), (0, 0, 0)); mt = Mat("targa", "#ffffff", 0, .4, var=0, sporco=.1); etichetta_uv(q, mt, "targa_auto", .50, .11); a.add("Auto", posa(q, T((0, y, .55 if g_ else .52)) @ Ro(g_, 4, "Z")), mt, 1)
    cassa(a, "Auto", (1.35, 3.2, .06), (0, 0, .19), ner, .1); a.tutto(ao_dist=.35, viste=[dict(az=-35, el=16), dict(az=145, el=18)])


def senza_cottura(nome, pezzi, scheda):
    """Esporta maglie con UV gia' pronte e copia le texture fatte da superfici_uffici.py."""
    from types import SimpleNamespace
    import json, shutil
    d = os.path.join(qz.USCITA, nome); os.makedirs(d, exist_ok=True); r = bpy.data.objects.new(nome, None); bpy.context.collection.objects.link(r); mt = bpy.data.materials.new(nome); n = 0
    for me in pezzi: me.materials.append(mt); o = bpy.data.objects.new(me.name, me); bpy.context.collection.objects.link(o); o.parent = r; me.calc_loop_triangles(); n += len(me.loop_triangles)
    bpy.context.view_layer.update(); Asset.esporta(SimpleNamespace(nome=nome, dir=d, radice=r)); json.dump({"modello": nome, "triangoli": n, "triangoli_lontano": None, **scheda, "punti": {}}, open(os.path.join(d, nome + ".json"), "w"), indent=1)
    S = os.environ.get("QZ_SUPERFICI", "/tmp/work/sup2"); [shutil.copy(f"{S}/{nome}_{q}.png", d) for q in ("Colore", "Maschera", "Normali")]; print("SCHEDA", nome, n)


def siepe():
    """Tratto di siepe squadrata, 3,00 x 0,60 x 1,10 m: i tratti si mettono in fila. Chiuso sotto dal prato, senza trasparenze."""
    pulisci(); R = random.Random(2); g = bmesh.new(); u = g.loops.layers.uv.new("UV"); X = [-1.5 + .5 * i for i in range(7)]; giro = [(-.31, 0), (-.33, .55), (-.29, 1.02), (0, 1.11), (.29, 1.02), (.33, .55), (.31, 0)]
    V = [[g.verts.new((x, y + (R.uniform(-.045, .045) if 0 < i < 6 and z else 0), z + (R.uniform(-.05, .04) if 0 < i < 6 and z > .6 else 0))) for y, z in giro] for i, x in enumerate(X)]; lungo = [0, .55, 1.03, 1.33, 1.63, 2.11, 2.66]
    for i in range(6):
        for j in range(6):
            f = g.faces.new((V[i][j], V[i + 1][j], V[i + 1][j + 1], V[i][j + 1])); f.smooth = True
            for l, (p, q) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[u].uv = (X[p], lungo[q])
    for q in (V[0][::-1], V[-1]):
        f = g.faces.new(q)
        for l in f.loops: l[u].uv = (l.vert.co.y, l.vert.co.z)
    bmesh.ops.recalc_face_normals(g, faces=g.faces); me = bpy.data.meshes.new("Siepe"); c = sum((f.normal.dot(f.calc_center_median() - Vector((0, 0, .5))) for f in g.faces)); [f.normal_flip() for f in g.faces] if c < 0 else None; g.to_mesh(me); senza_cottura("Siepe_Modulo", [me], {"texture": 1024, "parti": {"Siepe": {"padre": None, "perno_unity": [0, 0, 0]}}})


def panchina():
    """Panchina con posacenere a colonna e fioriera: l'angolo fumatori. Larga 3,1 m. Origine a terra, al centro del retro (muro a y = 0)."""
    a, m = nuovo("Angolo_Fumatori", 1024); leg = m_legno(); cem = Mat("cemento", "#9a988f", 0, .9, var=.15, sporco=.45, grana=.3, scala_grana=150); ner = m["nero"]; a.nodo("Panchina")
    for y in (-.62, -.50, -.38, -.26): cassa(a, "Panchina", (1.80, .10, .035), (-.40, y, .445), leg, .8)
    for z in (.62, .76): q = box((1.80, .032, .11), (0, 0, 0)); a.add("Panchina", posa(q, T((-.40, -.155 + (z - .62) * .25, z)) @ Ro(math.radians(-12), 4, "X")), leg, .8)
    for x in (-1.10, .30): cassa(a, "Panchina", (.06, .46, .05), (x, -.44, .402), ner, .5); [cassa(a, "Panchina", (.06, .05, .38), (x, y, .19), ner, .5) for y in (-.62, -.24)]; a.add("Panchina", posa(box((.05, .03, .42), (0, 0, .21)), T((x, -.195, .40)) @ Ro(math.radians(-12), 4, "X")), ner, .5)
    a.add("Panchina", tornio([(0, 0), (.13, 0), (.13, .02), (.055, .03), (.055, .82), (.11, .84), (.11, .90), (.09, .90), (.085, .87), (0, .87)], (.78, -.32, 0), "z", 22), m["acc"], .7); a.add("Panchina", cil(.084, .012, (.78, -.32, .868), "z", 18), Mat("sabbia", "#b3a079", 0, .95, var=.3, scala_var=60), .6)
    cassa(a, "Panchina", (.62, .50, .46), (1.30, -.33, .23), cem, .8, .02); cassa(a, "Panchina", (.52, .40, .02), (1.30, -.33, .462), Mat("terra", "#40342a", 0, .95), .5); R = random.Random(4); fo = [Mat("cespo%d" % i, c, 0, .7, var=.4, scala_var=40, grana=2, scala_grana=60) for i, c in enumerate(("#3c5a30", "#54733a"))]
    for i in range(7):
        b = cil(R.uniform(.09, .14), .20, (0, 0, -.1), "z", 7, .07); a.add("Panchina", posa(b, T((1.30 + R.uniform(-.17, .17), -.33 + R.uniform(-.10, .10), .54 + R.uniform(0, .07))) @ Ro(R.uniform(0, 3), 4, "Z") @ Ro(R.uniform(-.4, .4), 4, "X")), fo[i % 2], .8)
    a.tutto(ao_dist=.15, viste=[dict(az=-24, el=16)])


def decalcomanie():
    """Fogli piatti con la grafica del foglio Decalcomanie: si tiene un solo pezzo. A terra: origine al centro, si legge guardando verso +Y (nord). A muro: origine al centro, fronte -Y."""
    src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "superfici_uffici.py")).read(); ns = {}; exec(src[src.index("DECAL = "):src.index("def decalcomanie")], ns); pulisci(); parti = {}; mm = []
    for k, (x, y, w, h, lw, lh, muro) in ns["DECAL"].items():
        me = bpy.data.meshes.new(k); P = [(-lw / 2, -lh / 2), (lw / 2, -lh / 2), (lw / 2, lh / 2), (-lw / 2, lh / 2)]; me.from_pydata([(p, 0, q) if muro else (p, q, 0) for p, q in P], [], [(0, 1, 2, 3)]); u = me.uv_layers.new(name="UV"); e = 1.5; mm.append(me)
        for l, (U, W) in zip(u.data, ((x + e, y + h - e), (x + w - e, y + h - e), (x + w - e, y + e), (x + e, y + e))): l.uv = (U / 2048, 1 - W / 2048)
        parti[k] = {"padre": None, "perno_unity": [0, 0, 0], "misura_m": [lw, lh], "a_muro": bool(muro)}
    senza_cottura("Decalcomanie", mm, {"texture": 2048, "parti": parti})


TUTTI = dict(sedia=sedia, scrivania=scrivania, manifesti=manifesti, vetrata=vetrata, finestra=finestra, impianti=impianti, passerella=passerella, pianta=pianta_grande, insegna=insegna, auto=auto, siepe=siepe, panchina=panchina, decalcomanie=decalcomanie)
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
