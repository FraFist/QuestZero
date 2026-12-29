"""Vigili del Fuoco: completo antifiamma, casco a guscio, guanti, stivali, autorespiratore. python vigile.py Nome"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from persona import *
import vedi, veste
OUT = os.environ.get("QZ_USCITA", "/home/user/lav/out"); T = int(os.environ.get("QZ_TEX", 2048))
BASE = dict(eta=.2, razza="caucasian", sesso="male", forme={"head/head-square": .3}, pelle="skin_young_caucasian_male2_bare.jpg", capelli=("hair_short04", "hair_short04.png", "#3a2616"), sopr="eyebrow010", barba=.4, occhi="eyes_brown.png", casco="#17181a", bombola=True, radio=False)
VAR = {"Vigile_Caposquadra": dict(eta=.6, forme={"head/head-square": .5, "nose/nose-hump-incr": .4, "chin/chin-width-incr": .4}, pelle="skin_middleage_caucasian_male_bare.jpg", capelli=("hair_short04", "hair_short04.png", "#4c4845"), sopr="eyebrow009", barba=1.0, occhi="eyes_grey.png", casco="#a3110f", bombola=False, radio=True),
       "Vigile_A": {},
       "Vigile_B": dict(eta=.3, forme={"head/head-oval": .5, "nose/nose-width2-incr": .3}, pelle="skin_middleage_asian_male_bare.jpg", capelli=("hair_short04", "hair_short04.png", "#15100d"), sopr="eyebrow002", barba=.7, occhi="eyes_darkbrown.png")}


def casco_vvf(c, n=44):
    q = quote(c); e, cz = q["occhi"], q["cz"]; yr = e + .050; a, b = q["semi_w"] + .034, q["semi_l"] + .030; H = q["cima"] + .040 - yr
    T_ = [2 * math.pi * i / n for i in range(n)]
    def giu(t):         # quota del bordo: alta sul viso, copre orecchie e nuca
        g = abs(math.degrees(math.atan2(math.sin(t), math.cos(t)))); k = np.clip((g - 48) / 26, 0, 1); k = k * k * (3 - 2 * k); return (e + .034) * (1 - k) + (e - .078 - .012 * np.clip((g - 110) / 70, 0, 1)) * k
    def cresta(t, f):   # nervatura centrale larga, tipica dei caschi a guscio
        x = math.sin(t) * (a) * math.cos(f) ** .6; return .010 * (lambda k: k * k * (3 - 2 * k))(np.clip((.040 - abs(x)) / .024, 0, 1)) * (lambda k: k * k * (3 - 2 * k))(np.clip((f - .15) / .45, 0, 1))
    def muro(t, s, d=0.):
        y = giu(t) * (1 - s) + yr * s; k = 1 - .035 * (1 - s) * (yr - giu(t)) / .13 * (1 if math.cos(t) < .2 else 0); return Vector((math.sin(t) * (a + d) * k, y, cz + math.cos(t) * (b + d) * k))
    def cupola(t, f, d=0.):
        r = math.cos(f) ** .60; return Vector((math.sin(t) * (a + d) * r, yr + math.sin(f) ** 1.08 * (H + d) + (cresta(t, f) if d == 0 else 0), cz + math.cos(t) * (b + d) * r))
    bm = bmesh.new(); F = [.10, .22, .36, .50, .66, .82, .98, 1.13, 1.27, 1.39, 1.49]
    R = [[muro(t, 0, -.012) for t in T_], [muro(t, 0, .002) for t in T_], [muro(t, .05, .0065) + Vector((0, .002, 0)) for t in T_], [muro(t, .16, .0055) for t in T_], [muro(t, .21, .0) for t in T_], [muro(t, .6) for t in T_], [muro(t, 1.) for t in T_]] + [[cupola(t, f) for t in T_] for f in F]
    _an = __import__("persona")._anelli; _an(bm, R); fo = bm.faces[:]; bmesh.ops.recalc_face_normals(bm, faces=fo); bm.faces.ensure_lookup_table()
    def verso(fs, segno):
        bm.normal_update(); k = sum(f.normal.dot(f.calc_center_median() - Vector((0, yr, cz))) * f.calc_area() for f in fs) * segno
        if k < 0: bmesh.ops.reverse_faces(bm, faces=fs)
    verso(fo, 1)
    _an(bm, [[muro(t, 0, -.012) for t in T_], [muro(t, 1, -.010) for t in T_], [cupola(t, .6, -.012) for t in T_], [cupola(t, 1.2, -.012) for t in T_]][::1])
    nu = [f for f in bm.faces if f not in set(fo)]; bmesh.ops.recalc_face_normals(bm, faces=nu); verso(nu, -1); pre = set(bm.faces)
    # mascherina sopra la fronte e perni laterali della visiera
    m_ = [math.radians(g) for g in np.linspace(-50, 50, 13)]; rr = [[bm.verts.new(cupola(t, .10 + k, .0) + Vector((math.sin(t), 0, math.cos(t))) * s) for t in m_] for k, s in ((-.09, .004), (-.05, .0095), (.17, .0085), (.23, .001))]
    for u, v in zip(rr, rr[1:]):
        for i in range(12): bm.faces.new((u[i], u[i + 1], v[i + 1], v[i]))
    nu = [f for f in bm.faces if f not in pre]; bmesh.ops.recalc_face_normals(bm, faces=nu); verso(nu, 1)
    me = bpy.data.meshes.new("casco"); bm.normal_update(); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("casco", me); bpy.context.collection.objects.link(o)
    for s in (1, -1):
        bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=.019, depth=.012, location=(s * (a + .003), e + .018, cz + .012), rotation=(0, math.pi / 2, 0))
    ob = [o] + [x for x in bpy.context.collection.objects if x.name.startswith("Cylinder")]
    P = pz.da_oggetti("casco", ob, {"Head": 1}, c.nomi, dens=1.1); P.liscio = 40; P.nor = nor_spigoli(P, 45); P.quota = (yr, e, cz, a, b)
    # sottogola
    H_ = c.metri[:13380]; h = c.W[:13380, c.nomi.index("Head")] > .1; C = pz.da_corpo(c, "x", np.concatenate([h, np.zeros(len(c.pos) - 13380, bool)])); bv = BVHTree.FromPolygons(C.pos.tolist(), C.tri.tolist())
    bm = bmesh.new(); rg = []; cen = Vector((0, q["mento"] + .05, cz + .02))
    for i in range(23):
        u = math.pi * i / 22; p = Vector((math.cos(u) * .11, e - .055 - math.sin(u) * (e - .055 - q["mento"] + .03), cz + .012 + math.sin(u) ** 1.5 * .055)); d = (cen - p).normalized(); g = bv.ray_cast(p, d, .2); p = (g[0] if g[0] is not None else p) - d * .0035; av = Vector((0, 0, 1)); rg.append([p + av * .0085 - d * .001, p - av * .0085 - d * .001])
    vv = [[bm.verts.new(x) for x in r] for r in rg]
    for u, v in zip(vv, vv[1:]): bm.faces.new((u[0], u[1], v[1], v[0]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.0025); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o)
    S = pz.da_oggetti("sottogola", [o], {"Head": 1}, c.nomi, dens=.8); S.nor = S.normali(); return P, S


def nor_spigoli(P, ang):
    """Normali per vertice; i vertici sugli spigoli vivi vengono sdoppiati."""
    a = P.pos[P.tri]; fn = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]); ar = np.linalg.norm(fn, axis=1, keepdims=True); u = fn / np.maximum(ar, 1e-12)
    _, w = np.unique(np.round(P.pos, 5), axis=0, return_inverse=True); w = w.ravel(); at = {}
    for i, t in enumerate(P.tri):
        for k in range(3): at.setdefault(w[t[k]], []).append((i, k))
    N = np.zeros((len(P.tri), 3, 3)); co = math.cos(math.radians(ang))
    for v, L in at.items():
        f = [i for i, _ in L]; D = u[f] @ u[f].T > co
        for j, (i, k) in enumerate(L): N[i, k] = fn[np.array(f)[D[j]]].sum(0)
    N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-12); vi = P.tri.ravel(); key = np.concatenate([P.pos[vi], N.reshape(-1, 3)], 1).round(4); _, idx, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); s = vi[idx]
    P.pos, P.W = P.pos[s], P.W[s]; P.D = {k: v[s] for k, v in P.D.items()}; P.extra = {k: v[s] for k, v in P.extra.items()}; P.tri = inv.reshape(-1, 3); return N.reshape(-1, 3)[idx]


def _cil(r1, r2, h, pos, rot=(0, 0, 0), n=20, sm=0.):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r1, radius2=r2, depth=h, location=pos, rotation=rot); o = bpy.context.object
    if sm: m = o.modifiers.new("b", "BEVEL"); m.width = sm; m.segments = 3; m.limit_method = "ANGLE"; m.angle_limit = 1; bpy.ops.object.modifier_apply(modifier="b")
    return o
def _box(d, pos, sm=.004, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos, rotation=rot); o = bpy.context.object; o.scale = d; bpy.ops.object.transform_apply(location=False, rotation=False); m = o.modifiers.new("b", "BEVEL"); m.width = sm; m.segments = 2; bpy.ops.object.modifier_apply(modifier="b"); return o


def costruisci(V):
    f = {**ETA(V["eta"], V["razza"], V["sesso"]), **FORMA(V["eta"], V["sesso"]), **V["forme"], "ears/l-ear-wing-decr": .9, "ears/r-ear-wing-decr": .9}
    c = pz.Corpo(f, ESPR); q = quote(c); O = c.ossa; w = lambda *k: sum(c.W[:, c.nomi.index(x)] for x in k); corpo = np.arange(len(c.pos)) < 13380; y = c.metri[:, 1]; x = c.metri[:, 0]
    sp, go, po, nk, an = O["LeftArm"]["testa"], O["LeftForeArm"]["testa"], O["LeftHand"]["testa"], O["Neck"]["testa"], O["LeftUpLeg"]["testa"]; d = (po - go) / np.linalg.norm(po - go); nb = np.cross(go - sp, po - sp); nb /= np.linalg.norm(nb)
    mano_ = np.zeros(len(c.pos))
    for l in ("Left", "Right"): o = O[l + "Hand"]["testa"]; dd = o - O[l + "ForeArm"]["testa"]; dd /= np.linalg.norm(dd); mano_ = np.maximum(mano_, np.where(np.sign(x) == np.sign(o[0]), (c.metri - o) @ dd, -1) * (y > an[1] - .1))
    # giaccone
    pieghe = lambda p, k, s_: (rumore(p * np.array([1.6, 1, 1.6]), k, 2, s_) - .5) * .022
    k = corpo & (y > an[1] - .24) & (y < nk[1] + .11) & (c.W[:, c.nomi.index("Head")] < .5) & (mano_ < .05); B = pz.da_corpo(c, "b", k)
    g_ = lambda p: np.clip((nk[1] - .06 - p[:, 1]) / .1, 0, 1) * (.012 + pieghe(p, 13, 3))       # piu' largo sotto le spalle
    v, fc = veste.involucro([(B.pos, B.tri)], .016, chiudi=.028, liscio=.014, gonfia=g_); s = corpo & (c.W[:, c.nomi.index("Head")] < .5)
    base = (v, fc, veste.pesi(v, c.metri[s], c.W[s], .04)); sd = lambda t: (t[0], t[1], t[2])
    tg = [((0, an[1] - .125, 0), (0, -1, 0)), ((0, nk[1] + .058, nk[2]), (0, 1, .34))]; pn = []; spy = sp[1] - .20
    for s in (1, -1):
        m = np.array([s, 1, 1]); tg.append((tuple((po + d * .018) * m), tuple(d * m), po[1] - .15)); pn += [(tuple((sp + [.012, 0, 0]) * m), (s, -.10, 0), lambda p, s=s: p.y > spy and p.x * s > .05), (tuple(sp * m), tuple(nb * m), lambda p, s=s: p.x * s > sp[0] + .012 - .1 * (sp[1] - p.y) * -1 * 0 and p.y > po[1] - .2)]
    pn.append(((0, 0, sp[2]), (0, 0, 1), lambda p: abs(p.x) < sp[0] + .06))
    def eti(p):
        s = 1 if p.x > 0 else -1; q_ = np.array([p.x * s, p.y, p.z])
        if p.y > spy and (q_[0] - sp[0] - .012) - .10 * (p.y - sp[1]) > 0: return (s, (q_ - sp) @ nb > 0)
        return (0, p.z > sp[2])
    cu = lambda et: (lambda e: len(e.link_faces) == 2 and et(e.link_faces[0].calc_center_median()) != et(e.link_faces[1].calc_center_median()))
    gi = pz.guscio(c, "giacca", None, tg, 0, spess=.010, base=base, piani=pn, cuciture=cu(eti)); iw = lambda k: c.nomi.index(k)
    for h in ("Head",): gi.W[:, iw("Neck")] += gi.W[:, iw(h)]; gi.W[:, iw(h)] = 0
    gi.W[:, iw("Spine2")] += gi.W[:, iw("Neck")] * .6; gi.W[:, iw("Neck")] *= .4
    for l in ("Left", "Right"): gi.W[:, iw(l + "ForeArm")] += gi.W[:, iw(l + "Hand")]; gi.W[:, iw(l + "Hand")] = 0; gi.W[:, iw("Hips")] += gi.W[:, iw(l + "UpLeg")] * .45; gi.W[:, iw(l + "UpLeg")] *= .55
    gi.extra["braccio"] = gi.W[:, [iw(l + a) for l in ("Left", "Right") for a in ("Arm", "ForeArm")]].sum(1)
    # pantaloni
    ca_, gn = O["LeftFoot"]["testa"], O["LeftLeg"]["testa"]; k = corpo & (y > ca_[1] - .05) & (y < an[1] + .10) & (w("LeftForeArm", "RightForeArm", "LeftHand", "RightHand", "LeftArm", "RightArm") < .1) & (mano_ < .01); B = pz.da_corpo(c, "b", k)
    sc0 = pz.da_abito(c, "shoes_shoes01", "stivali"); g_ = lambda p: .006 + pieghe(p, 13, 4) + .016 * np.clip((gn[1] + .15 - p[:, 1]) / .30, 0, 1)
    kk = sc0.pos[:, 1] > ca_[1] - .03; v, fc = veste.involucro([(B.pos, B.tri), (sc0.pos, sc0.tri[kk[sc0.tri].all(1)])], .014, chiudi=.012, liscio=.012, gonfia=g_, assi=(1,)); s = corpo & (np.abs(x) < .3); nz = np.cross([1, 0, 0], ca_ - an); nz /= np.linalg.norm(nz)
    base = (v, fc, veste.pesi(v, c.metri[s], c.W[s], .03)); pa = pz.guscio(c, "pantaloni", None, [((0, ca_[1] - .004, 0), (0, -1, 0)), ((0, an[1] + .02, 0), (0, 1, 0))], 0, spess=.008, base=base, piani=[(tuple(an), tuple(nz)), ((0, 0, 0), (1, 0, 0))], cuciture=cu(lambda p: ((np.array(p) - an) @ nz > 0, p.x > 0)))
    te = testa(c, 2300, cima=q["occhi"] + .075); ma = mani(c, 1300, da=.03); ma.pos = ma.pos + ma.nor * .0028; ma.nome = "guanti"; oc = occhi(c); sc = sc0.riduci(900)
    ca, so = casco_vvf(c); P = [te, ma, oc, gi.riduci(2700), pa.riduci(1500), sc, ca, so]; D = [2.3, .9, 2.0, .95, .75, .7, 1.0, .5]
    bk = c.metri[corpo & (np.abs(x) < .1)][:, 2].min()
    if V["bombola"]:
        yb = sp[1] - .24; zb = bk - .125
        ob = [_box((.24, .52, .022), (0, yb + .02, bk - .040), .008), _cil(.074, .074, .40, (0, yb, zb), (math.pi / 2, 0, 0), 24), _cil(.074, .030, .060, (0, yb - .23, zb), (math.pi / 2, 0, 0), 24), _cil(.030, .074, .055, (0, yb + .2275, zb), (math.pi / 2, 0, 0), 24), _cil(.017, .017, .06, (0, yb - .285, zb), (math.pi / 2, 0, 0), 12), _cil(.021, .021, .05, (.035, yb - .295, zb), (0, math.pi / 2, 0), 12),
              _box((.165, .030, .16), (0, yb + .09, zb + .012), .006), _box((.165, .030, .16), (0, yb - .10, zb + .012), .006)]
        b = pz.da_oggetti("bombola", ob, {"Spine2": .8, "Spine1": .2}, c.nomi); b.nor = nor_spigoli(b, 40); b.centro = (yb, zb); P.append(b); D.append(.75)
    if V["radio"]:
        r = pz.da_oggetti("radio", [_box((.052, .098, .032), (0, 0, 0), .005), _cil(.006, .004, .09, (-.016, .09, 0), (-math.pi / 2, 0, 0), 8), _cil(.007, .007, .012, (.014, .054, 0), (-math.pi / 2, 0, 0), 10)], {"Spine2": 1}, c.nomi)
        t = BVHTree.FromPolygons(gi.pos.tolist(), gi.tri.tolist()); g = t.ray_cast(Vector((.105, sp[1] - .10, .5)), Vector((0, 0, -1))); r.pos = r.pos + np.array(g[0]) + [0, 0, .014]; r.nor = nor_spigoli(r, 40); P.append(r); D.append(.8)
    for p, e in zip(P, D): p.dens = e
    return c, P


def colori(c, V):
    q = quote(c); O = c.ossa; sp, go, po, an, gn, ca_ = (O[k]["testa"] for k in ("LeftArm", "LeftForeArm", "LeftHand", "LeftUpLeg", "LeftLeg", "LeftFoot")); S1 = immagine(TX + "outfit_shoes01.jpg"); E1 = immagine(TX + V["occhi"]); BLU = "#1d2331"
    def banda(col, h, s, k):        # nastro giallo-argento-giallo
        g = k * sfuma(np.abs(s), .0375, .0363); a = k * sfuma(np.abs(s), .0125, .0117); return g, a
    def tuta(x, seme):
        col, h = stoffa(x, BLU, .16, seme, 1000); a = np.sin((x[:, 0] + x[:, 2]) * 1500) * np.sin(x[:, 1] * 1500); n = rumore(x * np.array([1, .5, 1]), 17, 4, seme + 5); return col * (1 + .05 * a)[:, None], h * 1.2 + (n - .5) * .013
    def finisci(x, col, h, G, A, seme):
        col = misto(col, stoffa(x, "#d6dd12", .05, 3)[0], G); col = misto(col, rifrangente(x), A); h = h + G * .0009
        sp_ = rumore(x, 10, 5, seme + 8); return misto(col, col * .55 + lin("#6d6455") * .10, sfuma(sp_, .55, .85) * .5), h, np.where(A > .5, .40, .84)
    def giacca(p, r):
        x = r["pos"]; m = x * np.array([1, 1, 1.]); m[:, 0] = np.abs(m[:, 0]); br = r["braccio"] > .55; col, h = tuta(x, 1); L1, L2 = np.linalg.norm(go - sp), np.linalg.norm(po - go); d1, d2 = (go - sp) / L1, (po - go) / L2
        t = np.where((m - go) @ d2 > 0, L1 + (m - go) @ d2, (m - sp) @ d1); G = np.zeros(len(x)); A = np.zeros(len(x))
        for s, k in ((t - L1 * .62, br), (t - L1 - L2 * .66, br), (x[:, 1] - (sp[1] - .205), ~br), (x[:, 1] - (an[1] - .055), ~br)): g, a = banda(col, h, s, k * 1.); G, A = np.maximum(G, g), np.maximum(A, a)
        cuc = np.zeros(len(x)); av = (x[:, 2] > sp[2]) & ~br
        def tasca(cx, cy, w_, h_, pat=.045):
            nonlocal h, cuc, col
            e = np.maximum(np.abs(m[:, 0] - cx) - w_ / 2, np.abs(x[:, 1] - cy) - h_ / 2); k = av & (e < 0); h = h + k * .0022 * sfuma(-e, 0, .004); cuc = np.maximum(cuc, (av & (np.abs(e + .005) < .0009)) * 1.); y_ = cy + h_ / 2 - pat; h = h + (k & (x[:, 1] > y_)) * .0014; cuc = np.maximum(cuc, (k & (np.abs(x[:, 1] - y_ - .004) < .0009)) * 1.)
        tasca(.115, an[1] + .055, .135, .125)
        k = av & (np.abs(x[:, 0] - .012) < .032); h = h + k * .0028; cuc = np.maximum(cuc, (av & (np.abs(np.abs(x[:, 0] - .012) - .027) < .0009)) * 1.)
        sm = sfuma(x[:, 1], sp[1] + .012, sp[1] + .020) * (~br) * sfuma(m[:, 0], .07, .075); 
        k = (~br) & (x[:, 2] < sp[2]); s_ = -x[:, 0]; tx = (scritta(s_, x[:, 1], "VIGILI DEL FUOCO", .030, 0, an[1] + .045) if V["bombola"] else np.maximum(scritta(s_, x[:, 1], "VIGILI", .040, 0, sp[1] - .065), scritta(s_, x[:, 1], "DEL FUOCO", .040, 0, sp[1] - .120))) * k
        col, h, ruv = finisci(x, col, h, G, A, 1); col = misto(col, lin("#cfd3d4"), tx * .95); ruv = np.where(tx > .5, .45, ruv); h = h - cuc * .0006; col = col * (1 - .35 * cuc)[:, None]
        if V["bombola"]:             # spallacci e cinghia dell'autorespiratore
            nas = (av & (np.abs(m[:, 0] - .098 - .02 * np.sin((sp[1] - x[:, 1]) * 6)) < .024) & (x[:, 1] > an[1] + .14)) | (~br & (np.abs(m[:, 0] - .098) < .024) & (x[:, 2] <= sp[2]) & (x[:, 1] > sp[1] - .05)) | (~br & (np.abs(x[:, 1] - an[1] - .135) < .024))
            nc, nh = stoffa(x, "#0d0e10", .1, 9, 700); col = misto(col, nc, nas * 1.); h = h + nas * .004; ruv = np.where(nas, .75, ruv); f = av & (np.abs(x[:, 1] - an[1] - .135) < .03) & (np.abs(x[:, 0]) < .034); col = misto(col, lin("#2b2d31"), f * 1.); h = h + f * .004; ruv = np.where(f, .4, ruv)
        b = dist_orlo(p, r); o_ = sfuma(b, .020, .018); cu = np.abs(b - .019) < .0009; col = misto(col, col * .8, o_); h = h + o_ * .0008 - cu * .0006
        return dict(col=col, ruv=ruv, met=0, alt=h)
    def pantaloni(p, r):
        x = r["pos"]; m = x.copy(); m[:, 0] = np.abs(m[:, 0]); col, h = tuta(x, 2); G = np.zeros(len(x)); A = np.zeros(len(x))
        for yc in (gn[1] - .115,): g, a = banda(col, h, x[:, 1] - yc, 1.); G, A = np.maximum(G, g), np.maximum(A, a)
        zg = gn[2] + (x[:, 1] - gn[1]) * 0; e = np.maximum(np.abs(m[:, 0] - gn[0]) - .062, np.abs(x[:, 1] - gn[1] - .02) - .105); k = (x[:, 2] > zg) * sfuma(e, .002, 0); nc, nh = stoffa(x, "#141518", .1, 4, 500); col = misto(col, nc, k); h = h + k * .002; cu = (x[:, 2] > zg) & (np.abs(e + .006) < .0009); col = col * (1 - .3 * cu)[:, None]; h -= cu * .0006
        e = np.maximum(np.abs(x[:, 2] - an[2] + .0) - .075, np.abs(x[:, 1] - an[1] + .235) - .09); k = (m[:, 0] > an[0] + .05) & (e < 0); h = h + k * .0024 * sfuma(-e, 0, .004)
        col, h, ruv = finisci(x, col, h, G, A, 2); po_ = sfuma(x[:, 1], ca_[1] + .16, ca_[1] + .04) * rumore(x, 20, 4, 6); col = misto(col, lin("#7a7060"), po_ * .4); return dict(col=col, ruv=ruv, met=0, alt=h)
    def casco(p, r):
        x = r["pos"]; yr, e, cz, a, b = p.quota; n = rumore(x, 60, 4, 1); inn = ((x[:, 0] / (a - .004)) ** 2 + ((x[:, 2] - cz) / (b - .004)) ** 2 < 1) & ((r["nor"] * (x - np.array([0, yr, cz]))).sum(1) < 0); col = np.tile(lin(V["casco"]), (len(x), 1)) * (1 - .12 * sfuma(n, .5, .85))[:, None]
        g = np.abs(np.degrees(np.arctan2(x[:, 0], x[:, 2] - cz))); h = (rumore(x, 700, 1, 2) - .5) * .00004; ruv = .24 + (n - .5) * .16
        st = (g > 78) & (g < 168) & (np.abs(x[:, 1] - (yr + .012 - .0002 * (g - 78))) < .010) ; col = misto(col, rifrangente(x), st * 1.); ruv = np.where(st, .4, ruv)
        ma_ = (g < 53) & (np.abs(x[:, 1] - yr - .013) < .032) & (((x[:, 0] / (a + .0045)) ** 2 + ((x[:, 2] - cz) / (b + .0045)) ** 2) > .985); col = misto(col, lin("#33363a"), ma_ * 1.); 
        pe = (np.abs(x[:, 0]) > a + .0045) & (np.hypot(x[:, 1] - e - .018, x[:, 2] - cz - .012) < .0205); col = misto(col, lin("#0e0f10"), pe * 1.); ruv = np.where(pe, .5, ruv)
        col = misto(col, lin("#101113"), inn * 1.); ruv = np.where(inn, .85, ruv); return dict(col=col, ruv=ruv, met=0, alt=h)
    def guanti(p, r):
        x = r["pos"]; n = rumore(x, 60, 4, 2); col, h = stoffa(x, "#20242c", .15, 3, 900); pal = sfuma((r["nor"] * np.array([0, -1, 0.])).sum(1), .05, .25); c2, h2 = stoffa(x, "#5d5648", .15, 7, 500); return dict(col=misto(col, c2, pal * .85), ruv=.82, met=0, alt=h + (n - .5) * .002)
    def stivali(p, r):
        s = campiona(S1, r["src"])[:, :3]; L = s.mean(1); y0 = r["pos"][:, 1].min(); su = sfuma(r["pos"][:, 1], y0 + .026, y0 + .020); n = rumore(r["pos"], 40, 4, 3); k = lin("#1b1c1e") * (.6 + .5 * L / .33)[:, None]; k = misto(k, lin("#c9b514"), (np.abs(r["pos"][:, 1] - y0 - .030) < .0035) * .85); k = misto(k, lin("#7a7060"), sfuma(n, .55, .85) * .22); return dict(col=np.clip(k, 0, 1), ruv=.5 + su * .3, met=0, alt=(rumore(r["pos"], 800, 2) - .5) * .0003)
    def bombola(p, r):
        x = r["pos"]; yb, zb = p.centro; R = np.hypot(x[:, 0], x[:, 2] - zb); cil_ = (R < .0765) & (x[:, 1] < yb + .26) & (x[:, 1] > yb - .262) & (np.hypot(x[:, 0], x[:, 2] - zb) > .02) & (x[:, 2] < zb + .078); fas = ((np.abs(x[:, 1] - yb - .09) < .0155) | (np.abs(x[:, 1] - yb + .10) < .0155)) & (np.maximum(np.abs(x[:, 0]), np.abs(x[:, 2] - zb - .012)) > .0755)
        n = rumore(x, 30, 4, 1); col = np.tile(lin("#d8b60c"), (len(x), 1)) * (1 - .18 * sfuma(n, .45, .8))[:, None]; b_ = np.abs(x[:, 1] - yb) < .035; col = misto(col, rifrangente(x), b_ * 1.); col = np.where((cil_ & ~fas)[:, None], col, stoffa(x, "#141517", .1, 3)[0]); me = x[:, 1] < yb - .263; col = np.where(me[:, None], lin("#8c8f92"), col); return dict(col=col, ruv=np.where(cil_ & ~fas, .32, np.where(me, .35, .7)), met=me * .9, alt=None)
    def radio(p, r): x = r["pos"]; n = rumore(x, 900, 1); return dict(col=lin("#121314") * (.9 + .3 * n)[:, None], ruv=.55, met=0, alt=(n - .5) * .0002)
    occ = lambda p, r: dict(col=(lambda s_: (s_ * .5 + s_.mean(1, keepdims=True) * .5) * .95)(campiona(E1, r["src"])[:, :3]), ruv=.12, met=0, alt=None)
    return dict(testa=lambda p, r: pelle(c, r, V["pelle"], V["capelli"], V["sopr"], V["barba"]), guanti=guanti, occhi=occ, giacca=giacca, pantaloni=pantaloni, stivali=stivali, casco=casco, sottogola=lambda p, r: dict(col=stoffa(r["pos"], "#0f1012", .1)[0], ruv=.8, met=0, alt=None), bombola=bombola, radio=radio)


if __name__ == "__main__":
    NOME = sys.argv[1]; V = {**BASE, **VAR[NOME]}; vedi.nuova(); c, P = costruisci(V); print("tri", {p.nome: len(p.tri) for p in P}, sum(len(p.tri) for p in P))
    tex.impacca(P, T); f, pieno = componi(c, P, T, colori(c, V), {"stivali": "outfit_shoes01_normal.jpg"}, NOME, f"{OUT}/{NOME}"); print("riempito", round(pieno, 2), {p.nome: round(p.mm, 2) for p in P})
    import pickle; pickle.dump((c, P), open(f"{OUT}/{NOME}.pkl", "wb"))
