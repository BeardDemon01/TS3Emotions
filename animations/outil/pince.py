"""Cherche la pose de la pince (pouce et index autour d'un stylo) sur le squelette du jeu. A lancer une fois : le resultat est note dans gestes.py."""
import sys, numpy as np, objets, gestes
from scipy.optimize import minimize
from scipy.spatial.transform import Rotation as Ro
g = objets.RIGS(); s = 'r'; f0, p0 = map(np.array, g.hand_axes(s)); c0 = np.cross(f0, p0); M = np.array([f0, p0, c0]); hinge = np.cross(f0, p0); H = g.P0[g.b('r_hand')]
def chain(n, rots):
    """Positions (cm, repere f p c de la main) des 3 articulations et du bout ; rots : rotvec du monde, au repos."""
    b = [g.b('r_%s%d' % (n, m)) for m in range(3)]; P = [g.P0[b[0]]]; W = Ro.from_rotvec(rots[0])
    for m in (1, 2): P.append(P[-1] + W.apply(g.P0[b[m]] - g.P0[b[m - 1]])); W = W * Ro.from_rotvec(rots[m])
    P.append(P[-1] + (W.apply(g.P0[b[2]] - g.P0[b[1]]) * .9)); return (M @ (np.array(P) - H).T).T * 100
def fingers(x):
    I = chain('index', [hinge * a for a in x[:3]])
    ax = [gestes.unit(np.cross(g.R0[g.b('r_thumb%d' % m)].apply([0, 1, 0]), p0)) for m in range(3)]
    return I, chain('thumb', [x[3:6], ax[1] * x[6], ax[2] * x[7]])
if __name__ == '__main__':
    print('repos', *[a.round(1) for a in fingers(np.zeros(8))], sep='\n')
    print('majeur ferme', *[chain(n, [hinge * np.radians(75) * k for k in (.75, 1.1, .8)]).round(1) for n in ('mid',)])
    seg = lambda p, a, b: np.linalg.norm(a + (b - a) * np.clip((p - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1) - p)
    web = np.array([5.6, .2, 5.9])                                        # entre la base du pouce et celle de l'index : le stylo s'y appuie
    MID = lambda v: chain('mid', [hinge * np.radians(v) * k for k in (.75, 1.1, .8)])
    def cost(x):
        I, T = fingers(x); c = x[8:11]; d = (c - web) / np.linalg.norm(c - web); line = [web + d * t for t in np.linspace(0, 13, 27)]; C = MID(62)
        dist = lambda p, r: max(0, r + .38 - p) ** 2
        v = sum(dist(seg(q, J[k], J[k + 1]), r) for q in line for J, r in ((I, .95), (T, 1.0), (C, .95)) for k in range(3)) * 30
        v += (np.linalg.norm(np.cross(I[3] - web, d)) - 1.2) ** 2 * 12 + (np.linalg.norm(np.cross(T[3] - web, d)) - 1.25) ** 2 * 12   # les deux pulpes touchent
        v += .5 * ((I[3] - T[3]) @ d) ** 2 - 2.0 * min(0, np.dot(np.cross(np.cross(d, I[3] - web), d), np.cross(np.cross(d, T[3] - web), d)) * -.5 + .6) * 0
        a, b = (q - web - d * ((q - web) @ d) for q in (I[3], T[3])); v += 3 * (a @ b / np.linalg.norm(a) / np.linalg.norm(b) + .8) ** 2
        return v + np.sum((x[:3] - np.radians([45, 45, 25])) ** 2) * 3 + np.sum(x[3:6] ** 2) * 1.0 + np.sum((x[6:8] - np.radians([15, 20])) ** 2) * 2
    best = None
    for c in ((9, 7.5, 5), (9.5, 6.5, 4.6), (8.5, 8, 5.5)):
        r = minimize(cost, [*np.radians([42, 48, 22, 10, 0, 0, 15, 20]), *c], method='Powell', options=dict(maxiter=40000, xtol=1e-5, ftol=1e-8))
        if best is None or r.fun < best.fun: best = r
    x = best.x; I, T = fingers(x); d = (x[8:11] - web); d /= np.linalg.norm(d); at = web + d * ((I[3] + T[3]) / 2 - web) @ d if 0 else web + d * (((I[3] + T[3]) / 2 - web) @ d)
    print('cout', best.fun); print('angles', np.degrees(x[:8]).round(1).tolist()); print('axe', d.round(3).tolist(), 'pince', at.round(2).tolist()); print(I.round(1), T.round(1), sep='\n')
