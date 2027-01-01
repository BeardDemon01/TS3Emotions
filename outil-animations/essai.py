#!/usr/bin/env python3
"""Essaie l'outil sur deux jeux inventes : squelettes, animations et sons fabriques ici, rien ne vient d'EA.

  python3 outil-animations/essai.py [commande a essayer, par exemple dist/EmotionsTS3-Animations.exe]

Avec EMOTIONS_ESSAI=1, verifie aussi que la fenetre s'ouvre ; avec EMOTIONS_IMAGE=fichier.png, en garde une image (Pillow).
"""
import math, os, struct, subprocess, sys, tempfile, time, zlib
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, 'ts3renderer')]
import numpy as np
import conversion, etouffe, mains, dossiers, paquets, reperes, sons
from engine import clip as cm, clipwrite, pkg
from liste import ANIMATIONS


def skeleton(names4):
    """Os (nom, parent, position) : le meme corps dans les deux jeux ; les noms du visage changent."""
    b = [('b__ROOT__', '', (0, 0, 0)), ('b__ROOT_bind__', 'b__ROOT__', (0, 1, 0)), ('b__Pelvis__', 'b__ROOT_bind__', (0, 0, 0)),
         ('b__Spine0__', 'b__Pelvis__', (0, .13, 0)), ('b__Spine1__', 'b__Spine0__', (0, .16, 0)), ('b__Spine2__', 'b__Spine1__', (0, .11, 0)), ('b__Head__', 'b__Spine2__', (0, .3, 0)), ('b__Jaw__', 'b__Head__', (0, .03, .05)),
         ('b__LoLip__', 'b__Head__', (0, .02, .09)), ('b__UpLip__', 'b__Head__', (0, .04, .09))]
    for side, x in (('L', 1), ('R', -1)):
        n = lambda s: 'b__%s_%s__' % (side, s)
        b += [(n('UpperArm'), 'b__Spine2__', (.2 * x, .1, 0)), (n('ShoulderTwist'), n('UpperArm'), (.05 * x, 0, 0)), (n('Forearm'), n('UpperArm'), (.01 * x, -.25, .01)),
              (n('ForearmTwist'), n('Forearm'), (0, -.1, 0)), (n('Hand'), n('Forearm'), (0, -.25, .02)), (n('Thigh'), 'b__Pelvis__', (.1 * x, -.05, 0)),
              (n('ThighTwist'), n('Thigh'), (0, -.1, 0)), (n('Calf'), n('Thigh'), (0, -.4, .02)), (n('Foot'), n('Calf'), (0, -.45, -.02))]
        if not names4: b += [(n('Wrist'), n('Forearm'), (0, -.2, 0)), (n('ThighUntwist'), n('Thigh'), (0, -.05, 0))]
        for k, f in enumerate(conversion.FACE):
            b.append((n(f) if names4 else 'b__%s%s__' % ({'L': 'Left', 'R': 'Right'}[side], f), 'b__Head__', (.03 * x, .01 * k, .08)))
    if names4: return b, []
    b += [('b__Upper_skirt__', 'b__Pelvis__', (0, -.1, 0)), ('b__Lower_skirt__', 'b__Upper_skirt__', (0, -.3, 0)), ('rootWorld', 'b__ROOT__', (0, 0, 0))]
    chains = []
    for side in 'LR':
        b += [('%s_%s' % (side, n), 'b__ROOT__', (0, 0, 0)) for n in ('Info1', 'slotInfo', 'slotOffset', 'armExportPole', 'footWorld', 'footInfo', 'footOffset', 'legExportPole')]
    for limb, kind in (('UpperArm Forearm Hand', 'Info1 armExportPole slotInfo slotOffset'), ('Thigh Calf Foot', 'footWorld legExportPole footInfo footOffset')):
        for side in 'LR': chains.append((['b__%s_%s__' % (side, x) for x in limb.split()], ['%s_%s' % (side, x) for x in kind.split()]))
    return b, chains + [(['b__ROOT_bind__'], ['rootWorld'] * 4)]


def rig(names4):
    bones, chains = skeleton(names4); at = {n: i for i, (n, _, _) in enumerate(bones)}
    d = struct.pack('<3I', 4, 2, len(bones))
    for n, parent, pos in bones:
        d += struct.pack('<10f', *pos, 0, 0, 0, 1, 1, 1, 1) + struct.pack('<I', len(n)) + n.encode()
        d += struct.pack('<iiII', at[n], at.get(parent, -1), pkg.fnv32(n), 0)
    d += struct.pack('<I', 5) + b'auRig' + struct.pack('<i', len(chains))
    for limb, (info, pole, slot, offset) in chains:
        d += struct.pack('<i%di' % len(limb), len(limb), *(at[x] for x in limb)) + struct.pack('<15i', at[info], *[-1] * 9, at['rootWorld'], at[pole], at[slot], at[offset], 0)
    return d


