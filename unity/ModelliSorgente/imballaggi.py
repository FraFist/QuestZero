"""Banchi, multiprese, scatoloni, pallet, cumuli di cartone, taniche. Uso: python imballaggi.py [nome ...]"""
import sys, math, random
from qz import *

FU = lambda c, r, f=1.0: dict(fuliggine=(c, r, f))


def mat_comuni(fu={}):
    return dict(
        nero=Mat("nero", "#1a1b1d", 0, .48, var=.06, usura=(.2, "#4a4b4d", 0, .7), sporco=.35, grana=.12, scala_grana=900, **fu),
        acc=Mat("acciaio", "#b4b7ba", 1, .32, var=.08, sporco=.4, **fu),
        ott=Mat("ottone", "#c09a50", 1, .3, sporco=.3, **fu))


# ---------------------------------------------------------------- multipresa
def spina(a, nodo, x, y, z, mat, tubo_mat, verso, lung=.35, trasf=False, ang=0, fine=None):
    """Spina tripolare infilata nella presa: corpo, passacavo e cavo che scende a terra."""
    if trasf:  # alimentatore
        a.add(nodo, box((.046, .030, .052), (x, y, z + .029), .004, 2), mat)
        p0 = (x + .012 * verso, y + .018 * (1 if verso > 0 else -1), z + .020)
    else:
        prof = [(0, 0), (.0135, 0), (.0150, .003), (.0150, .020), (.0120, .026), (.0075, .034), (0, .034)]
        a.add(nodo, tornio(prof, (x, y, z), "z", 14), mat)
        a.add(nodo, tornio([(.0062, .030), (.0062, .034), (.0050, .036), (.0058, .040), (.0046, .043), (.0052, .047), (.0038, .052), (0, .052)], (x, y, z), "z", 10), mat, .7)
        p0 = (x, y, z + .050)
    s = verso; dx = math.sin(math.radians(ang)) * lung; dy = s * math.cos(math.radians(ang)) * lung
    f = fine or (x + dx, y + dy, .0036)
    z0 = p0[2]; al = .020 if not trasf else -.002
    pts = [p0, (x + dx * .035, y + dy * .05, z0 + al * .8), (x + dx * .10, y + dy * .14, z0 + al), (x + dx * .20, y + dy * .27, z0 * .80), (x + dx * .33, y + dy * .42, z0 * .36), (x + dx * .50, y + dy * .58, .0060), (x + dx * .76 + .012, y + dy * .80, .0036), f]
    a.add(nodo, tubo(pts, .0034, 7, 26), tubo_mat, .8)


CIAB = {  # colore corpo, numero prese, interruttore, spine [(posto, colore, trasformatore)]
    "A": ("#d8d8d2", 6, True, [(0, "#1b1c1e", 0), (2, "#1b1c1e", 0), (3, "#d5d5cf", 0)]),
    "B": ("#1d1e20", 5, True, [(0, "#1b1c1e", 1), (2, "#d5d5cf", 0), (4, "#1b1c1e", 0)]),
    "C": ("#cfd2d2", 4, False, [(1, "#1b1c1e", 0), (2, "#b8431c", 0)]),
    "D": ("#c4551d", 5, False, [(0, "#1b1c1e", 0), (1, "#1b1c1e", 0), (4, "#d5d5cf", 0)]),
}


