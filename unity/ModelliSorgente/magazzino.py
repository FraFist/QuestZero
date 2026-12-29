"""Mezzi e arredi che riempiono il magazzino. Uso: python magazzino.py [nome ...]"""
import sys, math, random
import qz
from qz import *
from imballaggi import mat_comuni, scatola, etichetta_uv
from ambiente import ral, pallet_pezzi

T, Ro = Matrix.Translation, Matrix.Rotation


def adesivo(a, nodo, file, w, h, pos, giro=0, inclina=0, peso=2.0, ruvido=.4):
    """Etichetta piana che guarda -Y, poi girata attorno a X (inclina) e a Z (giro)."""
    m = Mat("ad_%s_%d" % (file, len(a.nodi[nodo]["pezzi"])), "#ffffff", 0, ruvido, var=.01, sporco=.12)
    q = box((w, .0012, h), (0, 0, 0), 0); etichetta_uv(q, m, file, w, h)
    q.data.transform(T(pos) @ Ro(math.radians(giro), 4, "Z") @ Ro(math.radians(inclina), 4, "X")); a.add(nodo, q, m, peso)


def ruota(a, nodo, x, y, z, r, larg, gomma, mozzo, peso=.7):
    if qz.LEGGERO:
        a.add(nodo, tornio([(0, 0), (r - .006, 0), (r, .006), (r, larg - .006), (r - .006, larg), (0, larg)], (x - larg / 2, y, z), "x", 28), gomma, peso)
        a.add(nodo, cil(r * .5, larg + .006, (x - larg / 2 - .003, y, z), "x", 20), mozzo, peso); return
    a.add(nodo, tornio([(r * .55, .012), (r * .55, 0), (r - .010, 0), (r - .003, .003), (r, .010), (r, larg - .010), (r - .003, larg - .003), (r - .010, larg), (r * .55, larg), (r * .55, larg - .012)], (x - larg / 2, y, z), "x", 24), gomma, peso)
    a.add(nodo, tornio([(0, 0), (r * .22, 0), (r * .25, .004), (r * .55, .007), (r * .55, larg - .007), (r * .25, larg - .004), (r * .22, larg), (0, larg)], (x - larg / 2 - .002, y, z), "x", 18), mozzo, peso)


def forca(x, y0, y1, z, larg, su, m, a, nodo, tallo=.040, punta=.012):
    """Forca a L: tallo verticale alto `su` in y0 e lama che si assottiglia fino a y1."""
    s = [(y0, z), (y1 - .02, z), (y1, z + .004), (y1, z + punta), (y0 + .35, z + tallo), (y0 + .065, z + tallo), (y0 + .042, z + tallo + .016), (y0 + .038, z + su), (y0, z + su)]
    a.add(nodo, lastra(s, larg, (x - larg / 2, 0, 0), "x", r=.004, seg=2), m, .7)


def testa_timone(a, nodo, c, m, giallo, rosso, incl):
    """Testa di comando: corpo, due impugnature ad anello, farfalle, pulsante di sicurezza."""
    M = T(c) @ Ro(math.radians(incl), 4, "X"); pz = lambda o, mt, p=1.0: a.add(nodo, trasforma(o, M), mt, p)
    pz(lastra(rett(.105, .150, .022, 5), .062, (0, .031, 0), r=.010, seg=3), giallo)
    pz(lastra(rett(.080, .070, .014, 4), .010, (0, -.028, .018), r=.003, seg=2), m["nero"])
    for s in (-1, 1):
        anello = [(s * .045, 0, .052), (s * .105, 0, .062), (s * .158, 0, .040), (s * .166, 0, -.006), (s * .140, 0, -.044), (s * .090, 0, -.052), (s * .045, 0, -.046)]
        d, a.decima = getattr(a, 'decima', 0), 0      # l'impugnatura si vede da vicino: resta tonda anche nella versione leggera
        pz(tubo(anello, .0145, 12, 14 if qz.LEGGERO else 22), m["nero"], .9); a.decima = d
        pz(cil(.021, .016, (s * .054, 0, .060), (s, 0, .16), 18, .003), giallo)      # farfalla di marcia
        pz(box((.030, .016, .012), (s * .070, -.018, .066), .004, 2), m["nero"])
    pz(lastra(rett(.070, .034, .012, 4), .016, (0, .008, .094), r=.005, seg=2), rosso)   # pulsante che inverte la marcia se tocca chi guida
    for i, x in enumerate((-.022, 0, .022)): pz(cil(.0065, .006, (x, -.037, .036), "-y", 14, .0015), (m["acc"], rosso, m["acc"])[i])


