"""Etouffe une voix des Sims 3, comme a travers un oreiller, sans la decoder : EALayer3 est du MP3 (couche III), dont on
attenue les raies aigues. Le son garde sa duree et sa voix. Seul le mono MPEG-1, celui des voix du jeu, est traite.
"""
import struct
CUT, SLOPE = 700.0, 2.2          # Hz, et pente : au-dessus de CUT, l'amplitude baisse en (CUT / f) ** SLOPE
LONG = {44100: (0, 4, 8, 12, 16, 20, 24, 30, 36, 44, 52, 62, 74, 90, 110, 134, 162, 196, 238, 288, 342, 418, 576),
        48000: (0, 4, 8, 12, 16, 20, 24, 30, 36, 42, 50, 60, 72, 88, 106, 128, 156, 190, 230, 276, 330, 384, 576),
        32000: (0, 4, 8, 12, 16, 20, 24, 30, 36, 44, 54, 66, 82, 102, 126, 156, 194, 240, 296, 364, 448, 550, 576)}
SHORT = {44100: (0, 4, 8, 12, 16, 22, 30, 40, 52, 66, 84, 106, 136, 192), 48000: (0, 4, 8, 12, 16, 22, 28, 38, 50, 64, 80, 100, 126, 192),
         32000: (0, 4, 8, 12, 16, 22, 30, 42, 58, 78, 104, 138, 180, 192)}
SLEN = ((0, 0), (0, 1), (0, 2), (0, 3), (3, 0), (1, 1), (1, 2), (1, 3), (2, 1), (2, 2), (2, 3), (3, 1), (3, 2), (3, 3), (4, 2), (4, 3))


class Bits:
    def __init__(self, d): self.d = d; self.n = len(d) * 8; self.p = 0
    def get(self, k):
        p = self.p; self.p = q = p + k
        if q > self.n: raise ValueError('son tronque')
        return int.from_bytes(self.d[p >> 3:q + 7 >> 3], 'big') >> -q % 8 & (1 << k) - 1


