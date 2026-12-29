"""Rilegge gli FBX consegnati e ne fa un foglio: python verifica.py out.png Nome Clip:fotogramma[:LOD[:giro]] ..."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, vedi, math
from mathutils import Matrix, Vector
D = os.environ.get("QZ_USCITA", "/home/user/lav/out") + "/"; out, nome = sys.argv[1:3]; vedi.nuova(); n = 0
bpy.ops.import_scene.fbx(filepath=D + "Persone_Animazioni/Persone_Animazioni.fbx"); arA = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]; print("azioni", [(a.name, tuple(round(x) for x in a.frame_range)) for a in bpy.data.actions]); bpy.data.objects.remove(arA)
m = vedi.materiale("m", f"{D}{nome}/{nome}_Colore.png", nor=f"{D}{nome}/{nome}_Normali.png", masch=f"{D}{nome}/{nome}_Maschera.png"); dg = None
for a in sys.argv[3:]:
    k, f, lod, giro = (a.split(":") + ["0", "0.4"])[:4] if a.count(":") < 3 else a.split(":"); prima = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{D}{nome}/{nome}.fbx", use_anim=False); nu = [o for o in bpy.data.objects if o not in prima]
    ar = [o for o in nu if o.type == "ARMATURE"][0]
    if k != "T":
        az = [x for x in bpy.data.actions if x.name.split("|")[-1].split(".")[0] == k or k in x.name.split("|")][0]
        ar.animation_data_create(); ar.animation_data.action = az
        if hasattr(ar.animation_data, "action_slot") and len(az.slots): ar.animation_data.action_slot = az.slots[0]
    bpy.context.scene.frame_set(int(f)); dg = bpy.context.evaluated_depsgraph_get()
    if n == 0: print("oggetti", [(o.name, o.type, tuple(round(x, 3) for x in o.scale), [round(math.degrees(x)) for x in o.rotation_euler]) for o in nu])
    for o in nu:
        if o.type == "MESH" and o.name.split(".")[0].endswith("LOD" + lod):
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(Matrix.Translation((n * 1.05, 0, 0)) @ Matrix.Rotation(float(giro), 4, "Z") @ o.matrix_world); me.materials.clear(); me.materials.append(m); q = bpy.data.objects.new("q", me); bpy.context.collection.objects.link(q)
    for o in nu: bpy.data.objects.remove(o)
    n += 1
bpy.ops.mesh.primitive_plane_add(size=60); w = (n - 1) * .525; vedi.foto(out, (w, -12 - n * .3, 1.0), (w, 0, .95), 2 * math.degrees(math.atan((n * .525 + .1) / (12 + n * .3))), (min(260 * n, 2300), 500), 12)
