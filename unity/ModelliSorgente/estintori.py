"""Estintori portatili: polvere 6 kg, CO2 5 kg, schiuma 6 l. Uso: python estintori.py [polvere|co2|schiuma]"""
import sys, math
from qz import *

TIPI = {
    "polvere": dict(R=.080, H=.385, cupola=.046, etichetta="et_polvere", manometro=True, z_et=.249),
    "schiuma": dict(R=.080, H=.420, cupola=.046, etichetta="et_schiuma", manometro=True, z_et=.262),
    "co2": dict(R=.070, H=.500, cupola=.062, etichetta="et_co2", manometro=False, z_et=.365),
}


def estintore(tipo):
    t = TIPI[tipo]; R, H, cup = t["R"], t["H"], t["cupola"]; co2 = tipo == "co2"
    pulisci(); a = Asset("Estintore_" + {"polvere": "Polvere", "co2": "CO2", "schiuma": "Schiuma"}[tipo], 2048)
    ROSSO = "#9b1810"
    et = dict(file=t["etichetta"], tipo="cil", r=R, dim=(.196, .2054) if not co2 else (.186, .195), pos=(0, 0, t["z_et"]), ruvido=.34)
    rosso = Mat("vernice", ROSSO, 0, .27, var=.05, usura=(.18, "#3a0d0a", 0, .55), sporco=.45, grana=.06, scala_grana=260, spigolo=.002, decal=[et])
    grigio = Mat("ogiva", "#77797a", 0, .32, var=.06, sporco=.45, grana=.06, scala_grana=260)
    nero = Mat("plastica", "#17181a", 0, .52, var=.1, usura=(.35, "#4a4b4d", 0, .7), sporco=.3, grana=.15, scala_grana=900)
    gomma = Mat("gomma", "#101011", 0, .68, var=.15, sporco=.5, col_sporco="#4a443c", grana=.2, scala_grana=700)
    ottone = Mat("ottone", "#b98f4a" if co2 else "#b9bcbf", 1, .27, var=.12, usura=(.3, "#e0d9c8", 1, .2), sporco=.6)
    acciaio = Mat("acciaio", "#b4b7ba", 1, .3, var=.08, sporco=.5)
    leva = Mat("leva", "#1a1b1d", 0, .38, var=.08, usura=(.5, "#8d8f91", 1, .35), sporco=.4, spigolo=.0012)
    giallo = Mat("sigillo", "#e0b010", 0, .45, sporco=.2)

    # --- corpo
    a.nodo("Corpo")
    zt = H + cup; rc = .0225
    base = [(0, .012), (R - .012, .012), (R - .004, .0145), (R, .022)]
    arco = [(rc + (R - rc) * math.cos(g), H + cup * math.sin(g)) for g in np.linspace(0, math.pi / 2, 10)][:-1] + [(rc, zt - .0005)]
    collo = [(rc, zt + .010), (rc - .003, zt + .012), (0, zt + .012)]
    n = 44
    if co2:
        a.add("Corpo", tornio(base + [(R, H - .03)], n=n, r_uv=R), rosso, 1.25)
        a.add("Corpo", tornio([(R, H - .03), *arco, *collo], n=n), grigio, .8)
    else:
        salda = [(R, H - .012), (R + .0012, H - .010), (R + .0012, H - .004), (R, H - .002)]
        a.add("Corpo", tornio(base + salda + arco + collo, n=n, r_uv=R), rosso, 1.25)
    a.add("Corpo", tornio([(R - .010, .0135), (R - .010, 0), (R - .001, 0), (R + .0022, .003), (R + .0022, .030), (R + .0002, .034), (R - .004, .034)], n=n), nero, .7)
    # fascetta con la molletta che tiene la lancia
    zf = .105 if not co2 else .20
    if not co2:
        a.add("Corpo", tornio([(R - .001, zf), (R + .0022, zf + .001), (R + .0022, zf + .017), (R - .001, zf + .018)], n=n), nero, .6)
        xL = -(R + .0185)
        c = [(xL + .0135 * math.cos(g), .0135 * math.sin(g), 0) for g in np.radians(np.linspace(130, -130, 11))]
        a.add("Corpo", spazza(rett(.003, .016), [(x, y, zf + .009) for x, y, _ in c], su=(0, 0, 1)), nero, .8)
        a.add("Corpo", box((.008, .012, .014), (-(R + .004), 0, zf + .009), .001, 1), nero)

    # --- valvola
    z = zt + .010
    a.add("Corpo", tornio([(0, 0), (.0205, 0), (.0215, .0015), (.0215, .0105), (.0205, .012), (0, .012)], (0, 0, z), n=6), ottone)
    a.add("Corpo", tornio([(.0165, .012), (.0165, .016), (.0145, .018), (.0145, .050), (.0125, .053), (0, .053)], (0, 0, z), n=20), ottone)
    zu = z + .031
    a.add("Corpo", cil(.0095, .030, (-.008, 0, zu), "-x", 16, .001), ottone)
    a.add("Corpo", tornio([(0, 0), (.0118, 0), (.0128, .001), (.0128, .010), (.0118, .011), (0, .011)], (-.031, 0, zu), "-x", 6), ottone)
    a.add("Corpo", cil(.0035, .012, (.004, 0, z + .050), n=12), acciaio)
    if t["manometro"]:
        a.add("Corpo", cil(.0055, .014, (0, -.012, zu), "-y", 12), ottone)
        man = Mat("manometro", "#c9cbcd", 1, .22, sporco=.3, decal=[dict(file="manometro", pos=(0, 0, zu), dim=(.0315, .0315), ruvido=.12)])
        a.add("Corpo", tornio([(0, 0), (.0165, 0), (.0180, .0015), (.0180, .0105), (.0172, .0118), (.0163, .0118), (.0160, .0100), (0, .0100)], (0, -.024, zu), "-y", 28), man, 2.6)
        a.nodo("Ago", (0, -.0342, zu), "Corpo")
        a.add("Ago", lastra([(-.0007, -.0035), (.0007, -.0035), (.0004, .0112), (-.0004, .0112)], .0005, (0, -.0342, zu)), nero)
        a.add("Ago", cil(.0018, .0009, (0, -.0341, zu), "-y", 10), nero)
    else:
        a.add("Corpo", cil(.0075, .016, (0, -.010, zu), "-y", 6, .0008), ottone)  # disco di sicurezza al posto del manometro
        a.add("Corpo", cil(.0045, .004, (0, -.026, zu), "-y", 12, .0008), acciaio)
    # guance e impugnatura fissa
    zi = z + .044
    for s in (-1, 1):
        a.add("Corpo", lastra([(-.020, zi - .008), (.022, zi - .008), (.034, zi + .001), (.034, zi + .010), (.016, zi + .022), (-.014, zi + .027), (-.021, zi + .020)], .0022, (0, s * .0148 + .0011, 0), r=.0006), leva)
    sag = [(-.016, 0, zi), (.026, 0, zi + .001), (.050, 0, zi - .002), (.080, 0, zi - .010), (.104, 0, zi - .019), (.116, 0, zi - .027)]
    a.add("Corpo", canale(curva(sag, 12), .0270, .011, .0018, scala=[1] * 3 + [.95, .92, .9, .88, .86, .84, .82, .78, .72, .62]), leva)

    # --- leva mobile, perno in alto a sinistra
    pl = (-.011, 0, zi + .017)
    a.nodo("Leva", pl)
    sul = [(-.018, 0, zi + .019), (.010, 0, zi + .022), (.040, 0, zi + .034), (.075, 0, zi + .046), (.108, 0, zi + .050), (.124, 0, zi + .047)]
    a.add("Leva", canale(curva(sul, 12), .0250, .012, .0018, scala=[1] * 4 + [.98, .95, .92, .9, .88, .86, .84, .8, .7]), leva, 1.1)
    a.add("Leva", cil(.0032, .0355, (pl[0], .01775, pl[2]), "-y", 12, .0006), acciaio)

    # --- spina di sicurezza con anello e sigillo
    sp = (.024, 0, zi + .0145)
    a.nodo("Spina", (sp[0], -.016, sp[2]))
    a.add("Spina", cil(.0021, .046, (sp[0], .024, sp[2]), "-y", 10, .0006), acciaio, 1.3)
    ay = -.0215 - .0135
    a.add("Spina", tubo([(sp[0], ay + .0135 * math.cos(g), sp[2] - .002 + .0135 * math.sin(g)) for g in np.linspace(0, 2 * math.pi, 14, endpoint=False)], .0014, 8, 28, chiuso=True), acciaio, 1.3)
    a.nodo("Sigillo", (sp[0], .020, sp[2]))
    a.add("Sigillo", tubo([(sp[0], .0225, sp[2]), (sp[0] + .004, .024, sp[2] - .012), (sp[0] + .002, .018, sp[2] - .030), (sp[0] - .002, .0175, sp[2] - .012)], .0007, 6, 16, chiuso=True), giallo)
    a.add("Sigillo", box((.011, .0022, .015), (sp[0] + .002, .0185, sp[2] - .034), .0008, 1), giallo)

    # --- tubo e lancia (o cono)
    a.nodo("Tubo", (-.042, 0, zu))
    a.punto("AttaccoTubo", (-.042, 0, zu), (-1, 0, 0), "Corpo")
    ghiera = lambda p, asse, r, h: tornio([(r * .8, 0), (r, .001), (r, h * .3), (r * .92, h * .36), (r * .92, h * .55), (r, h * .62), (r, h - .001), (r * .8, h)], p, asse, 16)
    if not co2:
        lz, lun = (.262, .150) if tipo == "polvere" else (.300, .200)
        pts = [(-.042, 0, zu), (-.062, 0, zu + .001), (-.098, 0, zu - .016), (-.122, 0, zu - .062), (-.126, 0, (zu + lz) / 2 + .01), (xL - .010, 0, lz + .045), (xL, 0, lz)]
        a.add("Tubo", tubo(pts, .0082, 12, 26), gomma, .8)
        a.add("Tubo", ghiera((-.041, 0, zu), "-x", .0108, .024), acciaio)
        a.nodo("Lancia", (xL, 0, lz))
        a.add("Lancia", ghiera((xL, 0, lz + .012), "-z", .0108, .024), acciaio)
        if tipo == "polvere":
            pr = [(0, 0), (.0098, 0), (.0098, .010), (.0088, .012), (.0088, .092), (.0104, .096), (.0104, .100), (.0092, .104), (.0112, lun - .012), (.0112, lun - .001), (.0102, lun), (.0078, lun), (.0070, lun - .02), (0, lun - .02)]
            a.add("Lancia", tornio(pr, (xL, 0, lz - .010), "-z", 18), nero)
        else:
            pr = [(0, 0), (.0100, 0), (.0100, .030), (.0085, .034), (.0085, .046), (.0128, .054), (.0128, lun - .004), (.0135, lun - .003), (.0135, lun), (.0112, lun), (.0105, lun - .06), (0, lun - .06)]
            a.add("Lancia", tornio(pr, (xL, 0, lz - .010), "-z", 18), nero)
            for k in range(6):  # prese d'aria della lancia schiuma
                g = k * math.pi / 3; a.add("Lancia", box((.0035, .0035, .009), (xL + .0100 * math.cos(g), .0100 * math.sin(g), lz - .010 - .047), .0005, 1), acciaio, .5)
        fine = lz - .010 - lun; a.punto("Ugello", (xL, 0, fine), (0, 0, -1), "Lancia"); a.punto("PresaLancia", (xL, 0, lz - .05), (0, 0, -1), "Lancia")
    else:
        xL = -(R + .049); lz = .435
        pts = [(-.042, 0, zu), (-.066, 0, zu + .002), (-.104, 0, zu - .014), (xL - .008, 0, zu - .062), (xL - .003, 0, lz + .045), (xL, 0, lz)]
        a.add("Tubo", tubo(pts, .0092, 12, 24), gomma, .8)
        a.add("Tubo", ghiera((-.041, 0, zu), "-x", .0118, .026), acciaio)
        a.nodo("Lancia", (xL, 0, lz))
        a.add("Lancia", ghiera((xL, 0, lz + .014), "-z", .0118, .026), acciaio)
        imp = [(0, 0), (.0125, 0), (.0150, .003), (.0150, .012), (.0135, .016), (.0150, .022), (.0150, .030), (.0135, .034), (.0150, .040), (.0150, .048), (.0135, .052), (.0150, .058), (.0150, .068), (.0170, .072), (.0170, .078)]
        cono = [(.0170, .078), (.0185, .080), (.0190, .100), (.0400, .262), (.0425, .266), (.0425, .274), (.0405, .275), (.0390, .272), (.0165, .100), (0, .100)]
        a.add("Lancia", tornio(imp, (xL, 0, lz - .010), "-z", 24), gomma)
        a.add("Lancia", tornio(cono, (xL, 0, lz - .010), "-z", 30), nero, .8)
        zc = .245  # staffa che regge il cono
        a.add("Corpo", tornio([(R - .001, zc), (R + .002, zc + .001), (R + .002, zc + .015), (R - .001, zc + .016)], n=n), nero, .5)
        rr = .0335
        a.add("Corpo", spazza(rett(.003, .014), [(xL + rr * math.cos(g), rr * math.sin(g), zc + .008) for g in np.radians(np.linspace(140, -140, 15))], su=(0, 0, 1)), nero, .6)
        a.add("Corpo", box((.022, .012, .012), (-(R + .009), 0, zc + .008), .001, 1), nero, .6)
        a.punto("Ugello", (xL, 0, lz - .285), (0, 0, -1), "Lancia"); a.punto("PresaLancia", (xL, 0, lz - .045), (0, 0, -1), "Lancia")
    a.punto("Presa", (.062, 0, zi + .004), (-1, 0, 0), "Corpo")
    a.punto("Aggancio", (0, R, H - .04), None, "Corpo")
    a.tutto(lontano=.22, ao_dist=.12, viste=[
        dict(az=0, el=6), dict(az=-38, el=14), dict(az=22, el=22, su=(0, 0, zi - .01), r=.105, mm=75),
        dict(az=0, el=2, su=(0, -R, t["z_et"]), r=.15, mm=75)])


for q in sys.argv[1:] or TIPI: estintore(q)
