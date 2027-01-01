"""Pose du pouce pour tenir un sandwich par les coins : le pouce dessus, les doigts dessous. Le resultat est note dans gestes.py (BUN)."""
import numpy as np, gestes
from pince import chain, hinge, g, p0
from scipy.optimize import minimize
N = lambda v: np.array(v) / np.linalg.norm(v)
IN, NEAR, CORNER, LOW, TOP = N((1, 1, 0)), N((-1, 1, 0)), np.array([9.0, 1.8, 0]), 5.0, 8.6
ax = [N(np.cross(g.R0[g.b('r_thumb%d' % m)].apply([0, 1, 0]), p0)) for m in range(3)]
def over(q):
    """Combien q est au-dessus de la tranche du pain (negatif : a cote), dans le plan."""
    d = q - CORNER; return min(d @ IN, d @ NEAR)
def cost(x):
    T = chain('thumb', [x[:3], ax[1] * x[3], ax[2] * x[4]]); v = 0
    for k in range(3):
        for w in np.linspace(0, 1, 6):
            q = T[k] * (1 - w) + T[k + 1] * w
            if over(q) > -.9 and q[2] < TOP + .95: v += min(over(q) + .9, TOP + .95 - q[2]) ** 2 * 10
    return v + .8 * np.sum((T[3] - [9.5, 5.2, TOP + 1.0]) ** 2) + .8 * x[:3] @ x[:3] + np.sum((x[3:] - .1) ** 2)
if __name__ == '__main__':
    r = minimize(cost, [0, 0, 0, .1, .1], method='Powell'); x = r.x; T = chain('thumb', [x[:3], ax[1] * x[3], ax[2] * x[4]])
    print(r.fun, np.degrees(x).round(1).tolist(), T.round(1), [round(over(t), 1) for t in T])
    for n, a in (('index', 45), ('mid', 55), ('pinky', 55)): print(n, chain(n, [hinge * np.radians(a) * k for k in (.75, 1.1, .8)]).round(1).tolist())
