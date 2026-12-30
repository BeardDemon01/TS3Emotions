#!/usr/bin/env python3
"""Vérifie que strings/fr.txt, strings/en.txt et strings/sp.txt se correspondent. Sans DLL du jeu."""
import os, re, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
errors = []

def load(lang):
    pairs = {}
    with open(os.path.join(ROOT, 'strings', lang + '.txt'), encoding='utf-8') as f:
        lines = f.read().splitlines()
    for n, line in enumerate(lines, 1):
        def bad(why):
            errors.append('strings/%s.txt:%d : %s' % (lang, n, why))
        if not line or line[0] == '#':
            continue
        key, sep, text = line.partition('=')
        if not sep:
            bad('il manque « = »')
            continue
        if key in pairs:
            bad('%s est en double' % key)
        if not text.strip():
            bad('%s est vide' % key)
        if key.startswith('Name'):
            parts = text.split('|')
            if len(parts) not in (3, 6):
                bad('%s doit avoir 3 ou 6 noms, pas %d' % (key, len(parts)))
            elif not all(p.strip() for p in parts):
                bad('%s contient un nom vide' % key)
        pairs[key] = text
    return pairs

fr, en, sp = load('fr'), load('en'), load('sp')
langs = {'fr': fr, 'en': en, 'sp': sp}

all_keys = set().union(*(d.keys() for d in langs.values()))
for lang, d in langs.items():
    for key in sorted(all_keys - d.keys()):
        errors.append('%s manque dans strings/%s.txt' % (key, lang))

for key in sorted(fr.keys() & en.keys() & sp.keys()):
    # %1, %2... : l'ordre peut changer d'une langue à l'autre, pas la liste.
    placeholders = {
        lang: sorted(set(re.findall(r'%\d+', d[key])))
        for lang, d in langs.items()
    }
    if len({tuple(v) for v in placeholders.values()}) > 1:
        details = ', '.join(
            '%s %s' % (lang, ' '.join(v) or 'aucune')
            for lang, v in placeholders.items()
        )
        errors.append('%s : valeurs différentes, %s' % (key, details))

for e in sorted(errors):
    print('ECHEC ' + e)
if errors:
    sys.exit(1)
print('OK    %d textes, fr, en et sp identiques en structure' % len(fr))