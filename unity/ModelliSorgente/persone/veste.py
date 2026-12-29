"""Indumenti ricavati dall'ingombro di corpo e vestiti: superficie chiusa, liscia e sempre fuori da cio' che copre."""
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes


def punti(pos, tri, passo=.003):
    a = pos[tri]; L = np.maximum(np.linalg.norm(a[:, 1] - a[:, 0], axis=1), np.maximum(np.linalg.norm(a[:, 2] - a[:, 0], axis=1), np.linalg.norm(a[:, 2] - a[:, 1], axis=1)))
    out = [pos[np.unique(tri)]]
    for n in np.unique(np.ceil(L / passo).astype(int)):
        s = a[np.ceil(L / passo).astype(int) == n]
        if n < 2: continue
        i, j = np.meshgrid(np.arange(n + 1), np.arange(n + 1)); k = i + j <= n; u, v = i[k] / n, j[k] / n
        out.append((s[:, None, 0] * (1 - u - v)[None, :, None] + s[:, None, 1] * u[None, :, None] + s[:, None, 2] * v[None, :, None]).reshape(-1, 3))
    return np.concatenate(out)


def involucro(pezzi, scarto, vox=.005, chiudi=.02, liscio=.012, assi=(0, 1), gonfia=None):
    """pezzi: [(pos, tri)]. Restituisce vertici e triangoli della superficie a distanza `scarto`. gonfia(p) -> metri in piu'."""
    P = np.concatenate([punti(*x) for x in pezzi]); m = .06 + scarto; lo = P.min(0) - m; n = np.ceil((P.max(0) + m - lo) / vox).astype(int) + 1
    G = np.zeros(n, bool); i = np.round((P - lo) / vox).astype(int); G[tuple(i.T)] = True
    G = nd.binary_dilation(G, iterations=1)
    for a in assi:
        for k in range(n[a]):
            s = [slice(None)] * 3; s[a] = k; G[tuple(s)] = nd.binary_fill_holes(G[tuple(s)])
    d = nd.distance_transform_edt(~G) * vox - nd.distance_transform_edt(G) * vox
    if chiudi:                                   # chiude pieghe e incavi piu' stretti di 2*chiudi
        K = d > chiudi; d2 = chiudi - nd.distance_transform_edt(~K) * vox; dentro = (d <= chiudi) & (d2 < 0)
        d = np.where(d <= chiudi, chiudi - nd.distance_transform_edt(~K) * vox, d); 
    s = nd.gaussian_filter(d, liscio / vox)
    d = np.minimum(s, d + scarto * .55)         # lisciando non deve mai rientrare nel corpo
    d = nd.gaussian_filter(d, .8)
    if gonfia is not None:
        r = 4; ax = [np.arange(0, k + r, r) * vox for k in n]; g = np.stack(np.meshgrid(*ax, indexing="ij"), -1) + lo; e = gonfia(g.reshape(-1, 3)).reshape(g.shape[:3])
        e = nd.map_coordinates(e, np.stack(np.meshgrid(*[np.arange(k) / r for k in n], indexing="ij")), order=1); d = d - e
    v, f, _, _ = marching_cubes(d, scarto); v = v * vox + lo
    a = v[f]; c = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]); vol = (a[:, 0] * c).sum()
    return v, (f if vol > 0 else f[:, ::-1])


def pesi(v, pos, W, raggio=.03, k=24):
    d, i = cKDTree(pos).query(v, k=k); d0 = d[:, :1]; w = np.exp(-((d - d0) / raggio) ** 2); w /= w.sum(1, keepdims=True)
    R = np.zeros((len(v), W.shape[1]))
    for q in range(k): R += W[i[:, q]] * w[:, q:q + 1]
    return R / R.sum(1, keepdims=True)
