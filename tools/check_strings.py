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

# Les boutons des fenêtres du jeu ont une largeur fixe : un texte trop long en sort et recouvre le bouton voisin.
# Largeurs d'une police proche de celle du jeu, en centièmes de sa taille (56 pour les autres caractères). Mesuré en jeu :
# « En parler avec Adulte » (1019) et « Demander des comptes » (1128) débordaient, le bouton fait environ 990.
WIDTHS = {0: '\xad',
          24: "'",
          28: ' ,./I\\ijl|\xa0¦ÌÍÎÏìíîïĨĩĪīĬĭĮįİıĵĺļłſ‘’',
          33: '!()-:;[]`ft¡¨²³´·¸¹ţŧ',
          37: 'ªº',
          39: '*r{}ľŕŗř',
          40: '°',
          47: '"',
          48: 'ŀť',
          50: 'zźżž“”',
          55: '¯±÷',
          58: '+<=>^~¬µ×',
          61: '?FLTZbdghnopqu¿ßðñòóôõöøùúûüþđĝğġģĥħĹĻĽĿŁńņňŋōŏőŢŤŦũūŭůűųŹŻŽ',
          67: 'EPSVXYÈÉÊËÝÞĒĔĖĘĚŚŜŞŠŶŸ',
          71: 'ŉ',
          72: '&ABCDHKNRUÀÁÂÃÄÅÇÐÑÙÚÛÜĀĂĄĆĈĊČĎďĐĤĦĶŃŅŇŊŔŖŘŨŪŬŮŰŲ',
          74: '©®',
          78: 'GOQwÒÓÔÕÖØĜĞĠĢĲŌŎŐŵ',
          83: 'M¼½¾',
          89: '%mæ',
          94: 'WœŴ',
          98: '@',
          100: 'ÆŒ…'}
WIDTH = {c: w for w, chars in WIDTHS.items() for c in chars}
MAX_WIDTH = 900
BUTTONS = re.compile(r'(KidAsk\d+[ABC]|(Vent|Hold|Pause)\d+|Letter[1-6]|Doubt(Confront|Trust|Silent)|Evolve(Yes|No)|Erase|BookKeep|Cancel)$')
DIALOGS = 8  # appels de TwoButtonDialog.Show et ThreeButtonDialog.Show dans src/

for lang, d in langs.items():
    for key, text in d.items():
        if not BUTTONS.match(key):
            continue
        width = sum(WIDTH.get(c, 56) for c in text)
        if '%' in text:
            errors.append('strings/%s.txt : %s est un bouton, et un prénom peut le faire déborder' % (lang, key))
        elif width > MAX_WIDTH:
            errors.append('strings/%s.txt : %s est trop long pour un bouton (%d, maximum %d)' % (lang, key, width, MAX_WIDTH))

calls = 0
for name in os.listdir(os.path.join(ROOT, 'src')):
    if name.endswith('.cs'):
        with open(os.path.join(ROOT, 'src', name), encoding='utf-8') as f:
            calls += len(re.findall(r'(?:Two|Three)ButtonDialog\.Show\(', f.read()))
if calls != DIALOGS:
    errors.append('%d fenêtres à boutons dans src/, %d attendues : ajouter les textes des nouvelles à BUTTONS, puis corriger DIALOGS' % (calls, DIALOGS))

for e in sorted(errors):
    print('ECHEC ' + e)
if errors:
    sys.exit(1)
print('OK    %d textes, fr, en et sp identiques en structure' % len(fr))