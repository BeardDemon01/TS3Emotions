#!/usr/bin/env python3
"""Cree les objets tenus en main : formes, images et fichiers des Sims 3, entierement dessines ici.

Chaque forme est decrite dans le repere de la paume, en cm : u vers le bout des doigts, v sort de la paume, w du cote du pouce.
Elle est ecrite dans le repere de la main du Sim : attache a la main, l'objet tombe a sa place sans autre reglage.
"""
import os, struct, sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
import gestes
N = lambda v: np.asarray(v, float) / np.linalg.norm(v)
GROUP = 0
OBJD, OBJK, VPXY, MODL, MLOD, MATD = 0x319E4F1D, 0x02DC343F, 0x736884F1, 0x01661233, 0x01D10F34, 0x01D0E75D
VRTF, VBUF, IBUF, SKIN, RIG, LITE, FTPT, DDS = 0x01D0E723, 0x01D0E6FB, 0x01D0E70F, 0x01D0E76B, 0x8EAF13DE, 0x03B4C61D, 0xD382BF57, 0x00B2D882
SCRIPT = 'Sims3.Gameplay.Objects.EmotionsTS3.HandProp'


def fnv(s, bits=64):
    h, p = ((0xCBF29CE484222325, 0x100000001B3) if bits == 64 else (0x811C9DC5, 0x01000193))
    for c in s.lower().encode(): h = (h * p & (1 << bits) - 1) ^ c
    return h


# ---------------------------------------------------------------- formes
HAND = [1]                                                               # le repere de la paume gauche est en miroir : -1
cross = lambda a, b: np.cross(a, b) * HAND[0]


