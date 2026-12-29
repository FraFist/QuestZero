"""Attrezzi comuni per i modelli 3D di QuestZero (Blender come modulo Python: pip install bpy==5.3.1).

Un modello e' un Asset: un albero di nodi (parti mobili) fatti di pezzi. Tutto si disegna in metri nello spazio
del modello, con il fronte verso -Y e Z in alto; in Unity diventa fronte -Z, Y in alto, come nelle scene del magazzino.
Colori, usura, etichette e rilievi sono materiali procedurali cotti in un solo gruppo di texture per modello.
"""
import bpy, bmesh, math, os, json, sys
import numpy as np
from mathutils import Vector, Matrix

GRAFICA = os.environ.get("QZ_GRAFICA", "/tmp/work/grafica")
USCITA = os.environ.get("QZ_USCITA", "/tmp/work/out")
BOZZA = os.environ.get("QZ_BOZZA") == "1"


def pulisci():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.unit_settings.system = "METRIC"


# ---------------------------------------------------------------- geometria
LEGGERO = False   # True: smussi minimi e curve con meno lati, per le versioni da pochi triangoli
def _obj(bm, nome="pezzo", uv_fatta=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me)
    bpy.context.collection.objects.link(o)
    o["uv"] = uv_fatta
    return o


def orienta(asse, pos=(0, 0, 0)):
    r = {"z": Matrix(), "-z": Matrix.Rotation(math.pi, 4, "X"), "x": Matrix.Rotation(math.pi / 2, 4, "Y"),
         "-x": Matrix.Rotation(-math.pi / 2, 4, "Y"), "-y": Matrix.Rotation(math.pi / 2, 4, "X"),
         "y": Matrix.Rotation(-math.pi / 2, 4, "X")}[asse] if isinstance(asse, str) else \
        Vector((0, 0, 1)).rotation_difference(Vector(asse).normalized()).to_matrix().to_4x4()
    return Matrix.Translation(pos) @ r


def smussa(o, w, seg=2, ang=40):
    if LEGGERO: seg = 1; w = w if w >= .010 else 0
    if w <= 0: return o
    m = o.modifiers.new("b", "BEVEL"); m.width = w; m.segments = seg; m.limit_method = "ANGLE"
    m.angle_limit = math.radians(ang); m.use_clamp_overlap = True
    return applica(o)


def applica(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    o.modifiers.clear(); vecchia = o.data; o.data = me
    bpy.data.meshes.remove(vecchia)
    return o


def box(dim, pos, r=0.0, seg=2, rot=None):
    """pos = centro."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = Vector((v.co.x * dim[0], v.co.y * dim[1], v.co.z * dim[2]))
    o = _obj(bm); smussa(o, r, seg)
    m = Matrix.Translation(pos)
    if rot: m = m @ Matrix.Rotation(math.radians(rot[1]), 4, rot[0])
    o.data.transform(m)
    return o


def tornio(profilo, pos=(0, 0, 0), asse="z", n=32, r_uv=None):
    """profilo = [(raggio, quota)]; raggio 0 chiude sull'asse. UV srotolata in metri con cucitura sul retro."""
    if LEGGERO: n = max(8, n // 2)
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UV")
    R = r_uv or max(p[0] for p in profilo)
    s = [0]
    for a, b in zip(profilo, profilo[1:]): s.append(s[-1] + math.dist(a, b))
    anelli = []
    for r, z in profilo:
        if r < 1e-6: anelli.append([bm.verts.new((0, 0, z))] * n)
        else: anelli.append([bm.verts.new((r * math.sin(2 * math.pi * i / n), r * math.cos(2 * math.pi * i / n), z)) for i in range(n)])
    for k in range(len(profilo) - 1):
        A, B = anelli[k], anelli[k + 1]
        for i in range(n):
            j = (i + 1) % n
            vs = [(A[i], i, k), (A[j], i + 1, k), (B[j], i + 1, k + 1), (B[i], i, k + 1)]
            visti, q = set(), []
            for v in vs:
                if v[0] not in visti: visti.add(v[0]); q.append(v)
            if len(q) < 3: continue
            f = bm.faces.new([v[0] for v in q])
            for l, v in zip(f.loops, q): l[uv].uv = (v[1] / n * 2 * math.pi * R, s[v[2]])
    o = _obj(bm, uv_fatta=True); o.data.transform(orienta(asse, pos))
    return o


def cil(r, h, pos, asse="z", n=24, sm=0.0, r2=None):
    """cilindro pieno, pos = centro della base."""
    r2 = r2 or r
    if sm: p = [(0, 0), (r - sm, 0), (r - sm * .3, sm * .3), (r, sm), (r2, h - sm), (r2 - sm * .3, h - sm * .3), (r2 - sm, h), (0, h)]
    else: p = [(0, 0), (r, 0), (r2, h), (0, h)]
    return tornio(p, pos, asse, n)


def curva(punti, n=24, chiusa=False):
    """Catmull-Rom ricampionata a passo costante."""
    P = [Vector(p) for p in punti]
    Q = [P[-1]] + P + P[:2] if chiusa else [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    fit = []
    for i in range(1, len(Q) - 2):
        for t in np.linspace(0, 1, 24, endpoint=False):
            a, b, c, d = Q[i - 1:i + 3]
            fit.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t ** 3))
    if not chiusa: fit.append(P[-1])
    else: fit.append(fit[0])
    d = np.cumsum([0] + [(b - a).length for a, b in zip(fit, fit[1:])])
    out = []
    for x in np.linspace(0, d[-1], n + 1):
        i = min(max(np.searchsorted(d, x) - 1, 0), len(fit) - 2)
        t = (x - d[i]) / max(d[i + 1] - d[i], 1e-9)
        out.append(fit[i].lerp(fit[i + 1], t))
    return out[:-1] if chiusa else out


def cerchio(r, n=12): return [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n)]


