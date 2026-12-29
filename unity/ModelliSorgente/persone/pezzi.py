"""Pezzi di una persona: geometria, UV, pesi dello scheletro, espressioni. Spazio MakeHuman in metri: Y in alto, fronte +Z, sinistra +X."""
import json, math
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import mh

OSSA = {}   # nome -> (padre, testa, punta)
MAPPA = {"LeftBreast": "Spine2", "RightBreast": "Spine2", "LeftButtock": "LeftUpLeg", "RightButtock": "RightUpLeg", "Jaw": "Head", "Root": "Hips",
         "LeftOrbicularisTop": "Head", "RightOrbicularisTop": "Head", "LeftOrbicularisBottom": "Head", "RightOrbicularisBottom": "Head"}


class Corpo:
    def __init__(s, forme, espressioni):
        b = s.b = mh.corpo(forme); s.pos = b["pos"]; n = len(s.pos)
        g = json.load(open(mh.MP + "mesh_metadata/basemesh_vertex_groups.json"))
        cubo = lambda k: s.pos[np.concatenate([np.arange(a, c + 1) for a, c in g[k]])].mean(0)
        rig = json.load(open(mh.MP + "rigs/standard/rig.mixamo_unity.json")); pre = "mixamorig:"
        def capo(d):
            if d["strategy"] == "CUBE": return cubo(d["cube_name"])
            if d["strategy"] == "MEAN": return s.pos[d["vertex_indices"]].mean(0)
            return s.pos[d["vertex_index"]]
        s.ossa = {}
        def agg(k):
            k0 = k[len(pre):]
            if k0 in MAPPA or k0 in s.ossa: return
            p = rig[k]["parent"][len(pre):]; p = "" if p == "Root" else p
            if p: agg(pre + p)
            s.ossa[k0] = dict(padre=p or None, testa=capo(rig[k]["head"]) * .1, punta=capo(rig[k]["tail"]) * .1)
        for k in rig: agg(k)
        s.nomi = list(s.ossa); ix = {k: i for i, k in enumerate(s.nomi)}
        W = np.zeros((n, len(s.nomi)))
        for k, v in json.load(open(mh.MP + "rigs/standard/weights.mixamo_unity.json"))["weights"].items():
            k = k[len(pre):]; k = MAPPA.get(k, k)
            if v: a = np.array(v); W[a[:, 0].astype(int), ix[k]] += a[:, 1]
        s.W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
        s.D = {}
        for e, fs in espressioni.items():
            d = np.zeros((n, 3))
            for f, w in fs.items(): i, v = mh.target(f); d[i] += v * w * .1
            s.D[e] = d
        s.metri = s.pos * .1
        s.quad = b["faceVerts"].reshape(-1, 4); s.quv = b["faceUVs"].reshape(-1, 4); s.uvs = b["uvs"].reshape(-1, 2)


