#!/usr/bin/env python3
"""Assemble EmotionsTS3.package (DBPF 2.0) a partir de la DLL et des XML."""
import os, struct
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
def fnv64(s):
    h = 0xCBF29CE484222325
    for c in s.lower().encode(): h = ((h * 0x100000001B3) & 0xFFFFFFFFFFFFFFFF) ^ c
    return h
def read(*p):
    with open(os.path.join(ROOT, *p), 'rb') as f: return f.read()
def s3sa(dll):
    # Enveloppe des scripts : table de cle a zero, donc contenu en clair (comme S3PE a l'import)
    n = (len(dll) + 511) // 512
    return struct.pack('<BI', 1, 0x2BC4F79F) + bytes(64) + struct.pack('<H', n) + bytes(n * 8) + dll.ljust(n * 512, b'\0')
XML, SCRIPT = 0x0333406C, 0x073FAA07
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
fr, en = load('fr'), load('en')
assert fr.keys() == en.keys(), sorted(fr.keys() ^ en.keys())
FRENCH = 0x07
for lang in range(23):   # francais, et anglais pour toutes les autres langues du jeu
    pairs = [(PREFIX + k, v) for k, v in (fr if lang == FRENCH else en).items()]
    # Cles des infobulles de moodlets : le texte est passe en parametre par le mod.
    pairs += [('Gameplay/Excel/buffs/BuffList:EmotionsTS3Name', '{1.String}'), ('Gameplay/Excel/buffs/BuffList:EmotionsTS3Text', '{2.String}')]
    res.append((0x220557DA, (lang << 56) | (fnv64('EmotionsTS3_Strings') & 0x00FFFFFFFFFFFFFF), stbl(pairs)))
for name in sorted(os.listdir(os.path.join(ROOT, 'icons'))):
    res.append((0x2F7D0004, fnv64(name[:-4]), read('icons', name)))
body, index = b'', struct.pack('<I', 0)
for t, i, d in res:
    index += struct.pack('<IIIIIIIHH', t, 0, i >> 32, i & 0xFFFFFFFF, 96 + len(body), len(d) | 0x80000000, len(d), 0, 1)
    body += d
h = bytearray(96); h[:4] = b'DBPF'
struct.pack_into('<II', h, 4, 2, 0); struct.pack_into('<I', h, 36, len(res)); struct.pack_into('<I', h, 44, len(index))
struct.pack_into('<I', h, 60, 3); struct.pack_into('<I', h, 64, 96 + len(body))
with open(os.path.join(ROOT, 'build', 'EmotionsTS3.package'), 'wb') as f: f.write(bytes(h) + body + index)
print('EmotionsTS3.package :', len(res), 'ressources')
