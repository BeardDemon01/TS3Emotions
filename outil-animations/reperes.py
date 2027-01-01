"""Accroche les mains aux reperes du corps des Sims 3 (ventre, torse, cuisses) quand elles en sont proches.

Chaque vetement du jeu dit ou sont ces reperes, pour chaque corpulence : le jeu avance donc lui-meme les mains devant un Sim
rond ou un gros manteau. Loin du corps, les mains suivent l'animation telle quelle (repere b__ROOT__).
"""
import numpy as np
from engine import clip as cm, ik, pkg
# Place des reperes de gauche, au repos, pour un habit et une corpulence ordinaires (m) : milieu des vetements du jeu.
USUAL = {
    'ThighTarget': ((.182, 1.008, 0), (.189, 1.010, 0)), 'BellyTarget': ((.047, 1.125, .132), (.039, 1.125, .109)),
    'frontBellyTarget': ((.135, 1.133, .087), (.121, 1.133, .078)), 'frontTorsoTarget': ((.061, 1.288, .131), (.052, 1.288, .110)),
    'sideFrontTorsoTarget': ((.146, 1.294, .058), (.121, 1.294, .048)), 'chestTarget': ((.083, 1.488, .096), (.056, 1.488, .065)),
    'breastTarget': ((.081, 1.396, .124), (.081, 1.396, .126)),
}                                                       # hommes et animations pour tous, puis animations reservees aux femmes
NEAR, FAR = .09, .18                                    # m : la main suit entierement le corps, puis plus du tout
MOST = 9                                                # reperes par main, en plus de b__ROOT__


class Slots:
    def __init__(self, rig, rest_R, rest_P, hands):
        names = {n.lower(): i for i, n in enumerate(rig.names)}
        self.rig, self.hands, self.root = rig, hands, names['b__root__']
        self.places = []                                # (os, parent, place par rapport au parent : hommes, femmes)
        for name, both in USUAL.items():
            for side, x in (('L', 1), ('R', -1)):
                i = names.get(('b__%s_%s_slot' % (side, name)).lower())
                if i is None: continue
                j = rig.parents[i]
                self.places.append((i, j, [np.array(rest_R[j].inv().apply(np.array(p) * (x, 1, 1) - rest_P[j])) for p in both]))

    def weights(self, world, s, sex):
        """Poids de chaque repere, image par image ; le reste va a b__ROOT__."""
        out = np.zeros((len(world), len(self.places)))
        for f, (R, P) in enumerate(world):
            spots = np.array([P[self.hands.arms[s][2]]] + [x for a, b in self.hands.points[s] for x in (P[a], P[b])])
            far = np.array([np.linalg.norm(spots - (P[j] + R[j].apply(p[sex])), axis=1).min() for _, j, p in self.places])
            share = np.maximum(0, 1 - far / FAR) ** 2
            if not share.any(): continue
            t = np.clip((FAR - far.min()) / (FAR - NEAR), 0, 1)
            out[f] = share / share.sum() * t * t * (3 - 2 * t)
        pad = np.pad(out, ((2, 2), (0, 0)), 'edge')
        out = sum(pad[k:k + len(out)] for k in range(5)) / 5
        keep = np.argsort(-out.sum(0))[:MOST]; rest = np.ones(out.shape[1], bool); rest[keep] = False
        out[:, rest] = 0
        out[:, out.max(0) < .02] = 0
        return out

    def attach(self, world, table, curves, female=False):
        """Ajoute les cibles des deux mains a `table` et a `curves`. `world` : (rotations, positions) des os par image."""
        rig, sex = self.rig, int(female)
        add = lambda i, kind, v: curves.__setitem__((pkg.fnv32(rig.names[i].lower()), kind), np.array(v, np.float32))
        for k, s in enumerate('lr'):
            chain = rig.chains[k]; w = self.weights(world, s, sex); used = [n for n in range(w.shape[1]) if w[:, n].any()]
            turn, pos, rot, last = [], [], [], None
            for f, (R, P) in enumerate(world):
                q = (0., 0., 0., 0.); at = np.zeros(3)
                for n in used:
                    _, j, p = self.places[n]
                    if w[f, n] > 0: q = ik._blend(q, R[j].q, w[f, n]); at += w[f, n] * (P[j] + R[j].apply(p[sex]))
                # b__ROOT__ prend la rotation des autres reperes : la main va alors tout droit de l'un a l'autre.
                if any(q): last = type(R[0])(q)
                base = last or R[self.root]
                at += (1 - w[f].sum()) * P[self.root]
                mixed = type(R[0])(base.q); hand = chain.bones[-1]
                turn.append((R[self.root].inv() * base).q)
                pos.append([*mixed.inv().apply(P[hand] - at), 0]); rot.append((mixed.inv() * R[hand]).q)
            for v in (turn, rot):                       # pas de changement de signe d'une image a l'autre
                for f in range(1, len(v)):
                    if np.dot(v[f], v[f - 1]) < 0: v[f] = tuple(-x for x in v[f])
            add(chain.slot_offset, cm.POSITION, pos); add(chain.slot_offset, cm.ORIENTATION, rot)
            add(chain.info[0], cm.ORIENTATION, turn)
            add(chain.info[0], cm.POSITION, np.c_[np.zeros((len(w), 2)), 1 - w.sum(1), np.zeros(len(w))])
            table[k] = [(0, 'x', 'b__ROOT__')]
            for m, n in enumerate(used, 1):
                add(chain.info[m], cm.ORIENTATION, [(0, 0, 0, 1)] * len(w))
                add(chain.info[m], cm.POSITION, np.c_[np.zeros((len(w), 2)), w[:, n], np.zeros(len(w))])
                table[k].append((m, 'x', rig.names[self.places[n][0]]))
