#!/usr/bin/env python3
"""Les attitudes des emotions qui ont leur demarche (Walks, src/Moves.cs) : une attente debout chacune, et le haut du corps dans les escaliers.

  python3 attitudes.py <TS3Renderer> <reference-ts3.zip> <dossier de sortie> [noms]

Attentes : a_EmotionsTS3_Idle_<emotion>_x, corps entier, pieds poses.
Demarche triste a plat : a_EmotionsTS3_Walk_Sad_x, fait comme les escaliers.
Escaliers : a_EmotionsTS3_StairsUp_<allure>_x et StairsDown_<allure>_x, sans jambes, ni bassin, ni position : le jeu garde ses propres pas.
"""
import os, struct, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [here, os.path.join(here, '../../outil-animations')]
import gestes
LONG = 16.0                                                               # plus long qu'une volee de marches ; le mod l'arrete en haut
HIP = ('p', 19, 2, 2, 'hip', 30)
S = ('p', 22, -18, 3, 'side', 22); LOW = ('p', 20, -19, 8, 'side', 30); FIST = ('p', 22, -15, 5, 'side', 88)
side = lambda dx, dy, dz, c: ('p', dx, dy, dz, 'side', c)


def act(length, l=(), r=(), wave=(), **body):
    return dict(name='', length=length, tip=None, prop=None, l=list(l), r=list(r), wave=list(wave), body=body)


def hold(pos, a, b): return [(a,) + pos, (b,) + pos]