def ciabatta(tipo="A", stato=""):
    """Multipresa italiana (prese bivalenti e schuko). Origine a terra al centro, prese verso l'alto, cavo verso -X."""
    col, n, inter, spine = CIAB[tipo]; bruc = stato == "Bruciata"; sovra = stato == "Sovraccarica"
    pulisci(); a = Asset(f"Ciabatta_{tipo}" + ("_" + stato if stato else ""), 1024)
    passo = .043; L = n * passo + (.066 if inter else .040); W = .056; H = .040
    fu = FU((.03, 0, .02), .085, 1.0) if bruc else {}
    mc = mat_comuni(fu); corpo = Mat("corpo", col, 0, .42, var=.04, usura=(.1, "#8a8a84", 0, .6), sporco=.45, grana=.1, scala_grana=1200, spigolo=.001, **fu,
                                     decal=[dict(file="ciabatta_targa", pos=(0, 0, .017), dim=(.054, .018), faccia="-y")])
    x0 = -L / 2 + .022 + passo / 2
    fori = [cerchio(.0185, 18) for _ in range(n)]
    fori = [[(px + x0 + i * passo, pz) for px, pz in f] for i, f in enumerate(fori)]
    a.nodo("Corpo")
    a.add("Corpo", box((L, W, H - .012), (0, 0, .002 + (H - .012) / 2), .004, 2), corpo)
    a.add("Corpo", lastra(rett(L, W, .010, 4), .014, (0, 0, H - .014), "z", r=.003, seg=2, fori=fori), corpo, 1.4)
    for i in range(n):
        x = x0 + i * passo
        a.add("Corpo", tornio([(.0186, 0), (.0186, .0035), (.0168, .0032), (.0168, -.0085), (0, -.0085)], (x, 0, H - .001), "z", 18), corpo, 1.2)
        for d in (-.0095, 0, .0095): a.add("Corpo", cil(.0026, .0006, (x + d * .7071, d * .7071, H - .0094), "z", 8), mc["nero"])
        for s in (-1, 1): a.add("Corpo", box((.005, .003, .008), (x - s * .0110, s * .0110, H - .005), 0, 1, ("Z", 45)), mc["ott"], .7)
    for s in (-1, 1): a.add("Corpo", box((.012, .010, .003), (s * (L / 2 - .02), 0, .0015), 0), mc["nero"], .4)
    if inter:
        xi = L / 2 - .024
        a.add("Corpo", box((.024, .030, .004), (xi, 0, H + .0005), .0012, 1), mc["nero"])
        a.nodo("Interruttore", (xi, 0, H + .002), extra=None if bruc else "QZ_Spia_Rossa")
        b = box((.018, .024, .008), (xi, 0, H + .0025), .0015, 2, ("X", 9))
        a.add("Interruttore", b, mc["nero"] if bruc else None)
    # cavo di alimentazione
    a.add("Corpo", tornio([(0, 0), (.0085, 0), (.0070, .010), (.0062, .012), (.0068, .016), (.0056, .019), (.0060, .023), (.0046, .028), (0, .028)], (-L / 2 + .001, 0, .018), "-x", 10), mc["nero"])
    cavo = Mat("cavo", "#1c1d1f" if tipo in "BC" else "#c9c9c3" if tipo == "A" else "#1c1d1f", 0, .5, sporco=.5, **fu)
    a.add("Corpo", tubo([(-L / 2 - .02, 0, .018), (-L / 2 - .07, .004, .010), (-L / 2 - .14, .03, .0042), (-L / 2 - .25, .02, .0042), (-L / 2 - .36, -.03, .0042), (-L / 2 - .50, .01, .0042)], .0042, 8, 26), cavo, .8)
    a.punto("Cavo", (-L / 2 - .50, .01, .0042), (-1, 0, 0), "Corpo")
    R = random.Random(tipo)
    lista = list(spine)
    if sovra: lista = [(i, ["#1b1c1e", "#d5d5cf", "#1b1c1e", "#b8431c"][i % 4], i in (1, 4)) for i in range(n)]
    mm = {}
    if not bruc: a.nodo("Spina", (x0 + lista[0][0] * passo, 0, H), "Corpo", scosta=(0, 0, .5))  # la prima spina si stacca verso l'alto, con il suo cavo
    if sovra: a.nodo("Adattatore", (x0 + 2 * passo, .004, H), "Corpo", scosta=(0, 0, 1.0))
    for k, (i, c, t) in enumerate(lista):
        if sovra and i in (1, 2, 3): continue  # qui c'e' l'adattatore, largo tre posti
        m = mm.setdefault(c, Mat("sp" + c, c, 0, .45, var=.05, sporco=.3, grana=.1, scala_grana=900, **fu))
        spina(a, "Spina" if k == 0 and not bruc else "Corpo", x0 + i * passo, 0, H - .009, m, m, 1 if k % 2 else -1, R.uniform(.24, .36), t, R.uniform(-35, 35))
    if sovra:  # seconda multipresa in cascata e triplo adattatore
        m = mm["#d5d5cf"]; x = x0 + 2 * passo
        a.add("Adattatore", cil(.0165, .022, (x, 0, H - .009), "z", 20, .001), m, .7)
        a.add("Adattatore", box((.052, .052, .046), (x, .004, H + .032), .006, 2), m)
        for s, c in ((-1, "#1b1c1e"), (1, "#1b1c1e")):
            g = tornio([(0, 0), (.0135, 0), (.0150, .003), (.0150, .020), (.0120, .026), (.0060, .034), (.0045, .046), (0, .046)], (x + s * .026, .004, H + .032), "x" if s > 0 else "-x", 14)
            a.add("Adattatore", g, mm[c]); a.add("Adattatore", tubo([(x + s * .070, .004, H + .032), (x + s * .11, .01, H + .02), (x + s * .15, .06, .02), (x + s * .17, .14, .0036), (x + s * .12, .26, .0036)], .0034, 7, 16), mm[c], .8)
        spina(a, "Adattatore", x, .004, H + .055, mm["#b8431c"] if "#b8431c" in mm else m, m, -1, .30, False, 20)
    if bruc:  # plastica colata
        colata = [(.03 + (.052 + .014 * math.sin(3 * g) + .008 * math.sin(7 * g)) * math.cos(g), (.046 + .010 * math.sin(4 * g + 1)) * math.sin(g)) for g in np.linspace(0, 2 * math.pi, 26, endpoint=False)]
        a.add("Corpo", lastra(colata, .0035, (0, 0, 0), "z", r=.0015), Mat("colata", "#0d0c0b", 0, .35, var=.2, grana=.5, scala_grana=120))
    a.punto("Fuoco", (.03, 0, H), (0, 0, 1), "Corpo")
    a.tutto(ao_dist=.05, viste=[dict(az=-25, el=32, su=(0, 0, .02), r=.21), dict(az=20, el=50, su=(-.08, 0, .01), r=.36)])


