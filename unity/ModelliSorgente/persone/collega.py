import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from persona import *
import vedi, veste
OUT = os.environ.get("QZ_USCITA", "/home/user/lav/out"); T = int(os.environ.get("QZ_TEX", 2048)); BASE = dict(eta=.28, razza="caucasian", sesso="male", forme={"head/head-square": .25, "nose/nose-hump-incr": .3, "chin/chin-width-incr": .25, "nose/nose-width2-incr": .2, "stomach/stomach-tone-decr": .3},
            pelle="skin_middleage_caucasian_male_bare.jpg", capelli=("hair_short04", "hair_short04.png", "#2b1f17"), sopr="eyebrow009", barba=.55, occhi="eyes_brown.png", camicia="#27364f", calzoni="#3a3d42", casco="#e9e9e4", nome="CONTI", coda=False)
VAR = {"Collega": {},
       "Collega_Rossi": dict(eta=.72, forme={"head/head-round": .4, "nose/nose-width2-incr": .5, "stomach/stomach-tone-decr": .8, "stomach/stomach-pregnant-incr": .25, "cheek/l-cheek-volume-incr": .15, "cheek/r-cheek-volume-incr": .15}, pelle="skin_old_caucasian_male.jpg", capelli=("hair_short04", "hair_short04.png", "#7d7a75"), sopr="eyebrow010", barba=.75, occhi="eyes_blue.png", camicia="#3f4a3c", calzoni="#33363b", nome="ROSSI"),
       "Collega_Bianchi": dict(eta=.15, sesso="female", forme={"head/head-oval": .4}, pelle="skin_young_caucasian_female.jpg", capelli=("hair_short02", "hair_short02.png", "#4a2f1c"), sopr="eyebrow001", barba=0., occhi="eyes_green.png", camicia="#5a5f66", calzoni="#2c3340", nome="BIANCHI", coda=True, collo=.028),
       "Collega_Ferrari": dict(eta=.1, razza="african", forme={"head/head-rectangular": .3}, pelle="skin_young_african_male.jpg", capelli=("hair_short04", "hair_short04.png", "#120d0b"), sopr="eyebrow002", barba=.35, occhi="eyes_darkbrown.png", camicia="#6b2f2a", calzoni="#3a3d42", casco="#e9e9e4", nome="FERRARI")}

def costruisci(V):
    f = {**ETA(V['eta'], V['razza'], V['sesso']), **FORMA(V['eta'], V['sesso']), **V['forme'], "ears/l-ear-wing-decr": .5, "ears/r-ear-wing-decr": .5}
    c = pz.Corpo(f, ESPR); q = quote(c)
    ab = pz.da_abito(c, "outfit_male_casualsuit01", "abito"); print("abito", len(ab.tri))
    # via le scarpe disegnate sull'abito: si usano quelle vere
    comp = ab.pos[ab.tri].mean(1); caviglia = c.ossa["LeftFoot"]["testa"][1]
    O = c.ossa; sp, br = O["LeftArm"]["testa"], O["LeftForeArm"]["testa"]; dir_ = (br - sp) / np.linalg.norm(br - sp)
    ab.nor = ab.normali()
    lim = sp[0] + .075; fo = c.W[:, c.nomi.index("LeftForeArm")] + c.W[:, c.nomi.index("RightForeArm")]; hd = c.W[:, c.nomi.index("Head")]
    t = np.zeros(len(c.pos), bool); t[:13380] = True; t &= (c.metri[:, 1] > O["LeftUpLeg"]["testa"][1] - .10) & (c.metri[:, 1] < O["Neck"]["testa"][1] + .07) & (np.abs(c.metri[:, 0]) < lim) & (fo < .05) & (hd < .3)
    co = pz.da_corpo(c, "x", t); fa_ = ab.W[:, c.nomi.index("LeftForeArm")] + ab.W[:, c.nomi.index("RightForeArm")]
    k = (np.abs(ab.pos[:, 0]) < lim) & (fa_ < .05) & (ab.pos[:, 1] > O["LeftUpLeg"]["testa"][1] - .10) & (ab.pos[:, 1] < O["Neck"]["testa"][1] + .005); v, fc = veste.involucro([(co.pos, co.tri), (ab.pos, ab.tri[k[ab.tri].all(1)])], .008)
    base = (v, fc, veste.pesi(v, c.metri[:13380][hd[:13380] < .3], c.W[:13380][hd[:13380] < .3]))
    col = O["Neck"]["testa"]; tagli = [((0, O["LeftUpLeg"]["testa"][1] - .005, 0), (0, -1, 0)), ((0, col[1] + .012 + V.get("collo", 0), col[2]), (0, 1, .42))]
    for s in (1, -1): tagli += [((s * (sp[0] + .008), sp[1], sp[2]), (s * 1., -.10, 0), sp[1] - .16)]
    gil = pz.guscio(c, "gilet", None, tagli, .008, spess=.007, base=base, piani=[((0, 0, sp[2]), (0, 0, 1))], cuciture=lambda e: len(e.link_faces) == 2 and (e.link_faces[0].calc_center_median().z > sp[2]) != (e.link_faces[1].calc_center_median().z > sp[2]))
    for l in ("Left", "Right"):       # il gilet non segue le braccia: cede appena alla spalla
        for k in ("Arm", "ForeArm"): i, j, w = c.nomi.index(l + k), c.nomi.index(l + "Shoulder"), gil.W[:, c.nomi.index(l + k)].copy(); gil.W[:, j] += w * .75; gil.W[:, c.nomi.index("Spine2")] += w * .25; gil.W[:, i] = 0
        for k in ("Head", "Neck"): i = c.nomi.index(k); gil.W[:, c.nomi.index("Spine2")] += gil.W[:, i]; gil.W[:, i] = 0
        for k in ("UpLeg",): i = c.nomi.index(l + k); gil.W[:, c.nomi.index("Hips")] += gil.W[:, i] * .8; gil.W[:, i] *= .2
    print("gilet", len(gil.tri), gil.pos.min(0), gil.pos.max(0))
    te = testa(c, 3200, cima=q["occhi"] + .085); ma = mani(c, 1400); oc = occhi(c)
    sc = pz.da_abito(c, "shoes_shoes01", "scarpe"); oy = np.array([ab.pos[(ab.pos[:, 0] * x > 0) & (ab.W[:, c.nomi.index(l + 'Foot')] + ab.W[:, c.nomi.index(l + 'Leg')] > .3)][:, 1].min() for x, l in ((1, 'Left'), (-1, 'Right'))]).mean(); print('orlo', oy, 'scarpe', sc.pos[:, 1].min(), sc.pos[:, 1].max()); sc = sc.tieni((sc.pos[sc.tri][..., 1] < oy + .03).any(1)); sc = sc.riduci(900)
    ca, fa = casco_lavoro(c); gil.nor = gil.normali(); g2 = gil.riduci(1700)
    # sotto il gilet la camicia non si vede
    nascondi(ab, gil); a2 = ab.riduci(3000)
    P = [te, ma, oc, a2, g2, sc, ca, fa] + ([coda(c, q)] if V['coda'] else [])
    for p, d in zip(P, (2.3, 1.2, 2.0, .85, .95, .8, 1.1, .5, .8)): p.dens = d
    return c, P