def clip4(name, sound):
    turn = lambda a: np.array([[math.sin(a * k / 20), 0, 0, math.cos(a * k / 20)] for k in range(10)], np.float32)
    curves = {(pkg.fnv32('b__L_UpperArm__'), 2): turn(-1), (pkg.fnv32('b__Jaw__'), 2): turn(.3), (pkg.fnv32('b__L_Calf__'), 2): turn(.5)}
    d = clipwrite.write(conversion.Converter.shell(name, 'essai', 10, []), curves, [])
    event = lambda t, s: struct.pack('<4IfI', 3, 16 + len(s), 0, 0, t, len(s)) + s.encode()
    return event(.1, sound) + event(.2, 'foot_step') + d[d.index(cm.MAGIC):d.index(cm.MAGIC) + struct.unpack_from('<I', d, 8)[0]]


def packed(d): return zlib.compress(d), len(d), paquets.ZLIB
def plain(d): return d, len(d), 0


def hands():
    """Une main dans le ventre avance jusqu'a la marge, garde son orientation, et le reste du corps ne bouge pas."""
    class Arm:
        names = ['b__Spine0__', 'b__Spine1__', 'b__Spine2__'] + ['b__%s_%s__' % (s, b) for s in 'LR' for b in ('UpperArm', 'Forearm', 'Hand')]
        parents = [-1, 0, 1, 2, 3, 4, 2, 6, 7]
        pos = [(0, 1.13, 0), (0, .16, 0), (0, .16, 0), (.16, .07, 0), (.3, 0, 0), (.28, 0, 0), (-.16, .07, 0), (-.3, 0, 0), (-.28, 0, 0)]
    from rotation import IDENTITY, Rot
    R = [IDENTITY] * 9; P = []
    for j, x in zip(Arm.parents, Arm.pos): P.append(np.array(x, float) + (P[j] if j >= 0 else 0))
    body = mains.Hands(Arm, R, P); frames = 30
    Q = np.tile([0., 0, 0, 1], (frames, 9, 1)); T = np.tile(np.array(Arm.pos, float), (frames, 1, 1))
    for f in range(10, 20):                                                      # main gauche a 5 cm de la colonne, devant
        arm = body.bend(R, P, 'l', np.array([.03, 1.25, .05]) - P[5])
        Q[f][3], Q[f][4], Q[f][5] = arm[0].q, (arm[0].inv() * arm[1]).q, arm[1].inv().q
    before = Q.copy(); most = body.clear(Q, T)
    assert .05 < most < .15, most
    for f in range(10, 20):
        R1, P1 = body.world(Q[f], T[f])
        assert P1[5][2] > .144 + mains.MARGIN - .015 and abs(R1[5].q[3]) > .9999, (f, P1[5])
    assert (Q[:, [0, 1, 2, 6, 7, 8]] == before[:, [0, 1, 2, 6, 7, 8]]).all() and (Q[0] == before[0]).all()
    print('OK    outil : les mains restent devant le corps')


def slots():
    """Pres du ventre, la main suit le repere que le vetement deplace ; loin du corps, elle ne suit rien."""
    from types import SimpleNamespace as Chain
    from engine import clip as cm
    from rotation import IDENTITY
    names = ['b__ROOT__', 'b__Spine0__', 'b__Spine1__', 'b__Spine2__'] + ['b__%s_%s__' % (s, b) for s in 'LR' for b in ('UpperArm', 'Forearm', 'Hand')]
    parents = [-1, 0, 1, 2, 3, 4, 5, 3, 7, 8]
    P = [np.array(x, float) for x in ((0, 0, 0), (0, 1.13, 0), (0, 1.29, 0), (0, 1.45, 0), (.16, 1.5, 0), (.3, 1.3, .1), (.05, 1.13, .17), (-.16, 1.5, 0), (-.5, 1.5, 0), (-.8, 1.5, 0))]
    for side in 'LR': names.append('b__%s_BellyTarget_slot' % side); parents.append(1); P.append(P[1])
    at = len(names); names += ['%s_%d' % (s, k) for s in 'LR' for k in range(12)]; parents += [0] * 24; P += [P[0]] * 24
    chains = [Chain(bones=[4 + 3 * k, 5 + 3 * k, 6 + 3 * k], info=list(range(at + 12 * k, at + 12 * k + 11)), slot_offset=at + 12 * k + 11) for k in (0, 1)]
    R = [IDENTITY] * len(names); rig = Chain(names=names, parents=parents, chains=chains)
    table, curves = [[] for _ in range(5)], {}
    reperes.Slots(rig, R, P, mains.Hands(rig, R, P)).attach([(R, P)] * 6, table, curves)
    get = lambda i, kind: curves[reperes.pkg.fnv32(names[i].lower()), kind][3]
    assert [n for _, _, n in table[1]] == ['b__ROOT__'] and get(chains[1].info[0], cm.POSITION)[2] == 1
    def hand(belly):                                                             # comme le jeu : moyenne des reperes, puis decalage
        x = get(chains[0].slot_offset, cm.POSITION)[:3].astype(float)
        for k, _, n in table[0]:
            left = n.startswith('b__L'); spot = P[0] if k == 0 else np.array(belly) * ((1 if left else -1), 1, 1)
            x = x + get(chains[0].info[k], cm.POSITION)[2] * spot
        return x
    usual = np.array(reperes.USUAL['BellyTarget'][0])
    assert abs(hand(usual) - P[6]).max() < 1e-5 and abs(hand(usual + (0, 0, .09)) - P[6] - (0, 0, .09)).max() < 1e-5
    print('OK    outil : les mains suivent les reperes du corps')