def stoccatore(leggero=False):
    """Carrello elevatore elettrico con timone: sta nello stallo di ricarica (0,84 x 1,75 m). Timone verso il fronte, forche verso il retro.
    Montante_Interno e Forche salgono lungo l'asse verticale."""
    pulisci(); a = Asset("Carrello_Elevatore" + ("_Leggero" if leggero else ""), 1024 if leggero else 2048); qz.LEGGERO = leggero; a.decima = .39 if leggero else 0; m = mat_comuni()
    gial = ral("carrozzeria", "#d99b14", ruvido=.32, usura=(.22, "#3c3a35", 0, .6), sporco=.45); scu = ral("telaio", "#26282b", ruvido=.5, usura=(.4, "#80858a", 1, .4), sporco=.55)
    ferro = Mat("forche", "#33363a", .8, .42, var=.15, scala_var=14, usura=(.7, "#b5b8ba", 1, .28), sporco=.5, grana=.15); gom = Mat("gomma", "#1c1d1f", 0, .8, var=.08, sporco=.7, grana=.2, scala_grana=500)
    poli = Mat("ruotino", "#b06a22", 0, .45, var=.1, sporco=.6); ros = ral("rosso", "#b01712", ruvido=.3); cro = Mat("cromo", "#d2d5d7", 1, .12, var=.03, sporco=.15); plast = Mat("plastica", "#303235", 0, .55, var=.05, sporco=.4, grana=.2, scala_grana=700)
    a.nodo("Corpo")
    # base in lamiera e gonna
    pianta = [(-.40, -.02), (-.40, -.62), (-.375, -.72), (-.30, -.785), (-.20, -.805), (.20, -.805), (.30, -.785), (.375, -.72), (.40, -.62), (.40, -.02)]
    a.add("Corpo", lastra([(x, y) for x, y in pianta], .17, (0, 0, .055), "z", r=.012, seg=3), scu, .7)
    # cofano: profilo laterale smussato
    prof = [(-.03, .225), (-.755, .225), (-.770, .30), (-.755, .52), (-.715, .72), (-.665, .800), (-.60, .826), (-.03, .826)]
    d, a.decima = a.decima, 0; a.add("Corpo", lastra(prof, .72, (-.36, 0, 0), "x", r=.035, seg=3 if leggero else 4), gial, 1.0); a.decima = d
    a.add("Corpo", box((.60, .012, .012), (0, -.758, .53), .003, 1), scu)                       # fuga del cofano
    for s in (-1, 1):                                                                          # feritoie laterali
        for i in range(3 if leggero else 6): a.add("Corpo", box((.006, .20, .010), (s * .3602, -.30, .34 + i * .030), .002, 1, None), scu, .8)
        a.add("Corpo", box((.008, .60, .030), (s * .360, -.36, .245), .003, 1), scu, .6)
    # plancia
    a.add("Corpo", lastra([(-.63, .822), (-.12, .822), (-.12, .880), (-.20, .892), (-.60, .846)], .50, (-.25, 0, 0), "x", r=.012, seg=3), plast, .9)
    a.add("Corpo", cil(.024, .012, (.17, -.30, .876), (0, -.11, 1), 24, .002), gial); a.nodo("Emergenza", (.17, -.30, .890), "Corpo")
    a.add("Emergenza", tornio([(0, 0), (.012, 0), (.012, .016), (.026, .018), (.028, .024), (.026, .033), (.016, .040), (0, .042)], (.17, -.30, .886), (0, -.11, 1), 26), ros)
    a.add("Corpo", cil(.013, .008, (.08, -.30, .878), (0, -.11, 1), 20, .002), m["acc"]); a.add("Corpo", box((.004, .020, .026), (.08, -.301, .897), .002, 1), m["nero"])
    a.add("Corpo", box((.150, .090, .006), (-.10, -.32, .8785), .003, 1, ("X", 6.3)), m["nero"]); adesivo(a, "Corpo", "carica_display", .13, .078, (-.10, -.321, .8825), inclina=-83.7, peso=2.2, ruvido=.35 if leggero else .12)
    adesivo(a, "Corpo", "mezzo_n", .15, .084, (.20, -.7665, .37), inclina=5.5 - 4, peso=1.8); adesivo(a, "Corpo", "mezzo_portata", .20, .14, (-.18, -.7655, .385), inclina=2, peso=2.2)
    # ruota motrice sotto il timone, ruotini laterali
    ruota(a, "Corpo", 0, -.60, .115, .115, .075, gom, scu)
    for s in (-1, 1): ruota(a, "Corpo", s * .30, -.60, .062, .062, .045, poli, scu); a.add("Corpo", box((.075, .10, .02), (s * .30, -.60, .125), .003, 1), scu, .5)
    # razze e rulli
    for s in (-1, 1):
        x = s * .355
        a.add("Corpo", lastra([(-.02, .055), (.66, .055), (.67, .062), (.67, .112), (.60, .135), (-.02, .150)], .095, (x - .0475, 0, 0), "x", r=.006, seg=2), scu, .6)
        for q in (-1, 1): a.add("Corpo", lastra([(.60, .045), (.85, .045), (.868, .065), (.868, .095), (.84, .120), (.60, .120)], .010, (x + q * .0425 - .005, 0, 0), "x", r=.002, seg=1), scu, .6)
        for y in (.71, .81): ruota(a, "Corpo", x, y, .042, .042, .070, poli, m["acc"], .8)
        a.add("Corpo", box((.11, .06, .16), (x - s * .01, .0, .18), .008, 2), scu, .5)
    # montante esterno: due profili a C
    C = lambda s, w, d, t: [(0, 0), (s * w, 0), (s * w, t), (s * t, t), (s * t, d - t), (s * w, d - t), (s * w, d), (0, d)][::s]
    def binario(nodo, s, x, y, z0, z1, w=.045, d=.105, t=.011): a.add(nodo, lastra([(p, q) for p, q in C(s, w, d, t)], z1 - z0, (x, y, z0), "z", r=.0015, seg=1), scu if nodo == "Corpo" else ferro, .6)
    for s in (-1, 1): binario("Corpo", -s, s * .305, .0, .055, 1.78)
    for z, h in ((1.735, .09), (.17, .13), (.95, .06)): a.add("Corpo", box((.61, .022, h), (0, -.012, z), .004, 1), scu, .6)
    a.nodo("Montante_Interno", (0, .05, .10), scosta=(0, 0, 3.2))
    for s in (-1, 1): binario("Montante_Interno", -s, s * .252, .008, .10, 1.755, .040, .090, .010)
    for z, h in ((1.72, .07), (.14, .08)): a.add("Montante_Interno", box((.504, .018, h), (0, .024, z), .003, 1), ferro, .6)
    for s in (-1, 1):   # cilindri, catene e rinvii
        a.add("Corpo", cil(.026, .98, (s * .155, -.040, .16), "z", 18, .003), scu, .6); a.add("Corpo", cil(.030, .035, (s * .155, -.040, 1.13), "z", 18, .003), m["acc"]); a.add("Montante_Interno", cil(.0155, .53, (s * .155, -.040, 1.16), "z", 16), cro, .8)
        a.add("Montante_Interno", tornio([(.012, 0), (.032, 0), (.032, .003), (.026, .006), (.026, .014), (.032, .017), (.032, .020), (.012, .020)], (s * .10 - .010, .062, 1.66), "x", 20), m["acc"], .7)
        a.add("Montante_Interno", box((.014, .006, 1.25), (s * .10, .092, 1.035), 0), Mat("catena%d" % s, "#4c4a45", .8, .45, var=.3, scala_var=120, sporco=.6, grana=.8, scala_grana=260), .8)
    # rete di protezione fra i montanti, lato guida
    for i in range(3 if leggero else 9): a.add("Corpo", cil(.0025, .76, (-.24 + i * (.24 if leggero else .06), -.024, .96), "z", 6), m["nero"], .5)
    for z in np.linspace(1.02, 1.68, 3 if leggero else 8): a.add("Corpo", tubo([(-.27, -.028, z), (.27, -.028, z)], .0025, 6, liscio=False), m["nero"], .5)
    tubo_h = Mat("tubo_olio", "#141416", 0, .5, sporco=.3); a.add("Corpo", tubo([(.09, -.06, .80), (.10, -.085, 1.0), (.105, -.075, 1.35), (.10, -.045, 1.60), (.06, -.020, 1.68)], .008, 10, 20), tubo_h, .6)
    a.add("Corpo", cil(.030, .028, (-.255, -.03, 1.78), "z", 18, .003), m["nero"]); a.nodo("Lampeggiante", (-.255, -.03, 1.808), "Corpo"); a.add("Lampeggiante", tornio([(0, 0), (.028, 0), (.028, .035), (.022, .050), (0, .055)], (-.255, -.03, 1.808), "z", 20), Mat("ambra", "#e07a10", 0, .12, var=.03, sporco=.05))
    adesivo(a, "Corpo", "mezzo_avviso", .24, .08, (0, -.0245, .95), peso=2.0)
    # piastra portaforche, spalliera e forche
    a.nodo("Forche", (0, .16, .05), scosta=(0, 2.2, 0))
    for z in (.14, .40): a.add("Forche", box((.54, .030, .075), (0, .122, z), .004, 1), ferro, .6)
    for s in (-1, 1):
        a.add("Forche", box((.030, .070, .36), (s * .185, .088, .27), .004, 1), ferro, .6)
        for z in (.13, .41): a.add("Forche", cil(.036, .026, (s * .213 - .013, .055, z), "x", 18, .002), m["acc"], .6)
        forca(s * .185, .137, .845, .040, .110, .40, ferro, a, "Forche")
    cornice = [(-.27, .137, .42), (-.27, .137, .97), (.27, .137, .97), (.27, .137, .42)]
    a.add("Forche", spazza(rett(.024, .024), cornice, su=(0, 1, 0)), scu, .6)
    for x in np.linspace(-.18, .18, 3 if leggero else 5): a.add("Forche", box((.012, .010, .55), (x, .137, .70), 0), scu, .5)
    # timone
    a.nodo("Timone", (0, -.62, .30), "Corpo", scosta=(0, -1.4, 0))
    a.add("Timone", tubo([(0, -.735, .34), (0, -.80, .52), (0, -.835, .78), (0, -.825, 1.02), (0, -.80, 1.12)], .021, 16, 18), scu, .8); a.add("Timone", box((.10, .11, .075), (0, -.735, .335), .014, 3), scu, .8)
    testa_timone(a, "Timone", (0, -.785, 1.185), m, gial, ros, -14)
    a.punto("Presa_Ricarica", (-.36, -.20, .62), (-1, 0, 0), "Corpo"); a.punto("Fuoco", (0, -.40, .84), (0, 0, 1), "Corpo")
    a.add("Corpo", box((.020, .085, .065), (-.366, -.20, .62), .005, 2), m["nero"]); a.add("Corpo", box((.006, .055, .040), (-.377, -.20, .62), .002, 1), ros)
    a.tutto(lontano=None if leggero else .35, ao_dist=.18, viste=[dict(az=-32, el=14), dict(az=148, el=16), dict(az=-18, el=26, su=(0, -.55, 1.0), r=.42)])


