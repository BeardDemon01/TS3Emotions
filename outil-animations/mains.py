"""Ecarte les mains du tronc : les vetements des Sims 3 sont plus epais que le corps sur lequel les gestes des Sims 4 sont faits.

Le tronc est un cylindre ovale qui suit la colonne. Une main trop proche avance droit devant la surface ; l'epaule et le coude
suivent, et la main garde son orientation.
"""
import math
import numpy as np
from rotation import Rot
MARGIN = 0.032                                          # m, entre le milieu d'un doigt et cette surface
HEIGHTS = (0.98, 1.13, 1.29, 1.40, 1.49, 1.52)          # au repos
SIDE, FRONT, BACK = (.155, .14, .13, .145, .15, .15), (.145, .145, .125, .125, .08, .08), .09    # le bas d'un haut s'ecarte du ventre
REACH = 0.995                                           # part de la longueur du bras qu'une main peut atteindre


def spread(push, wide=4, sigma=2.0):
    """Etale les ecarts dans le temps, sans les diminuer, pour que la main ne saute pas."""
    n = len(push); size = np.linalg.norm(push, axis=1)
    if not size.any(): return push
    k = np.exp(-.5 * (np.arange(-2 * wide, 2 * wide + 1) / sigma) ** 2); k /= k.sum()
    pad = lambda a: np.pad(a, [(2 * wide, 2 * wide)] + [(0, 0)] * (a.ndim - 1), 'edge')
    smooth = lambda a: np.stack([np.convolve(c, k, 'valid') for c in pad(a).T], 1)
    most = np.array([size[max(0, f - wide):f + wide + 1].max() for f in range(n)])
    way = smooth(push); way /= np.maximum(np.linalg.norm(way, axis=1), 1e-9)[:, None]
    return way * smooth(most[:, None])


class Hands:
    def __init__(self, rig, rest_R, rest_P):
        names = {n.lower(): i for i, n in enumerate(rig.names)}
        self.parents, self.rest_R, self.rest_P = rig.parents, rest_R, rest_P
        self.spine = [names['b__spine%d__' % k] for k in range(3)]
        self.arms, self.points = {}, {}
        for s in 'lr':
            self.arms[s] = [names['b__%s_%s__' % (s, b)] for b in ('upperarm', 'forearm', 'hand')]
            fingers = [[names.get('b__%s_%s%d__' % (s, f, k)) for k in (1, 2)] for f in ('thumb', 'index', 'mid', 'ring', 'pinky')]
            self.points[s] = [f for f in fingers if None not in f]

    def world(self, q, p):
        R, P = [], []
        for i, j in enumerate(self.parents):
            r = Rot(q[i])
            R.append(r if j < 0 else R[j] * r); P.append(np.array(p[i], float) if j < 0 else P[j] + R[j].apply(p[i]))
        return R, P

    def away(self, R, P, s, move):
        """Deplacement qui manque encore a la main s, deja deplacee de `move`."""
        spots = [P[self.arms[s][2]]] + [x for a, b in self.points[s] for x in (P[a], P[b], P[b] + .9 * (P[b] - P[a]))]
        worst, out = 0, np.zeros(3)
        turns = [self.rest_R[k] * R[k].inv() for k in self.spine]
        for x in spots:
            for n, k in enumerate(self.spine):
                v = np.array(turns[n].apply(x + move - P[k])) + self.rest_P[k]
                low = HEIGHTS[0] if n == 0 else self.rest_P[k][1]
                high = HEIGHTS[-1] if n == 2 else self.rest_P[self.spine[n + 1]][1]
                if not low <= v[1] < high: continue
                a = np.interp(v[1], HEIGHTS, SIDE); b = np.interp(v[1], HEIGHTS, FRONT) if v[2] > 0 else BACK
                # la marge s'annule aux deux bouts du tronc
                margin = MARGIN * min(1, (v[1] - HEIGHTS[0]) / .05, (HEIGHTS[-1] - v[1]) / .05)
                r = math.hypot(v[0], v[2]); k_ = max(math.hypot(v[0] / a, v[2] / b), 1e-6)
                lack = margin - (k_ - 1) * r / k_
                if lack > worst:
                    g = np.array([v[0] / a ** 2, 0, v[2] / b ** 2]); g /= max(np.linalg.norm(g), 1e-9)
                    worst, out = lack, np.array(turns[n].inv().apply(g * lack))
        return out

    def bend(self, R, P, s, move):
        """Rotations du bras, de l'avant-bras et de la main (repere du Sim) qui deplacent la main de `move`."""
        up, fore, hand = self.arms[s]
        S, E, H = P[up], P[fore], P[hand]; T = H + move
        u, v = E - S, H - E; a, b = np.linalg.norm(u), np.linalg.norm(v)
        d = min(np.linalg.norm(T - S), (a + b) * REACH); d = max(d, abs(a - b) + 1e-4)
        axis = np.cross(u, v); size = np.linalg.norm(axis)
        axis = axis / size if size > 1e-6 else np.cross(u, [0, 0, 1.0]) / max(np.linalg.norm(np.cross(u, [0, 0, 1.0])), 1e-9)
        now = math.acos(np.clip(np.dot(u, v) / (a * b), -1, 1)); want = math.acos(np.clip((d * d - a * a - b * b) / (2 * a * b), -1, 1))
        elbow = Rot.from_rotvec(axis * (want - now))
        x = E + elbow.apply(v) - S; y = T - S
        x /= np.linalg.norm(x); y /= np.linalg.norm(y); c = np.cross(x, y); n = np.linalg.norm(c)
        arc = Rot.from_rotvec(c / n * math.atan2(n, np.dot(x, y)) if n > 1e-9 else c)
        return arc * R[up], arc * elbow * R[fore], R[hand]

    def clear(self, Q, T):
        """Corrige sur place les rotations locales Q (image, os) ; rend l'ecart le plus grand, en metres."""
        world = [self.world(q, t) for q, t in zip(Q, T)]; most = 0
        for s in 'lr':
            push = np.zeros((len(Q), 3))
            for _ in range(3):
                more = np.zeros_like(push)
                for f, (R, P) in enumerate(world):
                    for _ in range(4):
                        step = self.away(R, P, s, push[f] + more[f])
                        if np.linalg.norm(step) < 2e-4: break
                        more[f] += step
                if not more.any(): break
                push += spread(more)
            up, fore, hand = self.arms[s]
            for f, (R, P) in enumerate(world):
                if np.linalg.norm(push[f]) < 1e-5: continue
                a, b, c = self.bend(R, P, s, push[f]); base = R[self.parents[up]]
                Q[f][up], Q[f][fore], Q[f][hand] = (base.inv() * a).q, (a.inv() * b).q, (b.inv() * c).q
            most = max(most, float(np.linalg.norm(push, axis=1).max(initial=0)))
        return most