class Out:
    def __init__(self): self.v = 0; self.n = 0
    def put(self, x, k): self.v = self.v << k | x; self.n += k
    def add(self, o): self.put(o.v, o.n)
    def bytes(self): k = -self.n % 8; return (self.v << k).to_bytes((self.n + k) // 8, 'big')


# Tables de Huffman du MP3 : code et longueur de chaque paire (x, y).
HUFF = {
    1: '1:1 1:3 1:2 0:3',
    2: '1:1 2:3 1:6 3:3 1:3 1:5 3:5 2:5 0:6',
    3: '3:2 2:2 1:6 1:3 1:2 1:5 3:5 2:5 0:6',
    5: '1:1 2:3 6:6 5:7 3:3 1:3 4:6 4:7 7:6 5:6 7:7 1:8 6:7 1:6 1:7 0:8',
    6: '7:3 3:3 5:5 1:7 6:3 2:2 3:4 2:5 5:4 4:4 4:5 1:6 3:6 3:5 2:6 0:7',
    7: '1:1 2:3 a:6 13:8 10:8 a:9 3:3 3:4 7:6 a:7 5:7 3:8 b:6 4:5 d:7 11:8 8:8 4:9 c:7 b:7 12:8 f:9 b:9 2:9 7:7 6:7 9:8 e:9 3:9 1:10 6:8 4:8 5:9 3:10 2:10 0:10',
    8: '3:2 4:3 6:6 12:8 c:8 5:9 5:3 1:2 2:4 10:8 9:8 3:8 7:6 3:4 5:6 e:8 7:8 3:9 13:8 11:8 f:8 d:9 a:9 4:10 d:8 5:7 8:8 b:9 5:10 1:10 c:9 4:8 4:9 1:9 1:11 0:11',
    9: '7:3 5:3 9:5 e:6 f:8 7:9 6:3 4:3 5:4 5:5 6:6 7:8 7:4 6:4 8:5 8:6 8:7 5:8 f:6 6:5 9:6 a:7 5:7 1:8 b:7 7:6 9:7 6:7 4:8 1:9 e:8 4:7 6:8 2:8 6:9 0:9',
    10: '1:1 2:3 a:6 17:8 23:9 1e:9 c:9 11:10 3:3 3:4 8:6 c:7 12:8 15:9 c:8 7:8 b:6 9:6 f:7 15:8 20:9 28:10 13:9 6:9 e:7 d:7 16:8 22:9 2e:10 17:10 12:9 7:10 14:8 13:8 21:9 2f:10 1b:10 16:10 9:10 3:10 1f:9 16:9 29:10 1a:10 15:11 14:11 5:10 3:11 e:8 d:8 a:9 b:10 10:10 6:10 5:11 1:11 9:9 8:8 7:9 8:10 4:10 4:11 2:11 0:11',
    11: '3:2 4:3 a:5 18:7 22:8 21:9 15:8 f:9 5:3 3:3 4:4 a:6 20:8 11:8 b:7 a:8 b:5 7:5 d:6 12:7 1e:8 1f:9 14:8 5:8 19:7 b:6 13:7 3b:9 1b:8 12:10 c:8 5:9 23:8 21:8 1f:8 3a:9 1e:9 10:10 7:9 5:10 1c:8 1a:8 20:9 13:10 11:10 f:11 8:10 e:11 e:8 c:7 9:7 d:8 e:9 9:10 4:10 1:10 b:8 4:7 6:8 6:9 6:10 3:10 2:10 0:10',
    12: '9:4 6:3 10:5 21:7 29:8 27:9 26:9 1a:9 7:3 5:3 6:4 9:5 17:7 10:7 1a:8 b:8 11:5 7:4 b:5 e:6 15:7 1e:8 a:7 7:8 11:6 a:5 f:6 c:6 12:7 1c:8 e:8 5:8 20:7 d:6 16:7 13:7 12:8 10:8 9:8 5:9 28:8 11:7 1f:8 1d:8 11:8 d:9 4:8 2:9 1b:8 c:7 b:7 f:8 a:8 7:9 4:9 1:10 1b:9 c:8 8:8 c:9 6:9 3:9 1:9 0:10',
    13: '1:1 5:4 e:6 15:7 22:8 33:9 2e:9 47:10 2a:9 34:10 44:11 34:11 43:12 2c:12 2b:13 13:13 3:3 4:4 c:6 13:7 1f:8 1a:8 2c:9 21:9 1f:9 18:9 20:10 18:10 1f:11 23:12 16:12 e:12 f:6 d:6 17:7 24:8 3b:9 31:9 4d:10 41:10 1d:9 28:10 1e:10 28:11 1b:11 21:12 2a:13 10:13 16:7 14:7 25:8 3d:9 38:9 4f:10 49:10 40:10 2b:10 4c:11 38:11 25:11 1a:11 1f:12 19:13 e:13 23:8 10:7 3c:9 39:9 61:10 4b:10 72:11 5b:11 36:10 49:11 37:11 29:12 30:12 35:13 17:13 18:14 3a:9 1b:8 32:9 60:10 4c:10 46:10 5d:11 54:11 4d:11 3a:11 4f:12 1d:11 4a:13 31:13 29:14 11:14 2f:9 2d:9 4e:10 4a:10 73:11 5e:11 5a:11 4f:11 45:11 53:12 47:12 32:12 3b:13 26:13 24:14 f:14 48:10 22:9 38:10 5f:11 5c:11 55:11 5b:12 5a:12 56:12 49:12 4d:13 41:13 33:13 2c:14 2b:16 2a:16 2b:9 14:8 1e:9 2c:10 37:10 4e:11 48:11 57:12 4e:12 3d:12 2e:12 36:13 25:13 1e:14 14:15 10:15 35:10 19:9 29:10 25:10 2c:11 3b:11 36:11 51:13 42:12 4c:13 39:13 36:14 25:14 12:14 27:16 b:15 23:10 21:10 1f:10 39:11 2a:11 52:12 48:12 50:13 2f:12 3a:13 37:14 15:13 16:14 1a:15 26:16 16:17 35:11 19:10 17:10 26:11 46:12 3c:12 33:12 24:12 37:13 1a:13 22:13 17:14 1b:15 e:15 9:15 7:16 22:11 20:11 1c:11 27:12 31:12 4b:13 1e:12 34:13 30:14 28:14 34:15 1c:15 12:15 11:16 9:16 5:16 2d:12 15:11 22:12 40:13 38:13 32:13 31:14 2d:14 1f:14 13:14 c:14 f:15 a:16 7:15 6:16 3:16 30:13 17:12 14:12 27:13 24:13 23:13 35:15 15:14 10:14 17:17 d:15 a:15 6:15 1:17 4:16 2:16 10:12 f:12 11:13 1b:14 19:14 14:14 1d:15 b:14 11:15 c:15 10:16 8:16 1:19 1:18 0:19 1:16',
    15: '7:3 c:4 12:5 35:7 2f:7 4c:8 7c:9 6c:9 59:9 7b:10 6c:10 77:11 6b:11 51:11 7a:12 3f:13 d:4 5:3 10:5 1b:6 2e:7 24:7 3d:8 33:8 2a:8 46:9 34:9 53:10 41:10 29:10 3b:11 24:11 13:5 11:5 f:5 18:6 29:7 22:7 3b:8 30:8 28:8 40:9 32:9 4e:10 3e:10 50:11 38:11 21:11 1d:6 1c:6 19:6 2b:7 27:7 3f:8 37:8 5d:9 4c:9 3b:9 5d:10 48:10 36:10 4b:11 32:11 1d:11 34:7 16:6 2a:7 28:7 43:8 39:8 5f:9 4f:9 48:9 39:9 59:10 45:10 31:10 42:11 2e:11 1b:11 4d:8 25:7 23:7 42:8 3a:8 34:8 5b:9 4a:9 3e:9 30:9 4f:10 3f:10 5a:11 3e:11 28:11 26:12 7d:9 20:7 3c:8 38:8 32:8 5c:9 4e:9 41:9 37:9 57:10 47:10 33:10 49:11 33:11 46:12 1e:12 6d:9 35:8 31:8 5e:9 58:9 4b:9 42:9 7a:10 5b:10 49:10 38:10 2a:10 40:11 2c:11 15:11 19:12 5a:9 2b:8 29:8 4d:9 49:9 3f:9 38:9 5c:10 4d:10 42:10 2f:10 43:11 30:11 35:12 24:12 14:12 47:9 22:8 43:9 3c:9 3a:9 31:9 58:10 4c:10 43:10 6a:11 47:11 36:11 26:11 27:12 17:12 f:12 6d:10 35:9 33:9 2f:9 5a:10 52:10 3a:10 39:10 30:10 48:11 39:11 29:11 17:11 1b:12 3e:13 9:12 56:10 2a:9 28:9 25:9 46:10 40:10 34:10 2b:10 46:11 37:11 2a:11 19:11 1d:12 12:12 b:12 b:13 76:11 44:10 1e:9 37:10 32:10 2e:10 4a:11 41:11 31:11 27:11 18:11 10:11 16:12 d:12 e:13 7:13 5b:11 2c:10 27:10 26:10 22:10 3f:11 34:11 2d:11 1f:11 34:12 1c:12 13:12 e:12 8:12 9:13 3:13 7b:12 3c:11 3a:11 35:11 2f:11 2b:11 20:11 16:11 25:12 18:12 11:12 c:12 f:13 a:13 2:12 1:13 47:12 25:11 22:11 1e:11 1c:11 14:11 11:11 1a:12 15:12 10:12 a:12 6:12 8:13 6:13 2:13 0:13',
    16: '1:1 5:4 e:6 2c:8 4a:9 3f:9 6e:10 5d:10 ac:11 95:11 8a:11 f2:12 e1:12 c3:12 178:13 11:9 3:3 4:4 c:6 14:7 23:8 3e:9 35:9 2f:9 53:10 4b:10 44:10 77:11 c9:12 6b:11 cf:12 9:8 f:6 d:6 17:7 26:8 43:9 3a:9 67:10 5a:10 a1:11 48:10 7f:11 75:11 6e:11 d1:12 ce:12 10:9 2d:8 15:7 27:8 45:9 40:9 72:10 63:10 57:10 9e:11 8c:11 fc:12 d4:12 c7:12 183:13 16d:13 1a:10 4b:9 24:8 44:9 41:9 73:10 65:10 b3:11 a4:11 9b:11 108:12 f6:12 e2:12 18b:13 17e:13 16a:13 9:9 42:9 1e:8 3b:9 38:9 66:10 b9:11 ad:11 109:12 8e:11 fd:12 e8:12 190:13 184:13 17a:13 1bd:14 10:10 6f:10 36:9 34:9 64:10 b8:11 b2:11 a0:11 85:11 101:12 f4:12 e4:12 d9:12 181:13 16e:13 2cb:14 a:10 62:10 30:9 5b:10 58:10 a5:11 9d:11 94:11 105:12 f8:12 197:13 18d:13 174:13 17c:13 379:15 374:15 8:10 55:10 54:10 51:10 9f:11 9c:11 8f:11 104:12 f9:12 1ab:13 191:13 188:13 17f:13 2d7:14 2c9:14 2c4:14 7:10 9a:11 4c:10 49:10 8d:11 83:11 100:12 f5:12 1aa:13 196:13 18a:13 180:13 2df:14 167:13 2c6:14 160:13 b:11 8b:11 81:11 43:10 7d:11 f7:12 e9:12 e5:12 db:12 189:13 2e7:14 2e1:14 2d0:14 375:15 372:15 1b7:14 4:10 f3:12 78:11 76:11 73:11 e3:12 df:12 18c:13 2ea:14 2e6:14 2e0:14 2d1:14 2c8:14 2c2:14 df:13 1b4:14 6:11 ca:12 e0:12 de:12 da:12 d8:12 185:13 182:13 17d:13 16c:13 378:15 1bb:14 2c3:14 1b8:14 1b5:14 6c0:16 4:11 2eb:14 d3:12 d2:12 d0:12 172:13 17b:13 2de:14 2d3:14 2ca:14 6c7:16 373:15 36d:15 36c:15 d83:17 361:15 2:11 179:13 171:13 66:11 bb:12 2d6:14 2d2:14 166:13 2c7:14 2c5:14 362:15 6c6:16 367:15 d82:17 366:15 1b2:14 0:11 c:9 a:8 7:8 b:9 a:9 11:10 b:10 9:10 d:11 c:11 a:11 7:11 5:11 3:11 1:11 3:8',
    24: 'f:4 d:4 2e:6 50:7 92:8 106:9 f8:9 1b2:10 1aa:10 29d:11 28d:11 289:11 26d:11 205:11 408:12 58:9 e:4 c:4 15:5 26:6 47:7 82:8 7a:8 d8:9 d1:9 c6:9 147:10 159:10 13f:10 129:10 117:10 2a:8 2f:6 16:5 29:6 4a:7 44:7 80:8 78:8 dd:9 cf:9 c2:9 b6:9 154:10 13b:10 127:10 21d:11 12:7 51:7 27:6 4b:7 46:7 86:8 7d:8 74:8 dc:9 cc:9 be:9 b2:9 145:10 137:10 125:10 10f:10 10:7 93:8 48:7 45:7 87:8 7f:8 76:8 70:8 d2:9 c8:9 bc:9 160:10 143:10 132:10 11d:10 21c:11 e:7 107:9 42:7 81:8 7e:8 77:8 72:8 d6:9 ca:9 c0:9 b4:9 155:10 13d:10 12d:10 119:10 106:10 c:7 f9:9 7b:8 79:8 75:8 71:8 d7:9 ce:9 c3:9 b9:9 15b:10 14a:10 134:10 123:10 110:10 208:11 a:7 1b3:10 73:8 6f:8 6d:8 d3:9 cb:9 c4:9 bb:9 161:10 14c:10 139:10 12a:10 11b:10 213:11 17d:11 11:8 1ab:10 d4:9 d0:9 cd:9 c9:9 c1:9 ba:9 b1:9 a9:9 140:10 12f:10 11e:10 10c:10 202:11 179:11 10:8 14f:10 c7:9 c5:9 bf:9 bd:9 b5:9 ae:9 14d:10 141:10 131:10 121:10 113:10 209:11 17b:11 173:11 b:8 29c:11 b8:9 b7:9 b3:9 af:9 158:10 14b:10 13a:10 130:10 122:10 115:10 212:11 17f:11 175:11 16e:11 a:8 28c:11 15a:10 ab:9 a8:9 a4:9 13e:10 135:10 12b:10 11f:10 114:10 107:10 201:11 177:11 170:11 16a:11 6:8 288:11 142:10 13c:10 138:10 133:10 12e:10 124:10 11c:10 10d:10 105:10 200:11 178:11 172:11 16c:11 167:11 4:8 26c:11 12c:10 128:10 126:10 120:10 11a:10 111:10 10a:10 203:11 17c:11 176:11 171:11 16d:11 169:11 165:11 2:8 409:12 118:10 116:10 112:10 10b:10 108:10 103:10 17e:11 17a:11 174:11 16f:11 16b:11 168:11 166:11 164:11 0:8 2b:8 14:7 13:7 11:7 f:7 d:7 b:7 9:7 7:7 6:7 4:7 7:8 5:8 3:8 1:8 3:4',
}
QUAD = '1:1 5:4 4:4 5:5 6:4 5:6 4:5 4:6 7:4 3:5 6:5 0:6 7:5 2:6 3:6 1:6'
LINBITS = (1, 2, 3, 4, 6, 8, 10, 13, 4, 5, 6, 7, 8, 9, 11, 13)


def table(text, side):
    """(valeurs -> code, longueur), (code, longueur -> valeurs)"""
    w = [(int(a, 16), int(b)) for a, b in (x.split(':') for x in text.split())]
    return {(k // side, k % side): c for k, c in enumerate(w)}, {c: (k // side, k % side) for k, c in enumerate(w)}


TABLES = {n: table(t, int(len(t.split()) ** .5)) for n, t in HUFF.items()}
QUADS = [{k: tuple(map(lambda v: int(v, 16), c.split(':'))) for k, c in enumerate(QUAD.split())}, {k: (15 - k, 4) for k in range(16)}]


def pick(n):
    return (TABLES[n], 0) if n < 16 else (TABLES[16 if n < 24 else 24], LINBITS[n - 16])


def code(b, back):
    c = n = 0
    while n < 20:
        c = c << 1 | b.get(1); n += 1
        if (c, n) in back: return back[c, n]
    raise ValueError('code inconnu')


def granule(b, rate, louder):
    """Lit un granule MP3 mono et le rend etouffe. louder : hausse du volume, en pas de 1,5 dB."""
    start = b.p; head = b.get(8); second = b.get(1); scfsi = b.get(4) if second else 0
    size, big, gain, compress, window = b.get(12), b.get(9), b.get(8), b.get(4), b.get(1)
    if window:
        kind, mixed = b.get(2), b.get(1); rest = [b.get(5), b.get(5)]; sub = b.get(9)
        sfb = SHORT[rate]; edges = (3 * sfb[3] if kind == 2 and not mixed else LONG[rate][8], 576)
    else:
        kind = mixed = 0; rest = [b.get(5), b.get(5), b.get(5)]; r0, r1 = b.get(4), b.get(3)
        sfb = LONG[rate]; edges = (sfb[min(r0 + 1, 22)], sfb[min(r0 + r1 + 2, 22)])
    tail = b.get(3); body = b.p; end = body + size
    a, c = SLEN[compress]
    if kind == 2: part2 = 17 * a + 18 * c if mixed else 18 * a + 18 * c
    else: part2 = sum(k * s for bit, k, s in ((8, 6, a), (4, 5, a), (2, 5, c), (1, 5, c)) if not (second and scfsi & bit))
    out = Out(); scale = b.get(part2) if size else 0; out.put(scale, part2 if size else 0)
    values = []
    while len(values) < 2 * big:
        i = len(values); n = rest[0 if i < edges[0] else 1 if i < edges[1] else 2] if not window else rest[0 if i < edges[0] else 1]
        if n in (0, 4, 14): values += [0, 0]; continue
        (_, back), lin = pick(n)
        for v in code(b, back):
            if v == 15 and lin: v += b.get(lin)
            values.append(-v if v and b.get(1) else v)
    quads = {c: k for k, c in QUADS[tail & 1].items()}
    while b.p < end and len(values) <= 572:
        here = b.p; q = code(b, quads); four = [(-1 if b.get(1) else 1) if q >> k & 1 else 0 for k in (3, 2, 1, 0)]
        if b.p > end: b.p = here; break
        values += four
    values += [0] * (576 - len(values)); b.p = end
    # attenuation : les valeurs sont a la puissance 3/4
    for i, v in enumerate(values):
        if not v: continue
        f = (i + .5) * rate / 1152
        if kind == 2 and not (mixed and i < 36): k = next(k for k in range(13) if i < 3 * sfb[k + 1]); f = (sfb[k] + (i - 3 * sfb[k]) % (sfb[k + 1] - sfb[k]) + .5) * rate / 384
        w = weight(f); m = int(abs(v) * w ** .75 + .5); values[i] = -m if v < 0 else m
    last = max([i for i, v in enumerate(values) if v], default=-1); pairs = last // 2 + 1 if last >= 0 else 0
    pairs, old = min(pairs, big), 2 * big                                      # au-dela, les 0 et les 1 du second groupe
    for i in range(0, 2 * pairs, 2):
        n = rest[0 if i < edges[0] else 1 if i < edges[1] or window else 2]
        if n in (0, 4, 14): continue
        (codes, _), lin = pick(n); x, y = abs(values[i]), abs(values[i + 1]); out.put(*codes[min(x, 15), min(y, 15)])
        for v, m in ((values[i], x), (values[i + 1], y)):
            if lin and m >= 15: out.put(m - 15, lin)
            if m: out.put(int(v < 0), 1)
    if last >= old:                                                        # sons faibles : la fin n'a que des 0 et des 1
        for i in range(old, last + 1, 4):
            four = values[i:i + 4]; q = sum(bool(v) << 3 - k for k, v in enumerate(four)); out.put(*QUADS[tail & 1][q])
            for v in four:
                if v: out.put(int(v < 0), 1)
    else: big = pairs
    g = Out(); g.put(head, 8); g.put(second, 1)
    if second: g.put(scfsi, 4)
    g.put(out.n, 12); g.put(big, 9); g.put(max(0, min(255, gain + louder)), 8); g.put(compress, 4); g.put(window, 1)
    if window: g.put(kind, 2); g.put(mixed, 1); g.put(rest[0], 5); g.put(rest[1], 5); g.put(sub, 9)
    else:
        for r in rest: g.put(r, 5)
        g.put(r0, 4); g.put(r1, 3)
    g.put(tail, 3); g.add(out); b.p = start + -(-(b.p - start) // 8) * 8
    return g.bytes()


def weight(f): return 1.0 if f <= CUT else (CUT / f) ** SLOPE


def muffle(d, louder=0):
    """Le son `d` (ressource 0x01A527DB) etouffe. ValueError si son format n'est pas celui des voix du jeu."""
    if d[0] & 15 != 5 or d[1] >> 2 or d[4] >> 4: raise ValueError('format de son inattendu')
    rate = struct.unpack_from('>H', d, 2)[0]; p = 8; out = bytearray(d[:8])
    if rate not in LONG: raise ValueError('frequence inattendue')
    while p + 8 <= len(d):
        flag, n, count = d[p], int.from_bytes(d[p + 1:p + 4], 'big'), d[p + 4:p + 8]
        if n < 8 or p + n > len(d): raise ValueError('bloc de son inattendu')
        b = Bits(d[p + 8:p + n]); block = b''
        while b.p + 8 <= b.n:
            pcm = b.get(8)
            if pcm not in (0, 0xEE): raise ValueError('trame inattendue')
            block += bytes([pcm]) + granule(b, rate, louder)
            if pcm:
                head = b.get(64); k = head >> 32 & 0xFFFF; raw = b.get(16 * k); low = 0.0; a = 1 - 2.718281828 ** (-6.2832 * CUT / rate)
                block += head.to_bytes(8, 'big')
                for j in range(k):
                    x = raw >> 16 * (k - 1 - j) & 0xFFFF; x -= 65536 * (x > 32767); low += a * (x - low)
                    block += struct.pack('>h', max(-32768, min(32767, int(low * 2 ** (louder / 4)))))
        out += bytes([flag]) + (len(block) + 8).to_bytes(3, 'big') + count + block; p += n
        if flag & 0x80: break
    return bytes(out) + d[p:]
