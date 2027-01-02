#!/usr/bin/env python3
"""Ecrit des animations des Sims 3 entierement creees ici : des poses cles, puis le calcul des bras, des jambes et des doigts.

  python3 gestes.py <TS3Renderer> <reference-ts3.zip> <dossier de sortie> <outil-animations ou -> [numeros]

Seuls le squelette (positions au repos) et le format viennent du jeu ; aucun mouvement n'est repris d'un clip d'EA.
"""
import os, struct, sys, zipfile
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.spatial.transform import Rotation as Ro
FPS = 30
KID = os.environ.get('ENFANT') == '1'                                       # le meme geste pour un enfant : bras et buste plus courts, tete presque aussi grande
BODY, HANDS, LEGS = (.69, .75, .65) if KID else (1, 1, 1)
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
E = lambda x=0, y=0, z=0: Ro.from_euler('yxz', [y, x, z], degrees=True)      # x : en avant, y : tourner, z : pencher


def frame(a, b):
    a = unit(a); c = unit(np.cross(a, b)); return Ro.from_matrix(np.c_[a, np.cross(c, a), c])


STEP = 900                                                                # numero du premier changement d'objet, connu de src/HandProps.cs


def steps(n):
    """Les instants ou un objet apparait ou disparait pendant l'activite n."""
    from objets import PLAN
    return sorted({t for _, a, b in PLAN.get(n, ()) for t in (a, b) if t})


def events_block(name):
    """Evenements des Sims 3. Son (3) : son nom, puis le meme dans un champ de 128 octets. Script (4) : un numero que le mod ecoute."""
    from bruits import SONS, child
    n = int(name.split('Alone')[1].split('_')[0]); all_ = sorted([(t, 3, s) for t, s in ((t, child(s) if KID else s) for t, s in SONS.get(n, ()))] + [(t, 4, k) for k, t in enumerate(steps(n))], key=lambda x: x[:2]); body = b''
    for i, (t, kind, v) in enumerate(all_):
        raw = (v if kind == 3 else 'prop').encode() + b'\0'
        body += struct.pack('<2HI3f2I', kind, 0xC1E4, i + 1 if kind == 3 else STEP + v, t, -1, -1, 3 if kind == 3 else 7, len(raw) - 1) + raw + b'\0' * (-len(raw) % 4) + (raw.ljust(128, b'\0') if kind == 3 else b'')
    return b'=CE=' + struct.pack('<4I', 259, len(all_), len(body), 4 if all_ else 0) + body


