#!/usr/bin/env python3
"""Verifie un classement de moodlets et en fait un .package lisible par EmotionsTS3.

Usage : python3 tools/make_addon.py MonPseudo_MonMod.xml [sortie.package]
Le nom du fichier XML sert d'identifiant : il doit etre unique. Voir docs/MODDEURS.md.
"""
import math, os, re, sys
import xml.etree.ElementTree as ET
from dbpf import XML, fnv64, write_package
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
GROUP = 0x454D4F54   # EmotionMap.kExtensionGroup
FIELDS = ('Moodlet', 'Emotion', 'Weight', 'Comfort')
def emotions():
    with open(os.path.join(ROOT, 'src', 'EmotionCore.cs'), encoding='utf-8') as f: src = f.read()
    body = re.sub(r'//.*', '', re.search(r'enum Emotion\s*\{(.*?)\}', src, re.S).group(1))
    return [n.split('=')[0].strip() for n in body.split(',') if n.strip()]
def check(data):
    """Renvoie (nombre de lignes, liste des erreurs)."""
    try: root = ET.fromstring(data)
    except ET.ParseError as e: return 0, ['XML illisible : %s' % e]
    known, errors, seen, count = emotions(), [], set(), 0
    entries = root.findall('Entry')
    if not entries: return 0, ['aucune balise <Entry>']
    if [c.tag for c in entries[0]] != list(FIELDS) or any((c.text or '').strip() for c in entries[0]):
        errors.append('la premiere <Entry> doit etre le modele vide : %s' % ', '.join(FIELDS))
    for n, e in enumerate(entries, 1):
        for c in e:
            if c.tag not in FIELDS: errors.append('ligne %d : balise inconnue <%s>' % (n, c.tag))
        moodlet, emotion, weight, comfort = ((e.findtext(f) or '') for f in FIELDS)
        if not moodlet:
            if n > 1: errors.append('ligne %d : <Moodlet> vide' % n)
            continue
        count += 1
        where = 'ligne %d (%s) : ' % (n, moodlet)
        h = re.fullmatch(r'(?:\w+=)?0[xX]([0-9a-fA-F]{1,16})', moodlet)
        if h and int(h.group(1), 16) == 0: errors.append(where + 'identifiant nul')
        if not h and not re.fullmatch(r'[A-Za-z_]\w*', moodlet): errors.append(where + 'ni nom de moodlet, ni identifiant 0x...')
        key = int(h.group(1), 16) if h else moodlet
        if key in seen: errors.append(where + 'en double')
        seen.add(key)
        if emotion not in known: errors.append(where + 'emotion inconnue "%s". Possibles : %s' % (emotion, ', '.join(known)))
        if weight:
            try: ok = math.isfinite(float(weight)) and 0 <= float(weight) <= 10
            except ValueError: ok = False
            if not ok: errors.append(where + 'poids "%s" : nombre de 0 a 10, avec un point' % weight)
        if comfort not in ('', 'true', 'false'): errors.append(where + 'Comfort doit etre true ou false')
    if not count: errors.append('aucun moodlet')
    return count, errors
def main(argv):
    if len(argv) not in (2, 3): sys.exit(__doc__)
    source = argv[1]
    name = os.path.splitext(os.path.basename(source))[0]
    with open(source, 'rb') as f: data = f.read()
    count, errors = check(data)
    if errors: sys.exit('\n'.join(['%s refuse :' % source] + ['  ' + e for e in errors]))
    out = argv[2] if len(argv) == 3 else os.path.splitext(source)[0] + '.package'
    write_package(out, [(XML, GROUP, fnv64(name), data)])
    print('%s : %d moodlets, instance 0x%016X' % (out, count, fnv64(name)))
if __name__ == '__main__': main(sys.argv)
