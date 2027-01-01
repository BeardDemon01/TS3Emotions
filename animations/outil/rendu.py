"""Dessine un clip ecrit, relu depuis le fichier, sur un mannequin simple. Rien d'EA a l'image."""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.spatial.transform import Rotation as Ro
import gestes
g = gestes.Rig('/tmp/TS3Renderer', '/mnt/project-files/animations-sims4/sources/reference-ts3.zip'); r = g.r
def pose(c, f):
    q, p = [], []
    for i in range(len(r.names)):
        t = c.tracks.get(r.hashes[i], {})
        q.append(Ro.from_quat(t[2].pair(f)[0] if 2 in t else r.rot[i])); p.append(np.asarray(t[1].pair(f)[0][:3] if 1 in t else r.pos[i], float))
    return g.world(q, np.array(p))
SKIN, TOP, LEG, SHOE, HAIR, PIL = (232, 184, 150), (74, 128, 190), (62, 66, 88), (40, 40, 46), (92, 58, 38), (250, 246, 232)
def body(c, f, prop):
    R, P = pose(c, f); b = g.b; S = []
    turn = lambda m: R[m] * g.R0[m].inv()
    def cap(a, e, ra, rb, col, side=None, n=None):
        L = np.linalg.norm(np.subtract(e, a)); n = n or max(2, int(L / (min(ra, rb) * .11)) + 1)
        for w in np.linspace(0, 1, n):
            o = np.asarray(a) * (1 - w) + np.asarray(e) * w; rr = ra * (1 - w) + rb * w
            if side is None: S.append((*o, rr, *col))
            else:
                for u in np.linspace(-1, 1, 9): S.append((*(o + side * u), rr, *col))
    X = lambda m, w: turn(m).apply([w, 0, 0])
    at = lambda m, v: P[m] + turn(m).apply(v)
    s0, s1, s2 = b('spine0'), b('spine1'), b('spine2'); rt = b('root_bind')
    cap(at(rt, [0, -.02, -.005]), P[s0], .088, .085, LEG, X(rt, .075)); cap(P[s0], P[s1], .084, .088, TOP, X(s0, .06)); cap(P[s1], P[s2], .088, .092, TOP, X(s1, .065)); cap(P[s2], at(s2, [0, .06, -.01]), .092, .075, TOP, X(s2, .075))
    cap(at(s2, [0, .08, -.02]), P[b('head')], .05, .047, SKIN)
    h = b('head'); H = turn(h)
    cap(at(h, [0, .085, .008]), at(h, [0, .004, .048]), .088, .050, SKIN, n=60)
    S.append((*(P[h] + H.apply([0, .035, .108])), .014, *SKIN))
    for v, rr in (([0, .11, -.02], .096), ([0, .07, -.045], .085), ([0, .135, .02], .078), ([.055, .09, -.01], .05), ([-.055, .09, -.01], .05)): S.append((*(P[h] + H.apply(v)), rr, *HAIR))
    for sgn, e, lid in ((1, 'lefteye', 'leftuplid'), (-1, 'righteye', 'rightuplid')):
        shut = np.degrees((R[b('head')].inv() * R[b(lid)] * (g.R0[b('head')].inv() * g.R0[b(lid)]).inv()).as_rotvec()[0]) > 20
        o = P[b(e)] + H.apply([0, 0, .017]); S.append((*o, .012, *(SKIN if shut else (255, 255, 255)))); S.append((*(o + H.apply([0, -.004 if shut else 0, .0075])), .0055, *((110, 70, 55) if shut else (40, 60, 90))))
        o = P[b(('left' if sgn > 0 else 'right') + 'inbrow')] + H.apply([0, .004, -.002]); e2 = P[b(('left' if sgn > 0 else 'right') + 'outbrow')] + H.apply([0, .004, -.006]); cap(o, e2, .0055, .004, HAIR)
    jaw = P[b('lolip')] - P[b('uplip')]; op = max(0, -H.inv().apply(jaw)[1] - .014); mid = P[b('uplip')] + H.apply([0, -.014, -.012])
    for cn in ('leftmouth', 'rightmouth'):
        e2 = P[b(cn)] + H.apply([0, -.006, .004]); cap(mid, mid + (e2 - mid) * .8, .004 + op * .4, .0035 + op * .15, (130, 45, 50))
    for s in 'lr':
        t, k, a, o = (P[b('%s_%s' % (s, n))] for n in ('thigh', 'calf', 'foot', 'toe'))
        cap(t, k, .082, .057, LEG); cap(k, a, .057, .042, LEG); cap(a - [0, .05, .03], o + [0, .032, 0], .04, .034, SHOE); cap(o + [0, .032, 0], o + turn(b(s + '_toe')).apply([0, .028, .06]), .034, .026, SHOE)
        c, u, e, w = (P[b('%s_%s' % (s, n))] for n in ('clavicle', 'upperarm', 'forearm', 'hand'))
        cap(c, u, .06, .056, TOP); cap(u, e, .052, .041, TOP); cap(e, e * .3 + w * .7, .04, .03, TOP); cap(e * .3 + w * .7, w, .028, .024, SKIN)
        for n in ('index', 'mid', 'ring', 'pinky', 'thumb'):
            j = [P[b('%s_%s%d' % (s, n, m))] for m in range(3)]; tip = j[2] + .9 * (j[2] - j[1])
            cap(w, j[0], .019, .0125, SKIN); cap(j[0], j[1], .0125, .011, SKIN); cap(j[1], j[2], .011, .010, SKIN); cap(j[2], tip, .010, .0085, SKIN)
    if prop is not None: S += prop(R, P)
    return np.array(S)