class Rig:
    def __init__(self, renderer, ref):
        sys.path[:0] = [renderer, os.path.join(renderer, 'tools')]
        from engine import clip, clipwrite, pkg, rig
        import ikfix
        self.cm, self.cw, self.pkg, self.ikfix = clip, clipwrite, pkg, ikfix
        z = zipfile.ZipFile(ref)
        self.r = rig.read(pkg.refpack(z.read('squelettes/00000000_%016X_FFFF.bin' % (0x2183C4B327C38FC9 if KID else 0xD057FCC534C1BCBB))))
        self.i = {n.lower(): k for k, n in enumerate(self.r.names)}
        self.q0 = [Ro.from_quat(q) for q in self.r.rot]; self.p0 = np.array([p[:3] for p in self.r.pos], float)
        self.R0, self.P0 = self.world([q for q in self.q0], self.p0)

    def world(self, q, p):
        R, P = [], []
        for k, j in enumerate(self.r.parents):
            R.append(q[k] if j < 0 else R[j] * q[k]); P.append(p[k] if j < 0 else P[j] + R[j].apply(p[k]))
        return R, np.array(P)

    def b(self, n): return self.i['b__%s__' % n.lower()]

    def limb(self, S, T, a, b, pole, turn=0):
        """Directions des deux segments pour aller de S a T, le coude du cote de pole."""
        d = np.linalg.norm(T - S); self.short = max(self.short, d - (a + b) * .995); d = min(d, (a + b) * .995)
        u = unit(T - S); n = unit(pole - u * np.dot(pole, u)); n = n * np.cos(turn) + np.cross(u, n) * np.sin(turn)
        x = (a * a - b * b + d * d) / (2 * d); h = np.sqrt(max(a * a - x * x, 0))
        M = S + u * x + n * h
        return unit(M - S), unit(S + u * d - M)

    def solve(self, k):
        """k : pose du moment (voir CRI). Rend les rotations et positions locales."""
        q, p = list(self.q0), self.p0.copy(); self.short = getattr(self, 'short', 0)
        W = {}                                                             # rotation ajoutee dans le repere du Sim
        root = self.b('root_bind'); p[root] = p[root] + k['root']; W[root] = E(*k['hips'])
        for n in ('spine0', 'spine1', 'spine2', 'neck', 'head'):
            j = self.r.parents[self.b(n)]
            W[self.b(n)] = W[j] * E(*k[n])
        R, P = [None] * len(q), [None] * len(q)

        def run():
            for m, j in enumerate(self.r.parents):
                if m in W: q[m] = R[j].inv() * (W[m] * self.R0[m])
                R[m] = q[m] if j < 0 else R[j] * q[m]; P[m] = p[m] if j < 0 else P[j] + R[j].apply(p[m])
        for s, x in (('l', 1), ('r', -1)):
            c = self.b(s + '_clavicle')
            W[c] = W[self.b('spine2')] * E(0, 0, x * k['shrug'])
        run()
        twist = lambda m, a: q.__setitem__(m, self.q0[m] * Ro.from_rotvec([0, a, 0]))
        about = lambda m: 2 * np.arctan2(*(lambda t: (t[1], t[3]))((self.q0[m].inv() * q[m]).as_quat() * np.sign((self.q0[m].inv() * q[m]).as_quat()[3] or 1)))
        for s, x in (('l', 1), ('r', -1)):
            # jambes : les pieds restent poses
            a, b, c = (self.b('%s_%s' % (s, n)) for n in ('thigh', 'calf', 'foot')); P0 = self.P0
            foot = P0[c] + [x * k['stance'], 0, 0] + k['foot_' + s]
            la, lb = np.linalg.norm(P0[b] - P0[a]), np.linalg.norm(P0[c] - P0[b])
            u, v = self.limb(P[a], foot, la, lb, np.array([x * .25, 0, 1]))
            h = np.array([1., 0, 0]); n = unit(np.cross(u, np.array([x * .25, 0, 1])))
            W[a] = frame(u, n) * frame(P0[b] - P0[a], -h).inv(); W[b] = frame(v, n) * frame(P0[c] - P0[b], -h).inv(); W[c] = E(k['heel_' + s], x * 8)
            # bras : les mains suivent leur cible
            a, b, c = (self.b('%s_%s' % (s, n)) for n in ('upperarm', 'forearm', 'hand'))
            T, H = k['hand'](s, R, P, self) if callable(k['hand']) else k['hand']
            la, lb = np.linalg.norm(P0[b] - P0[a]), np.linalg.norm(P0[c] - P0[b])
            pole = np.array([x * k['elbow'][0], k['elbow'][1], k['elbow'][2]])
            if k.get('swing'):                                             # le coude suit le bras sans jamais basculer d'un coup
                B = W[self.b('spine2')]; d = B.inv().apply(unit(T - P[a])); c0 = np.cross([0, 0, 1.], d)
                pole = B.apply((Ro.from_rotvec(unit(c0) * np.arccos(np.clip(d[2], -1, 1))) if np.linalg.norm(c0) > 1e-6 else Ro.identity()).apply([x * .6, -.8, 0]) + np.array([x * 1.3, 0, 0]) * max(0, d[1]) + np.array(k.get('pole_' + s, (0, 0, 0))) * [x, 1, 1])
            if 'note' in k: k['note'][s] = dict(S=P[a].copy(), T=np.array(T, float), H=H, pole=pole, B=W[self.b('spine2')])
            u, v = self.limb(P[a], T, la, lb, pole, k.get('turn_' + s, 0)); u0, v0 = P0[b] - P0[a], P0[c] - P0[b]
            n0, n = np.cross(u0, v0), np.cross(u, v)
            W[a] = frame(u, n) * frame(u0, n0).inv(); W[b] = frame(v, n) * frame(v0, n0).inv(); W[c] = H
        run()
        for s in 'lr':
            twist(self.b(s + '_shouldertwist'), -.42 * about(self.b(s + '_upperarm'))); twist(self.b(s + '_wrist'), .47 * about(self.b(s + '_hand')))
            t = about(self.b(s + '_thigh')); twist(self.b(s + '_thightwist'), -.35 * t); twist(self.b(s + '_thighuntwist'), -.70 * t)
            # doigts : autour de l'axe de la paume
            f0, palm = self.hand_axes(s)
            hinge = np.cross(f0, palm); cv = k.get('curl_' + s, (k['curl'],) * 2)
            for n in ('index', 'mid', 'ring', 'pinky'):
                for m in range(3):
                    g = self.b('%s_%s%d' % (s, n, m)); q[g] = self.q0[g] * Ro.from_rotvec(self.R0[g].inv().apply(hinge) * np.radians(cv[0 if n == 'index' else 1] * (.75, 1.1, .8)[m]))
            pinch = float(k.get('pinch_' + s, 0))                          # la pince : pouce et index autour d'un stylo (voir pince.py), main droite
            if pinch > 0:
                for m in range(3):
                    g = self.b('%s_index%d' % (s, m)); a = cv[0] * (.75, 1.1, .8)[m] * (1 - pinch) + PINCH[m] * pinch; q[g] = self.q0[g] * Ro.from_rotvec(self.R0[g].inv().apply(hinge) * np.radians(a))
            for m in range(3):
                g = self.b('%s_thumb%d' % (s, m)); ax = unit(np.cross(self.R0[g].apply([0, 1, 0]), palm))
                v = ax * max(0, cv[1] - 25) * .45
                if k.get('bun_' + s, 0) > 0:
                    bun = float(k['bun_' + s]); m0 = np.array(BUN[:3]) * ([1, 1, 1] if s == 'r' else [1, -1, -1]); v = v * (1 - bun) + (m0 if m == 0 else ax * BUN[2 + m]) * bun
                if pinch > 0: v = v * (1 - pinch) + (np.array(PINCH[3:6]) if m == 0 else ax * PINCH[5 + m]) * pinch
                q[g] = self.q0[g] * Ro.from_rotvec(self.R0[g].inv().apply(np.radians(v)))
        for s in ('left', 'right'):
            g = self.b(s + 'uplid'); q[g] = self.q0[g] * Ro.from_rotvec([np.radians(30 * k['lids']), 0, 0])
            for n, w in (('inbrow', 1), ('midbrow', .6)): g = self.b(s + n); p[g] = p[g] + [(-.002 if s == 'left' else .002) * k['frown'] * w, -.006 * k['frown'] * w, 0]
        for s, x in (('left', 1), ('right', -1)):
            w = k.get('smile', 0); g = self.b(s + 'mouth'); p[g] = p[g] + [x * .004 * w, .0065 * w, -.002 * abs(w)]
            g = self.b(s + 'cheek'); p[g] = p[g] + [0, .003 * max(w, 0), .002 * max(w, 0)]
        g = self.b('leftuplid'); q[g] = self.q0[g] * Ro.from_rotvec([np.radians(30 * max(k['lids'], k.get('wink', 0))), 0, 0])
        g = self.b('jaw'); q[g] = self.q0[g] * Ro.from_rotvec([np.radians(22 * k['jaw']), 0, 0])
        return np.array([x.as_quat() for x in q]), p

    def hand_axes(self, s):
        x = 1 if s == 'l' else -1
        return unit([x * .71, -.70, .06]), unit([-x * .70, -.71, 0])

    def hand_rot(self, s, fingers, palm):
        f0, p0 = self.hand_axes(s); return frame(fingers, palm) * frame(f0, p0).inv()

    def write(self, name, Q, T):
        n = len(Q); F = np.float32; curves = {}
        for f in range(1, n): Q[f][np.sum(Q[f] * Q[f - 1], 1) < 0] *= -1
        q0 = np.array(self.r.rot)
        for i in range(len(self.r.names)):
            low = self.r.names[i].lower()
            if not low.startswith('b__') or not low.endswith('__') or 'nobind' in low or 'compress' in low: continue
            rot, pos = Q[:, i].astype(F), np.c_[T[:, i], np.zeros(n)].astype(F)
            still = lambda v, e: np.abs(v - v[0]).max() < e
            if i and still(rot, 1e-5) and still(pos, 1e-5) and abs(abs(np.dot(rot[0], q0[i])) - 1) < 1e-5: continue
            curves[self.r.hashes[i], 1] = self.cm.Curve(1, np.array([0]), pos[:1]) if still(pos, 1e-5) else pos
            curves[self.r.hashes[i], 2] = self.cm.Curve(2, np.array([0]), rot[:1]) if still(rot, 1e-5) else rot
        names = name.encode() + b'\0' + name.encode() + b'\0'
        block = self.cm.MAGIC + struct.pack('<IIfHH6I', 2, 0, 1 / FPS, n, 0, 0, 0, 48, 48 + len(names), 48, 49 + len(name)) + names
        out = bytearray(56) + block; out += b'~' * (-len(out) % 4); ik = len(out); out += struct.pack('<I', 0); actor = len(out); out += b'x\0~~'
        events = len(out); out += events_block(name); tail = len(out); out += struct.pack('<4f', 0, 0, 0, 1)
        struct.pack_into('<10I', out, 0, self.pkg.CLIP, 0, len(block), 44, ik - 16, actor - 20, events - 24, 0, 1, tail - 36)
        raw = self.cw.write(bytes(out), curves, [[] for _ in range(5)])
        table, added = self.ikfix.fix(self.r, self.cm.read(raw), table=None)
        return self.cw.write(raw, added, table)


