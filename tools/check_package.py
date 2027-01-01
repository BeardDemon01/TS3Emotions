#!/usr/bin/env python3
"""Relit un EmotionsTS3.package comme le jeu le ferait, et verifie ce qu'il contient.

Usage : python3 tools/check_package.py build/EmotionsTS3.package
"""
import hashlib, os, re, struct, sys
import xml.etree.ElementTree as ET
from dbpf import XML, clip_id, fnv64
from fetch_dlls import FILES
from make_addon import emotions
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
sys.path.append(os.path.join(ROOT, 'outil-animations', 'ts3renderer'))
from engine.pkg import refpack
SCRIPT, TEXTS, PNG, CLIP = 0x073FAA07, 0x220557DA, 0x2F7D0004, 0x6B20C4F3
REFPACK = 0xFFFF
# Objets tenus en main (animations/objets.package) : definition, script, modele, formes, images, puis squelette, lumiere et emprise communs.
OBJD, OBJK, VPXY, MODL, DDS = 0x319E4F1D, 0x02DC343F, 0x736884F1, 0x01661233, 0x00B2D882
SHARED = {0x8EAF13DE, 0x03B4C61D, 0xD382BF57}
PROPS = {OBJD, OBJK, VPXY, MODL, DDS} | SHARED
SOUNDS = {0x01A527DB, 0x8070223D}
# Seule exception a la regle « aucun fichier d'EA », voulue par l'auteur du mod : le cri etouffe, tire d'un son du jeu.
# L'empreinte ne laisse passer que ce fichier : tout autre son, ou ce cri modifie, demande une nouvelle decision.
SCREAM = 'ca31be2126ad99942cda403f3de1701c4981e678eb4536253d87c32a281ce1f5'
LANGUAGES = 23

def read_package(data):
    """Renvoie [(type, groupe, instance, contenu)] ; leve ValueError si le fichier est mal forme."""
    if len(data) < 96 or data[:4] != b'DBPF' or struct.unpack_from('<II', data, 4) != (2, 0): raise ValueError('pas un package DBPF 2.0')
    count, size, at = struct.unpack_from('<I', data, 36)[0], struct.unpack_from('<I', data, 44)[0], struct.unpack_from('<I', data, 64)[0]
    if at + size != len(data) or size != 4 + 32 * count or struct.unpack_from('<I', data, at)[0] != 0: raise ValueError('index incoherent')
    out, used = [], 96
    for n in range(count):
        t, g, high, low, pos, packed, full, compressed, _ = struct.unpack_from('<IIIIIIIHH', data, at + 4 + 32 * n)
        packed &= 0x7FFFFFFF
        if pos != used or pos + packed > at: raise ValueError('ressource %d mal placee' % n)
        d = data[pos:pos + packed]
        # Seuls les clips sont compresses ; clip_name les decompresse.
        if compressed not in ((0, REFPACK) if t == CLIP else (0,)) or full != (int.from_bytes(d[2:5], 'big') if compressed else packed): raise ValueError('ressource %d : taille ou compression fausse' % n)
        used += packed
        out.append((t, g, high << 32 | low, d))
    return out

def read_texts(d):
    if d[:5] != b'STBL\x02': raise ValueError('table de textes mal formee')
    count, at, out = struct.unpack_from('<I', d, 7)[0], 17, {}
    for _ in range(count):
        key, size = struct.unpack_from('<QI', d, at)
        if key in out: raise ValueError('texte 0x%016X en double' % key)
        out[key] = d[at + 12:at + 12 + size * 2].decode('utf-16-le')
        at += 12 + size * 2
    if at != len(d): raise ValueError('table de textes : taille fausse')
    return out

def png_ok(d): return d[:8] == b'\x89PNG\r\n\x1a\n' and d[-12:] == b'\0\0\0\0IEND\xaeB`\x82'

def clip_name(d):
    """Le nom ecrit dans une animation par l'outil qui l'a faite ; None si ce n'est pas un clip lisible."""
    try:
        if d[:2] == b'\x10\xfb':
            size, d = int.from_bytes(d[2:5], 'big'), refpack(d)
            if len(d) != size: return None
        at = d.index(b'_pilC3S_')
        start = at + struct.unpack_from('<I', d, at + 40)[0]
        return d[start:d.index(b'\0', start)].decode('ascii')
    except (IndexError, ValueError, struct.error): return None

def own_clip(name, d):
    """Nos animations s'appellent a_EmotionsTS3_... (c_ pour un enfant), dans le fichier comme dans le clip : celles du jeu gardent leur propre nom."""
    return name.startswith(('a_EmotionsTS3_', 'c_EmotionsTS3_')) and clip_name(d) == name

def props_errors(data):
    """Un package d'objets a nous : chaque identifiant vient d'un nom EmotionsTS3_Prop... Une ressource copiee du jeu garderait le sien."""
    try: resources = read_package(data)
    except (ValueError, struct.error) as e: return ['illisible : %s' % e]
    errors, known = [], set()
    for t, _, i, d in resources:
        if t != OBJD: continue
        name = d[17:17 + d[16]].decode('utf-16-be', 'replace')
        if not name.startswith('EmotionsTS3_Prop') or fnv64(name) != i: errors.append('objet 0x%016X : pas a nous (%s)' % (i, name))
        else: known.add(i)
    shapes = [d for t, _, i, d in resources if t == MODL and i in known]
    for t, _, i, _ in resources:
        if t == DDS: ok = any(struct.pack('<QII', i, DDS, 0) in d for d in shapes)   # une image sert a une de nos formes
        elif t in SHARED: ok = i == fnv64('EmotionsTS3_PropShared')
        else: ok = t in PROPS and i in known
        if not ok: errors.append('ressource inattendue : %08X-%016X' % (t, i))
    return errors

