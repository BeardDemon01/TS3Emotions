"""Trouve les deux jeux et le dossier Mods du joueur, sous Windows et Linux (Steam, Heroic, Lutris, Wine)."""
import glob, os, re, sys
HOME = os.path.expanduser('~')
PROOF = {3: ('GameData', 'Shared', 'Packages', 'FullBuild0.package'), 4: ('Data', 'Client', 'ClientFullBuild0.package')}


def game_root(path, which):
    """Le dossier du jeu a partir d'un chemin donne par le joueur : lui-meme, un sous-dossier proche ou un parent."""
    path = os.path.abspath(os.path.expanduser(path.strip().strip('\'"')))
    if not os.path.isdir(path): return None
    proof = PROOF[which]
    for p in [path] + [os.path.join(path, n) for n in ('The Sims %d' % which, 'Les Sims %d' % which, 'Los Sims %d' % which)]:
        if os.path.isfile(os.path.join(p, *proof)): return p
    for deep in ('*', os.path.join('*', '*')):
        found = sorted(glob.glob(os.path.join(glob.escape(path), deep, *proof)))
        if found: return found[0][:-len(os.path.join(*proof)) - 1]
    up = path
    for _ in range(4):
        up = os.path.dirname(up)
        if os.path.isfile(os.path.join(up, *proof)): return up
    return None


def registry(which):
    keys = {3: [r'SOFTWARE\WOW6432Node\Sims\The Sims 3', r'SOFTWARE\Sims\The Sims 3', r'SOFTWARE\WOW6432Node\Sims(Steam)\The Sims 3'],
            4: [r'SOFTWARE\Maxis\The Sims 4', r'SOFTWARE\WOW6432Node\Maxis\The Sims 4']}[which]
    try: import winreg
    except ImportError: return []
    out = []
    for k in keys:
        try:
            with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, k) as h: out.append(winreg.QueryValueEx(h, 'Install Dir')[0])
        except OSError: pass
    return out


def steam_libraries():
    roots = [os.path.join(HOME, p) for p in ('.steam/steam', '.local/share/Steam', '.var/app/com.valvesoftware.Steam/.local/share/Steam')]
    roots += [os.path.join(os.environ.get(v, 'C:\\'), 'Steam') for v in ('ProgramFiles(x86)', 'ProgramFiles')] if sys.platform == 'win32' else []
    out = []
    for r in roots:
        out.append(os.path.join(r, 'steamapps'))
        try:
            with open(os.path.join(r, 'steamapps', 'libraryfolders.vdf'), encoding='utf-8', errors='replace') as f:
                for p in re.findall(r'"path"\s+"([^"]+)"', f.read()):
                    p = p.replace('\\\\', '\\'); out += [os.path.join(p, 'steamapps'), p]
        except OSError: pass
    return out


def find_game(which):
    places = registry(which)
    for lib in steam_libraries(): places += glob.glob(os.path.join(glob.escape(lib), 'common', '*Sims* %d*' % which))
    bases = [os.environ.get(v) for v in ('ProgramFiles', 'ProgramFiles(x86)')] + [os.path.join(HOME, 'Games'), os.path.join(HOME, 'Games', 'Heroic')]
    for b in filter(None, bases):
        for mid in ('', 'EA Games', 'Electronic Arts', 'Origin Games'): places += glob.glob(os.path.join(glob.escape(b), mid, '*Sims* %d*' % which))
    for prefix in wine_prefixes():
        for mid in ('EA Games', 'Electronic Arts', 'Origin Games'):
            places += glob.glob(os.path.join(glob.escape(prefix), 'drive_c', 'Program Files*', mid, '*Sims* %d*' % which))
    return next((r for r in (game_root(p, which) for p in places if p and os.path.isdir(p)) if r), None)


def wine_prefixes(game=''):
    out = []
    if sys.platform == 'win32': return out
    libs = steam_libraries()
    if os.sep + 'common' + os.sep in game: libs.insert(0, game.split(os.sep + 'common' + os.sep)[0])
    for lib in libs: out += sorted(glob.glob(os.path.join(glob.escape(lib), 'compatdata', '*', 'pfx')))
    # jamais de recherche recursive ici : dans un prefixe, dosdevices/z: mene a tout le disque
    roots = [os.path.join(HOME, '.wine')] + sorted(glob.glob(os.path.join(HOME, 'Games', '*')))
    for deep in ('*', '*/*', '*/*/*'): roots += sorted(glob.glob(os.path.join(HOME, 'Games', 'Heroic', 'Prefixes', deep)))
    return list(dict.fromkeys(out + [p for r in roots for p in (r, os.path.join(r, 'pfx')) if os.path.isdir(os.path.join(p, 'drive_c'))]))


def find_mods(game):
    """Le dossier Mods/Packages des Sims 3 du joueur, ou None."""
    homes = [HOME, os.path.join(HOME, 'OneDrive')]
    if 'drive_c' in game: homes += glob.glob(os.path.join(glob.escape(game.split('drive_c')[0]), 'drive_c', 'users', '*'))
    for p in wine_prefixes(game): homes += glob.glob(os.path.join(glob.escape(p), 'drive_c', 'users', '*'))
    found = []
    for h in homes: found += glob.glob(os.path.join(glob.escape(h), '*', 'Electronic Arts', '*Sims 3', 'Mods', 'Packages'))
    found = [p for p in dict.fromkeys(os.path.realpath(p) for p in found) if os.path.isdir(p)]
    return max(found, key=os.path.getmtime) if found else None
