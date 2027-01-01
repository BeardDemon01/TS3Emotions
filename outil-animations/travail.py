"""Ce que fait l'outil, sans interface : lire les deux jeux, convertir, ecrire. Et tous ses textes."""
import locale, multiprocessing, os, struct, sys, time
import conversion, paquets, sons
from engine import pkg
from liste import ANIMATIONS
NAME, MOD = 'EmotionsTS3_Animations.package', 'EmotionsTS3.package'
MAX = 9                                            # comme Clips.kMax dans le mod

TEXTS = {
    'title': ('EmotionsTS3 : animations des Sims 4 pour les Sims 3', 'EmotionsTS3: Sims 4 animations for The Sims 3'),
    'about': ('Ce programme lit VOS jeux installés et crée un package pour votre usage personnel.\n'
              'Il ne modifie pas vos jeux et n\'envoie rien. Le package contient des animations et des voix d\'EA : ne le partagez pas.',
              'This program reads YOUR installed games and creates a package for your personal use.\n'
              'It does not change your games and sends nothing. The package contains EA animations and voices: do not share it.'),
    'found': ('Les Sims %d : %s', 'The Sims %d: %s'),
    'ask': ('Dossier des Sims %d introuvable. Glissez-le ici (ou collez son chemin), puis Entrée : ',
            'The Sims %d folder was not found. Drag it here (or paste its path), then press Enter: '),
    'wrong': ('Ce dossier ne contient pas Les Sims %d.', 'This folder does not contain The Sims %d.'),
    'reading': ('Lecture des Sims %d', 'Reading The Sims %d'),
    'sounds': ('Préparation des sons', 'Preparing the sounds'),
    'converting': ('Conversion des animations', 'Converting the animations'),
    'incomplete': ('Il manque des fichiers aux Sims %d dans %s. Réparez le jeu depuis Steam ou l\'application EA, puis recommencez.',
                   'The Sims %d in %s lacks some files. Repair the game from Steam or the EA app, then try again.'),
    'skipped': ('Absents de votre jeu, donc laissés de côté : %s', 'Not in your game, so left out: %s'),
    'merge': ('%s est dans votre dossier Mods.\nMettre les animations dedans, pour n\'avoir qu\'un seul fichier ? Il faudra relancer ce programme '
              'après chaque mise à jour du mod. [o/N] ',
              '%s is in your Mods folder.\nPut the animations inside it, to have a single file? You will have to run this program again '
              'after each update of the mod. [y/N] '),
    'busy': ('Impossible d\'écrire %s. Fermez Les Sims 3 et vérifiez la place sur le disque, puis recommencez.\n(%s)',
             'Could not write %s. Close The Sims 3 and check the disk space, then try again.\n(%s)'),
    'notmod': ('%s n\'est pas un package du mod.', '%s is not a package of the mod.'),
    'done': ('Terminé en %d s : %d animations, %d sons, %.0f Mo.\n%s', 'Done in %d s: %d animations, %d sounds, %.0f MB.\n%s'),
    'move': ('Copiez ce fichier dans Mods/Packages, à côté de %s.', 'Copy this file to Mods/Packages, next to %s.'),
    'twice': ('Vous pouvez supprimer %s : ses animations sont maintenant dans le mod.', 'You can delete %s: its animations are now in the mod.'),
    'double': ('Attention, ces fichiers contiennent aussi des animations de cet outil, et le jeu peut jouer les leurs : %s\nSupprimez-les, ou remplacez-les s\'il s\'agit du mod.',
               'Warning: these files also contain animations from this tool, and the game may play theirs: %s\nDelete them, or replace them if it is the mod.'),
    'need': ('Il faut EmotionsTS3 0.16.0 ou plus récent pour que vos Sims les jouent.', 'EmotionsTS3 0.16.0 or later is needed for your Sims to play them.'),
    'error': ('Erreur inattendue. Envoyez ce qui suit avec votre message :', 'Unexpected error. Please send what follows with your report:'),
    'step3': ('Dossier des Sims 3', 'The Sims 3 folder'),
    'step4': ('Dossier des Sims 4', 'The Sims 4 folder'),
    'folder': ('Où mettre le résultat', 'Where to put the result'),
    'browse': ('Parcourir...', 'Browse...'),
    'searching': ('Recherche de vos jeux...', 'Looking for your games...'),
    'ready': ('Prêt. Fermez Les Sims 3 avant de commencer.', 'Ready. Close The Sims 3 before you start.'),
    'choose': ('Indiquez les dossiers manquants avec « Parcourir ».', 'Use Browse to choose the missing folders.'),
    'inside': ('Mettre les animations dans %s, pour n\'avoir qu\'un seul fichier\n(à refaire après chaque mise à jour du mod)',
               'Put the animations inside %s, to have a single file\n(to do again after each update of the mod)'),
    'create': ('Créer les animations', 'Create the animations'),
    'cancel': ('Annuler', 'Cancel'),
    'cancelled': ('Annulé. Rien n\'a été écrit.', 'Cancelled. Nothing was written.'),
    'open': ('Ouvrir le dossier', 'Open the folder'),
    'end': ('\nEntrée pour fermer.', '\nPress Enter to close.'),
}


def french():
    if sys.platform == 'win32':
        import ctypes
        return ctypes.windll.kernel32.GetUserDefaultUILanguage() & 0x3FF == 0x0C
    return (os.environ.get('LC_ALL') or os.environ.get('LC_MESSAGES') or os.environ.get('LANG') or locale.getlocale()[0] or '').lower().startswith('fr')