def keys(times, **tracks):
    """Poses cles -> fonctions du temps, sans depassement."""
    out = {}
    for n, v in tracks.items():
        pts = sorted(v.items()); t = [a for a, _ in pts]; y = np.array([np.atleast_1d(b) for _, b in pts], float)
        if len(t) == 1: out[n] = (lambda c: lambda x: c)(y[0]); continue
        f = PchipInterpolator(t, y); out[n] = (lambda f, a, b: lambda x: f(np.clip(x, a, b)))(f, t[0], t[-1])
    return out


# La pince, calculee par pince.py : angles (index 1 a 3, base du pouce, pouce 2 et 3), puis l'axe du stylo et le point pince (cm, repere f p c de la paume).
PINCH = (42.1, 39.9, 21.9, 19.7, 10.0, -.8, 17.9, 14.8)
AXIS, GRIP = np.array([.418, .901, -.115]), np.array([9.25, 8.07, 4.89])
BUN = (-7.6, 16.7, -27.6, 3.2, 26.3)                                     # le pouce par-dessus un sandwich (pain.py)
# Le bout utile de chaque objet de la main droite : une cle 'f', 'u' ou 'b' place ce bout, pas le poignet.
TIPS = {'pen': GRIP + AXIS * 3.6, 'spoon': GRIP + AXIS * 4.2, 'brush': np.array([7.0, 3.6, 18.0])}