# ---------------------------------------------------------------- scatoloni
CART = "#a9793f"


def mat_cartone(k=0, fu={}, decal=()):
    c = ["#a67f52", "#987247", "#b38f64", "#8b683f"][k % 4]
    return Mat(f"cartone{k}", c, 0, .82, var=.10, scala_var=5, usura=(.35, "#c9a577", 0, .9), sporco=.45, col_sporco="#3a2614", grana=.12, scala_grana=600, spigolo=.002,
               venature=((3, 3, 260), "#8e6430", .16), decal=decal, **fu)


def scatola(a, nodo, dim, pos, giro, k, fu={}, aperta=False, grafica="cartone_et1", nastro=True, amm=0, peso=1.0):
    """Scatola americana con falde, nastro ed etichette. pos = centro della base."""
    w, d, h = dim; g = math.radians(giro); M = Matrix.Translation(pos) @ Matrix.Rotation(g, 4, "Z")
    # le decalcomanie seguono gli assi del modello: su scatole girate si usano lastrine sottili
    m = mat_cartone(k, fu); R = random.Random(hash((w, d, h, k)) & 255)
    sp = .005
    if aperta:
        for s in (-1, 1):
            a.add(nodo, trasforma(box((sp, d, h), (s * (w - sp) / 2, 0, h / 2), .0012, 1), M), m, peso)
            a.add(nodo, trasforma(box((w - .002, sp, h), (0, s * (d - sp) / 2, h / 2), .0012, 1), M), m, peso)
        a.add(nodo, trasforma(box((w - .01, d - .01, sp), (0, 0, sp), 0), M), m, .4)
        for s, an in ((-1, 118), (1, 152)):
            f = box((w - .012, d * .48, .004), (0, s * d * .24, 0), .001, 1); f.data.transform(M @ Matrix.Translation((0, s * (d / 2 - .002), h)) @ Matrix.Rotation(math.radians(s * -(an - 90)), 4, "X")); a.add(nodo, f, m, peso)
        for s, an in ((-1, 140), (1, 112)):
            f = box((d * .42, d - .012, .004), (s * d * .21, 0, 0), .001, 1); f.data.transform(M @ Matrix.Translation((s * (w / 2 - .002), 0, h)) @ Matrix.Rotation(math.radians(s * (an - 90)), 4, "Y")); a.add(nodo, f, m, peso)
    else:
        a.add(nodo, trasforma(box((w, d, h - .004), (0, 0, (h - .004) / 2), .0025, 2), M), m, peso)
        for s in (-1, 1):  # falde superiori con fessura centrale
            a.add(nodo, trasforma(box((w - .001, d / 2 - .0018, .0045), (0, s * (d / 4 + .0004), h - .0022), .0012, 1), M), m, peso)
        if nastro:
            na = Mat("nastro", "#8d6a35", 0, .22, var=.12, sporco=.3, **fu)
            a.add(nodo, trasforma(box((w + .0012, .050, .0012), (0, 0, h + .0002), 0), M), na, .8)
            for s in (-1, 1): a.add(nodo, trasforma(box((.0012, .050, min(.07, h * .3)), (s * (w / 2 + .0002), 0, h - min(.07, h * .3) / 2), 0), M), na, .8)
    if grafica:
        lw, lh = (.105, .074)
        if w > lw + .03 and h > lh + .02:
            c = M @ Vector((w * .16, -d / 2 - .0003, h * .52)); q = box((lw, .0008, lh), (0, 0, 0), 0); q.data.transform(M @ Matrix.Translation((w * .16, -d / 2 - .0002, h * .52)))
            et = Mat("etichetta" + str(len(a.mats)), "#e4e3dc", 0, .5, var=.03, sporco=.15, **fu); 
            a.add(nodo, q, et, 1.5); etichetta_uv(a.nodi[nodo]["pezzi"][-1], et, grafica, lw, lh)
    return M