def caricatore():
    """Caricabatterie a muro/colonna per i carrelli, con cavo e spina appesa. Origine a terra, guarda -Y."""
    pulisci(); a = Asset("Colonnina_Ricarica", 1024); m = mat_comuni(); gri = ral("armadio", "#8d9396", ruvido=.45, sporco=.4); scu = ral("scuro", "#2a2c2f", ruvido=.5); aran = ral("anderson", "#8c1712", ruvido=.4)
    a.nodo("Colonna"); a.add("Colonna", box((.40, .24, .06), (0, 0, .03), .006, 2), scu, .6); a.add("Colonna", box((.34, .19, 1.10), (0, 0, .61), .012, 3), gri, .8)
    a.add("Colonna", box((.36, .21, .035), (0, 0, 1.175), .010, 3), scu, .7)
    for i in range(8): a.add("Colonna", box((.22, .006, .008), (0, -.0955, .22 + i * .022), .002, 1), scu, .7)
    a.add("Colonna", lastra(rett(.18, .125, .010, 4), .006, (0, -.0945, .985), r=.002, seg=1), scu); adesivo(a, "Colonna", "carica_display", .144, .090, (0, -.1012, .985), peso=2.0, ruvido=.12)
    adesivo(a, "Colonna", "carica_targa", .24, .138, (0, -.0957, .78), peso=1.8)
    a.nodo("Spia", (.125, -.098, 1.10), "Colonna", extra="QZ_Spia_Verde"); a.add("Spia", cil(.007, .006, (.125, -.0955, 1.10), "-y", 16, .001))
    a.add("Colonna", tornio([(.0, 0), (.022, 0), (.022, .012), (.012, .014), (.012, .030), (0, .030)], (-.10, -.0945, .60), "-y", 20), m["nero"])   # sezionatore
    a.add("Colonna", box((.012, .012, .044), (-.10, -.130, .60), .004, 2), aran)
    for s in (-1, 1): a.add("Colonna", tubo([(.09 + s * .05, -.095, .635), (.09 + s * .05, -.150, .635), (.09 + s * .05, -.165, .665)], .006, 8, 10), m["acc"], .7)
    cav = Mat("cavo", "#17181a", 0, .55, sporco=.4)
    for k, r in enumerate((.115, .125, .118)):
        a.add("Colonna", tubo([(.09 + r * math.sin(t), -.118 - k * .016, .535 + r * 1.15 * math.cos(t)) for t in np.linspace(0, 2 * math.pi, 25)][:-1], .0085, 10, 40, chiuso=True), cav, .5)
    a.add("Colonna", tubo([(.02, -.09, .30), (.02, -.14, .30), (.0, -.155, .42), (-.02, -.150, .50)], .0085, 10, 16), cav, .5)
    a.add("Colonna", box((.050, .034, .075), (-.02, -.150, .535), .005, 2), aran); a.add("Colonna", box((.030, .022, .02), (-.02, -.150, .582), .002, 1), m["nero"])
    a.punto("Spina", (-.02, -.150, .59), (0, 0, 1), "Colonna"); a.tutto(ao_dist=.10, viste=[dict(az=-26, el=10), dict(az=-14, el=10, su=(0, -.05, .80), r=.38)])