def pillow(R, P):
    """L'oreiller est tenu par la main droite seule, comme dans le jeu."""
    m = g.b('r_hand'); H = R[m] * g.R0[m].inv()
    G = g.hand_rot('r', gestes.unit([.62, .78, -.05]), gestes.unit([.22, -.08, -.97])); W = H * G.inv()
    C = P[m] - W.apply(np.array([-.155, -.085, gestes.PILLOW[2] + .012])); out = []
    a, b_, d = gestes.PILLOW
    for x in np.linspace(-1, 1, 41):
        for y in np.linspace(-1, 1, 29):
            e = (1 - abs(x) ** 3.2) * (1 - abs(y) ** 3.2); rr = .010 + (d - .010) * e ** .45
            pinch = 1 - .07 * (1 - abs(y) ** 2) * abs(x) ** 2 - .0
            out.append((*(C + W.apply([x * (a - .01) * pinch, y * (b_ - .01) * (1 - .08 * (1 - abs(x) ** 2)), 0])), rr, *PIL))
    return out
def held(s, grip, local):
    """Un objet tenu par une main : position et axes dans le repere de la paume."""
    def f(R, P):
        m = g.b(s + '_hand'); H = R[m] * g.R0[m].inv(); f0, p0 = g.hand_axes(s); c0 = np.cross(f0, p0) * (-1 if s == 'l' else 1)
        return local(lambda u, v, w: P[m] + H.apply(np.array(f0) * u + np.array(p0) * v + c0 * w))
    return f
def tub(at):
    out = []
    for h in np.linspace(0, 1, 16):
        for t in np.linspace(0, 2 * np.pi, 26, endpoint=False):
            rr = .034 + .010 * h; out.append((*at(.085 + rr * np.cos(t), .022 + .085 * h, rr * np.sin(t)), .007, *((245, 245, 245) if .3 < h < .7 else (225, 120, 150))))
    for t in np.linspace(0, 2 * np.pi, 9): out.append((*at(.085 + .018 * np.cos(t), .1, .018 * np.sin(t)), .02, 252, 236, 200))
    return out
def book(at):
    return [(*at(.10 + u, .024 + abs(w) * .05, w), .006, *((150, 60, 60) if abs(w) > .098 or abs(u) > .068 else (250, 248, 238))) for u in np.linspace(-.075, .075, 26) for w in np.linspace(-.105, .105, 36)]
def glass(at):
    return [(*at(.075 + .03 * np.cos(t), .035 + .03 * np.sin(t), (h - .35) * .13), .006, *((150, 205, 240) if h < .75 else (225, 240, 250))) for h in np.linspace(0, 1, 18) for t in np.linspace(0, 2 * np.pi, 22, endpoint=False)]
