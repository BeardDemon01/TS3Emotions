"""Controle : hauteur de la pointe du stylo et de la main droite au-dessus de la page, cuillere et bouche."""
import numpy as np, rendu, gestes, objets, choregraphies as ch
from rendu import g, pose
L, Rr = gestes.palm_frame(g, 'l'), gestes.palm_frame(g, 'r'); l, r = g.b('l_hand'), g.b('r_hand')
turn = lambda R, m: R[m] * g.R0[m].inv()
def page(n):
    objets.HAND[0] = -1; b = ch.C[n]['prop'] == 'book'; o, x, y = objets.lying(9, .30, 15, 20, lift=3.1) if b else objets.lying(9, .17, 14, 20, lift=1.9); z = objets.cross(x, y); return o + z * (.43 if b else .05), x, y, z
def run(n, a, b, step=.1):
    c = rendu.load(n); o, x, y, z = page(n); rows = []
    for t in np.arange(a, b, step):
        R, P = pose(c, int(t * 30)); to = lambda p: L.T @ turn(R, l).inv().apply(p - P[l]) * 100 - o
        nib = to(P[r] + turn(R, r).apply(Rr @ gestes.TIPS['pen'] / 100)); J = []
        for f in ('index', 'mid', 'ring', 'pinky', 'thumb'):
            j = [P[g.b('r_%s%d' % (f, i))] for i in range(3)]; J += [(p, .95) for p in (*j, j[2] + .9 * (j[2] - j[1]))]
        J.append((P[r], 2)); q = [(to(p), w) for p, w in J]; h = [(v @ z - w) for v, w in q if abs(v @ x) < 9 and abs(v @ y) < 11]
        rows.append((t, nib @ x, nib @ y, nib @ z, min(h) if h else 99))
    a = np.array(rows); print(n, 'pointe x %.1f..%.1f y %.1f..%.1f hauteur %.1f..%.1f ; main au-dessus de la page, min %.1f a %.2f s' % (*[f(a[:, k]) for k in (1, 2, 3) for f in (np.min, np.max)], a[:, 4].min(), a[a[:, 4].argmin(), 0]))
for n, a, b in ((2, .8, 3.9), (7, 5, 6.2), (7, 4, 5), (14, 1.9, 2.5), (14, 4.3, 5.2), (19, 1.7, 2.1), (19, 3.9, 4.9), (30, 3.4, 4.4)): run(n, a, b)
