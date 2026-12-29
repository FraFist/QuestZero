"""Sirena, pannello d'allarme, luci di emergenza, tabellone dell'appello, bacheca, serranda di PT2. Uso: python sicurezza.py [nome ...]"""
import sys, math
from qz import *
from imballaggi import mat_comuni, etichetta_uv
from ambiente import ral


def viti(a, nodo, xs, y, zs, m, r=.0045):
    for x in xs:
        for z in zs: a.add(nodo, cil(r, .002, (x, y, z), "-y", 10, .0005), m, .7)


def sirena():
    """Sirena con lampeggiante, da parete. La cupola rossa e' un pezzo a parte: si accende dal materiale QZ_Spia_Rossa."""
    pulisci(); a = Asset("Sirena_Allarme", 1024); m = mat_comuni(); ros = ral("plastica", "#a3170f", ruvido=.36, usura=(.1, "#5a1410", 0, .5))
    a.nodo("Corpo"); a.add("Corpo", lastra(rett(.120, .185, .022, 6, (0, -.02)), .034, (0, 0, 0), r=.006, seg=3), ros)
    # tromba: anelli e griglia
    a.add("Corpo", tornio([(.050, 0), (.050, .010), (.046, .014), (.042, .012), (.040, .004), (0, .004)], (0, -.034, -.050), "-y", 40), ros)
    for r in (.012, .022, .032): a.add("Corpo", tornio([(r - .0028, .002), (r - .0028, .009), (r + .0028, .009), (r + .0028, .002)], (0, -.034, -.050), "-y", 32), m["nero"], .8)
    for g in range(3): a.add("Corpo", trasforma(box((.082, .003, .0045), (0, 0, 0), .001, 1), Matrix.Translation((0, -.041, -.050)) @ Matrix.Rotation(math.radians(60 * g), 4, "Y")), m["nero"], .8)
    a.add("Corpo", tornio([(.039, 0), (.039, .007), (.036, .009), (.030, .009), (.030, 0)], (0, -.034, .036), "-y", 36), m["nero"])
    viti(a, "Corpo", (-.046, .046), -.034, (-.099, .059), m["acc"])
    a.add("Corpo", cil(.010, .020, (0, -.017, .070), "z", 14, .001), m["nero"]); a.add("Corpo", tubo([(0, -.017, .088), (0, -.017, .16)], .0055, 8, 2, liscio=False), m["nero"], .5)
    a.nodo("Lampeggiante", (0, -.043, .036), "Corpo", extra="QZ_Spia_Rossa")
    a.add("Lampeggiante", tornio([(.0335, 0), (.0335, .016), (.0315, .023), (.026, .028), (.016, .0305), (0, .031)], (0, -.041, .036), "-y", 32))
    a.punto("Suono", (0, -.06, -.05), (0, -1, 0), "Corpo"); a.tutto(ao_dist=.03, viste=[dict(az=-26, el=8), dict(az=35, el=20)])


def pannello():
    """Pannello luminoso ALLARME INCENDIO, da parete, 36 x 15 cm. La scritta e' un pezzo a parte: per accenderla si usa la sua texture come emissione."""
    pulisci(); a = Asset("Pannello_Allarme_Incendio", 1024); m = mat_comuni(); ros = ral("scocca", "#8f150e", ruvido=.4)
    a.nodo("Corpo"); a.add("Corpo", lastra(rett(.370, .160, .010, 4), .052, (0, 0, 0), fori=(), r=.004, seg=2), ros)
    a.add("Corpo", spazza([(-.004, 0), (.004, 0), (.004, .005), (-.004, .005)], [(x, -.051, z) for x, z in rett(.352, .142, .004, 2)], su=(0, -1, 0), chiuso=True), ros, .8)
    a.add("Corpo", cil(.009, .018, (.10, -.026, .078), "z", 14, .001), m["nero"]); a.add("Corpo", tubo([(.10, -.026, .094), (.10, -.026, .16)], .005, 8, 2, liscio=False), m["nero"], .5)
    sch = Mat("scritta", "#b3160d", 0, .3, var=0, sporco=.05, decal=[dict(file="allarme_pannello", pos=(0, 0, 0), dim=(.340, .130), ruvido=.3)])
    a.nodo("Scritta", (0, -.053, 0), "Corpo"); a.add("Scritta", box((.342, .002, .132), (0, -.053, 0), .0006, 1), sch, 1.6)
    a.tutto(ao_dist=.03, viste=[dict(az=-24, el=8)])


