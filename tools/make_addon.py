#!/usr/bin/env python3
"""Verifie des emotions, des souvenirs, des animations et un classement de moodlets, et en fait un .package lisible par EmotionsTS3.

Usage : python3 tools/make_addon.py MonPseudo_MonMod.xml [sortie.package]
Le nom du fichier XML sert d'identifiant : il doit etre unique. Voir docs/MODDEURS.md.
Images d'une emotion ajoutee : Cle_1.png a Cle_3.png (54x54) et Cle_plate_1.png a Cle_plate_3.png (96x30), a cote du XML.
Sans elles, l'outil les dessine d'apres l'emotion modele et la couleur choisie (il faut alors Pillow).
Animations : a_MonPseudo_Soupir_x.clip, a cote du XML. Sans fichier, l'animation doit venir du jeu ou d'un autre package.
"""
import io, math, os, re, sys
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape
from dbpf import CLIP, XML, clip_id, fnv64, write_package
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
GROUP = 0x454D4F54   # EmotionMap.kExtensionGroup
PNG = 0x2F7D0004
FIELDS = ('Moodlet', 'Emotion', 'Weight', 'Comfort')
CUSTOM = ('Key', 'Like', 'Color', 'Name', 'Effect', 'Art', 'SkillsUp', 'SkillsDown', 'Icon')
MEMORY = ('Key', 'Emotion', 'Strength', 'Nature', 'Days', 'Moodlet', 'Title', 'Text', 'TalkWith', 'TalkAbout')
ADULTS = ('Flirty', 'Desire', 'InLove', 'Jealous', 'Craving', 'Fulfilled')   # comme CustomAnimations.AdultOnly
ANIMATION = ('Clip', 'Emotion', 'Gender')
IMAGES = ['_1', '_2', '_3', '_plate_1', '_plate_2', '_plate_3']
def emotions():
    with open(os.path.join(ROOT, 'src', 'EmotionCore.cs'), encoding='utf-8') as f: src = f.read()
    body = re.sub(r'//.*', '', re.search(r'enum Emotion\s*\{(.*?)\}', src, re.S).group(1))
    return [n.split('=')[0].strip() for n in body.split(',') if n.strip()]
def rows_xml(tag, fields, rows):
    # Reecrit a neuf, avec le modele vide : le lecteur du jeu avale la premiere ligne, et refuse une balise comme <Weight/>.
    out = ''
    for row in [{}] + rows:
        out += '  <%s>\n' % tag + ''.join('    <%s>%s</%s>\n' % (f, escape(row.get(f, '')), f) for f in fields) + '  </%s>\n' % tag
    return out
def columns(fields, rows): return fields + tuple(sorted({f for r in rows for f in r} - set(fields)))   # Name_fr, Effect_pt_br...
def document(customs, memories, animations, entries):
    body = rows_xml('CustomEmotion', columns(CUSTOM, customs), customs) if customs else ''
    if memories: body += rows_xml('CustomMemory', columns(MEMORY, memories), memories)
    if animations: body += rows_xml('CustomAnimation', ANIMATION, animations)
    if entries: body += rows_xml('Entry', FIELDS, entries)
    return ('<?xml version="1.0"?>\n<EmotionsTS3_Map>\n' + body + '</EmotionsTS3_Map>\n').encode('utf-8')
def read(element): return {c.tag: (c.text or '').strip() for c in element if isinstance(c.tag, str)}
def check_custom(root, known, errors):
    rows, keys = [], set()
    for n, e in enumerate(root.findall('CustomEmotion'), 1):
        row = read(e)
        if not any(row.values()): continue
        key = row.get('Key', '')
        where = 'emotion %d (%s) : ' % (n, key)
        for f in row:
            if f not in CUSTOM and not re.fullmatch(r'(Name|Effect|Art)_[a-z]{2}(_[a-z]{2})?', f): errors.append(where + 'balise inconnue <%s>' % f)
        if not re.fullmatch(r'[A-Za-z0-9]\w*_\w+', key, re.ASCII): errors.append(where + 'Key doit ressembler a MonPseudo_Nostalgique')
        if key.lower() in keys: errors.append(where + 'en double')
        keys.add(key.lower())
        if row.get('Like') not in known[1:]: errors.append(where + 'Like doit etre une de ces emotions : ' + ', '.join(known[1:]))
        if row.get('Color') and not re.fullmatch('[0-9A-Fa-f]{6}', row['Color']): errors.append(where + 'Color doit ressembler a C08A5B')
        if not row.get('Name'): errors.append(where + '<Name> manque (texte par defaut, en anglais)')
        for f, text in row.items():
            if f.split('_')[0] == 'Name' and text and (len(text.split('|')) not in (3, 6) or not all(p.strip() for p in text.split('|'))):
                errors.append(where + '%s doit avoir 3 noms, ou 6 (masculin puis feminin), separes par |' % f)
        rows.append(row)
    return rows