def transpallet():
    """Transpallet manuale, forche 1150 x 540. Timone verso il fronte. Origine a terra, al centro delle ruote sterzanti."""
    pulisci(); a = Asset("Transpallet", 1024); m = mat_comuni()
    gial = ral("vernice", "#d99b14", ruvido=.36, usura=(.45, "#7d8184", 1, .4), sporco=.5); gom = Mat("ruota", "#23252a", 0, .6, var=.08, sporco=.6); poli = Mat("rullo", "#a9621f", 0, .45, var=.1, sporco=.6); cro = Mat("cromo", "#d2d5d7", 1, .14, var=.03, sporco=.2); ros = ral("rosso", "#a8160f")
    a.nodo("Telaio")
    for s in (-1, 1):
        x = s * .19   # forca in lamiera piegata, aperta sotto, con la punta che scende
        a.add("Telaio", spazza([(-.08, 0), (-.08, -.050), (-.074, -.050), (-.074, -.006), (.074, -.006), (.074, -.050), (.08, -.050), (.08, 0)][::-1], [(x, .14, .085), (x, 1.17, .085), (x, 1.245, .080), (x, 1.29, .066)], su=(0, 0, 1), scala=[1, 1, .93, .72]), gial, .8)
        for y in (1.035, 1.115): ruota(a, "Telaio", x, y, .038, .038, .075, poli, m["acc"], .8)
        for q in (-1, 1): a.add("Telaio", lastra([(1.00, .028), (1.15, .028), (1.15, .050), (1.00, .050)], .006, (x + q * .046 - .003, 0, 0), "x", r=.001), m["nero"], .5)
        a.add("Telaio", tubo([(x, .20, .045), (x, 1.0, .040)], .010, 8, liscio=False), m["nero"], .5)
    a.add("Telaio", lastra([(-.27, .035), (.27, .035), (.27, .10), (.17, .155), (.10, .34), (.075, .37), (-.075, .37), (-.10, .34), (-.17, .155), (-.27, .10)], .012, (0, .150, 0), r=.003, seg=2), gial, .8)
    for s in (-1, 1): a.add("Telaio", lastra([(.02, .12), (.145, .06), (.145, .34), (.10, .36)], .010, (s * .085 - .005, 0, 0), "x", r=.002), gial, .7)
    a.add("Telaio", box((.17, .10, .012), (0, .10, .365), .003, 1), gial, .7); adesivo(a, "Telaio", "trans_portata", .15, .04, (0, .1512, .250), giro=180, peso=2.4)
    a.nodo("Sterzo", (0, 0, .10), "Telaio")   # gira attorno alla verticale insieme al timone
    for s in (-1, 1): ruota(a, "Sterzo", s * .048, 0, .10, .10, .050, gom, m["acc"])
    a.add("Sterzo", cil(.012, .17, (-.085, 0, .10), "x", 12), m["acc"], .6); a.add("Sterzo", box((.030, .075, .16), (0, 0, .16), .006, 2), ros, .7); a.add("Sterzo", cil(.042, .13, (0, .012, .215), "z", 24, .005), ros, .8); a.add("Sterzo", cil(.018, .05, (0, .012, .335), "z", 18), cro, .8)
    a.add("Sterzo", cil(.026, .010, (0, .012, .372), "z", 20, .002), m["acc"]); a.add("Sterzo", cil(.016, .12, (.0, -.055, .19), (0, -.25, 1), 16, .003), ros, .7)
    a.nodo("Timone", (0, -.060, .20), "Sterzo")   # si inclina attorno all'asse X
    a.add("Timone", cil(.013, .13, (-.065, -.060, .20), "x", 12), m["acc"], .6)
    for s in (-1, 1): a.add("Timone", box((.010, .040, .085), (s * .050, -.068, .225), .004, 2), gial, .7)
    a.add("Timone", box((.11, .036, .030), (0, -.075, .262), .006, 2), gial, .7); a.add("Timone", tubo([(0, -.076, .262), (0, -.165, .72), (0, -.215, .98)], .0185, 16, liscio=False), gial, .8)
    M = T((0, -.215, .98)) @ Ro(math.radians(11), 4, "X"); f = lambda p: tuple(M @ Vector(p))
    a.add("Timone", tubo([f(p) for p in ((-.02, 0, 0), (-.105, 0, .055), (-.150, 0, .130), (-.135, 0, .205), (-.07, 0, .232), (0, 0, .235), (.07, 0, .232), (.135, 0, .205), (.150, 0, .130), (.105, 0, .055), (.02, 0, 0))], .0155, 14, 44), m["nero"], .9)
    a.add("Timone", trasforma(lastra([(-.030, -.02), (.030, -.02), (.024, .15), (-.024, .15)], .030, (0, .015, 0), r=.006, seg=2), M), m["nero"], .9)
    a.nodo("Leva", f((.0, -.012, .135)), "Timone"); a.add("Leva", tubo([f(p) for p in ((0, -.004, .140), (.030, -.016, .165), (.075, -.018, .172), (.100, -.016, .168))], .0055, 10, 12), m["acc"], .8); a.add("Leva", cil(.010, .034, f((.088, -.017, .170)), tuple(M.to_3x3() @ Vector((1, 0, -.12))), 12, .003), ros)
    a.punto("Impugnatura", f((0, 0, .235)), (0, 0, 1), "Timone"); a.tutto(lontano=.4, ao_dist=.10, viste=[dict(az=-35, el=20), dict(az=-20, el=14, su=(0, -.05, .30), r=.42), dict(az=150, el=22)])


def pila():
    """Otto pallet vuoti impilati, non perfettamente allineati."""
    pulisci(); a = Asset("Pallet_Vuoti_Pila", 2048); R = random.Random(5); a.nodo("Pila")
    for i in range(8):
        n = len(a.nodi["Pila"]["pezzi"]); pallet_pezzi(a, "Pila", 0, 0, peso=.55)
        M = T((R.uniform(-.012, .012), R.uniform(-.012, .012), i * .1445)) @ Ro(math.radians(R.uniform(-1.3, 1.3) + 180 * (i % 2)), 4, "Z")
        for o in a.nodi["Pila"]["pezzi"][n:]: o.data.transform(M)
    a.tutto(lontano=.3, ao_dist=.12, viste=[dict(az=-30, el=16)])


def testata():
    """Protezione della testa dello scaffale: due piantane imbullonate e due traverse. Larga 1,20 m. Origine a terra."""
    pulisci(); a = Asset("Protezione_Testata", 1024); gial = ral("giallo", "#d9a212", usura=(.5, "#5d5a50", .6, .5), sporco=.55); zinc = Mat("zinco", "#9aa0a2", .9, .42, var=.12, sporco=.4); a.nodo("Protezione")
    for s in (-1, 1):
        a.add("Protezione", box((.18, .18, .010), (s * .52, 0, .005), .002, 1), gial, .8); a.add("Protezione", box((.10, .10, .44), (s * .52, 0, .230), .008, 3), gial, .8); a.add("Protezione", box((.092, .092, .006), (s * .52, 0, .453), .002, 1), gial, .8)
        for x in (-.068, .068):
            for y in (-.068, .068): a.add("Protezione", cil(.010, .010, (s * .52 + x, y, .009), "z", 6, .001), zinc, .8); a.add("Protezione", cil(.006, .012, (s * .52 + x, y, .017), "z", 10, .001), zinc, .6)
    for z in (.155, .335):
        a.add("Protezione", spazza([(-.055, 0), (.055, 0), (.060, .006), (.060, .032), (.054, .032), (.054, .006), (-.054, .006), (-.054, .032), (-.060, .032), (-.060, .006)], [(-.60, -.052, z), (.60, -.052, z)], su=(0, -1, 0)), gial, .8)
        adesivo(a, "Protezione", "strisce", 1.08, .09, (0, -.0592, z), peso=1.0)
    a.tutto(ao_dist=.10, viste=[dict(az=-28, el=20)])


