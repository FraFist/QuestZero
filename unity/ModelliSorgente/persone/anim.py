"""Movimenti: cattura CMU riportata sullo scheletro delle persone, piu' pose aggiunte a mano (cinematica inversa).
Ogni posa e' una rotazione nel mondo per osso, rispetto alla posa a T, e la posizione del bacino. 30 fotogrammi al secondo."""
import os, math, numpy as np
from scipy.spatial.transform import Rotation as Ro, Slerp
BVH = os.environ.get("QZ_DATI", "/home/user/lav") + "/src/bvh/"
FPS = 30
MAPPA = {"Hips": "Hips", "Spine": "LowerBack", "Spine1": "Spine", "Spine2": "Spine1", "Neck": "Neck1", "Head": "Head"}
for l in ("Left", "Right"):
    MAPPA.update({l + k: l + k for k in ("Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot", "ToeBase")})


def leggi(nome):
    G, pila, can = {}, [], []
    righe = open(BVH + nome + ".bvh").read().split("\n"); i = 0; cur = None
    while righe[i].strip() != "MOTION":
        w = righe[i].split()
        if not w: pass
        elif w[0] in ("ROOT", "JOINT"): G[w[1]] = dict(p=pila[-1] if pila else None, o=None); cur = w[1]
        elif w[0] == "End": cur = None
        elif w[0] == "{": pila.append(cur)
        elif w[0] == "}": pila.pop()
        elif w[0] == "OFFSET" and cur: G[cur]["o"] = np.array(w[1:4], float)
        elif w[0] == "CHANNELS": can += [(cur, c) for c in w[2:]]
        i += 1
    n = int(righe[i + 1].split()[-1]); M = np.array([r.split() for r in righe[i + 3:i + 3 + n] if r.strip()], float); M = np.concatenate([M[:1], M[1::4]])
    ix = {c: k for k, c in enumerate(can)}; W, P = {}, {}
    for j, d in G.items():
        r = Ro.from_euler("ZYX", np.stack([M[:, ix[(j, a + "rotation")]] for a in "ZYX"], 1), degrees=True)
        if d["p"]: W[j] = W[d["p"]] * r; P[j] = P[d["p"]] + W[d["p"]].apply(d["o"])
        else: W[j] = r; P[j] = np.stack([M[:, ix[(j, a + "position")]] for a in "XYZ"], 1)
    return W, P


class Scheletro:
    """Scheletro in posa a T. ossa: nome -> padre, testa, punta (posa di partenza A)."""
    def __init__(s, ossa):
        s.nomi = [];
        def agg(k):
            if k in s.nomi: return
            if ossa[k]["padre"]: agg(ossa[k]["padre"])
            s.nomi.append(k)
        for k in ossa: agg(k)
        s.padre = {k: ossa[k]["padre"] for k in ossa}; s.A = {k: np.array(ossa[k]["testa"]) for k in ossa}
        def gira(d, v): d, v = d / np.linalg.norm(d), np.array(v, float); return Ro.align_vectors([v, [0, 0, 1.]], [d, [0, 0, 1.]], weights=[1e6, 1.])[0]
        R = {k: Ro.identity() for k in s.nomi}
        for l, sg in (("Left", 1.), ("Right", -1.)):
            ar, fo, ha = (s.A[l + k] for k in ("Arm", "ForeArm", "Hand")); mi = s.A[l + "HandMiddle1"]
            R[l + "Arm"] = gira(fo - ar, [sg, 0, 0]); R[l + "ForeArm"] = gira(ha - fo, [sg, 0, 0]); R[l + "Hand"] = gira(mi - ha, [sg, 0, 0])
            for k in s.nomi:
                if k.startswith(l + "Hand") and k != l + "Hand": R[k] = R[l + "Hand"]
            for a, b in (("UpLeg", "Leg"), ("Leg", "Foot")): d = s.A[l + b] - s.A[l + a]; R[l + a] = gira(d, [0, -1, 0])
        s.RA = R; s.T = s.giunti(R, s.A["Hips"], s.A)           # giunti in posa a T
        s.punta = {k: np.array(ossa[k]["punta"]) for k in ossa}; s.punta = {k: s.T[k] + R[k].apply(s.punta[k] - s.A[k]) for k in ossa}

    def giunti(s, R, bacino, base):
        J = {}
        for k in s.nomi: p = s.padre[k]; J[k] = np.array(bacino) if p is None else J[p] + R[p].apply(base[k] - base[p])
        return J

    def deforma(s, pos, W, nomi, R, J, base):
        out = np.zeros_like(pos)
        for i, k in enumerate(nomi):
            w = W[:, i]; m = w > 1e-5
            if m.any(): out[m] += w[m, None] * (R[k].apply(pos[m] - base[k]) + J[k])
        return out / W.sum(1, keepdims=True)

    def gira_nor(s, nor, W, nomi, R):
        out = np.zeros_like(nor)
        for i, k in enumerate(nomi): w = W[:, i]; m = w > 1e-5; out[m] += w[m, None] * R[k].apply(nor[m])
        return out / np.linalg.norm(out, axis=1, keepdims=True)


