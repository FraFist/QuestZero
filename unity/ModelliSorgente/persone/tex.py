"""Atlante e texture: raster delle UV con posizione e normale per pixel, poi colori calcolati pezzo per pezzo."""
import bpy, numpy as np, math
from PIL import Image
from scipy.ndimage import map_coordinates, distance_transform_edt, gaussian_filter

_R = np.random.RandomState(7); _G = _R.rand(64, 64, 64).astype("f")
def rumore(p, scala, ott=3, seme=0):
    r, a, t = 0, 1., 0
    for o in range(ott): r = r + a * map_coordinates(_G, ((p * scala * 2 ** o + seme * 13.7 + o * 5.1) % 64).T, order=1, mode="grid-wrap"); t += a; a *= .5
    return r / t
def lin(h): h = h.lstrip("#"); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def immagine(f): return np.asarray(Image.open(f).convert("RGBA")).astype("f")[::-1] / 255
def campiona(im, uv):
    h, w = im.shape[:2]; c = np.stack([np.mod(uv[:, 1], 1) * h - .5, np.mod(uv[:, 0], 1) * w - .5])
    return np.stack([map_coordinates(im[..., k], c, order=1, mode="nearest") for k in range(im.shape[2])], 1)
def sfuma(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def misto(a, b, k): return a + (b - a) * k[:, None]

def impacca(pezzi, T, margine=5):
    """Scala le UV in proporzione ai metri, le impacchetta senza ruotarle e scrive il risultato in p.uv."""
    obs = []; n0 = 0
    for p in pezzi:
        a = p.pos[p.tri]; A3 = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1).sum(); u = p.uv
        d1, d2 = u[:, 1] - u[:, 0], u[:, 2] - u[:, 0]; A2 = np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]).sum()
        p.uv = u * math.sqrt(A3 / max(A2, 1e-12)) * p.dens; p.uv = p.uv - p.uv.reshape(-1, 2).min(0) + [n0, 0]; n0 = p.uv[..., 0].max() + .5; obs.append(p.mesh())
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True); o.data.uv_layers.active_index = 0
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=False, scale=True, merge_overlap=False, margin_method="FRACTION", margin=margine / T, shape_method="CONCAVE"); bpy.ops.object.mode_set(mode="OBJECT")
    for p, o in zip(pezzi, obs):
        u = np.zeros(len(o.data.loops) * 2, "f"); o.data.uv_layers["UV"].data.foreach_get("uv", u); p.uv = u.reshape(-1, 3, 2).astype(float); bpy.data.objects.remove(o)

def raster(p, T):
    """Per ogni pixel del pezzo: triangolo e baricentriche."""
    I, F, B = [], [], []
    for f, t in enumerate(p.uv * T - .5):
        x0, y0 = np.floor(t.min(0)).astype(int) - 1; x1, y1 = np.ceil(t.max(0)).astype(int) + 1
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, T - 1), min(y1, T - 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); X, Y = X.ravel(), Y.ravel()
        (ax, ay), (bx, by), (cx, cy) = t; d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-9: continue
        u = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / d; v = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / d; w = 1 - u - v
        e = -.8 / max(math.sqrt(abs(d)), 1); k = (u > e) & (v > e) & (w > e)
        if k.any(): I.append(Y[k] * T + X[k]); F.append(np.full(k.sum(), f)); B.append(np.stack([u, v, w], 1)[k])
    I, F, B = np.concatenate(I), np.concatenate(F), np.concatenate(B); I, k = np.unique(I, return_index=True); F, B = F[k], np.clip(B[k], 0, 1); B /= B.sum(1, keepdims=True)
    g = lambda x: (x[p.tri[F]] * (B if x.ndim == 1 else B[..., None])).sum(1)
    N = g(p.nor); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    return dict(i=I, f=F, pos=g(p.pos), nor=N, src=(p.src[F] * B[..., None]).sum(1), **{k: g(v) for k, v in p.extra.items()})

def rilievo(h, i, T, px):
    """Mappa di altezze (metri) sui pixel i -> normali tangenti. px = metri per pixel."""
    H = np.zeros(T * T, "f"); M = np.zeros(T * T, bool); H[i] = h; M[i] = True; H, M = H.reshape(T, T), M.reshape(T, T)
    idx = distance_transform_edt(~M, return_distances=False, return_indices=True); H = H[tuple(idx)]
    gx = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) / 2 / px; gy = (np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2 / px
    n = np.stack([-gx, -gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return n.reshape(-1, 3)[i]
def somma_nor(a, b): n = np.stack([a[:, 0] + b[:, 0], a[:, 1] + b[:, 1], a[:, 2] * b[:, 2]], 1); return n / np.linalg.norm(n, axis=1, keepdims=True)

def dilata(im, M):
    idx = distance_transform_edt(~M, return_distances=False, return_indices=True); return im[tuple(idx)]

def cuoci_ao(pezzi, T, dist=.22, camp=32):
    """Ombre di contatto con Cycles, sull'insieme dei pezzi."""
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.samples = camp
    w = bpy.data.worlds.new("ao"); s.world = w; w.light_settings.distance = dist
    im = bpy.data.images.new("ao", T, T, float_buffer=True); im.colorspace_settings.name = "Non-Color"
    m = bpy.data.materials.new("ao"); m.use_nodes = True; n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = im; m.node_tree.nodes.active = n
    obs = [p.mesh() for p in pezzi]
    for o in obs: o.data.materials.append(m); o.data.uv_layers.active_index = 0; [setattr(f, "use_smooth", True) for f in o.data.polygons]
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join(); s.render.bake.margin = 6; bpy.ops.object.bake(type="AO")
    a = np.array(im.pixels[:], "f").reshape(T, T, 4)[..., 0]; bpy.data.objects.remove(bpy.context.view_layer.objects.active); return gaussian_filter(a, .7)
