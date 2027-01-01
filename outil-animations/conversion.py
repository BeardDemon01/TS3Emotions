"""Convertit une animation de Sim adulte des Sims 4 en animation des Sims 3.

Les deux squelettes ont les memes articulations aux memes endroits ; seuls les axes des os, les os de torsion et les noms du
visage changent. Chaque os des Sims 3 recoit donc la rotation que l'os des Sims 4 fait depuis sa pose de repos.
TS3Renderer (MIT, XSauroxPlayer) lit et ecrit les animations, et ajoute les reperes d'IK (pieds, bassin, mains) du jeu.
"""
import math, re, struct
import numpy as np
from engine import clip as cm, clipwrite, pkg, rig
from rotation import IDENTITY, Rot
import ikfix
from mains import Hands
from reperes import Slots
AURIG = pkg.fnv64('auRig')
FACE = ['Cheek', 'Squint', 'InBrow', 'MidBrow', 'OutBrow', 'UpLid', 'LoLid', 'UpLip', 'LoLip', 'Mouth']
# Les Sims 4 exagerent le visage : part du mouvement gardee, reglee par des essais en jeu. La bouche et la machoire restent entieres.
SOFTER = {'inbrow__': 0.35, 'midbrow__': 0.5, 'outbrow__': 0.5, 'cheek__': 0.35, 'squint__': 0.45}
UPPER_LID, LOWER_LID = math.radians(30), 0.35      # les Sims 3 ferment l'oeil a 30 degres et bougent peu la paupiere basse


def soft(bone): return next((v for x, v in SOFTER.items() if bone.endswith(x)), 1)


def events(sounds):
    """Bloc d'evenements des Sims 3 : chaque son a son nom, puis le meme dans un champ de 128 octets."""
    body = b''
    for i, (t, name) in enumerate(sorted(sounds)):
        raw = name.encode() + b'\0'
        body += struct.pack('<2HI3f2I', 3, 0xC1E4, i + 1, t, -1, -1, 3, len(name)) + raw + b'\0' * (-len(raw) % 4) + raw.ljust(128, b'\0')
    return b'=CE=' + struct.pack('<4I', 259, len(sounds), len(body), 4 if sounds else 0) + body


def pose(r, c, f):
    """Rotation et position de chaque os dans l'espace du Sim."""
    R, P = [], []
    for i, j in enumerate(r.parents):
        t = c.tracks.get(r.hashes[i], {})
        q = Rot(t[2].pair(f)[0] if 2 in t else r.rot[i])
        p = np.asarray(t[1].pair(f)[0][:3] if 1 in t else r.pos[i], float)
        R.append(q if j < 0 else R[j] * q); P.append(p if j < 0 else P[j] + R[j].apply(p))
    return R, np.array(P)