IDLE = dict(
    # Le dos rond, un long soupir, puis une main qui vient tenir l'autre bras.
    Sad=act(10, l=[(.8,) + LOW, (9.2,) + LOW], r=[(.8,) + LOW, (4.6,) + LOW] + hold(('c', -7, -19, 17, 'cross', 35), 5.4, 8.4) + [(9.2,) + LOW],
        wave=[('hr', 5.8, 8.2, .8, (0, 1.6, 0), 0)],
        spine={0: (4, 0, 0), 1: (20, 0, 0), 2.2: (21, 0, 0), 3: (13, 0, 0), 4: (24, 0, 0), 8.6: (22, 0, 2), 10: (4, 0, 0)}, head={0: (4, 0, 0), 1: (22, 0, 0), 2.2: (23, 0, 0), 3: (12, 0, 0), 4: (26, 3, 0), 5.6: (24, -10, 5), 8.2: (26, -12, 5), 10: (4, 0, 0)},
        shrug={0: 0, 1: -5, 2.2: -5, 3: 6, 4: -8, 8.6: -6, 10: 0}, lids={0: .15, 1: .45, 3: .7, 4: .5, 8.6: .45, 10: .15}, frown={0: -.2, 1: -.7, 8.6: -.7, 10: -.2}, smile={0: -.2, 1: -.8, 8.6: -.8, 10: -.2},
        jaw={0: 0, 2.5: 0, 3.1: .22, 4: .05, 4.5: 0}, root={0: (0, 0, 0), 1: (0, -1, 0), 5: (0, -1, 0), 6: (2.4, -1.4, 0), 8.6: (2.4, -1.4, 0), 10: (0, 0, 0)}),
    # Les mains qui se tordent, un regard en coin, puis un bras frotte.
    Guilty=act(10, l=hold(('p', 4, 2, 21, 'in', 35), .8, 5.0) + hold(LOW, 5.6, 9.2), r=hold(('p', 2, 0, 24, 'in', 35), .8, 5.0) + hold(('c', -7, -10, 18, 'cross', 35), 5.6, 8.3) + [(9.1,) + LOW],
        wave=[('hl', 1, 4.9, 1.3, (1.2, 1.5, 0), 0), ('hr', 1, 4.9, 1.3, (1.2, 1.5, 0), 3.14), ('hr', 5.9, 8.2, 1.3, (0, 2.6, 0), 0)],
        spine={0: (3, 0, 0), 1: (11, 0, 0), 5: (13, 0, 0), 6: (8, 0, 0), 8.4: (9, 0, 0), 10: (3, 0, 0)}, head={0: (4, 0, 0), 1: (19, 0, 0), 2.1: (14, -20, 3), 2.9: (14, -20, 3), 3.5: (20, 8, 0), 5: (21, 0, 0), 5.9: (17, 9, 0), 8.3: (19, 12, 0), 10: (4, 0, 0)},
        shrug={0: 0, 1: 5, 5: 7, 6: 3, 8.4: 4, 10: 0}, lids={0: .15, 1: .35, 2.1: .1, 2.9: .1, 3.5: .4, 8.4: .4, 10: .15}, frown={0: -.2, 1: -.9, 8.4: -.8, 10: -.2}, smile={0: 0, 1: -.6, 8.4: -.5, 10: 0},
        root={0: (0, 0, 0), 1.2: (-1.5, -.6, 0), 3.3: (1.5, -.6, 0), 5.5: (-2, -.8, 0), 8.5: (-2, -.8, 0), 10: (0, 0, 0)}),
    # Une main devant le visage, les epaules rentrees, la pointe du pied qui tourne au sol.
    Embarrassed=act(9, l=hold(('c', -3, -17, 22, 'cross', 30), .8, 3.0) + hold(('p', 5, 0, 20, 'in', 30), 3.7, 7.1) + [(7.9,) + LOW], r=hold(('h', 7, -3, 15, 'face', 18), .8, 3.0) + hold(('p', 3, -2, 23, 'in', 30), 3.7, 7.1) + [(7.9,) + LOW],
        wave=[('hips', 3.8, 7.2, .7, (0, 4, 0), 0)],
        spine={0: (2, 0, 0), .8: (10, 8, 0), 3: (10, 8, 0), 3.8: (6, -4, 0), 7: (7, -6, 0), 9: (2, 0, 0)}, head={0: (3, 0, 0), .8: (17, 14, 0), 3: (17, 14, 0), 3.8: (12, -14, 3), 5.2: (8, 12, 2), 7: (14, -12, 3), 9: (3, 0, 0)},
        shrug={0: 0, .8: 8, 3: 8, 3.8: 6, 7: 6, 9: 0}, lids={0: .15, .8: .9, 2.2: .9, 2.6: .2, 7: .3, 9: .15}, frown={0: 0, .8: -.8, 7: -.6, 9: 0}, smile={0: 0, .8: -.5, 3.8: .5, 7: .3, 9: 0},
        tr={0: 0, 3.6: 0, 4.1: 22, 7: 22, 7.6: 0}, root={0: (0, 0, 0), .9: (0, -1, 0), 3.4: (0, -1, 0), 4.1: (2.6, -1, 0), 7: (2.6, -1, 0), 7.8: (0, 0, 0)}),
    # Bien campe, les mains sur les hanches, un signe de tete pour lui-meme.
    Confident=act(9, l=hold(HIP, .7, 8.1), r=hold(HIP, .7, 4.3) + hold(('c', 12, -3, 29, 'outup', 15), 4.8, 5.7) + hold(HIP, 6.3, 8.1),
        spine={0: (0, 0, 0), .8: (-7, 0, 0), 2.8: (-7, 9, 0), 4.3: (-7, -6, 0), 5: (-4, 0, 0), 6.4: (-8, 0, 0), 8: (-7, 0, 0), 9: (0, 0, 0)}, head={0: (0, 0, 0), .8: (-5, 0, 0), 2.6: (-5, 20, 0), 4: (-5, -18, 0), 4.9: (1, 0, 5), 5.3: (7, 0, 5), 5.7: (-4, 0, 0), 6.9: (-7, 0, -4), 8: (-5, 0, 0), 9: (0, 0, 0)},
        shrug={0: 0, .8: -3, 8: -3, 9: 0}, smile={0: .2, .8: .7, 5: 1, 8: .8, 9: .2}, frown={0: 0, 1: -.2, 4.8: -.6, 6: 0}, lids={0: .1, 1: .15, 8: .15, 9: .1}, root={0: (0, 0, 0), 1: (2.4, 0, 0), 4.2: (2.4, 0, 0), 5: (-2.2, 0, 0), 8: (-2.2, 0, 0), 9: (0, 0, 0)}),
    # Il rajuste son col, bombe le torse, puis pose le poing sur le coeur.
    Proud=act(9, l=hold(('c', 7, 3, 18, 'self', 50), .7, 2.5) + hold(HIP, 3.2, 8.0), r=hold(('c', 7, 3, 18, 'self', 50), .7, 2.5) + [(3.3,) + S, (4.1,) + S] + hold(('c', 1, 1, 17, 'heart', 70), 4.9, 7.6),
        wave=[('hl', .9, 2.3, 2.1, (0, 1.6, 0), 0), ('hr', .9, 2.3, 2.1, (0, 1.6, 0), 0), ('hr', 5.2, 6.2, 2, (0, 0, 2), 0)],
        spine={0: (0, 0, 0), .8: (2, 0, 0), 2.4: (0, 0, 0), 3.4: (-11, 0, 0), 7.6: (-10, 0, 0), 9: (0, 0, 0)}, head={0: (0, 0, 0), .8: (8, 0, 0), 2.3: (6, 0, 0), 3.4: (-13, 0, 0), 5: (-11, 14, 0), 6.5: (-12, -12, 0), 7.7: (-9, 0, 0), 9: (0, 0, 0)},
        shrug={0: 0, .8: 3, 2.6: 5, 3.5: -4, 7.6: -3, 9: 0}, smile={0: .2, 2.4: .3, 3.4: .9, 7.8: .9, 9: .2}, lids={0: .1, 3.2: .2, 3.7: .8, 4.7: .8, 5.1: .2, 9: .1}, root={0: (0, 0, 0), 2.6: (0, 0, 0), 3.5: (0, .6, 1), 7.7: (0, .6, 1), 9: (0, 0, 0)}),
    # Les mains sur le coeur, les yeux fermes, une grande respiration.
    Fulfilled=act(10, l=hold(('c', 6, -5, 20, 'heart', 15), .9, 7.4) + [(8.4,) + S], r=hold(('c', 3, 0, 18, 'heart', 15), .9, 7.4) + [(8.4,) + S],
        wave=[('root', 2, 7.6, .28, (1.6, 0, 0), 0), ('spine', 2, 7.6, .28, (0, 0, 1.6), 0)],
        spine={0: (0, 0, 0), 1: (2, 0, 0), 2.8: (-7, 0, 0), 4.4: (2, 0, 0), 6: (-5, 0, 0), 7.6: (1, 0, 0), 10: (0, 0, 0)}, head={0: (0, 0, 0), 1: (4, 0, 0), 2.8: (-11, 0, 3), 4.4: (-2, 0, 7), 6: (-8, 0, 7), 7.6: (0, 0, 4), 8.6: (-3, 10, 0), 10: (0, 0, 0)},
        shrug={0: 0, 1: 0, 2.8: 6, 4.4: -4, 6: 4, 7.6: -3, 10: 0}, lids={0: .1, 1.2: .2, 1.8: 1, 7.3: 1, 7.8: .2, 10: .1}, smile={0: .2, 1.5: .6, 4.4: 1, 8.6: 1, 10: .2}, frown={0: 0, 2: -.4, 8: -.3, 10: 0}, jaw={0: 0, 3: 0, 3.5: .12, 4.4: 0}),
    # Les poings serres, le pied qui tape, puis le poing dans la paume.
    Angry=act(9, l=hold(FIST, .5, 3.9) + hold(('c', 6, -14, 27, 'cup', 20), 4.4, 6.8) + hold(FIST, 7.3, 8.1), r=hold(FIST, .5, 3.9) + [(4.4, 'c', 17, -5, 25, 'flat', 88), (4.62, 'c', 1, -11, 30, 'flat', 88), (5.3, 'c', 17, -5, 25, 'flat', 88), (5.52, 'c', 1, -11, 30, 'flat', 88), (6.8, 'c', 1, -11, 30, 'flat', 88)] + hold(FIST, 7.3, 8.1),
        wave=[('hl', .7, 3.8, 5.5, (.35, 0, .35), 0), ('hr', .7, 3.8, 5.5, (.35, 0, .35), 1), ('hr', 5.6, 6.7, 1.6, (1, 0, 0), 0)],
        spine={0: (2, 0, 0), .6: (9, 0, 0), 3.9: (10, 0, 0), 4.4: (5, -7, 0), 4.65: (11, 5, 0), 5.3: (6, -7, 0), 5.55: (12, 5, 0), 6.8: (11, 2, 0), 8.1: (7, 0, 0), 9: (2, 0, 0)}, head={0: (2, 0, 0), .6: (5, 0, 0), 1.4: (5, -14, 0), 1.9: (5, 14, 0), 2.4: (5, -12, 0), 2.9: (5, 8, 0), 3.5: (6, 0, 0), 5: (8, 0, 0), 6.9: (9, 0, 0), 8: (0, 10, 0), 9: (2, 0, 0)},
        shrug={0: 0, .6: 8, 6.8: 8, 7.6: 2, 9: 0}, frown={0: .5, .5: 1, 8.2: 1, 9: .5}, smile={0: -.3, .5: -.9, 8.2: -.8, 9: -.3}, lids={0: .15, .6: .3, 8.2: .3, 9: .15}, jaw={0: 0, 4.3: .05, 4.65: .2, 5: .05, 5.55: .2, 6.2: 0},
        fr={0: (0, 0, 0), 1: (0, 0, 0), 1.15: (0, 3, 0), 1.3: (0, 0, 0), 1.55: (0, 0, 0), 1.7: (0, 3, 0), 1.85: (0, 0, 0), 2.1: (0, 0, 0), 2.25: (0, 3, 0), 2.4: (0, 0, 0), 2.65: (0, 0, 0), 2.8: (0, 3, 0), 2.95: (0, 0, 0)}, root={0: (0, 0, 0), .8: (1.8, -1, 0), 3.2: (1.8, -1, 0), 4.2: (0, -1, 0), 8: (0, -.6, 0), 9: (0, 0, 0)}),
    # Les bras croises, le talon qui bat, des regards en coin.
    Jealous=act(10, l=hold(('c', -7, -8, 17, 'cross', 45), .8, 9.0), r=hold(('c', -6, -14, 21, 'cross', 45), .8, 9.0),
        spine={0: (0, 0, 0), .9: (-2, 0, 0), 2.4: (0, 12, 0), 4.4: (0, 12, 0), 5.1: (-2, 0, 0), 6.4: (-1, -7, 0), 9: (-2, 0, 0), 10: (0, 0, 0)}, head={0: (2, 0, 0), .9: (3, 0, 0), 1.6: (4, 30, 0), 2.6: (7, 34, 0), 4.2: (7, 34, 0), 4.9: (2, -8, 0), 6: (3, -24, -5), 7.2: (-6, -24, -5), 8.2: (4, 22, 0), 9: (4, 20, 0), 10: (2, 0, 0)},
        shrug={0: 0, .9: 4, 6.4: 4, 7: 8, 7.5: 1, 9: 3, 10: 0}, frown={0: .3, .9: .9, 9: .9, 10: .3}, smile={0: -.2, .9: -.7, 9: -.7, 10: -.2}, lids={0: .15, 1.6: .45, 4.3: .45, 4.9: .2, 7: .7, 7.6: .3, 9: .4, 10: .15}, jaw={0: 0, 6.6: 0, 7.1: .18, 7.6: 0},
        tr={0: 0, 1.9: 0, 2.05: 11, 2.2: 0, 2.5: 0, 2.65: 11, 2.8: 0, 3.1: 0, 3.25: 11, 3.4: 0, 3.7: 0, 3.85: 11, 4: 0}, root={0: (0, 0, 0), 1: (2.2, -.6, 0), 4.6: (2.2, -.6, 0), 5.5: (-2, -.6, 0), 9: (-2, -.6, 0), 10: (0, 0, 0)}),
    # Il sautille, secoue les bras, puis lance deux petits coups devant lui.
    Energized=act(8, l=hold(('c', 14, -12, 25, 'fist', 80), .5, 2.9) + hold(('p', 27, -10, 9, 'side', 15), 3.3, 4.5) + [(4.9, 'c', 13, -7, 25, 'fist', 80), (5.1, 'c', 7, -2, 45, 'punch', 88), (5.35, 'c', 13, -7, 25, 'fist', 80), (6.8, 'c', 13, -7, 25, 'fist', 80)],
        r=hold(('c', 14, -12, 25, 'fist', 80), .5, 2.9) + hold(('p', 27, -10, 9, 'side', 15), 3.3, 4.5) + [(4.9, 'c', 13, -7, 25, 'fist', 80), (5.5, 'c', 13, -7, 25, 'fist', 80), (5.7, 'c', 7, -2, 45, 'punch', 88), (5.95, 'c', 13, -7, 25, 'fist', 80), (6.8, 'c', 13, -7, 25, 'fist', 80)],
        wave=[('hl', .6, 2.9, 2.2, (0, 2.5, 4), 0), ('hr', .6, 2.9, 2.2, (0, 2.5, 4), 3.14), ('hl', 3.3, 4.5, 4, (1.6, 1.2, 0), 0), ('hr', 3.3, 4.5, 4, (1.6, 1.2, 0), 2), ('root', .6, 2.9, 2.2, (1.5, 0, 0), 0), ('tl', .6, 2.9, 2.2, 7, 0), ('tr', .6, 2.9, 2.2, 7, 3.14), ('root', 4.9, 6.8, 2.4, (0, .8, 0), 0)],
        spine={0: (0, 0, 0), .6: (5, 0, 0), 3: (4, 0, 0), 3.4: (-3, 0, 0), 4.5: (-3, 0, 0), 4.9: (6, 0, 0), 5.1: (6, -10, 0), 5.5: (6, 0, 0), 5.7: (6, 10, 0), 6: (5, 0, 0), 6.9: (4, 0, 0), 8: (0, 0, 0)}, head={0: (0, 0, 0), .6: (-3, 0, 0), 3.3: (-4, 0, 9), 3.9: (-4, 0, -9), 4.5: (-3, 0, 0), 6.8: (-2, 0, 0), 8: (0, 0, 0)},
        tl={0: 0, .5: 0, .8: 8, 2.7: 8, 3: 0}, tr={0: 0, .5: 0, .8: 8, 2.7: 8, 3: 0}, root={0: (0, 0, 0), .5: (0, -2, 0), 2.9: (0, -2, 0), 3.4: (0, 0, 0), 4.5: (0, 0, 0), 4.9: (0, -3, 0), 6.8: (0, -3, 0), 8: (0, 0, 0)},
        shrug={0: 0, 3.4: 0, 3.7: 6, 4: -3, 4.3: 5, 4.8: 2, 6.8: 2, 8: 0}, smile={0: .3, .6: .8, 7: .9, 8: .3}, frown={0: 0, .6: -.4, 4.7: -.1, 5: .3, 6: .2, 7: -.3, 8: 0}, jaw={0: 0, .7: .1, 3: .1, 3.4: .3, 4.4: .1, 5.1: .15, 6.2: 0}),
)


