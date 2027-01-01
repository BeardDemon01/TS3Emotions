"""Lecture des .package des deux jeux (DBPF 2), et ecriture du resultat."""
import os, struct, zlib
import numpy as np
from engine.pkg import refpack
DELETED, ZLIB, REFPACK = 0xFFE0, 0x5A42, (0xFFFF, 0xFFFE)


def index(path):
    """(type, groupe, instance, position, taille, taille reelle, compression) : un tableau par champ."""
    with open(path, 'rb') as f:
        head = f.read(96)
        if len(head) < 96 or head[:4] != b'DBPF': return None
        count, low, size = struct.unpack_from('<3I', head, 36)
        at = struct.unpack_from('<Q', head, 64)[0]
        f.seek(at if 0 < at < os.path.getsize(path) else low); d = f.read(size)
    if not count: return None
    flags, p, const = struct.unpack_from('<I', d)[0], 4, {}
    for k in range(3):
        if flags >> k & 1: const[k], p = struct.unpack_from('<I', d, p)[0], p + 4
    free = [k for k in range(3) if k not in const]
    kind = np.dtype([('k%d' % k, '<u4') for k in free] + [('lo', '<u4'), ('at', '<u4'), ('size', '<u4'), ('full', '<u4'), ('comp', '<u2'), ('x', '<u2')])
    if len(d) >= p + count * kind.itemsize and (np.frombuffer(d, kind, count, p)['size'] >> 31).all():
        a = np.frombuffer(d, kind, count, p)
    else:                                                        # rare : des entrees sans le champ de compression
        rows = []
        for _ in range(count):
            n = len(free) + 4; row = struct.unpack_from('<%dI' % n, d, p); p += 4 * n
            comp = (0, 0)
            if row[-2] >> 31: comp = struct.unpack_from('<2H', d, p); p += 4
            rows.append(row + comp)
        a = np.array(rows, kind)
    key = [np.full(count, const[k], np.uint32) if k in const else a['k%d' % k] for k in range(3)]
    return key[0], key[1], key[2].astype(np.uint64) << np.uint64(32) | a['lo'], a['at'], a['size'] & np.uint32(0x7FFFFFFF), a['full'], a['comp']


def unpack(raw, comp):
    if comp == ZLIB: return zlib.decompress(raw)
    return refpack(raw) if comp in REFPACK else raw


class Game:
    """Les ressources utiles d'un jeu installe ; une mise a jour (Delta) passe avant l'original."""
    def __init__(self, root, types, step=lambda done, total: None):
        self.paths = sorted((os.path.join(r, n) for r, _, ns in os.walk(root) for n in ns if n.lower().endswith('.package')),
                            key=lambda p: ('delta' not in os.path.relpath(p, root).lower(), p))
        parts, self.unread = [], []
        for k, path in enumerate(self.paths):
            step(k, len(self.paths))
            try: e = index(path)
            except (OSError, struct.error, ValueError): self.unread.append(path); continue
            if e is None: continue
            keep = np.isin(e[0], types) & (e[6] != DELETED)
            if keep.any(): parts.append([c[keep] for c in e] + [np.full(int(keep.sum()), k)])
        self.tables = {}
        if not parts: return
        cols = [np.concatenate(c) for c in zip(*parts)]
        for t in types:
            at = np.flatnonzero(cols[0] == t)
            at = at[np.argsort(cols[2][at], kind='stable')]       # a instance egale, l'ordre des fichiers reste
            self.tables[t] = [c[at] for c in cols]

    def has(self, kind, instances):
        """Pour chaque instance, sa place dans la table de ce type, ou -1."""
        t = self.tables.get(kind); q = np.asarray(instances, np.uint64)
        if t is None or not len(t[0]): return np.full(len(q), -1)
        p = np.searchsorted(t[2], q); p[p == len(t[2])] = 0
        return np.where(t[2][p] == q, p, -1)

    def get(self, kind, instance):
        p = int(self.has(kind, [instance])[0])
        if p < 0: return None
        t = self.tables[kind]
        with open(self.paths[t[7][p]], 'rb') as f: f.seek(int(t[3][p])); raw = f.read(int(t[4][p]))
        return unpack(raw, int(t[6][p]))


def stored(path):
    """{(type, groupe, instance): (octets tels que ranges, taille reelle, compression)} d'un package entier."""
    e = index(path)
    if e is None: raise ValueError('package illisible : ' + path)
    with open(path, 'rb') as f: whole = f.read()
    return {(int(t), int(g), int(i)): (whole[int(a):int(a) + int(s)], int(n), int(c)) for t, g, i, a, s, n, c in zip(*e)}


def write(path, resources):
    """resources : comme le resultat de stored(). Le fichier n'est remplace qu'une fois ecrit en entier."""
    rows, body = [struct.pack('<I', 0)], bytearray(96)
    for (t, g, i), (raw, full, comp) in resources.items():
        rows.append(struct.pack('<7I2H', t, g, i >> 32, i & 0xFFFFFFFF, len(body), len(raw) | 0x80000000, full, comp, 1)); body += raw
    table = b''.join(rows)
    body[:4] = b'DBPF'; struct.pack_into('<II', body, 4, 2, 0); struct.pack_into('<I', body, 36, len(resources))
    struct.pack_into('<I', body, 44, len(table)); struct.pack_into('<I', body, 60, 3); struct.pack_into('<I', body, 64, len(body))
    temp = path + '.tmp'
    with open(temp, 'wb') as f: f.write(body + table)
    os.replace(temp, path)
