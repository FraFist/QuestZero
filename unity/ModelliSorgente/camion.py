"""Autopompa dei Vigili del Fuoco, inventata: nessun marchio ne' stemma. Fronte +Y (in Unity +Z), 8,0 x 2,5 x 3,3 m."""
import os, sys, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import qz
from qz import *
qz.EXTRA["QZ_Lampeggiante_Blu"] = ("#1546ff", 1, 4)
W = 1.25; ANT, POST = 2.55, -1.95; RR = .50


def arco(y0, r, z0, n=10): return [(y0 + r * math.cos(a), z0 + math.sqrt(max(r * r - (r * math.cos(a)) ** 2, 0)) * 1.0) for a in [math.pi - math.pi * i / n for i in range(n + 1)]]
def fianco(cont, x0, x1, r=.05, seg=2):
    """Contorno (y, z) estruso da x0 a x1."""
    bm = bmesh.new(); vs = [bm.verts.new((x0, a, b)) for a, b in cont]; bm.faces.new(vs); g = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    for v in g["geom"]:
        if isinstance(v, bmesh.types.BMVert): v.co.x = x1
    return smussa(qz._obj(bm), r, seg, 28)
def sp(o): return copia(o, Matrix.Scale(-1, 4, (1, 0, 0)))
def due(o):
    b = sp(o); b.data.flip_normals(); return [o, b]
def serranda(y0, y1, z0, z1, n):
    """Doghe orizzontali sul fianco +x."""
    bm = bmesh.new(); p = (z1 - z0) / n; pr = []
    for i in range(n): z = z0 + i * p; pr += [(W + .004, z), (W + .014, z + p * .22), (W + .014, z + p * .80)]
    pr.append((W + .004, z1)); a = [bm.verts.new((x, y0, z)) for x, z in pr]; b = [bm.verts.new((x, y1, z)) for x, z in pr]
    for i in range(len(pr) - 1): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    me = bpy.data.meshes.new("s"); bm.normal_update(); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); o["uv"] = False; return o
def telaio(y0, y1, z0, z1, s, x, d, r=.004): return [box((d, y1 - y0, s), (x, (y0 + y1) / 2, z0 + s / 2), r, 1), box((d, y1 - y0, s), (x, (y0 + y1) / 2, z1 - s / 2), r, 1), box((d, s, z1 - z0 - 2 * s), (x, y0 + s / 2, (z0 + z1) / 2), r, 1), box((d, s, z1 - z0 - 2 * s), (x, y1 - s / 2, (z0 + z1) / 2), r, 1)]
def pannello(pts, x, d, r=.0):
    """Lastra sul fianco +x, contorno (y, z)."""
    return fianco(pts, x, x + d, r, 1)