def homes():
    """Un prefixe Wine dont z: mene a tout le disque ne bloque pas la recherche des dossiers."""
    if sys.platform == 'win32': return
    with tempfile.TemporaryDirectory() as home:
        prefix = os.path.join(home, 'Games', 'Heroic', 'Prefixes', 'default', 'Les Sims 3', 'pfx')
        mods = os.path.join(prefix, 'drive_c', 'users', 'steamuser', 'Documents', 'Electronic Arts', 'Les Sims 3', 'Mods', 'Packages')
        os.makedirs(mods); os.makedirs(os.path.join(prefix, 'dosdevices')); os.symlink('/', os.path.join(prefix, 'dosdevices', 'z:'))
        old, dossiers.HOME, start = dossiers.HOME, home, time.time()
        try: assert dossiers.find_mods('') == os.path.realpath(mods) and dossiers.wine_prefixes() == [prefix]
        finally: dossiers.HOME = old
        assert time.time() - start < 2
    print('OK    outil : le dossier Mods est trouve dans un prefixe Wine')


def cry():
    """Un son invente : etouffe, il garde ses graves, sa duree et ses scalefactors, et perd ses aigus."""
    def sound(bass, treble):                                                     # deux granules : paires (1, -1) dans la table 1, jusqu'a la raie 200
        body = b''
        for second in (0, 1):
            data = etouffe.Out()
            for pair in range(100):
                on = bass if pair < 19 else treble; data.put(*etouffe.TABLES[1][0][int(on), int(on)])
                if on: data.put(0b01, 2)
            g = etouffe.Out(); g.put(0, 8); g.put(0b11101100, 8); g.put(second, 1)
            if second: g.put(0, 4)
            g.put(data.n, 12); g.put(100, 9); g.put(180, 8); g.put(0, 4); g.put(0, 1)
            for _ in range(3): g.put(1, 5)
            g.put(7, 4); g.put(7, 3); g.put(0, 3); g.add(data); body += g.bytes()
        return bytes.fromhex('05007d00') + (1152).to_bytes(4, 'big') + bytes([0x80]) + (len(body) + 8).to_bytes(3, 'big') + (1152).to_bytes(4, 'big') + body
    full, low, soft = sound(1, 1), sound(1, 0), etouffe.muffle(sound(1, 1))
    assert etouffe.muffle(low) == etouffe.muffle(full) and len(soft) < len(low) < len(full) and soft[:8] == full[:8] and soft[12:16] == full[12:16]
    assert etouffe.muffle(soft) == soft and etouffe.muffle(soft, 4) != soft
    for bad in (b'\x04' + full[1:], full[:40]):
        try: etouffe.muffle(bad); assert False
        except ValueError: pass
    print("OK    outil : le cri etouffe garde les graves et perd les aigus")


