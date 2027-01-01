"""Met les sons des Sims 4 au format des Sims 3.

Les deux jeux codent leurs voix pareil (EALayer3, mono) : les sons sont copies tels quels, sous de nouveaux noms. Seule la
description de chaque son (AUDT) est refaite, sur le modele de celles des Sims 3. Une voix a une description par type de voix
de Sim : le nom du son, puis _fa, _mb...
"""
import struct
import etouffe
from engine.pkg import fnv64
SNR, AUDT, PROPS, GROUP = 0x01A527DB, 0x8070223D, 0xFD04E3BE, 0x001407EC
VOICES = {'_fa': '_fa', '_fb': '_fc', '_fc': '_fd', '_ma': '_ma', '_mb': '_mb', '_mc': '_mc'}     # Sims 3 : Sims 4
VOICE_MODEL, EFFECT_MODEL = 'vo_react_pump_fistA', 'hands_slap'
SAMPLES = bytes.fromhex('701ed91e03e8009c')        # propriete AUDT : la liste des sons
SCREAM, PILLOW, LOUDER = 'vo_fire_panic_lpaA', 'vo_EmotionsTS3_pillowA', 4     # le cri dans un oreiller : source, nom connu du mod (src/Clips.cs), volume
TAKES = 3                                          # prises gardees par voix, sur quatre a sept
# Bruits de pas : les Sims 3 ont presque les memes noms.
FEET = {'foot_step': 'foot_step', 'foot_run': 'foot_run', 'foot_slide': 'foot_slide', 'foot_stomp': 'foot_stomp', 'foot_scuff': 'foot_turn',
        'foot_tap': 'foot_step', 'foot_jumpup': 'foot_jump', 'foot_jumpland': 'foot_stomp'}


def heard(clip):
    """(instant, nom) des sons d'une animation des Sims 4 : u32 3, taille, deux u32, f32 instant, longueur, nom."""
    d = clip[:clip.index(b'_pilC3S_')]; out = []
    for p in range(len(d) - 24):
        kind, size, _, _, t, n = struct.unpack_from('<4IfI', d, p)
        if kind == 3 and 0 < n < 128 and size == 16 + n and p + 24 + n <= len(d):
            out.append((max(t, 0.0), d[p + 24:p + 24 + n].split(b'\0')[0].decode('ascii', 'replace')))
    return out


def audt(model, ids):
    """La description `model` des Sims 3, avec une autre liste de sons."""
    p = model.index(SAMPLES); n, size = struct.unpack_from('>2I', model, p + 8)
    if size != 16: raise ValueError('description de son inattendue')
    return model[:p + 8] + struct.pack('>2I', len(ids), 16) + b''.join(struct.pack('<Q', i) + b'\xff' * 4 + bytes(4) for i in ids) + model[p + 16 + n * 16:]


class Sounds:
    def __init__(self, sims3, sims4):
        self.sims3, self.game = sims3, sims4; self.made = {}; self.resources = {}; self.missing = []
        self.models = {v: sims3.get(AUDT, fnv64(VOICE_MODEL + v)) for v in VOICES}; self.models[''] = sims3.get(AUDT, fnv64(EFFECT_MODEL))
        if None in self.models.values(): raise LookupError('sims3')

    def takes(self, name):
        """Les prises d'un son des Sims 4, lues dans sa description."""
        d = self.game.get(PROPS, fnv64(name))
        if d is None: return []
        ids = []
        for p in range(len(d) - 7):
            x = int.from_bytes(d[p:p + 8], 'little')
            ids += [x, x >> 32 | (x & 0xFFFFFFFF) << 32, int.from_bytes(d[p:p + 8], 'big')]
        found = [i for i, at in zip(ids, self.game.has(SNR, ids)) if at >= 0]
        out = [self.game.get(SNR, i) for i in list(dict.fromkeys(found))[:TAKES]]
        return [d for d in out if d[0] == 5]                                     # 5 : EALayer3, lu par les Sims 3

    def add(self, name):
        """Ajoute un son des Sims 4. Rend son nouveau nom, ou None s'il manque au jeu."""
        if name in self.made: return self.made[name]
        voice = name.startswith('vo')
        new = 'vo_EmotionsTS3_' + name.split('_', 1)[1] + 'A' if voice else 'EmotionsTS3_' + name      # A : voix d'adulte
        for v3, v4 in VOICES.items() if voice else (('', ''),):
            takes = self.takes(name + v4)
            if not takes: self.missing.append(name + v4); continue
            ids = [fnv64('%s%s_%d' % (new, v3, k + 1)) for k in range(len(takes))]
            for i, d in zip(ids, takes): self.resources[SNR, GROUP, i] = d
            self.resources[AUDT, GROUP, fnv64(new + v3)] = audt(self.models[v3], ids)
            self.made[name] = new
        return self.made.setdefault(name, None)

    def pillow(self):
        """Le cri des Sims 3, etouffe, pour chaque voix. S'il en manque une, rien : le mod garde le cri normal."""
        made = {}
        try:
            for v in VOICES:
                d = self.sims3.get(AUDT, fnv64(SCREAM + v)); p = d.index(SAMPLES); n, size = struct.unpack_from('>2I', d, p + 8)
                if size != 16 or not n: raise ValueError('description de son inattendue')
                ids = [fnv64('%s%s_%d' % (PILLOW, v, k + 1)) for k in range(n)]
                for k, i in enumerate(ids): made[SNR, GROUP, i] = etouffe.muffle(self.sims3.get(SNR, struct.unpack_from('<Q', d, p + 16 + 16 * k)[0]), LOUDER)
                made[AUDT, GROUP, fnv64(PILLOW + v)] = audt(d, ids)
        except (AttributeError, IndexError, KeyError, TypeError, ValueError, struct.error): self.missing.append(SCREAM); return
        self.resources.update(made)

    def events(self, clip, tone):
        """Les sons d'une animation, avec leurs noms dans les Sims 3."""
        out, steps = [], []
        for t, name in heard(clip):
            if name in FEET: steps.append((t, FEET[name])); continue
            if 'lowprob' in name: continue                                       # petit son que les Sims 4 ne jouent que rarement
            new = self.add(name + tone if name.startswith('voe_') else name)
            if new: out.append((round(t, 3), new))
        return steps + out