def etichetta_uv(ob, mat, file, w, h):
    """Etichetta su una lastrina girata: coordinate locali proprie, scritte in un attributo dedicato."""
    me = ob.data
    n = max(me.polygons, key=lambda p: p.area).normal.copy()
    # base locale della faccia
    c = sum((v.co for v in me.vertices), Vector()) / len(me.vertices); up = Vector((0, 0, 1)) if abs(n.z) < .9 else Vector((0, 1, 0)); rgt = up.cross(n).normalized(); 
    if (rgt.dot(Vector((1, 0, 0))) < 0 and abs(n.y) > .3) or n.y > .3: n = -n; rgt = -rgt
    at = me.attributes.new("et", "FLOAT_VECTOR", "POINT")
    for v in me.vertices:
        d = v.co - c; at.data[v.index].vector = (d.dot(rgt) / w + .5, d.dot(up) / h + .5, 0)
    if getattr(mat, 'etichettato', None) == file: return   # stesso materiale su piu' etichette: la grafica si aggancia una volta sola
    mat.etichettato = file
    nt = mat.nt; t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(GRAFICA, file + ".png"), check_existing=True); t.extension = "CLIP"
    b = nt.nodes.new("ShaderNodeAttribute"); b.attribute_name = "et"; nt.links.new(b.outputs["Vector"], t.inputs[0])
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"
    # la grafica moltiplica il colore gia' calcolato (sporco e fuliggine restano sopra)
    mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1; nt.links.new(mat.col, mx.inputs[6]); nt.links.new(t.outputs[0], mx.inputs[7]); mat.col = mx.outputs[2]


GRUPPI = {  # (dimensioni, posizione, giro, tono, aperta, etichetta)
    "A": [((.60, .40, .40), (0, 0, 0), 3, 0, 0, "cartone_et1"), ((.40, .30, .30), (-.06, .02, .40), -9, 2, 0, "cartone_et2"), ((.40, .30, .24), (.50, -.10, 0), 24, 1, 1, "cartone_et3")],
    "B": [((.40, .40, .50), (-.12, .04, 0), -5, 1, 0, "cartone_et2"), ((.50, .35, .28), (.36, .03, 0), 7, 2, 0, "cartone_et3"), ((.45, .33, .22), (.35, .03, .28), -4, 0, 0, "cartone_et1")],
    "C": [((.60, .40, .32), (0, .02, 0), 0, 2, 1, "cartone_et3"), ((.33, .25, .20), (-.46, -.06, 0), -18, 0, 0, "cartone_et1"), ((.30, .22, .16), (-.45, -.05, .20), 8, 1, 0, None)],
    "D": [((.38, .38, .38), (0, 0, 0), 12, 3, 0, "cartone_et1"), ((.38, .38, .38), (.40, .03, 0), -3, 0, 0, "cartone_et2"), ((.38, .38, .38), (.18, .02, .38), 30, 2, 0, "cartone_et3")],
}


