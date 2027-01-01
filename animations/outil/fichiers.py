"""Ecrit les objets au format des Sims 3 (OBJD, OBJK, VPXY, MODL, RIG, LITE, FTPT, DDS) dans un seul package.

  python3 fichiers.py <sortie.package> <dossier tools du depot>
"""
import struct, sys
import numpy as np
from PIL import Image
import objets
P = struct.pack
MODL, MLOD, MATD, VRTF, VBUF, IBUF, SKIN = 0x01661233, 0x01D10F34, 0x01D0E75D, 0x01D0E723, 0x01D0E6FB, 0x01D0E70F, 0x01D0E76B
DDS, OBJD, OBJK, VPXY, RIG, LITE, FTPT = 0x00B2D882, 0x319E4F1D, 0x02DC343F, 0x736884F1, 0x8EAF13DE, 0x03B4C61D, 0xD382BF57
SCRIPT, BONE = 'Sims3.Gameplay.Objects.EmotionsTS3.HandProp', 0xCD68F001            # transformBone


def fnv(s, h, p, m):
    for c in s.lower().encode(): h = (h * p & m) ^ c
    return h
fnv64 = lambda s: fnv(s, 0xCBF29CE484222325, 0x100000001B3, 2 ** 64 - 1)
fnv32 = lambda s: fnv(s, 0x811C9DC5, 0x01000193, 2 ** 32 - 1)
name = lambda n: 'EmotionsTS3_Prop' + n
# Les memes, a la taille d'une main d'enfant (HANDS de gestes.py) : ceux des activites qu'un enfant peut faire.
SMALL = .75
CHILD = sorted({o for k, plan in objets.PLAN.items() if not 29 <= k <= 36 for o, _, _ in plan if o[0] != '~'})
CATALOGUE = [bytes.fromhex(x) for x in (                                           # champs du catalogue, tous neutres
    '0000000000000000803f00000000600000000000000000000000000001000000010000000000000000000000000000200000000000001c000000000000000100000000010100000000000000000000000000000000000000000000000000000000000000000000000200000002000000000000000000803f000000000100000001000000',
    '0000000000000000050000000000000000000000000000000000000000000000000000000000000000000000000000000000000001000000')]
SHARED = fnv64('EmotionsTS3_PropShared')


def rcol(public, keys, ext, chunks):
    """keys et ext : (type, groupe, instance)."""
    n = len(keys); h = P('<5I', 3, public, 0, len(ext), n) + b''.join(P('<QII', i, t, g) for t, g, i in keys + ext); p = len(h) + 8 * n; t = b''; body = b''
    for c in chunks: t += P('<II', p + len(body), len(c)); body += c + bytes(-len(c) % 4)
    return h + t + body