def luce():
    """Lampada di sicurezza da parete, 34 x 13 cm. Pezzi che si accendono: Luce (bianca) e Spia (verde, batteria carica)."""
    pulisci(); a = Asset("Luce_Emergenza", 512); m = mat_comuni(); bia = ral("scocca", "#c9cbc8", ruvido=.45, usura=(.05, "#8a8c8a", 0, .5))
    a.nodo("Corpo"); a.add("Corpo", lastra(rett(.340, .130, .016, 5), .030, (0, 0, 0), r=.004, seg=2), bia)
    a.nodo("Luce", (0, -.045, .010), "Corpo", extra="QZ_Luce_Bianca"); a.add("Luce", lastra(rett(.316, .088, .012, 5, (0, .010)), .028, (0, -.029, 0), r=.009, seg=3))
    a.add("Corpo", box((.316, .006, .003), (0, -.031, -.040), .001, 1), m["nero"], .5)
    a.nodo("Spia", (.140, -.031, -.051), "Corpo", extra="QZ_Spia_Verde"); a.add("Spia", cil(.0032, .003, (.140, -.030, -.051), "-y", 12, .001)); a.add("Corpo", cil(.0045, .0015, (.122, -.030, -.051), "-y", 12, .0004), m["nero"])
    a.tutto(ao_dist=.03, viste=[dict(az=-24, el=8)])


def uscita():
    """Cartello di uscita luminoso, a bandiera sotto il soffitto o sopra una porta, 35 x 19 cm, visibile dai due lati. Origine in alto, al centro."""
    pulisci(); a = Asset("Uscita_Luminosa", 1024); m = mat_comuni(); bia = ral("scocca", "#c9cbc8", ruvido=.45, usura=(.05, "#8a8c8a", 0, .5))
    a.nodo("Corpo"); a.add("Corpo", box((.360, .060, .045), (0, 0, -.0725), .006, 2), bia)
    for s in (-1, 1): a.add("Corpo", cil(.0045, .050, (s * .13, 0, -.052), "z", 10), m["acc"], .6); a.add("Corpo", cil(.018, .004, (s * .13, 0, -.004), "z", 20, .001), m["acc"], .6)
    a.nodo("Pannello", (0, 0, -.18), "Corpo")
    d = [dict(file="uscita_luminosa", pos=(0, 0, -.183), dim=(.340, .170), ruvido=.25, faccia=f) for f in ("-y", "y")]
    a.add("Pannello", lastra(rett(.344, .174, .006, 3, (0, -.183)), .010, (0, .005, 0), r=.001, seg=1), Mat("pannello", "#237f52", 0, .25, var=0, sporco=.05, decal=d), 1.6)
    a.nodo("Spia", (.155, -.031, -.085), "Corpo", extra="QZ_Spia_Verde"); a.add("Spia", cil(.003, .003, (.155, -.0295, -.080), "-y", 12, .001))
    a.tutto(ao_dist=.03, viste=[dict(az=-24, el=2), dict(az=160, el=2)])


NOMI = ["Rossi", "Bianchi", "Ferrari", "Conti", "Tu"]   # gli stessi nomi sono sui gilet dei colleghi; Conti e' chi va aiutato