class Converter:
    def __init__(self, rig3, rig4):
        self.r3, self.r4 = rig.read(rig3), rig.read(rig4)
        self.i3, self.i4 = ({n.lower(): i for i, n in enumerate(r.names)} for r in (self.r3, self.r4))
        empty = cm.Clip('', '', '', 1 / 30, 1)
        self.R30, self.P30 = pose(self.r3, empty, 0)
        self.R40, self.P40 = pose(self.r4, empty, 0)
        self.hands = Hands(self.r3, self.R30, self.P30); self.slots = Slots(self.r3, self.R30, self.P30, self.hands)
        self.map = {i: self.i4[n] for n, i in self.i3.items() if n.endswith('__') and n in self.i4}
        for side, s in (('left', 'l'), ('right', 'r')):
            for f in FACE: self.map[self.i3['b__%s%s__' % (side, f.lower())]] = self.i4['b__%s_%s__' % (s, f.lower())]
        for s in 'lr':                                                           # os de torsion : voir frame
            for t in ('thightwist', 'shouldertwist'): self.map.pop(self.i3['b__%s_%s__' % (s, t)], None)
        self.face = {i for i in self.map if self.r3.names[i].lower() in ('b__jaw__', 'b__lolip__', 'b__uplip__')
                     or re.match(r'b__(Left|Right)', self.r3.names[i])}

    def twist(self, R, name, target):
        """Angle d'un os de torsion des Sims 4 depuis son repos, autour de l'axe (y) de l'os `target` des Sims 3."""
        i = self.i4[name]; j = self.r4.parents[i]
        turned = (self.R40[j].inv() * self.R40[i]).inv() * R[j].inv() * R[i]
        k = self.R30[self.i3[target]].inv() * self.R40[i]
        x = (k * turned * k.inv()).q
        return (2 * math.atan2(x[1], x[3]) + math.pi) % (2 * math.pi) - math.pi

    def frame(self, c, f):
        """Pose locale des Sims 3 (rotations, positions) pour l'image f du clip des Sims 4."""
        r3, n3 = self.r3, self.i3
        R4, P4 = pose(self.r4, c, f)
        head4, head3 = self.i4['b__head__'], n3['b__head__']
        since = lambda k: R4[k] * self.R40[k].inv()                              # rotation depuis le repos
        turn = since(head4)
        twist = {}
        for s in 'lr':
            thigh, shoulder = 'b__%s_thightwist__' % s, 'b__%s_shouldertwist__' % s
            t = self.twist(R4, thigh, thigh)
            twist[n3[thigh]], twist[n3['b__%s_thighuntwist__' % s]] = t, 2 * t   # constate dans les clips du jeu
            twist[n3[shoulder]] = self.twist(R4, shoulder, shoulder)
            twist[n3['b__%s_wrist__' % s]] = self.twist(R4, 'b__%s_forearmtwist__' % s, 'b__%s_wrist__' % s)
        skirt = {n3['b__%s_skirt__' % a]: since(self.i4['b__l_%s__' % b]).halfway(since(self.i4['b__r_%s__' % b]))
                 for a, b in (('upper', 'thigh'), ('lower', 'calf'))}
        R, P, q, p = [], [], [], []
        for i, j in enumerate(r3.parents):
            lp = np.asarray(r3.pos[i], float); low = r3.names[i].lower()
            if i in self.face:
                v = (turn.inv() * since(self.map[i])).rotvec()
                if not low.endswith('lid__'): k = soft(low)
                elif 'lolid' in low: k = LOWER_LID
                else: k = min(1, UPPER_LID / max(math.hypot(*v), 1e-9))
                w = turn * Rot.from_rotvec([x * k for x in v]) * self.R30[i]
            elif i in self.map: w = since(self.map[i]) * self.R30[i]
            elif i in skirt: w = skirt[i] * self.R30[i]
            else: w = (R[j] * Rot(r3.rot[i]) if j >= 0 else Rot(r3.rot[i])) * (Rot.from_rotvec([0, twist[i], 0]) if i in twist else IDENTITY)
            if r3.names[i] == 'b__ROOT_bind__': lp = np.array(R[j].inv().apply(P4[self.map[i]] - P[j]))
            elif i in self.face:
                k = self.map[i]                                                  # deplacement dans le repere de la tete
                move = (np.array(turn.inv().apply(P4[k] - P4[head4])) - (self.P40[k] - self.P40[head4])) * soft(low)
                lp = np.array(R[j].inv().apply(P[head3] + turn.apply(self.P30[i] - self.P30[head3] + move) - P[j]))
            R.append(w); P.append(lp if j < 0 else P[j] + R[j].apply(lp))
            q.append((w if j < 0 else R[j].inv() * w).q); p.append(lp)
        return np.array(q), np.array(p), P4

    @staticmethod
    def shell(name, source, frames, sounds):
        """Un clip vide, avec ses sons, que clipwrite remplit."""
        names = name.encode() + b'\0' + source.encode() + b'\0'
        block = cm.MAGIC + struct.pack('<IIfHH6I', 2, 0, 1 / 30, frames, 0, 0, 0, 48, 48 + len(names), 48, 49 + len(name)) + names
        out = bytearray(56) + block; out += b'~' * (-len(out) % 4)
        ik = len(out); out += struct.pack('<I', 0)
        actor = len(out); out += b'x\0~~'
        at = len(out); out += events(sounds)
        tail = len(out); out += struct.pack('<4f', 0, 0, 0, 1)
        struct.pack_into('<10I', out, 0, pkg.CLIP, 0, len(block), 44, ik - 16, actor - 20, at - 24, 0, 1, tail - 36)
        return bytes(out)

    def convert(self, data, source, name, sounds):
        """(clip des Sims 3, plus grand ecart en metres avec les articulations des Sims 4, bras ecartes du corps mis a part)."""
        c4 = cm.read(bytes(56) + data[data.index(cm.MAGIC):]); n = c4.frame_count; r3 = self.r3
        frames = [self.frame(c4, f) for f in range(n)]
        Q, T = (np.array([a[k] for a in frames]) for k in (0, 1))
        arms = self.hands.clear(Q, T, '_F_' in name)                                             # apres cela, les bras ne sont plus ceux des Sims 4
        for f in range(1, n): Q[f][np.sum(Q[f] * Q[f - 1], 1) < 0] *= -1         # pas de changement de signe
        curves, F = {}, np.float32
        keyed = set(self.map) | {i for x, i in self.i3.items() if re.search(r'^b__.*(twist|untwist|wrist|skirt)__$', x)} | {0}
        still = lambda v: np.abs(v - v[0]).max() < 1e-5
        for i in sorted(keyed):
            for kind, v in ((1, np.c_[T[:, i], np.zeros(n)].astype(F)), (2, Q[:, i].astype(F))):
                curves[r3.hashes[i], kind] = cm.Curve(kind, np.array([0]), v[:1]) if still(v) else v
        raw = clipwrite.write(self.shell(name, source, n, sounds), curves, [[] for _ in range(5)])
        table, added = ikfix.fix(r3, cm.read(raw), arms=False)
        self.slots.attach([self.hands.world(q, t) for q, t in zip(Q, T)], table, added, '_F_' in name)
        out = clipwrite.write(raw, added, table)
        back, worst = cm.read(out), 0
        body = [i for i in self.map if i not in self.face and not (arms and re.match(r'b__[LR]_(Clav|Shoul|Upper|Fore|Hand|Wrist|Thumb|Index|Mid|Ring|Pinky)', self.r3.names[i]))]
        for f in range(0, n, 5):
            P = pose(r3, back, f)[1]
            worst = max(worst, np.linalg.norm(P[body] - frames[f][2][[self.map[i] for i in body]], axis=1).max())
        return out, float(worst)
