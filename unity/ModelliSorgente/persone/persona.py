"""Pezzi comuni a collega e Vigili: testa, mani, occhi, stoffa, caschi."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import math, bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import mh, pezzi as pz, tex
from tex import rumore, lin, sfuma, misto, campiona, immagine
TX = mh.A + "textures/"
PELLI = ("testa", "mani", "occhi")
ETA = lambda v, r="caucasian", g="male": {f"macrodetails/{r}-{g}-young": 1 - v, f"macrodetails/{r}-{g}-old": v}
FORMA = lambda v, g="male": {f"macrodetails/universal-{g}-young-averagemuscle-averageweight": 1 - v, f"macrodetails/universal-{g}-old-averagemuscle-averageweight": v}
U = "expression/units/caucasian/"
ESPR = {"Occhi_Chiusi": {U + "eye-left-closure": 1, U + "eye-right-closure": 1},
        "Paura": {U + "eyebrows-left-inner-up": 1, U + "eyebrows-right-inner-up": 1, U + "eyebrows-left-up": .4, U + "eyebrows-right-up": .4, U + "eye-left-opened-up": .8, U + "eye-right-opened-up": .8, U + "mouth-open": .22, U + "mouth-retraction": .4},
        "Parla": {U + "mouth-open": .35, U + "mouth-parling": .3}}


def quote(c):
    """Misure della testa e punti utili, in metri."""
    H = c.W[:13380, c.nomi.index("Head")] > .6; p = c.metri[:13380][H]
    o = c.ossa; alto = p[:, 1].max(); sopra = p[p[:, 1] > o["LeftEye"]["testa"][1] + .03]
    orecchie = np.abs(sopra[:, 0]).max()
    return dict(cima=alto, occhi=o["LeftEye"]["testa"][1], cz=(sopra[:, 2].max() + sopra[:, 2].min()) / 2, semi_l=(sopra[:, 2].max() - sopra[:, 2].min()) / 2, semi_w=orecchie, mento=p[:, 1].min(), fronte=p[:, 2].max())


def testa(c, tri=2600, sotto=None, cima=None):
    q = quote(c); H = c.W[:, c.nomi.index("Head")] + c.W[:, c.nomi.index("Neck")]
    sp = c.metri[:, 1] > (sotto if sotto else c.ossa["Neck"]["testa"][1] - .035)
    k = (H > .02) & sp & (np.abs(c.metri[:, 0]) < .13)
    k |= (np.abs(c.metri[:, 0]) < .075) & (c.metri[:, 1] > c.ossa["Neck"]["testa"][1] - .085) & (c.metri[:, 1] < q["occhi"]) & (c.metri[:, 2] > c.ossa["Neck"]["testa"][2] + .03) & (np.arange(len(k)) < 13380)
    if cima: k &= c.metri[:, 1] < cima
    P = pz.da_corpo(c, "testa", k, tipo="pelle", dens=2.1)
    ore = np.zeros(len(c.pos))
    for l in "lr": i, v = mh.target(f"ears/{l}-ear-trans-up"); n_ = np.linalg.norm(v, axis=1); ore[i] = np.clip((n_ / n_.max() - .6) / .35, 0, 1)
    us = np.unique(c.quad[[i for i in range(len(c.quad)) if c.quad[i].max() < 13380 and k[c.quad[i]].all()]]); P.extra["orecchio"] = ore[us]
    assert len(us) == len(P.pos)
    # piu' triangoli su viso e orecchie, meno su nuca e collo
    y, z, x = P.pos[:, 1], P.pos[:, 2], np.abs(P.pos[:, 0]); viso = ((z > q["cz"] + .02) & (y > q["mento"] - .01)) | (x > q["semi_w"] - .004) & (y > q["occhi"] - .06)
    p = P.pos; occ = np.minimum(*[np.linalg.norm(p - c.ossa[l + "Eye"]["testa"], axis=1) for l in ("Left", "Right")]) < .028
    bocca = (np.abs(p[:, 0]) < .034) & (np.abs(p[:, 1] - (q["occhi"] - .073)) < .024) & (z > q["fronte"] - .055)
    return P.riduci(tri, np.where(occ | bocca, .02, np.where(viso, .3, .85)))


def mani(c, tri=1500, da=.02):
    k = np.zeros(len(c.pos), bool)
    for l in ("Left", "Right"):
        o = c.ossa[l + "Hand"]["testa"]; d = o - c.ossa[l + "ForeArm"]["testa"]; d /= np.linalg.norm(d)
        k |= ((c.metri - o) @ d > -da) & (np.sign(c.metri[:, 0]) == np.sign(o[0])) & (np.linalg.norm(c.metri - o, axis=1) < .3)
    return pz.da_corpo(c, "mani", k, tipo="pelle", dens=1.2).riduci(tri)


def occhi(c): p = pz.da_abito(c, "eyes_low-poly", "occhi", tipo="occhi", dens=1.8); p.nor = p.normali(); return p


# ---------------------------------------------------------------- colori
def pelle(c, r, pelle_img, capelli=None, ciglia="eyebrow001", barba=.35, tinta=(1, 1, 1), testa_=True):
    im = immagine(TX + pelle_img); col = campiona(im, r["src"])[:, :3] * np.array(tinta); p, q = r["pos"], quote(c)
    n = rumore(p, 900, 2); col = col * (1 + (n[:, None] - .5) * .10); h = (rumore(p, 1500, 2) - .5) * .00012
    ruv = .52 + (rumore(p, 300, 2, 2) - .5) * .15
    if testa_:
        def proietta(file, dist, tx):
            P = pz.da_abito(c, file, "x"); t = BVHTree.FromPolygons(P.pos.tolist(), P.tri.tolist()); T = immagine(TX + tx); K = np.zeros(len(p)); C = np.zeros((len(p), 3)); uv = np.zeros((len(p), 2)); ok = np.zeros(len(p), bool)
            lo, hi = P.pos.min(0) - dist, P.pos.max(0) + dist; vic = np.where(((p > lo) & (p < hi)).all(1))[0]
            for i in vic:
                g = t.find_nearest(Vector(p[i]), dist)
                if g[0] is None: continue
                a, b, d = P.pos[P.tri[g[2]]]; v0, v1, v2 = b - a, d - a, np.array(g[0]) - a; d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1; D = d00 * d11 - d01 * d01
                if D < 1e-18: continue
                y = (d11 * (v2 @ v0) - d01 * (v2 @ v1)) / D; z = (d00 * (v2 @ v1) - d01 * (v2 @ v0)) / D; w = np.clip([1 - y - z, y, z], 0, 1); uv[i] = (P.uv[g[2]] * w[:, None]).sum(0) / w.sum(); ok[i] = True
            s = campiona(T, uv[ok]); K[ok] = s[:, 3]; C[ok] = s[:, :3]; return K, C
        if capelli:
            K, C = proietta(capelli[0], .02, capelli[1]); K = np.maximum(K, 0) * sfuma(p[:, 1] + .045 * sfuma(p[:, 2], q["cz"] - .02, q["cz"] - .06), q["occhi"] - .035, q["occhi"] - .01)
            K *= (1 - sfuma(r["orecchio"], .35, .75)) * sfuma(p[:, 2], q["fronte"] - .030, q["fronte"] - .050)
            tono = lin(capelli[2]); L = C.mean(1); L = .45 + 1.1 * L / max(L[K > .3].mean(), 1e-3) * .5
            col = misto(col, tono * L[:, None], np.clip(K, 0, 1) * .93); h += K * (L - 1) * .0008; ruv = ruv + K * .1
        def schiarisci(z, k):       # macchie scure della texture in bocca e nell'orecchio
            nonlocal col
            L = col.mean(1); ref = np.median(L[p[:, 2] > q["cz"] + .03]); col = col * (1 + z * (np.maximum(L, k * ref) / np.maximum(L, 1e-4) - 1))[:, None]
        schiarisci(sfuma(np.abs(p[:, 0]), .036, .030) * sfuma(np.abs(p[:, 1] - q["occhi"] + .074), .024, .018) * (p[:, 2] > q["fronte"] - .05), .52); schiarisci(np.clip(r["orecchio"], 0, 1), .72)
        K, C = proietta("eyebrows_" + ciglia, .006, "eyebrows_" + ciglia + ".png"); col = misto(col, lin(capelli[2] if capelli else "#3a2a1e") * .9, sfuma(K, .12, .9) * .85)
        K, C = proietta("eyelashes_eyelashes01", .0012, "eyelashes_eyelashes01.png"); col = misto(col, lin("#1c1310"), np.clip(K, 0, 1) * .7)
        naso = q["occhi"] - .045; m = sfuma(p[:, 1], naso + .006, naso - .012) * sfuma(p[:, 1], q["mento"] - .035, q["mento"] + .004) * sfuma(p[:, 2], q["cz"] - .012, q["cz"] + .02)
        labbra = sfuma(col[:, 0] - col[:, 1], .24, .34) * (p[:, 2] > q["fronte"] - .05); m *= 1 - labbra
        pt = rumore(p, 2100, 2, 5); col = misto(col, col * np.array([.52, .50, .52]), m * barba * (.75 + .5 * sfuma(pt, .4, .7)))
    return dict(col=col, ruv=ruv, met=0, alt=h)


def stoffa(p, base, forza=.12, seme=0, trama=1400):
    """Tinta con variazioni, polvere e trama fine."""
    n = rumore(p, 14, 4, seme); f = rumore(p, trama, 1, seme + 1)
    return np.clip(lin(base) * (1 + (n[:, None] - .5) * 2 * forza) * (1 + (f[:, None] - .5) * .18), 0, 1), (f - .5) * .00025


def rifrangente(p):
    """Nastro argentato a microsfere, con la trama a rombi."""
    a = np.abs(np.sin(p[:, 0] * 700 + p[:, 1] * 700)) * np.abs(np.sin(p[:, 0] * 700 - p[:, 1] * 700))
    return lin("#c9cdd0") * (.93 + .10 * a[:, None]) * (1 + (rumore(p, 30, 3, 9)[:, None] - .5) * .12)


def componi(c, P, T, colori, normali_src, nome, dir_, ao_forza=.75):
    """Colora i pezzi (gia' impacchettati), unisce le ombre e salva Colore, Normali e Maschera."""
    from PIL import Image
    col = np.zeros((T * T, 3)); nor = np.tile([0., 0, 1], (T * T, 1)); ruv = np.full(T * T, .8); met = np.zeros(T * T); M = np.zeros(T * T, bool)
    ao = tex.cuoci_ao(P, min(T, 1024)); ao = np.repeat(np.repeat(ao, T // len(ao), 0), T // len(ao), 1); ao = __import__('scipy.ndimage').ndimage.uniform_filter(ao, 3) if T > 1024 else ao
    for p in P:
        r = tex.raster(p, T); s = colori[p.nome](p, r); i = r["i"]; M[i] = True; col[i] = s["col"]; ruv[i] = s["ruv"]; met[i] = s["met"]
        a3 = p.pos[p.tri]; A3 = np.linalg.norm(np.cross(a3[:, 1] - a3[:, 0], a3[:, 2] - a3[:, 0]), axis=1).sum(); d1, d2 = p.uv[:, 1] - p.uv[:, 0], p.uv[:, 2] - p.uv[:, 0]
        px = math.sqrt(A3 / np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]).sum()) / T; p.mm = px * 1000
        n = tex.rilievo(s["alt"], i, T, px) if s.get("alt") is not None else np.tile([0., 0, 1], (len(i), 1))
        if p.nome in normali_src: b = campiona(immagine(TX + normali_src[p.nome]), r["src"])[:, :3] * 2 - 1; b[:, :2] *= s.get("fn", 1.); b /= np.linalg.norm(b, axis=1, keepdims=True); n = tex.somma_nor(b, n)
        nor[i] = n
    M2 = M.reshape(T, T); f = lambda x: tex.dilata(x.reshape(T, T, -1), M2)
    FA = np.full(T * T, ao_forza)
    for p in P:
        if p.nome in PELLI: FA[tex.raster(p, T)['i']] = .42
    FA = FA.reshape(T, T); ao = tex.dilata(ao[..., None], M2)[..., 0]; col = np.clip(f(col) * (1 - FA + FA * np.power(ao, .8))[..., None], 0, 1)
    masc = np.dstack([f(met)[..., 0], ao, np.zeros((T, T)), 1 - np.clip(f(ruv)[..., 0], .04, 1)]); os.makedirs(dir_, exist_ok=True); out = {}
    for k, a in (("Colore", col), ("Normali", f(nor) * .5 + .5), ("Maschera", masc)):
        out[k] = f"{dir_}/{nome}_{k}.png"; Image.fromarray((np.clip(np.nan_to_num(a[::-1], nan=.5), 0, 1) * 255 + .5).astype("uint8")).save(out[k], optimize=True)
    return out, M.mean()


def nascondi(sotto, sopra, margine=.022, prof=.06):
    """Toglie le facce coperte del tutto da un altro indumento, cosi' non bucano quando la persona si muove."""
    t = BVHTree.FromPolygons(sopra.pos.tolist(), sopra.tri.tolist()); B = sopra.extra.get("bordo", np.ones(len(sopra.pos))); N = sotto.normali(); cop = np.zeros(len(sotto.pos), bool)
    for i, (p, n) in enumerate(zip(sotto.pos, N)):
        g = t.ray_cast(Vector(p) - Vector(n) * .012, Vector(n), prof)
        if g[0] is not None: cop[i] = B[sopra.tri[g[2]]].min() > margine
    return sotto.tieni(~cop[sotto.tri].all(1))


# ---------------------------------------------------------------- caschi
def _anelli(bm, righe, chiudi_cima=True):
    vs = [[bm.verts.new(p) for p in r] for r in righe]; n = len(righe[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if chiudi_cima: bm.faces.new(vs[-1])
    return vs


def casco_lavoro(c, n=36):
    """Elmetto da cantiere: calotta con nervature, gocciolatoio, visiera corta, bardatura interna."""
    q = quote(c); yr = q["occhi"] + .052; a, b = q["semi_w"] + .020, q["semi_l"] + .021; H = q["cima"] + .036 - yr; cz = q["cz"]
    def pt(t, f, d=0., nerv=True):
        cx, sx = math.sin(t), math.cos(t); r = math.cos(f) ** .62; y = math.sin(f) ** 1.12 * H
        x, z = cx * (a + d) * r, sx * (b + d) * r
        if nerv:
            k = max(0, 1 - abs(x) / .021) ** .5 * min(1, max(0, (f - .25) / .3)); k2 = max(0, 1 - abs(abs(x) - .047) / .009) ** .5 * min(1, max(0, (f - .45) / .3)) * .6
            y += .0075 * max(k, k2) * math.sin(f); x *= 1 + .0; z += .006 * max(k, k2) * math.cos(f) * (1 if z > 0 else -1)
        return Vector((x, yr + y + d * math.sin(f), cz + z))
    T = [2 * math.pi * i / n for i in range(n)]; bm = bmesh.new()
    def falda(t):       # sporgenza: visiera davanti, bordo stretto attorno
        k = max(0, math.cos(t)); return .010 + .042 * k ** 2.2
    righe = []
    def bordo(t, e, y):
        p = pt(t, 0, 0, False); d = Vector((math.sin(t), 0, math.cos(t))); return p + d * e * falda(t) + Vector((0, y - .010 * e * max(0, math.cos(t)) ** 2, 0))
    righe += [[bordo(t, .15, -.004) for t in T], [bordo(t, .96, -.004) for t in T], [bordo(t, 1, -.001) for t in T], [bordo(t, .95, .002) for t in T], [bordo(t, .25, .003) for t in T]]
    F = [.03, .14, .3, .5, .72, .95, 1.17, 1.36, 1.5]
    righe += [[pt(t, f) for t in T] for f in F]
    _anelli(bm, righe); 
    # interno scuro
    _anelli(bm, [[pt(t, f, -.006, False) for t in reversed(T)] for f in (.0, .5, 1.1)][::1])
    me = bpy.data.meshes.new("casco"); bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces]); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("casco", me); bpy.context.collection.objects.link(o)
    # fascia interna
    bm = bmesh.new(); R = [[Vector((math.sin(t) * (a - .010), yr + dy, cz + math.cos(t) * (b - .010))) for t in T] for dy in (-.018, .012)]; _anelli(bm, R, False)
    me = bpy.data.meshes.new("fascia"); bm.to_mesh(me); bm.free(); f = bpy.data.objects.new("fascia", me); bpy.context.collection.objects.link(f)
    P = pz.da_oggetti("casco", [o], {"Head": 1}, c.nomi, tipo="casco", dens=1.1); P.nor = _nor_spigoli(P); F_ = pz.da_oggetti("fascia", [f], {"Head": 1}, c.nomi, dens=.8); F_.nor = F_.normali()
    # inclinato appena all'indietro
    m = np.array(Matrix.Rotation(math.radians(-5), 3, "X")); o_ = np.array([0, yr, cz])
    for p in (P, F_): p.pos = (p.pos - o_) @ m.T + o_; p.nor = p.nor @ m.T
    return P, F_


def _nor_spigoli(P): return P.normali()


def dist_orlo(p, r):
    """Distanza di ogni punto della texture dal bordo dell'indumento."""
    from scipy.spatial import cKDTree
    return cKDTree(p.orlo_pt).query(r["pos"], workers=-1)[0]


def scritta(x, y, testo, alt, cx, cy, lar=None, font="/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"):
    """Maschera 0-1 di un testo alto `alt` metri, centrato in (cx, cy), sul piano x (verso destra di chi legge), y."""
    from PIL import Image, ImageDraw, ImageFont
    F = ImageFont.truetype(font, 200); b = F.getbbox(testo); im = Image.new("L", (b[2] - b[0] + 40, b[3] - b[1] + 40)); ImageDraw.Draw(im).text((20 - b[0], 20 - b[1]), testo, fill=255, font=F); T = np.asarray(im) / 255.
    k = alt / (b[3] - b[1]); w = (b[2] - b[0]) * k; sx = min(1, lar / w) if lar else 1
    u = (x - cx) / (k * sx) + T.shape[1] / 2; v = (cy - y) / k + T.shape[0] / 2; ok = (u >= 0) & (v >= 0) & (u < T.shape[1] - 1) & (v < T.shape[0] - 1); out = np.zeros(len(x))
    from scipy.ndimage import map_coordinates
    out[ok] = map_coordinates(T, [v[ok], u[ok]], order=1); return out


def coda(c, q, n=10):
    """Coda di capelli che esce da sotto il casco."""
    from pezzi import da_oggetti
    P0 = [Vector((0, q["occhi"] + .012, q["cz"] - q["semi_l"] + .008)), Vector((0, q["occhi"] - .012, q["cz"] - q["semi_l"] - .030)), Vector((0, q["occhi"] - .07, q["cz"] - q["semi_l"] - .040)), Vector((0, q["occhi"] - .14, q["cz"] - q["semi_l"] - .026)), Vector((0, q["occhi"] - .19, q["cz"] - q["semi_l"] - .020))]
    bm = bmesh.new(); R = []
    for i in range(9):
        t = i / 8 * 4; k = min(int(t), 3); f = t - k; p = P0[k].lerp(P0[k + 1], f); d = (P0[min(k + 1, 4)] - P0[k]).normalized(); lato = Vector((1, 0, 0)); su = lato.cross(d); r = [.010, .015, .021, .024, .024, .021, .017, .012, .003][i]
        R.append([p + lato * math.cos(a) * r * 1.15 + su * math.sin(a) * r * .8 for a in (2 * math.pi * j / n for j in range(n))])
    _anelli(bm, R); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("coda"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("coda", me); bpy.context.collection.objects.link(o)
    P = da_oggetti("coda", [o], {"Head": 1}, c.nomi, dens=1.); P.nor = P.normali(); return P
