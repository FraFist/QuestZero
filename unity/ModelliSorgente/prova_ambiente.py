"""Immagine di prova: un tratto di magazzino con modelli e superfici finiti. Serve a giudicare colori e proporzioni, non e' il gioco. Uso: python prova_ambiente.py <uscita.png> [campioni] [vista]"""
import sys, os, math, random, glob
import bpy
from mathutils import Matrix, Vector
QUI = os.path.dirname(os.path.abspath(__file__)); MOD = os.path.join(QUI, "../Assets/QuestZero/Modelli"); SUP = os.path.join(MOD, "Superfici")
if not os.path.isdir(SUP): SUP = "/tmp/work/superfici"
USC, CAMP, VISTA = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 48, sys.argv[3] if len(sys.argv) > 3 else "corsia"
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; R = random.Random(12)


def dove(nome):
    """Cartella del modello: quella pubblicata, o le bozze indicate in QZ_BOZZE."""
    for b in (MOD, os.environ.get("QZ_BOZZE", "")):
        if b and os.path.exists(os.path.join(b, nome, nome + ".fbx")): return os.path.join(b, nome)


def mat(nome, cartella, prefisso, alfa=False, scala=(1, 1), forza=1.0):
    if nome in bpy.data.materials: return bpy.data.materials[nome]
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links.new
    tc = nt.nodes.new("ShaderNodeUVMap"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (*scala, 1); L(tc.outputs[0], mp.inputs[0])
    def t(k, cs): n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(os.path.join(cartella, f"{prefisso}_{k}.png"), check_existing=True); n.image.colorspace_settings.name = cs; n.image.alpha_mode = "CHANNEL_PACKED"; L(mp.outputs[0], n.inputs[0]); return n
    c = t("Colore", "sRGB"); L(c.outputs[0], p.inputs["Base Color"]); r = t("Maschera", "Non-Color"); s = nt.nodes.new("ShaderNodeSeparateColor"); L(r.outputs[0], s.inputs[0]); L(s.outputs[0], p.inputs["Metallic"])
    i = nt.nodes.new("ShaderNodeMath"); i.operation = "SUBTRACT"; i.inputs[0].default_value = 1; L(r.outputs["Alpha"], i.inputs[1]); L(i.outputs[0], p.inputs["Roughness"])
    n = t("Normali", "Non-Color"); nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = forza; L(n.outputs[0], nm.inputs["Color"]); L(nm.outputs[0], p.inputs["Normal"])
    if alfa: L(c.outputs["Alpha"], p.inputs["Alpha"])
    return m


def comune(nome):
    if nome in bpy.data.materials: return bpy.data.materials[nome]
    c, em, me, al = {"QZ_Vetro": ((.78, .86, .85), 0, 0, .16), "QZ_Spia_Verde": ((.05, .8, .2), 3, 0, 1), "QZ_Spia_Rossa": ((.05, .01, .01), 0, 0, 1), "QZ_Luce_Bianca": ((1, .97, .92), 14, 0, 1), "QZ_Specchio": ((.89, .91, .92), 0, 1, 1)}[nome]
    m = bpy.data.materials.new(nome); m.use_nodes = True; p = m.node_tree.nodes["Principled BSDF"]; p.inputs["Base Color"].default_value = (*c, 1); p.inputs["Roughness"].default_value = .05; p.inputs["Metallic"].default_value = me; p.inputs["Alpha"].default_value = al; p.inputs["Emission Color"].default_value = (*c, 1); p.inputs["Emission Strength"].default_value = em; return m


memoria = {}
def modello(nome, pos, giro=0, posa={}, spegni=(), scala=1):
    """Coordinate Blender: x, y, z; giro in gradi attorno a Z; il fronte dei modelli guarda -Y."""
    if nome not in memoria:
        prima = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(dove(nome), nome + ".fbx")); nuovi = [o for o in bpy.data.objects if o not in prima]; bpy.context.view_layer.update(); pezzi = []
        for o in nuovi:
            if o.type != "MESH": continue
            k = o.material_slots[0].material.name.split(".")[0] if o.material_slots and o.material_slots[0].material else nome
            o.data.materials.clear(); o.data.materials.append(comune(k) if k.startswith("QZ_") else mat("M_" + nome, dove(nome), nome)); pezzi.append((o.name.split(".")[0], o.data, o.matrix_world.copy()))
        for o in nuovi: bpy.data.objects.remove(o)
        memoria[nome] = pezzi
    M = Matrix.Translation(pos) @ Matrix.Rotation(math.radians(giro), 4, "Z")
    for n, d, w in memoria[nome]:
        if any(n.startswith(s) for s in spegni): continue
        o = bpy.data.objects.new(n, d); sc.collection.objects.link(o); o.matrix_world = M @ w @ (Matrix.Rotation(math.radians(posa[n][1]), 4, posa[n][0]) if n in posa else Matrix())