def scatoloni(g="A", bruc=False):
    """Gruppo di tre scatoloni da mettere accanto a un banco. Origine a terra."""
    pulisci(); a = Asset(f"Scatoloni_{g}" + ("_Bruciati" if bruc else ""), 1024)
    a.nodo("Scatole"); a.nodo("Scatola_sopra", GRUPPI[g][2][1])
    for i, (dim, pos, giro, k, ap, et) in enumerate(GRUPPI[g]):
        fu = FU((pos[0] * .4 + .1, pos[1] - .15, .18), .42, 1.0) if bruc else {}
        if bruc: dim = (dim[0], dim[1], dim[2] * (1, .9, .8)[i])
        scatola(a, "Scatole", dim, pos, giro, k, fu, bool(ap) or (bruc and i == 1), et)
    del a.nodi["Scatola_sopra"]
    a.punto("Fuoco", (.12, -.1, .3), (0, 0, 1), "Scatole")
    a.tutto(ao_dist=.2, viste=[dict(az=-28, el=22)])


# ---------------------------------------------------------------- banchi
def gambe(a, nodo, W, D, H, m, piede, rip=.18):
    s = .045
    for x in (-W / 2 + s / 2 + .02, W / 2 - s / 2 - .02):
        for y in (-D / 2 + s / 2 + .02, D / 2 - s / 2 - .02):
            a.add(nodo, box((s, s, H - .03), (x, y, .025 + (H - .03) / 2 - .005), .004, 2), m, .7); a.add(nodo, cil(.022, .022, (x, y, 0), "z", 14, .003), piede, .6)
        a.add(nodo, box((.03, D - .13, .04), (x, 0, H - .0235), .003, 1), m, .5); a.add(nodo, box((.03, D - .13, .03), (x, 0, rip), .003, 1), m, .5)
    for y in (-D / 2 + .045, D / 2 - .045): a.add(nodo, box((W - .13, .03, .05), (0, y, H - .0285), .003, 1), m, .5)
    a.add(nodo, box((W - .13, .03, .03), (0, D / 2 - .045, rip), .003, 1), m, .5)


def monitor(a, nodo, x, y, z, giro, m, schermo):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(giro), 4, "Z")
    pz = [(box((.24, .18, .012), (0, .02, .006), .005, 2), m["nero"]), (box((.05, .018, .26), (0, .06, .14), .004, 1), m["nero"]), (box((.54, .030, .32), (0, .030, .34), .006, 2), m["nero"]),
          (box((.44, .14, .018), (0, -.24, .011), .004, 2), m["nero"]), (box((.062, .105, .030), (.30, -.24, .015), .012, 3), m["nero"])]
    for o, q in pz: a.add(nodo, trasforma(o, M), q, .8)
    for r in range(5):
        for c in range(14):
            if r == 4 and 3 < c < 9: continue
            a.add(nodo, trasforma(box((.0245, .0205, .004), (-.182 + c * .028, -.292 + (4 - r) * .0245 + .004, .0215), 0), M), m["tasti"], .7)
        if r == 4: a.add(nodo, trasforma(box((.136, .0205, .004), (-.182 + 6 * .028, -.288, .0215), 0), M), m["tasti"], .6)
    q = box((.51, .0012, .287), (0, 0, 0), 0); q.data.transform(M @ Matrix.Translation((0, .0148, .343))); a.nodo("Schermo", tuple(M @ Vector((0, .0148, .343))), nodo); a.add("Schermo", q, m["schermo"], 1.0); etichetta_uv(a.nodi["Schermo"]["pezzi"][-1], m["schermo"], schermo, .51, .287)