def main():
    tool = [os.path.abspath(sys.argv[1])] if len(sys.argv) > 1 else [sys.executable, os.path.join(HERE, 'emotions_animations.py')]
    audt = lambda n: struct.pack('>I', 2) + sons.SAMPLES + struct.pack('>2I', n, 16) + bytes(16 * n) + b'fin.'
    with tempfile.TemporaryDirectory(prefix='essai été ') as tmp:             # accents et espaces, comme chez les joueurs
        three, four, out = (os.path.join(tmp, n) for n in ('Les Sims 3', 'The Sims 4', 'sortie'))
        for root, which in ((three, 3), (four, 4)): os.makedirs(os.path.join(root, *dossiers.PROOF[which][:-1]))
        os.makedirs(out)
        models = {sons.VOICE_MODEL + v for v in sons.VOICES} | {sons.EFFECT_MODEL}
        paquets.write(os.path.join(three, *dossiers.PROOF[3]), {(pkg.RIG, 0, conversion.AURIG): plain(rig(False)), **{(sons.AUDT, sons.GROUP, pkg.fnv64(m)): plain(audt(2)) for m in models}})
        names = [n for clips in ANIMATIONS.values() for n, _ in clips]
        absent = ANIMATIONS['Sad'][0][0]
        game = {(pkg.CLIP, 0, pkg.fnv64(n)): packed(clip4(n, 'vo_essai')) for n in names if n != absent}
        game[pkg.RIG, 0, conversion.AURIG] = packed(rig(True))
        for v in sons.VOICES.values():
            sample = pkg.fnv64('vo_essai' + v + '01'); game[sons.SNR, sons.GROUP, sample] = plain(b'\x05' + v.encode())
            game[sons.PROPS, 0, pkg.fnv64('vo_essai' + v)] = packed(b'\x03\0' + struct.pack('<IQ', 1, sample) + bytes(8))
        paquets.write(os.path.join(four, *dossiers.PROOF[4]), game)
        common = ['--sims3', three, '--sims4', four, '--yes', '--lang', 'en', '--workers', '2']
        run = lambda *a: subprocess.run(tool + common + list(a), capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=300)
        r = run('--output', out); print(r.stdout[-400:], r.stderr); assert r.returncode == 0, r.returncode
        assert absent in r.stdout
        got = paquets.stored(os.path.join(out, 'EmotionsTS3_Animations.package'))
        clips = {cm.read(d).name: d for (t, _, _), (d, _, _) in got.items() if t == pkg.CLIP}
        want = {'a_EmotionsTS3_%s_%d_x' % (e, k + 1) for e, c in ANIMATIONS.items() for k in range(len([1 for n, _ in c if n != absent]))}
        assert set(clips) == want, set(clips) ^ want
        c = cm.read(clips['a_EmotionsTS3_Happy_1_x'])
        q = c.tracks[pkg.fnv32('b__L_UpperArm__')][2].pair(9)[0]
        assert abs(q[0] - math.sin(-.45)) < 1e-3 and abs(q[3] - math.cos(-.45)) < 1e-3, q
        assert b'vo_EmotionsTS3_essaiA' in clips['a_EmotionsTS3_Happy_1_x'] and len(cm.ik_table(clips['a_EmotionsTS3_Happy_1_x'])) == 5
        for v3, v4 in sons.VOICES.items():
            d = got[sons.AUDT, sons.GROUP, pkg.fnv64('vo_EmotionsTS3_essaiA' + v3)][0]; i = struct.unpack_from('<Q', d, d.index(sons.SAMPLES) + 16)[0]
            assert got[sons.SNR, sons.GROUP, i][0] == b'\x05' + v4.encode() and d.endswith(b'fin.')
        mod = os.path.join(out, 'EmotionsTS3.package'); code = (0x073FAA07, 0, 1)
        paquets.write(mod, {code: packed(b'mod')})
        for _ in range(2):                                                       # deux fois : rien ne s'accumule
            assert run('--merge', mod).returncode == 0
            both = paquets.stored(mod); assert both[code] == packed(b'mod') and set(both) == set(got) | {code}
        r = run('--merge', os.path.join(out, 'EmotionsTS3_Animations.package')); assert r.returncode == 1 and 'not a package of the mod' in r.stdout, r.stdout
        mods = os.path.join(out, 'Mods', 'Packages'); os.makedirs(os.path.join(mods, 'vieux'))
        r = run('--output', mods); assert r.returncode == 0 and 'Warning' not in r.stdout, r.stdout
        os.replace(mod, os.path.join(mods, 'vieux', 'EmotionsTS3.package'))
        r = run('--output', mods); assert r.returncode == 0 and 'Warning' in r.stdout and 'vieux' in r.stdout, r.stdout
        r = run('--sims4', three); assert r.returncode == 1 and 'does not contain' in r.stdout, r.stdout
    print('OK    outil : %d animations, voix, numeros sans trou, fusion avec le mod, mauvais dossiers' % len(want))


def window():
    tool = [os.path.abspath(sys.argv[1])] if len(sys.argv) > 1 else [sys.executable, os.path.join(HERE, 'emotions_animations.py')]
    start = time.time(); p = subprocess.Popen(tool)
    if os.environ.get('EMOTIONS_IMAGE'):
        from PIL import ImageGrab
        time.sleep(float(os.environ.get('EMOTIONS_ATTENTE', 3))); ImageGrab.grab().save(os.environ['EMOTIONS_IMAGE'])
    assert p.wait(60) == 0 and time.time() - start > 3, 'la fenetre ne s\'est pas ouverte'
    print('OK    outil : la fenetre s\'ouvre')


if __name__ == '__main__':
    hands(); slots(); homes(); cry(); main()
    if os.environ.get('EMOTIONS_ESSAI'): window()
