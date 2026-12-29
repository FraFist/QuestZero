"""Porte, colonnina, cartelli, telefono, pallet, rifiuti, taniche, scaffale. Uso: python ambiente.py [nome ...]"""
import sys, math, random
from qz import *
from imballaggi import mat_cartone, mat_comuni, scatola, etichetta_uv, FU


def ral(nome, col, **k): return Mat(nome, col, 0, k.pop("ruvido", .42), var=.05, usura=k.pop("usura", (.2, "#6d7071", 0, .5)), sporco=k.pop("sporco", .4), grana=.12, scala_grana=330, spigolo=.002, **k)


# ---------------------------------------------------------------- porte
def maniglione(a, nodo, barra, xc, larg, y, z, m, rosso, verso):
    """Maniglione antipanico: due scatole e una barra che si abbassa. y = faccia dell'anta, verso = -1 lato -Y."""
    for s in (-1, 1): a.add(nodo, box((.052, .060, .150), (xc + s * (larg / 2 - .03), y + verso * .030, z), .008, 2), m["nero"], .8)
    p = (xc, y + verso * .055, z + .02)
    a.nodo(barra, p, nodo, scosta=(0, verso * .6, 0))
    a.add(barra, tornio([(0, 0), (.0165, 0), (.0165, larg - .12), (0, larg - .12)], (xc - (larg - .12) / 2, y + verso * .092, z), "x", 16), rosso, .9)
    for s in (-1, 1): a.add(barra, box((.022, .055, .034), (xc + s * (larg / 2 - .066), y + verso * .072, z + .004), .005, 2), m["nero"], .8)