def matd(hash_, shader, fields):
    """fields : (champ, type, valeurs) ; type 1 reel, 2 entier, 4 image."""
    off = 16 + 16 * len(fields); head = data = b''
    for f, t, v in fields:
        raw = b''.join(x if isinstance(x, bytes) else P('<f' if t == 1 else '<I', x) for x in v); head += P('<4I', f, t, len(raw) // 4, off + len(data)); data += raw
    m = b'MTNF' + P('<III', 0, len(data), len(fields)) + head + data
    return b'MATD' + P('<6I', 0x103, hash_, shader, len(m), 0, 0) + m


def colour(v): return np.round(np.clip(v, -1, 1) * 127.5 + 127.5).astype('uint8')


def modl(n):
    real = n[5:] if n.startswith('Child') else n; V, N, uv, F = objets.hand_mesh(real); V = V * (SMALL if real != n else 1); k = len(V); N = N / np.linalg.norm(N, axis=1)[:, None]; tex = objets.THINGS[real][2]
    t = np.zeros((k, 3)); a, b, c = F.T; e1, e2 = V[b] - V[a], V[c] - V[a]; d1, d2 = uv[b] - uv[a], uv[c] - uv[a]; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; ok = abs(det) > 1e-9
    T = np.zeros_like(e1); T[ok] = (e1[ok] * d2[ok, 1:2] - e2[ok] * d1[ok, 1:2]) / det[ok, None]
    for i in (a, b, c): np.add.at(t, i, T)
    t -= N * (t * N).sum(1)[:, None]; q = np.linalg.norm(t, axis=1); alt = np.cross(N, np.where(abs(N[:, :1]) < .9, [[1, 0, 0]], [[0, 1, 0]])); t = np.where(q[:, None] > 1e-9, t / np.maximum(q, 1e-9)[:, None], alt / np.linalg.norm(alt, axis=1)[:, None])
    v = np.zeros(k, np.dtype([('p', '<i2', 4), ('n', 'u1', 4), ('t', '<i2', 2), ('b', 'u1', 4), ('w', 'u1', 4), ('g', 'u1', 4)])); assert abs(V).max() < 1 and k < 32767
    v['p'][:, :3] = np.round(V * 32767); v['p'][:, 3] = 32767; v['n'][:, :3] = colour(N[:, ::-1]); v['t'] = np.round(uv * 32767); v['w'] = (0, 0, 255, 0); v['g'][:, :3] = colour(t[:, ::-1]); v['g'][:, 3] = 255; assert v.itemsize == 28
    box = P('<6f', *V.min(0), *V.max(0)); flat = F.reshape(-1); delta = np.diff(flat, prepend=0).astype('<i2'); i = fnv64(name(n)); one = b'\x00\x01\x00\x38'
    shader = matd(fnv32(name(n)), 0xB9105A6D, [(0x9554D40F, 1, [2.]), (0x420520E9, 1, [one, 0., 0.]), (0x3C45E334, 1, [1.]), (0x6CC0FD85, 4, [0x30000001, 0, 0, 0]), (0xF755F7FF, 1, [20.]), (0x637DAA05, 1, [1.] * 4), (0x2CE11842, 1, [.0588] * 3),
        (0x91EEBAFF, 1, [one, 0., 0.]), (0xF2EEA6EC, 1, [0., 0.]), (0x2D4E507E, 1, [1., 1.]), (0xE77A2B60, 1, [0.]), (0xF12E27C3, 1, [1., 1.]), (0xBA2D1AB9, 1, [1., 1.]), (0xFB66A8CB, 1, [.5]), (0x583DF357, 1, [1.]), (0x05D22FD3, 1, [1.])])
    state = matd(0, 0, [(0x57582869, 1, [0.] * 4), (0x487648E5, 1, [1.] * 4), (0x790EBF2C, 1, [0.] * 4), (0x159BA53E, 1, [1.] * 4)])
    chunks = [b'MODL' + P('<II', 0x102, 1) + box + bytes(12) + P('<IIIfI', 2, 0, 0, 0, 0x7F7FFFFF),
              b'MLOD' + P('<III', 0x203, 1, 0x70) + P('<12I', fnv32(name(n) + '_mesh'), 0x10000001, 0x10000002, 0x10000003, 0x10000004, 0x4003, 0, 0, 0, 0, k, len(F)) + box + P('<IIII', 0x10000005, 1, BONE, 0x10000006) + P('<IIIIfI', 0, 0, 0, 0, 1, 0),
              shader, b'VRTF' + bytes.fromhex('020000001c0000000600000000000000' '00000700' '01000508' '0200060c' '03000410' '04000514' '05000518'),
              b'VBUF' + P('<III', 0x101, 0, 0x10000007) + v.tobytes(), b'IBUF' + P('<III', 2, 1, 0) + delta.tobytes(), b'SKIN' + P('<III', 1, 1, BONE) + P('<12f', 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0),
              state, P('<11I', 1, 28, k, 0, 2, 2, 1, 2, 1, 1, 1)]
    return rcol(2, [(MODL, 1, i), (MLOD, 0, i), (MATD, 0, fnv64(name(n) + '_mat')), (VRTF, 0, 0), (VBUF, 1, i), (IBUF, 1, i), (SKIN, 0, 0), (MATD, 0, 0), (0, 0, 0)], [(DDS, 0, fnv64(name(tex) + '_tex'))], chunks), box


def single(t, g, i, c): return P('<5I', 3, 1, 0, 0, 1) + P('<QII', i, t, g) + P('<II', 44, len(c)) + c


def vpxy(n, box):
    i = fnv64(name(n)); entries = P('<BBIBIBBBIBIBI', 5, 1, 0, 1, 1, 0, 0, 1, 2, 1, 3, 1, 4) + b'\x02' + box + bytes(5)     # lumiere, modele, niveau de detail, squelette, emprise
    keys = ((LITE, 0, SHARED), (MODL, 1, i), (MLOD, 0, i), (RIG, 0, SHARED), (FTPT, 0, SHARED)); tail = P('<I', 5) + b''.join(P('<IIQ', *k) for k in keys)
    return single(VPXY, 1, i, b'VPXY' + P('<III', 4, len(entries) + 4, len(tail)) + entries + tail)


def rig():
    b = P('<III', 4, 2, 3)
    for k, nm in enumerate(('b__ROOT__', 'offsetBone', 'transformBone')): b += P('<10f', 0, 0, 0, 0, 0, 0, 1, 1, 1, 1) + P('<I', len(nm)) + nm.encode() + P('<IiII', k and 1 if k < 2 else 2, k - 1, fnv32(nm), 0x23)
    return b + P('<I', 15) + b'EmotionsTS3Prop' + P('<I', 0)


def ftpt(e=.02):
    """Emprise minuscule : l'objet n'est jamais pose au sol."""
    return b'FTPT' + P('<IB', 6, 1) + P('<IBIB', fnv32('EmotionsTS3_Prop'), 0, 5, 4) + P('<8f', -e, -e, -e, e, e, e, e, -e) + P('<3IB', 8, 3, 3, 0) + P('<4f', -e, -e, e, e) + b'\0'


def bc1(im):
    """Compression DXT1 : deux couleurs extremes par bloc, le long de l'axe principal."""
    a = np.asarray(im.convert('RGB'), float); h, w = a.shape[:2]; H, W = (h + 3) // 4 * 4, (w + 3) // 4 * 4; a = np.pad(a, ((0, H - h), (0, W - w), (0, 0)), 'edge')
    b = a.reshape(H // 4, 4, W // 4, 4, 3).swapaxes(1, 2).reshape(-1, 16, 3); m = b.mean(1, keepdims=True); d = b - m; cov = np.einsum('nki,nkj->nij', d, d); ax = np.linalg.eigh(cov)[1][:, :, 2]; s = np.einsum('nki,ni->nk', d, ax)
    e = [m[:, 0] + ax * x[:, None] for x in (s.max(1) * .97, s.min(1) * .97)]
    def q(c): c = np.clip(c, 0, 255); r, g, l = np.round(c[:, 0] / 255 * 31), np.round(c[:, 1] / 255 * 63), np.round(c[:, 2] / 255 * 31); return (r.astype(int) << 11) | (g.astype(int) << 5) | l.astype(int)
    c0, c1 = q(e[0]), q(e[1]); c0, c1 = np.maximum(c0, c1), np.minimum(c0, c1)
    ex = lambda c: np.stack([(c >> 11) / 31 * 255, (c >> 5 & 63) / 63 * 255, (c & 31) / 31 * 255], 1); p0, p1 = ex(c0), ex(c1); pal = np.stack([p0, p1, (2 * p0 + p1) / 3, (p0 + 2 * p1) / 3], 1)
    idx = ((b[:, :, None] - pal[:, None]) ** 2).sum(3).argmin(2); idx[c0 == c1] = 0; bits = (idx.astype('u4') << (2 * np.arange(16, dtype='u4'))).sum(1).astype('<u4')
    out = np.zeros(len(b), np.dtype([('a', '<u2'), ('b', '<u2'), ('i', '<u4')])); out['a'], out['b'], out['i'] = c0, c1, bits; return out.tobytes()


def dds(im, size=256):
    levels = [bc1(im.resize((max(1, size >> k),) * 2, Image.LANCZOS if size >> k > 2 else Image.BOX)) for k in range(size.bit_length())]
    return b'DDS ' + P('<7I', 124, 0xA1007, size, size, len(levels[0]), 1, len(levels)) + bytes(44) + P('<II4s5I', 32, 4, b'DXT1', 0, 0, 0, 0, 0) + P('<5I', 0x401008, 0, 0, 0, 0) + b''.join(levels)


def objk(n):
    s = SCRIPT.encode(); data = bytes.fromhex('07bb7ecb54b3c8936614eb8f1a34e75429adc617ee98741723c8221946') + b'\x02' + P('<I', 8) + b'modelKey' + P('<BI', 2, 0) + P('<I', 11) + b'scriptClass' + P('<BI', 0, len(s)) + s + b'\0'
    return P('<III', 7, len(data) + 4, 20) + data + P('<I', 1) + P('<IIQ', VPXY, 1, fnv64(name(n)))


def objd(n):
    """Jamais en vente dans le catalogue : aucune categorie, prix nul."""
    nm = name(n); raw = nm.encode('utf-16-be'); assert len(raw) < 128
    wood = b''.join(bytes([len(w) * 2]) + w.encode('utf-16-be') for w in ('cpet', 'wood'))
    body = P('<I', 0) + bytes([len(raw)]) + raw + P('<I', 12) + P('<QQ', *(fnv64('EmotionsTS3/Prop'),) * 2) + CATALOGUE[0] + wood + CATALOGUE[1]
    keys = P('<I', 3) + P('<IIQ', OBJK, 0, fnv64(nm)) + P('<IIQ', 0, 0, 0) + P('<IIQ', DDS, 0, 0)
    return P('<III', 26, 4 + len(body), len(keys)) + body + keys


def resources():
    out = []
    for n in [*objets.THINGS, *('Child' + c for c in CHILD)]:
        i = fnv64(name(n)); m, box = modl(n); out += [(MODL, 1, i, m), (VPXY, 1, i, vpxy(n, box)), (OBJK, 0, i, objk(n)), (OBJD, 0, i, objd(n))]
    out += [(DDS, 0, fnv64(name(n) + '_tex'), dds(fn())) for n, fn in objets.TEX.items()]
    return out + [(RIG, 0, SHARED, rig()), (LITE, 0, SHARED, single(LITE, 0, SHARED, b'LITE' + P('<III', 4, 4, 0))), (FTPT, 0, SHARED, single(FTPT, 0, SHARED, ftpt()))]


if __name__ == '__main__':
    sys.path.insert(0, sys.argv[2]); from dbpf import write_package
    r = resources(); write_package(sys.argv[1], r); print(len(r), 'ressources,', sum(len(x[3]) for x in r), 'octets')