def spazza(sezione, percorso, su=None, chiuso=False, tappi=True, scala=None):
    """Fa scorrere una sezione 2D chiusa lungo un percorso. su = asse y della sezione; None = trasporto parallelo."""
    P = [Vector(p) for p in percorso]; N = len(P); m = len(sezione)
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UV")
    per = [0]
    for i in range(m): per.append(per[-1] + math.dist(sezione[i], sezione[(i + 1) % m]))
    T = []
    for i in range(N):
        a = P[i - 1] if i or chiuso else P[0]; b = P[(i + 1) % N] if i < N - 1 or chiuso else P[-1]
        T.append((b - a).normalized())
    up = Vector(su) if su else (Vector((0, 0, 1)) if abs(T[0].z) < .9 else Vector((0, 1, 0)))
    anelli, L = [], [0]
    y = None
    for i in range(N):
        t = T[i]
        base = up if (su or y is None) else y
        y = (base - t * base.dot(t)).normalized(); x = y.cross(t)
        k = 1.0
        if 0 < i < N - 1 and not chiuso:
            c = (P[i] - P[i - 1]).normalized().dot(T[i]); k = 1 / max(c, .5) if su else 1.0
        s = scala[i] if scala else 1
        anelli.append([bm.verts.new(P[i] + x * a * s + y * b * s * k) for a, b in sezione])
        if i: L.append(L[-1] + (P[i] - P[i - 1]).length)
    if chiuso: L.append(L[-1] + (P[0] - P[-1]).length)
    for i in range(N if chiuso else N - 1):
        A, B = anelli[i], anelli[(i + 1) % N]
        for j in range(m):
            k = (j + 1) % m
            f = bm.faces.new((A[j], A[k], B[k], B[j]))
            for l, q in zip(f.loops, ((per[j], L[i]), (per[j + 1], L[i]), (per[j + 1], L[i + 1]), (per[j], L[i + 1]))): l[uv].uv = q
    if tappi and not chiuso:
        for a, off in ((anelli[0], 0), (anelli[-1], 1)):
            f = bm.faces.new(a)
            for l, q in zip(f.loops, sezione): l[uv].uv = (q[0] - per[-1], q[1] + off * .5)
    return _obj(bm, uv_fatta=True)