class Clip:
    """R[osso] = Rotation di N fotogrammi, B = bacino (N,3)."""
    def __init__(s, sk, R, B, vel=0.): s.sk, s.R, s.B, s.vel, s.n = sk, R, B, vel, len(B); s.dita()
    def dita(s, chiuse=(.30, .30)):
        for l, c in zip(("Left", "Right"), chiuse):
            sg = 1 if l == "Left" else -1
            for d, m in (("Thumb", .25), ("Index", .8), ("Middle", 1.), ("Ring", 1.1), ("Pinky", 1.2)):
                R = s.R[l + "Hand"]
                for j in (1, 2, 3):
                    k = f"{l}Hand{d}{j}"
                    ax = np.array([0, 0, -sg]) if d != "Thumb" else np.array([0, sg * 1., .2]) / 1.02
                    R = R * Ro.from_rotvec(ax * c * m * (.9 if j == 1 else 1.1)); s.R[k] = R
        for l in ("Left", "Right"): s.R[l + "Eye"] = s.R["Head"]
        return s
    def t(s, i): return {k: v[i] for k, v in s.R.items()}
    def giunti(s):
        J = {}; sk = s.sk
        for k in sk.nomi: p = sk.padre[k]; J[k] = s.B if p is None else J[p] + s.R[p].apply(sk.T[k] - sk.T[p])
        return J
    def figli(s, k):
        out = []
        for x in s.sk.nomi:
            y = x
            while y and y != k: y = s.sk.padre[y]
            if y: out.append(x)
        return out
    def piu(s, osso, rot):
        """Rotazione aggiunta nel mondo a un osso e ai suoi figli. rot: Rotation (1 o N)."""
        for k in s.figli(osso): s.R[k] = rot * s.R[k]
        return s
    def piega(s, pezzi, asse, gradi):
        g = np.broadcast_to(np.asarray(gradi, float), (s.n,)); av = s.davanti()
        for k, q in pezzi.items(): s.piu(k, av * Ro.from_rotvec(np.radians(g * q)[:, None] * np.array(asse, float)) * av.inv())
        return s
    def davanti(s):
        """Rotazione solo attorno alla verticale del bacino."""
        f = s.R["Hips"].apply([0, 0, 1.]); a = np.arctan2(f[:, 0], f[:, 2]); return Ro.from_rotvec(a[:, None] * np.array([0, 1., 0]))
    def ik(s, catena, meta, polo, peso=1.):
        """Due ossa (a, b, c) che portano la testa di c su meta; polo = direzione del gomito o del ginocchio."""
        a, b, c = catena; J = s.giunti(); sk = s.sk; l1, l2 = np.linalg.norm(sk.T[b] - sk.T[a]), np.linalg.norm(sk.T[c] - sk.T[b])
        v = meta - J[a]; d = np.linalg.norm(v, axis=1); D = np.clip(d, abs(l1 - l2) + .01, (l1 + l2) * .999); u = v / d[:, None]
        polo = np.broadcast_to(polo, v.shape); p = polo - u * (polo * u).sum(1, keepdims=True); p /= np.linalg.norm(p, axis=1, keepdims=True)
        ca = np.clip((l1 ** 2 + D ** 2 - l2 ** 2) / (2 * l1 * D), -1, 1); g = J[a] + (u * ca[:, None] + p * np.sqrt(1 - ca ** 2)[:, None]) * l1; f = J[a] + u * D[:, None]
        def allinea(d0, d1):
            d0 = d0 / np.linalg.norm(d0, axis=1, keepdims=True); d1 = d1 / np.linalg.norm(d1, axis=1, keepdims=True); ax = np.cross(d0, d1); sn = np.linalg.norm(ax, axis=1); an = np.arctan2(sn, (d0 * d1).sum(1))
            return Ro.from_rotvec(ax / np.maximum(sn, 1e-9)[:, None] * (an * peso)[:, None])
        Rc = {k: s.R[k] for k in s.figli(c)}; s.piu(a, allinea(J[b] - J[a], g - J[a])); J = s.giunti(); s.piu(b, allinea(J[c] - J[b], f - J[b]))
        for k in Rc: s.R[k] = Rc[k]
        return s
    def suolo(s, fisso=False, lis=5):
        """Alza o abbassa il bacino perche' il piede piu' basso tocchi terra."""
        J = s.giunti(); T = s.sk.T; h = np.min([J[l + k][:, 1] - T[l + k][1] for l in ("Left", "Right") for k in ("Foot", "ToeBase")], 0)
        if fisso: h = np.full(s.n, np.percentile(h, 8))
        else:
            from scipy.ndimage import uniform_filter1d; h = uniform_filter1d(h, lis, mode="nearest")
        s.B = s.B - np.stack([0 * h, h, 0 * h], 1); return s
    def cicla(s, b):
        """Sfuma la fine nell'inizio: gli ultimi b fotogrammi vanno verso quelli che precedono l'inizio."""
        n = s.n - b; w = np.linspace(0, 1, b + 1)[1:]; w = w * w * (3 - 2 * w); R = {}
        for k, r in s.R.items():
            q = r.as_quat(); a, c = q[n:n + b].copy(), q[:b]; a[(a * c).sum(1) < 0] *= -1; x = q[:n].copy(); x[:b] = a * (1 - w)[:, None] + c * w[:, None]; R[k] = Ro.from_quat(x)
        B = s.B[:n].copy(); B[:b] = s.B[n:n + b] * (1 - w)[:, None] + s.B[:b] * w[:, None]; return Clip(s.sk, R, B, s.vel)
    def tempo(s, n):
        """Ricampiona a n fotogrammi una clip che cicla."""
        t = np.arange(n) * s.n / n; i = np.arange(s.n + 1) % s.n; R = {k: Slerp(np.arange(s.n + 1), r[i])(t) for k, r in s.R.items()}
        B = np.stack([np.interp(t, np.arange(s.n + 1), s.B[i][:, k]) for k in range(3)], 1); return Clip(s.sk, R, B, s.vel * s.n / n)


