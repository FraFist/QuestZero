"""Cielo e orizzonte in una sola immagine a 360 gradi (originale): colline, filari, capannoni, strada. Vista dal centro del piazzale a 1,65 m."""
import os, sys, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from mathutils import Vector, noise
W = int(sys.argv[1]) if len(sys.argv) > 1 else 1024; OUT = os.environ.get("QZ_USCITA", "/home/user/lav/out") + "/Esterno/Cielo_Panorama.png"; random.seed(4)
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = 20; s.cycles.use_denoising = True; s.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; nt = w.node_tree; N = nt.nodes.new; L = nt.links.new; bg = nt.nodes["Background"]
geo = N("ShaderNodeTexCoord"); sx = N("ShaderNodeSeparateXYZ"); L(geo.outputs["Generated"], sx.inputs[0])
def M(op, a, b=None, clamp=False):
    n = N("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None: continue
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: L(v, n.inputs[i])
    return n.outputs[0]
def R(v, a, b): n = N("ShaderNodeMapRange"); n.interpolation_type = "SMOOTHSTEP"; L(v, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
def X(f, a, b):
    n = N("ShaderNodeMix"); n.data_type = "RGBA"
    for i, v in ((0, f), (6, a), (7, b)):
        if isinstance(v, tuple): n.inputs[i].default_value = (*v, 1)
        else: L(v, n.inputs[i])
    return n.outputs[2]
z = sx.outputs[2]; e = M("POWER", M("MAXIMUM", z, 0.), .55); cielo = X(e, (.62, .74, .86), (.085, .22, .52))
# nuvole su un piano a quota costante, piu' fitte verso l'orizzonte
k = M("DIVIDE", 1., M("ADD", M("MAXIMUM", z, 0.), .10)); c = N("ShaderNodeCombineXYZ"); L(M("MULTIPLY", sx.outputs[0], k), c.inputs[0]); L(M("MULTIPLY", sx.outputs[1], k), c.inputs[1])
def no(sc, det, off):
    n = N("ShaderNodeTexNoise"); mp = N("ShaderNodeMapping"); L(c.outputs[0], mp.inputs["Vector"]); mp.inputs["Location"].default_value = off; L(mp.outputs[0], n.inputs["Vector"]); n.inputs["Scale"].default_value = sc; n.inputs["Detail"].default_value = det; n.inputs["Roughness"].default_value = .58; n.inputs["Distortion"].default_value = .25; return n.outputs[0]
n1 = no(.55, 9, (3, 1, 0)); n2 = no(.55, 9, (3.10, 1.07, .03)); d = R(n1, .50, .70); luce = R(M("SUBTRACT", n1, n2), -.05, .07); nub = X(luce, (.60, .66, .73), (.98, .98, .97)); col = X(M("MULTIPLY", d, R(z, .01, .14)), cielo, nub); v = R(no(1.1, 6, (8, 2, 0)), .52, .85); col = X(M("MULTIPLY", v, .30), col, (.90, .93, .96)); col = X(R(z, .10, -.01), col, (.80, .86, .90)); L(col, bg.inputs[0]); bg.inputs[1].default_value = 1.0
sole = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sole.data.energy = 2.4; sole.rotation_euler = (math.radians(46), 0, math.radians(125)); bpy.context.collection.objects.link(sole)
FO = (.80, .86, .90)
def mat(nome, c1, c2=None, sc=.2, dist=0.):
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt_ = m.node_tree; p = nt_.nodes["Principled BSDF"]; p.inputs["Roughness"].default_value = 1; p.inputs["Specular IOR Level"].default_value = 0
    t = nt_.nodes.new("ShaderNodeTexNoise"); g = nt_.nodes.new("ShaderNodeNewGeometry"); nt_.links.new(g.outputs["Position"], t.inputs["Vector"]); t.inputs["Scale"].default_value = sc; t.inputs["Detail"].default_value = 6; r = nt_.nodes.new("ShaderNodeMix"); r.data_type = "RGBA"; nt_.links.new(t.outputs[0], r.inputs[0]); r.inputs[6].default_value = (*c1, 1); r.inputs[7].default_value = (*(c2 or c1), 1); nt_.links.new(r.outputs[2], p.inputs["Base Color"])
    em = nt_.nodes.new("ShaderNodeEmission"); em.inputs[0].default_value = (*FO, 1); mx = nt_.nodes.new("ShaderNodeMixShader"); cd = nt_.nodes.new("ShaderNodeCameraData"); q = nt_.nodes.new("ShaderNodeMath"); q.operation = "MULTIPLY"; q.inputs[1].default_value = -1 / 2600; ex = nt_.nodes.new("ShaderNodeMath"); ex.operation = "EXPONENT"; iv = nt_.nodes.new("ShaderNodeMath"); iv.operation = "SUBTRACT"; iv.inputs[0].default_value = 1
    nt_.links.new(cd.outputs["View Distance"], q.inputs[0]); nt_.links.new(q.outputs[0], ex.inputs[0]); nt_.links.new(ex.outputs[0], iv.inputs[1]); nt_.links.new(iv.outputs[0], mx.inputs[0]); nt_.links.new(p.outputs[0], mx.inputs[1]); nt_.links.new(em.outputs[0], mx.inputs[2]); nt_.links.new(mx.outputs[0], nt_.nodes["Material Output"].inputs[0]); return m
def ogg(n, v, f, m): me = bpy.data.meshes.new(n); me.from_pydata(v, [], f); me.materials.append(m); o = bpy.data.objects.new(n, me); bpy.context.collection.objects.link(o); return o
campo = mat("campo", (.13, .16, .055), (.27, .24, .11), .012); ogg("campo", [(-6000, -6000, 0), (6000, -6000, 0), (6000, 6000, 0), (-6000, 6000, 0)], [(0, 1, 2, 3)], campo)
# colline in tre file
for r0, h, c1, c2 in ((1500, 60, (.07, .11, .04), (.14, .16, .07)), (2600, 150, (.06, .09, .05), (.11, .13, .07)), (4600, 420, (.07, .09, .08), (.10, .12, .10))):
    n_ = 360; v = []; f = []
    for i in range(n_):
        a = 2 * math.pi * i / n_; q = noise.fractal(Vector((math.cos(a) * 2.4 + r0, math.sin(a) * 2.4, 0)), 1., 2.1, 6); alt = h * max(.05, .45 + .75 * q)
        for rr, zz in ((r0, -2), (r0 * 1.10, alt * .55), (r0 * 1.22, alt)): v.append((math.cos(a) * rr, math.sin(a) * rr, zz))
    for i in range(n_):
        j = (i + 1) % n_
        for k_ in range(2): f.append((i * 3 + k_, j * 3 + k_, j * 3 + k_ + 1, i * 3 + k_ + 1))
    o = ogg("colle", v, f, mat("colle%d" % r0, c1, c2, .02)); [setattr(p, "use_smooth", True) for p in o.data.polygons]
# alberi: chiome fatte di foglie sparse, copiate
fo = [mat("f%d" % i, a, b, 1.4) for i, (a, b) in enumerate((((.045, .085, .02), (.10, .15, .035)), ((.06, .09, .03), (.15, .16, .05)), ((.03, .06, .025), (.06, .10, .04))))]; tr = mat("tronco", (.08, .06, .045), (.14, .11, .08), 3)
def albero(i, h, larg, pioppo=False):
    v, f = [], []; g = random.Random(i); P_ = []
    if pioppo:
        for _ in range(5200):
            t_ = g.random() ** .85; a_ = g.uniform(0, 6.283); rr = larg * .46 * (math.sin(math.pi * min(1, t_ * .93 + .07)) ** .6) * (.75 + .5 * noise.noise(Vector((math.cos(a_) * 1.5, math.sin(a_) * 1.5, t_ * 9 + i * 7)))) * g.uniform(.6, 1.05); P_.append((Vector((math.cos(a_) * rr, math.sin(a_) * rr, h * (.10 + .90 * t_))), Vector((math.cos(a_), math.sin(a_), g.uniform(-.3, .6))), .17))
    else:
        for _ in range(26):
            a_ = g.uniform(0, 6.283); t_ = g.random(); R_ = larg * .62 * math.sin(math.pi * (.18 + .74 * t_)) * g.uniform(.35, 1.); bx, by, bz, br = math.cos(a_) * R_, math.sin(a_) * R_, h * (.34 + .58 * t_), larg * g.uniform(.13, .25)
            for _ in range(260):
                d_ = Vector((g.gauss(0, 1), g.gauss(0, 1), g.gauss(0, .8))).normalized(); P_.append((Vector((bx, by, bz)) + d_ * br * g.uniform(.45, 1.25), d_, .17))
    for p, d_, q_ in P_:
        d_ = (d_.normalized() + Vector((g.uniform(-.7, .7), g.uniform(-.7, .7), g.uniform(-.7, .7)))).normalized(); t = d_.cross(Vector((g.random(), g.random(), g.random()))).normalized() * q_; u_ = d_.cross(t).normalized() * q_; n0 = len(v); v += [p - t - u_, p + t - u_, p + t + u_, p - t + u_]; f.append((n0, n0 + 1, n0 + 2, n0 + 3))
    o = ogg("alb", v, f, fo[i % 3]); me = o.data; bpy.context.collection.objects.unlink(o)
    a = [(math.cos(q) * .16, math.sin(q) * .16) for q in [2 * math.pi * j / 7 for j in range(7)]]; T = ogg("tr", [(x, y, 0) for x, y in a] + [(x * .5, y * .5, h * .6) for x, y in a], [(j, (j + 1) % 7, 7 + (j + 1) % 7, 7 + j) for j in range(7)], tr); tm = T.data; bpy.context.collection.objects.unlink(T); return me, tm
AL = [albero(i, 7 + i % 3, 5.5 + i % 2) for i in range(5)]; PI = [albero(10 + i, 14 + i, 3.2, True) for i in range(3)]
def pianta(x, y, k, S=AL):
    me, tm = random.choice(S); r = random.uniform(0, 6.3)
    for q in (me, tm): o = bpy.data.objects.new("a", q); bpy.context.collection.objects.link(o); o.location = (x, y, -.1); o.scale = (k, k, k * random.uniform(.9, 1.15)); o.rotation_euler = (0, 0, r)
CX, CY = 15.4, -16.5
def filare(x0, y0, x1, y1, passo, S=AL, k=1.):
    n_ = int(math.hypot(x1 - x0, y1 - y0) / passo)
    for i in range(n_ + 1): t = i / max(n_, 1); pianta(x0 + (x1 - x0) * t + random.uniform(-.8, .8), y0 + (y1 - y0) * t + random.uniform(-.8, .8), k * random.uniform(.8, 1.2), S)
filare(-75, 90, 60, 80, 7.5); filare(-95, -90, -85, 80, 9); filare(90, -130, 100, -20, 10, PI); filare(80, 60, 200, 130, 9); filare(-60, -120, 60, -125, 8); filare(-260, 200, 250, 260, 11, k=1.3); filare(-280, -240, -260, 190, 12, k=1.3); filare(260, -300, 300, 240, 12, k=1.3); filare(105, 40, 98, 100, 8); filare(-70, -110, -78, -60, 7, PI); filare(-200, -260, 240, -280, 11, k=1.3)
for _ in range(520): a = random.uniform(0, 6.283); r = random.uniform(320, 1300); pianta(CX + math.cos(a) * r, CY + math.sin(a) * r, random.uniform(1.1, 2.0))
# capannoni vicini, colori diversi, con finestre e portoni
gr = mat("vetri", (.05, .07, .09)); por = mat("porte", (.32, .34, .35)); tet = mat("tetto", (.30, .30, .30), (.36, .35, .34), .3)
def capannone(x, y, lx, ly, h, col_, g=0.):
    m = mat("mu%d_%d" % (x, y), col_, tuple(c_ * .88 for c_ in col_), .15); c_, s_ = math.cos(g), math.sin(g); P = lambda a, b, z_: (x + a * c_ - b * s_, y + a * s_ + b * c_, z_); X_, Y_ = lx / 2, ly / 2
    ogg("cap", [P(-X_, -Y_, 0), P(X_, -Y_, 0), P(X_, Y_, 0), P(-X_, Y_, 0), P(-X_, -Y_, h), P(X_, -Y_, h), P(X_, Y_, h), P(-X_, Y_, h)], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m); ogg("te", [P(-X_ - .3, -Y_ - .3, h + .02), P(X_ + .3, -Y_ - .3, h + .02), P(X_ + .3, Y_ + .3, h + .02), P(-X_ - .3, Y_ + .3, h + .02), P(0, -Y_, h + 1.6), P(0, Y_, h + 1.6)], [(0, 4, 5, 3), (4, 1, 2, 5), (0, 1, 4), (3, 5, 2)], tet)
    for sg in (1, -1):
        for i in range(int(lx // 8)): a = -X_ + 4 + i * 8; b = sg * (Y_ + .05); ogg("v", [P(a - 2.4, b, h * .72), P(a + 2.4, b, h * .72), P(a + 2.4, b, h * .85), P(a - 2.4, b, h * .85)], [(0, 1, 2, 3)], gr); (ogg("p", [P(a - 1.8, b, 0), P(a + 1.8, b, 0), P(a + 1.8, b, 3.8), P(a - 1.8, b, 3.8)], [(0, 1, 2, 3)], por) if i % 2 == 0 else None)
        for i in range(int(ly // 8)): a = -Y_ + 4 + i * 8; b = sg * (X_ + .05); ogg("v", [P(b, a - 2.4, h * .72), P(b, a + 2.4, h * .72), P(b, a + 2.4, h * .85), P(b, a - 2.4, h * .85)], [(0, 1, 2, 3)], gr); (ogg("p", [P(b, a - 1.8, 0), P(b, a + 1.8, 0), P(b, a + 1.8, 3.8), P(b, a - 1.8, 3.8)], [(0, 1, 2, 3)], por) if i % 2 else None)
capannone(125, 10, 70, 44, 10, (.55, .57, .58)); capannone(135, -75, 60, 50, 12, (.42, .45, .47), .03); capannone(120, 105, 56, 40, 9, (.60, .56, .48), -.05); capannone(20, 165, 90, 40, 10, (.50, .53, .56), .04); capannone(-95, 150, 50, 36, 8, (.62, .60, .55), .2); capannone(-150, 10, 50, 80, 11, (.36, .44, .52), .06); capannone(-140, -130, 60, 44, 9, (.60, .60, .58), -.1); capannone(10, -185, 100, 46, 11, (.56, .57, .57), .02); capannone(130, -190, 60, 60, 13, (.48, .50, .50), .1)
c = bpy.data.cameras.new("c"); c.type = "PANO"; c.panorama_type = "EQUIRECTANGULAR"; c.clip_end = 20000; o = bpy.data.objects.new("c", c); bpy.context.collection.objects.link(o); s.camera = o; o.location = (-9, 7, 1.65) if "pr" in sys.argv else (CX, 7, 1.65); o.rotation_euler = (math.pi / 2, 0, -math.pi / 2)
s.render.resolution_x, s.render.resolution_y = W, W // 2; s.render.filepath = OUT if W > 2000 else "/tmp/pano.png"; bpy.ops.render.render(write_still=True)