def sad(up):
    """Le dos rond, la tete basse, les bras qui pendent. Un soupir, deux fois."""
    lean, low = (24, 24) if up else (15, 31)
    return act(LONG, hold(side(20, -19, 9, 30), 0, LONG), hold(side(20, -19, 7, 30), 0, LONG),
        [('hl', 0, LONG, .46, (.6, 0, 2.6), 0), ('hr', 0, LONG, .46, (.6, 0, 2.6), 2.7), ('head', 0, LONG, .23, (2, 3.5, 2.5), 0), ('spine', 0, LONG, .23, (1.5, 0, 2), 1)],
        spine={0: (lean, 0, 0), 4.2: (lean, 0, 0), 5.1: (lean - 6, 0, 0), 6.2: (lean + 3, 0, 0), 11: (lean, 0, 0), 12: (lean - 5, 0, 0), 13: (lean + 2, 0, 0), LONG: (lean, 0, 0)},
        head={0: (low, 0, 0), 4.2: (low, 0, 0), 5.1: (low - 9, 0, 0), 6.2: (low + 3, 4, 0), 8.5: (low, -5, 3), 12: (low - 7, 0, 0), 13: (low + 2, 3, 0), LONG: (low, 0, 0)},
        shrug={0: -6, 4.2: -6, 5.1: 5, 6.0: -8, 11: -6, 12: 4, 13: -8, LONG: -6}, lids={0: .45, 8: .5, LONG: .45}, frown={0: -.7}, smile={0: -.8}, jaw={0: 0, 4.6: 0, 5.3: .22, 6.3: .05, 7: 0, 11.5: 0, 12.2: .2, 13: 0})