def prendi(sk, nome, da=1, a=None, cammina=False):
    """Ritaglia una cattura, la gira verso +Z e la porta in misura."""
    W, P = leggi(nome); R = {}
    for k, b in MAPPA.items(): R[k] = (W[b] * W[b][0].inv())[da:a]
    gs = np.linalg.norm(P["LeftUpLeg"][0] - P["LeftLeg"][0]) + np.linalg.norm(P["LeftLeg"][0] - P["LeftFoot"][0]); gt = np.linalg.norm(sk.T["LeftUpLeg"] - sk.T["LeftLeg"]) + np.linalg.norm(sk.T["LeftLeg"] - sk.T["LeftFoot"]); k_ = gt / gs
    B = (P["Hips"][da:a] - P["Hips"][da]) * k_; B[:, 1] = P["Hips"][da:a, 1] * k_
    f = R["Hips"].apply([0, 0, 1.]).mean(0)
    if cammina: f = B[-1] - B[0]
    g = Ro.from_rotvec([0, -math.atan2(f[0], f[2]), 0]); R = {k: g * r for k, r in R.items()}; B = g.apply(B)
    for l in ("Left", "Right"):
        for x in sk.nomi:
            if x.startswith(l + "Hand"): R[x] = R[l + "Hand"]
        R[l + "Eye"] = R["Head"]
    return Clip(sk, R, B)


