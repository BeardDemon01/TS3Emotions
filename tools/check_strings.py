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

# Les boutons passent le texte à la ligne (src/Choice.cs), mais pas au milieu d'un mot : chaque mot doit tenir en largeur.
# Largeurs d'une police proche de celle du jeu, en centièmes de sa taille (56 pour les autres caractères).
# Mesuré en jeu : un bouton fait environ 990, dont 140 de marges. Au-delà de 4 lignes, la fenêtre serait démesurée.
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
MAX_WIDTH = 850
MAX_LINES = 4
NAME = 'Maximilienne'  # un prénom long à la place de %1
BUTTONS = re.compile(r'(KidAsk\d+[ABC]|(Vent|Hold|Pause)\d+|Letter[1-6]|Doubt(Confront|Trust|Silent)|Evolve(Yes|No)|Erase|BookKeep|Cancel)$')

def width(text):
    return sum(WIDTH.get(c, 56) for c in text)

def wrap(text):
    lines = ['']
    for word in text.split(' '):
        if lines[-1] and width(lines[-1] + ' ' + word) > MAX_WIDTH:
            lines.append(word)
        else:
            lines[-1] = (lines[-1] + ' ' + word).strip()
    return lines

for lang, d in langs.items():
    for key, text in d.items():
        if not BUTTONS.match(key):
            continue
        lines = wrap(re.sub(r'%\d+', NAME, text))
        if max(map(width, lines)) > MAX_WIDTH:
            errors.append('strings/%s.txt : %s a un mot trop long pour un bouton' % (lang, key))
        if len(lines) > MAX_LINES:
            errors.append('strings/%s.txt : %s prend %d lignes sur un bouton, maximum %d' % (lang, key, len(lines), MAX_LINES))

for name in os.listdir(os.path.join(ROOT, 'src')):
    if name.endswith('.cs'):
        with open(os.path.join(ROOT, 'src', name), encoding='utf-8') as f:
            if re.search(r'(?:Two|Three)ButtonDialog\.Show\(', f.read()):
                errors.append('src/%s : passer par Choice.Two ou Choice.Three, les boutons du jeu ne suivent pas la taille du texte' % name)

for e in sorted(errors):
    print('ECHEC ' + e)
if errors:
    sys.exit(1)
print('OK    %d textes, fr, en et sp identiques en structure' % len(fr))