def sad_walk():
    """La demarche triste a plat : la meme tristesse, qui se releve un peu a chaque soupir. Le debut et la fin se rejoignent."""
    lean, low, L = 20, 27, 48.0; spine, head, shrug, jaw = {0: (lean, 0, 0)}, {0: (low, 0, 0)}, {0: -6}, {0: 0}
    for i, t in enumerate((6, 17, 28, 39)):
        x = 4 if i % 2 else -5
        spine.update({t: (lean, 0, 0), t + .9: (lean - 6, 0, 0), t + 2: (lean + 3, 0, 0), t + 5: (lean, 0, 0)})
        head.update({t: (low, 0, 0), t + .9: (low - 9, 0, 0), t + 2: (low + 3, x, 0), t + 4.5: (low - 2, -x, 3), t + 7: (low, 0, 0)})
        shrug.update({t: -6, t + .9: 5, t + 1.8: -8, t + 5: -6}); jaw.update({t + .4: 0, t + 1.1: .2, t + 2.1: .04, t + 3: 0})
    spine[L], head[L], shrug[L], jaw[L] = spine[0], head[0], shrug[0], 0
    return act(L, hold(side(20, -19, 8, 30), 0, L), hold(side(20, -19, 7, 30), 0, L),
        [('hl', 0, L, .5, (.6, 0, 3), 0), ('hr', 0, L, .5, (.6, 0, 3), 2.7), ('head', 0, L, .25, (1.5, 3, 2), 0), ('spine', 0, L, .25, (1.2, 0, 1.8), 1)],
        spine=spine, head=head, shrug=shrug, jaw=jaw, lids={0: .45}, frown={0: -.7}, smile={0: -.8})


