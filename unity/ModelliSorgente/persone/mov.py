"""Le clip delle persone. (nome, ciclica, velocita', origine)"""
import numpy as np, math, copy
from scipy.spatial.transform import Rotation as Ro
from anim import *
def onda(n, *arm): t = np.arange(n) / n * 2 * math.pi; return sum(a * np.sin(k * t + f) for a, k, f in arm)
def liscio(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def busta(n, a, b, c, d): t = np.arange(n) / FPS; return liscio((t - a) / (b - a)) * (1 - liscio((t - c) / (d - c)))
def chiavi(n, *k): t = np.arange(n) / FPS; x = [a for a, _ in k]; i = np.clip(np.searchsorted(x, t, "right") - 1, 0, len(k) - 2); x = np.array(x, float); y = np.array([b for _, b in k], float); return y[i] + (y[i + 1] - y[i]) * liscio((t - x[i]) / (x[i + 1] - x[i]))

def tutte(sk):
    C = {}; T = sk.T; INFO = {}
    B0 = prendi(sk, "77_02", 6, 6 + 150).suolo(True).cicla(30); B0.B[:, [0, 2]] -= B0.B[:, [0, 2]].mean(0)
    f = (B0.davanti().inv() * B0.R['Head']).apply([0, 0, 1.]); su = math.degrees(math.asin(-f[:, 1].mean())); print('testa bassa di', round(su, 1)); B0.piega({'Neck': .4, 'Head': .6}, [1, 0, 0], -su)
    # piedi fermi: restano dove sono in media
    J = B0.giunti(); A = {l: J[l + "Foot"].mean(0) for l in ("Left", "Right")}
    for l in A: A[l][1] = T[l + "Foot"][1]
    def piedi(c, giu=0.):
        J = c.giunti(); av = c.davanti()
        for l in A:
            w = Ro.from_rotvec([0, 0, 0]); c.ik((l + "UpLeg", l + "Leg", l + "Foot"), np.broadcast_to(A[l], (c.n, 3)), av.apply(np.array([.12 if l == "Left" else -.12, 0, 1.]) * np.ones((c.n, 1))))
            f = c.R[l + "Foot"].apply([0, 0, 1.]).mean(0); r = Ro.from_rotvec([0, math.atan2(f[0], f[2]), 0]); c.R[l + "Foot"] = Ro.concatenate([r] * c.n); c.R[l + "ToeBase"] = c.R[l + "Foot"]
        return c
    def base(sec):
        n = int(sec * FPS); i = (np.arange(n)) % B0.n; c = Clip(sk, {k: v[i] for k, v in B0.R.items()}, B0.B[i].copy()); return c
    def fermo_di(n):  # stessa posa di partenza, respiro ciclico: per clip procedurali
        R = {k: Ro.concatenate([v[0]] * n) for k, v in B0.R.items()}; c = Clip(sk, R, np.repeat(B0.B[:1], n, 0)); g = onda(n, (.8, max(1, round(n / FPS / 3.4)), 0)); c.piega({"Spine2": 1, "Neck": -.8}, [1, 0, 0], -g); return c
    gira = lambda c, g, p={"Spine1": .12, "Spine2": .13, "Neck": .3, "Head": .45}: c.piega(p, [0, 1, 0], g)
    capo = lambda c, g: c.piega({"Neck": .4, "Head": .6}, [1, 0, 0], g)
    schiena = lambda c, g: c.piega({"Spine": .3, "Spine1": .35, "Spine2": .35}, [1, 0, 0], g)
    def add(k, c, ciclo, orig): c.ciclo, c.orig = ciclo, orig; C[k] = c; c.nome = k

    c = Clip(sk, dict(B0.R), B0.B.copy()); add("Fermo", piedi(c), True, "CMU 77_02")
    n = int(6 * FPS); c = fermo_di(n); g = chiavi(n, (0, 0), (.7, 48), (1.7, 40), (2.6, -46), (3.6, -52), (4.4, 10), (5.0, 22), (6, 0)); schiena(c, 7 + onda(n, (2, 1, 1.))); gira(c, g); capo(c, chiavi(n, (0, 4), (1.2, 10), (2.1, -4), (3.2, 8), (4.6, 14), (6, 4)))
    s = np.minimum(1, .75 + .0 * g); braccio(c, "Left", [.20, -.02, .27], [.6, -.6, -.3], .9); mano(c, "Left", [-.35, .75, .55], [-.5, .1, 1], .9)
    braccio(c, "Right", [-.24, -.16, .20], [-.6, -.6, -.3], .75); mano(c, "Right", [.25, .35, .9], [.2, -1, .3], .75); c.B[:, 1] -= .035; add("Disorientato", piedi(c), True, "posa CMU 77_02, gesti nostri")
    c = prendi(sk, "79_73", 25, 150).suolo(True).cicla(20); c.B[:, [0, 2]] -= c.B[:, [0, 2]].mean(0); add("Agitato", c, True, "CMU 79_73")
    n = int(2.4 * FPS); c = fermo_di(n); w = busta(n, .1, .5, 1.8, 2.3); schiena(c, 5 * (1 - liscio(np.arange(n) / 30.))); capo(c, w * (8 + 11 * np.sin(np.clip(np.arange(n) / FPS - .5, 0, 1.2) / 1.2 * 4 * math.pi))); add("Annuisce", piedi(c), False, "posa CMU 77_02, gesti nostri")
    add("Cammina", passo(sk, "35_01", .9, 1.4).suolo(), True, "CMU 35_01"); add("Corri", passo(sk, "35_17", .5, 1.0).suolo(True), True, "CMU 35_17")
    # cammina basso: stesso passo, bacino giu', busto avanti, mano su bocca e naso
    k = C["Cammina"]; c = Clip(sk, dict(k.R), k.B.copy(), k.vel); J = c.giunti(); P = {l: J[l + "Foot"].copy() for l in ("Left", "Right")}; Rp = {l + x: c.R[l + x] for l in P for x in ("Foot", "ToeBase")}; c.B[:, 1] -= .20; c.B[:, 2] -= .06
    c.piega({"Hips": 1}, [1, 0, 0], 16.); schiena(c, 34); capo(c, -34)
    for l in P: c.ik((l + "UpLeg", l + "Leg", l + "Foot"), P[l] * np.array([1.25, 1, .85]), np.array([.12 if l == "Left" else -.12, .1, 1.]) * np.ones((c.n, 1)))
    c.R.update(Rp); bocca = np.array([-.012, T["LeftEye"][1] - .078, T["LeftEye"][2] + .055]); m = punto(c, "Head", bocca); av = c.davanti()
    def alla_bocca(c, w=1.):
        # il palmo arriva sulla bocca: polso a destra e un po' sotto
        m = punto(c, "Head", np.array([-.085, T["LeftEye"][1] - .105, T["LeftEye"][2] + .062])); J = c.giunti(); w = np.broadcast_to(w, (c.n,))[:, None]; c.ik(("RightArm", "RightForeArm", "RightHand"), J["RightHand"] * (1 - w) + m * w, c.davanti().apply(np.array([-.75, -.8, .35]) * np.ones((c.n, 1))))
        h = c.davanti().inv() * c.R["Head"]; return mano(c, "Right", h.apply([.93, .30, -.02]), h.apply([.1, .0, -1.]), w[:, 0], .16)
    alla_bocca(c); c.vel = k.vel * .85; add("CamminaBasso", c, True, "passo CMU 35_01, postura nostra")
    n = int(3 * FPS); c = fermo_di(n); schiena(c, 4.); capo(c, -4.); f = onda(n, (1, 6, 0)); braccio(c, "Right", np.stack([-.30 + .13 * f, .50 - .03 * np.abs(f), .16 + 0 * f], 1), [-1, .1, -.1]); mano(c, "Right", np.stack([.0 + .42 * f, 1 + 0 * f, .12 + 0 * f], 1), [0, 0, 1])
    bt = np.maximum(0, np.sin(np.arange(n) / FPS * 2 * math.pi / 1.0)) ** 2; braccio(c, "Left", np.stack([.17 + 0 * bt, .16 + 0 * bt, .40 - .09 * bt], 1), [.7, -.7, 0]); mano(c, "Left", [0, 1, .10], [0, 0, 1], 1., .08); c.B[:, 2] += .02; add("ChiedeAiuto", piedi(c), True, "gesti nostri")
    n = int(2.6 * FPS); c = fermo_di(n); w = busta(n, .15, .6, 2.0, 2.5); f = np.sin(np.arange(n) / FPS * 2 * math.pi * 1.9); braccio(c, "Right", np.stack([-.33 + .05 * f, .22 + 0 * f, .22 + 0 * f], 1), [-.8, -.8, -.1], w); mano(c, "Right", np.stack([.30 * f, 1 + 0 * f, .1 + 0 * f], 1), [0, 0, 1], w); capo(c, w * -3); add("Saluta", piedi(c), False, "gesti nostri")
    n = int(2.5 * FPS); c = fermo_di(n); w = busta(n, 0, .22, 1.8, 2.45); to = 1 + .35 * np.sin(np.arange(n) / FPS * 2 * math.pi * 2.6); schiena(c, w * 16 * to - w * 8); capo(c, w * 20); gira(c, w * 22)
    for l, s in (("Left", 1), ("Right", -1)): braccio(c, l, [s * .055, .20 if s < 0 else .27, .30 if s < 0 else .27], [s * .7, -.6, .1], w); mano(c, l, [-s * .75, .65, 0], [0, -.05, 1], w)
    c.B[:, 2] -= .07 * w; c.B[:, 1] -= .05 * w; add("CopreViso", piedi(c), False, "gesti nostri")
    # Vigili del Fuoco
    n = int(5.5 * FPS); c = fermo_di(n); g = chiavi(n, (0, 0), (.8, -55), (1.9, -48), (2.8, 50), (4.0, 58), (5.5, 0)); gira(c, g); capo(c, chiavi(n, (0, 0), (1.3, -6), (3.4, 4), (5.5, 0))); add("SiGuardaIntorno", piedi(c), True, "posa CMU 77_02, gesti nostri")
    n = int(4 * FPS); c = fermo_di(n); schiena(c, 6.); braccio(c, "Right", [-.13, -.02, .47], [-.3, -1, -.1]); mano(c, "Right", [.10, .10, 1], [.25, 1, -.05], 1., .12); add("TendeMano", piedi(c), True, "gesti nostri")
    n = int(4 * FPS); c = fermo_di(n); schiena(c, 5.); capo(c, 26 + onda(n, (2, 1, 0))); gira(c, onda(n, (9, 1, 0), (4, 2, 1)), {"Neck": .4, "Head": .6})
    for l, s in (("Left", 1), ("Right", -1)): braccio(c, l, [s * .175, -.03, .33], [s * .55, -1, -.2]); mano(c, l, [-s * .25, .30, 1], [-s, .15, .2], 1., .38)
    add("GuardaPlanimetria", piedi(c), True, "gesti nostri")
    n = int(2.4 * FPS); c = fermo_di(n); w = busta(n, .1, .45, 1.8, 2.35); t = np.arange(n) / FPS; f = .5 + .5 * np.sin((t - .45) * 2 * math.pi * 1.35 - math.pi / 2) * (t > .45); gira(c, w * -38)
    P_ = np.array([-.34, .34, -.02]) * (1 - f[:, None]) + np.array([-.36, .16, .46]) * f[:, None]; braccio(c, "Right", P_, [-1, -.6, 0], w); mano(c, "Right", np.array([-.05, 1, .0]) * (1 - f[:, None]) + np.array([-.25, .1, 1]) * f[:, None], np.array([1., 0, .4]) * (1 - f[:, None]) + np.array([1., -.5, 0]) * f[:, None], w, .06); add("CennoSquadra", piedi(c), False, "gesti nostri")
    n = int(3 * FPS); c = fermo_di(n); gira(c, -12.); braccio(c, "Right", [-.26, .16, .52], [-.6, -1, 0]); mano(c, "Right", [-.10, .02, 1], [.6, -1, 0], 1., .0)
    for d in ("Middle", "Ring", "Pinky"):
        R = c.R["RightHand"]
        for j in (1, 2, 3): R = R * Ro.from_rotvec(np.array([0, 0, 1.]) * 1.35); c.R[f"RightHand{d}{j}"] = R
    add("Indica", piedi(c), True, "gesti nostri")
    return C
