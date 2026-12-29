"""Naspo in cassetta, quadri elettrici, pulsante d'allarme. Uso: python impianti.py [naspo|quadro|quadro_generale|quadro_bruciato|pulsante]"""
import sys, math
from qz import *
from imballaggi import etichetta_uv

ROSSO = "#9b1810"


def naspo():
    """UNI EN 671-1, DN 25. Origine sul muro al centro della cassetta: da montare con il centro a 1,20 m."""
    pulisci(); a = Asset("Naspo", 2048)
    W, H, P = .66, .70, .24
    rosso = Mat("vernice", ROSSO, 0, .33, var=.05, usura=(.25, "#43100c", 0, .6), sporco=.4, grana=.12, scala_grana=330, spigolo=.002)
    interno = Mat("interno", "#8a1610", 0, .42, var=.08, sporco=.7, grana=.12, scala_grana=330)
    ant = Mat("anta", ROSSO, 0, .33, var=.05, usura=(.25, "#43100c", 0, .6), sporco=.4, grana=.12, scala_grana=330, spigolo=.002,
              decal=[dict(file="iso_F002", pos=(-W / 2 + .098, 0, .262), dim=(.125, .125), ruvido=.4),
                     dict(file="naspo_targa", pos=(.13, 0, -.315), dim=(.15, .03), ruvido=.4)])
    gomma = Mat("tubo", "#161617", 0, .62, var=.15, sporco=.75, col_sporco="#3b352e", grana=.2, scala_grana=600)
    disco = Mat("disco", "#a81a11", 0, .36, var=.05, usura=(.3, "#43100c", 0, .6), sporco=.5, grana=.1, scala_grana=330)
    ottone = Mat("ottone", "#b58c48", 1, .28, var=.12, usura=(.3, "#e8dcb8", 1, .2), sporco=.6)
    acciaio = Mat("acciaio", "#b4b7ba", 1, .32, var=.08, sporco=.5)
    nero = Mat("plastica", "#17181a", 0, .5, var=.1, usura=(.3, "#4a4b4d", 0, .7), sporco=.35, grana=.15, scala_grana=900)
    blu = Mat("volantino", "#a3170f", 0, .38, usura=(.4, "#43100c", 0, .5), sporco=.5)

    a.nodo("Cassetta")
    v = vaschetta(W, H, P - .012, .0016, (0, 0, 0), 0)
    a.add("Cassetta", v[0], interno, .4); a.add("Cassetta", v[1:], rosso, .55)
    for s in (-1, 1):  # bordo ripiegato
        a.add("Cassetta", box((.022, .0016, H - .044), (s * (W / 2 - .0125), -P + .0135, 0)), rosso, .5)
        a.add("Cassetta", box((W - .003, .0016, .022), (0, -P + .0135, s * (H / 2 - .0125))), rosso, .5)

    # bobina: due dischi stampati, mozzo, spire di tubo semirigido
    cx, cz, y0, y1 = -.03, -.03, -.052, -.182
    a.nodo("Bobina", (cx, (y0 + y1) / 2, cz), scosta=(0, -.6, 0))
    Rd = .272
    # disco anteriore con sei finestre: si vede il tubo avvolto
    def spicchio(g0, g1, r0, r1): return [(cx + r1 * math.cos(g), cz + r1 * math.sin(g)) for g in np.linspace(g0, g1, 7)] + [(cx + r0 * math.cos(g), cz + r0 * math.sin(g)) for g in np.linspace(g1, g0, 5)]
    fin = [spicchio(k * math.pi / 3 + .17, (k + 1) * math.pi / 3 - .17, .128, .238) for k in range(6)]
    a.add("Bobina", lastra([(cx + .262 * math.cos(g), cz + .262 * math.sin(g)) for g in np.linspace(0, 2 * math.pi, 48, endpoint=False)], .003, (0, y1, 0), r=.0012, fori=fin), disco, .8)
    a.add("Bobina", tornio([(.258, -.004), (.268, -.004), (.274, 0), (.274, .005), (.268, .009), (.260, .009), (.256, .005), (.256, 0), (.258, -.004)], (cx, y1, cz), "-y", 48), disco, .7)
    a.add("Bobina", tornio([(.030, .002), (.050, .012), (.080, .012), (.092, .002)], (cx, y1, cz), "-y", 32), disco, .7)
    for y, asse in ((y0, "y"),):
        p = [(.030, 0), (.045, .010), (.075, .010), (.085, .004), (.150, .004), (.160, .010), (.200, .010), (.212, .003), (Rd - .008, .003), (Rd - .003, .005), (Rd, .002), (Rd - .002, -.0015), (.212, -.0005), (.030, -.0015), (.030, 0)]
        a.add("Bobina", tornio(p, (cx, y, cz), asse, 48), disco, .8 if y == y1 else .45)
    a.add("Bobina", cil(.105, abs(y1 - y0), (cx, y0, cz), "-y", 28), disco, .3)
    a.add("Bobina", tornio([(0, 0), (.032, 0), (.032, .012), (.027, .017), (.016, .018), (.016, .026), (0, .026)], (cx, y1 - .001, cz), "-y", 20), acciaio)
    for k in range(6):
        g = k * math.pi / 3 + .3; a.add("Bobina", cil(.005, .004, (cx + .062 * math.cos(g), y1 - .010, cz + .062 * math.sin(g)), "-y", 6), acciaio)
    r = .016; passo = (abs(y1 - y0) - .008) / 4
    for strato in range(3):  # tubo avvolto: davanti si vedono tutti gli strati, dietro solo l'ultimo
        R = .138 + strato * .032
        for i in range(4):
            y = y0 - .004 - passo * (i + .5)
            if i < 3 and strato < 2 or (strato == 2 and i == 3): continue
            n = 36; a.add("Bobina", tubo([(cx + R * math.cos(g), y, cz + R * math.sin(g)) for g in np.linspace(0, 2 * math.pi, n, endpoint=False)], r, 8, n, liscio=False, chiuso=True), gomma, .6 if i == 3 else .3)
    ye = y1 + .022
    a.nodo("Bobina_capo", (cx, (y0 + y1) / 2, cz), "Bobina", scosta=(0, -.6, 0))
    capo = [(cx + (.202 + .030 * i / 25) * math.cos(g), ye - .012 * max(0, i - 15) / 10, cz + (.202 + .030 * i / 25) * math.sin(g)) for i, g in enumerate(np.radians(np.linspace(-185, -22, 26)))]
    a.add("Bobina_capo", tubo(capo, r, 10, 28), gomma, .7)
    u = Vector(capo[-1]); d = (Vector(capo[-1]) - Vector(capo[-3])).normalized()
    a.punto("UscitaTubo", u, d, "Bobina")

    # lancia tenuta da una molla sul lato destro, con il getto verso l'alto
    lx, ly = .276, -.192; L0 = Vector((lx, ly, .015)); dl = Vector((0, 0, 1))
    a.nodo("Lancia", L0, scosta=(1.0, 0, 0))
    a.add("Lancia", tornio([(.012, 0), (.0195, .002), (.0195, .030), (.0180, .033), (.0180, .040), (.0195, .043), (.0195, .052), (.013, .054)], L0, "z", 20), ottone)
    a.add("Lancia", tornio([(.013, .050), (.0165, .053), (.0180, .060), (.0165, .068), (.0180, .076), (.0165, .084), (.0180, .092), (.0165, .100), (.0180, .108), (.0165, .114), (.014, .116)], L0, "z", 20), nero)
    a.punto("PresaLancia", L0 + dl * .085, dl, "Lancia")
    a.nodo("Ghiera", L0 + dl * .114, "Lancia", scosta=(1.0, 0, 0))
    zig = [(.013, .114), (.0205, .116), (.0215, .122), (.0215, .150), (.0195, .156), (.0170, .186), (.0185, .190), (.0185, .200), (.0165, .203), (.0100, .203), (.0085, .170), (0, .170)]
    a.add("Ghiera", tornio(zig, L0, "z", 24), ottone, 1.1)
    for k in range(12):
        g = k * math.pi / 6; a.add("Ghiera", box((.0035, .0035, .024), L0 + Vector((.0215 * math.cos(g), .0215 * math.sin(g), .136)), .0008, 1), ottone, .5)
    a.punto("Ugello", L0 + dl * .203, dl, "Ghiera")
    a.nodo("Tubo_lancia", u, None, scosta=(0, -.6, 0))   # raccordo a riposo fra bobina e lancia: si spegne quando si prende la lancia
    a.add("Tubo_lancia", tubo([u, u + d * .035, (lx - .010, ly + .002, -.055), (lx, ly, -.02), L0 + dl * .004], r, 10, 16), gomma, .7)
    zc = L0.z + .068
    a.add("Cassetta", spazza(rett(.003, .018), [(lx + .0205 * math.cos(g), ly + .0205 * math.sin(g), zc) for g in np.radians(np.linspace(-40, 220, 12))], su=(0, 0, 1)), acciaio, .6)
    a.add("Cassetta", box((.018, abs(ly) - .020, .018), (lx, (ly + .020) / 2, zc), .002, 1), acciaio, .5)

    # valvola a sfera con leva e tubo di alimentazione
    vx, vy, vz = -.262, -.110, .262
    a.add("Cassetta", cil(.0170, .078, (vx, vy, .350), "-z", 16), rosso)
    a.add("Cassetta", tornio([(0, 0), (.024, 0), (.024, .016), (.019, .018), (.026, .030), (.026, .052), (.019, .064), (.024, .066), (.024, .082), (0, .082)], (vx, vy, vz + .041), "-z", 8), ottone)
    a.add("Cassetta", cil(.009, .030, (vx, vy - .02, vz), "-y", 14, .001), ottone)
    a.add("Cassetta", tubo([(vx, vy, vz - .04), (vx, vy, vz - .09), (vx + .012, vy + .02, vz - .15), (vx + .06, -.026, vz - .22), (cx - .04, -.022, cz + .02), (cx, -.022, cz)], .0145, 10, 22), gomma, .6)
    a.nodo("Valvola", (vx, vy - .05, vz), scosta=(0, -.6, 0))
    a.add("Valvola", lastra([(vx - .010, vz - .013), (vx + .010, vz - .013), (vx + .013, vz), (vx + .010, vz + .012), (vx + .008, vz + .070), (vx + .004, vz + .075), (vx - .004, vz + .075), (vx - .008, vz + .070), (vx - .010, vz + .012), (vx - .013, vz)], .004, (0, vy - .048, 0), r=.001), blu)
    a.add("Valvola", cil(.0065, .008, (vx, vy - .050, vz), "-y", 6), acciaio)

    # sportello con vetro, cerniera a sinistra
    yp = -P + .0115
    a.nodo("Sportello", (-W / 2 + .004, yp, 0), scosta=(0, -1.4, 0))
    fw, fh = .56, .40; fz = -.085
    a.add("Sportello", lastra(rett(W - .004, H - .004), .0016, (0, yp, 0), fori=[rett(fw, fh, .02, 4, (0, fz))]), ant, 1.0)
    for s in (-1, 1):
        a.add("Sportello", box((.0016, .013, H - .006), (s * (W / 2 - .003), yp + .0065, 0)), rosso, .3)
        a.add("Sportello", box((W - .008, .013, .0016), (0, yp + .0065, s * (H / 2 - .003))), rosso, .3)
        a.add("Cassetta", cil(.005, .055, (-W / 2 + .001, yp - .001, s * .24 - .0275), "z", 10, .001), acciaio)
    cor = [(x, yp - .0010, z) for x, z in rett(fw, fh, .02, 4, (0, fz))]
    a.add("Sportello", spazza([(-.007, -.002), (.007, -.002), (.007, .002), (.004, .0045), (-.004, .0045), (-.007, .002)], cor, su=(0, -1, 0), chiuso=True), nero, .7)
    # istruzioni: lastrina a parte, con piu' spazio nella texture perche' si leggono da vicino
    ist = Mat("istruzioni", "#8f130d", 0, .4, var=0, sporco=.05); q = box((.176, .0006, .132), (.075, yp - .0020, .262), 0)
    a.add("Sportello", q, ist, 3.4); etichetta_uv(a.nodi["Sportello"]["pezzi"][-1], ist, "naspo_istr", .176, .132)
    a.nodo("Vetro", (0, yp, fz), "Sportello", extra="QZ_Vetro")
    a.add("Vetro", box((fw - .004, .002, fh - .004), (0, yp + .001, fz)))
    a.add("Sportello", box((.030, .006, .085), (W / 2 - .032, yp - .004, .19), .003, 2), nero, .9)
    a.add("Sportello", box((.016, .010, .055), (W / 2 - .032, yp - .010, .19), .004, 2), nero, .9)
    a.punto("Maniglia", (W / 2 - .032, yp - .014, .19), None, "Sportello")
    a.tutto(lontano=None, ao_dist=.10, viste=[dict(az=-24, el=8, posa={"Sportello": ("z", -112)}), dict(az=0, el=0, posa={"Sportello": ("z", -100)}, r=.42),
                              dict(az=20, el=12), dict(az=25, el=14, su=(.2, -.2, .0), r=.24, posa={"Sportello": ("z", -112)})])