def avvolto(k=0):
    """Pallet avvolto nel film estensibile: nero o chiaro. Le pieghe sono in rilievo."""
    pulisci(); a = Asset("Pallet_Film_" + ("Nero", "Chiaro")[k], 1024); a.nodo("Pallet"); pallet_pezzi(a, "Pallet", 0, 0); H = (1.22, 1.02)[k]; R = random.Random(k + 1)
    film = Mat("film", ("#101114", "#a9a596")[k], 0, (.20, .24)[k], var=(.10, .16)[k], scala_var=5, sporco=.25, grana=.10, scala_grana=30)
    n, nz = 84, 32; per = rett(1.17, .77, .045, 6); L = [0]
    for i in range(len(per)): L.append(L[-1] + math.dist(per[i], per[(i + 1) % len(per)]))
    def su(t):
        t = t % L[-1]; i = max(j for j in range(len(per)) if L[j] <= t); q = (t - L[i]) / max(L[i + 1] - L[i], 1e-9); A, B = per[i], per[(i + 1) % len(per)]; return A[0] + (B[0] - A[0]) * q, A[1] + (B[1] - A[1]) * q
    pieghe = [(R.uniform(0, L[-1]), R.uniform(.1, H), R.uniform(.15, .5), R.uniform(-.35, .35), R.uniform(.0025, .006)) for _ in range(46)]
    livelli = (.30, .61, .92) if k == 0 else (.34, .68)
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UV"); G = []
    for j in range(nz + 1):
        z = H * j / nz; riga = []
        for i in range(n):
            t = L[-1] * i / n; x, y = su(t); nx, ny = x / .585, y / .385; f = max(abs(nx), abs(ny)); lato = abs(nx) > abs(ny); d = 0
            d -= sum(.010 * math.exp(-((z - q) / .014) ** 2) for q in livelli)                  # il film rientra fra uno strato e l'altro
            u = x if not lato else y; d -= .009 * math.exp(-((u - (0 if not lato else .02)) / .016) ** 2)
            for pt, pz, pl, pi_, pa in pieghe:
                dt = (t - pt + L[-1] / 2) % L[-1] - L[-1] / 2
                if abs(dt) < pl: d += pa * math.exp(-((z - pz - pi_ * dt) / .007) ** 2) * (1 - (dt / pl) ** 2)
            d += .0022 * math.sin(z * 48 + math.sin(t * 2.1) * 1.2); k_ = 1 - .05 * (z / H) ** 8
            riga.append(bm.verts.new((x * k_ + (d if lato else 0) * (1 if x > 0 else -1), y * k_ + (0 if lato else d) * (1 if y > 0 else -1), .120 + z)))
        G.append(riga)
    def faccia(vs, us):
        f = bm.faces.new(vs)
        for l, q in zip(f.loops, us): l[uv].uv = q
    for j in range(nz):
        for i in range(n):
            q = (i + 1) % n; s0, s1 = L[-1] * i / n, L[-1] * (i + 1) / n; z0, z1 = H * j / nz, H * (j + 1) / nz; faccia((G[j][i], G[j][q], G[j + 1][q], G[j + 1][i]), ((s0, z0), (s1, z0), (s1, z1), (s0, z1)))
    faccia(G[0][::-1], [(v.co.x + 12, v.co.y) for v in G[0][::-1]])   # fondo chiuso: dagli scaffali alti si vede fra le assi
    pr = G[-1]   # sopra: il film copre il bordo e lascia vedere il cartone al centro
    for q, dz in ((.93, .006), (.62, .001), (.58, -.004)):
        nu = [bm.verts.new((v.co.x * q / 1 if q > .9 else per_[0] * q, v.co.y * q if q > .9 else per_[1] * q, .120 + H + dz + R.uniform(-.004, .004))) for v, per_ in zip(G[-1], [su(L[-1] * i / n) for i in range(n)])]
        for i in range(n): p = (i + 1) % n; faccia((pr[i], pr[p], nu[p], nu[i]), [(c.co.x + 9, c.co.y) for c in (pr[i], pr[p], nu[p], nu[i])])
        pr = nu
    o = qz._obj(bm, uv_fatta=True); a.add("Pallet", o, film, .8)
    from imballaggi import mat_cartone
    a.add("Pallet", box((1.0, .64, .02), (0, 0, .120 + H - .010), 0), mat_cartone(0), .8)
    adesivo(a, "Pallet", "cartone_et1", .20, .14, (.24, -.3925 - .0025 * k, .74 if k else .80), giro=0, peso=1.6); a.punto("Fuoco", (.15, -.38, .5), (0, 0, 1), "Pallet")
    a.tutto(lontano=.25, ao_dist=.2, viste=[dict(az=-28, el=16)])


def cassette():
    """Pallet di cassette di plastica 600 x 400 impilate, le ultime con il coperchio."""
    pulisci(); a = Asset("Pallet_Cassette", 1024); a.nodo("Pallet"); pallet_pezzi(a, "Pallet", 0, 0); R = random.Random(8)
    ma = [Mat("cassetta%d" % i, c, 0, .5, var=.05, sporco=.45, grana=.2, scala_grana=500, usura=(.3, u, 0, .7)) for i, (c, u) in enumerate((("#2c4f7c", "#6f8caf"), ("#5b6064", "#93989b"), ("#2c4f7c", "#6f8caf")))]; et = "cartone_et2"
    for lv in range(4):
        for x in (-.30, .30):
            for y in (-.20, .20):
                if lv == 3 and x > 0: continue
                mt = ma[R.randrange(3)]; z = .145 + lv * .272; M = T((x + R.uniform(-.004, .004), y + R.uniform(-.003, .003), z)) @ Ro(math.radians(R.uniform(-.8, .8) + (180 if y > 0 else 0)), 4, "Z"); P = lambda o, p=.8: a.add("Pallet", trasforma(o, M), mt, p)
                P(box((.560, .360, .255), (0, 0, .1275), .010, 2)); P(box((.592, .392, .028), (0, 0, .250), .006, 2)); P(box((.584, .384, .010), (0, 0, .196), .003, 1))
                for q in (-.21, -.12, .12, .21): P(box((.010, .376, .180), (q, 0, .10), .002, 1), .5)
                for q in (-1, 1): P(box((.576, .010, .180), (0, q * .11, .10), .002, 1), .5)
                P(box((.13, .012, .040), (0, -.187, .165), .005, 2)); P(box((.578, .378, .016), (0, 0, .267), .005, 2))
                if R.random() < .6: q = Mat("cart%d%d" % (lv, len(a.mats)), "#ffffff", 0, .5, var=.02, sporco=.15); o = box((.15, .0012, .055), (0, 0, 0), 0); etichetta_uv(o, q, et, .15, .055); o.data.transform(M @ T((0, -.1925, .075))); a.add("Pallet", o, q, 2.4)
    a.punto("Fuoco", (.15, -.38, .5), (0, 0, 1), "Pallet"); a.tutto(lontano=.35, ao_dist=.2, viste=[dict(az=-28, el=18)])


def gabbia():
    """Contenitore a rete su ruote (roll container) 800 x 720 x 1700, con dentro cartone piegato e film usato."""
    pulisci(); a = Asset("Contenitore_Rete", 1024); m = mat_comuni(); zinc = Mat("zinco", "#a9aeb0", .9, .38, var=.15, scala_var=14, sporco=.4); gom = Mat("gomma", "#3a3c3f", 0, .7, sporco=.6); a.nodo("Contenitore"); W, D, H = .80, .72, 1.70
    a.add("Contenitore", box((W, D, .028), (0, 0, .190), .004, 1), ral("base", "#2b4a6b"), .7)
    for sx in (-1, 1):
        for sy in (-1, 1):
            ruota(a, "Contenitore", sx * .33, sy * .27 + .012, .062, .062, .032, gom, zinc, .8); a.add("Contenitore", box((.052, .075, .008), (sx * .33, sy * .27, .172), .001, 1), zinc, .6)
            for q in (-1, 1): a.add("Contenitore", lastra([(-.030, .172), (.034, .172), (.026, .055), (.0, .045)], .003, (sx * .33 + q * .022 - .0015, sy * .27, 0), "x"), zinc, .6)
    def pannello(A, B, passo=.10, righe=9):
        A, B = Vector(A), Vector(B); v = Vector((0, 0, 1)); n = max(2, round((B - A).length / passo)); su = (B - A).normalized().cross(v)
        a.add("Contenitore", tubo([tuple(A), tuple(A + v * (H - .235)), tuple(A + v * (H - .205) + (B - A).normalized() * .03), tuple(B + v * (H - .205) - (B - A).normalized() * .03), tuple(B + v * (H - .235)), tuple(B)], .0105, 10, liscio=False), zinc, .6)
        for i in range(1, n): p = A + (B - A) * i / n; a.add("Contenitore", tubo([tuple(p), tuple(p + v * (H - .205))], .0030, 6, liscio=False, tappi=False), zinc, .4)
        for j in range(1, righe): z = v * ((H - .205) * j / righe); a.add("Contenitore", tubo([tuple(A + z), tuple(B + z)], .0030, 6, liscio=False, tappi=False), zinc, .4)
    x, y = W / 2 - .012, D / 2 - .012; z = .204
    pannello((-x, -y, z), (-x, y, z)); pannello((x, -y, z), (x, y, z)); pannello((-x + .03, y, z), (x - .03, y, z))
    from imballaggi import mat_cartone
    R = random.Random(4)
    for i in range(9): a.add("Contenitore", box((.010, R.uniform(.45, .60), R.uniform(.75, 1.10)), (0, 0, 0), 0), mat_cartone(i % 3), .7); h = a.nodi["Contenitore"]["pezzi"][-1]; al = max(v.co.z for v in h.data.vertices); h.data.transform(T((-.31 + i * .028, R.uniform(-.03, .03), .206 + al)) @ Ro(math.radians(-3 - i * .7), 4, "Y"))
    fil = Mat("film", "#b9bcb8", 0, .22, var=.12, scala_var=8, sporco=.25, grana=.3, scala_grana=60)
    for i, (px, py, pz, r) in enumerate(((.17, -.14, .37, .17), (.19, .15, .35, .16), (.13, .02, .56, .16))):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=r)
        for v in bm.verts: c = v.co.copy() / r; v.co *= 1 + .09 * math.sin(c.x * 4 + i) * math.sin(c.y * 4 + 1) + .030 * abs(math.sin(c.z * 9 + c.x * 5 + i)) - .022 * abs(math.sin(c.y * 11 + c.z * 4 + 2 * i)); v.co.z *= .92
        o = qz._obj(bm); o.data.transform(T((px, py, pz))); a.add("Contenitore", o, fil, .6)
    a.tutto(lontano=.35, ao_dist=.15, viste=[dict(az=-28, el=14)])


