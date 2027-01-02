#!/usr/bin/env python3
"""Verifie que les fichiers du depot vont ensemble, et qu'aucun fichier du jeu n'y entre. Sans DLL du jeu.

L'historique compte aussi : un fichier d'EA ajoute puis retire resterait telechargeable.
"""
import contextlib, glob, io, os, re, subprocess, sys
import xml.etree.ElementTree as ET
from check_package import own_clip, png_ok, props_errors, scream_ok
from check_strings import fr
from make_addon import check as check_addon, emotions, number
ROOT = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
errors = []

def read(*p):
    with open(os.path.join(ROOT, *p), encoding='utf-8') as f: return f.read()
source = {os.path.basename(p): read('src', os.path.basename(p)) for p in glob.glob(os.path.join(ROOT, 'src', '*.cs'))}

# Le depot ne contient que du texte, des images PNG et nos propres animations et objets : ni DLL, ni package, ni animation ou son du jeu.
git = ['git', '-C', ROOT]
objects = subprocess.run(git + ['rev-list', '--objects', 'HEAD'], check=True, capture_output=True, text=True).stdout.splitlines()
if subprocess.run(git + ['rev-parse', '--is-shallow-repository'], check=True, capture_output=True, text=True).stdout.strip() == 'true':
    errors.append('historique incomplet : recuperer le depot entier (fetch-depth: 0)')
names = {line.split(' ', 1)[0]: line.split(' ', 1)[1] for line in objects if ' ' in line}
p = subprocess.run(git + ['cat-file', '--batch'], input='\n'.join(names).encode(), check=True, capture_output=True).stdout
at, files = 0, 0
while at < len(p):
    end = p.index(b'\n', at)
    sha, kind, size = p[at:end].decode().split()
    data = p[end + 1:end + 1 + int(size)]
    at = end + 2 + int(size)
    if kind != 'blob': continue
    files += 1
    if png_ok(data): continue
    folder, _, name = names[sha].rpartition('/')
    if folder == 'animations' and name.endswith('.clip') and own_clip(name[:-5], data): continue
    if names[sha] == 'animations/objets.package' and not props_errors(data): continue
    if names[sha] == 'animations/cri.package' and scream_ok(data): continue   # seule exception, voir check_package.py
    try:
        if '\0' in data.decode('utf-8'): raise ValueError
    except ValueError: errors.append('%s (%s) : ni texte, ni PNG, ni animation ou objet a nous. Les fichiers du jeu n\'ont pas leur place dans le depot, meme dans son historique' % (names[sha], sha[:10]))

# Reglages : chaque [Tunable] a sa ligne dans le XML, et l'inverse
code = set(re.findall(r'\[Tunable\][^;]*?\b(k\w+)\s*=', source['Main.cs']))
listed = [e.tag for e in ET.fromstring(read('xml', 'EmotionsTS3.Main.xml')).iter() if e.tag.startswith('k')]
for k in sorted(code ^ set(listed)): errors.append('reglage %s : present seulement dans %s' % (k, 'src/Main.cs' if k in code else 'le XML'))
for k in sorted({k for k in listed if listed.count(k) > 1}): errors.append('reglage %s en double dans le XML' % k)

# Classement des moodlets
text, known, seen = read('xml', 'EmotionsTS3_Map.xml'), emotions(), set()
for n, e in enumerate(ET.fromstring(text).findall('Entry')):
    moodlet, emotion, weight, comfort = (e.findtext(t) or '' for t in ('Moodlet', 'Emotion', 'Weight', 'Comfort'))
    if n == 0:
        if moodlet: errors.append('classement : la premiere ligne doit etre vide, le jeu l\'avale')
        continue
    if moodlet in seen: errors.append('classement : %s en double' % moodlet)
    seen.add(moodlet)
    if emotion not in known or not number(weight, 0.01, 10) or comfort not in ('true', 'false'): errors.append('classement : ligne fausse pour %s' % moodlet)
with contextlib.chdir(ROOT), contextlib.redirect_stdout(io.StringIO()):
    try: exec(compile(read('tools', 'make_map.py'), 'make_map.py', 'exec'), {'__name__': '__main__'})
    except AssertionError as e: errors.append('tools/make_map.py : %s' % e)
if read('xml', 'EmotionsTS3_Map.xml') != text:
    with open(os.path.join(ROOT, 'xml', 'EmotionsTS3_Map.xml'), 'w', encoding='utf-8') as f: f.write(text)
    errors.append('xml/EmotionsTS3_Map.xml ne vient pas de tools/make_map.py : relancer cet outil')

# Textes demandes par le code
for name, s in sorted(source.items()):
    for key in re.findall(r'EmotionText\.Get\("(\w+)"\s*[,)]', s):
        if key not in fr: errors.append('%s demande un texte absent : %s' % (name, key))

# Exemples pour les moddeurs
for path in glob.glob(os.path.join(ROOT, 'docs', 'exemple', '*.xml')):
    with open(path, 'rb') as f: errors += ['%s : %s' % (os.path.basename(path), e) for e in check_addon(f.read())[3]]

# Version
version = re.search(r'const string Version = "([0-9.]+)"', source['Log.cs']).group(1)
assembly = re.search(r'AssemblyVersion\("([0-9.]+)"\)', source['AssemblyInfo.cs']).group(1)
if assembly != '0.0.0.0': errors.append('src/AssemblyInfo.cs doit garder la version 0.0.0.0, pas %s : sinon un mod compile avec une autre version fait planter le jeu' % assembly)
if not os.path.exists(os.path.join(ROOT, 'notes', version + '.md')): errors.append('notes/%s.md manque' % version)

for e in errors: print('ECHEC ' + e)
if errors: sys.exit(1)
print('OK    version %s, %d reglages, %d moodlets, %d fichiers dans l\'historique' % (version, len(code), len(seen), files))