def quadro(tipo="zona", bruciato=False):
    """Quadro da parete 60 x 80 x 22 cm, origine sul muro al centro (centro a 1,40 m). Generale: interruttore scatolato grande."""
    gen = tipo == "generale"
    pulisci(); a = Asset("Quadro_" + ("Generale" if gen else "Zona") + ("_Bruciato" if bruciato else ""), 2048)
    W, H, P = .60, .80, .22
    fu = dict(fuliggine=((.05, -.12, .02), .24, 1.0)) if bruciato else {}
    fe = dict(fuliggine=((.05, -.20, .22), .26, .95)) if bruciato else {}
    GR = "#b9bdbc"
    lam = Mat("lamiera", GR, 0, .42, var=.04, usura=(.15, "#6d7071", 0, .5), sporco=.35, grana=.12, scala_grana=330, spigolo=.002, **fe)
    por = Mat("porta", GR, 0, .42, var=.04, usura=(.15, "#6d7071", 0, .5), sporco=.35, grana=.12, scala_grana=330, spigolo=.002, **fe,
              decal=[dict(file="quadro_gen" if gen else "quadro_zona", pos=(0, 0, .325), dim=(.24, .0371), ruvido=.45), dict(file="quadro_tensione", pos=(.200, 0, .200), dim=(.090, .018), ruvido=.45), dict(file="quadro_avviso", pos=(-.02, 0, .13), dim=(.26, .117), ruvido=.45),
                     dict(file="quadro_vietato", pos=(-.02, 0, -.03), dim=(.26, .117), ruvido=.45)])
    fondo = Mat("fondo", "#a9adac", 0, .5, sporco=.8, **fu)
    pann = Mat("pannello", "#c4c7c5", 0, .45, var=.03, sporco=.5, grana=.1, scala_grana=330, **fu,
               decal=[dict(file="quadro_generale" if gen else "quadro_interruttore_zona", pos=(0, 0, .305 if gen else .300), dim=(.20, .0309)),
                      dict(file="quadro_riga0", pos=(0, 0, .0425), dim=(.432, .014)), dict(file="quadro_riga1", pos=(0, 0, -.1325), dim=(.432, .014))])
    modu = lambda i, x, z: Mat(f"mod{i}", "#d0d2cf", 0, .45, var=.03, sporco=.5, **fu, decal=[dict(file="modulare", pos=(x, 0, z), dim=(.054, .045))])
    nero = Mat("nero", "#1a1b1d", 0, .45, var=.06, sporco=.35, grana=.12, scala_grana=900, **fu)
    leva_b = Mat("levetta", "#22345c", 0, .4, sporco=.3, **fu)
    rosso = Mat("rosso", "#a3170f", 0, .35, sporco=.3, **fu)
    giallo = Mat("giallo", "#d9a400", 0, .4, sporco=.3, **fu)
    acc = Mat("acciaio", "#b4b7ba", 1, .32, sporco=.5, **fu)
    a.nodo("Cassa")
    v = vaschetta(W, H, P - .015, .0018, (0, 0, 0), 0)
    a.add("Cassa", v[0], fondo, .35); a.add("Cassa", v[1:], lam, .6)
    for s in (-1, 1):   # risvolto per la guarnizione
        a.add("Cassa", box((.020, .0018, H - .04), (s * (W / 2 - .0115), -P + .016, 0)), lam, .5); a.add("Cassa", box((W - .004, .0018, .020), (0, -P + .016, s * (H / 2 - .0115))), lam, .5)
        a.add("Cassa", cil(.006, .06, (-W / 2 - .003, -P + .012, s * .28 - .03), "z", 10, .001), acc)
    for x in (-.14, -.05, .05, .14): a.add("Cassa", cil(.016 if abs(x) < .1 else .012, .022, (x, -.10, -H / 2 - .020), "z", 12, .002), nero, .6)
    for x in (-.05, .05): a.add("Cassa", tubo([(x, -.10, -H / 2 - .018), (x, -.10, -H / 2 - .06)], .010, 8, 2, liscio=False), nero, .4)

    # pannello interno con finestre dei moduli
    yp = -.120
    fr = [rett(.436, .049, 0, 1, (0, z)) for z in (.075, -.100)]
    fr.append(rett(.150, .150, 0, 1, (0, .205)))
    a.add("Cassa", lastra(rett(W - .012, H - .012), .0015, (0, yp, 0), fori=fr), pann, .85)
    for sx in (-1, 1):
        for sz in (-1, 1): a.add("Cassa", cil(.0065, .003, (sx * .265, yp - .0015, sz * .365), "-y", 12, .0008), nero, .6)
    for i, z in enumerate((.075, -.100)):
        a.add("Cassa", box((.44, .010, .035), (0, yp + .035, z)), acc, .25)
        for k in range(8):
            x = -.189 + k * .054
            m = modu(i * 8 + k, x, z)
            a.add("Cassa", box((.0535, .046, .086), (x, yp + .028, z)), m, .3)
            a.add("Cassa", box((.0530, .020, .0445), (x, yp - .006, z), .0015, 1), m, 1.0)
            su = not (bruciato and k % 2) 
            a.add("Cassa", box((.047, .013, .011), (x, yp - .019, z + (.009 if su else -.009)), .002, 1, ("X", -22 if su else 22)), leva_b, .7)
        a.add("Cassa", box((.436, .004, .049), (0, yp + .004, z)), nero, .15)
    # interruttore generale: rotativo giallo e rosso, oppure scatolato con leva
    zg = .205
    a.nodo("InterruttoreGenerale", (0, yp - .052, zg), scosta=(0, -.5, 0))
    if gen:
        sc = Mat("scatolato", "#25272a", 0, .42, var=.05, sporco=.3, grana=.1, scala_grana=900, decal=[dict(file="onoff", pos=(.056, 0, zg), dim=(.022, .110))], **fu)
        a.add("Cassa", box((.146, .085, .146), (0, yp + .0045, zg), .003), sc, .9)
        a.add("Cassa", box((.056, .008, .100), (0, yp - .041, zg), .002), nero, .8)
        a.nodi["InterruttoreGenerale"]["perno"] = Vector((0, yp - .030, zg))
        a.add("InterruttoreGenerale", box((.040, .050, .022), (0, yp - .064, zg + .022), .004, 2, None), rosso, 1.1)
        a.add("InterruttoreGenerale", box((.026, .030, .012), (0, yp - .040, zg + .014), .002, 1), nero, .6)
    else:
        a.add("Cassa", box((.146, .085, .146), (0, yp + .010, zg), .003), nero, .6)
        a.add("Cassa", box((.088, .006, .088), (0, yp - .0355, zg), .004), giallo, .9)
        a.add("Cassa", tornio([(0, 0), (.034, 0), (.032, .010), (0, .010)], (0, yp - .038, zg), "-y", 28), nero, .7)
        a.add("InterruttoreGenerale", tornio([(0, 0), (.027, 0), (.027, .006), (.024, .010), (0, .010)], (0, yp - .048, zg), "-y", 28), rosso)
        a.add("InterruttoreGenerale", box((.017, .026, .056), (0, yp - .068, zg), .005, 2), rosso)
        a.add("InterruttoreGenerale", box((.003, .0008, .016), (0, yp - .0812, zg + .017)), Mat("tacca", "#e8e8e4", sporco=.1))
    # cavi visibili nella parte alta dietro il pannello
    # sportello, cerniera a sinistra
    yd = -P + .0125
    a.nodo("Sportello", (-W / 2 - .003, yd, 0), scosta=(0, -1.3, 0))
    a.add("Sportello", lastra(rett(W, H, .002, 1), .0018, (0, yd - .001, 0)), por, 1.0)
    for s in (-1, 1):
        a.add("Sportello", box((.0018, .014, H - .002), (s * (W / 2 - .001), yd + .006, 0)), por, .35); a.add("Sportello", box((W - .002, .014, .0018), (0, yd + .006, s * (H / 2 - .001))), por, .35)
    # spia di tensione sulla faccia esterna dello sportello: si vede anche a quadro chiuso e di lato. Pezzo a parte, da accendere e spegnere.
    a.add("Sportello", tornio([(0, 0), (.0185, 0), (.0185, .003), (.0165, .0055), (.0128, .0055), (.0120, .004), (0, .004)], (.200, yd - .0025, .235), "-y", 24), acc, .9)
    a.nodo("Spia", (.200, yd - .006, .235), "Sportello", extra="QZ_Spia_Verde")
    a.add("Spia", tornio([(.0118, 0), (.0118, .007), (.0100, .0115), (.0060, .0145), (0, .0155)], (.200, yd - .006, .235), "-y", 24))
    a.add("Sportello", box((.034, .006, .110), (.262, yd - .0055, 0), .003), nero, .9)
    a.add("Sportello", box((.020, .012, .078), (.262, yd - .0120, -.008), .004), nero, .9)
    a.add("Sportello", cil(.0055, .005, (.262, yd - .0080, .042), "-y", 12, .0008), acc)
    a.punto("Maniglia", (.262, yd - .018, 0), None, "Sportello")
    if bruciato:  # cavi fusi che escono dal basso della finestra
        for k, (x, dx) in enumerate(((.03, .05), (.09, -.03), (-.02, .02))):
            a.add("Cassa", tubo([(x, yp + .01, -.115), (x + dx * .3, yp - .03, -.130), (x + dx, yp - .034, -.19), (x + dx * 1.3, yp - .012, -.24 - k * .012)], .0042, 8, 14), nero, .6)
    a.tutto(lontano=None, ao_dist=.10, viste=[dict(az=-22, el=6, posa={"Sportello": ("z", -112)}), dict(az=22, el=8), dict(az=14, el=8, su=(.0, -.15, .06), r=.27, posa={"Sportello": ("z", -112)})])