def proud(up):
    """Le torse bombe, le menton haut, une main sur la hanche, l'autre bras ample. En descendant, un regard vers les marches."""
    lean, high = (-3, -9) if up else (-7, 1)
    return act(LONG, hold(side(24, -16, 6, 20), 0, LONG), hold(HIP, 0, LONG),
        [('hl', 0, LONG, .9, (1.5, 0, 10), 0), ('spine', 0, LONG, .45, (0, 4, 1.5), 0), ('head', 0, LONG, .3, (1, 5, 1.5), 1)],
        spine={0: (lean, 0, 0)}, head={0: (high, 0, 0), 4: (high, 9, 0), 6: (high - 3, -8, 0), 9: (high, 6, 0), 12: (high - 2, -8, 0), LONG: (high, 0, 0)}, shrug={0: -3}, smile={0: .8}, lids={0: .2}, frown={0: -.2})


def fast(up):
    """Penche en avant, les coudes plies, les poings qui donnent l'elan."""
    lean, head = (17, -6) if up else (8, 12)
    fist = ('p', 21, 2, 15, 'fist', 80)
    return act(LONG, hold(fist, 0, LONG), hold(fist, 0, LONG),
        [('hl', 0, LONG, 1.3, (0, 2.5, 7), 0), ('hr', 0, LONG, 1.3, (0, 2.5, 7), 3.14), ('spine', 0, LONG, 1.3, (0, 3.5, 0), 0), ('head', 0, LONG, 1.3, (0, -2.5, 0), 0)],
        spine={0: (lean, 0, 0)}, head={0: (head, 0, 0)}, shrug={0: 3}, frown={0: .7}, smile={0: -.3}, lids={0: .15})