def appello():
    """Tabellone del punto di raccolta su due pali. Ogni nome e' una targhetta da toccare; accanto, la spunta verde e' un pezzo a parte."""
    pulisci(); a = Asset("Tabellone_Appello", 2048); m = mat_comuni(); zinc = Mat("zinco", "#9aa0a2", .9, .42, var=.12, sporco=.4)
    fog = Mat("foglio", "#f3f4f1", 0, .35, var=.02, sporco=.15, decal=[dict(file="appello", pos=(0, 0, 1.45), dim=(.90, .64), ruvido=.35)])
    a.nodo("Tabellone"); a.add("Tabellone", box((.90, .006, .64), (0, 0, 1.45), .001, 1), fog, .7)
    a.add("Tabellone", spazza([(-.012, -.010), (.012, -.010), (.012, .010), (-.012, .010)], [(x, 0, z + 1.45) for x, z in rett(.916, .656, .014, 4)], su=(0, -1, 0), chiuso=True), m["acc"], .7)
    for s in (-1, 1):
        a.add("Tabellone", tubo([(s * .36, .036, 0), (s * .36, .036, 1.82)], .024, 16, 2, liscio=False), zinc, .5); a.add("Tabellone", cil(.026, .012, (s * .36, .036, 1.815), "z", 16, .003), m["nero"], .5)
        a.add("Tabellone", box((.16, .16, .008), (s * .36, .036, .004), .002, 1), zinc, .5)
        for z in (1.26, 1.64): a.add("Tabellone", box((.075, .014, .030), (s * .36, .010, z), .003, 1), zinc, .5)
    # gancio per la planimetria, sotto il tabellone
    for s in (-1, 1): a.add("Tabellone", box((.030, .012, .034), (s * .14, -.004, 1.112), .003, 2), m["nero"], .7)
    a.punto("PostoPlanimetria", (0, -.012, 1.105), (0, -1, 0), "Tabellone")
    ver = Mat("spunta", "#1f7a4b", 0, .35, var=.02, sporco=.05)
    for i, r in enumerate(NOMI):
        zr = 1.45 + .32 - .160 - .096 * i - .048; n = "Nome_" + r; a.nodo(n, (0, -.006, zr), "Tabellone")
        t = Mat(n, "#ffffff", 0, .4, var=.01, sporco=.05); a.add(n, box((.86, .004, .082), (0, -.0055, zr), .001, 1), t, 1.2); q = box((.856, .0004, .0816), (0, -.0078, zr), 0); a.add(n, q, t, 1.3); etichetta_uv(a.nodi[n]["pezzi"][-1], t, "appello_nome%d" % i, .856, .0816)
        x = .43 - .038 - .026
        a.nodo("Presente_" + r, (x, -.008, zr), n); c = [(-.022, .002), (-.014, .010), (-.006, .001), (.018, .024), (.026, .016), (-.006, -.016)]
        a.add("Presente_" + r, lastra([(x + p, zr + q_) for p, q_ in reversed(c)], .004, (0, -.0075, 0), r=.0008, seg=1), ver, 1.2)
    a.tutto(ao_dist=.05, viste=[dict(az=-22, el=6), dict(az=-14, el=4, su=(.15, 0, 1.45), r=.32)])


def planimetria():
    """Planimetria A3 plastificata, da staccare e consegnare. Origine in alto al centro, sul gancio."""
    pulisci(); a = Asset("Planimetria", 2048); m = mat_comuni(); W, H = .420, .297
    car = Mat("foglio", "#ffffff", 0, .18, var=.01, sporco=.05); a.nodo("Foglio")
    a.add("Foglio", lastra(rett(W + .016, H + .016, .008, 4, (0, -H / 2 - .008)), .0014, (0, .0007, 0), r=.0003), Mat("plastica", "#d9dedc", 0, .12, var=.02, sporco=.1), .35)
    q = box((W, .0002, H), (0, -.0009, -H / 2 - .008), 0); a.add("Foglio", q, car, 1.0); etichetta_uv(a.nodi["Foglio"]["pezzi"][-1], car, "planimetria", W, H)
    a.punto("Presa_Destra", (W / 2, 0, -.20), None, "Foglio"); a.punto("Presa_Sinistra", (-W / 2, 0, -.20), None, "Foglio")
    a.tutto(ao_dist=.02, viste=[dict(az=-12, el=4)])