def pulsante():
    """Pulsante manuale d'allarme con vetrino. Origine sul muro al centro (centro a 1,40 m)."""
    pulisci(); a = Asset("Pulsante_Allarme", 1024)
    rosso = Mat("scocca", "#a01a12", 0, .33, var=.04, usura=(.2, "#5d1410", 0, .5), sporco=.35, grana=.12, scala_grana=1200, spigolo=.002, decal=[dict(file="allarme_testa", pos=(0, 0, .0405), dim=(.080, .013), ruvido=.4)])
    fronte = Mat("vetrino", "#e6e6e1", 0, .22, var=.02, sporco=.15, decal=[dict(file="allarme_fronte", pos=(0, 0, -.007), dim=(.064, .064), ruvido=.12)])
    nero = Mat("nero", "#151617", 0, .5, sporco=.2)
    a.nodo("Base")
    S = .108
    a.add("Base", box((S, .034, S), (0, -.017, 0), .006, 3), nero, .3)
    a.add("Base", lastra(rett(S + .002, S + .002, .010, 5), .026, (0, -.030, 0), r=.004, seg=3, fori=[rett(.066, .066, .003, 2, (0, -.007))]), rosso, 1.0)
    a.add("Base", lastra(rett(.068, .068), .001, (0, -.036, -.007)), nero, .5)
    a.nodo("Vetrino", (0, -.0480, -.007), scosta=(0, -.3, 0))
    a.add("Vetrino", lastra(rett(.0645, .0645, .002, 2), .003, (0, -.0465, -.007), r=.0006), fronte, 2.0)
    a.nodo("Spia", (.043, -.056, -.046), extra="QZ_Spia_Rossa")
    a.add("Spia", tornio([(.0028, -.002), (.0028, .001), (.0018, .0024), (0, .0028)], (.043, -.056, -.046), "-y", 12))
    a.add("Base", cil(.0042, .0008, (0, -.0557, -.0468), "-y", 14), nero)  # foro della chiave di prova
    a.punto("Premi", (0, -.050, -.007), (0, 1, 0), "Vetrino")
    a.tutto(ao_dist=.04, viste=[dict(az=-28, el=16), dict(az=0, el=0)])


TUTTI = dict(naspo=naspo, quadro=quadro, quadro_generale=lambda: quadro("generale"), quadro_bruciato=lambda: quadro("zona", True), pulsante=pulsante)
for q in sys.argv[1:] or TUTTI: TUTTI[q]()