LANG = 1


def speak(lang=None):
    global LANG
    LANG = 0 if (lang == 'fr' if lang else french()) else 1


def text(key, *values): return TEXTS[key][LANG] % values if values else TEXTS[key][LANG]


class Stop(Exception):
    """Un probleme que le joueur peut regler : seul son texte est montre."""


def load_rigs(rig3, rig4):
    global CONVERTER
    CONVERTER = conversion.Converter(rig3, rig4)


def convert(job): return job[2], CONVERTER.convert(*job)


def build(root3, root4, step, workers):
    """({cle: ressource} du package, noms absents). `step(quoi, fait, total)` suit l'avancement."""
    sims3 = paquets.Game(root3, [pkg.RIG, sons.AUDT, sons.SNR], lambda k, n: step(text('reading', 3), k, n))
    sims4 = paquets.Game(root4, [pkg.RIG, pkg.CLIP, sons.PROPS, sons.SNR], lambda k, n: step(text('reading', 4), k, n))
    rigs = [g.get(pkg.RIG, conversion.AURIG) for g in (sims3, sims4)]
    for which, root, rig in ((3, root3, rigs[0]), (4, root4, rigs[1])):
        if rig is None: raise Stop(text('incomplete', which, root))
    try: sounds = sons.Sounds(sims3, sims4)
    except LookupError: raise Stop(text('incomplete', 3, root3))
    jobs, missing = [], []
    for k, (emotion, clips) in enumerate(ANIMATIONS.items()):
        step(text('sounds'), k, len(ANIMATIONS)); n = 0
        for source, tone in clips:
            data = sims4.get(pkg.CLIP, pkg.fnv64(source))
            if data is None: missing.append(source); continue
            n += 1                                 # le mod s'arrete au premier numero qui manque
            if n <= MAX: jobs.append((data, source, 'a_EmotionsTS3_%s_%d_x' % (emotion, n), sounds.events(data, tone)))
    if not jobs: raise Stop(text('incomplete', 4, root4))
    sounds.pillow()
    load_rigs(*rigs)                               # une erreur ici s'affiche ; dans un processus du Pool, elle tournerait sans fin
    res, worst = {}, 0
    step(text('converting'), 0, len(jobs))
    with multiprocessing.get_context('spawn').Pool(min(workers, len(jobs)), load_rigs, rigs) as pool:
        for k, (name, (clip, gap)) in enumerate(pool.imap(convert, jobs)):
            res[pkg.CLIP, 0, pkg.clip_instance(name)] = clip; worst = max(worst, gap); step(text('converting'), k + 1, len(jobs))
    if worst > 0.02: raise ValueError('ecart de %.1f cm avec les Sims 4' % (100 * worst))
    res.update(sounds.resources)
    return {k: (d, len(d), 0) for k, d in res.items()}, missing + sounds.missing


def mod_in(folder):
    """Le package du mod dans ce dossier, ou None."""
    path = os.path.join(folder, MOD)
    return path if os.path.isfile(path) else None


def doubles(out, keys):
    """Les autres packages du dossier Mods qui ont deja une de ces animations."""
    folder = os.path.dirname(out); found = []
    if os.path.basename(folder).lower() != 'packages': return found
    for r, _, names in os.walk(folder):
        for n in names:
            path = os.path.join(r, n)
            if not n.lower().endswith('.package') or os.path.abspath(path) == out: continue
            try: e = paquets.index(path)
            except (OSError, ValueError, LookupError, struct.error): continue
            if e is not None and any((int(t), int(g), int(i)) in keys for t, g, i in zip(*e[:3]) if t == pkg.CLIP): found.append(path)
    return sorted(found)


def create(root3, root4, folder, merge, step, workers=0):
    """Cree le package dans `folder`, ou met les animations dans `merge`. Rend (fichier ecrit, texte du bilan)."""
    start, kept = time.time(), {}
    if merge:                                      # verifie avant la conversion, qui est longue
        try: kept = paquets.stored(merge)
        except (OSError, ValueError, LookupError, struct.error): raise Stop(text('notmod', merge))
        if not any(t == 0x073FAA07 for t, _, _ in kept): raise Stop(text('notmod', merge))               # S3SA : le code du mod
    made, missing = build(root3, root4, step, workers or max(1, min(8, (os.cpu_count() or 2) - 1)))
    out = os.path.abspath(merge or os.path.join(folder, NAME))
    try: os.makedirs(os.path.dirname(out), exist_ok=True); paquets.write(out, {**kept, **made})
    except OSError as e: raise Stop(text('busy', out, e))
    lines = [text('done', time.time() - start, sum(k[0] == pkg.CLIP for k in made), sum(k[0] == sons.AUDT for k in made), os.path.getsize(out) / 1e6, out)]
    if missing: lines.append(text('skipped', ', '.join(missing)))
    others = doubles(out, {k for k in made if k[0] == pkg.CLIP})
    if merge and os.path.isfile(os.path.join(os.path.dirname(out), NAME)): lines.append(text('twice', NAME))
    others = [p for p in others if not (merge and os.path.basename(p) == NAME and os.path.dirname(p) == os.path.dirname(out))]
    if others: lines.append(text('double', ', '.join(others)))
    if os.path.basename(os.path.dirname(out)).lower() != 'packages': lines.append(text('move', MOD))
    return out, '\n'.join(lines + [text('need')])