def soffitto_pezzo(nome, tex=512): pulisci(); return Asset(nome, tex)


def lampada():
    """Lampada industriale a LED lunga 1,50 m, appesa a due cavetti di 60 cm. Origine nel punto di aggancio, sotto la trave; la luce va verso il basso."""
    a = soffitto_pezzo("Lampada_LED"); m = mat_comuni(); gri = ral("scocca", "#c4c7c6", ruvido=.45, sporco=.3); a.nodo("Corpo")
    pr = [(-.055, 0), (.055, 0), (.050, .030), (.030, .050), (-.030, .050), (-.050, .030)]
    a.add("Corpo", spazza(pr, [(-.72, 0, -.68), (.72, 0, -.68)], su=(0, 0, 1)), gri, .7)
    for s in (-1, 1):
        a.add("Corpo", box((.035, .118, .060), (s * .735, 0, -.655), .006, 2), m["nero"], .7); a.add("Corpo", cil(.0016, .62, (s * .50, 0, -.62), "z", 6), m["acc"], .4); a.add("Corpo", box((.030, .060, .012), (s * .50, 0, -.626), .003, 1), m["acc"], .6)
    a.add("Corpo", tubo([(.70, 0, -.62), (.66, 0, -.50), (.56, 0, -.35), (.53, 0, -.15), (.52, 0, 0)], .005, 8, 18), m["nero"], .5)
    a.nodo("Luce", (0, 0, -.688), "Corpo", extra="QZ_Luce_Bianca"); a.add("Luce", spazza([(-.050, .008), (-.046, 0), (-.022, -.010), (.022, -.010), (.046, 0), (.050, .008)][::-1], [(-.715, 0, -.684), (.715, 0, -.684)], su=(0, 0, 1)))
    a.punto("Luce_Qui", (0, 0, -.72), (0, 0, -1), "Corpo"); a.tutto(ao_dist=.05, viste=[dict(az=-25, el=-14)])


def rilevatore():
    """Rilevatore di fumo da soffitto. Origine sul soffitto. Spia rossa: si accende con l'allarme."""
    a = soffitto_pezzo("Rilevatore_Fumo", 256); bia = ral("scocca", "#d8d9d5", ruvido=.45, usura=None, sporco=.3); m = mat_comuni(); a.nodo("Corpo")
    a.add("Corpo", tornio([(0, 0), (.052, 0), (.054, .004), (.054, .016), (.050, .020), (0, .020)], (0, 0, 0), "-z", 32), bia); a.add("Corpo", tornio([(0, 0), (.040, 0), (.040, .014), (0, .014)], (0, 0, -.019), "-z", 28), m["nero"])
    a.add("Corpo", tornio([(0, 0), (.044, 0), (.045, .004), (.038, .016), (.022, .021), (0, .022)], (0, 0, -.033), "-z", 32), bia)
    for i in range(12): t = i * math.pi / 6; a.add("Corpo", box((.004, .009, .016), (.0415 * math.cos(t), .0415 * math.sin(t), -.026), 0, 1, ("Z", math.degrees(t) + 90)), bia, .8)
    a.nodo("Spia", (.030, 0, -.052), "Corpo", extra="QZ_Spia_Rossa"); a.add("Spia", cil(.0035, .004, (.030, 0, -.049), "-z", 12, .001)); a.tutto(ao_dist=.02, viste=[dict(az=-20, el=-24)])


def specchio():
    """Specchio convesso da 60 cm per gli incroci, con braccio a parete. Origine sul muro."""
    a = soffitto_pezzo("Specchio_Convesso"); ros = ral("bordo", "#b5170f", ruvido=.35); m = mat_comuni(); a.nodo("Braccio"); a.add("Braccio", box((.10, .008, .14), (0, -.004, 0), .002, 1), m["nero"]); a.add("Braccio", tubo([(0, -.005, 0), (0, -.10, 0), (0, -.17, -.02), (0, -.22, -.05)], .014, 12, 14), m["nero"])
    d = Vector((0, -.94, -.34)); a.nodo("Specchio", (0, -.22, -.05), "Braccio"); c = Vector((0, -.235, -.055))
    a.add("Specchio", tornio([(0, 0), (.12, .004), (.27, .030), (.302, .046), (.312, .060), (.308, .072), (.296, .074), (.290, .066)], c, d, 40), ros, .7)
    a.nodo("Vetro_Specchio", c, "Specchio", extra="QZ_Specchio"); a.add("Vetro_Specchio", tornio([(.291, .066), (.24, .088), (.18, .107), (.12, .120), (.06, .128), (0, .130)], c, d, 40))
    a.tutto(ao_dist=.05, viste=[dict(az=-28, el=4)])


def antincendio():
    """Tubo rosso dell'acqua antincendio, tratto da 3,00 m con due collari e la giunzione. Si ripete lungo X. Origine all'attacco del collare, il tubo sta 12 cm sotto."""
    a = soffitto_pezzo("Tubo_Antincendio"); ros = ral("rosso", "#a3170f", ruvido=.38, sporco=.55); m = mat_comuni(); a.nodo("Tubo"); a.add("Tubo", tornio([(.057, 0), (.057, 3.0)], (-1.5, 0, -.12), "x", 20), ros, .35)
    a.add("Tubo", tornio([(.057, 0), (.072, .002), (.072, .030), (.064, .032), (.064, .050), (.072, .052), (.072, .080), (.057, .082)], (-1.5, 0, -.12), "x", 20), ros, .7)
    for x in (-.75, .75):
        a.add("Tubo", tornio([(.057, 0), (.061, 0), (.061, .030), (.057, .030)], (x - .015, 0, -.12), "x", 20), m["acc"], .6); a.add("Tubo", cil(.005, .062, (x, 0, -.060), "z", 8), m["acc"], .5); a.add("Tubo", box((.05, .05, .005), (x, 0, -.0025), .001, 1), m["acc"], .5)
    a.tutto(ao_dist=.06, viste=[dict(az=-28, el=14)])