def porta(tipo="tagliafuoco", stato=""):
    """Due ante. Vano 1,60 m (tagliafuoco, alto 2,10) o 1,70 m (uscita, alto 2,35). Origine a terra, al centro del vano.
    Il telaio si adatta al muro da 12 cm. Le ante si aprono verso +Z di Unity: rotazione Y da 0 a +90 la destra, da 0 a -90 la sinistra."""
    tf = tipo == "tagliafuoco"
    W, H = (1.60, 2.10) if tf else (1.70, 2.35)
    pulisci(); a = Asset("Porta_Tagliafuoco" if tf else "Uscita_Emergenza", 2048)
    m = mat_comuni(); rosso = Mat("rosso", "#a3170f", 0, .32, var=.03, usura=(.3, "#5a1410", 0, .5), sporco=.3)
    col = "#5f7f86" if tf else "#c3c8c6"; dec = lambda x: ([dict(file="rei_targa", pos=(x + .22, 0, H - .13), dim=(.12, .06))] if tf else
                                                               [dict(file="spingere", pos=(x, 0, 1.24), dim=(.26, .10), faccia="-y", ruvido=.4), dict(file="lascia_libero", pos=(x, 0, 1.45), dim=(.30, .20), faccia="y", ruvido=.4)])
    tel = ral("telaio", "#4a666d" if tf else "#2f7a52"); zoc = Mat("zoccolo", "#8f9496", 1, .38, var=.1, sporco=.5)
    guar = Mat("guarnizione", "#111214", 0, .75, sporco=.2)
    a.nodo("Telaio")
    T = .055; pr = .15
    for s in (-1, 1): a.add("Telaio", box((T, pr, H - .012), (s * (W / 2 + T / 2 - .012), 0, (H - .012) / 2), .004, 2), tel, .55); a.add("Telaio", box((.016, .020, H - .01), (s * (W / 2 - .018), .045, H / 2), .002, 1), guar, .4)
    a.add("Telaio", box((W + T * 2 - .024, pr, T), (0, 0, H + T / 2 - .012), .004, 2), tel, .55)
    a.add("Telaio", box((W, .10, .006), (0, 0, .003), .002, 1), zoc, .4)
    w = W / 2 - .014; sp = .060; oblo = tf
    for s, n in ((-1, "Anta_Sinistra"), (1, "Anta_Destra")):
        xc = s * (W / 4 - .003); xh = s * (W / 2 - .012); h = H - .026
        a.nodo(n, (xh, .030, 0), scosta=(s * 1.5, 0, 0))
        mat = ral("anta" + n, col, decal=dec(xc) if (s > 0 or not tf) else dec(xc)[1:], ruvido=.40)
        vz = (.30, .42, 1.62)
        con = rett(w, h, .003, 1, (xc, .010 + h / 2))
        a.add(n, lastra(con, sp, (0, sp / 2, 0), fori=[rett(vz[0], vz[1], .01, 2, (xc, vz[2]))] if oblo else ()), mat, 1.0)
        if oblo:
            cor = lambda y: [(x, y, z) for x, z in rett(vz[0], vz[1], .012, 3, (xc, vz[2]))]
            for y, v in ((-sp / 2, -1), (sp / 2, 1)):
                a.add(n, spazza([(-.018, -.003), (.014, -.003), (.014, .003), (.008, .008), (-.012, .008), (-.018, .003)], cor(y + v * .003), su=(0, v, 0), chiuso=True), m["nero"], .7)
            nv = "Vetro_" + n.split("_")[1]; a.nodo(nv, (xc, 0, vz[2]), n, extra="QZ_Vetro"); a.add(nv, box((vz[0], .012, vz[1]), (xc, 0, vz[2])))
        for y in (-sp / 2 - .0008, sp / 2 + .0008): a.add(n, box((w - .06, .0016, .22), (xc, y, .15), 0), zoc, .5)
        for z in (.22, H / 2, H - .22): a.add(n, cil(.009, .11, (xh, .036, z - .055), "z", 12, .002), m["acc"], .8)
        # maniglione sul lato che spinge (-Y), maniglia sull'altro
        maniglione(a, n, "Maniglione_" + n.split("_")[1], xc, w - .06, -sp / 2, 1.0, m, rosso, -1)
        if s > 0:
            xm = xc - s * (w / 2 - .065)
            a.add(n, box((.045, .010, .19), (xm, sp / 2 + .005, 1.0), .004, 2), m["nero"]); a.add(n, cil(.010, .045, (xm, sp / 2 + .008, 1.03), "y", 14), m["nero"])
            a.add(n, tubo([(xm - s * .005, sp / 2 + .052, 1.03), (xm + s * .03, sp / 2 + .056, 1.03), (xm + s * .10, sp / 2 + .054, 1.03), (xm + s * .125, sp / 2 + .040, 1.03)], .0098, 12, 12), m["nero"])
        # chiudiporta aereo
        a.add(n, box((.23, .045, .058), (xh - s * .24, sp / 2 + .024, H - .075), .008, 2), m["acc"] if tf else m["nero"], .7)
        a.add("Telaio", box((.26, .012, .016), (xh - s * .22, .092, H - .030), .003, 1), m["acc"], .6)
    if tf:
        a.nodo("Cuneo", (W / 2 - .13, .66, 0), scosta=(0, 1.0, 0))  # il cuneo che la blocca aperta: da spegnere se non serve
        c = lastra([(-.075, 0), (.075, 0), (.075, .042), (-.075, .004)], .045, (0, .0225, 0), r=.002); c.data.transform(Matrix.Translation((W / 2 - .13, .66, 0)) @ Matrix.Rotation(0, 4, "Z")); a.add("Cuneo", c, Mat("legno", "#b08a56", 0, .7, venature=((40, 6, 40), "#7a572e", .5), sporco=.4))
        for s, n in ((-1, "Sinistra"), (1, "Destra")):   # ancora dell'elettromagnete, in basso sul lato che si apre
            for v in (-1, 1):   # adesivo su tutte e due le facce, pezzo a parte per avere il testo nitido
                et = Mat("adesivo%s%d" % (n, v), "#ffffff", 0, .4, var=.01, sporco=.05); q = box((.20, .0008, .26), (0, 0, 0), 0)
                etichetta_uv(q, et, "porta_chiusa", .20, .26)
                q.data.transform(Matrix.Translation((s * .397, .030 - .030 + v * .0305 , 1.225)) @ Matrix.Rotation(0 if v < 0 else math.pi, 4, "Z")); a.add("Anta_" + n, q, et, 3.0)
            xm = s * .124; a.add("Anta_" + n, tornio([(0, 0), (.030, 0), (.030, .008), (.027, .010), (0, .010)], (xm, .030, .35), "y", 24), m["acc"], .9)
            a.punto("Ancora_" + n, (xm, .040, .35), (0, 1, 0), "Anta_" + n)
    a.punto("Soglia", (0, 0, 0), (0, 1, 0), "Telaio")
    a.tutto(ao_dist=.12, viste=[dict(az=-24, el=6), dict(az=24, el=8, posa={"Anta_Destra": ("z", -80), "Anta_Sinistra": ("z", 65)}), dict(az=-18, el=8, su=(.35, 0, 1.25), r=.55), dict(az=160, el=8)])


