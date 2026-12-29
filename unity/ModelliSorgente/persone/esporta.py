"""FBX per Unity: python esporta.py Nome [Nome...]  oppure  python esporta.py animazioni
Assi del file: Y in alto, fronte +Z, come la persona in Unity. Metri, piedi a terra nell'origine, posa a T."""
import sys, os, json, pickle; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from types import SimpleNamespace
from mathutils import Matrix, Vector
import vedi, pezzi, anim, mov
OUT = os.environ.get("QZ_USCITA", "/home/user/lav/out"); LOD = (None, .36, .13)


def armatura(sk, giu):
    a = bpy.data.armatures.new("Scheletro"); o = bpy.data.objects.new("Scheletro", a); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT"); sp = Vector((0, -giu, 0))
    for k in sk.nomi:
        b = a.edit_bones.new(k); b.head = Vector(sk.T[k]) + sp; f = [x for x in sk.nomi if sk.padre[x] == k]; p = Vector(sk.T[f[0]]) + sp if len(f) == 1 else Vector(sk.punta[k]) + sp
        if k == "Hips": p = b.head + Vector((0, .1, 0))
        if k == "Spine2": p = Vector(sk.T["Neck"]) + sp
        if (p - b.head).length < .004: p = b.head + Vector((0, 0, .02))
        b.tail = p
        if sk.padre[k]: b.parent = a.edit_bones[sk.padre[k]]
    bpy.ops.object.mode_set(mode="OBJECT"); return o


def posa_t(sk, c, P):
    """Pezzi portati dalla posa del modello alla posa a T."""
    ne = {k: np.zeros(3) for k in sk.nomi}
    out = []
    for p in P:
        v = sk.deforma(p.pos, p.W, c.nomi, sk.RA, sk.T, sk.A); n = sk.gira_nor(p.nor, p.W, c.nomi, sk.RA)
        D = {k: sk.deforma(p.pos + d, p.W, c.nomi, sk.RA, sk.T, sk.A) - v for k, d in p.D.items()}; out.append((v, n, D))
    return out


def unisci(nome, c, sk, P, arm, giu, mat, forme=True):
    T = posa_t(sk, c, P); pos, nor, tri, uv, W = [], [], [], [], []; n = 0; D = {}
    for p, (v, nn, d) in zip(P, T): pos.append(v - [0, giu, 0]); nor.append(nn); tri.append(p.tri + n); uv.append(p.uv); W.append(p.W); D[n] = (d, len(v)); n += len(v)
    pos, nor, tri, uv, W = map(np.concatenate, (pos, nor, tri, uv, W))
    # al massimo quattro ossa per vertice
    o4 = np.argsort(-W, axis=1)[:, 4:]; np.put_along_axis(W, o4, 0, 1); W[W < .004] = 0; W /= W.sum(1, keepdims=True)
    me = bpy.data.meshes.new(nome); me.from_pydata(pos.tolist(), [], tri.tolist()); me.uv_layers.new(name="UV").data.foreach_set("uv", uv.astype("f").ravel()); me.materials.append(mat)
    for q in me.polygons: q.use_smooth = True
    o = bpy.data.objects.new(nome, me); bpy.context.collection.objects.link(o)
    for i, k in enumerate(c.nomi):
        j = np.where(W[:, i] > 0)[0]
        if len(j) == 0: continue
        g = o.vertex_groups.new(name=k)
        for x in j: g.add([int(x)], float(W[x, i]), "REPLACE")
    me.normals_split_custom_set_from_vertices((nor / np.linalg.norm(nor, axis=1, keepdims=True)).tolist())
    if forme:
        o.shape_key_add(name="Base")
        for e in next(iter(D.values()))[0]:
            d = np.concatenate([x[0].get(e, np.zeros((x[1], 3))) for x in D.values()]); k = o.shape_key_add(name=e); k.data.foreach_set("co", (pos + d).astype("f").ravel()); k.value = 0
    o.parent = arm; m = o.modifiers.new("a", "ARMATURE"); m.object = arm; return o, len(tri)


def salva(file, anima=False):
    from io_scene_fbx import export_fbx_bin
    bpy.ops.object.select_all(action="SELECT")
    export_fbx_bin.save(SimpleNamespace(report=lambda *a: print(*a)), bpy.context, filepath=file, use_selection=True, axis_forward="Z", axis_up="Y", global_matrix=Matrix(), bake_space_transform=False, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False, armature_nodetype="NULL",
        bake_anim=anima, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=.2,
        path_mode="STRIP", object_types={"ARMATURE", "MESH"}, use_custom_props=False)


