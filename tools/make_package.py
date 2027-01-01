#!/usr/bin/env python3
"""Assemble EmotionsTS3.package (DBPF 2.0) a partir de la DLL et des XML."""
import os, struct
from dbpf import CLIP, XML, fnv64, read_package, write_package
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
def read(*p):
    with open(os.path.join(ROOT, *p), 'rb') as f: return f.read()
def s3sa(dll):
    # Enveloppe des scripts : table de cle a zero, donc contenu en clair (comme S3PE a l'import)
    n = (len(dll) + 511) // 512
    return struct.pack('<BI', 1, 0x2BC4F79F) + bytes(64) + struct.pack('<H', n) + bytes(n * 8) + dll.ljust(n * 512, b'\0')
SCRIPT = 0x073FAA07
res = [(SCRIPT, fnv64('EmotionsTS3'), s3sa(read('build', 'EmotionsTS3.dll'))),
       (XML, fnv64('EmotionsTS3.Main'), read('xml', 'EmotionsTS3.Main.xml')),
       (XML, fnv64('EmotionsTS3_Map'), read('xml', 'EmotionsTS3_Map.xml'))]
def stbl(pairs):
    out = b'STBL' + struct.pack('<BHI', 2, 0, len(pairs)) + bytes(6)
    for key, text in pairs: out += struct.pack('<QI', fnv64(key), len(text)) + text.encode('utf-16-le')
    return out
PREFIX = 'Gameplay/EmotionsTS3:'
def load(lang):
    pairs = {}
    for line in read('strings', lang + '.txt').decode('utf-8').splitlines():
        if not line or line[0] == '#': continue
        key, text = line.split('=', 1)
        if key.startswith('Name'):
            p = text.split('|')
            assert len(p) in (3, 6), line
            for i in range(3):
                pairs['%s_%dM' % (key, i+1)] = p[i]
                pairs['%s_%dF' % (key, i+1)] = p[i + 3 if len(p) == 6 else i]
        else: pairs[key] = text.replace('\\n', '\n')
    return pairs
fr, en, sp = load('fr'), load('en'), load('sp')
assert fr.keys() == en.keys() == sp.keys(), sorted(fr.keys() ^ en.keys() ^ sp.keys())
FRENCH, SPANISH = 0x07, 0x13
SPANISH_MX = 0x14          # la traduction espagnole sert aussi l'Espagnol (Mexique)
for lang in range(23):     # chaque langue du jeu : la sienne si elle existe, sinon l'anglais
    texts = fr if lang == FRENCH else sp if lang in (SPANISH, SPANISH_MX) else en
    pairs = [(PREFIX + k, v) for k, v in texts.items()]
    # Cles des infobulles de moodlets : le texte est passe en parametre par le mod.
    pairs += [('Gameplay/Excel/buffs/BuffList:EmotionsTS3Name', '{1.String}'), ('Gameplay/Excel/buffs/BuffList:EmotionsTS3Text', '{2.String}')]
    res.append((0x220557DA, (lang << 56) | (fnv64('EmotionsTS3_Strings') & 0x00FFFFFFFFFFFFFF), stbl(pairs)))
for name in sorted(os.listdir(os.path.join(ROOT, 'icons'))):
    res.append((0x2F7D0004, fnv64(name[:-4]), read('icons', name)))
for name in sorted(os.listdir(os.path.join(ROOT, 'animations'))):   # activites en solo
    if name.endswith('.clip'): res.append((CLIP, fnv64(name[:-5]) & 0x7FFFFFFFFFFFFFFF, read('animations', name)))
props = [r for name in ('objets', 'cri') for r in read_package(os.path.join(ROOT, 'animations', name + '.package'))]   # objets tenus en main, cri dans l'oreiller
write_package(os.path.join(ROOT, 'build', 'EmotionsTS3.package'), [(t, 0, i, d) for t, i, d in res] + props)
print('EmotionsTS3.package :', len(res) + len(props), 'ressources')
