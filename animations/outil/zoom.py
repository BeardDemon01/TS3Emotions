"""Gros plans : zoom.py sortie n:t,t,t n:t ... (deux vues par instant : devant, et par-dessus l'epaule)."""
import sys, numpy as np
from PIL import Image, ImageDraw
from multiprocessing import Pool
import rendu
def one(a):
    n, t = a; c = rendu.load(n); f = min(int(t * 30), c.frame_count - 1); S = rendu.body(c, f, rendu.things(n)); im = Image.new('RGB', (520, 260))
    im.paste(rendu.draw(S, 25, 260, 260, 2, (0, .9, .15), .62) if rendu.gestes.KID else rendu.draw(S, 25, 260, 260, 2, (0, 1.32, .2), .8), (0, 0))
    h = np.median(S[:, :3][(S[:, 1] > 1.55)], 0) if (S[:, 1] > 1.55).any() else [0, 1.7, 0]; K = S[np.linalg.norm(S[:, :3] - [h[0], 1.68, h[2]], axis=1) > .22]; im.paste(rendu.draw(K, 180, 260, 260, 2, (0, 1.2, .3), .6, 55), (260, 0)); ImageDraw.Draw(im).text((4, 3), '%d  %.2f s' % (n, t), fill=(180, 0, 0)); return im
if __name__ == '__main__':
    J = [(int(a.split(':')[0]), float(t)) for a in sys.argv[2:] for t in a.split(':')[1].split(',')]
    with Pool(4) as p: ims = p.map(one, J, 1)
    w = 3; big = Image.new('RGB', (520 * w, 260 * -(-len(ims) // w)), 'white'); [big.paste(m, (520 * (i % w), 260 * (i // w))) for i, m in enumerate(ims)]; big.save(sys.argv[1])