def piano(a, b, c, m, uv=(1, 1), z0=(0, 0)):
    """Rettangolo da a lungo b e c; uv = metri per ripetizione."""
    a, b, c = map(Vector, (a, b, c)); me = bpy.data.meshes.new("p"); me.from_pydata([a, a + b, a + b + c, a + c], [], [(0, 1, 2, 3)]); u = me.uv_layers.new(name="UV"); w, h = b.length / uv[0], c.length / uv[1]
    for l, q in zip(u.data, ((0, 0), (w, 0), (w, h), (0, h))): l.uv = (q[0] + z0[0], q[1] + z0[1])
    me.materials.append(m); o = bpy.data.objects.new("p", me); sc.collection.objects.link(o); return o


W, L, H = 17.4, 23.2, 8.0
S = lambda n, **k: mat("S_" + n, SUP, n, **k)
piano((0, 0, 0), (W, 0, 0), (0, L, 0), S("Pavimento_Cemento"), (5.8, 5.8)); piano((0, 0, H), (0, L, 0), (W, 0, 0), S("Soffitto_Lamiera"), (2, 2))
for a, b in (((0, L, 0), (W, 0, 0)), ((W, 0, 0), (-W, 0, 0)), ((0, 0, 0), (0, L, 0)), ((W, L, 0), (0, -L, 0))): piano(a, b, (0, 0, 1), S("Muro_Zoccolo"), (4, 1)); piano(tuple(Vector(a) + Vector((0, 0, 1))), b, (0, 0, H - 1), S("Muro_Pannelli"), (2, 2))
# travi del tetto
ac = bpy.data.materials.new("trave"); ac.use_nodes = True; ac.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.33, .36, .38, 1); ac.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .5
def trave(x0, y0, z0, dx, dy, dz): bpy.ops.mesh.primitive_cube_add(size=1, location=(x0 + dx / 2, y0 + dy / 2, z0 + dz / 2)); o = bpy.context.object; o.scale = (dx, dy, dz); o.data.materials.append(ac)
for y in (.1, 5.8, 11.6, 17.4, 22.8): trave(0, y, H - .55, W, .20, .03); trave(0, y, H - .06, W, .20, .03); trave(0, y + .09, H - .55, W, .02, .5)
# strisce gialle ai lati della corsia (x 6,1 .. 9,6) e passaggio pedonale
for x in (6.25, 9.35): piano((x, 1.0, .002), (0, 19.0, 0), (-.10, 0, 0), S("Striscia_Gialla", alfa=True), (4, .10))
for k in range(4): piano((3.0 + k * 2.4, 20.4, .0022), (2.4, 0, 0), (0, 1.2, 0), S("Passaggio_Verde", alfa=True), (2.4, 1.2))
piano((6.2, 16.8, .0025), (3, 0, 0), (0, 3, 0), S("Segni_Gomme", alfa=True), (3, 3)); piano((6.4, 4.2, .0025), (3, 0, 0), (0, 3, 0), S("Segni_Gomme", alfa=True), (3, 3)); piano((8.1, 9.2, .0026), (1.1, 0, 0), (0, 1.1, 0), S("Macchia_Olio", alfa=True), (1.1, 1.1))
# scaffali lungo Y
MERCE = [m for m in ("Pallet_Colli_Grandi", "Pallet_Colli_Misti", "Pallet_Sacchi", "Pallet_Film_Nero", "Pallet_Film_Chiaro", "Pallet_Cassette") if dove(m)]
def fila(x, giro, n=6, y0=2.6):
    for i in range(n):
        y = y0 + i * 2.7; modello("Scaffale_Campata", (x, y, 0), giro, spegni=() if i == (n - 1 if giro > 0 else 0) else ("Montante_Extra",))
        for z in (.225, 1.765, 3.215):
            for s in (-.65, .65):
                if R.random() < .15: continue
                modello(R.choice(MERCE), (x + R.uniform(-.03, .03), y + s + R.uniform(-.03, .03), z), giro + 180 * R.randrange(2) * 0 + R.uniform(-1.5, 1.5))