def palm_frame(g, s):
    f, p = map(np.array, g.hand_axes(s)); return np.array([f, p, np.cross(f, p) * (-1 if s == 'l' else 1)]).T


# --- Crier dans un oreiller ------------------------------------------------------------------------------------------
LONG = 6.0
START, STOP = 1.75, 4.05                                                   # le cri
PILLOW = np.array([.24, .165, .065])                                      # demi-largeur, demi-hauteur, demi-epaisseur
K = keys(None,
    root={0: [0, 0, 0], .9: [0, 0, -.005], 1.35: [0, .004, -.035], 1.75: [0, -.045, -.02], 2.6: [0, -.075, -.03], 4.05: [0, -.10, -.035], 4.5: [0, -.06, -.02], 5.4: [0, 0, 0], 6: [0, 0, 0]},
    hips={0: [0, 0, 0], 1.35: [-3, 0, 0], 1.75: [10, 0, 0], 4.05: [17, 0, 0], 4.6: [9, 0, 0], 5.4: [0, 0, 0]},
    spine0={0: [1, 0, 0], .7: [3, 0, 0], 1.35: [-5, 0, 0], 1.75: [5, 0, 0], 4.05: [9, 0, 0], 4.6: [6, 0, 0], 5.4: [0, 0, 0]},
    spine1={0: [1, 0, 0], .7: [4, 0, 0], 1.35: [-6, 0, 0], 1.75: [6, 0, 0], 4.05: [9, 0, 0], 4.6: [7, 0, 0], 5.4: [0, 0, 0]},
    spine2={0: [1, 0, 0], .7: [4, 0, 0], 1.35: [-6, 0, 0], 1.75: [5, 0, 0], 4.05: [7, 0, 0], 4.6: [6, 0, 0], 5.4: [-1, 0, 0]},
    neck={0: [4, 0, 0], .7: [9, 0, 0], 1.35: [-9, 0, 0], 1.75: [7, 0, 0], 4.05: [9, 0, 0], 4.6: [8, 0, 0], 5.3: [-5, 0, 0], 5.9: [2, 0, 0]},
    head={0: [8, 0, 0], .7: [15, 0, 0], 1.35: [-12, 0, 0], 1.75: [8, 0, 0], 4.05: [8, 0, 0], 4.6: [10, 0, 0], 5.3: [-8, 0, 0], 5.9: [3, 0, 0]},
    shrug={0: 0, .7: -3, 1.35: 9, 1.75: 7, 4.05: 10, 4.6: -3, 5.1: 4, 5.7: -2},
    face={0: 0, 1.2: 0, 1.68: 1, 4.5: 1, 5.25: 0},                         # 0 : contre la poitrine ; 1 : sur le visage
    press={0: 0, 1.7: 0, 1.85: 1, 4.05: 1, 4.5: .3, 5: 0},
    elbow={0: [.75, -1, -.25], 1.2: [.75, -1, -.25], 1.75: [1.1, -.62, -.1], 4.05: [1.1, -.55, -.1], 5.3: [.75, -1, -.25]},
    lids={0: .15, .7: .5, 1.2: .1, 1.5: 1, 4.6: 1, 5.2: .15, 5.5: .1, 5.6: 1, 5.72: .1}, frown={0: .6, 1.5: 1, 4.3: 1, 5.3: -.3},
    jaw={0: 0, .9: .1, 1.35: .6, 1.75: 1, 4.05: 1, 4.4: .2, 5.1: .35, 5.6: .05})