PROPS = {None: None, 'pillow': pillow, 'tub': held('l', 0, tub), 'book': held('l', 0, book), 'glass': held('r', 0, glass)}
def draw(S, yaw, w=300, h=470, ss=2, look=(0, .93, .05), tall=2.02):
    W, Hh = w * ss, h * ss; k = Hh / tall; V = Ro.from_euler('yx', [-yaw, 8], degrees=True)
    img = np.zeros((Hh, W, 3)); img[:] = [214, 220, 228]
    o = V.apply(np.array([0, 0, 0]) - look); cx, cy = W / 2 + o[0] * k, Hh / 2 - o[1] * k
    yy, xx = np.mgrid[:Hh, :W]; sh = np.exp(-(((xx - cx) / (.34 * k)) ** 2 + ((yy - cy) / (.09 * k)) ** 2) ** 1.5); img *= (1 - .28 * sh)[..., None]
    zb = np.full((Hh, W), -1e9); N = np.zeros((Hh, W, 3)); col = np.zeros((Hh, W, 3))
    C = V.apply(S[:, :3] - look)
    for (x, y, z), rr, c in zip(C, S[:, 3], S[:, 4:]):
        px, py, pr = W / 2 + x * k, Hh / 2 - y * k, rr * k
        x0, x1, y0, y1 = max(0, int(px - pr)), min(W, int(px + pr) + 2), max(0, int(py - pr)), min(Hh, int(py + pr) + 2)
        if x0 >= x1 or y0 >= y1: continue
        u = (np.arange(x0, x1) - px) / pr; v = -(np.arange(y0, y1)[:, None] - py) / pr; d = 1 - u * u - v * v; q = np.sqrt(np.maximum(d, 0)); zz = z + rr * q
        m = (d > 0) & (zz > zb[y0:y1, x0:x1])
        zb[y0:y1, x0:x1][m] = zz[m]; col[y0:y1, x0:x1][m] = c
        N[y0:y1, x0:x1][m] = np.stack([np.broadcast_to(u, d.shape)[m], np.broadcast_to(v, d.shape)[m], q[m]], 1)
    on = zb > -1e8; L = gestes.unit([-.45, .65, .75]); lit = .55 + .5 * np.clip(N @ L, 0, 1)
    edge = np.zeros_like(on)
    for ax in (0, 1): edge |= np.abs(np.diff(zb, axis=ax, append=zb.take([-1], ax))) > .035
    lit = lit * np.where(edge, .72, 1); img[on] = (col * lit[..., None])[on]
    return Image.fromarray(np.clip(img, 0, 255).astype('uint8')).resize((w, h), Image.LANCZOS)
def load(n): return g.cm.read(open('out/a_EmotionsTS3_Alone%d_x.clip' % n, 'rb').read())
def sheet(c, f, prop):
    S = body(c, f, prop); im = Image.new('RGB', (600, 470)); im.paste(draw(S, 32), (0, 0)); im.paste(draw(S, 90), (300, 0)); return im
def cell(a):
    n, f, yaw = a; c = load(n); return draw(body(c, f, PROPS[gestes.every()[n]['prop']]), yaw, 180, 260, 2, (0, .96, .05), 2.2)
def strip(a):
    n, k = a; c = load(n); fs = np.linspace(0, c.frame_count - 1, k + 2)[1:-1].astype(int); im = Image.new('RGB', (180 * k, 260))
    for i, f in enumerate(fs): im.paste(cell((n, f, 32 if i % 4 != 3 else 80)), (180 * i, 0))
    ImageDraw.Draw(im).text((4, 2), str(n), fill=(180, 0, 0)); return im
def gif(n):
    c = load(n); p = PROPS[gestes.every()[n]['prop']]; ims = [sheet(c, f, p) for f in range(0, c.frame_count, 2)]
    mix = Image.new('RGB', (1800, 470)); [mix.paste(ims[int(len(ims) * v)], (600 * i, 0)) for i, v in enumerate((.02, .5, .9))]; pal = mix.quantize(255, method=Image.Quantize.MAXCOVERAGE)
    q = [i.quantize(palette=pal, dither=0) for i in ims]; q[0].save('gif/%02d.gif' % n, save_all=True, append_images=q[1:], duration=[70] * (len(q) - 1) + [700], loop=0, optimize=True); return n
if __name__ == '__main__':
    import os
    from multiprocessing import Pool
    ids = [int(x) for x in sys.argv[2].split(',')]
    with Pool(4) as p:
        if sys.argv[1] == 'planche':
            ims = p.map(strip, [(n, 12) for n in ids], 1); big = Image.new('RGB', (ims[0].width, 260 * len(ims)))
            for i, m in enumerate(ims): big.paste(m, (0, 260 * i))
            big.save(sys.argv[3])
        else: os.makedirs('gif', exist_ok=True); print(p.map(gif, ids, 1))