fila(5.1, 90); fila(10.5, -90); fila(1.2, 90); fila(14.6, -90)
for x in (5.1, 10.5): modello("Protezione_Testata", (x, .85, 0), 0); modello("Protezione_Testata", (x, 18.05, 0), 180)
for x in (7.8, 3.1, 12.6):
    for y in (2.6, 7.4, 12.2, 17.0, 21.4): modello("Lampada_LED", (x, y, H - .56), 90)
def se(n, *a, **k):
    if dove(n): modello(n, *a, **k)
modello("Carrello_Elevatore", (8.6, 14.2, 0), -12 + 180); modello("Transpallet", (6.85, 7.1, 0), 8)
se("Pallet_Colli_Misti", (6.74, 7.92, 0.05), 98)
se("Pallet_Vuoti_Pila", (12.9, 22.2, 0), 0); se("Contenitore_Rete", (11.2, 22.4, 0), 0); se("Cestino_Pedale", (10.2, 22.7, 0), 0); se("Scala_Palchetto", (9.75, 11.2, 0), -90)
modello("Uscita_Emergenza", (7.8, L - .08, 0), 0); se("Uscita_Luminosa", (7.8, L - .01, 2.75), 0)
modello("Colonnina_Estintore", (6.1, 22.4, 0), 0)
try: modello("Estintore_Polvere", (5.4, L - .16, .5), 0)
except Exception as e: print(e)
for i in range(6): se("Canalina_Cavi", (4.0 + 0, 1.5 + i * 3.0, H - .56), 90); se("Tubo_Antincendio", (9.9, 1.5 + i * 3.0, H - .56), 90)
se("Cartello_Corsia", (7.8, 17.6, 5.0), 0, spegni=tuple("Lettera_" + c for c in "ACDEF")); se("Specchio_Convesso", (4.2, L, 3.0), 0)
for x in (6.0, 11.0): se("Rilevatore_Fumo", (x, 9, H - .02), 0)
for p in ((3.0, 4), (3.0, 12), (12.6, 4), (12.6, 12), (7.8, 2), (7.8, 8.6), (7.8, 15), (7.8, 21.5)):
    l = bpy.data.lights.new("l", "AREA"); l.shape = "RECTANGLE"; l.size = .3; l.size_y = 3.0; l.energy = 330; l.color = (1, .965, .91); o = bpy.data.objects.new("l", l); o.location = (*p, H - 1.32); sc.collection.objects.link(o)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.6, .66, .72, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .04; sc.world = w
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
P, T, f = {"corsia": ((8.25, .7, 1.66), (7.55, 14, 1.75), 21), "angolo": ((9.2, 11.2, 1.66), (6.6, L, 1.15), 22), "carico": ((8.7, 4.0, 1.66), (6.3, 9.5, 1.15), 24)}[VISTA]
cam.location = P; cam.rotation_euler = (Vector(T) - Vector(P)).to_track_quat("-Z", "Y").to_euler(); cam.data.lens = f
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = CAMP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 6; sc.render.resolution_x, sc.render.resolution_y = 1600, 900
if CAMP < 30: sc.render.resolution_percentage = 60
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = .3
sc.render.filepath = USC; sc.render.image_settings.file_format = "PNG"; bpy.ops.render.render(write_still=True); print("FATTO", USC)