def telefono_fisso():
    """Telefono da parete o da banco con tasti veri e cornetta che si stacca. Origine sul muro al centro; per il banco si gira di 90 gradi."""
    pulisci(); a = Asset("Telefono_Fisso", 2048); m = mat_comuni(); gri = ral("scocca", "#26282b", ruvido=.45, usura=(.15, "#55585c", 0, .6)); W, H = .185, .225
    a.nodo("Base"); a.add("Base", lastra(rett(W, H, .012, 5), .042, (0, 0, 0), r=.006, seg=3), gri)
    xc = -.058  # culla della cornetta a sinistra
    for z in (-.072, .072): a.add("Base", box((.056, .010, .046), (xc, -.045, z), .004, 2), gri, .8); a.add("Base", tornio([(.017, 0), (.022, 0), (.024, .004), (.021, .006), (.015, .003)], (xc, -.049, z), "-y", 24), m["nero"], .8)
    a.nodo("Gancio", (xc, -.050, .040), "Base"); a.add("Gancio", box((.012, .010, .016), (xc, -.050, .040), .002, 2), m["nero"])
    et = Mat("emergenza", "#ffffff", 0, .4, var=.01, sporco=.05); q = box((.110, .0008, .0341), (.030, -.0424, -.088), 0); a.add("Base", q, et, 1.8); etichetta_uv(a.nodi["Base"]["pezzi"][-1], et, "telefono_emergenza", .110, .0341)
    a.nodo("Display", (.030, -.043, .086), "Base"); dp = Mat("display", "#ffffff", 0, .1, var=0, sporco=0); q = box((.108, .0012, .027), (.030, -.0428, .086), 0); a.add("Display", q, dp, 1.6); etichetta_uv(a.nodi["Display"]["pezzi"][-1], dp, "telefono_display", .108, .027)
    nomi = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "Asterisco", "0", "Cancelletto"]
    for i, n in enumerate(nomi):
        x, z = .030 + (i % 3 - 1) * .034, .048 - (i // 3) * .031; k = "Tasto_" + n; a.nodo(k, (x, -.042, z), "Base", scosta=(0, -.15, 0)); t = Mat("t" + n, "#ffffff", 0, .45, var=.01, sporco=.12)
        a.add(k, box((.029, .010, .023), (x, -.0435, z), .0025, 3), Mat("corpo_t", "#e9eae7", 0, .45, var=.01, sporco=.12), 1.0); q = box((.0235, .0003, .0188), (x, -.0486, z), 0); a.add(k, q, t, 2.2); etichetta_uv(a.nodi[k]["pezzi"][-1], t, "tasto%d" % i, .0235, .0188)
    # cornetta: ricevitore in alto, microfono in basso
    a.nodo("Cornetta", (xc, -.082, 0), scosta=(-.4, -.4, 0)); sez = rett(.034, .020, .007, 3)
    a.add("Cornetta", spazza(sez, curva([(xc, -.062, .088), (xc, -.080, .070), (xc, -.088, .035), (xc, -.088, -.035), (xc, -.080, -.070), (xc, -.062, -.088)], 22), su=(1, 0, 0)), gri, 1.0)
    for z in (-.076, .076):
        a.add("Cornetta", tornio([(0, 0), (.019, 0), (.0235, .004), (.0245, .010), (.0215, .020), (.012, .026), (0, .027)], (xc, -.054, z), "-y", 26), gri, 1.0)
        for r, n in ((.006, 6), (.012, 10)):
            for g in range(n): a.add("Cornetta", cil(.0014, .0004, (xc + r * math.cos(2 * math.pi * g / n), -.0540, z + r * math.sin(2 * math.pi * g / n)), "y", 6), m["nero"], .6)
    a.punto("Presa", (xc, -.088, 0), (0, -1, 0), "Cornetta"); a.punto("Orecchio", (xc, -.054, .076), (0, 1, 0), "Cornetta"); a.punto("AttaccoCavoCornetta", (xc, -.070, -.094), (0, 0, -1), "Cornetta"); a.punto("AttaccoCavoBase", (xc, -.020, -.114), (0, 0, -1), "Base")
    a.add("Base", cil(.005, .010, (xc, -.020, -.118), "z", 12, .001), m["nero"])
    # cavo a spirale a riposo: si nasconde quando la cornetta e' in mano e la scena disegna il suo
    a.nodo("Cavo_a_riposo", (xc, -.020, -.114), "Base"); asse = curva([(xc, -.070, -.094), (xc, -.072, -.150), (xc - .004, -.046, -.205), (xc, -.022, -.170), (xc, -.020, -.116)], 60); pts = []
    for i, p in enumerate(asse):
        for k in range(4): 
            g = (i + k / 4) * 2 * math.pi / 1.6; q0 = p if i + 1 >= len(asse) else p.lerp(asse[i + 1], k / 4) if hasattr(p, "lerp") else tuple(p[j] + (asse[i + 1][j] - p[j]) * k / 4 for j in range(3))
            pts.append((q0[0] + .0050 * math.cos(g), q0[1] + .0050 * math.sin(g), q0[2]))
    a.add("Cavo_a_riposo", tubo(pts, .0014, 5, len(pts), liscio=False), m["nero"], .5)
    a.tutto(ao_dist=.03, viste=[dict(az=-24, el=10), dict(az=30, el=14, posa={}), dict(az=0, el=2, su=(.03, 0, .01), r=.09)])


def presa_parete():
    """Presa industriale a parete con la spina della multipresa: si tira verso di se'. Origine sul muro, al centro della scatola (0,30 m da terra)."""
    pulisci(); a = Asset("Presa_Parete", 1024); m = mat_comuni(); gri = ral("scatola", "#a9aeb0", ruvido=.5, usura=(.1, "#7d8284", 0, .5))
    a.nodo("Scatola"); a.add("Scatola", lastra(rett(.086, .110, .008, 4), .044, (0, 0, 0), r=.005, seg=3), gri)
    a.add("Scatola", tornio([(.0250, 0), (.0250, .0035), (.0205, .0045), (.0195, .0030), (.0195, -.012), (0, -.012)], (0, -.0435, -.008), "-y", 28), gri, 1.2)
    for d in (-.0095, .0095): a.add("Scatola", cil(.0026, .0006, (d, -.0330, -.008), "-y", 8), m["nero"])
    a.add("Scatola", cil(.0085, .60, (0, -.022, .054), "z", 14), gri, .4); a.add("Scatola", cil(.0125, .014, (0, -.022, .052), "z", 14, .002), gri, .7)
    for z in (.12, .45): a.add("Scatola", box((.034, .034, .012), (0, -.016, z), .003, 1), gri, .6)
    a.nodo("Coperchio", (0, -.046, .026), "Scatola", scosta=(0, -.3, .2)); c = lastra(rett(.066, .062, .010, 4, (0, .031)), .008, (0, 0, 0), r=.0025, seg=2); c.data.transform(Matrix.Translation((0, -.046, .026)) @ Matrix.Rotation(math.radians(28), 4, "X")); a.add("Coperchio", c, gri)
    a.nodo("Spina", (0, -.040, -.008), scosta=(0, -.7, 0)); ne = m["nero"]
    a.add("Spina", tornio([(0, 0), (.0175, 0), (.0188, .0015), (.0188, .020), (.0155, .027), (.0100, .035), (0, .035)], (0, -.0405, -.008), "-y", 24), ne)
    a.add("Spina", tornio([(.0075, .032), (.0075, .036), (.0058, .038), (.0066, .042), (.0052, .045), (.0058, .049), (.0044, .054), (0, .054)], (0, -.0405, -.008), "-y", 12), ne, .7)
    for d in (-.0095, .0095): a.add("Spina", cil(.0024, .018, (d, -.0400, -.008), "y", 10, .0005), m["acc"], .7)
    a.add("Spina", tubo([(0, -.090, -.008), (0, -.112, -.012), (0, -.126, -.045), (0, -.118, -.14), (.004, -.106, -.24), (.012, -.112, -.2880), (.05, -.135, -.2958), (.12, -.15, -.2958)], .0042, 8, 26), ne, .8)
    a.punto("Cavo", (.12, -.15, -.2958), (1, 0, 0), "Spina"); a.punto("Presa", (0, -.066, -.008), (0, 1, 0), "Spina")
    a.tutto(ao_dist=.05, viste=[dict(az=-34, el=10, su=(0, -.03, -.02), r=.13), dict(az=30, el=12)])


def elettromagnete():
    """Elettromagnete che tiene aperta un'anta di PT1, su un sostegno a terra. Origine a terra sotto il centro del magnete, la faccia che attira guarda -Y."""
    pulisci(); a = Asset("Elettromagnete_Porta", 512); m = mat_comuni(); gri = ral("scocca", "#b9bcba", ruvido=.45); zinc = Mat("zinco", "#9aa0a2", .9, .42, var=.12, sporco=.4)
    a.nodo("Sostegno"); a.add("Sostegno", box((.12, .14, .006), (0, .085, .003), .002, 1), zinc, .7); a.add("Sostegno", box((.04, .04, .40), (0, .085, .206), .004, 2), zinc, .6)
    for x in (-.043, .043):
        for y in (.035, .135): a.add("Sostegno", cil(.007, .007, (x, y, .005), "z", 6, .001), m["acc"], .7)
    a.nodo("Magnete", (0, .012, .35)); a.add("Magnete", box((.085, .042, .085), (0, .044, .35), .006, 3), gri); a.add("Magnete", tornio([(.0, 0), (.028, 0), (.028, .010), (.024, .011), (.0, .011)], (0, .023, .35), "-y", 28), m["acc"], 1.0)
    a.nodo("Spia", (.030, .022, .380), "Magnete", extra="QZ_Spia_Verde"); a.add("Spia", cil(.0032, .003, (.030, .024, .380), "-y", 12, .001))
    a.punto("Contatto", (0, .012, .35), (0, -1, 0), "Magnete"); a.tutto(ao_dist=.05, viste=[dict(az=-30, el=16)])


def sgancio():
    """Pulsante a muro che chiude la porta tagliafuoco. Origine sul muro, centro a 1,20 m."""
    pulisci(); a = Asset("Pulsante_Chiusura_Porta", 512); m = mat_comuni(); gri = ral("scocca", "#d0d2cf", ruvido=.45, usura=(.05, "#8a8c8a", 0, .5))
    a.nodo("Scatola"); a.add("Scatola", lastra(rett(.095, .120, .008, 4), .042, (0, 0, 0), r=.005, seg=3), gri)
    et = Mat("scritta", "#ffffff", 0, .4, var=.01, sporco=.05); q = box((.085, .0006, .026), (0, -.0422, .040), 0); a.add("Scatola", q, et, 1.8); etichetta_uv(a.nodi["Scatola"]["pezzi"][-1], et, "chiusura_porta", .085, .026)
    a.add("Scatola", tornio([(.0240, 0), (.0240, .004), (.0210, .006), (.0180, .005), (0, .005)], (0, -.0415, -.014), "-y", 28), m["nero"])
    a.nodo("Tasto", (0, -.047, -.014), "Scatola"); a.add("Tasto", tornio([(0, 0), (.0170, 0), (.0170, .008), (.0150, .011), (0, .0118)], (0, -.0455, -.014), "-y", 28), ral("tasto", "#1f7a4b", ruvido=.35))
    a.add("Scatola", cil(.0085, .50, (0, -.020, .058), "z", 14), gri, .4); a.add("Scatola", cil(.0125, .014, (0, -.020, .056), "z", 14, .002), gri, .7)
    a.punto("Premi", (0, -.057, -.014), (0, 1, 0), "Tasto"); a.tutto(ao_dist=.04, viste=[dict(az=-26, el=8, su=(0, -.02, 0), r=.10)])


def bacheca():
    """Bacheca del corso, da parete, 130 x 95 cm. La Superficie e' libera e ha la sua area di texture intera: ci si puo' mettere una scheda diversa."""
    pulisci(); a = Asset("Bacheca_Corso", 2048); m = mat_comuni()
    a.nodo("Bacheca"); a.add("Bacheca", box((1.30, .012, .95), (0, -.008, 0), .001, 1), Mat("feltro", "#38536e", 0, .95, var=.12, scala_var=30, sporco=.2, grana=.5, scala_grana=700), .7)
    a.add("Bacheca", spazza([(-.014, -.014), (.014, -.014), (.014, .012), (.009, .016), (-.014, .016)], [(x, -.014, z) for x, z in rett(1.30, .95, .004, 2)], su=(0, -1, 0), chiuso=True), m["acc"], .7)
    a.add("Bacheca", box((.80, .003, .080), (0, -.0155, .400), .0006, 1), Mat("testa", "#1f4f8c", 0, .4, var=.02, sporco=.1, decal=[dict(file="bacheca_testa", pos=(0, 0, .400), dim=(.80, .080), ruvido=.4)]), 1.0)
    a.add("Bacheca", box((.42, .0012, .594), (-.40, -.0146, -.01), 0), Mat("foglio", "#ffffff", 0, .6, var=.01, sporco=.05, decal=[dict(file="bacheca_foglio", pos=(-.40, 0, -.01), dim=(.42, .594), ruvido=.6)]), 1.1)
    a.nodo("Scheda", (.215, -.0146, -.01), "Bacheca"); a.add("Scheda", box((.74, .0012, .594), (.215, -.0146, -.01), 0), Mat("scheda", "#eef0ee", 0, .6, var=.01, sporco=.08), .5)
    pun = [ral("puntina%d" % i, c, sporco=.1) for i, c in enumerate(("#a3170f", "#1f4f8c"))]
    for i, (x, z) in enumerate([(-.40, .275), (-.13, .275), (.56, .275)]): a.add("Bacheca", tornio([(0, 0), (.005, 0), (.004, .006), (.0065, .009), (.005, .011), (0, .0115)], (x, -.0150, z), "-y", 12), pun[i % 2])
    a.tutto(ao_dist=.04, viste=[dict(az=-18, el=4), dict(az=-20, el=6, su=(-.4, 0, .1), r=.35)])


def serranda():
    """Serranda tagliafuoco di PT2, con le stesse misure della scena: cassonetto, due guide, una lamella (4,38 x 0,149 m, da ripetere 22 volte) e il comando."""
    pulisci(); a = Asset("Serranda_PT2", 2048); m = mat_comuni(); zinc = Mat("zincato", "#a2a8aa", .85, .40, var=.10, scala_var=4, usura=(.1, "#7d8284", .9, .5), sporco=.5)
    gri = ral("cassonetto", "#5e6669", usura=(.15, "#8d9294", .8, .4))
    a.nodo("Cassonetto", (0, 0, 3.64))
    a.add("Cassonetto", spazza([(-.110, -.175), (.110, -.175), (.110, .175), (-.060, .175), (-.110, .125)], [(-2.25, 0, 3.64), (2.25, 0, 3.64)], su=(0, 0, 1)), gri, .45)
    for x in (-1.5, -.5, .5, 1.5): a.add("Cassonetto", box((.010, .004, .30), (x, -.111, 3.61), .001, 1), gri, .5)
    for x in (-2.0, -1.0, 0, 1.0, 2.0):
        for z in (3.50, 3.74): a.add("Cassonetto", cil(.007, .004, (x, -.110, z), "-y", 8, .001), m["acc"], .7)
    a.add("Cassonetto", box((.30, .002, .20), (1.75, -.1112, 3.62), .0005, 1), Mat("targa", "#f2ae00", 0, .45, var=.02, sporco=.3, decal=[dict(file="serranda_targa", pos=(1.75, 0, 3.62), dim=(.30, .20), ruvido=.45)]), 1.0)
    for s, n in ((-1, "Guida_Sinistra"), (1, "Guida_Destra")):
        a.nodo(n, (s * 2.22, 0, 0))
        for y in (-.055, .055): a.add(n, box((.070, .008, 3.46), (s * 2.225, y, 1.73), .002, 1), zinc, .45)
        a.add(n, box((.008, .118, 3.46), (s * 2.256, 0, 1.73), .002, 1), zinc, .45)
        for z in (.25, 1.0, 1.75, 2.5, 3.25): a.add(n, cil(.008, .005, (s * 2.225, -.058, z), "-y", 8, .001), m["acc"], .7)
        for k in range(6): a.add(n, box((.071, .0015, .12), (s * 2.225, -.0597, .10 + k * .24), 0), Mat("giallo", "#d9a400", 0, .5, sporco=.7), .5)
    a.nodo("Lamella", (0, 0, .11))
    pr = [(.000, -.0745), (-.012, -.066), (-.020, -.045), (-.022, 0), (-.020, .045), (-.012, .066), (0, .0745), (.007, .0745), (-.003, .062), (-.011, .043), (-.013, 0), (-.011, -.043), (-.003, -.062), (.007, -.0745)]
    a.add("Lamella", spazza(pr, [(-2.19, 0, .11), (2.19, 0, .11)], su=(0, 0, 1)), zinc, .45)
    a.nodo("Barra_Finale", (0, 0, .11)); a.add("Barra_Finale", box((4.38, .050, .070), (0, 0, .045), .004, 2), zinc, .45); a.add("Barra_Finale", box((4.36, .034, .014), (0, 0, .006), .004, 2), m["nero"], .35)
    ad = Mat("adesivo", "#ffffff", 0, .4, var=.01, sporco=.1); q = box((.20, .0016, .26), (2.41, -.060, 1.62), 0); a.add("Guida_Destra", q, ad, 3.0); etichetta_uv(a.nodi["Guida_Destra"]["pezzi"][-1], ad, "porta_chiusa", .20, .26)
    a.nodo("Comando", (2.40, -.09, 1.25)); a.add("Comando", box((.12, .065, .20), (2.40, -.09, 1.25), .008, 3), Mat("giallo_scatola", "#d9a400", 0, .45, sporco=.4))
    a.add("Comando", tornio([(.030, 0), (.030, .004), (.026, .006), (0, .006)], (2.40, -.1225, 1.25), "-y", 28), m["nero"])
    a.nodo("Tasto", (2.40, -.137, 1.25), "Comando"); a.add("Tasto", tornio([(0, 0), (.021, 0), (.021, .012), (.018, .015), (0, .0155)], (2.40, -.1275, 1.25), "-y", 28), ral("tasto", "#a3170f", ruvido=.35))
    a.tutto(ao_dist=.08, viste=[dict(az=-20, el=5), dict(az=-20, el=6, su=(2.2, 0, 1.2), r=.5)])


TUTTI = dict(elettromagnete=elettromagnete, sgancio=sgancio, planimetria=planimetria, telefono_fisso=telefono_fisso, presa_parete=presa_parete, sirena=sirena, pannello=pannello, luce=luce, uscita=uscita, appello=appello, bacheca=bacheca, serranda=serranda)
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
