#!/usr/bin/env python3
"""Lance les cas de Extremes.cs, et les compare a une autre version du mod sur la meme machine.

Usage : python3 comparer.py <taille> <new.exe> [base.exe]
Echec : une verification ratee, ou un cas nettement plus lent ou plus gourmand que la base.
Une sauvegarde plus grosse n'est qu'un avertissement : une nouveaute peut avoir besoin de place.
"""
import os, subprocess, sys
RUNS = 4                      # en alternance, et le meilleur de chacun : les machines de GitHub sont irregulieres
SLOWER, SLOWER_MS = 1.5, 40   # il faut depasser les deux, en proportion et en valeur
HEAVIER, HEAVIER_KB = 1.5, 1024
BIGGER = 1.25

def run(exe, size, show):
    p = subprocess.run(['mono', '--debug', exe, size], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    measures = {}
    for line in p.stdout.splitlines():
        if line.startswith('MESURE '):
            _, name, ms, kept, save = line.split()
            measures[name] = (float(ms), int(kept), int(save))
        elif show or p.returncode: print(line)
    return p.returncode, measures

def best(a, b): return {n: tuple(map(min, v, a.get(n, v))) for n, v in b.items()}

def judge(new, old):
    """Renvoie (echecs, avertissements)."""
    failed, warned = [], []
    for name, (ms, kept, save) in new.items():
        if name not in old: continue
        ms0, kept0, save0 = old[name]
        if ms > ms0 * SLOWER and ms - ms0 > SLOWER_MS: failed.append('%s : %.0f ms au lieu de %.0f' % (name, ms, ms0))
        if kept > kept0 * HEAVIER and kept - kept0 > HEAVIER_KB: failed.append('%s : %d Ko gardes en memoire au lieu de %d' % (name, kept, kept0))
        if save > save0 * BIGGER: warned.append('%s : sauvegarde de %d Ko au lieu de %d' % (name, save // 1024, save0 // 1024))
    return failed, warned

def table(new, old):
    rows = ['| Cas | Temps | Mémoire gardée | Sauvegarde |', '|---|---|---|---|']
    for name, now in new.items():
        before = old.get(name)
        cells = [(f + (' (avant : ' + f + ')' if before else '')) % ((now[i], before[i]) if before else now[i]) for i, f in ((0, '%.0f ms'), (1, '%d Ko'))]
        cells.append('%d Ko' % (now[2] // 1024) + (' (avant : %d Ko)' % (before[2] // 1024) if before else ''))
        rows.append('| ' + ' | '.join([name] + cells) + ' |')
    return '\n'.join(rows)

def main(argv):
    if len(argv) not in (3, 4): sys.exit(__doc__)
    size, new_exe, base_exe = argv[1], argv[2], argv[3] if len(argv) == 4 else None
    status, new = run(new_exe, size, True)
    old = {}
    if status: sys.exit(1)
    if base_exe:
        for i in range(RUNS):
            code, measures = run(base_exe, size, False)
            if code: print('::warning::La version de base echoue elle-meme a ces cas.')
            old = best(old, measures)
            if i + 1 < RUNS: new = best(new, run(new_exe, size, False)[1])
    text = table(new, old)
    print(text)
    if os.environ.get('GITHUB_STEP_SUMMARY'):
        with open(os.environ['GITHUB_STEP_SUMMARY'], 'a', encoding='utf-8') as f:
            f.write('### Cas extrêmes\n\nMesures du banc, sous Mono : elles comparent deux versions, elles ne disent pas le temps réel en jeu.\n\n' + text + '\n')
    failed, warned = judge(new, old)
    for w in warned: print('::warning::' + w)
    for f in failed: print('ECHEC ' + f)
    if old and not failed: print('OK    ni plus lent, ni plus gourmand que la base')
    sys.exit(1 if failed else 0)

if __name__ == '__main__': main(sys.argv)
