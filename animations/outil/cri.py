#!/usr/bin/env python3
"""Fabrique animations/cri.package, le cri etouffe de l'oreiller : cri.py <cris-ts3.zip> <outil-animations> <tools> <sortie>
cris-ts3.zip : les sons du jeu, nommes S_<type>_<groupe>_<instance> ; il n'est pas dans ce depot."""
import struct, sys, zipfile
sys.path[:0] = [sys.argv[2], sys.argv[2] + '/ts3renderer', sys.argv[3]]
import dbpf, etouffe
from sons import AUDT, GROUP, SAMPLES, SNR, VOICES, audt, fnv64
SCREAM, PILLOW, LOUDER = 'vo_fire_panic_lpaA', 'vo_EmotionsTS3_pillowA', 2   # la source, le nom connu de src/Clips.cs, la hausse du volume
with zipfile.ZipFile(sys.argv[1]) as z: game = {tuple(int(x, 16) for x in n.split('_')[1::2]): z.read(n) for n in z.namelist() if n.startswith('S_')}
made = []
for v in VOICES:
    d = game[AUDT, fnv64(SCREAM + v)]; p = d.index(SAMPLES); n, size = struct.unpack_from('>2I', d, p + 8); assert size == 16 and n
    ids = [fnv64('%s%s_%d' % (PILLOW, v, k + 1)) for k in range(n)]
    for k, i in enumerate(ids): made.append((SNR, GROUP, i, etouffe.muffle(game[SNR, struct.unpack_from('<Q', d, p + 16 + 16 * k)[0]], LOUDER)))
    made.append((AUDT, GROUP, fnv64(PILLOW + v), audt(d, ids)))
dbpf.write_package(sys.argv[4], made); print(len(made), 'sons')