def colori(c, V):
    q = quote(c); O = c.ossa; T1 = immagine(TX + "outfit_male_casualsuit01.jpg"); S1 = immagine(TX + "outfit_shoes01.jpg"); E1 = immagine(TX + V["occhi"])
    def abito(p, r):
        s = campiona(T1, r["src"])[:, :3]; L = s.mean(1); cam = sfuma(s[:, 2] - s[:, 0], .10, .16); cam = np.where(r["pos"][:, 1] < O["Hips"]["testa"][1] - .03, 0, cam)
        cuoio = sfuma(L, .16, .10) * (np.abs(r["pos"][:, 1] - O["Hips"]["testa"][1] - .06) < .06)
        a, h = stoffa(r["pos"], V["camicia"], .10); b, h2 = stoffa(r["pos"], V["calzoni"], .16, 4); 
        col_ = misto(b * (L / .30)[:, None] ** .9, a * (L / .36)[:, None] ** .8, cam); po = rumore(r["pos"], 9, 4, 8)
        col_ = misto(col_, lin("#8d8576"), sfuma(po, .56, .85) * .22 * sfuma(r["pos"][:, 1], .75 + r["pos"][:, 1].min(), r["pos"][:, 1].min()))
        return dict(col=np.clip(misto(col_, lin("#241c17"), cuoio), 0, 1), ruv=.88 - cuoio * .4, met=0, alt=h, fn=1.1)
    def gilet(p, r):
        x = r["pos"]; b = dist_orlo(p, r); y0 = O["LeftUpLeg"]["testa"][1]; col_, h = stoffa(x, "#d3e60a", .05, 2, 900); h *= 1.5
        petto = O["Spine2"]["testa"][1]; arg = np.zeros(len(x))
        for yc in (y0 + .115, y0 + .245): arg = np.maximum(arg, sfuma(np.abs(x[:, 1] - yc), .0258, .0244))
        su = (np.abs(np.abs(x[:, 0]) - .098) < .025) & (x[:, 1] > y0 + .245); arg = np.maximum(arg, su * 1.)
        cuci = np.zeros(len(x))
        for yc in (y0 + .115, y0 + .245): cuci = np.maximum(cuci, np.abs(np.abs(x[:, 1] - yc) - .0262) < .0012)
        col_ = misto(col_, rifrangente(x), arg); h = h + arg * .0007 - cuci * .0005
        av = x[:, 2] > 0; zip_ = av & (np.abs(x[:, 0]) < .0075); den = (np.sin(x[:, 1] * 2 * math.pi / .004) > 0) & (np.abs(x[:, 0]) < .0035)
        col_ = misto(col_, lin("#2a2d2c"), zip_ * 1.); col_ = misto(col_, lin("#8b8f92"), (zip_ & den) * 1.); h += zip_ * .0008 + (zip_ & den) * .0006
        orlo = sfuma(b, .0125, .0110); col_ = misto(col_, lin("#33383a"), orlo); h += orlo * .001 
        n = rumore(x * np.array([1, .35, 1]), 22, 3, 6); h += (n - .5) * .010
        sp_ = rumore(x, 11, 4, 3); col_ = misto(col_, col_ * np.array([.72, .70, .62]), sfuma(sp_, .55, .8) * .45)
        # nome: cartellino sul petto e scritta grande sulla schiena
        for vs, cx, cy, W_, H_, al in ((1, .098, y0 + .345, .105, .030, .0165), (-1, 0, y0 + .345, .285, .075, .046)):
            sd = x[:, 2] * vs > 0; xx = x[:, 0] * vs; tg = (np.maximum(np.abs(xx - cx) - W_ / 2, np.abs(x[:, 1] - cy) - H_ / 2) < 0) & sd; bo = tg & (np.maximum(np.abs(xx - cx) - W_ / 2, np.abs(x[:, 1] - cy) - H_ / 2) > -.0016)
            t = scritta(xx, x[:, 1], V["nome"], al, cx, cy, W_ - .012) * tg; col_ = misto(col_, lin("#eceae2"), tg * 1.); col_ = misto(col_, lin("#17191b"), np.maximum(t, bo * .75)); arg = np.where(tg, 0, arg); h = np.where(tg, .0006, h)
        return dict(col=col_, ruv=np.where((arg > .5) & (orlo < .5), .42, .82), met=0, alt=h)
    def casco(p, r):
        n = rumore(r["pos"], 60, 4, 1); g = rumore(r["pos"], 700, 1, 2); int_ = (r["nor"][:, 1] < -.35) & (r["pos"][:, 1] > q["occhi"] + .055); base = lin(V["casco"]) * (1 - .07 * sfuma(n, .5, .8))[:, None]
        gr = sfuma(rumore(r["pos"] * np.array([1, 4, 1]), 90, 2, 7), .70, .78) * .25; base = misto(base, lin("#a7a59c"), gr)
        return dict(col=base, ruv=.34 + (n - .5) * .2, met=0, alt=(g - .5) * .00004)
    fas = lambda p, r: dict(col=stoffa(r["pos"], "#2b2d30")[0], ruv=np.full(len(r["i"]), .8), met=0, alt=None)
    def scarpe(p, r):
        s = campiona(S1, r["src"])[:, :3]; L = s.mean(1); suola = sfuma(r["pos"][:, 1], r["pos"][:, 1].min() + .026, r["pos"][:, 1].min() + .020); n = rumore(r["pos"], 40, 4, 3)
        k = misto(lin("#3b2a1f") * (L / .33)[:, None], lin("#191919") * (.8 + .5 * n)[:, None], suola); k = misto(k, lin("#8d8576"), sfuma(n, .55, .85) * .3); return dict(col=np.clip(k, 0, 1), ruv=.55 + suola * .3 + (n - .5) * .2, met=0, alt=(rumore(r["pos"], 800, 2) - .5) * .0003)
    occ = lambda p, r: dict(col=(lambda s_: (s_ * .5 + s_.mean(1, keepdims=True) * .5) * .95)(campiona(E1, r["src"])[:, :3]), ruv=np.full(len(r["i"]), .12), met=0, alt=None)
    pel = lambda t: (lambda p, r: pelle(c, r, V["pelle"], V["capelli"], V["sopr"], V["barba"], testa_=t))
    def codino(p, r): x = r["pos"]; n = rumore(x * np.array([1, .06, 1]), 420, 3, 2); return dict(col=lin(V["capelli"][2]) * (.55 + .95 * n)[:, None], ruv=.55, met=0, alt=(n - .5) * .0016)
    return dict(testa=pel(True), mani=pel(False), occhi=occ, abito=abito, gilet=gilet, scarpe=scarpe, casco=casco, fascia=fas, coda=codino)

if __name__ == "__main__":
    NOME = sys.argv[1] if len(sys.argv) > 1 else "Collega"; V = {**BASE, **VAR[NOME]}
    vedi.nuova(); c, P = costruisci(V); print("tri", {p.nome: len(p.tri) for p in P}, sum(len(p.tri) for p in P))
    tex.impacca(P, T); f, pieno = componi(c, P, T, colori(c, V), {"abito": "outfit_male_casualsuit01_normal.jpg", "scarpe": "outfit_shoes01_normal.jpg"}, NOME, f"{OUT}/{NOME}"); print("riempito", round(pieno, 2), {p.nome: round(p.mm, 2) for p in P})
    import pickle; pickle.dump((c, P), open(f"{OUT}/{NOME}.pkl", "wb"))
