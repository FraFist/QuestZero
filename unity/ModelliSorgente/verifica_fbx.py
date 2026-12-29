"""Rilegge gli FBX come li vede Unity (asse X specchiato) e li confronta con la scheda: perni, punti, misure, normali."""
import sys, json, math, glob, os
import numpy as np
sys.argv, argv = sys.argv[:1], sys.argv[1:]
import bpy, addon_utils
from io_scene_fbx import parse_fbx

def rot(r):
    x, y, z = np.radians(r); cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])

def leggi(p):
    e, _ = parse_fbx.parse(p); f = lambda n, k: next((c for c in n.elems if c.id == k), None)
    gs = {c.props[0]: c.props[-1] for c in f(f(e, b"GlobalSettings"), b"Properties70").elems}
    k = gs.get(b"UnitScaleFactor", 1) / 100
    ob, con = f(e, b"Objects"), f(e, b"Connections"); M, G = {}, {}
    for n in ob.elems:
        if n.id == b"Model":
            t = dict(T=[0, 0, 0], R=[0, 0, 0], S=[1, 1, 1])
            for c in f(n, b"Properties70").elems:
                for q, w in ((b"Lcl Translation", "T"), (b"Lcl Rotation", "R"), (b"Lcl Scaling", "S")):
                    if c.props[0] == q: t[w] = list(c.props[-3:])
            m = np.eye(4); m[:3, :3] = rot(t["R"]) @ np.diag(t["S"]); m[:3, 3] = t["T"]; M[n.props[0]] = dict(nome=n.props[1].split(b"\0")[0].decode(), m=m, t=t)
        if n.id == b"Geometry": G[n.props[0]] = (np.array(f(n, b"Vertices").props[0]).reshape(-1, 3), len(f(n, b"PolygonVertexIndex").props[0]) // 3)
    pad, geo = {}, {}
    for c in con.elems:
        a, b = c.props[1], c.props[2]
        if a in M and b in M: pad[a] = b
        if a in G: geo[b] = G[a]
    def mondo(i): return (mondo(pad[i]) if i in pad else np.eye(4)) @ M[i]["m"]
    U = np.diag([-1, 1, 1, 1]); out = {}
    for i in M:
        w = U @ mondo(i) @ U
        o = out[M[i]["nome"]] = dict(pos=w[:3, 3] * k, avanti=w[:3, 2] / np.linalg.norm(w[:3, 2]), loc=M[i]["t"], padre=M[pad[i]]["nome"] if i in pad else None)
        if i in geo: v, o["tri"] = geo[i]; q = (np.c_[v * [-1, 1, 1], np.ones(len(v))] @ w.T)[:, :3] * k; o["min"], o["max"] = q.min(0), q.max(0)
    return out

for p in argv:
    d = leggi(p); s = json.load(open(p[:-4] + ".json")); err = []
    r = lambda v: [round(float(x), 4) for x in v]
    for n, v in {**{k: v["perno_unity"] for k, v in s["parti"].items()}, **{k: v["pos_unity"] for k, v in s["punti"].items()}}.items():
        if n not in d: err.append(f"manca {n}"); continue
        if np.abs(d[n]["pos"] - v).max() > 1e-3: err.append(f"{n}: perno {r(d[n]['pos'])} atteso {v}")
    for n, v in s["parti"].items():
        if n in d and (np.abs(np.array(d[n]["loc"]["R"])).max() > 1e-3 or np.abs(np.array(d[n]["loc"]["S"]) - 1).max() > 1e-3): err.append(f"{n}: rotazione/scala non neutre {d[n]['loc']}")
    for n, v in s["punti"].items():
        if v["avanti_unity"] and n in d and np.dot(d[n]["avanti"], np.array(v["avanti_unity"]) / np.linalg.norm(v["avanti_unity"])) < .999: err.append(f"{n}: avanti {r(d[n]['avanti'])} atteso {v['avanti_unity']}")
    mn = np.min([x["min"] for x in d.values() if "min" in x], 0); mx = np.max([x["max"] for x in d.values() if "max" in x], 0)
    print(("OK   " if not err else "ERRORE ") + s["modello"], "misure", r(mx - mn), "tri", sum(x.get("tri", 0) for x in d.values())); [print("   ", e) for e in err]