def banco(nome="Banco_Imballaggi", W=2.1, D=1.0, tipo="imballaggi"):
    """Banco industriale: piano in legno, telaio verniciato, ripiano, pannello attrezzi. Origine a terra al centro, si lavora dal lato -Y."""
    pulisci(); a = Asset(nome, 2048); H = .905
    tel = Mat("telaio", "#33526e", 0, .42, var=.05, usura=(.35, "#7b7f82", 1, .4), sporco=.4, grana=.12, scala_grana=330, spigolo=.002)
    legno = Mat("piano", "#a88050", 0, .5, var=.12, scala_var=3, usura=(.5, "#7a5630", 0, .75), sporco=.35, venature=((1.2, 38, 38), "#74512b", .55), grana=.12, scala_grana=300, spigolo=.004)
    m = mat_comuni(); m["tasti"] = Mat("tasti", "#26282b", 0, .55, sporco=.2); m["schermo"] = Mat("schermo", "#ffffff", 0, .18, var=0, sporco=0)
    grig = Mat("grigio", "#b4b8b8", 0, .4, var=.04, usura=(.2, "#7d8183", 0, .5), sporco=.4, grana=.12, scala_grana=330)
    blu = Mat("blu", "#1f4f8c", 0, .4, sporco=.35, grana=.1, scala_grana=900); bianco = Mat("bianco", "#dcdcd6", 0, .45, sporco=.3); giallo = Mat("giallo", "#d9a514", 0, .42, sporco=.35)
    cart = mat_cartone(0); verde = Mat("tappeto", "#2d5a43", 0, .6, sporco=.35, grana=.1)
    a.nodo("Banco")
    a.add("Banco", box((W, D, .038), (0, 0, H - .019), .004, 2), legno, .9)
    gambe(a, "Banco", W, D, H - .035, tel, m["nero"])
    a.add("Banco", box((W - .13, D * .5, .018), (0, D * .20, .206), .002, 1), legno, .45)
    if tipo in ("imballaggi", "spedizioni"):
        # montanti con mensola e pannello forato
        for x in (-W / 2 + .06, W / 2 - .06): a.add("Banco", box((.04, .04, .80), (x, D / 2 - .03, H + .40), .003, 1), tel, .6)
        a.add("Banco", box((W - .10, .26, .020), (0, D / 2 - .14, H + .72), .003, 1), grig, .5)
        a.add("Banco", box((W - .16, .012, .30), (0, D / 2 - .022, H + .52), .002, 1), grig, .6)
        a.add("Banco", box((W - .10, .10, .035), (0, D / 2 - .16, H + .690), .004, 1), bianco, .4)
        # rotolo di pluriball e di carta sulla mensola, contenitori a bocca di lupo
        a.add("Banco", tornio([(0, 0), (.028, 0), (.028, .02), (.085, .02), (.085, .52), (.028, .52), (.028, .54), (0, .54)], (-W / 2 + .18, D / 2 - .15, H + .817), "x", 24), bianco, .6)
        for i in range(3):
            x = W / 2 - .24 - i * .17; y = D / 2 - .15; z = H + .731; c = (blu, giallo, blu)[i]
            a.add("Banco", lastra([(-.11, 0), (.11, 0), (.11, .13), (-.03, .13), (-.11, .06)], .150, (x + .075, y, z), "x", r=.002), c, .6)
        for i, (x, l) in enumerate(((-.35, .20), (-.22, .17), (-.10, .22))):  # attrezzi appesi
            a.add("Banco", box((.022, .014, l * .55), (x, D / 2 - .036, H + .60 - l * .27), .005, 2), (giallo, m["nero"], blu)[i], .8); a.add("Banco", box((.008, .006, l * .5), (x, D / 2 - .036, H + .60 - l * .78), .001, 1), m["acc"], .8)
        a.add("Banco", box((.70, .50, .003), (-.02, -.14, H + .0015), 0), verde, .7)
        # nastratrice
        M = Matrix.Translation((-.46, -.30, H)) @ Matrix.Rotation(math.radians(28), 4, "Z")
        a.add("Banco", trasforma(tornio([(.038, 0), (.052, 0), (.052, .048), (.038, .048), (.038, 0)], (0, .024, .056), "-y", 24), M), Mat("nastro", "#8d6a35", 0, .25, sporco=.2), .9)
        a.add("Banco", trasforma(lastra([(-.055, .035), (.045, .02), (.095, .005), (.10, .015), (.055, .06), (.03, .075), (-.02, .075)], .010, (0, .036, 0), r=.002), M), giallo)
        a.add("Banco", trasforma(box((.030, .030, .105), (-.065, 0, .062), .010, 3, ("Y", -28)), M), m["nero"])
    if tipo == "imballaggi":
        monitor(a, "Banco", .66, .06, H, -14, m, "schermo1")
        scatola(a, "Banco", (.38, .28, .22), (-.05, -.02, H + .003), 8, 2, aperta=True, grafica="cartone_et2", peso=.9)
        for i in range(4): a.add("Banco", box((.60, .42, .006), (-.62 + i * .004, .20, .222 + i * .0065), 0, 1, ("Z", i * 1.5)), mat_cartone(i), .5)
    if tipo == "spedizioni":
        stampante(a, "Banco", .55, .02, H, m, grig, bianco)
        scatola(a, "Banco", (.36, .26, .20), (-.05, -.03, H + .003), -6, 0, grafica="cartone_et1", peso=.9)
        bilancia(a, "Banco", -.58, .0, H, m, grig)
    if tipo == "ricevimento":
        monitor(a, "Banco", -.05, .10, H, 6, m, "schermo2")
        for k, (x, y, g) in enumerate(((.52, -.05, 9), (.54, -.04, -4))):
            a.add("Banco", box((.235, .320, .012), (x, y, H + .007 + k * .013), .002, 1, ("Z", g)), (blu, bianco)[k], .6)
        M = Matrix.Translation((-.55, -.10, H)) @ Matrix.Rotation(math.radians(-25), 4, "Z")  # lettore di codici sul supporto
        for o, q in ((box((.09, .10, .02), (0, .02, .01), .008, 2), m["nero"]), (box((.030, .045, .12), (0, .03, .075), .010, 2, ("X", 12)), giallo), (box((.062, .100, .042), (0, -.005, .145), .012, 3, ("X", -8)), m["nero"]), (box((.050, .003, .026), (0, -.056, .152), .001, 1), Mat("lente", "#5a1010", 0, .1))):
            a.add("Banco", trasforma(o, M), q)
    a.punto("PostoCiabatta", (.10, .12, .0), None, "Banco")
    a.tutto(ao_dist=.3, viste=[dict(az=-24, el=16), dict(az=12, el=24, su=(.2, 0, H + .15), r=.6)])