def scream_ok(data): return hashlib.sha256(data).hexdigest() == SCREAM

def check(data):
    errors = []
    try: resources = read_package(data)
    except (ValueError, struct.error) as e: return ['package illisible : %s' % e], 0
    by_type, seen = {}, set()
    for t, g, i, d in resources:
        if (t, g, i) in seen: errors.append('ressource en double : %08X-%08X-%016X' % (t, g, i))
        seen.add((t, g, i))
        by_type.setdefault(t, {})[i] = d
    for t in set(by_type) - {SCRIPT, XML, TEXTS, PNG, CLIP} - PROPS - SOUNDS: errors.append('type de ressource inattendu : %08X (si c\'est voulu, l\'ajouter a check_package.py)' % t)

    # Script : notre DLL, et rien d'EA
    scripts = by_type.get(SCRIPT, {})
    if list(scripts) != [fnv64('EmotionsTS3')]: errors.append('il faut un seul script, EmotionsTS3')
    for d in scripts.values():
        blocks = struct.unpack_from('<H', d, 69)[0]
        dll = d[71 + blocks * 8:]
        if dll[:2] != b'MZ' or len(dll) != blocks * 512 or b'EmotionsTS3.dll' not in dll: errors.append('le script n\'est pas EmotionsTS3.dll')
    ea = {digest for _, digest in FILES.values()}
    for t, g, i, d in resources:
        if hashlib.sha256(d).hexdigest() in ea or t != SCRIPT and d[:2] == b'MZ': errors.append('DLL etrangere : %08X-%016X' % (t, i))

    # Donnees
    xml = by_type.get(XML, {})
    for name in ('EmotionsTS3.Main', 'EmotionsTS3_Map'):
        try: ET.fromstring(xml[fnv64(name)])
        except KeyError: errors.append('%s manque' % name)
        except ET.ParseError as e: errors.append('%s : XML invalide, %s' % (name, e))

    # Textes
    tables = {}
    for i, d in by_type.get(TEXTS, {}).items():
        try: tables[i >> 56] = read_texts(d)
        except (ValueError, struct.error, UnicodeDecodeError) as e: errors.append('langue %d : %s' % (i >> 56, e))
    if set(tables) != set(range(LANGUAGES)): errors.append('il faut %d langues, pas %s' % (LANGUAGES, sorted(tables)))
    for lang, table in tables.items():
        if table.keys() != next(iter(tables.values())).keys(): errors.append('langue %d : pas les memes textes que les autres' % lang)
        empty = [k for k, v in table.items() if not v.strip()]
        if empty: errors.append('langue %d : %d textes vides' % (lang, len(empty)))

    # Images
    images = by_type.get(PNG, {})
    for i, d in images.items():
        if not png_ok(d): errors.append('image 0x%016X : PNG abime' % i)
    icons = {n[:-4].lower() for n in os.listdir(os.path.join(ROOT, 'icons'))}
    wanted = set(icons)
    for e in range(1, len(emotions())):
        for level in (1, 2, 3): wanted |= {'emotionsts3_%d_%d' % (e, level), 'emotionsts3_plate_%d_%d' % (e, level)}
    for name in sorted(wanted):
        if fnv64(name) not in images: errors.append('image %s absente' % name)
    for name in sorted(os.listdir(os.path.join(ROOT, 'src'))):
        with open(os.path.join(ROOT, 'src', name), encoding='utf-8') as f: source = f.read()
        for used in re.findall(r'"(emotionsts3_\w+)"', source):
            if not any(icon.startswith(used.lower()) for icon in icons): errors.append('%s demande une image absente : %s' % (name, used))

    # Animations : exactement celles de animations/
    clips, folder, expected = by_type.get(CLIP, {}), os.path.join(ROOT, 'animations'), set()
    for n in sorted(os.listdir(folder)) if os.path.isdir(folder) else []:
        if not n.endswith('.clip'): continue
        i = clip_id(n[:-5])
        expected.add(i)
        if i not in clips: errors.append('animation %s absente' % n)
        elif not own_clip(n[:-5], clips[i]): errors.append('animation %s illisible, ou pas a nous' % n)
    for i in sorted(clips.keys() - expected): errors.append('animation 0x%016X inconnue de animations/' % i)

    # Objets et cri : exactement ceux de animations/, a l'identique
    for name, types, problems in (('objets.package', PROPS, props_errors),
                                  ('cri.package', SOUNDS, lambda raw: [] if scream_ok(raw) else ['ce n\'est pas le son autorise'])):
        path, source = os.path.join(folder, name), []
        if os.path.exists(path):
            with open(path, 'rb') as f: raw = f.read()
            errors += ['%s, %s' % (name, e) for e in problems(raw)]
            try: source = read_package(raw)
            except (ValueError, struct.error) as e: errors.append('%s, illisible : %s' % (name, e))
        if sorted(r for r in resources if r[0] in types) != sorted(source): errors.append('le package ne reprend pas exactement animations/%s' % name)
    return errors, len(resources)

def main(argv):
    if len(argv) != 2: sys.exit(__doc__)
    with open(argv[1], 'rb') as f: errors, count = check(f.read())
    for e in errors: print('ECHEC ' + e)
    if errors: sys.exit(1)
    print('OK    %s : %d ressources relues' % (argv[1], count))
if __name__ == '__main__': main(sys.argv)
