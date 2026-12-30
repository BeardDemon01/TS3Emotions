#!/usr/bin/env python3
"""Telecharge les DLL du jeu necessaires a la compilation, depuis le depot public de NRaas.

Usage : python3 tools/fetch_dlls.py <dossier>
Leurs membres prives y sont deja rendus publics. Elles appartiennent a EA : ne pas les ajouter a ce depot.
"""
import hashlib, os, sys, urllib.request
# Version figee, et empreinte verifiee : on compile toujours avec les memes fichiers.
BASE = 'https://raw.githubusercontent.com/Chain-Reaction/NRaas/2f57186714e5d2c5805fd3bd2942083186708594/Sims3/Compiler/'
FILES = {
    'mscorlib': ('0x28EE9D383A73463E', 'f19d8336081cd1849029eca16c5579cfdf4576ab46d2e5645a398e3d776c718d'),
    'System': ('0x342EE04373CF1E1C', '195b4afca491ddcfa19dc22989396b962035960a19dfa0af6276cdd2cf6c4cb8'),
    'ScriptCore': ('0x78CF6CF5304D0C4F', '4e3d4765d989f151f0ff5b9eb84aded6c2752822556729d688cb3cb2b1c58831'),
    'SimIFace': ('0xC356DF69B70ADD42', 'df8b86915dbad2eb26e14b5d75b139d1f2dfb78a88d62a0e2c24d0562ac84e79'),
    'UI': ('0xF7C3ADE896D4E765', '91a2ed9815ca2f42af19f7f680b8a6c206e65e0ce23494ed210fb74658b89e79'),
    'Sims3GameplaySystems': ('0x03D6C8D903CE868C', 'bf97e9aca7d1bf1968e10b4c3a5bb59fa1f2457f6880bf8a62dab25c0faa92f7'),
    'Sims3GameplayObjects': ('0xB9C90FDC6793BC0A', '6cdae5f0b60e53e5a533a88c9f456860e9ec062dede2962a4325c204f1868598'),
}
def valid(data, digest): return hashlib.sha256(data).hexdigest() == digest
def fetch(folder):
    os.makedirs(folder, exist_ok=True)
    for name, (prefix, digest) in FILES.items():
        path = os.path.join(folder, name + '.dll')
        if os.path.exists(path):
            with open(path, 'rb') as f:
                if valid(f.read(), digest): continue
        print('Telechargement de %s.dll' % name, flush=True)
        try:
            with urllib.request.urlopen(BASE + prefix + '_' + name + '.dll', timeout=60) as r: data = r.read()
        except OSError as e: sys.exit('%s.dll : telechargement impossible (%s)' % (name, e))
        if not valid(data, digest): sys.exit('%s.dll : le fichier recu n\'est pas celui attendu' % name)
        with open(path, 'wb') as f: f.write(data)
if __name__ == '__main__':
    if len(sys.argv) != 2: sys.exit(__doc__)
    fetch(sys.argv[1])
