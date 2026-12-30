"""Foto d'insieme: esterno, camion, Vigili del Fuoco e colleghi riletti dagli FBX consegnati. python raccolta_foto.py out.png [largo]"""
import sys, os, math; sys.path[:0] = [os.path.dirname(os.path.abspath(__file__)), "/home/user/lav/p"]
import bpy, vedi, foto_mie
from mathutils import Matrix, Vector
D = "/home/user/lav/out/"; out = sys.argv[1]; L = int(sys.argv[2]) if len(sys.argv) > 2 else 1920
bpy.ops.wm.open_mainfile(filepath=D + "esterno.blend"); import piazzale; piazzale.finta_scena()
foto_mie.cielo(D + "Esterno/Cielo_Panorama.png")
def carica(f, **k): p = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f, **k); return [o for o in bpy.data.objects if o not in p]
def mat(n, d=None): d = d or n; return vedi.materiale(n, f"{D}{d}/{n}_Colore.png", nor=f"{D}{d}/{n}_Normali.png", masch=f"{D}{d}/{n}_Maschera.png")
def luce(n, c, e): m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Emission Color"].default_value = (*c, 1); b.inputs["Emission Strength"].default_value = e; return m
def posa(nu, x, y, rot, mm, filtro=lambda o: True):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    for o in nu:
        if o.type == "MESH" and filtro(o):
            nomi = [s.material.name if s.material else "" for s in o.material_slots]; me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(Matrix.Translation((x, y, .006)) @ Matrix.Rotation(math.radians(rot), 4, "Z") @ o.matrix_world); me.materials.clear()
            for n in nomi or [""]: me.materials.append(blu if "Lampeggiante" in n else bia if "Luce" in n else mm)
            bpy.context.collection.objects.link(bpy.data.objects.new("q", me))
    for o in nu: bpy.data.objects.remove(o)
blu, bia = luce("lb", (.02, .10, .9), 6), luce("lw", (1, 1, .95), 3)
posa(carica(D + "Camion_VVF/Camion_VVF.fbx"), 1., 7.6, 90, mat("Camion_VVF"))
A = carica(D + "Persone_Animazioni/Persone_Animazioni.fbx"); [bpy.data.objects.remove(o) for o in A]
# nome, x, y, verso (gradi, 0 = est, antiorario), clip, fotogramma
for n, x, y, v, k, f in (("Vigile_Caposquadra", -5.2, 4.9, 190, "TendeMano", 55), ("Vigile_A", -3.6, 5.6, 200, "SiGuardaIntorno", 50), ("Vigile_B", -2.6, 4.4, 175, "Fermo", 20), ("Collega", -6.9, 4.6, 5, "Annuisce", 25), ("Collega_Rossi", -8.6, 6.6, -40, "Fermo", 60), ("Collega_Bianchi", -7.7, 7.3, -55, "SiGuardaIntorno", 110), ("Collega_Ferrari", -9.5, 7.4, -40, "Fermo", 90)):
    if not os.path.exists(f"{D}{n}/{n}.fbx"): continue
    nu = carica(f"{D}{n}/{n}.fbx", use_anim=False); ar = [o for o in nu if o.type == "ARMATURE"][0]; az = [a for a in bpy.data.actions if k in a.name.split(".")[0].split("|")][0]; ar.animation_data_create(); ar.animation_data.action = az
    if len(az.slots): ar.animation_data.action_slot = az.slots[0]
    bpy.context.scene.frame_set(f); posa(nu, x, y, v - 90, mat(n), lambda o: o.name.split(".")[0].endswith("LOD0"))
S = "/mnt/project-files/rush-vr/modelli/finiti/Cartelli/"
if os.path.exists(S + "Cartelli.fbx"):
    nu = carica(S + "Cartelli.fbx"); m = vedi.materiale("cart", S + "Cartelli_Colore.png"); o = [o for o in nu if "Punto_Raccolta_Grande" in o.name][0]; me = o.data.copy(); me.transform(Matrix.Diagonal((*o.matrix_world.to_scale(), 1))); me.transform(o.matrix_world.to_quaternion().to_matrix().to_4x4()); me.materials.clear(); me.materials.append(m); q = bpy.data.objects.new("cart", me); bpy.context.collection.objects.link(q); d = math.radians(-45); q.location = (-10.55 + .045 * math.cos(d), 8.55 + .045 * math.sin(d), 2.49); q.rotation_euler = (0, 0, d - math.pi / 2); [bpy.data.objects.remove(o) for o in nu]
bpy.context.scene.view_settings.exposure = .5
foto_mie.foto(out, (-11.2, .9, 1.7), (-3.6, 6.3, 1.35), 68, (L, L * 9 // 16), 48)
