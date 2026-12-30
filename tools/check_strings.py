#!/usr/bin/env python3
"""Verifie que strings/fr.txt et strings/en.txt se correspondent. Sans DLL du jeu."""
import os, re, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
errors = []
def load(lang):
    pairs = {}
    with open(os.path.join(ROOT, 'strings', lang + '.txt'), encoding='utf-8') as f: lines = f.read().splitlines()
    for n, line in enumerate(lines, 1):
        def bad(why): errors.append('strings/%s.txt:%d : %s' % (lang, n, why))
        if not line or line[0] == '#': continue
        key, sep, text = line.partition('=')
        if not sep: bad('il manque « = »'); continue
        if key in pairs: bad('%s est en double' % key)
        if not text.strip(): bad('%s est vide' % key)
        if key.startswith('Name'):
            parts = text.split('|')
            if len(parts) not in (3, 6): bad('%s doit avoir 3 ou 6 noms, pas %d' % (key, len(parts)))
            elif not all(p.strip() for p in parts): bad('%s contient un nom vide' % key)
        pairs[key] = text
    return pairs
fr, en = load('fr'), load('en')
for key in fr.keys() - en.keys(): errors.append('%s manque dans strings/en.txt' % key)
for key in en.keys() - fr.keys(): errors.append('%s manque dans strings/fr.txt' % key)
for key in fr.keys() & en.keys():
    # %1, %2... : l'ordre peut changer d'une langue a l'autre, pas la liste.
    a, b = (sorted(set(re.findall(r'%\d', t[key]))) for t in (fr, en))
    if a != b: errors.append('%s : valeurs differentes, fr %s, en %s' % (key, ' '.join(a) or 'aucune', ' '.join(b) or 'aucune'))
for e in sorted(errors): print('ECHEC ' + e)
if errors: sys.exit(1)
print('OK    %d textes, francais et anglais identiques en structure' % len(fr))