STAIRS = dict(Sad=sad, Proud=proud, Fast=fast)
ALL = {**{'a_EmotionsTS3_Idle_%s_x' % n: (c, False) for n, c in IDLE.items()}, **{'a_EmotionsTS3_Stairs%s_%s_x' % (way, n): (f(way == 'Up'), True) for n, f in STAIRS.items() for way in ('Up', 'Down')}, 'a_EmotionsTS3_Walk_Sad_x': (sad_walk(), True)}
LOWER = ('root', 'pelvis', 'thigh', 'calf', 'foot', 'toe', 'skirt', 'legexport')


def write(g, name, Q, T, stairs):
    """Comme Rig.write, sans son. Dans les escaliers, ni pistes ni cibles du bas du corps, et les mains visent le buste, qui monte avec le Sim."""
    low = {h for n, h in zip(g.r.names, g.r.hashes) if any(x in n.lower() for x in LOWER)} if stairs else ()
    fix, events, world, put = g.ikfix.fix, gestes.events_block, g.ikfix.WORLD, g.cw.write
    gestes.events_block = lambda n: b'=CE=' + struct.pack('<4I', 259, 0, 0, 0)
    if stairs:
        g.ikfix.WORLD = {}; g.ikfix.fix = lambda rig, c, table=None: fix(rig, c, arm_slot='b__Spine2__', table=table)
        g.cw.write = lambda raw, curves, table: put(raw, {k: v for k, v in curves.items() if k[0] not in low}, table)
    try: raw = g.write(name, Q, T)
    finally: g.ikfix.fix, gestes.events_block, g.ikfix.WORLD, g.cw.write = fix, events, world, put
    return raw, sum(h in low for h in g.cm.read(raw).tracks)


def made(a):
    renderer, ref, out, name = a; c, stairs = ALL[name]; g = gestes.Rig(renderer, ref); Q, T = gestes.build(g, gestes.choreography(c), c['length'])
    from mains import Hands                                               # les mains ne traversent pas le tronc
    from rotation import Rot
    push = Hands(g.r, [Rot(x.as_quat()) for x in g.R0], g.P0).clear(Q, T)
    raw, low = write(g, name, Q, T, stairs)
    with open(os.path.join(out, name + '.clip'), 'wb') as f: f.write(raw)
    return '%-34s %4.1f s, %d octets, pistes du bas en trop : %d, bras court %.1f cm, mains ecartees %.1f cm' % (name, c['length'], len(raw), low, g.short * 100, push * 100)


if __name__ == '__main__':
    from multiprocessing import Pool
    renderer, ref, out = map(os.path.abspath, sys.argv[1:4]); os.makedirs(out, exist_ok=True); os.chdir(here)
    with Pool(4) as p:
        for l in p.imap(made, [(renderer, ref, out, n) for n in sys.argv[4:] or ALL]): print(l, flush=True)