def cri(t):
    k = {n: f(t) for n, f in K.items()}
    for n in ('shrug', 'face', 'press', 'lids', 'frown', 'jaw'): k[n] = float(k[n][0])
    on = np.clip((t - START) / .15, 0, 1) * np.clip((STOP - t) / .25, 0, 1)
    shake = lambda hz, ph=0: np.sin(2 * np.pi * hz * t + ph) * on
    swell = .7 + .5 * np.clip((t - START) / 2, 0, 1)
    k['spine2'] = k['spine2'] + np.array([.7 * shake(7.3), .9 * shake(1.9), 1.0 * shake(6.1, 1)]) * swell
    k['head'] = k['head'] + np.array([1.3 * shake(7.3, .6), 4 * shake(1.9, .5), .9 * shake(6.7, 2)]) * swell
    k['hips'] = k['hips'] + np.array([0, 2.2 * shake(1.9, -.4), 0])
    k['shrug'] += 1.6 * shake(7.3, .3) * swell
    # un coup de talon rageur, deux fois
    for a, s in ((2.25, 'r'), (3.15, 'r')):
        k['foot_' + s] = k.get('foot_' + s, 0) + np.array([0, .085, .01]) * np.exp(-((t - a) / .085) ** 2)
        k['heel_' + s] = k.get('heel_' + s, 0) + 14 * np.exp(-((t - a + .03) / .09) ** 2)
    k['foot_l'], k['heel_l'] = np.zeros(3), 0
    k['stance'], k['curl'] = .025, 24
    k['root'] = k['root'] + [0, -.014, 0]                                  # genoux souples

    def pillow(R, P, g):
        h, c = g.b('head'), g.b('spine2')
        turn = lambda m: R[m] * g.R0[m].inv()
        chest = P[c] + turn(c).apply(np.array([0, -.10, .215]) * BODY); cw = turn(c) * E(10)
        front = P[h] + turn(h).apply([0, .035, .178 - .016 * (1 - HANDS) * 4 - .022 * k['press']]); fw = turn(h)
        e = k['face']; way = np.array([0, 0, .07 * np.sin(np.pi * e)])
        from scipy.spatial.transform import Slerp
        return Slerp([0, 1], Ro.concatenate([cw, fw]))(e), chest * (1 - e) + front * e + way
    k['pillow'] = pillow
    k['root'] = k['root'] * LEGS

    def hand(s, R, P, g):
        W, C = pillow(R, P, g); x = 1 if s == 'l' else -1
        fingers, palm = unit([-x * .62, .78, -.05]), unit([-x * .22, -.08, -.97])
        H = W * g.hand_rot(s, fingers, palm)
        return C + W.apply(np.array([x * .155, -.085, PILLOW[2] + .018 - .012 * k['press']]) * HANDS), H
    k['hand'] = hand
    return k


def build(g, pose, length, tip=None, clamp=True):
    """Calcule chaque image, puis rend les poignets naturels (articule.py) : d'abord la main gauche, car la droite la suit parfois."""
    import articule
    Q, T, done = [], [], {}; g.short = 0; g.cut = {}; g.size = BODY; N = int(round(length * FPS)) + 1

    def at(f):
        k = pose(f / FPS); first = k['hand']
        k['hand'] = lambda s, R, P, rig: done[s][1][f] if s in done else first(s, R, P, rig)
        for s in done: k['turn_' + s] = done[s][0][f]
        return k
    for s in 'lr':
        def arm_of():
            rec = []
            for f in range(N): k = at(f); k['note'] = {}; g.solve(k); rec.append(k['note'][s])
            return articule.Arm(g, s, rec)
        arm = arm_of(); pivot = palm_frame(g, s) @ (TIPS[tip] if s == 'r' and tip in TIPS else np.array([9., 2., 0])) / 100 * HANDS
        res = arm.natural(pivot, clamp)
        for _ in range(4):                                                 # un tour complet du poignet entre deux poses : on passe par l'autre cote
            if not clamp or arm.cut.max() < 45: break
            t = arm.cut.argmax() / FPS; better = None
            for x in [x for x in pose.starts[s] if x <= t][:-4:-1]:
                pose.longway ^= {(s, x)}; new = arm_of(); r2 = new.natural(pivot); pose.longway ^= {(s, x)}
                if new.cut.max() < (better[1].cut.max() if better else arm.cut.max() - 5): better = (s, x), new, r2
                if better and better[1].cut.max() < 30: break
            if not better: break
            pose.longway ^= {better[0]}; arm, res = better[1:]
        turn, t, h = res; done[s] = turn, [(t[f], h[f]) for f in range(N)]; g.cut[s] = (getattr(arm, 'cut', np.zeros(N)), np.degrees(turn))
    g.short = 0
    for f in range(N):
        q, p = g.solve(at(f)); Q.append(q); T.append(p)
    return np.array(Q), np.array(T)