class Mesh:
    def __init__(self): self.v, self.n, self.t, self.f = [], [], [], []

    def add(self, v, n, t, f):
        k = len(self.v); self.v += [np.asarray(x, float) for x in v]; self.n += [N(x) for x in n]; self.t += [tuple(x) for x in t]; self.f += [tuple(i + k for i in x) for x in f]; return self

    def grid(self, fn, uv, a, b, sign=-1):
        """Surface fn(s, t) -> point, s et t de 0 a 1 ; uv : rectangle de l'image (gauche, haut, droite, bas)."""
        S, T = np.linspace(0, 1, a + 1), np.linspace(0, 1, b + 1); P = np.array([[fn(s, t) for t in T] for s in S], float); e = 1e-3
        nn = [sign * np.cross(np.subtract(fn(min(s + e, 1), t), fn(max(s - e, 0), t)), np.subtract(fn(s, min(t + e, 1)), fn(s, max(t - e, 0)))) for s in S for t in T]
        bad = [i for i, x in enumerate(nn) if np.linalg.norm(x) < 1e-9]
        for i in bad:                                                     # pole d'une forme ronde : normale du voisin
            s, t = S[i // (b + 1)], T[i % (b + 1)]; s, t = np.clip([s, t], .02, .98); nn[i] = sign * np.cross(np.subtract(fn(s + e, t), fn(s - e, t)), np.subtract(fn(s, t + e), fn(s, t - e)))
        q = lambda i, j: i * (b + 1) + j
        return self.add(P.reshape(-1, 3), nn, [(uv[0] + (uv[2] - uv[0]) * s, uv[1] + (uv[3] - uv[1]) * t) for s in S for t in T],
                        [x for i in range(a) for j in range(b) for x in ((q(i, j), q(i + 1, j), q(i + 1, j + 1)), (q(i, j), q(i + 1, j + 1), q(i, j + 1)))])

    def sheet(self, c, x, y, pts, front, back, thick=.05, bend=0):
        """Feuille a deux faces : contour pts (x, y) en cm autour de c. Recto du cote x ^ y ; front et back : rectangles de l'image."""
        x, y = N(x), N(y); z = cross(x, y); pts = np.array(pts, float); lo, hi = pts.min(0), pts.max(0); mid = (lo + hi) / 2; L = [mid, *pts]
        for s, uv in ((1, front), (-1, back)):
            at = lambda p: np.asarray(c) + x * p[0] + y * p[1] + z * (s * thick + bend * ((p[0] - mid[0]) / (hi[0] - lo[0])) ** 2)
            tx = lambda p: ((p[0] - lo[0]) / (hi[0] - lo[0]), (hi[1] - p[1]) / (hi[1] - lo[1]))
            t = [(uv[0] + (uv[2] - uv[0]) * (a if s > 0 else 1 - a), uv[1] + (uv[3] - uv[1]) * b) for a, b in map(tx, L)]
            self.add([at(p) for p in L], [z * s] * len(L), t, [(0, i + 1, (i + 1) % len(pts) + 1) for i in range(len(pts))])
        return self

    def box(self, c, x, y, size, front, back, side):
        """Boite : size = largeur, hauteur, epaisseur ; le dessus est du cote x ^ y."""
        x, y = N(x), N(y); z = cross(x, y); c = np.asarray(c, float); a, b, d = np.array(size) / 2
        for n, r, u, h, k, g, uv in ((z, x, y, a, b, d, front), (-z, -x, y, a, b, d, back), (x, -z, y, d, b, a, side), (-x, z, y, d, b, a, side), (y, x, -z, a, d, b, side), (-y, x, z, a, d, b, side)):
            self.add([c + n * g + r * h * i + u * k * j for i, j in ((-1, 1), (1, 1), (1, -1), (-1, -1))], [n] * 4, [(uv[0], uv[1]), (uv[2], uv[1]), (uv[2], uv[3]), (uv[0], uv[3])], [(0, 1, 2), (0, 2, 3)])
        return self

    def lathe(self, c, axis, prof, uv, n=16, ref=(1, .3, .2), squash=1):
        """Forme tournee : prof = (rayon, hauteur) en cm le long de axis, du bas vers le haut."""
        a = N(axis); x = N(np.cross(a, ref)); y = np.cross(a, x) * squash; prof = np.array(prof, float); d = np.r_[0, np.cumsum(np.hypot(*np.diff(prof, axis=0).T))]; d /= d[-1]
        for i in range(len(prof) - 1):
            def fn(s, t, i=i):
                r, h = prof[i] + (prof[i + 1] - prof[i]) * t; w = -2 * np.pi * s; return np.asarray(c) + x * r * np.cos(w) + y * r * np.sin(w) + a * h
            self.grid(fn, (uv[0], uv[3] + (uv[1] - uv[3]) * d[i], uv[2], uv[3] + (uv[1] - uv[3]) * d[i + 1]), n, 1)
        return self

    def rod(self, a, b, r0, r1, uv, n=8):
        d = np.subtract(b, a); L = np.linalg.norm(d); return self.lathe(a, d, [(0, 0), (r0, 0), (r1, L), (0, L)], uv, n)


def rect(w, h): return [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
def torn(w, h, seed):
    """Moitie de feuille : le bord dechire est du cote x = 0."""
    r = np.random.RandomState(seed); return [(w, -h / 2), (w, h / 2)] + [(v, y) for v, y in zip(r.uniform(-.55, .35, 9), np.linspace(h / 2, -h / 2, 9))]


F, B, E = (0, 0, .5, 1), (.5, 0, 1, 1), (.52, .02, .55, .05)
# Dans la paume : axes du monde quand le Sim tient l'objet (gauche du Sim, haut, avant), releves sur l'animation.
LIE = dict(x=(-.5, -.02, .86), y=(-.07, 1, -.01), z=(.86, .07, .5))       # main gauche ouverte, devant soi
TEAR = dict(x=(-.55, -.82, -.15), y=(-.02, -.17, .985), z=(.83, -.55, -.08))  # les deux poings, face a face


def lying(u, tilt, w, h, c=(9, -1), lift=2.2):
    """Repere d'un objet pose sur la main gauche, haut de page vers l'avant, face vers le ciel."""
    up = N(np.array([.86, 0, .5])); right = N(np.array([.5, 0, -.86])); k = np.array([0, 1, 0]); up = N(up + k * tilt * up[0]); right = N(right + k * tilt * right[0])
    return np.array([c[0], lift + tilt * c[0], c[1]]), right, up


def half(w, h, low, left):
    """La moitie tenue par un poing. Le texte est du cote du Sim ; ses mots de gauche sont dans sa main gauche."""
    x, y = np.array(TEAR['x']), np.array(TEAR['y']); c = np.array([5.3, 8.2, 5.2]) - x * 2.5 + y * (h / 2 - low); blank = (.5, 0, .75, 1)
    return Mesh().sheet(c, x, y, torn(w, h, 11), *((blank, (0, 0, .25, 1)) if left else ((.25, 0, .5, 1), blank)))


def pillow():
    g = RIGS(); G = g.hand_rot('r', gestes.unit([.62, .78, -.05]), gestes.unit([.22, -.08, -.97])).inv(); a, b, d = gestes.PILLOW; off = np.array([-.155, -.085, d + .012])
    f0, p0 = map(np.array, g.hand_axes('r')); M = np.array([f0, p0, np.cross(f0, p0)]); m = Mesh()
    for s in (1, -1):
        def fn(i, j, s=s):
            x, y = (i * 2 - 1), (j * 2 - 1); e = max(0, (1 - abs(x) ** 3.2) * (1 - abs(y) ** 3.2)); z = d * e ** .5
            return M @ G.apply(np.array([x * a * (1 - .07 * (1 - y * y) * x * x), -y * b * (1 - .08 * (1 - x * x)), s * z]) - off) * 100
        m.grid(fn, F if s > 0 else B, 12, 9, -s)
    return m


COVER = {0: 3, 1: 78, 2: 168, 'a': 40, 'b': 125}
def book(state=2):
    """0 : ferme ; 1 : la couverture se leve ; 2 : ouvert a plat. Les pages sous le stylo ne bougent jamais."""
    c, r, up = lying(9, .30, 15, 20, lift=3.1); n = cross(r, up); m = Mesh(); red, edge, page, blank = (.52, .55, .74, .98), (.8, 0, .99, .2), (0, 0, .5, 1), (.76, .66, .99, .98); w = 14.4; hinge = c - r * (w / 2 + .3)
    m.box(c - n * .55, r, up, (w + .6, 20.8, .22), red, red, red); m.box(c, r, up, (w, 20, .85), page, page, edge)
    a = np.radians(COVER[state]); d = r * np.cos(a) + n * np.sin(a); k = cross(d, up); o = hinge + n * (.55 if state == 0 else -.1)
    if state == 0: m.box(o + d * (w / 2 + .3), d, up, (w + .6, 20.8, .22), red, red, red); m.box(hinge, r, up, (.3, 20.8, 1.3), red, red, red)
    else:                                                                 # k regarde le Sim quand la couverture est a plat, a l'envers : les pages sont du cote -k
        m.box(o + d * (w / 2 + .3) + k * .5 * (1 if state == 2 else .6), d, up, (w + .6, 20.8, .22), red, red, red); m.box(o + d * (w / 2 + .2), d, up, (w, 20, .7), blank, blank, edge)
    return m


def pen(col):
    """Dans la pince du pouce et de l'index : la pointe depasse de 3,6 cm, l'autre bout repose entre les deux."""
    d = N(gestes.AXIS); q = lambda t: gestes.GRIP + d * t; return Mesh().lathe(q(-10.2), d, [(0, 0), (.34, 0), (.38, .4), (.38, 11.8), (.1, 13.6), (0, 13.8)], (0, 0, 1, 1), 8)


SPOON_UP = np.array([0.5, -0.35, 0.79])
def spoon():
    d = N(gestes.AXIS); q = gestes.TIPS['spoon']; m = Mesh(); m.rod(gestes.GRIP - d * 8.5, q - d * 1.4, .3, .18, (0, 0, .4, 1), 6)
    k = -SPOON_UP; k = N(k - d * (k @ d)); n = np.cross(d, k)               # le creux regarde vers le haut quand la cuillere est a la bouche
    for s in (1, -1):
        m.grid(lambda i, j, s=s: q + (d * np.cos(i * np.pi) * 2.2 + n * np.sin(i * np.pi) * np.cos(j * np.pi) * 1.45) - k * np.sin(i * np.pi) * np.sin(j * np.pi) * (.75 if s > 0 else .6), (.5, 0, 1, 1), 8, 6, s)
    m.grid(lambda i, j: q + d * np.cos(i * np.pi) * 1.7 + n * np.sin(i * np.pi) * np.cos(j * np.pi) * 1.1 + k * np.sin(i * np.pi) * np.sin(j * np.pi) * .7, (.42, 0, .48, .4), 6, 6)
    return m


def tub():
    return Mesh().lathe((7.2, 1.9, 0), (0, 1, 0), [(0, 0), (3.5, 0), (4.3, 7.8), (4.6, 7.9), (4.6, 8.7), (4.25, 8.7), (4.1, 7.9)], (0, 0, 1, .6), 20).grid(
        lambda s, t: np.array([7.2, 9.6, 0]) + np.array([1, 0, 0]) * 4.15 * t * np.cos(-6.2832 * s) + np.array([0, 0, 1]) * 4.15 * t * np.sin(-6.2832 * s) * -1 + np.array([0, 1, 0]) * (1.5 * (1 - t ** 2.2) - .9 + .35 * np.sin(9 * s * 6.2832 // 1 + t * 9) * (t < .95) * (t > .1)), (0, .65, 1, 1), 16, 5, 1)


def glass():
    c = np.array([7.5, 3.5, -4.5])
    return Mesh().lathe(c, (0, 0, 1), [(0, 0), (2.7, 0), (2.8, .5), (3.3, 13), (3.05, 13), (2.75, 11)], (0, 0, 1, .62), 18).lathe(c, (0, 0, 1), [(2.8, 11), (1.4, 11.1), (0, 11.15)], (0, .66, 1, 1), 18).box(
        c + [.9, .3, 11.1], (1, .3, .1), (0, 1, .3), (1.7, 1.7, 1.5), (.05, .7, .2, .85), (.05, .7, .2, .85), (.05, .7, .2, .85)).box(c + [-1, -.7, 11.0], (1, -.5, .2), (.4, 1, -.2), (1.6, 1.6, 1.5), (.3, .7, .45, .85), (.3, .7, .45, .85), (.3, .7, .45, .85))


def bubble():
    c, r, up = lying(9, .22, 17, 19, c=(9.5, -1), lift=2.6); return Mesh().sheet(c, r, up, rect(17, 19), F, B, .3, 1.2)


def choco(eaten=0):
    """La tablette tenue a pleine main, le bout nu vers la bouche ; eaten : nombre de bouchees prises."""
    x, y = np.array([1., 0, 0]), np.array([0, 0, 1.]); c = np.array([7.6, 2.7, 0]); m = Mesh(); W = 7.4; top = 11.5 - 2.6 * eaten
    m.box(c + y * -2, x, y, (8, 12, 1.15), (.5, 0, 1, .7), (.5, 0, 1, .7), (.52, .02, .6, .1)); m.box(c + y * 4.3, x, y, (8.3, 1.3, 1.3), (.5, .75, 1, .85), (.5, .75, 1, .85), (.5, .75, 1, .85))
    n = 12; xs = np.linspace(-W / 2, W / 2, n + 1); ys = [top - (1.5 * abs(np.sin(np.pi * (v / W * 2 + .5))) ** .6 if eaten else 0) for v in xs]; v0 = 3.5; uv = lambda a, b: ((a / W + .5) * .5, max(0, (11.5 - b) / 8 * .4))
    for s in (1, -1):
        P = [c + x * a + y * b - np.array([0, 1, 0]) * s * .45 for a, t in zip(xs, ys) for b in (v0, t)]; m.add(P, [np.array([0, -1., 0]) * s] * len(P), [uv(a, b) for a, t in zip(xs, ys) for b in (v0, t)], [q for i in range(n) for q in ((2 * i, 2 * i + 1, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 2))])
    for i in range(n):
        e = np.array([0, .45, 0]); A, D = c + x * xs[i] + y * ys[i], c + x * xs[i + 1] + y * ys[i + 1]; m.add([A - e, D - e, D + e, A + e], [N([ys[i] - ys[i + 1], 0, xs[i + 1] - xs[i]])] * 4, [(.1, .08)] * 4, [(0, 1, 2), (0, 2, 3)])
    for a in (-W / 2, W / 2):
        e = np.array([0, .45, 0]); A, D = c + x * a + y * v0, c + x * a + y * ys[0]; m.add([A - e, D - e, D + e, A + e], [x * np.sign(a)] * 4, [(.1, .08)] * 4, [(0, 1, 2), (0, 2, 3)])
    return m


def sandwich():
    """Tenu par le coin : les doigts dessous, le pouce dessus (voir BUN dans gestes.py)."""
    x, y = N((1, 1, 0)), N((-1, 1, 0)); z = np.array([0, 0, 1.]); c = np.array([9.0, 1.8, 0]) + x * 5.75 + y * 5; m = Mesh(); h = 5.0
    for col, t, k in ((0, .95, 1), (1, .27, 1.05), (2, .4, .95), (3, .25, 1.06), (4, .36, .93), (1, .27, 1.05), (0, .95, 1)):
        u = col * .125; t *= 3.6 / 3.45; m.box(c + z * (h + t / 2), x, y, (11.5 * k, 10 * k, t - .02), *[(.0, 0, .5, .5) if col == 0 else (u, .6, u + .1, .7)] * 2, (.55, .05, .95, .15) if col == 0 else (u, .6, u + .1, .7)); h += t
    return m


def brush():
    """Brosse plate : large palette rectangulaire, et des picots d'un seul cote."""
    c = np.array([7.0, 3.6, 0]); m = Mesh(); a = np.array([0, 0, 1.]); x = np.array([1., 0, 0]); k = np.array([0, 1., 0]); pink, dark, tip = (.05, .1, .45, .55), (.55, .1, .95, .5), (.6, .6, .9, .9)
    m.lathe(c, a, [(0, -7), (1.0, -6.6), (1.25, -3), (1.0, 2), (1.0, 6), (.8, 7.4)], (0, 0, .5, .6), 12)
    m.box(c + a * 12.5, x, a, (7.4, 11, 1.3), pink, pink, pink); m.box(c + a * 12.5 + k * .8, x, a, (6.2, 9.8, .7), dark, dark, dark)
    for i in range(5):
        for j in range(7): q = c + a * (8.4 + j * 1.37) + x * (i - 2) * 1.3 + k * 1.1; m.lathe(q, k, [(.17, 0), (.17, 1.9), (0, 2.1)], tip, 4)
    return m


def lens():
    """Loupe : long manche fin, large cercle dore, et un verre bombe avec un reflet."""
    c = np.array([5.6, 4.0, 0]); z = N([.96, -.24, -.1]); y = np.array([0, 0, 1.]); x = N(np.cross(y, z)); y = np.cross(z, x); R = 5.6; o = c + y * (9.2 + R); m = Mesh(); gold, glass_ = (.5, .25, 1, .4), (.5, .5, 1, 1)
    m.lathe(c, y, [(0, -7), (1.0, -6.7), (1.15, -4), (.85, 3), (1.0, 5.6)], (0, .3, .5, 1), 10); m.lathe(c, y, [(1.05, 5.6), (1.05, 6.6), (.55, 7), (.5, 9.4)], (0, 0, .5, .2), 10)
    m.grid(lambda s, t: o + (x * np.cos(6.2832 * s) + y * np.sin(6.2832 * s)) * (R + .6 * np.cos(6.2832 * t)) + z * -.75 * np.sin(6.2832 * t), gold, 26, 6)
    for s in (1, -1):
        n, k = 24, 4; P, Q, T, F_ = [o + z * s * .8], [z * s], [(.75, .75)], []
        for j in range(1, k + 1):
            for i in range(n): w = 6.2832 * i / n; u = x * np.cos(w) + y * np.sin(w); q = j / k; P.append(o + u * R * q + z * s * .8 * (1 - q * q)); Q.append(z * s + u * q * .3); T.append((.75 + .24 * q * np.cos(w), .75 - .24 * q * np.sin(w)))
        for i in range(n):
            h = (i + 1) % n; F_.append((0, 1 + i, 1 + h))
            for j in range(k - 1): a, b = 1 + j * n + i, 1 + j * n + h; F_ += [(a, a + n, b + n), (a, b + n, b)]
        m.add(P, Q, T, F_)
    return m


def board():
    """Les ingredients sur la planche a decouper : a plat, dans le repere de la planche (x, hauteur, z)."""
    m = Mesh(); x, z = np.array([1., 0, 0]), np.array([0, 0, -1.]); crumb, crust = (.0, 0, .5, .5), (.55, .05, .95, .15); col = lambda i: (i * .125, .6, i * .125 + .1, .7)
    for a in (-8, 8): m.box((a, .7, 0), x, z, (11, 10.5, 1.3), crumb, crumb, crust)
    m.box((-8, 1.5, .4), (1, 0, .1), z, (10.4, 9.6, .3), *[col(1)] * 3); m.box((-8, 1.85, 0), (1, 0, -.15), z, (9, 9, .35), *[col(3)] * 3)
    for i in range(3): m.lathe((6 + i * 2.3, 1.35, -2.5 + i * 2.4), (0, 1, 0), [(0, 0), (2.1, 0), (2.1, .45), (0, .45)], col(2), 12)
    return m


def letter():
    c, r, up = lying(9, .17, 14, 20, lift=1.9); return Mesh().sheet(c, r, up, rect(14, 20), F, B, .05, .8)


def photo():
    a = TEAR; x, y = np.array(a['x']), np.array(a['y']); pinch = np.array([9, 7.7, 5.6]); c = pinch - x * 4.0 + y * 2
    return Mesh().sheet(c, x, y, rect(12, 9), B, F, .06)


def ball():
    c = np.array([6.5, 4.2, 1]); r = np.random.RandomState(4); K = [(N(r.normal(size=3)), r.uniform(2, 5), r.uniform(0, 6)) for _ in range(9)]
    def fn(s, t):
        d = np.array([np.sin(np.pi * t) * np.cos(-6.2832 * s), np.cos(np.pi * t), np.sin(np.pi * t) * np.sin(-6.2832 * s)]); return c + d * (2.6 + .28 * sum(abs(np.sin(k * (d @ q) + p)) - .6 for q, k, p in K) / 1.6)
    return Mesh().grid(fn, (.5, 0, 1, 1), 14, 9)


# ---------------------------------------------------------------- images (256 x 256, recto a gauche et verso a droite)
def noise(im, amp, seed=1, soft=0):
    a = np.asarray(im, float); n = np.random.RandomState(seed).normal(0, 1, a.shape[:2])
    if soft: n = np.asarray(Image.fromarray((n * 40 + 128).clip(0, 255).astype('uint8')).filter(ImageFilter.GaussianBlur(soft)), float); n = (n - n.mean()) / max(n.std(), .01)
    return Image.fromarray((a + n[..., None] * amp).clip(0, 255).astype('uint8'))


def canvas(col): im = Image.new('RGB', (512, 512), col); return im, ImageDraw.Draw(im)
def scribble(d, x0, x1, y, col, r, w=2):
    x = x0; p = [(x, y)]
    while x < x1:
        x += r.uniform(3, 6); p.append((x, y + r.uniform(-5, 5)))
    i = 0
    while i < len(p):
        k = r.randint(4, 11); d.line(p[i:i + k], fill=col, width=w); i += k + 1


def t_letter():
    im, d = canvas((250, 245, 230)); r = np.random.RandomState(3); ink = (45, 55, 120)
    d.rectangle((0, 0, 255, 511), fill=(252, 248, 234)); scribble(d, 22, 120, 40, ink, r, 3)
    for i in range(13): scribble(d, 22, r.uniform(190, 236) if i % 4 != 3 else 120, 80 + i * 27, ink, r)
    scribble(d, 150, 225, 462, ink, r, 3); d.ellipse((60, 300, 84, 320), fill=(222, 222, 228)); d.ellipse((170, 210, 190, 228), fill=(225, 224, 230))
    for y in (170, 341): d.line((0, y, 511, y), fill=(226, 218, 198), width=2)
    return noise(im, 2.5, soft=1)


def t_photo():
    im, d = canvas((240, 238, 230)); d.rectangle((0, 0, 255, 511), fill=(248, 247, 242)); x0, y0, x1, y1 = 12, 30, 243, 440
    for y in range(y0, y1): f = (y - y0) / (y1 - y0); d.line((x0, y, x1, y), fill=tuple(int(a + (b - a) * f) for a, b in zip((250, 180, 110), (120, 170, 190))) if f < .6 else (88, 140, 84))
    d.ellipse((180, 60, 215, 122), fill=(255, 236, 170))
    for cx, hair, top in ((100, (90, 54, 34), (200, 70, 80)), (160, (40, 34, 34), (70, 100, 170))):
        d.ellipse((cx - 42, 300, cx + 42, 520), fill=top); d.rectangle((cx - 42, 441, cx + 42, 511), fill=(248, 247, 242)); d.ellipse((cx - 27, 165, cx + 27, 285), fill=hair); d.ellipse((cx - 21, 195, cx + 21, 300), fill=(236, 190, 156))
        d.arc((cx - 10, 235, cx + 10, 280), 20, 160, fill=(150, 60, 60), width=4)
        for s in (-8, 8): d.ellipse((cx + s - 2, 232, cx + s + 2, 244), fill=(40, 30, 30))
    d.rectangle((0, 441, 255, 511), fill=(248, 247, 242)); d.ellipse((118, 455, 130, 482), fill=(200, 60, 70)); d.ellipse((126, 455, 138, 482), fill=(200, 60, 70)); d.polygon([(118, 472), (138, 472), (128, 498)], fill=(200, 60, 70))
    scribble(d, 300, 430, 250, (120, 120, 130), np.random.RandomState(2)); return noise(im, 3, soft=1)


def t_book():
    im, d = canvas((150, 52, 56)); d.rectangle((0, 0, 255, 511), fill=(251, 249, 240)); r = np.random.RandomState(5)
    for i in range(16): d.line((0, 62 + i * 27, 255, 62 + i * 27), fill=(188, 205, 226), width=2)
    d.line((34, 0, 34, 511), fill=(226, 150, 150), width=2)
    for i in range(6): scribble(d, 44, r.uniform(150, 240), 53 + i * 27, (50, 55, 110), r)
    d.rectangle((256, 0, 300, 50), fill=(250, 248, 240)); d.rectangle((400, 0, 511, 110), fill=(238, 234, 222))
    for i in range(0, 110, 6): d.line((400, i, 511, i), fill=(214, 208, 194))
    d.rectangle((400, 250, 511, 310), fill=(190, 194, 200)); d.rectangle((256, 0, 285, 30), fill=(120, 40, 44)); d.rectangle((384, 330, 511, 511), fill=(250, 248, 238))
    for i in range(6): d.line((384, 360 + i * 25, 511, 360 + i * 25), fill=(188, 205, 226), width=2)
    return noise(im, 2.5, soft=1)


def t_pen():
    im, d = canvas((38, 70, 150)); d.rectangle((0, 0, 511, 50), fill=(226, 196, 120)); d.rectangle((0, 50, 511, 85), fill=(210, 214, 220)); d.rectangle((0, 330, 511, 350), fill=(210, 214, 220)); d.rectangle((0, 350, 511, 511), fill=(26, 48, 110)); d.rectangle((90, 90, 130, 330), fill=(90, 125, 205)); return im


def t_spoon():
    im, d = canvas((196, 200, 206)); d.rectangle((60, 0, 90, 511), fill=(240, 243, 246)); d.ellipse((300, 60, 400, 400), fill=(232, 236, 240)); d.rectangle((206, 0, 250, 215), fill=(252, 236, 208)); return noise(im, 3, soft=3)


def t_tub():
    im, d = canvas((244, 238, 226)); d.rectangle((0, 0, 511, 62), fill=(222, 96, 130)); d.rectangle((0, 62, 511, 76), fill=(255, 250, 244))
    d.rectangle((0, 245, 511, 262), fill=(222, 96, 130)); d.rectangle((0, 262, 511, 330), fill=(236, 232, 224))
    for k in range(3):
        cx = 85 + k * 171; d.pieslice((cx - 34, 150, cx + 34, 292), 240, 300, fill=(214, 160, 96)); d.polygon([(cx - 22, 170), (cx + 22, 170), (cx, 238)], fill=(214, 160, 96))
        for x, y, c in ((-13, 138, (250, 196, 208)), (13, 138, (126, 80, 56)), (0, 112, (255, 246, 214))): d.ellipse((cx + x - 19, y - 15, cx + x + 19, y + 24), fill=c)
        d.ellipse((cx - 5, 92, cx + 5, 104), fill=(206, 40, 56))
    r = np.random.RandomState(6); d.rectangle((0, 332, 511, 511), fill=(250, 232, 196))
    for _ in range(150): x, y = r.randint(0, 512), r.randint(340, 512); d.ellipse((x, y, x + r.randint(4, 10), y + r.randint(3, 8)), fill=((104, 64, 44), (255, 244, 220), (238, 190, 170))[r.randint(3)])
    return noise(im, 2.5, soft=1)


def t_glass():
    im, d = canvas((168, 212, 236)); d.rectangle((0, 0, 511, 48), fill=(226, 240, 247)); r = np.random.RandomState(7)
    for x in (40, 210, 380): d.rectangle((x, 10, x + 26, 300), fill=(222, 241, 250)); d.rectangle((x + 36, 10, x + 42, 300), fill=(206, 233, 246))
    for _ in range(120): x, y = r.randint(0, 512), r.randint(60, 300); s = r.randint(2, 6); d.ellipse((x, y, x + s, y + s * 1.3), fill=(216, 238, 248)); d.arc((x, y, x + s, y + s * 1.3), 0, 180, fill=(130, 180, 212))
    d.rectangle((0, 334, 511, 511), fill=(186, 224, 242)); d.rectangle((20, 350, 250, 440), fill=(226, 243, 251)); return im.filter(ImageFilter.GaussianBlur(1))


def t_bubble():
    im, d = canvas((214, 228, 236))
    for side in (0, 256):
        for j in range(20):
            for i in range(-1, 11):
                x, y = side + i * 25 + (12 if j % 2 else 0) + 2, j * 26 + 2
                if x < side or x + 21 > side + 256: continue
                flat = (i * 7 + j * 13) % 17 == 0; d.ellipse((x, y, x + 21, y + 21), fill=(206, 220, 229) if flat else (190, 210, 222))
                if not flat: d.ellipse((x + 1, y + 1, x + 17, y + 17), fill=(228, 240, 246)); d.ellipse((x + 4, y + 4, x + 10, y + 10), fill=(255, 255, 255))
    return im.filter(ImageFilter.GaussianBlur(.8))


def t_choco():
    im, d = canvas((96, 54, 34)); d.rectangle((0, 0, 255, 204), fill=(98, 56, 36))
    for i in range(4):
        for j in range(3): x, y = i * 64, j * 68; d.rectangle((x + 4, y + 4, x + 60, y + 64), fill=(126, 76, 50)); d.rectangle((x + 12, y + 12, x + 52, y + 56), fill=(108, 62, 40)); d.line((x + 4, y + 4, x + 60, y + 4), fill=(160, 104, 74), width=3)
    d.rectangle((256, 0, 511, 360), fill=(140, 40, 72)); d.rectangle((256, 120, 511, 250), fill=(240, 214, 160)); d.rectangle((256, 128, 511, 134), fill=(140, 40, 72)); d.rectangle((256, 236, 511, 242), fill=(140, 40, 72))
    for x in (300, 352, 404, 456): d.ellipse((x - 14, 160, x + 14, 212), fill=(120, 70, 44)); d.line((x - 6, 168, x + 6, 204), fill=(80, 44, 28), width=3)
    d.rectangle((256, 384, 511, 440), fill=(214, 218, 224))
    for x in range(256, 512, 9): d.line((x, 384, x + 5, 440), fill=(244, 246, 250), width=2)
    return noise(im, 2.5, soft=1)


def t_sandwich():
    im, d = canvas((222, 176, 112)); d.rectangle((0, 0, 255, 255), fill=(190, 124, 62)); d.rounded_rectangle((8, 8, 247, 247), 30, fill=(238, 204, 146)); d.rectangle((270, 10, 500, 90), fill=(214, 158, 92))
    for i, c in enumerate(((238, 204, 146), (96, 168, 62), (206, 60, 48), (246, 200, 70), (226, 150, 150))): d.rectangle((i * 64, 300, i * 64 + 63, 370), fill=c)
    return noise(noise(im, 8, 2, 2), 5, 3)


def t_brush():
    im, d = canvas((190, 84, 130)); d.rectangle((40, 0, 70, 310), fill=(224, 130, 170)); d.rectangle((256, 0, 511, 511), fill=(60, 50, 58)); r = np.random.RandomState(8)
    for _ in range(900): x, y = r.randint(256, 512), r.randint(40, 470); d.line((x, y, x, y + 7), fill=(128, 112, 120) if r.rand() < .5 else (96, 82, 92), width=2)
    d.rectangle((256, 470, 511, 511), fill=(190, 84, 130)); d.rectangle((256, 0, 511, 30), fill=(190, 84, 130)); return im


def t_lens():
    im, d = canvas((198, 160, 84)); d.rectangle((0, 0, 255, 511), fill=(96, 56, 36)); d.rectangle((0, 0, 255, 130), fill=(210, 172, 92)); d.rectangle((50, 130, 80, 511), fill=(134, 84, 56)); d.rectangle((256, 120, 511, 200), fill=(232, 198, 112)); d.rectangle((256, 246, 511, 511), fill=(196, 226, 240)); d.ellipse((270, 262, 498, 500), fill=(212, 236, 246)); d.polygon([(300, 400), (400, 280), (432, 290), (320, 430)], fill=(250, 254, 255)); d.polygon([(352, 440), (452, 318), (462, 332), (366, 452)], fill=(240, 250, 254)); return noise(im, 2, soft=3)


def t_pillow():
    im, d = canvas((240, 236, 226))
    for side in (0, 256):
        for i in range(9): d.rectangle((side + i * 30, 0, side + i * 30 + 9, 511), fill=(204, 218, 232))
        d.rectangle((side, 0, side + 255, 511), outline=(188, 204, 222), width=9)
    return noise(im, 2.5, soft=2)


def halves(t, w, h, low): return {t + 'Left': ('l', lambda: half(w, h, low, True), t), t + 'Right': ('r', lambda: half(w, h, low, False), t)}


TEX = dict(Letter=t_letter, Photo=t_photo, Notebook=t_book, Pen=t_pen, Spoon=t_spoon, Tub=t_tub, Glass=t_glass, Bubble=t_bubble, Chocolate=t_choco, Sandwich=t_sandwich, Brush=t_brush, Lens=t_lens, Pillow=t_pillow)
THINGS = {'Letter': ('l', letter, 'Letter'), **halves('Letter', 7, 20, 4), 'Ball': ('r', ball, 'Letter'), 'Photo': ('l', photo, 'Photo'), **halves('Photo', 6, 9, 2.5), 'NotebookShut': ('l', lambda: book(0), 'Notebook'), 'NotebookLift': ('l', lambda: book('a'), 'Notebook'), 'NotebookHalf': ('l', lambda: book(1), 'Notebook'), 'NotebookFall': ('l', lambda: book('b'), 'Notebook'), 'Notebook': ('l', book, 'Notebook'), 'Pen': ('r', lambda: pen(0), 'Pen'),
          'Spoon': ('r', spoon, 'Spoon'), 'Tub': ('l', tub, 'Tub'), 'Glass': ('r', glass, 'Glass'), 'Bubble': ('l', bubble, 'Bubble'), 'Chocolate': ('l', choco, 'Chocolate'), 'ChocolateBitten': ('l', lambda: choco(1), 'Chocolate'), 'ChocolateEnd': ('l', lambda: choco(2), 'Chocolate'), 'Sandwich': ('l', sandwich, 'Sandwich'),
          'Brush': ('r', brush, 'Brush'), 'Lens': ('r', lens, 'Lens'), 'Pillow': ('r', pillow, 'Pillow'), 'Ingredients': ('', board, 'Sandwich')}
# Activite : (objet, montre a, retire a) en secondes ; 0 : des le debut, None : jusqu'a la fin.
# Un nom en ~ est un son joue en boucle par le mod, pas un objet.
def opening(t): return [('NotebookShut', 0, t), ('NotebookLift', t, t + .1), ('NotebookHalf', t + .1, t + .2), ('NotebookFall', t + .2, t + .3), ('Notebook', t + .3, None)]
PLAN = {39: [('~chanson', .8, 6.5)], 37: [('Letter', 0, 4.5)], 40: [('Spoon', 0, 3.3), ('Sandwich', 3.6, None)], 42: [('Tub', 3.0, None)], 60: [('LetterLeft', 0, None), ('LetterRight', 0, None)], 1: [('Pillow', 0, None)], 2: [('Letter', 0, 4.4), ('Pen', 0, 4.1), ('LetterLeft', 4.4, 5.9), ('LetterRight', 4.4, 5.9), ('Ball', 5.9, 6.4)], 3: [('Tub', 0, None), ('Spoon', 0, None)], 7: [*opening(4.3), ('Pen', 3.8, None)],
        13: [('Brush', 0, None), ('~chanson', .6, 4.9)], 14: [*opening(1.2), ('Pen', 0, 5.6)], 19: [*opening(1.1), ('Pen', 0, 6.2)], 22: [('Sandwich', .6, None)], 23: [('Glass', 0, None)], 25: [('Bubble', 0, None)],
        30: [*opening(2.7), ('Pen', 0, 5.0)], 33: [('Lens', 3.1, 6.1)], 34: [('Photo', 0, 3.1), ('PhotoLeft', 3.1, 4.9), ('PhotoRight', 3.1, 4.9)], 35: [('Chocolate', 0, 1.9), ('ChocolateBitten', 1.9, 5.3), ('ChocolateEnd', 5.3, None)]}
_rig = []
def RIGS():
    if not _rig: _rig.append(gestes.Rig('/tmp/TS3Renderer', '/mnt/project-files/animations-sims4/sources/reference-ts3.zip'))
    return _rig[0]


def hand_mesh(name):
    """Sommets (m), normales, uv, triangles, dans le repere de la main."""
    s, make, _ = THINGS[name]; g = RIGS()
    if not s: HAND[0] = 1; m = make(); I, M = gestes.Ro.identity(), np.eye(3)
    else:
        HAND[0] = -1 if s == 'l' else 1; m = make(); f0, p0 = map(np.array, g.hand_axes(s)); c0 = np.cross(f0, p0) * (-1 if s == 'l' else 1); M = np.array([f0, p0, c0]).T; I = g.R0[g.b(s + '_hand')].inv()
    V = I.apply((M @ np.array(m.v).T).T / 100); Nn = I.apply((M @ np.array(m.n).T).T); F_ = np.array(m.f)
    a, b, c = (V[F_[:, k]] for k in range(3)); x = np.cross(b - a, c - a); ok = np.linalg.norm(x, axis=1) > 1e-10; F_, x = F_[ok], x[ok]
    bad = (x * Nn[F_].sum(1)).sum(1) < 0; F_[bad] = F_[bad][:, ::-1]
    return V, Nn, np.clip(np.array(m.t), 0, 1), F_


if __name__ == '__main__':
    for n in THINGS:
        V, _, t, f = hand_mesh(n); print('%-12s %4d sommets %4d triangles  taille cm %s' % (n, len(V), len(f), (np.ptp(V, 0) * 100).round(1)))
    os.makedirs('tex', exist_ok=True); big = Image.new('RGB', (256 * 7, 512))
    for i, (n, fn) in enumerate(TEX.items()): big.paste(fn().resize((256, 256), Image.LANCZOS), (256 * (i % 7), 256 * (i // 7)))
    big.save('tex/planche.png')