def number(text, low, high):
    try: return math.isfinite(float(text)) and low <= float(text) <= high
    except ValueError: return False
def moodlet_ok(text):
    h = re.fullmatch(r'(?:\w+=)?0[xX]([0-9a-fA-F]{1,16})', text)
    return int(h.group(1), 16) != 0 if h else bool(re.fullmatch(r'[A-Za-z_]\w*', text))
def check_memories(root, names, errors):
    rows, keys = [], set()
    for n, e in enumerate(root.findall('CustomMemory'), 1):
        row = read(e)
        if not any(row.values()): continue
        key = row.get('Key', '')
        where = 'souvenir %d (%s) : ' % (n, key)
        for f in row:
            if f not in MEMORY and not re.fullmatch(r'(Title|Text|TalkWith|TalkAbout)_[a-z]{2}(_[a-z]{2})?', f): errors.append(where + 'balise inconnue <%s>' % f)
        if not re.fullmatch(r'[A-Za-z0-9]\w*_\w+', key, re.ASCII): errors.append(where + 'Key doit ressembler a MonPseudo_Concert')
        if key.lower() in keys: errors.append(where + 'en double')
        keys.add(key.lower())
        emotion = row.get('Emotion', '')
        if emotion in ('', 'Fine') or emotion not in names and '_' not in emotion: errors.append(where + 'Emotion doit etre une de celles-ci : ' + ', '.join(names[1:]))
        elif emotion not in names: print(where + 'emotion %s absente de ce fichier : elle doit venir d\'un autre mod' % emotion)
        if row.get('Strength') and not number(row['Strength'], 1, 10): errors.append(where + 'Strength : nombre de 1 a 10, avec un point')
        if row.get('Days') and not number(row['Days'], 0, 10000): errors.append(where + 'Days : nombre de jours, avec un point')
        if row.get('Nature') not in (None, '', 'Good', 'Painful', 'Grudge'): errors.append(where + 'Nature doit etre Good, Painful ou Grudge')
        if not row.get('Title'): errors.append(where + '<Title> manque (texte par defaut, en anglais)')
        for m in row.get('Moodlet', '').split(','):
            if m.strip() and not moodlet_ok(m.strip()): errors.append(where + 'moodlet "%s" : ni nom, ni identifiant 0x...' % m.strip())
        rows.append(row)
    return rows
def check_animations(root, names, customs, errors):
    rows, clips = [], set()
    likes = {c.get('Key', ''): c.get('Like') for c in customs}
    for n, e in enumerate(root.findall('CustomAnimation'), 1):
        row = read(e)
        if not any(row.values()): continue
        clip = row.get('Clip', '')
        where = 'animation %d (%s) : ' % (n, clip)
        for f in row:
            if f not in ANIMATION: errors.append(where + 'balise inconnue <%s>' % f)
        if not re.fullmatch(r'[ac]_\w+_x', clip, re.ASCII): errors.append(where + 'Clip doit ressembler a a_MonPseudo_Soupir_x (ados et plus) ou c_MonPseudo_Soupir_x (enfants)')
        if clip.lower() in clips: errors.append(where + 'en double : une seule <CustomAnimation>, avec ses emotions separees par des virgules')
        clips.add(clip.lower())
        if row.get('Gender') not in (None, '', 'Female', 'Male'): errors.append(where + 'Gender doit etre Female, Male ou vide')
        wanted = [p.strip() for p in row.get('Emotion', '').split(',') if p.strip()]
        if not wanted: errors.append(where + '<Emotion> manque')
        for emotion in wanted:
            if emotion == 'Fine' or emotion not in names and '_' not in emotion: errors.append(where + 'emotion inconnue "%s". Possibles : %s' % (emotion, ', '.join(names[1:])))
            elif emotion not in names: print(where + 'emotion %s absente de ce fichier : elle doit venir d\'un autre mod' % emotion)
            elif clip.startswith('c_') and likes.get(emotion, emotion) in ADULTS: errors.append(where + 'un enfant ne joue jamais %s' % emotion)
        rows.append(row)
    return rows