# --- Les autres gestes (choregraphies.py) -----------------------------------------------------------------------------
def choreography(c):
    import choregraphies as ch
    L = c['length']; flat = dict(root=(0, 0, 0), hips=(0, 0, 0), spine=(0, 0, 0), head=(0, 0, 0), fl=(0, 0, 0), fr=(0, 0, 0), tl=0, tr=0, shrug=0, lids=.1, frown=0, jaw=0, smile=0, wink=0, polel=(0, 0, 0), poler=(0, 0, 0))
    F = keys(None, **{n: c['body'].get(n, {0: v}) for n, v in flat.items()})
    bad = set(c['body']) - set(flat)
    if bad: raise KeyError(bad)
    ease = lambda x: x * x * x * (x * (6 * x - 15) + 10)
    from scipy.spatial.transform import Slerp
    hands = {}
    for s in 'lr':
        h = list(c[s])
        if not h or h[0][0] > 0: h.insert(0, (0,) + ch.SIDE)
        if h[-1][0] < L: h.append((max(L - .05, h[-1][0] + .3),) + ch.SIDE)
        hands[s] = h
    steps = {}
    for n, t, v in c.get('step', ()): steps.setdefault(n, {0: (0, 0, 0)})[t] = v
    PLACE = {'p': (0, 1.02, 0), 'c': (0, 1.30, 0), 'h': (0, 1.56, 0), 'w': (0, 0, 0)}; fast = {}
    energy = c.get('energy', 1); energy = energy if isinstance(energy, list) else [(0, energy)]
    for s in 'lr':                                                         # un bras attend, puis part vite : vitesses de pointe proches de celles des animations du jeu
        for i, (a, b) in enumerate(zip(hands[s], hands[s][1:])):
            e = [v for t, v in energy if t <= b[0] + 1e-9][-1]
            if not e or a[1] not in PLACE or b[1] not in PLACE: continue
            d = np.linalg.norm(np.array(PLACE[b[1]]) - PLACE[a[1]] + np.array([b[2] - a[2], b[3] - a[3], b[4] - a[4]]) * .01)
            last = i == len(hands[s]) - 2
            if d > .12: fast[s, a[0], b[0]] = max(.3, 1.875 * d / min(2.5, (.45 + 2.6 * d) * (min(e, 1) if last else e))), last
    for (s, a, b), v in list(fast.items()):                                # deux mains qui bougent ensemble restent ensemble
        o = fast.get(('r' if s == 'l' else 'l', a, b))
        if o: fast[s, a, b] = max(v[0], o[0]), v[1] and o[1]
        elif any(h[0] == a and k[0] == b for h, k in zip(hands['r' if s == 'l' else 'l'], hands['r' if s == 'l' else 'l'][1:])) and c['prop']: del fast[s, a, b]   # un objet tenu a deux mains
    S = {}
    for n, v in steps.items():                                             # deplacement bref vers chaque point, puis pause
        d = {}; last = (0, 0, 0)
        for t in sorted(v): d[max(0, t - .12)] = last; d[t] = v[t]; last = v[t]
        S[n] = keys(None, x=d)['x']

    def wave(n, t, size):
        out = np.zeros(size)
        for m, a, b, hz, amp, ph in c['wave']:
            if m == n and a <= t <= b:
                e = min(.3, (b - a) / 4); out = out + np.atleast_1d(amp) * np.sin(2 * np.pi * hz * (t - a) + ph) * ease(min(1, (t - a) / e, (b - t) / e))
        return out

    def page():
        import objets
        keep = objets.HAND[0]; objets.HAND[0] = -1                         # la page tenue dans la main gauche : centre, droite, haut, face
        o, r, up = objets.lying(9, .30, 15, 20, lift=3.1) if c['prop'] == 'book' else objets.lying(9, .17, 14, 20, lift=1.9); n = objets.cross(r, up); objets.HAND[0] = keep
        return o + n * (.43 if c['prop'] == 'book' else .1), r, up, n

    def way(ra, rb, w, key):
        v = (ra.inv() * rb).as_rotvec(); n = np.linalg.norm(v); other = key in LONGWAY   # other : par l'autre cote, quand le poignet ferait un tour impossible
        u = SENSE.setdefault(key, v / max(n, 1e-9))
        if n > 1.6 and v @ u < 0: v = v * (1 - 2 * np.pi / n); n = np.linalg.norm(v)      # poses presque opposees : le plus court chemin change de sens en route, et la main sauterait
        return ra * Ro.from_rotvec(v * w * ((1 - 2 * np.pi / n) if other and n > 1.2 else 1))
    LONGWAY, SENSE = set(), {}

    def pose(t):
        g = lambda n, d=0: F[n](max(0, t - d)) + wave(n, t, len(F[n](0)))
        k = {n: float(g(n)[0]) for n in ('shrug', 'lids', 'frown', 'jaw', 'smile', 'wink')}
        for n in ('lids', 'jaw', 'wink'): k[n] = float(np.clip(k[n], 0, 1))
        if 'wink' not in c['body'] and (t + c['length']) % 3.1 < .13: k['lids'] = 1   # clignement
        k['shrug'] += .8 * np.sin(2 * np.pi * .28 * t)                       # respiration
        k['root'] = g('root') * .01 * LEGS + [0, -.012 * (.4 if KID else 1), 0]; k['hips'] = g('hips')
        sp = g('spine', .03) + [.5 * np.sin(2 * np.pi * .28 * t), 0, 0]; hd = g('head', .07)
        for n in ('spine0', 'spine1', 'spine2'): k[n] = sp / 3
        k['neck'], k['head'] = hd * .4, hd * .6
        for s, x in (('l', 1), ('r', -1)):
            k['foot_' + s] = np.maximum(g('f' + s) * np.array([.01 * x, .01, .01]) * LEGS, [-1, 0, -1]); heel = float(g('t' + s)[0]); k['heel_' + s] = heel
            k['foot_' + s] = k['foot_' + s] + [0, .11 * (.8 if KID else 1) * (1 - np.cos(np.radians(heel))) + .115 * (.8 if KID else 1) * np.sin(np.radians(max(heel, 0))) * .9 - 0, 0] if heel > 0 else k['foot_' + s]
        k['stance'], k['curl'] = .025, 20

        def key(s, h, R, P, rig):
            x = 1 if s == 'l' else -1; at, dx, dy, dz, o = h[1:6]
            m = {'p': rig.b('spine0'), 'c': rig.b('spine2'), 'h': rig.b('head')}.get(at)
            W, O0 = (R[m] * rig.R0[m].inv(), P[m]) if m is not None else (Ro.identity(), np.zeros(3))
            if at in 'fub':                                                # f : sur la page ; u : dans le pot ; b : devant la bouche
                B = R[rig.b('spine2')] * rig.R0[rig.b('spine2')].inv()
                if at == 'b': B = R[rig.b('head')] * rig.R0[rig.b('head')].inv()
                f, p = ch.O[o]; H = B * rig.hand_rot(s, np.array(f) * [x, 1, 1], np.array(p, float) * [x, 1, 1])
                if at == 'b': A = (P[rig.b('uplip')] + P[rig.b('lolip')]) / 2 + B.apply(np.array([x * dx, dy, dz]) * .01 * (1 if c['tip'] else HANDS))
                else:
                    Lp, Lr = k['hand']('l', R, P, rig); o_, r_, u_, n_ = page() if at == 'f' else (np.array([7.2, 9.9, 0]), np.array([1., 0, 0]), np.array([0, 0, 1.]), np.array([0, 1., 0]))
                    A = Lp + Lr.apply(palm_frame(rig, 'l') @ (o_ + r_ * dx + u_ * dy + n_ * dz) / 100 * HANDS)
                return A - H.apply(palm_frame(rig, s) @ TIPS.get(c['tip'], np.zeros(3)) / 100 * HANDS), H
            f, p = ch.O[o]; f = np.array(f) * [x, 1, 1]; p = np.array(p, float) * [x, 1, 1]
            off = np.array([x * dx, dy, dz]) * .01
            if KID:                                                        # ce que touche la paume, a 9 cm du poignet, puis la main plus courte
                u = unit(f) * .09; q = off + u; d = np.linalg.norm(q)
                q = q * (min(d, .17 + max(0, d - .17) * .4) / max(d, 1e-6)) if at == 'h' else q * BODY; off = q - u * HANDS
            return O0 + W.apply(off), W * rig.hand_rot(s, f, p)

        def span(s):
            h = hands[s]; n = max(i for i in range(len(h)) if h[i][0] <= t + 1e-9); a = h[n]; b = h[min(n + 1, len(h) - 1)]
            D = max(b[0] - a[0], 1e-6); M, last = fast.get((s, a[0], b[0]), (D, 0))
            if M >= D: return a, b, ease(np.clip((t - a[0]) / D, 0, 1))
            return a, b, ease(np.clip((t - (a[0] if last else b[0] - M)) / M, 0, 1) ** .85)   # arriver a l'heure (sons, objets) ; au retour, partir a l'heure
        for s in 'lr':
            a, b, w = span(s); two = lambda v: np.array((tuple(v) + (0, 0))[:4] if isinstance(v, tuple) else (v, v, 0, 0), float)
            v = two(a[6]) * (1 - w) + two(b[6]) * w; k['curl_' + s], k['pinch_' + s], k['bun_' + s] = v[:2], v[2], v[3]

        def hand(s, R, P, rig):
            a, b, w = span(s); pa, ra = key(s, a, R, P, rig); pb, rb = key(s, b, R, P, rig)
            x = 1 if s == 'l' else -1; extra = wave('h' + s, t, 3) + (S['h' + s](t) if 'h' + s in S else 0)
            S0 = P[rig.b(s + '_upperarm')]; da, db = pa - S0, pb - S0; D = db - da   # passer autour de l'epaule, pas au travers
            near = 1 / BODY * np.linalg.norm(da + D * np.clip(-np.dot(da, D) / max(np.dot(D, D), 1e-9), 0, 1)); turn = np.clip((.27 - near) / .07, 0, 1)
            at = pa * (1 - w) + pb * w
            if turn > 0 and np.linalg.norm(D) > .15 * BODY:
                B = R[rig.b('spine2')] * rig.R0[rig.b('spine2')].inv(); la, lb = np.linalg.norm(da), np.linalg.norm(db)
                m = unit(unit(da) + unit(db) + .9 * B.apply([x * .75, 0, .65])); d = unit(unit(da) * (1 - w) ** 2 + 2 * w * (1 - w) * m + unit(db) * w * w)
                at = at * (1 - turn) + turn * (S0 + d * (la * (1 - w) + lb * w))
            if s == 'r' and a[1] == b[1] == 'f':                           # l'ecriture suit la page : droite, haut, face
                _, r_, u_, n_ = page(); return at + k['hand']('l', R, P, rig)[1].apply(palm_frame(rig, 'l') @ (r_ * extra[0] + u_ * extra[1] + n_ * extra[2]) / 100 * HANDS), way(ra, rb, w, (s, a[0]))
            return at + extra * np.array([x * .01, .01, .01]) * BODY, way(ra, rb, w, (s, a[0]))
        for s in 'lr': k['pole_' + s] = F['pole' + s](t)
        k['hand'] = hand; k['elbow'] = (.6, -.8, -.35); k['swing'] = 1
        return k
    pose.longway, pose.starts = LONGWAY, {s: [h[0] for h in hands[s]] for s in 'lr'}
    return pose