class Pezzo:
    """tri: indici; uv: per angolo (3 per triangolo); src: UV della texture di origine."""
    def __init__(s, nome, pos, poli, uv, W, D=None, **k):
        s.nome, s.pos, s.W = nome, np.asarray(pos, float), W
        T, U = [], []
        c = 0
        for f in poli:
            for i in range(1, len(f) - 1): T.append((f[0], f[i], f[i + 1])); U.append((c, c + i, c + i + 1))
            c += len(f)
        s.tri = np.array(T, int); s.uv = np.asarray(uv, float)[np.array(U, int)]
        s.D = D or {}; s.src = s.uv.copy(); s.extra = {}; s.dens = 1.; s.liscio = 60.; s.nor = None
        s.__dict__.update(k)
        s.pulisci()

    def pulisci(s):
        a = s.pos[s.tri]; ok = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) > 1e-12
        s.tri, s.uv, s.src = s.tri[ok], s.uv[ok], s.src[ok]
        us, inv = np.unique(s.tri, return_inverse=True)
        s.pos, s.W, s.tri = s.pos[us], s.W[us], inv.reshape(-1, 3)
        s.D = {k: v[us] for k, v in s.D.items()}; s.extra = {k: v[us] for k, v in s.extra.items()}
        if s.nor is not None: s.nor = s.nor[us]

    def tieni(s, ok): s.tri, s.uv, s.src = s.tri[ok], s.uv[ok], s.src[ok]; s.pulisci(); return s

    def normali(s):
        """Normali morbide, saldando i vertici che coincidono."""
        a = s.pos[s.tri]; fn = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0])
        _, inv = np.unique(np.round(s.pos, 5), axis=0, return_inverse=True); inv = inv.ravel()
        N = np.zeros((inv.max() + 1, 3))
        for k in range(3): np.add.at(N, inv[s.tri[:, k]], fn)
        N = N[inv]; return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)

    def mesh(s, nome=None):
        me = bpy.data.meshes.new(nome or s.nome); me.from_pydata(s.pos.tolist(), [], s.tri.tolist())
        for n, u in (("UV", s.uv), ("SRC", s.src)): me.uv_layers.new(name=n).data.foreach_set("uv", u.astype("f").ravel())
        o = bpy.data.objects.new(nome or s.nome, me); bpy.context.collection.objects.link(o); return o

    def riduci(s, n, proteggi=None):
        """Riduce a circa n triangoli e ritrasferisce normali, pesi ed espressioni dalla superficie di partenza."""
        if s.nor is None: s.nor = s.normali()
        if n >= len(s.tri): return s
        o = s.mesh(); m = o.modifiers.new("d", "DECIMATE"); m.ratio = n / len(s.tri); m.use_collapse_triangulate = True
        if proteggi is not None:
            g = o.vertex_groups.new(name="p")
            for i, w in enumerate(proteggi): g.add([i], float(w), "REPLACE")
            m.vertex_group = "p"; m.vertex_group_factor = 4.
        dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
        pos = np.zeros(len(me.vertices) * 3, "f"); me.vertices.foreach_get("co", pos); pos = pos.reshape(-1, 3).astype(float)
        tri = np.array([tuple(p.vertices) for p in me.polygons], int)
        u = {}
        for k in ("UV", "SRC"): a = np.zeros(len(me.loops) * 2, "f"); me.uv_layers[k].data.foreach_get("uv", a); u[k] = a.reshape(-1, 3, 2).astype(float)
        bpy.data.objects.remove(o)
        p = Pezzo.__new__(Pezzo); p.__dict__.update(s.__dict__); p.pos, p.tri, p.uv, p.src = pos, tri, u["UV"], u["SRC"]
        p.trasferisci(s); p.pulisci()
        a = p.pos[p.tri]; f = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]); r = (f * p.nor[p.tri].sum(1)).sum(1) < 0      # facce rivoltate dalla riduzione: si raddrizzano
        for x in (p.tri, p.uv, p.src): x[r] = x[r][:, [0, 2, 1]]
        p.tappa(); return p

    def tappa(p):
        """Chiude i buchi di tre o quattro lati lasciati dalla riduzione."""
        _, w, = np.unique(np.round(p.pos, 5), axis=0, return_inverse=True); w = w.ravel()[p.tri]; pr = {}
        for f, t in enumerate(w):
            for i in range(3): pr[(t[i], t[(i + 1) % 3])] = (f, i)
        su = {}
        for (a, b), x in pr.items():
            if (b, a) not in pr: su.setdefault(b, []).append((a, x))       # verso opposto alla faccia vicina
        T, U, S, F_ = [], [], [], []; fatti = set()
        for v in list(su):
            if v in fatti or len(su[v]) != 1: continue
            g, x = [], v
            while len(g) < 5 and x in su and len(su[x]) == 1: a, (f, i) = su[x][0]; g.append((x, f, (i + 1) % 3)); x = a; 
            n = next((k for k in (3, 4) if len(g) >= k and su[g[k - 1][0]][0][0] == v), 0)
            if not n: continue
            fatti |= {q[0] for q in g[:n]}
            for k in range(1, n - 1): c = (g[0], g[k], g[k + 1]); F_.append(g[k][1]); T.append([p.tri[f, i] for _, f, i in c]); U.append([p.uv[g[0][1], g[0][2]]] * 3 if False else [p.uv[f, i] for _, f, i in c]); S.append([p.src[f, i] for _, f, i in c])
        if T:       # il tappo prende il colore giusto anche dove i suoi vertici stanno su isole diverse: usa un angolo della faccia vicina
            lato = np.linalg.norm(p.pos[p.tri[:, 0]] - p.pos[p.tri[:, 1]], axis=1)
            for X, V in ((p.uv, U), (p.src, S)):
                sc = np.median(np.linalg.norm(X[:, 0] - X[:, 1], axis=1) / np.maximum(lato, 1e-9))
                for j, u in enumerate(V):
                    q = p.pos[np.array(T[j])]; L3 = max(np.linalg.norm(q[i] - q[i - 1]) for i in range(3)); L2 = max(np.linalg.norm(np.array(u[i]) - u[i - 1]) for i in range(3))
                    if L2 > 4 * sc * L3: x = X[F_[j]]; m = x.mean(0); V[j] = [m + (y - m) * .5 for y in x]
        if T: p.tri = np.concatenate([p.tri, np.array(T)]); p.uv = np.concatenate([p.uv, np.array(U)]); p.src = np.concatenate([p.src, np.array(S)])

    def trasferisci(p, s, solo=None):
        t = BVHTree.FromPolygons(s.pos.tolist(), s.tri.tolist())
        idx = np.zeros(len(p.pos), int); bar = np.zeros((len(p.pos), 3))
        for i, v in enumerate(p.pos):
            q, _, f, _ = t.find_nearest(Vector(v)); idx[i] = f; a, b, c = s.pos[s.tri[f]]
            v0, v1, v2 = b - a, c - a, np.array(q) - a; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
            de = d00 * d11 - d01 * d01
            if de < 1e-6 * d00 * d11 or de < 1e-20: bar[i, int(np.argmin([np.linalg.norm(np.array(q) - x) for x in (a, b, c)]))] = 1; continue
            y = (d11 * d20 - d01 * d21) / de; z = (d00 * d21 - d01 * d20) / de; bar[i] = np.clip((1 - y - z, y, z), 0, 1)
        bar /= bar.sum(1, keepdims=True); f = lambda x: (x[s.tri[idx]] * bar[..., None]).sum(1)
        if solo: return {k: f(getattr(s, k)) for k in solo}
        p.W = f(s.W); p.D = {k: f(v) for k, v in s.D.items()}; p.nor = f(s.nor); p.nor /= np.linalg.norm(p.nor, axis=1, keepdims=True)
        p.extra = {k: f(v[:, None])[:, 0] for k, v in s.extra.items()}