def check(data):
    """Renvoie (emotions ajoutees, souvenirs ajoutes, lignes, erreurs, animations ajoutees)."""
    try: root = ET.fromstring(data)
    except ET.ParseError as e: return [], [], [], ['XML illisible : %s' % e], []
    known, errors, seen, rows = emotions(), [], set(), []
    customs = check_custom(root, known, errors)
    names = known + [c.get('Key', '') for c in customs]
    memories = check_memories(root, names, errors)
    animations = check_animations(root, names, customs, errors)
    for n, e in enumerate(root.findall('Entry'), 1):
        row = read(e)
        for f in row:
            if f not in FIELDS: errors.append('ligne %d : balise inconnue <%s>' % (n, f))
        moodlet, emotion, weight, comfort = (row.get(f, '') for f in FIELDS)
        if not moodlet:
            if n > 1: errors.append('ligne %d : <Moodlet> vide' % n)
            continue
        rows.append(row)
        where = 'ligne %d (%s) : ' % (n, moodlet)
        h = re.fullmatch(r'(?:\w+=)?0[xX]([0-9a-fA-F]{1,16})', moodlet)
        if h and int(h.group(1), 16) == 0: errors.append(where + 'identifiant nul')
        if not h and not re.fullmatch(r'[A-Za-z_]\w*', moodlet): errors.append(where + 'ni nom de moodlet, ni identifiant 0x...')
        key = int(h.group(1), 16) if h else moodlet
        if key in seen: errors.append(where + 'en double')
        seen.add(key)
        if emotion not in names:
            if '_' in emotion: print(where + 'emotion %s absente de ce fichier : elle doit venir d\'un autre mod' % emotion)
            else: errors.append(where + 'emotion inconnue "%s". Possibles : %s' % (emotion, ', '.join(names)))
        if weight:
            if not number(weight, 0, 10): errors.append(where + 'poids "%s" : nombre de 0 a 10, avec un point' % weight)
        if comfort not in ('', 'true', 'false'): errors.append(where + 'Comfort doit etre true ou false')
    if not customs and not memories and not animations and not rows and not errors: errors.append('ni <CustomEmotion>, ni <CustomMemory>, ni <CustomAnimation>, ni <Entry>')
    return customs, memories, rows, errors, animations
def draw(like, color):
    """Dessine les six images d'apres l'emotion modele."""
    try: import make_icons, make_plates
    except ImportError: sys.exit('Pillow manque pour dessiner les images : installe-le, ou fournis les tiennes (voir docs/MODDEURS.md)')
    old = make_icons.C[like]
    if color: make_icons.C[like] = int(color, 16)
    out = {}
    for level in (1, 2, 3):
        for suffix, image in (('_%d' % level, make_icons.icon(like, level)), ('_plate_%d' % level, make_plates.plate(like, level))):
            f = io.BytesIO(); image.save(f, 'PNG'); out[suffix] = f.getvalue()
    make_icons.C[like] = old
    return out
def images(custom, folder):
    key, found = custom['Key'], {}
    for suffix in IMAGES:
        path = os.path.join(folder, key + suffix + '.png')
        if os.path.exists(path):
            with open(path, 'rb') as f: found[suffix] = f.read()
            if found[suffix][:8] != b'\x89PNG\r\n\x1a\n': sys.exit('%s n\'est pas une image PNG' % path)
    if len(found) < len(IMAGES): found = {**draw(emotions().index(custom['Like']), custom.get('Color')), **found}
    return [(PNG, 0, fnv64(key + suffix), found[suffix]) for suffix in IMAGES]
def clip(name, folder):
    """La ressource d'une animation posee a cote du XML, ou None."""
    from check_package import clip_name
    path = os.path.join(folder, name + '.clip')
    if not os.path.exists(path):
        print('%s : pas de fichier %s.clip, l\'animation doit venir du jeu de base ou d\'un autre package' % (name, name))
        return None
    with open(path, 'rb') as f: data = f.read()
    if clip_name(data) is None: sys.exit('%s n\'est pas une animation des Sims 3' % path)
    return CLIP, 0, clip_id(name), data
def main(argv):
    xml_only = '--xml' in argv   # n'ecrit que le XML tel que le jeu le lira, pour le banc d'essai
    argv = [a for a in argv if a != '--xml']
    if len(argv) not in (2, 3) or xml_only and len(argv) != 3: sys.exit(__doc__)
    source = argv[1]
    name = os.path.splitext(os.path.basename(source))[0]
    with open(source, 'rb') as f: data = f.read()
    customs, memories, rows, errors, animations = check(data)
    if errors: sys.exit('\n'.join(['%s refuse :' % source] + ['  ' + e for e in errors]))
    if xml_only:
        with open(argv[2], 'wb') as f: f.write(document(customs, memories, animations, rows))
        return
    out = argv[2] if len(argv) == 3 else os.path.splitext(source)[0] + '.package'
    resources, folder = [], os.path.dirname(os.path.abspath(source))
    for custom in customs:
        if custom.get('Icon'): continue   # images deja dans un autre package
        resources += images(custom, folder)
        custom['Icon'] = custom['Key']
    clips = [c for c in (clip(a['Clip'], folder) for a in animations) if c]
    write_package(out, [(XML, GROUP, fnv64(name), document(customs, memories, animations, rows))] + resources + clips)
    print('%s : %d emotions ajoutees, %d souvenirs, %d animations (%d fichiers), %d moodlets, %d images, instance 0x%016X' % (out, len(customs), len(memories), len(animations), len(clips), len(rows), len(resources), fnv64(name)))
if __name__ == '__main__': main(sys.argv)