def every():
    import choregraphies as ch
    return {1: dict(name='Crier dans un oreiller', length=LONG, prop='pillow', pose=cri), **{n: dict(c, pose=choreography(c)) for n, c in ch.C.items()}}


NAME = ('c' if KID else 'a') + '_EmotionsTS3_Alone%d_x'


def clip_of(a):
    g, n, c, out, mains = a; Q, T = build(g, c['pose'], c['length'], c.get('tip'), n > 1)
    push = 0
    if n > 1 and mains:                                                    # les mains ne traversent pas le tronc
        sys.path.insert(0, mains); import mains as M; from mains import Hands; from rotation import Rot
        if KID and M.HEIGHTS[0] > .9: M.HEIGHTS, M.SIDE, M.FRONT, M.BACK = [tuple(v * k for v in t) for t, k in ((M.HEIGHTS, .67), (M.SIDE, .76), (M.FRONT, .78))] + [M.BACK * .76]
        g2 = Hands(g.r, [Rot(x.as_quat()) for x in g.R0], g.P0); push = g2.clear(Q, T)
    name = NAME % n
    with open(os.path.join(out, name + '.clip'), 'wb') as f: f.write(g.write(name, Q, T))
    return '%2d %-44s %.1f s  bras court %.1f cm  mains ecartees %.1f cm  %s' % (n, c['name'], c['length'], g.short * 100, push * 100, '  '.join('%s main %d deg a %.1f s, coude %d..%d' % (s, c_.max(), c_.argmax() / FPS, e.min(), e.max()) for s, (c_, e) in g.cut.items()))


def one(n):
    g = Rig(os.path.abspath(sys.argv[1]), sys.argv[2]); return clip_of((g, n, every()[n], sys.argv[3], sys.argv[4] if sys.argv[4] != '-' else ''))


if __name__ == '__main__':
    from multiprocessing import Pool
    os.makedirs(sys.argv[3], exist_ok=True); ids = [n for n in [int(x) for x in sys.argv[5:]] or sorted(every()) if not (KID and 29 <= n <= 36)]   # 29 a 36 : reserves aux adultes, jamais pour un enfant
    with Pool(4) as p:
        for l in p.imap(one, ids): print(l, flush=True)