def stampante(a, nodo, x, y, z, m, grig, bianco):
    a.add(nodo, box((.24, .30, .15), (x, y, z + .080), .010, 3), m["nero"]); a.add(nodo, box((.20, .26, .02), (x, y + .01, z + .160), .008, 2), grig, .7)
    a.add(nodo, box((.13, .004, .012), (x, y - .151, z + .080), 0), m["acc"], .6); a.add(nodo, box((.105, .09, .0006), (x, y - .192, z + .072), 0, 1, ("X", 12)), bianco)
    a.add(nodo, box((.028, .003, .010), (x + .08, y - .1505, z + .125), .001, 1), Mat("led", "#2cae55", 0, .2, sporco=0))


def bilancia(a, nodo, x, y, z, m, grig):
    a.add(nodo, box((.36, .34, .045), (x, y, z + .028), .006, 2), m["nero"], .7); a.add(nodo, box((.34, .32, .008), (x, y, z + .056), .003, 2), m["acc"], .7)
    a.add(nodo, box((.17, .05, .055), (x, y - .185, z + .034), .006, 2, ("X", -20)), grig, .8); a.add(nodo, box((.09, .003, .024), (x - .02, y - .212, z + .042), 0, 1, ("X", -20)), Mat("lcd", "#5e6f52", 0, .15, sporco=0))


TUTTI = {}
for t_ in CIAB:
    TUTTI["ciabatta" + t_] = lambda t=t_: ciabatta(t); TUTTI["ciabatta" + t_ + "b"] = lambda t=t_: ciabatta(t, "Bruciata")
    TUTTI["scatoloni" + t_] = lambda t=t_: scatoloni(t); TUTTI["scatoloni" + t_ + "b"] = lambda t=t_: scatoloni(t, True)
TUTTI["ciabattaAs"] = lambda: ciabatta("A", "Sovraccarica")
def scatola_sola(k=0):
    """Una scatola chiusa, da prendere e spostare. Origine a terra, al centro."""
    pulisci(); a = Asset("Scatola_" + "AB"[k], 512); dim = ((.45, .35, .30), (.38, .30, .24))[k]; a.nodo("Scatola"); scatola(a, "Scatola", dim, (0, 0, 0), 0, k * 2, {}, False, "cartone_et%d" % (k + 1))
    for s, n in ((-1, "Presa_Sinistra"), (1, "Presa_Destra")): a.punto(n, (s * dim[0] / 2, 0, dim[2] / 2), None, "Scatola")
    a.tutto(ao_dist=.1, viste=[dict(az=-28, el=22)])


TUTTI["scatola"] = lambda: scatola_sola(0); TUTTI["scatola2"] = lambda: scatola_sola(1)
TUTTI["banco"] = banco
TUTTI["banco_etichette"] = lambda: banco("Banco_Etichette", 1.6, .8, "spedizioni")
TUTTI["banco_ricevimento"] = lambda: banco("Banco_Ricevimento", 1.6, .8, "ricevimento")
if __name__ == "__main__":
    for q in sys.argv[1:] or TUTTI: TUTTI[q]()