def canalina():
    """Passerella portacavi forata, tratto da 3,00 x 0,20 m con cavi. Si ripete lungo X. Origine all'aggancio, 40 cm sopra il fondo."""
    a = soffitto_pezzo("Canalina_Cavi"); zinc = Mat("zinco", "#a4a9ab", .9, .42, var=.15, scala_var=14, sporco=.35); a.nodo("Canalina"); m = mat_comuni()
    a.add("Canalina", spazza([(-.100, 0), (.100, 0), (.100, .060), (.092, .060), (.092, .058), (.098, .058), (.098, .002), (-.098, .002), (-.098, .058), (-.092, .058), (-.092, .060), (-.100, .060)], [(-1.5, 0, -.40), (1.5, 0, -.40)], su=(0, 0, 1)), zinc, .5)
    nero = Mat("asole", "#17181a", 0, .8, var=0, sporco=0)
    for i in range(30):
        x = -1.45 + i * .10
        for s in (-1, 1): a.add("Canalina", box((.050, .0012, .012), (x, s * .1004, -.372), 0), nero, .3)
        a.add("Canalina", box((.050, .012, .0012), (x, -.05, -.4004), 0), nero, .3); a.add("Canalina", box((.050, .012, .0012), (x, .05, -.4004), 0), nero, .3)
    for x in (-.9, .9):
        a.add("Canalina", box((.04, .26, .022), (x, 0, -.412), .001, 1), zinc, .5)
        for s in (-1, 1): a.add("Canalina", cil(.004, .42, (x, s * .118, -.42), "z", 8), zinc, .4)
    R = random.Random(3)
    for i, (y, c, r) in enumerate(((-.075, "#1d1e20", .009), (-.052, "#1d1e20", .007), (-.030, "#7b7f82", .008), (-.006, "#24487c", .006), (.012, "#1d1e20", .010), (.040, "#7b7f82", .007), (.062, "#1d1e20", .009))):
        a.add("Canalina", tubo([(x, y + (R.uniform(-.008, .008) if abs(x) < 1.4 else 0), -.398 + r + (R.uniform(0, .006) if abs(x) < 1.4 else 0)) for x in np.linspace(-1.5, 1.5, 9)], r, 6, 14, tappi=False), Mat("cavo%d" % i, c, 0, .55, sporco=.3), .3)
    a.tutto(ao_dist=.06, viste=[dict(az=-28, el=22)])


def corsia():
    """Cartello di corsia bifacciale appeso, 60 x 40 cm. Origine all'aggancio; il cartello sta 60 cm sotto. Le lettere A-F sono pezzi a parte: accenderne una sola."""
    a = soffitto_pezzo("Cartello_Corsia", 1024); m = mat_comuni(); gial = ral("pannello", "#e0a90f", ruvido=.4, usura=(.1, "#8a6a10", 0, .5), sporco=.2); a.nodo("Cartello"); a.add("Cartello", box((.60, .012, .40), (0, 0, -.80), .003, 1), gial)
    for s in (-1, 1): a.add("Cartello", cil(.0015, .60, (s * .24, 0, -.60), "z", 6), m["acc"], .4)
    for L in "ABCDEF":
        a.nodo("Lettera_" + L, (0, 0, -.80), "Cartello", scosta=("ABCDEF".index(L) * .8, 1.5, 0))
        for g in (0, 180): adesivo(a, "Lettera_" + L, "corsia_" + L, .56, .36, (0, -.0066 if g == 0 else .0066, -.80), giro=g, peso=1.0)
    a.tutto(ao_dist=.03, viste=[dict(az=-22, el=4, nascondi=["Lettera_" + L for L in "ACDEF"])])


def scala():
    """Scala a palchetto con ruote, 6 gradini, piano a 1,50 m, parapetto. Guarda -Y (si sale dal fronte)."""
    a = soffitto_pezzo("Scala_Palchetto", 1024); m = mat_comuni(); alu = Mat("alluminio", "#b9bdbf", .9, .36, var=.10, scala_var=12, sporco=.35, grana=.1); gial = ral("giallo", "#d99b14", usura=(.4, "#8d9092", 1, .4)); gom = Mat("gomma", "#26282a", 0, .7, sporco=.6); a.nodo("Scala"); n = 6; H = 1.5
    f = lambda z: -.62 + z * .62   # profondita' del montante anteriore alla quota z
    for s in (-1, 1):
        x = s * .30
        a.add("Scala", spazza(rett(.026, .062), [(x, f(0.02), .02), (x, f(H), H)], su=(0, 1, 0)), alu, .6); a.add("Scala", spazza(rett(.026, .050), [(x, .78, .08), (x, .66, H)], su=(0, 1, 0)), alu, .6)
        for z in (.32, .95): a.add("Scala", box((.022, .74 - z * .12 - f(z), .040), (x, (f(z) + .74 - z * .12) / 2, z), .003, 1), alu, .6)
        a.add("Scala", tubo([(x, f(.60), .66), (x, f(.75) - .06, 1.35), (x, f(H) - .02, H + .90), (x, f(H) + .10, H + 1.0), (x, .60, H + 1.0), (x, .68, H + .92), (x, .68, H)], .016, 12, 34), gial, .6)
        a.add("Scala", tubo([(x, f(H) + .02, H + .50), (x, .68, H + .50)], .012, 10, liscio=False), gial, .5)
        ruota(a, "Scala", x + s * .035, .78, .075, .075, .034, gom, m["acc"]); a.add("Scala", box((.036, .072, .030), (x, f(0) + .010, .015), .005, 2), gom)
    a.add("Scala", tubo([(-.30, .68, H + .92), (.30, .68, H + .92)], .016, 12, liscio=False), gial, .5); a.add("Scala", tubo([(-.30, .68, H + .50), (.30, .68, H + .50)], .012, 10, liscio=False), gial, .5)
    a.add("Scala", box((.62, .026, .05), (0, .775, .16), .003, 1), alu, .6)
    for i in range(1, n + 1):
        z = H * i / n; prof = .24 if i < n else .66; y = f(z) + prof / 2 - .03; a.add("Scala", box((.576, prof, .030), (0, y, z - .015), .003, 1), alu, .8)
        for k in range(5 if i < n else 13): a.add("Scala", box((.560, .012, .004), (0, y - prof / 2 + .035 + k * (prof - .06) / (4 if i < n else 12), z + .001), .001, 1), m["nero"], .5)
        a.add("Scala", box((.578, .018, .033), (0, y - prof / 2, z - .0145), .003, 1), gial, .7)
    a.tutto(lontano=.4, ao_dist=.10, viste=[dict(az=-34, el=14)])