def tubo(punti, r, n=12, passi=24, liscio=True, **k):
    if LEGGERO: n = max(5, n // 2); passi = max(6, passi // 2)
    return spazza(cerchio(r, n), curva(punti, passi, k.get("chiuso", False)) if liscio else punti, **k)


def canale(percorso, larg, alt, sp=.0015, su=(0, 0, 1), giu=True, scala=None):
    """Lamiera piegata a U aperta verso il basso (leve e impugnature)."""
    w, h = larg / 2, alt; s = -1 if giu else 1
    sez = [(-w, 0), (w, 0), (w, s * h), (w - sp, s * h), (w - sp, s * sp), (-w + sp, s * sp), (-w + sp, s * h), (-w, s * h)]
    return spazza(sez, percorso, su=su, scala=scala)


def lastra(contorno, sp, pos=(0, 0, 0), asse="-y", r=0.0, seg=1, fori=()):
    """Contorno 2D (x, z) estruso di sp. Con asse -y il contorno guarda il fronte e pos.y e' il retro."""
    bm = bmesh.new()
    vs = [bm.verts.new((a, 0, b)) for a, b in contorno]
    if fori:
        spig = [bm.edges.new((vs[i], vs[(i + 1) % len(vs)])) for i in range(len(vs))]
        for f in fori:
            hv = [bm.verts.new((a, 0, b)) for a, b in f]
            spig += [bm.edges.new((hv[i], hv[(i + 1) % len(hv)])) for i in range(len(hv))]
        bmesh.ops.triangle_fill(bm, edges=spig, use_beauty=True, use_dissolve=False)
    else: bm.faces.new(vs)
    g = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    for v in g["geom"]:
        if isinstance(v, bmesh.types.BMVert): v.co.y -= sp
    o = _obj(bm); smussa(o, r, seg)
    m = {"-y": Matrix(), "z": Matrix.Rotation(-math.pi / 2, 4, "X"), "x": Matrix.Rotation(math.pi / 2, 4, "Z"), "-x": Matrix.Rotation(-math.pi / 2, 4, "Z")}[asse]
    o.data.transform(Matrix.Translation(pos) @ m)
    return o


def rett(w, h, r=0.0, n=4, c=(0, 0)):
    if r <= 0: return [(c[0] - w / 2, c[1] - h / 2), (c[0] + w / 2, c[1] - h / 2), (c[0] + w / 2, c[1] + h / 2), (c[0] - w / 2, c[1] + h / 2)]
    out = []
    for (sx, sy, a0) in ((1, -1, -90), (1, 1, 0), (-1, 1, 90), (-1, -1, 180)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            out.append((c[0] + sx * (w / 2 - r) + r * math.cos(a), c[1] + sy * (h / 2 - r) + r * math.sin(a)))
    return out


def vaschetta(w, h, prof, sp, pos, r=.002, aperta="-y"):
    """Scatola aperta sul fronte: pos = centro del fondo (retro)."""
    pezzi = [box((w, sp, h), (0, -sp / 2, 0), 0)]
    for s in (-1, 1):
        pezzi.append(box((sp, prof, h), (s * (w - sp) / 2, -prof / 2, 0), r, 1))
        pezzi.append(box((w, prof, sp), (0, -prof / 2, s * (h - sp) / 2), r, 1))
    for p in pezzi: p.data.transform(Matrix.Translation(pos))
    return pezzi


def trasforma(o, m):
    for x in (o if isinstance(o, list) else [o]): x.data.transform(m)
    return o


def copia(o, m):
    c = o.copy(); c.data = o.data.copy(); bpy.context.collection.objects.link(c); c.data.transform(m); c["uv"] = o["uv"]
    return c


# ---------------------------------------------------------------- materiali
def srgb(h):
    if isinstance(h, str): h = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in h] + [1]


class Mat:
    """Materiale procedurale con canali separati, cosi' si possono cuocere colore, metallo e ruvidita'."""
    def __init__(s, nome, colore, metallo=0., ruvido=.5, var=.12, scala_var=9, usura=None, sporco=.35, col_sporco="#2b2620",
                 grana=0., scala_grana=400, spigolo=.0015, decal=(), venature=None, fuliggine=None, emissione=False):
        m = s.m = bpy.data.materials.new(nome); m.use_nodes = True; nt = s.nt = m.node_tree; nt.nodes.clear(); s.emissione = emissione
        N, L = nt.nodes.new, nt.links.new
        def math_(op, a, b=None, c=None, clamp=False):
            n = N("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
            for i, v in enumerate((a, b, c)):
                if v is None: continue
                if isinstance(v, (int, float)): n.inputs[i].default_value = v
                else: L(v, n.inputs[i])
            return n.outputs[0]
        def mix(f, a, b):
            n = N("ShaderNodeMix"); n.data_type = "RGBA"
            for i, v in ((0, f), (6, a), (7, b)):
                if isinstance(v, (int, float)): n.inputs[i].default_value = v
                elif isinstance(v, (list, tuple)): n.inputs[i].default_value = v
                else: L(v, n.inputs[i])
            return n.outputs[2]
        def noise(scale, det=5, rough=.55, vec=None):
            n = N("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = det; n.inputs["Roughness"].default_value = rough
            L(vec or pos, n.inputs["Vector"]); return n.outputs[0]
        def rampa(v, a, b): 
            n = N("ShaderNodeMapRange"); L(v, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
        at = N("ShaderNodeAttribute"); at.attribute_name = "pl"; pos = at.outputs["Vector"]
        geo = N("ShaderNodeNewGeometry")
        bev = N("ShaderNodeBevel"); bev.samples = 3; bev.inputs["Radius"].default_value = spigolo
        n1 = noise(scala_var); n2 = noise(scala_var * 7, 6, .65)
        c = srgb(colore); scuro = [x * .55 for x in c[:3]] + [1]
        col = mix(math_("MULTIPLY", rampa(n1, .35, .75), var * 2, clamp=True), c, scuro)
        if venature:   # legno o cartone: fibre lungo un asse (stiramento xyz, colore, forza)
            mp = N("ShaderNodeMapping"); L(pos, mp.inputs["Vector"]); mp.inputs["Scale"].default_value = venature[0]
            v = noise(1, 8, .7, mp.outputs[0]); col = mix(math_("MULTIPLY", rampa(v, .38, .68), venature[2], clamp=True), col, srgb(venature[1]))
        met, ruv = None, math_("ADD", math_("MULTIPLY", math_("SUBTRACT", n2, .5), .22), ruvido, clamp=True)
        met = metallo
        sx = N("ShaderNodeSeparateXYZ"); L(pos, sx.inputs[0]); X, Y, Z = sx.outputs
        for d in decal:
            im = bpy.data.images.load(os.path.join(GRAFICA, d["file"] + ".png"), check_existing=True)
            t = N("ShaderNodeTexImage"); t.image = im; t.extension = "CLIP"; t.interpolation = "Cubic"
            cb = N("ShaderNodeCombineXYZ")
            cx, cy, cz = d["pos"]; w, h = d["dim"]
            if d.get("tipo") == "cil":
                a = math_("ARCTAN2", math_("SUBTRACT", X, cx), math_("MULTIPLY", math_("SUBTRACT", Y, cy), -1))
                if d.get("giro"): a = math_("SUBTRACT", a, math.radians(d["giro"]))
                u = math_("MULTIPLY", a, d["r"] / w); v = math_("SUBTRACT", Z, cz); vis = None
            else:
                f = d.get("faccia", "-y"); s_ = -1 if f in ("y", "-x") else 1
                hor, h0 = (X, cx) if "y" in f or "z" in f else (Y, cy); ver, v0 = (Y, cy) if "z" in f else (Z, cz)
                u = math_("MULTIPLY", math_("SUBTRACT", hor, h0), s_ / w); v = math_("SUBTRACT", ver, v0)
                if d.get("gira"): u, v = math_("DIVIDE", v, w), math_("MULTIPLY", u, -w); 
                dir_ = {"-y": (0, -1, 0), "y": (0, 1, 0), "x": (1, 0, 0), "-x": (-1, 0, 0), "z": (0, 0, 1)}[f]
                dt = N("ShaderNodeVectorMath"); dt.operation = "DOT_PRODUCT"; L(geo.outputs["True Normal"], dt.inputs[0]); dt.inputs[1].default_value = dir_
                vis = math_("GREATER_THAN", dt.outputs["Value"], .7)
            L(math_("ADD", u, .5), cb.inputs[0]); L(math_("ADD", math_("DIVIDE", v, h), .5), cb.inputs[1]); L(cb.outputs[0], t.inputs[0])
            al = t.outputs["Alpha"]
            if vis: al = math_("MULTIPLY", al, vis)
            col = mix(al, col, t.outputs["Color"])
            if "ruvido" in d: ruv = math_("ADD", math_("MULTIPLY", ruv, math_("SUBTRACT", 1, al)), math_("MULTIPLY", al, d["ruvido"]))
            if metallo: met = math_("MULTIPLY", met, math_("SUBTRACT", 1, al))
        if usura:      # (quantita', colore, metallo, ruvidita') sugli spigoli
            dt = N("ShaderNodeVectorMath"); dt.operation = "DOT_PRODUCT"; L(bev.outputs[0], dt.inputs[0]); L(geo.outputs["Normal"], dt.inputs[1])
            e = rampa(math_("SUBTRACT", 1, dt.outputs["Value"]), .01, .12)
            e = math_("MULTIPLY", e, rampa(n2, .62 - usura[0] * .35, .70 - usura[0] * .30), clamp=True)
            col = mix(e, col, srgb(usura[1])); inv = math_("SUBTRACT", 1, e)
            met = math_("ADD", math_("MULTIPLY", met, inv), math_("MULTIPLY", e, usura[2]))
            ruv = math_("ADD", math_("MULTIPLY", ruv, inv), math_("MULTIPLY", e, usura[3]))
        if sporco:
            ao = N("ShaderNodeAmbientOcclusion"); ao.samples = 2; ao.inputs["Distance"].default_value = .03
            k = math_("MULTIPLY", math_("MULTIPLY", rampa(ao.outputs["AO"], .95, .35), rampa(n2, .3, .6)), sporco, clamp=True)
            col = mix(k, col, srgb(col_sporco)); ruv = math_("ADD", ruv, math_("MULTIPLY", k, .25), clamp=True)
        if fuliggine:  # (centro, raggio, forza): bruciatura attorno a un punto
            vd = N("ShaderNodeVectorMath"); vd.operation = "DISTANCE"; L(pos, vd.inputs[0]); vd.inputs[1].default_value = fuliggine[0]
            q = math_("ADD", vd.outputs["Value"], math_("MULTIPLY", math_("SUBTRACT", noise(14, 8, .7), .5), fuliggine[1] * 1.3))
            k = math_("MULTIPLY", rampa(q, fuliggine[1] * 1.15, fuliggine[1] * .55), fuliggine[2], clamp=True)
            bordo = math_("MULTIPLY", rampa(q, fuliggine[1] * 1.7, fuliggine[1] * .9), .75 * fuliggine[2], clamp=True)
            col = mix(bordo, col, srgb("#4a2c14")); col.node.blend_type = "DARKEN"  # scurisce e basta: i sacchi neri non diventano marroni
            col = mix(k, col, srgb("#0d0b0a")); 
            ruv = math_("ADD", math_("MULTIPLY", ruv, math_("SUBTRACT", 1, k)), math_("MULTIPLY", k, .95)); met = math_("MULTIPLY", met, math_("SUBTRACT", 1, k))
        s.col = col
        if isinstance(met, (int, float)): v = N("ShaderNodeValue"); v.outputs[0].default_value = met; met = v.outputs[0]
        cc = N("ShaderNodeCombineColor"); L(met, cc.inputs[0]); L(ruv, cc.inputs[2]); s.mr = cc.outputs[0]
        s.bsdf = N("ShaderNodeBsdfPrincipled"); s.em = N("ShaderNodeEmission"); s.out = N("ShaderNodeOutputMaterial"); s.img = N("ShaderNodeTexImage")
        if grana:
            b = N("ShaderNodeBump"); b.inputs["Strength"].default_value = grana; b.inputs["Distance"].default_value = .001
            src = noise(scala_grana, 3, .5)
            if venature: src = v if not isinstance(v, bpy.types.Node) else src
            L(src, b.inputs["Height"]); L(bev.outputs[0], b.inputs["Normal"]); L(b.outputs[0], s.bsdf.inputs["Normal"])
        else: L(bev.outputs[0], s.bsdf.inputs["Normal"])
        s.L = L

    def canale(s, quale, img):
        s.img.image = img; s.nt.nodes.active = s.img; s.img.select = True
        if quale in ("col", "mr"): s.L(getattr(s, quale), s.em.inputs[0]); s.L(s.em.outputs[0], s.out.inputs[0])
        else: s.L(s.bsdf.outputs[0], s.out.inputs[0])


# materiali condivisi, non cotti: (colore, opacita', emissione)
EXTRA = {"QZ_Vetro": ("#c8dcd8", .16, 0), "QZ_Spia_Verde": ("#27c95a", 1, 4), "QZ_Spia_Rossa": ("#ff2a1a", 1, 4), "QZ_Luce_Bianca": ("#ffffff", 1, 3), "QZ_Specchio": ("#e3e8ea", 1, 0)}


def extra(nome):
    if nome in bpy.data.materials: return bpy.data.materials[nome]
    c, al, em = EXTRA[nome]; m = bpy.data.materials.new(nome); m.use_nodes = True; p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = srgb(c); p.inputs["Roughness"].default_value = .08; p.inputs["Alpha"].default_value = al
    p.inputs["Metallic"].default_value = float(nome == "QZ_Specchio")
    p.inputs["Emission Color"].default_value = srgb(c); p.inputs["Emission Strength"].default_value = em * .35
    return m


# ---------------------------------------------------------------- modello
class Asset:
    def __init__(s, nome, tex=1024):
        s.nome, s.tex, s.nodi, s.punti, s.mats = nome, tex, {}, {}, {}
        s.dir = os.path.join(USCITA, nome); os.makedirs(s.dir, exist_ok=True)

    def nodo(s, nome, perno=(0, 0, 0), padre=None, scosta=(0, 0, 0), extra=None):
        """perno = origine della parte mobile; scosta = spostamento durante la cottura, per non fare ombra sul resto.
        extra = nome di un materiale condiviso di EXTRA (vetro, spie), che non si cuoce."""
        s.nodi[nome] = dict(extra=extra, perno=Vector(perno), padre=padre, scosta=Vector(scosta), pezzi=[]); return nome

    def punto(s, nome, pos, dir=None, padre=None): s.punti[nome] = (Vector(pos), dir, padre)

    def add(s, nodo, pezzi, mat=None, peso=1.0):
        for o in (pezzi if isinstance(pezzi, (list, tuple)) else [pezzi]):
            if getattr(s, 'decima', 0) and sum(len(p.vertices) - 2 for p in o.data.polygons) > 40:
                d = o.modifiers.new('d', 'DECIMATE'); d.ratio = s.decima; u_ = o['uv']; applica(o); o['uv'] = u_
            o.data.materials.clear()
            if mat: o.data.materials.append(mat.m); s.mats[mat.m.name] = mat
            me = o.data
            if not o["uv"]:
                bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
                while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
                me.uv_layers.new(name="UV")
                bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
                bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0, scale_to_bounds=False)
                bpy.ops.object.mode_set(mode="OBJECT"); me = o.data
                n = len(me.loops); u = np.zeros(n * 2, "f"); me.uv_layers[0].data.foreach_get("uv", u); u = u.reshape(-1, 2)
                a3 = sum(p.area for p in me.polygons); a2 = 0
                for p in me.polygons:
                    q = u[p.loop_start:p.loop_start + p.loop_total]; a2 += abs(np.dot(q[:, 0], np.roll(q[:, 1], 1)) - np.dot(q[:, 1], np.roll(q[:, 0], 1))) / 2
                k = math.sqrt(a3 / max(a2, 1e-12))
            else:
                n = len(me.loops); u = np.zeros(n * 2, "f"); me.uv_layers[0].data.foreach_get("uv", u); u = u.reshape(-1, 2); k = 1
            u = u * k * peso
            me.uv_layers[0].data.foreach_set("uv", u.ravel()); me.uv_layers[0].name = "UV"
            at = me.attributes.new("pl", "FLOAT_VECTOR", "POINT")
            co = np.zeros(len(me.vertices) * 3, "f"); me.vertices.foreach_get("co", co); at.data.foreach_set("vector", co)
            s.nodi[nodo]["pezzi"].append(o)

    def _unisci(s, objs, nome):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = o.data.name = nome
        return o

    def chiudi(s, liscio=38, margine=None):
        """Unisce i pezzi per nodo, impacchetta le UV e rifinisce le normali."""
        for nome, nd in s.nodi.items():
            nd["ob"] = s._unisci(nd["pezzi"], nome)
        tutti = [n["ob"] for n in s.nodi.values()]; obs = [n["ob"] for n in s.nodi.values() if not n["extra"]]
        bpy.ops.object.select_all(action="DESELECT")
        for o in obs: o.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
        bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method="FRACTION", margin=margine or 4 / s.tex, shape_method="CONCAVE")
        bpy.ops.object.mode_set(mode="OBJECT")
        s.tri = 0
        for o in tutti:
            for p in o.data.polygons: p.use_smooth = True
            o.data.set_sharp_from_angle(angle=math.radians(liscio))
            o.modifiers.new("t", "TRIANGULATE"); w = o.modifiers.new("w", "WEIGHTED_NORMAL"); w.keep_sharp = True; w.weight = 80
            applica(o); s.tri += len(o.data.polygons)

    def cuoci(s, ao_dist=.25, ao_forza=.45):
        T = s.tex // (2 if BOZZA else 1); sc = bpy.context.scene
        cop = []
        for nd in s.nodi.values():
            if nd["extra"]: continue
            c = nd["ob"].copy(); c.data = nd["ob"].data.copy(); bpy.context.collection.objects.link(c); c.data.transform(Matrix.Translation(nd["scosta"])); cop.append(c)
        for nd in s.nodi.values(): nd["ob"].hide_render = True
        b = s._unisci(cop, "cottura")
        imgs = {}
        w = bpy.data.worlds.new("w"); sc.world = w; w.light_settings.distance = ao_dist
        for q, tipo, samp in (("col", "EMIT", 5), ("mr", "EMIT", 3), ("nor", "NORMAL", 6), ("ao", "AO", 16)):
            im = imgs[q] = bpy.data.images.new(q, T, T, float_buffer=True); im.colorspace_settings.name = "Non-Color"
            for m in s.mats.values():
                if m: m.canale(q, im)
            sc.cycles.samples = samp; sc.render.bake.margin = 8; sc.render.bake.use_clear = True; sc.render.bake.margin_type = "EXTEND"
            bpy.ops.object.select_all(action="DESELECT"); b.select_set(True); bpy.context.view_layer.objects.active = b
            bpy.ops.object.bake(type=tipo)
        px = {k: np.array(v.pixels[:], "f").reshape(T, T, 4) for k, v in imgs.items()}
        ao = px["ao"][..., 0]
        for asse in (0, 1): ao = (np.roll(ao, 1, asse) + 2 * ao + np.roll(ao, -1, asse)) / 4   # toglie la grana dei pochi campioni; il margine evita sbavature
        lin = np.clip(px["col"][..., :3] * (1 - ao_forza + ao_forza * ao)[..., None], 0, 1)
        sr = np.where(lin <= .0031308, lin * 12.92, 1.055 * np.power(np.maximum(lin, 1e-9), 1 / 2.4) - .055)
        from PIL import Image
        def salva(a, n): 
            p = os.path.join(s.dir, f"{s.nome}_{n}.png"); Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + .5).astype("uint8")).save(p, optimize=True); return p
        s.file = dict(col=salva(sr, "Colore"), nor=salva(px["nor"][..., :3], "Normali"),
                      mr=salva(np.dstack([px["mr"][..., 0], ao, np.zeros_like(ao), 1 - px["mr"][..., 2]]), "Maschera"))
        bpy.data.objects.remove(b)
        s._materiale_finale()

    def _materiale_finale(s):
        m = bpy.data.materials.new(s.nome); m.use_nodes = True; nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links.new
        def t(k, cs):
            n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(s.file[k]); n.image.colorspace_settings.name = cs; n.image.alpha_mode = "CHANNEL_PACKED"; return n
        c = t("col", "sRGB"); L(c.outputs[0], p.inputs["Base Color"])
        r = t("mr", "Non-Color"); sp = nt.nodes.new("ShaderNodeSeparateColor"); L(r.outputs[0], sp.inputs[0]); L(sp.outputs[0], p.inputs["Metallic"])
        inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1; L(r.outputs["Alpha"], inv.inputs[1]); L(inv.outputs[0], p.inputs["Roughness"])
        n = t("nor", "Non-Color"); nm = nt.nodes.new("ShaderNodeNormalMap"); L(n.outputs[0], nm.inputs["Color"]); L(nm.outputs[0], p.inputs["Normal"])
        for nd in s.nodi.values():
            nd["ob"].data.materials.clear(); nd["ob"].data.materials.append(extra(nd["extra"]) if nd["extra"] else m); nd["ob"].hide_render = False
            for pl in nd["ob"].data.polygons: pl.material_index = 0
        s.mat = m

    def monta(s):
        """Origini sui perni, gerarchia, punti di aggancio."""
        r = s.radice = bpy.data.objects.new(s.nome, None); bpy.context.collection.objects.link(r)
        for nome, nd in s.nodi.items():
            o = nd["ob"]; o.data.transform(Matrix.Translation(-nd["perno"]))
            if "pl" in o.data.attributes: o.data.attributes.remove(o.data.attributes["pl"])
            pd = s.nodi.get(nd["padre"]) if nd["padre"] else None
            o.parent = pd["ob"] if pd else r; o.matrix_parent_inverse = Matrix(); o.location = nd["perno"] - (pd["perno"] if pd else Vector())
        for nome, (pos, d, padre) in s.punti.items():
            e = bpy.data.objects.new(nome, None); bpy.context.collection.objects.link(e); e.empty_display_size = .03
            pd = s.nodi.get(padre) if padre else None
            e.parent = pd["ob"] if pd else r; e.location = pos - (pd["perno"] if pd else Vector())
            if d:  # asse Z di Unity (= Y di Blender) lungo d
                e.rotation_mode = "QUATERNION"; e.rotation_quaternion = Vector(d).normalized().to_track_quat("Y", "Z")
        bpy.context.view_layer.update()

    def esporta(s, nome=None, objs=None):
        """Converte le coordinate prima di esportare: in Unity ogni pezzo arriva con rotazione zero e scala uno."""
        from types import SimpleNamespace
        from io_scene_fbx import export_fbx_bin
        objs = objs or [s.radice] + list(s.radice.children_recursive)
        C = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # l'inversa di C e' C
        def gira():
            for o in objs:
                if o.type == "MESH": o.data.transform(C)
                else: o.rotation_mode = "QUATERNION"; o.rotation_quaternion = (C @ o.rotation_quaternion.to_matrix().to_4x4() @ C).to_quaternion()
                o.location = C @ o.location
            bpy.context.view_layer.update()
        gira()
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs: o.select_set(True)
        p = os.path.join(s.dir, (nome or s.nome) + ".fbx")
        export_fbx_bin.save(SimpleNamespace(report=lambda *a: print(*a)), bpy.context, filepath=p, use_selection=True, axis_forward="Z", axis_up="Y",
                            global_matrix=Matrix(), bake_space_transform=False, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                            mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP",
                            object_types={"EMPTY", "MESH"}, use_custom_props=False)
        gira()
        return p

    def lontano(s, rapporto):
        """Versione in un solo oggetto e con meno triangoli, per le postazioni lontane."""
        cop = []
        for nd in s.nodi.values():
            if nd["extra"]: continue
            c = nd["ob"].copy(); c.data = nd["ob"].data.copy(); c.parent = None; c.matrix_world = nd["ob"].matrix_world.copy(); bpy.context.collection.objects.link(c)
            c.data.transform(c.matrix_world); c.matrix_world = Matrix(); cop.append(c)
        o = s._unisci(cop, s.nome + "_lontano"); d = o.modifiers.new("d", "DECIMATE"); d.ratio = rapporto; applica(o)
        s.esporta(s.nome + "_lontano", [o]); s.tri_lontano = len(o.data.polygons); o.hide_render = True
        return o

    def scheda(s, **extra):
        bpy.context.view_layer.update()
        pts = [nd["ob"].matrix_world @ v.co for nd in s.nodi.values() for v in nd["ob"].data.vertices]
        mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
        u = lambda p: [round(p[0], 4), round(p[2], 4), round(p[1], 4)]
        d = dict(modello=s.nome, triangoli=s.tri, triangoli_lontano=getattr(s, "tri_lontano", None), texture=s.tex,
                 misure_m=dict(x=round(mx[0] - mn[0], 3), y=round(mx[2] - mn[2], 3), z=round(mx[1] - mn[1], 3)),
                 parti={n: dict(padre=v["padre"], perno_unity=u(v["perno"])) for n, v in s.nodi.items()},
                 punti={n: dict(padre=v[2], pos_unity=u(v[0]), avanti_unity=u(v[1]) if v[1] else None) for n, v in s.punti.items()}, **extra)
        json.dump(d, open(os.path.join(s.dir, s.nome + ".json"), "w"), indent=1, ensure_ascii=False)
        print("SCHEDA", s.nome, d["triangoli"], d["triangoli_lontano"], d["misure_m"])

    def tutto(s, lontano=None, viste=None, **k):
        s.chiudi(getattr(s, 'liscio', 38)); s.cuoci(**k); s.monta(); s.esporta()
        if lontano: s.lontano(lontano)
        s.scheda()
        foto(s, viste)