# ---------------------------------------------------------------- postazioni e cartelli
def colonnina(tipo="Estintore"):
    """Supporto da terra per estintore o pulsante, dove non c'e' un muro. In cima il cartello, visibile dai due lati."""
    pulisci(); a = Asset("Colonnina_" + tipo, 1024); m = mat_comuni(); est = tipo == "Estintore"
    f = "iso_F001" if est else "iso_F005"
    grig = ral("palo", "#8d9294"); ross = ral("piastra", "#9b1810", usura=(.2, "#43100c", 0, .6))
    a.nodo("Colonnina")
    a.add("Colonnina", box((.34, .34, .008), (0, .06, .004), .002, 1), grig, .6)
    for x in (-.13, .13):
        for y in (-.07, .19): a.add("Colonnina", cil(.009, .009, (x, y, .007), "z", 6, .001), m["acc"], .7)
    a.add("Colonnina", box((.05, .05, 2.06), (0, .06, 1.036), .005, 2), grig, .7)
    car = Mat("cartello", "#e8e8e4", 0, .4, var=.02, sporco=.15, decal=[dict(file=f, pos=(0, 0, 1.94), dim=(.25, .25), ruvido=.4), dict(file=f, pos=(0, 0, 1.94), dim=(.25, .25), faccia="y", ruvido=.4)])
    a.add("Colonnina", box((.252, .0025, .252), (0, .0325, 1.94), .0006, 1), car, 1.4); a.add("Colonnina", box((.252, .0025, .252), (0, .0875, 1.94), .0006, 1), car, 1.2)
    if est:
        a.add("Colonnina", box((.12, .004, .34), (0, .033, .70), .001, 1), ross, .9)
        a.add("Colonnina", box((.26, .22, .006), (0, -.075, .52), .002, 1), ross, .9); a.add("Colonnina", box((.26, .004, .03), (0, -.184, .532), .001, 1), ross, .9)
        for s in (-1, 1): a.add("Colonnina", box((.004, .22, .03), (s * .129, -.075, .532), .001, 1), ross, .9); a.add("Colonnina", lastra([(0, 0), (.09, 0), (.09, -.10)], .004, (s * .05, -.06, .517), "x"), ross, .6)
        a.punto("PostoEstintore", (0, -.072, .524), None, "Colonnina")
    else:
        a.add("Colonnina", box((.16, .004, .20), (0, .033, 1.40), .001, 1), ross, .9); a.punto("PostoPulsante", (0, .031, 1.40), None, "Colonnina")
    a.tutto(lontano=.4, ao_dist=.08, viste=[dict(az=-24, el=6), dict(az=-24, el=10, su=(0, 0, .72 if est else 1.6), r=.38)])


CARTELLI = ["iso_F001", "iso_F002", "iso_F005", "iso_E001", "iso_E002", "iso_E007", "iso_P020", "iso_W012", "iso_P011", "iso_P003", "uscita_sx", "uscita_dx", "uscita_giu", "raccolta", "montacarichi_no", "carrelli"]