def da_corpo(c, nome, tieni, **k):
    f = [i for i in range(len(c.quad)) if c.quad[i].max() < 13380 and tieni[c.quad[i]].all()]
    return Pezzo(nome, c.metri, c.quad[f].tolist(), c.uvs[c.quv[f]].reshape(-1, 2), c.W, dict(c.D), **k)


def da_abito(c, file, nome, **k):
    p = mh.pack("proxies/" + file + ".pack"); q, t, sz, uv = mh.facce(p)
    r = p["refs"].reshape(-1, 3); w = np.clip(p["weights"].reshape(-1, 3), 0, None); w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
    f = lambda X: (X[r] * w[..., None]).sum(1)
    P = Pezzo(nome, mh.vesti(p, c.pos) * .1, [tuple(a[:n]) for a, n in zip(q, sz)], np.concatenate([uv[a[:n]] for a, n in zip(t, sz)]),
              f(c.W), {k_: f(v) for k_, v in c.D.items()}, **k)
    P.togli = p["deleteVerts"]; return P


def da_oggetti(nome, obs, pesi, nomi_ossa, dens=1., **k):
    """obs: oggetti Blender gia' in spazio persona. pesi: {osso: peso} oppure funzione(pos) -> matrice."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; me = o.data; bpy.context.view_layer.update(); me.transform(o.matrix_world); o.matrix_world = Matrix()
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    if True:
        me.uv_layers.new(name="UV"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(k.pop("ang_uv", 60)), island_margin=0, scale_to_bounds=False); bpy.ops.object.mode_set(mode="OBJECT"); me = o.data
    pos = np.array([v.co[:] for v in me.vertices]); u = np.zeros(len(me.loops) * 2, "f"); me.uv_layers[0].data.foreach_get("uv", u)
    if callable(pesi): W = pesi(pos)
    else:
        W = np.zeros((len(pos), len(nomi_ossa)))
        for b, w in pesi.items(): W[:, nomi_ossa.index(b)] = w
    P = Pezzo(nome, pos, [tuple(p.vertices) for p in me.polygons], u.reshape(-1, 2), W, dens=dens, **k); bpy.data.objects.remove(o); return P


def guscio(c, nome, tieni, tagli, scarto, sopra=(), lisci=25, spess=.006, cuciture=None, alza=None, dens=1., orlo=True, base=None, piani=()):
    """Indumento ricavato dal corpo: superficie allontanata, lisciata, tagliata con piani e con un orlo ripiegato."""
    if base is not None: p, q, W1 = base
    else:
        f = [i for i in range(len(c.quad)) if c.quad[i].max() < 13380 and tieni[c.quad[i]].all()]
        us, inv = np.unique(c.quad[f], return_inverse=True); q = inv.reshape(-1, 4); pos = c.metri[us].copy(); W0 = c.W[us]
        viz = [set() for _ in us]
        for a in q:
            for i in range(4): viz[a[i]].add(a[(i + 1) % 4]); viz[a[(i + 1) % 4]].add(a[i])
        V = np.array([[v for v in x] + [i] * (8 - len(x)) if len(x) <= 8 else list(x)[:8] for i, x in enumerate(viz)]); nv = np.array([min(len(x), 8) for x in viz])
        def liscia(x, k, f_=.5):
            for _ in range(k): m = (x[V].sum(1) - x * (8 - nv)[:, None]) / nv[:, None]; x = x + (m - x) * f_
            return x
        def norm(p):
            a = p[q]; n = np.cross(a[:, 2] - a[:, 0], a[:, 3] - a[:, 1]); N = np.zeros_like(p)
            for k in range(4): np.add.at(N, q[:, k], n)
            return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
        base = pos.copy(); bv = [BVHTree.FromPolygons(x.pos.tolist(), x.tri.tolist()) for x in sopra]
        corpo = BVHTree.FromPolygons(base.tolist(), q.tolist())
        sc = np.array([scarto(p) for p in base]) if callable(scarto) else np.full(len(base), scarto)
        p = liscia(pos, lisci); 
        for giro in range(6):       # allontana finche' sta fuori da corpo e vestiti, poi liscia
            N = norm(p); d = np.zeros(len(p))
            for i in range(len(p)):
                o, n = Vector(p[i]), Vector(N[i]); m = -1.
                for t, extra in [(corpo, 0.)] + [(b, 0.) for b in bv]:
                    h = t.ray_cast(o - n * .06, n, .14)
                    # ultimo strato incontrato lungo la normale
                    k = 0
                    while h[0] is not None and k < 6:
                        if h[1].dot(n) > 0: m = max(m, (h[0] - o).dot(n))
                        h = t.ray_cast(h[0] + n * .0005, n, .14); k += 1
                d[i] = m + sc[i] if m > -1 else 0
            d = np.maximum(d, 0) if giro else d
            p = p + N * d[:, None]
            if giro < 5: p = liscia(p, 4 if giro < 3 else 1)
        if alza is not None: p = alza(p, norm(p))
        W1 = liscia(W0, 4); W1 /= W1.sum(1, keepdims=True)
    bm = bmesh.new(); lb = bm.verts.layers.float.new("b"); vs = [bm.verts.new(x) for x in p]
    for a in q: bm.faces.new([vs[i] for i in a])
    for co, no, *ymin in tagli:       # toglie cio' che sta dalla parte della normale, se serve solo sopra una quota
        fg = [f_ for f_ in bm.faces if not ymin or f_.calc_center_median().y > ymin[0]]; gm = list({v for f_ in fg for v in f_.verts}) + list({e for f_ in fg for e in f_.edges}) + fg
        bmesh.ops.bisect_plane(bm, geom=gm, dist=1e-5, plane_co=co, plane_no=no, clear_outer=True)
    for co, no, *solo in piani:
        fg = [f_ for f_ in bm.faces if not solo or solo[0](f_.calc_center_median())]; bmesh.ops.bisect_plane(bm, geom=list({v for f_ in fg for v in f_.verts}) + list({e for f_ in fg for e in f_.edges}) + fg, dist=1e-5, plane_co=co, plane_no=no)
    bmesh.ops.triangulate(bm, faces=[f_ for f_ in bm.faces if len(f_.verts) > 4])
    # tiene il pezzo piu' grande
    bm.verts.ensure_lookup_table(); visti = set(); gr = []
    for v in bm.verts:
        if v in visti: continue
        s, pila = [], [v]; visti.add(v)
        while pila:
            x = pila.pop(); s.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in visti: visti.add(y); pila.append(y)
        gr.append(s)
    M = max(len(g) for g in gr); bmesh.ops.delete(bm, geom=[v for g in gr if len(g) < M * .4 for v in g], context="VERTS")
    bm.normal_update()
    if cuciture:
        for e in bm.edges: e.seam = bool(cuciture(e))
    bordo0 = [e for e in bm.edges if e.is_boundary]; kd = [((e.verts[0].co + e.verts[1].co) / 2) for e in bordo0]
    segm = [(np.array(e.verts[0].co), np.array(e.verts[1].co)) for e in bordo0]
    if segm:
        S0 = np.array([a for a, _ in segm]); S1 = np.array([b for _, b in segm]); L = S1 - S0; LL = np.maximum((L ** 2).sum(1), 1e-12)
        for v in bm.verts:
            x = np.array(v.co); t = np.clip(((x - S0) * L).sum(1) / LL, 0, 1); v[lb] = float(np.sqrt((((S0 + L * t[:, None]) - x) ** 2).sum(1)).min())
    ORLO = np.concatenate([S0 + L * k_ for k_ in np.linspace(0, 1, 5)]) if segm else None
    if orlo and bordo0:
        g = bmesh.ops.extrude_edge_only(bm, edges=bordo0); nv_ = [x for x in g["geom"] if isinstance(x, bmesh.types.BMVert)]
        for v in nv_:
            n = Vector()
            for f_ in v.link_faces: pass
            v[lb] = -1.
        bm.normal_update()
        orig = {}
        for v in nv_:
            w = [e.other_vert(v) for e in v.link_edges if e.other_vert(v)[lb] >= 0]
            if w:
                o_ = min(w, key=lambda y: (y.co - v.co).length); n = Vector()
                for f_ in o_.link_faces:
                    if all(y[lb] >= 0 for y in f_.verts): n += f_.normal
                if n.length > 0: orig[v] = -n.normalized() * spess
        for v, d_ in orig.items(): v.co += d_
        for e in bordo0: e.seam = True
    me = bpy.data.meshes.new(nome); bm.to_mesh(me)
    B = np.maximum(np.array([v[lb] for v in bm.verts]), 0); bm.free()
    o = bpy.data.objects.new(nome, me); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    me.uv_layers.new(name="UV"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=.002); bpy.ops.object.mode_set(mode="OBJECT"); me = o.data
    vp = np.array([v.co[:] for v in me.vertices]); u = np.zeros(len(me.loops) * 2, "f"); me.uv_layers[0].data.foreach_get("uv", u)
    poli = [tuple(p_.vertices) for p_ in me.polygons]; bpy.data.objects.remove(o)
    # pesi dal corpo piu' vicino, lisciati
    G = Pezzo.__new__(Pezzo); G.pos = p; G.tri = q if q.shape[1] == 3 else np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]); G.W = W1; G.D = {}
    P = Pezzo.__new__(Pezzo); P.pos = vp; w = P.trasferisci(G, solo=["W"])["W"]
    P = Pezzo(nome, vp, poli, u.reshape(-1, 2), w, dens=dens)
    from scipy.spatial import cKDTree
    P.extra["bordo"] = B[cKDTree(vp).query(P.pos)[1]]; P.orlo_pt = ORLO
    return P
