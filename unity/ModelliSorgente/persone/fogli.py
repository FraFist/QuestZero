"""Foglio di fotogrammi: python fogli.py Nome out.png clip:quanti[:lato] ..."""
import sys, os, pickle; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vedi, numpy as np, pezzi, anim, mov, importlib
from PIL import Image
VIC = os.environ.get("VICINO"); nome, out = sys.argv[1:3]; D = "/home/user/lav/out/"; c, P = pickle.load(open(D + nome + ".pkl", "rb")); sk = anim.Scheletro(c.ossa); C = mov.tutte(sk); y0 = min(p.pos[:, 1].min() for p in P)
import bpy
righe = []
for a in sys.argv[3:]:
    a = a.split(":"); k, n = a[0], int(a[1]); lato = float(a[2]) if len(a) > 2 else .5; vedi.nuova(); m = vedi.materiale("m", f"{D}{nome}/{nome}_Colore.png", nor=f"{D}{nome}/{nome}_Normali.png", masch=f"{D}{nome}/{nome}_Maschera.png")
    for i in range(n):
        if k == "T": R, J = sk.RA, sk.T; base = sk.A
        else:
            cl = C[k]; f = int(i * cl.n / n); R0 = cl.t(f); R = {b: R0[b] * sk.RA[b] for b in sk.nomi}; J = {b: v[f] for b, v in cl.giunti().items()}; base = sk.A
        for p in P:
            v = sk.deforma(p.pos, p.W, c.nomi, R, J, base); q = np.stack([v[:, 0], -v[:, 2], v[:, 1] - y0], 1); g = lato * 3.14159 / 2; q[:, :2] = q[:, :2] @ np.array([[np.cos(g), np.sin(g)], [-np.sin(g), np.cos(g)]]); q[:, 0] += i * 1.05; vedi.mesh(p.nome, q, p.tri.tolist(), p.uv.reshape(-1, 2), m)
    bpy.ops.mesh.primitive_plane_add(size=60); w = (n - 1) * .525; f_ = f"/tmp/f_{k}.png"; s = bpy.context.scene
    if VIC: vedi.foto(f_, (w, -9, 1.4), (w, 0, 1.25), 2 * np.degrees(np.arctan((n * .525) / 9)), (460 * n, 420), 16); righe.append(Image.open(f_).convert('RGB')); continue
    vedi.foto(f_, (w, -12 - n * .3, 1.0), (w, 0, .95), 2 * np.degrees(np.arctan((n * .525 + .1) / (12 + n * .3))), (min(230 * n, 2300), 460), 10); righe.append(Image.open(f_).convert("RGB"))
W = Image.new("RGB", (max(r.width for r in righe), sum(r.height for r in righe))); y = 0
for r in righe: W.paste(r, (0, y)); y += r.height
W.save(out)
