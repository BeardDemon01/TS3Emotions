#!/usr/bin/env python3
"""Cree EmotionsTS3_Animations.package a partir des Sims 3 et des Sims 4 installes sur cet ordinateur.

Sans option, ouvre une fenetre. Avec des options, ou sans affichage, tout se passe dans le terminal.
Le programme ne modifie aucun des deux jeux et n'envoie rien.
"""
import argparse, multiprocessing, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, 'ts3renderer')]
import dossiers, travail
from travail import Stop, text


def ask_game(which, given):
    root = dossiers.game_root(given, which) if given else dossiers.find_game(which)
    if given and not root: raise Stop(text('wrong', which))
    while not root:
        root = dossiers.game_root(input(text('ask', which)), which)
        if not root: print(text('wrong', which))
    print(text('found', which, root))
    return root


def terminal(a):
    shown = []
    def step(what, done, total):
        if shown and shown[-1] != what: print()
        shown.append(what); print('\r%s : %d %%   ' % (what, 100 * done // max(total, 1)), end='', flush=True)
    try:
        print(text('title') + '\n\n' + text('about') + '\n')
        root3, root4 = ask_game(3, a.sims3), ask_game(4, a.sims4)
        folder, merge = a.output or dossiers.find_mods(root3) or os.getcwd(), a.merge
        if not merge and not a.yes and not a.output and travail.mod_in(folder):
            if input('\n' + text('merge', travail.MOD)).strip().lower()[:1] in ('o', 'y'): merge = travail.mod_in(folder)
        print(); print('\n\n' + travail.create(root3, root4, folder, merge, step, a.workers)[1]); return 0
    except Stop as e: print('\n%s' % e)
    except (KeyboardInterrupt, EOFError): print()
    except Exception:
        import traceback
        print('\n' + text('error')); traceback.print_exc()
    return 1


def main():
    a = argparse.ArgumentParser(description=travail.TEXTS['title'][1])
    a.add_argument('--sims3', metavar='DIR', help='The Sims 3 folder'); a.add_argument('--sims4', metavar='DIR', help='The Sims 4 folder')
    a.add_argument('--output', metavar='DIR', help='where to write the package (default: Mods/Packages, else the current folder)')
    a.add_argument('--merge', metavar='FILE', help='put the animations inside this EmotionsTS3.package instead')
    a.add_argument('--yes', action='store_true', help='ask nothing'); a.add_argument('--lang', choices=('fr', 'en'))
    a.add_argument('--workers', type=int, default=0, help='number of processes'); a.add_argument('--terminal', action='store_true', help='no window')
    a = a.parse_args(); travail.speak(a.lang)
    if not any((a.sims3, a.sims4, a.output, a.merge, a.yes, a.terminal)):
        try:
            import fenetre
            return fenetre.main()
        except ImportError: pass                                                 # Python sans tkinter
        except Exception as e:
            if type(e).__name__ != 'TclError': raise                             # TclError : pas d'affichage
    return terminal(a)


if __name__ == '__main__':
    multiprocessing.freeze_support()
    for s in (sys.stdout, sys.stderr):
        if s and hasattr(s, 'reconfigure'): s.reconfigure(encoding='utf-8', errors='replace')
    sys.exit(main())