def passo(sk, nome, dmin, dmax, da=20, a=None):
    """Trova un ciclo di passi e lo chiude, sul posto. vel = metri al secondo del cammino originale."""
    c = prendi(sk, nome, da, a, True); X = np.concatenate([c.R[k].apply([[0, -1, 0]] * c.n) for k in ("LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftArm", "RightArm", "Spine2")] + [np.gradient(c.R[k].apply([[0, -1, 0]] * c.n), axis=0) * 4 for k in ("LeftUpLeg", "RightUpLeg")], 1)
    m = min(((np.linalg.norm(X[i] - X[j]), i, j) for i in range(c.n - int(dmin * FPS)) for j in range(i + int(dmin * FPS), min(c.n, i + int(dmax * FPS) + 1))), key=lambda t: t[0]); _, i, j = m; n = j - i
    v = (c.B[j] - c.B[i]) / n; w = np.arange(n) / n; R = {}
    for k, r in c.R.items(): e = (r[i] * r[j].inv()).as_rotvec(); R[k] = Ro.from_rotvec(e * (w - .5)[:, None]) * r[i:j]
    B = c.B[i:j] - v * np.arange(n)[:, None]; B[:, [0, 2]] -= B[:, [0, 2]].mean(0); B[:, 1] += (w - .5) * 0; print(nome, "ciclo", n, "errore", round(m[0], 3), "vel", round(np.linalg.norm(v[[0, 2]]) * FPS, 2))
    return Clip(sk, R, B, np.linalg.norm(v[[0, 2]]) * FPS)


def punto(c, osso, p):
    """Posizione nel tempo di un punto solidale a un osso (coordinate in posa a T)."""
    return c.giunti()[osso] + c.R[osso].apply(np.asarray(p) - c.sk.T[osso])


def mano(c, lato, dita, palmo, peso=1., chiusa=None):
    """Orienta una mano: direzione delle dita e del palmo nel riferimento del corpo. Meta' della torsione va all'avambraccio."""
    sg = 1. if lato == "Left" else -1.; n = c.n; av = c.davanti()
    F = np.broadcast_to(np.array(dita, float), (n, 3)); N = np.broadcast_to(np.array(palmo, float), (n, 3)); F = F / np.linalg.norm(F, axis=1, keepdims=True); N = N - F * (N * F).sum(1, keepdims=True); N = N / np.linalg.norm(N, axis=1, keepdims=True)
    a, b = np.array([sg, 0, 0]), np.array([0, -1., 0]); M0 = np.stack([a, b, np.cross(a, b)], 1); M = np.stack([F, N, np.cross(F, N)], 2) @ M0.T
    D = av * Ro.from_matrix(M); k = lato + "Hand"; w = np.broadcast_to(peso, (n,)); D = Ro.from_rotvec((D * c.R[k].inv()).as_rotvec() * w[:, None]) * c.R[k]
    q = (c.R[lato + "ForeArm"].inv() * D).as_quat(); tw = 2 * np.arctan2(q[:, 0], q[:, 3]); tw = (tw + np.pi) % (2 * np.pi) - np.pi
    c.R[lato + "ForeArm"] = c.R[lato + "ForeArm"] * Ro.from_rotvec((tw * .5)[:, None] * np.array([1., 0, 0])); c.R[k] = D
    if chiusa is not None:
        for d, m in (("Thumb", .45), ("Index", .8), ("Middle", 1.), ("Ring", 1.05), ("Pinky", 1.1)):
            R = D
            for j in (1, 2, 3): R = R * Ro.from_rotvec((np.array([0, 0, -sg]) if d != "Thumb" else np.array([0, sg, .2])) * chiusa * m); c.R[f"{lato}Hand{d}{j}"] = R
    else:
        g = {k2: c.R[k2] for k2 in c.R}; 
        for d, m in (("Thumb", .25), ("Index", .8), ("Middle", 1.), ("Ring", 1.1), ("Pinky", 1.2)):
            R = D
            for j in (1, 2, 3): R = R * Ro.from_rotvec((np.array([0, 0, -sg]) if d != "Thumb" else np.array([0, sg, .2])) * .25 * m); c.R[f"{lato}Hand{d}{j}"] = R
    return c


def braccio(c, lato, meta, gomito, peso=1.):
    """meta nel riferimento del corpo, con origine fra le spalle in posa a T; gomito = direzione."""
    av = c.davanti(); J = c.giunti(); o = J["Spine2"]; m = o + av.apply(np.broadcast_to(np.array(meta, float), (c.n, 3)) - np.array([0, 0, 0.])); g = av.apply(np.broadcast_to(np.array(gomito, float), (c.n, 3)))
    w = np.broadcast_to(peso, (c.n,))[:, None]; m = J[lato + "Hand"] * (1 - w) + m * w; g0 = J[lato + "ForeArm"] - (J[lato + "Arm"] + J[lato + "Hand"]) / 2; g0 = g0 / np.maximum(np.linalg.norm(g0, axis=1, keepdims=True), 1e-6)
    return c.ik((lato + "Arm", lato + "ForeArm", lato + "Hand"), m, g0 * (1 - w) + g * w)
