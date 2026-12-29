"""Lettura dei dati MakeHuman (CC0): corpo, forme, abiti, scheletro. Metri, Z in alto, fronte verso -Y, sinistra = +X."""
import gzip, json, os, struct
import numpy as np
LAV = os.environ.get("QZ_DATI", "/home/user/lav")
A = LAV + "/npm/ara3d-data/package/assets/"
MP = LAV + "/src/mpfb2/src/mpfb/data/"

def pack(f):
    d = gzip.decompress(open(A + f, "rb").read()); n = struct.unpack("<I", d[4:8])[0]
    h = json.loads(d[8:8 + n].decode().rstrip("\0 ")); o = 8 + n; r = dict(meta=h["meta"])
    if o % 4: o += 4 - o % 4
    for a in h["arrays"]:
        t = np.dtype({"Uint32Array": "<u4", "Float32Array": "<f4", "Uint8Array": "u1", "Int16Array": "<i2", "Uint16Array": "<u2", "Int32Array": "<i4", "Int8Array": "i1"}[a["type"]])
        r[a["name"]] = np.frombuffer(d, t, a["length"], o + a["offset"]).copy()
    return r

def target(f):
    i, v = [], []
    for l in gzip.open(MP + "targets/" + f + ".target.gz", "rt"):
        q = l.split()
        if len(q) == 4 and q[0][0] != "#": i.append(int(q[0])); v.append([float(x) for x in q[1:]])
    return np.array(i, int), np.array(v, float).reshape(-1, 3)

def corpo(forme):
    b = pack("base.pack"); pos = b[[k for k in b if k.lower().startswith("pos")][0]].reshape(-1, 3).astype(float)
    for f, w in forme.items():
        if w: i, v = target(f); pos[i] += v * w
    b["pos"] = pos
    return b

def vesti(p, pos):
    """Posizione di un abito sul corpo: media pesata di tre vertici piu' scostamento in scala."""
    r = p["refs"].reshape(-1, 3); w = p["weights"].reshape(-1, 3); o = p["offsets"].reshape(-1, 3).astype(float)
    s = [abs(pos[a, k] - pos[b, k]) / d for k, (a, b, d) in enumerate(p["meta"]["scale"])]
    return (pos[r] * w[..., None]).sum(1) + o * s

def facce(p):
    q = p["faceVerts"].reshape(-1, 4); t = p["faceUVs"].reshape(-1, 4); s = p["faceSizes"]
    return q, t, s, p["uvs"].reshape(-1, 2)

def zup(p): return np.stack([p[:, 0], -p[:, 2], p[:, 1]], 1) * .1