def persona(nome):
    c, P = pickle.load(open(f"{OUT}/{nome}.pkl", "rb")); vedi.nuova(); bpy.context.scene.render.fps = 30; sk = anim.Scheletro(c.ossa); giu = min(v[0][:, 1].min() for v in posa_t(sk, c, P))
    arm = armatura(sk, giu); mat = bpy.data.materials.new(nome); mat.use_nodes = True; tri = []; R = {}
    for i, r in enumerate(LOD):
        Q = []
        for p in P:
            if r is None: Q.append(p); continue
            if i == 2 and p.nome in ("occhi", "fascia") and p.nome == "fascia": continue
            q = p.riduci(max(24, int(len(p.tri) * (max(r, .36) if p.nome == "bombola" else r) * (1.25 if p.nome in ("testa", "casco") else .9)))); Q.append(q)
        o, n = unisci(f"{nome}_LOD{i}", c, sk, Q, arm, giu, mat, i < 2); tri.append(n)
    for l in [x for x in bpy.data.objects if x.type not in ("MESH", "ARMATURE")]: bpy.data.objects.remove(l)
    d = f"{OUT}/{nome}"; salva(f"{d}/{nome}.fbx"); al = max(v[0][:, 1].max() for v in posa_t(sk, c, P)) - giu
    from PIL import Image
    json.dump(dict(modello=nome, triangoli=dict(zip(("LOD0", "LOD1", "LOD2"), tri)), texture=Image.open(f"{d}/{nome}_Colore.png").size[0], altezza_m=round(al, 3), altezza_occhi_m=round(float(sk.T["LeftEye"][1] - giu), 3), materiali=1, ossa=len(sk.nomi), fronte="+Z",
        espressioni=list(c.D), animazioni="Persone_Animazioni.fbx (Humanoid)"), open(f"{d}/{nome}.json", "w"), indent=1, ensure_ascii=False); print("ESPORTATO", nome, tri, round(al, 3))


def animazioni(da="Collega"):
    c, P = pickle.load(open(f"{OUT}/{da}.pkl", "rb")); vedi.nuova(); sc = bpy.context.scene; sc.render.fps = 30; sk = anim.Scheletro(c.ossa); giu = min(v[0][:, 1].min() for v in posa_t(sk, c, P)); arm = armatura(sk, giu); C = mov.tutte(sk)
    for l in [x for x in bpy.data.objects if x.type != "ARMATURE"]: bpy.data.objects.remove(l)
    B = {k: np.array(arm.data.bones[k].matrix_local) for k in sk.nomi}; E = []; arm.animation_data_create()
    for k in sk.nomi: arm.pose.bones[k].rotation_mode = "QUATERNION"
    for nome, cl in C.items():
        J = cl.giunti(); n = cl.n; giro = cl.ciclo; m = n + 1 if giro else n; idx = np.arange(m) % n; M = {}
        for k in sk.nomi:
            A = np.zeros((m, 4, 4)); A[:, 3, 3] = 1; A[:, :3, :3] = cl.R[k].as_matrix()[idx] @ B[k][:3, :3]; A[:, :3, 3] = J[k][idx] - [0, giu, 0]; M[k] = A
        a = bpy.data.actions.new(nome); a.use_fake_user = True; arm.animation_data.action = a
        Q, L = {}, None
        for k in sk.nomi:
            p = sk.padre[k]; loc = np.linalg.inv(B[k]) @ (M[k] if p is None else B[p] @ np.linalg.inv(M[p]) @ M[k])
            from scipy.spatial.transform import Rotation as Ro
            q = Ro.from_matrix(loc[:, :3, :3]).as_quat()[:, [3, 0, 1, 2]]
            for i in range(1, m):
                if q[i] @ q[i - 1] < 0: q[i] = -q[i]
            Q[k] = q; L = loc[:, :3, 3] if p is None else L
        pb = arm.pose.bones
        pb["Hips"].keyframe_insert("location", frame=0)
        for k in sk.nomi: pb[k].keyframe_insert("rotation_quaternion", frame=0)
        fcs = a.layers[0].strips[0].channelbags[0].fcurves if hasattr(a, "layers") and len(a.layers) else a.fcurves; t = np.arange(m, dtype=float)
        for fc in fcs:
            k = fc.data_path.split('"')[1]; v = (Q[k] if "quaternion" in fc.data_path else L)[:, fc.array_index]; fc.keyframe_points.clear(); fc.keyframe_points.add(m); fc.keyframe_points.foreach_set("co", np.stack([t, v], 1).astype("f").ravel())
            for kp in fc.keyframe_points: kp.interpolation = "LINEAR"
            fc.update()
        a.use_frame_range = True; a.frame_start, a.frame_end = 0, m - 1
        E.append(dict(nome=nome, ciclica=bool(giro), secondi=round((m - 1) / 30, 2), fotogrammi=m, velocita_m_s=round(float(cl.vel), 2), origine=cl.orig))
    d = f"{OUT}/Persone_Animazioni"; os.makedirs(d, exist_ok=True); arm.animation_data.action = None
    for b in arm.pose.bones: b.location = (0, 0, 0); b.rotation_quaternion = (1, 0, 0, 0)
    salva(f"{d}/Persone_Animazioni.fbx", True); json.dump(E, open(f"{d}/Persone_Animazioni.json", "w"), indent=1, ensure_ascii=False); print("ANIMAZIONI", len(E), os.path.getsize(f"{d}/Persone_Animazioni.fbx") // 1024, "KB")


if __name__ == "__main__":
    for a in sys.argv[1:]: animazioni() if a == "animazioni" else persona(a)
