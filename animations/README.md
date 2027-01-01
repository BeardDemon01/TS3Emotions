# Animations des activités en solo

Une animation par activité, créées entièrement pour ce mod : aucun mouvement du jeu n'y est repris. Les sons sont cités par leur nom et restent ceux du jeu de base.

- `a_EmotionsTS3_Alone<numéro>_x.clip` : animation de l'activité `Alone<numéro>` (textes dans `strings/`), déjà compressée (RefPack). `tools/make_package.py` les met dans le package.
- Pour les ados et plus : le squelette des enfants est différent.
- `outil/choregraphies.py` : les poses clés. `outil/bruits.py` : les sons. `outil/gestes.py` : calcule les animations. `outil/paquet.py` : les compresse. `outil/groupes.py` : les montre en GIF. `outil/controle.py` : signale une main dans la tête ou un mouvement trop brusque.
- `gestes.py` a besoin de [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer) et du squelette du jeu, qui ne sont pas dans ce dépôt.
