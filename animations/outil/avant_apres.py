"""Avant / apres de profil : avant_apres.py <dossier d'avant> n:angle n:angle ..."""
import sys, rendu, numpy as np
from PIL import Image, ImageDraw, ImageFont
from multiprocessing import Pool
A = sys.argv[1]; J = [(int(a.split(':')[0]), int(a.split(':')[1])) for a in sys.argv[2:]]; F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 15); g = rendu.g
C = {(n, d): g.cm.read(open('%s/%s.clip' % (d, rendu.gestes.NAME % n), 'rb').read()) for n, _ in J for d in (A, 'out')}
def one(a):
    n, yaw, d, t = a; c = C[n, d]; im = Image.new('RGB', (300, 330), 'white'); im.paste(rendu.draw(rendu.body(c, min(int(t * 30), c.frame_count - 1), rendu.things(n)), yaw, 300, 306, 2, (0, 1.25, .2), 1.15), (0, 24))
    ImageDraw.Draw(im).text((8, 4), '%d  %s' % (n, 'avant' if d == A else 'après'), fill=(170, 30, 30) if d == A else (20, 120, 50), font=F); return im
if __name__ == '__main__':
    ts = np.arange(0, 9, .1)
    with Pool(4) as p: r = p.map(one, [(n, y, d, t) for t in ts for n, y in J for d in (A, 'out')], 6)
    k = 2 * len(J); W = 4; fr = []
    for i in range(len(ts)):
        im = Image.new('RGB', (304 * W, 334 * -(-k // W)), 'white'); [im.paste(x, (304 * (j % W), 334 * (j // W))) for j, x in enumerate(r[i * k:i * k + k])]; fr.append(im)
    pal = fr[35].quantize(255, method=Image.Quantize.MAXCOVERAGE); q = [f.quantize(palette=pal, dither=0) for f in fr]; q[0].save('gif/poignets-avant-apres.gif', save_all=True, append_images=q[1:], duration=100, loop=0, optimize=True)
