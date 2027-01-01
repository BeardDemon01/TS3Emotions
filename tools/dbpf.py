"""Ecriture d'un fichier .package (DBPF 2.0), commune a make_package.py et make_addon.py."""
import struct
XML = 0x0333406C
def fnv64(s):
    h = 0xCBF29CE484222325
    for c in s.lower().encode(): h = ((h * 0x100000001B3) & 0xFFFFFFFFFFFFFFFF) ^ c
    return h
CLIP = 0x6B20C4F3
def clip_id(name):
    """Instance d'une animation. Verifie sur les clips du jeu : c_ (enfant) est range sous le nom en a_, avec l'age dans l'octet de poids fort."""
    i = fnv64('a_' + name[2:] if name.startswith('c_') else name) & 0x7FFFFFFFFFFFFFFF
    return i ^ 0x83 << 56 if name.startswith('c_') else i
def sizes(t, d):
    """(taille reelle, compression)"""
    if t == CLIP and d[:2] == b'\x10\xfb': return int.from_bytes(d[2:5], 'big'), 0xFFFF
    return len(d), 0
def read_package(path):
    """Les ressources d'un package ecrit par write_package : (type, groupe, instance, contenu)."""
    with open(path, 'rb') as f: b = f.read()
    n, p = struct.unpack_from('<I', b, 36)[0], struct.unpack_from('<I', b, 64)[0] + 4
    for k in range(n):
        t, g, hi, lo, at, size = struct.unpack_from('<6I', b, p + 32 * k)
        yield t, g, hi << 32 | lo, b[at:at + (size & 0x7FFFFFFF)]
def write_package(path, resources):
    """resources : liste de (type, groupe, instance, contenu) ; un clip peut etre deja compresse (RefPack)."""
    body, index = b'', struct.pack('<I', 0)
    for t, g, i, d in resources:
        index += struct.pack('<IIIIIIIHH', t, g, i >> 32, i & 0xFFFFFFFF, 96 + len(body), len(d) | 0x80000000, *sizes(t, d), 1)
        body += d
    h = bytearray(96); h[:4] = b'DBPF'
    struct.pack_into('<II', h, 4, 2, 0); struct.pack_into('<I', h, 36, len(resources)); struct.pack_into('<I', h, 44, len(index))
    struct.pack_into('<I', h, 60, 3); struct.pack_into('<I', h, 64, 96 + len(body))
    with open(path, 'wb') as f: f.write(bytes(h) + body + index)