def cestino():
    """Contenitore per rifiuti a pedale, 60 litri circa. Il coperchio si alza."""
    a = soffitto_pezzo("Cestino_Pedale"); m = mat_comuni(); gri = Mat("plastica", "#4b5054", 0, .5, var=.06, sporco=.45, grana=.25, scala_grana=600); gial = Mat("coperchio", "#d6a016", 0, .45, var=.04, sporco=.4, grana=.2, scala_grana=600); a.nodo("Corpo")
    P = lambda k, z: [(x * k, y * k, z) for x, y in rett(.42, .38, .05, 5)]; bm = bmesh.new(); an = [[bm.verts.new(p) for p in P(k, z)] for k, z in ((.86, .02), (.88, .035), (.99, .60), (1.02, .605), (1.02, .635), (.98, .635), (.95, .60), (.86, .10))]
    for A, B in zip(an, an[1:]):
        for i in range(len(A)): j = (i + 1) % len(A); bm.faces.new((A[i], A[j], B[j], B[i]))
    bm.faces.new(an[0][::-1]); bm.faces.new(an[-1]); a.add("Corpo", qz._obj(bm), gri)
    a.nodo("Coperchio", (0, .195, .645), "Corpo", scosta=(0, 0, 1.2)); a.add("Coperchio", lastra([(x, y) for x, y in rett(.445, .405, .055, 5)], .045, (0, 0, .638), "z", r=.014, seg=3), gial)
    a.add("Corpo", box((.12, .07, .016), (0, -.205, .040), .005, 2), m["nero"]); a.add("Corpo", cil(.010, .30, (-.15, .195, .640), "x", 12), m["nero"], .6)
    a.tutto(ao_dist=.10, viste=[dict(az=-28, el=16)])


def portone():
    """Portone merci avvolgibile, stesse misure della scena: vano 4,50 x 3,80 m. Lamella 4,36 x 0,152 m da ripetere 25 volte. Il fronte (-Y) e' il lato interno."""
    pulisci(); a = Asset("Portone_Merci", 2048); m = mat_comuni(); zinc = Mat("zincato", "#a7adaf", .85, .42, var=.10, scala_var=4, usura=(.1, "#7d8284", .9, .5), sporco=.5); gri = ral("cassonetto", "#6b7376", usura=(.12, "#8d9294", .8, .4)); gial = ral("giallo", "#d9a212", usura=(.4, "#5d5a50", .5, .5), sporco=.6); gom = Mat("gomma", "#17181a", 0, .75, sporco=.6)
    a.nodo("Cassonetto", (0, 0, 3.98)); a.add("Cassonetto", spazza([(-.160, -.17), (.160, -.17), (.160, .17), (-.090, .17), (-.160, .10)], [(-2.26, 0, 3.98), (2.26, 0, 3.98)], su=(0, 0, 1)), gri, .45)
    for x in (-1.5, -.5, .5, 1.5): a.add("Cassonetto", box((.010, .004, .26), (x, -.161, 3.945), .001, 1), gri, .5)
    a.add("Cassonetto", box((.30, .20, .26), (-2.40, 0, 3.96), .012, 3), m["nero"], .6); a.add("Cassonetto", cil(.085, .16, (-2.55, 0, 3.96), "-x", 24, .01), gri, .6)   # motore
    for s, n in ((-1, "Guida_Sinistra"), (1, "Guida_Destra")):
        a.nodo(n, (s * 2.22, 0, 0))
        for y in (-.075, .075): a.add(n, box((.070, .008, 3.80), (s * 2.215, y, 1.90), .002, 1), zinc, .45); a.add(n, box((.012, .014, 3.78), (s * 2.180, y * .72, 1.90), 0), gom, .3)
        a.add(n, box((.008, .158, 3.80), (s * 2.246, 0, 1.90), .002, 1), zinc, .45)
        for z in (.25, 1.1, 1.95, 2.8, 3.6): a.add(n, cil(.008, .005, (s * 2.215, -.078, z), "-y", 8, .001), m["acc"], .7)
        for y in (-.36, .36):   # paletti salva-guida
            a.add(n, cil(.057, 1.05, (s * 2.36, y, 0), "z", 24, .012), gial, .7); a.add(n, cil(.095, .010, (s * 2.36, y, 0), "z", 20, .002), gial, .5)
            for z in (.35, .75): a.add(n, tornio([(.0572, 0), (.0578, .001), (.0578, .119), (.0572, .12)], (s * 2.36, y, z), "z", 24), m["nero"], .6)
    a.nodo("Lamella", (0, 0, .152)); pr = [(.000, -.0755), (-.014, -.066), (-.024, -.045), (-.027, 0), (-.024, .045), (-.014, .066), (0, .0755), (.007, .0755), (-.005, .062), (-.015, .043), (-.018, 0), (-.015, -.043), (-.005, -.062), (.007, -.0755)]
    a.add("Lamella", spazza(pr, [(-2.18, 0, .152), (2.18, 0, .152)], su=(0, 0, 1)), zinc, .45)
    a.nodo("Barra_Finale", (0, 0, .076)); a.add("Barra_Finale", box((4.36, .060, .110), (0, 0, .060), .005, 2), gial, .5); adesivo(a, "Barra_Finale", "strisce_lunghe", 4.30, .085, (0, -.0309, .062), peso=.6); a.add("Barra_Finale", box((4.34, .040, .016), (0, 0, .008), .005, 2), gom, .35)
    a.nodo("Comando", (2.62, -.10, 1.30)); a.add("Comando", box((.12, .070, .27), (2.62, -.10, 1.30), .010, 3), ral("scatola", "#c9ccca", sporco=.4))
    for n, z, c in (("Tasto_Su", 1.385, "#d5d8d6"), ("Tasto_Fermo", 1.30, "#a3170f"), ("Tasto_Giu", 1.215, "#d5d8d6")):
        a.add("Comando", tornio([(.025, 0), (.025, .004), (.022, .006), (0, .006)], (2.62, -.135, z), "-y", 24), m["nero"], .8); a.nodo(n, (2.62, -.148, z), "Comando"); a.add(n, tornio([(0, 0), (.018, 0), (.018, .010), (.015, .013), (0, .0135)], (2.62, -.140, z), "-y", 24), ral(n, c, ruvido=.35))
        if "Fermo" not in n: v = 1 if "Su" in n else -1; a.add(n, lastra([(2.62 - .008, z - .004 * v), (2.62 + .008, z - .004 * v), (2.62, z + .008 * v)][::v], .001, (0, -.1530, 0)), m["nero"], 1.2)
    a.tutto(ao_dist=.08, viste=[dict(az=-22, el=6), dict(az=-24, el=8, su=(2.35, -.1, .9), r=.75)])


TUTTI = dict(stoccatore=stoccatore, stoccatore_l=lambda: stoccatore(True), caricatore=caricatore, transpallet=transpallet, pila=pila, testata=testata, avvolto_n=lambda: avvolto(0), avvolto_c=lambda: avvolto(1), cassette=cassette, gabbia=gabbia, lampada=lampada, rilevatore=rilevatore, specchio=specchio, antincendio=antincendio, canalina=canalina, corsia=corsia, portone=portone, scala=scala, cestino=cestino)
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
