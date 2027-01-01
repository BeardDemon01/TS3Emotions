"""Chaque objet sous six angles, faces arriere retirees comme dans le jeu (magenta : on voit l'interieur)."""
import sys, numpy as np, objets, rendu
from PIL import Image, ImageDraw
from scipy.spatial.transform import Rotation as R
names = sys.argv[2].split(',') if len(sys.argv) > 2 else list(objets.THINGS); W = 150; big = Image.new('RGB', (W * 12 + 20, (W + 2) * ((len(names) + 1) // 2)), 'white')
for k, n in enumerate(names):
    c = rendu.cloud(n)[1]; P = c[:, :3] - (c[:, :3].min(0) + c[:, :3].max(0)) / 2; r = np.linalg.norm(P, axis=1).max()
    for a, e in enumerate(([0, 0], [90, 0], [180, 0], [270, 0], [0, 89], [0, -89])):
        q = R.from_euler('yx', e, degrees=True); v, m = q.apply(P), q.apply(c[:, 7:]); px = ((v[:, 0] / r * .95 + 1) * W / 2).astype(int).clip(0, W - 1); py = ((1 - v[:, 1] / r * .95) * W / 2).astype(int).clip(0, W - 1)
        col = np.where(m[:, 2:] > 0, c[:, 4:7] * (.5 + .5 * abs(m[:, 2:])), [[255, 0, 255]]); o = np.argsort(v[:, 2]); im = np.full((W, W, 3), 235, 'uint8'); oo = np.repeat(o, 4); im[np.clip(py[oo] + np.tile([0, 0, 1, 1], len(o)), 0, W - 1), np.clip(px[oo] + np.tile([0, 1, 0, 1], len(o)), 0, W - 1)] = col[oo]
        big.paste(Image.fromarray(im), (k % 2 * (W * 6 + 20) + a * W, k // 2 * (W + 2)))
    ImageDraw.Draw(big).text((k % 2 * (W * 6 + 20) + 2, k // 2 * (W + 2)), n, fill=(200, 0, 0))
big.save(sys.argv[1])
