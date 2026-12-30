"""Toglie dalle texture del tabellone l'ombra della spunta: la cottura l'aveva impressa anche sulle caselle non segnate.
Copia dentro le caselle un pezzo pulito della stessa riga. Uso: python casella_vuota.py <cartella del modello>"""
import struct, sys, zlib, os


def leggi(f):
    b = open(f, "rb").read(); p = 8; dati = b""; altri = []
    while p < len(b):
        n, t = struct.unpack(">I4s", b[p:p + 8]); c = b[p + 8:p + 8 + n]; p += 12 + n
        if t == b"IHDR": w, h, bit, tipo, _, _, intreccio = struct.unpack(">IIBBBBB", c); testa = c
        elif t == b"IDAT": dati += c
        elif t != b"IEND": altri.append((t, c))
    assert bit == 8 and intreccio == 0
    k = {2: 3, 6: 4}[tipo]; g = zlib.decompress(dati); r = w * k; righe = []; su = bytearray(r)
    for y in range(h):
        q = g[y * (r + 1)]; x = bytearray(g[y * (r + 1) + 1:(y + 1) * (r + 1)])
        if q == 1:
            for i in range(k, r): x[i] = x[i] + x[i - k] & 255
        elif q == 2:
            for i in range(r): x[i] = x[i] + su[i] & 255
        elif q == 3:
            for i in range(r): x[i] = x[i] + ((x[i - k] if i >= k else 0) + su[i] >> 1) & 255
        elif q == 4:
            for i in range(r):
                a = x[i - k] if i >= k else 0; b2 = su[i]; c2 = su[i - k] if i >= k else 0
                s = a + b2 - c2; pa, pb, pc = abs(s - a), abs(s - b2), abs(s - c2)
                x[i] = x[i] + (a if pa <= pb and pa <= pc else b2 if pb <= pc else c2) & 255
        righe.append(x); su = x
    return testa, altri, k, righe


def scrivi(f, testa, altri, righe):
    def pezzo(t, c): return struct.pack(">I", len(c)) + t + c + struct.pack(">I", zlib.crc32(t + c))
    su = None; fuori = bytearray()
    for x in righe:
        fuori += b"\0" + x if su is None else b"\2" + bytes(a - b & 255 for a, b in zip(x, su)); su = x
    open(f, "wb").write(b"\x89PNG\r\n\x1a\n" + pezzo(b"IHDR", testa) + b"".join(pezzo(*a) for a in altri) + pezzo(b"IDAT", zlib.compress(bytes(fuori), 9)) + pezzo(b"IEND", b""))


for nome, bordo in ("Colore", 0), ("Maschera", 9), ("Normali", 9):  # il riquadro è disegnato solo nel colore
    f = os.path.join(sys.argv[1], f"Tabellone_Appello_{nome}.png")
    testa, altri, k, righe = leggi(f)
    for i in range(5):
        x0, x1 = round(93 + 107.7 * i) - bordo, round(93 + 107.7 * i) + 52 + bordo
        for y in range(1055 - bordo, 1107 + bordo): righe[y][x0 * k:x1 * k] = righe[y + 95][x0 * k:x1 * k]
    scrivi(f, testa, altri, righe)
    print(nome, "fatto")
