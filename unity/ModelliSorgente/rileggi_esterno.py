"""Rilegge Esterno.fbx e confronta ogni pezzo con la scena di partenza."""
import bpy, numpy as np, math
from mathutils import Matrix
D = "/home/user/lav/out/"
def pezzi(M): return {o.name: M @ np.array([(*(o.matrix_world @ v.co), 1) for v in o.data.vertices]).T for o in bpy.data.objects if o.type == "MESH" and o.users_collection}
bpy.ops.wm.open_mainfile(filepath=D + "esterno.blend"); bpy.context.view_layer.update(); A = pezzi(np.eye(4))
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=D + "Esterno/Esterno.fbx"); bpy.context.view_layer.update(); B = pezzi(np.eye(4)); print(len(A), len(B), set(A) ^ set(B)); n = 0
for k in A:
    a, b = A[k], B[k]; e = abs(np.r_[a.min(1) - b.min(1), a.max(1) - b.max(1)]).max()
    if e > .002: n += 1; print("DIVERSO", k, round(e, 3)) if n < 8 else None
print("pezzi diversi", n, "triangoli", sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons))