def cartelli():
    """Tutti i cartelli in un solo file e una sola texture. Ogni cartello e' un oggetto con l'origine sul muro."""
    pulisci(); a = Asset("Cartelli", 2048); m = mat_comuni()
    for i, f in enumerate(CARTELLI):
        lungo = f in ("uscita_sx", "uscita_dx", "uscita_giu", "raccolta", "montacarichi_no", "carrelli")
        w, h = (.50, .25) if lungo else (.25, .25)
        x, z = -1.0 + (i % 5) * .40 if not lungo else -.85 + ((i - 10) % 3) * .62, 1.2 - (i // 5) * .33 if not lungo else .42 - ((i - 10) // 3) * .33
        nome = "Cartello_" + dict(iso_F001="Estintore", iso_F002="Naspo", iso_F005="Allarme", iso_E001="Uscita_Sinistra", iso_E002="Uscita_Destra", iso_E007="Punto_Raccolta", iso_P020="No_Ascensore", iso_W012="Pericolo_Elettrico", iso_P011="No_Acqua", iso_P003="No_Fiamme",
                                  uscita_sx="Esodo_Sinistra", uscita_dx="Esodo_Destra", uscita_giu="Uscita_Emergenza", raccolta="Punto_Raccolta_Grande", montacarichi_no="Montacarichi_Vietato", carrelli="Attenzione_Carrelli")[f]
        a.nodo(nome, (x, 0, z))
        mat = Mat(nome, "#e8e8e4", 0, .4, var=.02, sporco=.12, decal=[dict(file=f, pos=(x, 0, z), dim=(w, h), ruvido=.38)])
        if f in ("iso_P020", "iso_P011", "iso_P003"): c = [(x + .125 * math.cos(g), z + .125 * math.sin(g)) for g in np.linspace(0, 2 * math.pi, 40, endpoint=False)]
        elif f == "iso_W012": c = [(x + p, z + q) for p, q in ((-.112, -.112), (-.120, -.106), (-.121, -.098), (-.008, .098), (0, .104), (.008, .098), (.121, -.098), (.120, -.106), (.112, -.112))]
        else: c = rett(w, h, .008, 3, (x, z))
        a.add(nome, lastra(c, .003, (0, 0, 0), r=.0006), mat, 1.0)
    a.tutto(ao_dist=.02, viste=[dict(az=0, el=0)])


def telefono():
    pulisci(); a = Asset("Telefono_Aziendale", 1024)
    m = mat_comuni(); sch = Mat("schermo", "#ffffff", 0, .1, var=0, sporco=0, decal=[]); giallo = Mat("gomma", "#d2a312", 0, .6, var=.05, sporco=.3, grana=.15, scala_grana=1500)
    a.nodo("Telefono", (0, 0, 0)); a.nodo("Schermo", (0, -.0046, 0), extra=None)
    a.add("Telefono", lastra(rett(.076, .156, .012, 5), .0095, (0, .005, 0), r=.0022, seg=2), m["nero"])
    for s in (-1, 1):
        for t in (-1, 1):   # paracolpi: una L attorno allo schermo davanti, una piastrina dietro
            arco = [(.0260 + .0135 * math.cos(k * math.pi / 12), .0660 + .0135 * math.sin(k * math.pi / 12)) for k in range(7)]
            elle = [(.0395, .0520)] + arco + [(.0140, .0795), (.0140, .0690), (.0345, .0690), (.0345, .0520)]
            dietro = [(.0395, .0520)] + arco + [(.0140, .0795), (.0140, .0580), (.0200, .0520)]
            for con, sp, y in ((elle, .0112, .0052), (dietro, .0016, .0065)):
                c = [(s * x, t * z) for x, z in con]
                if s * t < 0: c.reverse()
                a.add("Telefono", lastra(c, sp, (0, y, 0), r=.0006, seg=2), giallo)
    q = box((.066, .0006, .130), (0, -.0046, .0), 0); a.add("Schermo", q, sch, 1.6); etichetta_uv(a.nodi["Schermo"]["pezzi"][-1], sch, "telefono", .066, .130)
    a.punto("Numero", (0, -.0052, .046), (0, -1, 0), "Schermo")   # qui la scena scrive le cifre composte
    tasti = [("Tasto_%s" % t, i, i % 3 - 1, i // 3) for i, t in enumerate(["1", "2", "3", "4", "5", "6", "7", "8", "9", "Asterisco", "0", "Cancelletto"])] + [("Tasto_Chiama", "chiama", -.5, 4), ("Tasto_Chiudi", "chiudi", .5, 4)]
    for n, f, cx, r in tasti:
        x, z = cx * .0200, .0265 - r * .0186; a.nodo(n, (x, -.0050, z), "Schermo"); t = Mat(n, "#ffffff", 0, .1, var=0, sporco=0)
        q = box((.0190, .0004, .0160), (x, -.0050, z), 0); a.add(n, q, t, 2.4); etichetta_uv(a.nodi[n]["pezzi"][-1], t, "cell_%s" % f, .0190, .0160)
    a.add("Telefono", cil(.0055, .0012, (-.0068, .0050, .058), "y", 14), m["acc"]); a.add("Telefono", cil(.0055, .0012, (.0068, .0050, .058), "y", 14), m["acc"])
    a.punto("Presa", (0, 0, -.03), (0, -1, 0), "Telefono"); a.tutto(ao_dist=.02, viste=[dict(az=-22, el=10), dict(az=160, el=12)])


# ---------------------------------------------------------------- pallet, merce, rifiuti
def m_legno(fu={}, k=0): return Mat(f"legno{k}", ["#b39d7c", "#9b8767"][k], 0, .8, var=.26, scala_var=2.5, usura=(.4, "#c9b594", 0, .9), sporco=.6, venature=((2.5, 45, 45), "#6b573d", .55), grana=.35, scala_grana=200, spigolo=.004, **fu)


def pallet_pezzi(a, nodo, ox, oy, fu={}, peso=.6):
    """EPAL 1200 x 800 x 144: lato lungo su X."""
    l0, l1 = m_legno(fu), m_legno(fu, 1)
    for i, y in enumerate((-.3275, -.18, 0, .18, .3275)): a.add(nodo, box((1.2, .145 if i in (0, 2, 4) else .100, .022), (ox, oy + y, .133), .002, 1), l0 if i % 2 else l1, peso)
    for x in (-.5275, 0, .5275): a.add(nodo, box((.145, .8, .022), (ox + x, oy, .111), .001, 1), l0, peso * .6)
    for x in (-.5275, 0, .5275):
        for y in (-.35, 0, .35): a.add(nodo, box((.145, .100 if y else .145, .078), (ox + x, oy + y, .061), .002, 1), l1, peso)
    for y in (-.35, 0, .35): a.add(nodo, box((1.2, .100 if y else .145, .022), (ox, oy + y, .011), .001, 1), l0, peso * .7)


def pellicola(nodo, a, dim, pos, fu={}):
    """Film estensibile attorno al carico: pieghe orizzontali, semilucido."""
    w, d, h = dim


def merce(k=0, bruc=False):
    """Pallet EPAL con colli, alto 1,25 m circa: riempie i ripiani dello scaffale."""
    pulisci(); nomi = ["Colli_Grandi", "Colli_Misti", "Sacchi"]; a = Asset("Pallet_" + nomi[k] + ("_Bruciato" if bruc else ""), 1024)
    fu = FU((.15, -.35, .55), .75, 1.0) if bruc else {}
    a.nodo("Pallet"); pallet_pezzi(a, "Pallet", 0, 0, fu)
    R = random.Random(k + 3); z0 = .145
    if k == 0:
        for lv in range(2):
            for x in (-.30, .30):
                for y in (-.20, .20): scatola(a, "Pallet", (.590, .390, .46), (x + R.uniform(-.004, .004), y + R.uniform(-.004, .004), z0 + lv * .462), R.uniform(-.8, .8) + (180 if y > 0 else 0), (lv + int(x > 0)) % 3, fu, grafica="cartone_et%d" % (1 + (lv + (x > 0)) % 3), peso=.8)
    elif k == 1:
        for lv, (nx, ny, h) in enumerate(((3, 2, .30), (2, 2, .34), (3, 2, .26))):
            for i in range(nx):
                for j in range(ny): scatola(a, "Pallet", (1.18 / nx - .008, .78 / ny - .008, h), ((i - (nx - 1) / 2) * 1.18 / nx, (j - (ny - 1) / 2) * .78 / ny, z0 + (0, .302, .644)[lv]), R.uniform(-1.4, 1.4) + (180 if j else 0), (i + lv + j) % 4, fu, grafica="cartone_et%d" % (1 + (i + lv) % 3) if (i + lv) % 2 == 0 else None, peso=.8)
    else:
        sac = Mat("sacco", "#cfc8b6", 0, .6, var=.08, sporco=.55, grana=.25, scala_grana=160, spigolo=.01, **fu); sac2 = Mat("sacco2", "#c3b89d", 0, .62, var=.08, sporco=.55, grana=.25, scala_grana=160, spigolo=.01, **fu)
        for lv in range(6):
            for i, (x, y, r) in enumerate(((-.30, -.2, 0), (.30, -.2, 0), (-.30, .2, 0), (.30, .2, 0)) if lv % 2 == 0 else ((-.39, 0, 90), (0, 0, 90), (.39, 0, 90))):
                w, d = (.58, .39) if r == 0 else (.76, .385)
                s = box((w, d, .125), (0, 0, 0), .045, 4)
                for v in s.data.vertices:
                    v.co.z += .010 * math.sin(v.co.x * 9 + i + lv) * math.cos(v.co.y * 11 + lv); q = max(abs(v.co.x) / (w / 2), abs(v.co.y) / (d / 2)); v.co.z *= 1.06 - .35 * q ** 6
                s.data.transform(Matrix.Translation((x, y, z0 + .060 + lv * .118)) @ Matrix.Rotation(math.radians(r + R.uniform(-2, 2)), 4, "Z")); a.add("Pallet", s, sac if (i + lv) % 3 else sac2, .7)
    a.punto("Fuoco", (.15, -.3, .5), (0, 0, 1), "Pallet")
    a.tutto(lontano=.35, ao_dist=.25, viste=[dict(az=-28, el=16)])


def cumulo(g="Grande", bruc=False):
    """Cartoni piegati, scatole rotte, sacchi neri e pellicola. Grande circa 2,1 x 1,1 m, piccolo 1,3 x 0,9 m."""
    pulisci(); a = Asset("Cumulo_Cartone_" + g + ("_Bruciato" if bruc else ""), 2048 if g == "Grande" else 1024)
    W, D = (2.05, 1.05) if g == "Grande" else (1.28, .86); R = random.Random(5 if g == "Grande" else 9)
    fu = FU((0, -.10, .25), W * .42, 1.0) if bruc else {}
    a.nodo("Cumulo"); mk = [mat_cartone(i, fu) for i in range(4)]
    n = 11 if g == "Grande" else 7; z = 0
    for i in range(n):  # pila di cartoni stesi, un po' piegati
        w, d = R.uniform(.55, .95) * (W / 2.05) ** .5, R.uniform(.45, .8) * (D / 1.05) ** .5
        bm = bmesh.new(); nx, ny = 6, 4; amp = R.uniform(.004, .016)
        V = [[[bm.verts.new((w * (x / nx - .5), d * (y / ny - .5), amp * math.sin(x * 1.3 + i) + amp * .7 * math.sin(y * 1.9 + i * 2) + t * .006)) for y in range(ny + 1)] for x in range(nx + 1)] for t in (0, 1)]
        for x in range(nx):
            for y in range(ny): bm.faces.new((V[0][x][y], V[0][x + 1][y], V[0][x + 1][y + 1], V[0][x][y + 1])); bm.faces.new((V[1][x][y], V[1][x][y + 1], V[1][x + 1][y + 1], V[1][x + 1][y]))
        for x in range(nx): bm.faces.new((V[0][x][0], V[1][x][0], V[1][x + 1][0], V[0][x + 1][0])); bm.faces.new((V[0][x][ny], V[0][x + 1][ny], V[1][x + 1][ny], V[1][x][ny]))
        for y in range(ny): bm.faces.new((V[0][0][y], V[0][0][y + 1], V[1][0][y + 1], V[1][0][y])); bm.faces.new((V[0][nx][y], V[1][nx][y], V[1][nx][y + 1], V[0][nx][y + 1]))
        import qz; o = qz._obj(bm); z += .020
        o.data.transform(Matrix.Translation((R.uniform(-.08, .16) * W, R.uniform(-.1, .1) * D, z)) @ Matrix.Rotation(math.radians(R.uniform(-28, 28)), 4, "Z") @ Matrix.Rotation(math.radians(R.uniform(-2.5, 2.5)), 4, "X")); a.add("Cumulo", o, mk[i % 4], .55)
    S = [((.42, .32, .30), (-W * .32, -.10, 0), 17, 1, True), ((.36, .28, .24), (W * .33, .05, 0), -22, 2, True), ((.34, .26, .22), (.05, .10, z + .015), 33, 0, True)]
    if g == "Grande": S += [((.50, .36, .28), (-W * .28, D * .22, .0), -8, 3, False), ((.30, .22, .18), (.42, -.18, z * .6), -40, 1, True)]
    for d, p, r, k, ap in S: scatola(a, "Cumulo", d, p, r, k, fu, ap, "cartone_et%d" % (1 + k % 3), peso=.7)
    sac = Mat("sacco", "#15161a", 0, .28, var=.1, sporco=.3, grana=1.0, scala_grana=28, **fu); film = Mat("film", "#c9d3d4", 0, .16, var=.12, sporco=.35, grana=1.0, scala_grana=34, **fu)
    for i, (x, y, r, h) in enumerate(((W * .40, -D * .22, .20, .40), (-W * .42, -D * .20, .16, .30)) if g == "Grande" else ((W * .36, -D * .20, .17, .34),)):
        o = tornio([(0, 0), (r * .7, .0), (r * .98, .06), (r * 1.05, h * .35), (r * .92, h * .6), (r * .55, h * .8), (r * .20, h * .88), (r * .16, h * .92), (r * .30, h), (0, h * .96)], (0, 0, 0), "z", 22); o["uv"] = True
        for v in o.data.vertices:
            g_ = math.atan2(v.co.y, v.co.x); q = 1 + .07 * math.sin(5 * g_ + v.co.z * 14) + .05 * math.sin(9 * g_ + 1 + v.co.z * 23); v.co.x *= q; v.co.y *= q
        o.data.transform(Matrix.Translation((x, y, 0))); a.add("Cumulo", o, sac, .7)
    o = box((.42, .30, .16), (0, 0, 0), .06, 4)
    for v in o.data.vertices: v.co += Vector((.02 * math.sin(v.co.y * 40), .02 * math.sin(v.co.x * 33), .025 * math.sin(v.co.x * 27 + v.co.y * 31)))
    o.data.transform(Matrix.Translation((-W * .05, -D * .34, .09)) @ Matrix.Rotation(.3, 4, "Z")); a.add("Cumulo", o, film, .7)
    a.punto("Fuoco", (0, -.1, .3), (0, 0, 1), "Cumulo")
    a.tutto(lontano=.4, ao_dist=.25, viste=[dict(az=-20, el=24)])


def tanica_pezzi(a, nodo, M, mat, tappo, et, peso=1.0):
    """Tanica omologata da 20 l: 29 x 25 x 37 cm."""
    w, d, h = .285, .235, .335
    pz = [(box((w, d, h), (0, 0, h / 2 + .002), .022, 3), mat)]
    pz += [(box((w - .05, .006, .20), (0, s * d / 2, .16), .003, 1), mat) for s in (-1, 1)]
    pz.append((tubo([(-.095, 0, h - .012), (-.088, 0, h + .024), (-.055, 0, h + .036), (.012, 0, h + .036), (.030, 0, h + .020), (.034, 0, h - .012)], .0135, 8, 9), mat))
    pz.append((cil(.030, .020, (.085, 0, h - .004), "z", 14), mat)); pz.append((tornio([(0, 0), (.031, 0), (.031, .020), (.029, .023), (0, .023)], (.085, 0, h + .010), "z", 14), tappo))
    for o, q in pz: a.add(nodo, trasforma(o, M), q, peso)
    q = box((.19, .0008, .15), (0, 0, 0), 0); etichetta_uv(q, et, "solvente", .19, .15)   # prima l'etichetta, poi la rotazione: cosi' non si specchia
    q.data.transform(M @ Matrix.Translation((0, -d / 2 - .0036, .165))); a.add(nodo, q, et, peso * 1.8)


def taniche(stato="Integre"):
    """Pallet con 16 taniche di solvente. Rovesciata: una e' caduta a terra, senza tappo."""
    bruc = stato == "Bruciate"; rov = stato != "Integre"
    pulisci(); a = Asset("Pallet_Taniche" + ("" if stato == "Integre" else "_" + stato), 2048); fu = FU((.2, -.4, .35), .7, .95) if bruc else {}
    a.nodo("Pallet"); pallet_pezzi(a, "Pallet", 0, 0, fu, .5)
    pl = Mat("plastica", "#2d5f9e", 0, .38, var=.05, usura=(.25, "#6f95c4", 0, .6), sporco=.4, grana=.15, scala_grana=500, **fu); tp = Mat("tappo", "#b3261a", 0, .4, sporco=.3, **fu)
    ets = Mat("et", "#ffffff", 0, .45, var=.02, sporco=.2, **fu)
    for lv in range(2):
        for i in range(4):
            for j in range(2):
                if rov and (lv, i, j) == (1, 3, 0): continue
                tanica_pezzi(a, "Pallet", Matrix.Translation((-.435 + i * .29, -.19 + j * .38, .146 + lv * .376)) @ Matrix.Rotation(math.pi * j, 4, "Z"), pl, tp, ets, .7)
    if rov:
        a.nodo("Tanica_Caduta", (.30, -.85, .12)); M = Matrix.Translation((.30, -.80, .122)) @ Matrix.Rotation(.45, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Translation((0, 0, -.16))
        tanica_pezzi(a, "Tanica_Caduta", M, pl, Mat("bocca", "#0c0d0e", 0, .6, sporco=0), ets, .9)
    a.punto("Fuoco", (.2, -.85, .02), (0, 0, 1), "Pallet"); a.tutto(lontano=.3, ao_dist=.2, viste=[dict(az=-26, el=20)])


def scaffale(bruc=False):
    """Una campata di scaffalatura portapallet: luce 2,60 m, profondita' 1,20 m, alta 4,50 m, tre livelli di carico. Origine a terra al centro.
    Le campate si affiancano ogni 2,70 m; Montante_Extra chiude la fila."""
    pulisci(); a = Asset("Scaffale_Campata" + ("_Bruciata" if bruc else ""), 2048); fu = FU((.3, -.5, 1.0), 1.5, .95) if bruc else {}
    blu = ral("montante", "#24487c", usura=(.35, "#8a9096", 1, .4), **fu); ara = ral("corrente", "#c9571a", usura=(.35, "#8a9096", 1, .4), **fu); m = mat_comuni(fu)
    zinc = Mat("zincato", "#a4a9ab", 1, .45, var=.2, scala_var=20, sporco=.4, **fu); gial = ral("paracolpi", "#d6a410", usura=(.5, "#8a6a10", 0, .6), **fu)
    foro = Mat("asole", "#0c0d10", 0, .8, var=0, sporco=0)
    H, D, L = 4.5, 1.10, 2.60; C = [(-.045, -.035), (.045, -.035), (.045, .010), (.032, .010), (.032, .035), (.018, .035), (.018, .031), (.028, .031), (.028, .006), (.041, .006), (.041, -.031), (-.041, -.031), (-.041, .006), (-.028, .006), (-.028, .031), (-.018, .031), (-.018, .035), (-.032, .035), (-.032, .010), (-.045, .010)]
    a.nodo("Campata"); a.nodo("Montante_Extra", (L / 2 + .05, 0, 0), scosta=(2, 0, 0))
    for nodo, x in (("Campata", -L / 2 - .05), ("Montante_Extra", L / 2 + .05)):
        for s in (-1, 1):
            a.add(nodo, spazza([(p, -q * s) for p, q in C][::-s], [(x, s * D / 2, .008), (x, s * D / 2, H)], su=(0, 1, 0)), blu, .55)
            bm = bmesh.new()   # asole del montante, sul lato della corsia
            for i in range(44):
                for dx in (-.022, .022):
                    zc, yf = .12 + i * .10, s * (D / 2 + .0354); v = [bm.verts.new((x + dx + p, yf, zc + q)) for p, q in ((-.005, -.014), (.005, -.014), (.007, .010), (.004, .015), (-.004, .015), (-.007, .010))]
                    bm.faces.new(v if s < 0 else v[::-1])
            import qz; o = qz._obj(bm); a.add(nodo, o, foro, .4)
            a.add(nodo, box((.13, .11, .008), (x, s * D / 2, .004), .001, 1), zinc, .7)
            for d in (-.045, .045): a.add(nodo, cil(.008, .012, (x + d, s * (D / 2 + .02), .007), "z", 6), zinc, .6)
        n = 6; zz = np.linspace(.20, H - .20, n + 1)
        for i in range(n): a.add(nodo, spazza(rett(.030, .022), [(x, (-1) ** i * (D / 2 - .03), zz[i]), (x, -(-1) ** i * (D / 2 - .03), zz[i + 1])], su=(1, 0, 0)), blu, .4)
        for z in (zz[0], zz[-1]): a.add(nodo, box((.022, D - .05, .030), (x, 0, z), 0), blu, .4)
        a.add(nodo, spazza([(-.075, 0), (-.075, -.055), (-.070, -.055), (-.070, -.005), (.070, -.005), (.070, -.055), (.075, -.055), (.075, 0)][::-1], [(x, -D / 2 - .075, 0), (x, -D / 2 - .075, .40)], su=(0, -1, 0)), gial, .8)
    for z in (.16, 1.70, 3.15):
        for s in (-1, 1):
            a.add("Campata", spazza([(-.022, -.06), (.022, -.06), (.022, .06), (-.022, .06)], [(-L / 2, s * D / 2, z), (L / 2, s * D / 2, z)], su=(0, 0, 1)), ara, .6)
            for e in (-1, 1): a.add("Campata", box((.006, .066, .19), (e * (L / 2 - .001), s * D / 2, z), .001, 1), ara, .6); a.add("Campata", cil(.006, .008, (e * (L / 2 - .02), s * (D / 2 + .022), z + .03), "-y" if s < 0 else "y", 8), zinc, .6)
        for x in (-.9, -.3, .3, .9): a.add("Campata", box((.05, D - .04, .028), (x, 0, z + .040), .001, 1), zinc, .35)
    port = Mat("portata", "#ffffff", 0, .45, sporco=.2, **fu)
    a.add("Campata", box((.26, .0016, .10), (-L / 2 + .30, -D / 2 - .0232, 1.70), 0), port, 1.6); etichetta_uv(a.nodi["Campata"]["pezzi"][-1], port, "portata", .26, .10)
    for i, z in enumerate((.225, 1.765, 3.215)):
        for j, x in enumerate((-.65, .65)): a.punto(f"Pallet_{i}{j}", (x, 0, z), None, "Campata")
    a.tutto(lontano=.45, ao_dist=.3, viste=[dict(az=-28, el=8), dict(az=-20, el=10, su=(-1.2, -.5, 1.6), r=.6)])


def pozza(g="Piccola"):
    pulisci(); a = Asset("Pozza_" + g, 512); r = .45 if g == "Piccola" else .95; a.nodo("Pozza"); R = random.Random(len(g)); f = [R.uniform(0, 6) for _ in range(4)]
    n = 144; k = lambda q: 1 + .16 * math.sin(2 * q + f[0]) + .11 * math.sin(3 * q + f[1]) + .07 * math.sin(5 * q + f[2]) + .03 * math.sin(9 * q + f[3])
    giro = lambda m, t, z: [bm.verts.new((r * t * k(q) * math.cos(q) * 1.15, r * t * k(q) * math.sin(q) * .85, z)) for q in np.linspace(0, 2 * math.pi, m, endpoint=False)]
    bm = bmesh.new(); an = [giro(n, t, z) for t, z in ((1, .0006), (.985, .0024), (.95, .0032))]; dentro = giro(n // 6, .5, .0034); c = bm.verts.new((0, 0, .0034))
    for A, B in zip(an, an[1:]):
        for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
    for i in range(n // 6):   # bordo fitto, interno rado
        p = (i + 1) % (n // 6); b = [an[-1][(i * 6 + d) % n] for d in range(7)]
        for d in range(3): bm.faces.new((b[d], b[d + 1], dentro[i]))
        bm.faces.new((b[3], dentro[p], dentro[i]))
        for d in range(3, 6): bm.faces.new((b[d], b[d + 1], dentro[p]))
        bm.faces.new((dentro[i], dentro[p], c))
    import qz; o = qz._obj(bm); bpy.context.view_layer.update()
    if sum(p.normal.z for p in o.data.polygons) < 0: o.data.flip_normals()
    a.add("Pozza", o, Mat("liquido", "#5d6468", 0, .04, var=.04, sporco=0)); a.punto("Fuoco", (0, 0, .01), (0, 0, 1), "Pozza"); a.tutto(ao_dist=.02, viste=[dict(az=-20, el=35)])


TUTTI = dict(porta=porta, uscita=lambda: porta("uscita"), colonnina=colonnina, colonnina_allarme=lambda: colonnina("Pulsante"), cartelli=cartelli, telefono=telefono,
             merce0=lambda: merce(0), merce1=lambda: merce(1), merce2=lambda: merce(2), merce0b=lambda: merce(0, True), merce1b=lambda: merce(1, True), cumulo=cumulo, cumulo_b=lambda: cumulo("Grande", True), cumulo_p=lambda: cumulo("Piccolo"), cumulo_pb=lambda: cumulo("Piccolo", True),
             taniche=taniche, taniche_r=lambda: taniche("Rovesciate"), taniche_b=lambda: taniche("Bruciate"), scaffale=scaffale, scaffale_b=lambda: scaffale(True), pozza=pozza, pozza_g=lambda: pozza("Grande"))
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
