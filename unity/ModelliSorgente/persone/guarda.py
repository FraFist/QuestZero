"""python guarda.py Nome out.png vista..."""
import sys, os, pickle; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vedi, numpy as np, pezzi
from PIL import Image
nome, out = sys.argv[1:3]; viste = sys.argv[3:] or ["intero", "retro", "viso", "tre"]
D = "/home/user/lav/out/"; c, P = pickle.load(open(D + nome + ".pkl", "rb")); vedi.nuova()
m = vedi.materiale("m", f"{D}{nome}/{nome}_Colore.png", nor=f"{D}{nome}/{nome}_Normali.png", masch=f"{D}{nome}/{nome}_Maschera.png")
y0 = min(p.pos[:, 1].min() for p in P); te = c.ossa["LeftEye"]["testa"][1] - y0
z = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1)
for p in P:
    q = z(p.pos); q[:, 2] -= y0; o = vedi.mesh(p.nome, q, p.tri.tolist(), p.uv.reshape(-1, 2), m); o.data.normals_split_custom_set_from_vertices(z(p.nor).tolist())
V = dict(angolo=((-.35, -.40, te - .06), (-.03, -.08, te - .07), 9), bocca=((.05, -.5, te - .05), (0, -.08, te - .06), 14), orec=((.6, .02, te), (0.08, .02, te-.02), 13), occh=((.06, -.5, te + .02), (0, -.08, te), 14), intero=((.9, -4.3, 1.15), (0, 0, .92), 26), retro=((-1.2, 4.2, 1.2), (0, 0, .92), 26), viso=((.22, -.95, te + .03), (0, 0, te - .01), 24), tre=((-.75, -.75, te + .05), (0, 0, te - .0), 24), busto=((.5, -1.7, te - .1), (0, 0, te - .32), 30), piedi=((.6, -1.4, .5), (0, 0, .15), 30), lato=((1.1,-.1,te),(0,0,te),24), sotto=((.1,-.9,te-.35),(0,0,te),24))
F = []
for v in viste: vedi.foto(f"/tmp/v_{nome}_{v}.png", *V[v], (560, 760), 20); F.append(Image.open(f"/tmp/v_{nome}_{v}.png").convert("RGB"))
W = Image.new("RGB", (560 * len(F), 760)); [W.paste(f, (560 * i, 0)) for i, f in enumerate(F)]; W.save(out)