def camion():
    pulisci(); a = Asset("Camion_VVF", 2048); T = dict(sporco=.45, col_sporco="#3a332b")
    dl = lambda f, y, z, w, h, face: dict(file=f, pos=(0, y, z), dim=(w, h), faccia=face, ruvido=.35)
    ros = Mat("rosso", "#b0130e", 0, .24, var=.05, scala_var=2, usura=(.12, "#5a0f0b", 0, .6), spigolo=.004, **T, decal=[dl("vvf_bianco", -1.55, 2.815, 2.6, .235, "x"), dl("vvf_bianco", -1.55, 2.815, 2.6, .235, "-x"), dict(file="vvf_bianco", pos=(0, 0, 1.36), dim=(1.75, .155), faccia="y", ruvido=.35)])
    bia = Mat("bianco", "#e4e4df", 0, .30, var=.05, scala_var=2, **T); ner = Mat("nero", "#141517", 0, .55, var=.1, usura=(.2, "#3c3d3f", 0, .7), grana=.12, scala_grana=250, **T); tel = Mat("telaio", "#1b1c1d", 0, .75, var=.2, sporco=.8, col_sporco="#40372c")
    gom = Mat("gomma", "#19191a", 0, .85, var=.2, sporco=.6, col_sporco="#4a4238", grana=.2, scala_grana=200); cer = Mat("cerchio", "#a9acaf", .7, .38, var=.1, sporco=.8, col_sporco="#3b332a"); allu = Mat("alluminio", "#b4b8bb", 1, .36, var=.08, scala_var=4, sporco=.45); vet = Mat("vetro", "#0b1013", 0, .05, var=.02, sporco=.15)
    chi = Mat("faro", "#dfe4e6", .3, .10, var=.02, sporco=.3); rss = Mat("fanale", "#a30d0a", 0, .15, var=.02, sporco=.2); ara = Mat("freccia", "#d8660c", 0, .18, var=.02, sporco=.2); fas = Mat("fasce", "#d8bd1c", 0, .35, var=.05, sporco=.4, decal=[dict(file="fasce_retro", pos=(0, 0, .80), dim=(2.34, .20), faccia="-y", ruvido=.35)]); luce = Mat("spento", "#ffffff", 0, .2)
    a.nodo("Carrozzeria"); C = "Carrozzeria"
    # cabina doppia
    z0 = .62; cab = [(1.02, z0)] + arco(ANT, .66, z0) + [(3.86, z0), (3.98, .80), (4.0, 1.62), (3.72, 2.78), (3.52, 2.96), (1.02, 2.96)]
    a.add(C, fianco(cab, -W, W, .055, 3), ros)
    # corpo con vano ruota
    a.add(C, fianco([(-3.92, z0)] + arco(POST, .66, z0) + [(.94, z0), (.94, 3.0), (-3.92, 3.0)], -W, W, .035, 2), ros)
    a.add(C, box((2.30, .10, 2.1), (0, .98, 1.75), 0), ner)
    a.add(C, [box((.9, 7.3, .26), (0, -.1, .60), .01, 1), box((1.9, 1.28, .5), (0, ANT, .93), 0), box((1.9, 1.28, .5), (0, POST, .93), 0), cil(.09, 1.9, (-.95, ANT, RR), "x", 10), cil(.12, 1.9, (-.95, POST, RR), "x", 10), box((1.9, 1.5, .34), (0, .35, .50), .03, 1)], tel)
    # parafanghi neri
    for y in (ANT, POST):
        q = arco(y, .66, z0, 12); r_ = arco(y, .735, z0 - .015, 12); o = pannello(q + r_[::-1], W - .02, .055, .006); a.add(C, due(o), ner)
    # vetri: parabrezza inclinato e finestrini
    n = Vector((0, 1.16, .28)).normalized(); up = Vector((0, -.28, 1.16)).normalized(); cen = Vector((0, 3.865, 2.18)); M = Matrix((( -1, 0, 0, 0), (0, up.y, n.y, 0), (0, up.z, n.z, 0), (0, 0, 0, 1))).transposed().transposed()
    def davanti(w, h, r, d, dz=0., scost=0.):
        bm = bmesh.new(); vs = [bm.verts.new(cen + Vector((x, 0, 0)) + up * (zz + dz) + n * scost) for x, zz in rett(w, h, r, 4)]; bm.faces.new(vs); g = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); [setattr(v, "co", v.co + n * d) for v in g["geom"] if isinstance(v, bmesh.types.BMVert)]; return qz._obj(bm)
    a.add(C, davanti(2.36, .98, .10, .012, 0, -.002), ner); a.add(C, davanti(2.26, .88, .08, .006, 0, .009), vet)
    for x in (-.62, .10): a.add(C, tubo([cen + Vector((x, 0, 0)) - up * .47 + n * .035, cen + Vector((x + .30, 0, 0)) - up * .20 + n * .03, cen + Vector((x + .52, 0, 0)) - up * .02 + n * .026], .009, 5, 4), ner)
    fin = [[(2.02, 1.76), (3.70, 1.72), (3.77, 1.86), (3.60, 2.62), (3.50, 2.70), (2.10, 2.70), (2.02, 2.62)], [(1.16, 1.76), (1.80, 1.76), (1.88, 1.84), (1.88, 2.62), (1.80, 2.70), (1.24, 2.70), (1.16, 2.62)]]
    for f in fin:
        cy = sum(p[0] for p in f) / len(f); cz = sum(p[1] for p in f) / len(f); a.add(C, due(pannello([(cy + (y - cy) * 1.05, cz + (z - cz) * 1.09) for y, z in f], W - .01, .018, .004)), ner); a.add(C, due(pannello(f, W - .004, .017, 0)), vet)
    a.add(C, due(pannello([(2.80, 1.73), (2.86, 1.73), (2.86, 2.70), (2.80, 2.70)], W, .015)), ner)
    # porte: fughe, maniglie, fascia bianca
    fu = lambda y0, z0_, y1, z1_: box((.006, max(abs(y1 - y0), .010), max(abs(z1_ - z0_), .010)), (W + .0008, (y0 + y1) / 2, (z0_ + z1_) / 2), 0)
    for q in ((1.95, .95, 1.95, 2.78), (1.10, .72, 1.10, 2.78), (3.80, 1.28, 3.80, 1.66), (1.10, 2.78, 3.55, 2.78), (1.10, .72, 1.84, .72), (1.95, 1.18, 2.02, 1.18)): a.add(C, due(fu(*q)), ner)
    for y in (2.10, 1.24): a.add(C, due(box((.035, .19, .035), (W + .022, y, 1.60), .008, 1)), ner); a.add(C, due(box((.008, .24, .075), (W + .002, y, 1.60), .002, 1)), ner)
    a.add(C, due(box((.008, 2.84, .17), (W + .001, 2.44, 1.42), 0)), bia)
    # specchi, maniglioni, gradini
    for s in (1, -1):
        a.add(C, [tubo([(s * (W - .02), 3.72, 2.50), (s * (W + .18), 3.90, 2.48), (s * (W + .20), 3.92, 2.10), (s * (W - .02), 3.84, 1.95)], .013, 6, 9), box((.20, .075, .42), (s * (W + .19), 3.90, 2.26), .025, 2), box((.20, .075, .17), (s * (W + .19), 3.90, 1.93), .025, 1)], ner); a.add(C, box((.165, .008, .37), (s * (W + .19), 3.862, 2.26), .003, 1), vet)
        a.add(C, [tubo([(s * (W + .0), 1.99 + d, 1.05), (s * (W + .045), 1.99 + d, 1.10), (s * (W + .045), 1.99 + d, 1.50), (s * (W + .0), 1.99 + d, 1.55)], .012, 6, 6) for d in (.0, -.92)], allu)
        a.add(C, [box((.12, .60, .03), (s * (W - .05), 1.48, z), .006, 1) for z in (.40, .64)] + [box((.10, .03, .30), (s * (W - .06), 1.48 + d, .53), .004, 1) for d in (-.28, .28)], ner)
    # frontale
    a.add(C, box((2.50, .20, .40), (0, 3.99, .60), .05, 3), ner); a.add(C, box((1.72, .03, .34), (0, 3.995, 1.03), .02, 2), ner); a.add(C, [box((1.62, .035, .030), (0, 4.004, .92 + .068 * i), .006, 1) for i in range(4)], tel)
    a.add(C, box((.50, .02, .11), (0, 4.095, .60), .006, 1), bia)
    for s in (1, -1): a.add(C, box((.36, .06, .25), (s * 1.02, 3.985, 1.03), .03, 2), ner); a.add(C, [cil(.085, .012, (s * .955, 4.012, 1.035), "y", 16, .004), cil(.062, .012, (s * 1.12, 4.012, 1.035), "y", 14, .004), cil(.052, .012, (s * .92, 4.088, .60), "y", 12, .004)], chi); a.add(C, box((.05, .05, .20), (s * 1.215, 3.985, 1.03), .012, 1), ara)
    # serrande, montanti e pannello pompa
    for y0, y1, z, k in ((-.62, .86, .74, 24), (-1.22, -.72, 1.42, 15), (-2.68, -1.32, 1.42, 15), (-3.84, -2.78, .74, 24)):
        if y1 - y0 < .6: continue
        a.add(C, due(serranda(y0 + .03, y1 - .03, z + .03, 2.60, k)), allu); a.add(C, sum([due(o) for o in telaio(y0, y1, z, 2.64, .035, W + .006, .026)], []), allu); a.add(C, due(box((.03, .30, .028), (W + .028, (y0 + y1) / 2, z + .10), .008, 1)), ner)
    a.add(C, due(box((.008, .46, 1.18), (W + .001, -.97, 2.02), 0)), allu)
    a.add(C, due(box((.010, 4.82, .055), (W + .001, -1.48, 2.665), 0)), bia)
    for y, z, r in ((-1.08, 1.75, .050), (-.86, 1.75, .050), (-.97, 2.35, .040)):
        for s in (1, -1): a.add(C, [cil(r, .05, (s * (W + .002), y, z), "x" if s > 0 else "-x", 14, .006), cil(r * .62, .085, (s * (W + .002), y, z), "x" if s > 0 else "-x", 12, .004)], ner if z > 2 else cer)
    # retro
    a.add(C, box((1.62, .025, 1.94), (0, -3.925, 1.72), .008, 1), allu); d = serranda(-.75, .75, .84, 2.60, 26); d.data.transform(Matrix.Translation((0, -3.93 + W, 0)) @ Matrix.Rotation(-math.pi / 2, 4, "Z")); a.add(C, d, allu)
    a.add(C, box((2.40, .14, .26), (0, -3.95, .80), .02, 1), fas); a.add(C, box((2.30, .30, .05), (0, -3.98, .62), .01, 1), allu)
    for s in (1, -1): a.add(C, box((.14, .05, .40), (s * 1.10, -3.93, 1.18), .015, 1), ner); a.add(C, box((.11, .03, .22), (s * 1.10, -3.955, 1.10), .008, 1), rss); a.add(C, box((.11, .03, .10), (s * 1.10, -3.955, 1.29), .008, 1), ara); a.add(C, [tubo([(s * .96, -3.93, 1.0), (s * .96, -4.02, 1.03), (s * .96, -4.02, 2.65), (s * .96, -3.93, 2.70)], .016, 6, 8)], allu)
    # tetto: mancorrenti, casse, scala
    a.add(C, sum([due(box((.045, 4.80, .16), (W - .04, -1.49, 3.06), .008, 1))], []), allu); a.add(C, [box((2.4, .045, .16), (0, y, 3.06), .008, 1) for y in (.90, -3.88)], allu)
    a.add(C, [box((.62, 1.9, .20), (.80, -2.6, 3.09), .02, 1), box((.62, 1.6, .20), (.80, -.35, 3.09), .02, 1)], ros); sc_ = []
    for k, (dx, dz) in enumerate(((0, 0), (0, .085))):
        w_ = .24 - .035 * k; sc_ += [box((.028, 4.5 - .3 * k, .072), (-.55 + s * w_, -1.45, 3.17 + dz), .005, 1) for s in (1, -1)]; sc_ += [box((w_ * 2, .026, .026), (-.55, -3.55 + .15 * k + .30 * i, 3.17 + dz), 0) for i in range(15 - k)]
    a.add(C, sc_, allu); a.add(C, [box((.62, .05, .05), (-.55, y, 3.11), .006, 1) for y in (-3.0, .1)], ner)
    a.add(C, [cil(.075, .10, (-.55 + 1.2, .62, 3.0), "z", 12, .01), tubo([(.65, .62, 3.10), (.65, .62, 3.22), (.65, .52, 3.27), (.65, -.0, 3.25)], .045, 8, 8)], cer)
    # lampeggianti: barra sulla cabina e due sul retro
    a.add(C, [box((1.60, .26, .05), (0, 3.05, 2.985), .012, 1), box((.24, .24, .13), (0, 3.05, 3.055), .02, 1)], ner); a.add(C, [cil(.075, .03, (s * 1.08, -3.72, 3.0), "z", 14, .005) for s in (1, -1)], ner)
    a.nodo("Lampeggianti", (0, 3.05, 3.07), extra="QZ_Lampeggiante_Blu"); a.add("Lampeggianti", [box((.62, .225, .115), (s * .455, 3.05, 3.065), .035, 3) for s in (1, -1)] + [cil(.062, .13, (s * 1.08, -3.72, 3.03), "z", 14, .025) for s in (1, -1)], luce)
    a.nodo("Fari", (0, 4.0, 1.03), extra="QZ_Luce_Bianca"); a.add("Fari", [cil(.060, .005, (s * .955, 4.0245, 1.035), "y", 16) for s in (1, -1)], luce)
    # ruote
    for nome, y, s, doppia in (("Ruota_AntSx", ANT, -1, 0), ("Ruota_AntDx", ANT, 1, 0), ("Ruota_PostSx", POST, -1, 1), ("Ruota_PostDx", POST, 1, 1)):
        L = .56 if doppia else .30; xe = W - .03; ce = (s * (xe - L / 2), y, RR); a.nodo(nome, ce, scosta=(s * 1.5, 0, 0)); ax = "x" if s > 0 else "-x"; b0 = (s * (xe - L), y, RR)
        def gommone(x0): h = .285; return tornio([(.27, .02), (.36, .0), (.455, .012), (.488, .035), (.5, .07), (.5, h - .07), (.488, h - .035), (.455, h - .012), (.36, h), (.27, h - .02)], (s * x0, y, RR), ax, 26)
        for x0 in ((xe - .285, xe - L) if doppia else (xe - .285,)): a.add(nome, gommone(x0), gom)
        i = xe - .285; pr = [(.285, .255), (.268, .262), (.25, .235), (.235, .10), (.16, .085), (.15, .13), (.085, .135), (.08, .19), (0, .195)] if doppia else [(.285, .255), (.268, .262), (.25, .235), (.24, .19), (.17, .225), (.12, .24), (.085, .235), (.08, .275), (0, .28)]
        a.add(nome, tornio(pr, (s * i, y, RR), ax, 22), cer); pz_ = .085 if doppia else .215; a.add(nome, [cil(.014, .03, (s * (i + pz_), y + .195 * math.cos(t), RR + .195 * math.sin(t)), ax, 6) for t in [2 * math.pi * k / 8 for k in range(8)]], tel)
    a.punto("Posto_Scesa", (1.9, 1.5, 0)); return a


if __name__ == "__main__":
    a = camion(); a.chiudi(); print("TRI", a.tri, {k: len(n["ob"].data.polygons) for k, n in a.nodi.items()})
    if "forma" in sys.argv:
        for m in a.mats.values(): m.canale("nor", bpy.data.images.new("x", 4, 4)); m.s = 0
        for m in a.mats.values(): m.L(m.col, m.em.inputs[0]); p = m.bsdf; m.L(m.col, p.inputs["Base Color"])
        for nd in a.nodi.values():
            if nd["extra"]: nd["ob"].data.materials.clear(); nd["ob"].data.materials.append(extra(nd["extra"]))
    else: a.cuoci(ao_dist=.5); a.monta(); a.esporta(); a.lontano(.28); a.scheda()
    import foto_mie; foto_mie.camion(a.dir + "/" + a.nome)
