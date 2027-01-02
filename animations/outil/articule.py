"""Des poignets qui restent naturels : on tourne d'abord le coude, puis on ramene la main dans ce que font les animations du jeu.

Mesures sur 83 animations du jeu (poignets.py jeu), 99 images sur 100 : torsion de -115 a 78, flexion de -85 (vers le dos de la main, en appui)
a 33 (vers la paume), inclinaison de -46 a 32. Les limites ci-dessous restent dedans.
"""
import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation as Ro
TORSION, FLEX, INCL = (-105, 78), (-55, 38), (-34, 30)                     # degres
GRID = np.radians(np.arange(-100, 101, 5))
nrm = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def frames(a, b):
    a = nrm(a); c = nrm(np.cross(a, b)); return Ro.from_matrix(np.stack([a, np.cross(c, a), c], -1))


def soft(x, lo, hi, start=.7):
    """x tel quel au milieu, puis amorti vers la limite sans l'atteindre."""
    m, h = (lo + hi) / 2, (hi - lo) / 2; u = (x - m) / h; a = np.abs(u)
    return m + h * np.sign(u) * np.where(a < start, a, start + (1 - start) * np.tanh((a - start) / (1 - start)))


class Arm:
    """Un bras sur toute l'animation : epaule S, cible T, main H (repere du Sim), pole, buste B."""
    def __init__(self, g, s, rec):
        self.g, self.s, self.x = g, s, 1 if s == 'l' else -1
        self.S, self.T, self.pole = (np.array([r[k] for r in rec]) for k in ('S', 'T', 'pole')); self.H, self.B = (Ro.concatenate([r[k] for r in rec]) for k in 'HB')
        a, b, c = (g.b('%s_%s' % (s, n)) for n in ('upperarm', 'forearm', 'hand')); P0 = g.P0
        self.u0, self.v0 = P0[b] - P0[a], P0[c] - P0[b]; self.la, self.lb = np.linalg.norm(self.u0), np.linalg.norm(self.v0)
        self.K = frames(self.v0[None], np.cross(self.u0, self.v0)[None]).inv() * g.R0[b]; self.Hr = g.R0[c]; self.q0 = g.q0[c]
        f, p = g.hand_axes(s); I = g.R0[c].inv(); self.h1 = nrm(np.cross([0, 1., 0], I.apply(p))); self.h2 = nrm(np.cross(self.h1, [0, 1., 0]))

    def elbow(self, T, phi):
        w = T - self.S; d = np.linalg.norm(w, axis=1); u = nrm(w); d = np.minimum(d, (self.la + self.lb) * .995)
        n = nrm(self.pole - u * np.sum(self.pole * u, 1)[:, None]); n = n * np.cos(phi)[:, None] + np.cross(u, n) * np.sin(phi)[:, None]
        k = (self.la ** 2 - self.lb ** 2 + d * d) / (2 * d); h = np.sqrt(np.maximum(self.la ** 2 - k * k, 0))
        M = self.S + u * k[:, None] + n * h[:, None]; v = self.S + u * d[:, None] - M
        return M, frames(v, np.cross(n, u)) * self.K                       # coude, rotation de l'avant-bras

    def split(self, F, H):
        q = (self.q0.inv() * F.inv() * H * self.Hr).as_quat(); q = np.where(q[:, 3:] < 0, -q, q); t = 2 * np.arctan2(q[:, 1], q[:, 3])
        v = (Ro.from_rotvec(np.c_[0 * t, -t, 0 * t]) * Ro.from_quat(q)).as_rotvec()
        return np.degrees(np.c_[(t + np.pi) % (2 * np.pi) - np.pi, v @ self.h1, v @ self.h2]) * [self.x, 1, self.x]

    def join(self, F, a):
        a = np.radians(a * [self.x, 1, self.x]); z = 0 * a[:, 0]
        return F * self.q0 * Ro.from_rotvec(np.c_[z, a[:, 0], z]) * Ro.from_rotvec(a[:, 1:2] * self.h1 + a[:, 2:] * self.h2) * self.Hr.inv()

    def turn(self):
        """L'angle du coude a chaque image : le plus petit cout, sans a-coup."""
        over = lambda x, lo, hi: np.maximum(0, np.maximum(lo - x, x - hi)); C = []
        for p in GRID:
            M, F = self.elbow(self.T, np.full(len(self.T), p)); a = self.split(F, self.H); e = self.B.inv().apply(M - self.S) * [self.x, 1, 1] / self.g.size
            C.append((over(a[:, 0], -85, 55) / 14) ** 2 + (over(a[:, 1], -38, 22) / 10) ** 2 + (over(a[:, 2], -22, 20) / 10) ** 2 + 2.2 * (p / 1.0) ** 2
                     + (np.maximum(0, e[:, 1] + .12) / .05) ** 2 + (np.maximum(0, .0 - e[:, 0]) / .03) ** 2)
        C = np.array(C).T; step = 260 * (GRID[:, None] - GRID[None]) ** 2; best = C[0].copy(); back = []
        for c in C[1:]:
            m = best[None] + step; j = m.argmin(1); back.append(j); best = m[np.arange(len(j)), j] + c
        j = best.argmin(); out = [j]
        for b in back[::-1]: j = b[j]; out.append(j)
        return gaussian_filter1d(GRID[np.array(out[::-1])], 5, mode='nearest')

    def natural(self, pivot, clamp=True):
        """Rend l'angle du coude, la cible et la main corriges. pivot : le point de la main qui ne bouge pas (repere de la main)."""
        phi = self.turn(); T, H = self.T, self.H
        if not clamp: return phi, T, H
        for _ in range(4):
            _, F = self.elbow(T, phi); a = self.split(F, self.H); t = np.degrees(np.unwrap(np.radians(a[:, 0])))
            mid = sum(TORSION) / 2; t -= 360 * np.round((np.median(t) - mid) / 360); t2 = np.clip(t, mid - 180, mid + 180)
            b = np.c_[soft(t2, *TORSION), soft(a[:, 1], *FLEX), soft(a[:, 2], *INCL)]
            d = gaussian_filter1d(b - np.c_[t, a[:, 1:]], 1.5, axis=0, mode='nearest')
            H = self.join(F, np.c_[t, a[:, 1:]] + d); T = self.T + self.H.apply(pivot) - H.apply(pivot)
        self.cut = np.degrees((H * self.H.inv()).magnitude()); return phi, T, H