# ---------------------------------------------------------------- foto di controllo
def foto(a, viste=None, dim=(1100, 1100), campioni=None, nome="foto"):
    sc = bpy.context.scene
    pts = [o.matrix_world @ v.co for o in sc.objects if o.type == "MESH" and not o.hide_render for v in o.data.vertices]
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)]); c = (mn + mx) / 2; R = (mx - mn).length / 2
    aggiunti = []
    def luce(p, e, d, col=(1, 1, 1)):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e * R * R; l.size = d * R; l.color = col; o = bpy.data.objects.new("l", l); o.location = c + Vector(p) * R
        o.rotation_euler = (c - o.location).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); aggiunti.append(o)
    luce((-2.6, -2.6, 2.8), 190, 2.2); luce((3, -1.8, 1.2), 70, 2.5, (.93, .96, 1)); luce((.5, 3, 2.6), 130, 1.6)
    w = bpy.data.worlds.new("studio"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.62, .66, .70, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .55; sc.world = w
    bpy.ops.mesh.primitive_plane_add(size=600 * R, location=(c.x, c.y, mn.z - .0005 - (4 * R if any(v['el'] < 0 for v in viste or []) else 0))); pav = bpy.context.object; aggiunti.append(pav)
    pm = bpy.data.materials.new("pav"); pm.use_nodes = True; pm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.42, .44, .46, 1); pm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .7; pav.data.materials.append(pm)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .005; aggiunti.append(cam)
    sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
    sc.cycles.samples = campioni or 16; sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = [int(x * .75) for x in dim]
    out = []
    for i, v in enumerate(viste or [dict(az=-25, el=12)]):
        az, el = math.radians(v["az"]), math.radians(v["el"]); f = v.get("mm", 60); cam.data.lens = f
        t = Vector(v["su"]) if "su" in v else c; rr = v.get("r", R)
        d = rr / math.sin(math.atan(18 / f)) * 1.02
        cam.location = t + Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))) * d
        cam.rotation_euler = (t - cam.location).to_track_quat("-Z", "Y").to_euler()
        for n, o_ in ((n, a.nodi[n]["ob"]) for n in v.get("nascondi", ())): o_.hide_render = True
        for n, (asse, g) in v.get("posa", {}).items(): a.nodi[n]["ob"].rotation_euler["xyz".index(asse)] = math.radians(g)
        p = os.path.join(a.dir, f"{a.nome}_{nome}{i + 1}.png"); sc.render.filepath = p; bpy.ops.render.render(write_still=True); out.append(p)
        for n in v.get("posa", {}): a.nodi[n]["ob"].rotation_euler = (0, 0, 0)
    for o in aggiunti: bpy.data.objects.remove(o)
    return out
