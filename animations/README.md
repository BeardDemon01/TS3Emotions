# Animations des activités en solo

Une animation par activité, créées entièrement pour ce mod : aucun mouvement du jeu n'y est repris. Les sons sont cités par leur nom et restent ceux du jeu de base.

- `a_EmotionsTS3_Alone<numéro>_x.clip` : animation de l'activité `Alone<numéro>` (textes dans `strings/`), déjà compressée (RefPack). `tools/make_package.py` les met dans le package.
- `objets.package` : les objets tenus en main (formes, images et fichiers du jeu), dessinés pour ce mod. Leur point zéro est la main du Sim. `src/HandProps.cs` dit lesquels vont avec chaque activité ; l'animation contient un événement (900, 901...) à chaque changement, comme la lettre qui se déchire.
- Pour les ados et plus : le squelette des enfants est différent.
- `outil/choregraphies.py` : les poses clés. `outil/bruits.py` : les sons. `outil/gestes.py` : calcule les animations. `outil/paquet.py` : les compresse. `outil/groupes.py` : les montre en GIF. `outil/objets.py` : les formes, les images et le plan des objets. `outil/fichiers.py` : écrit `objets.package`. `outil/zoom.py` et `outil/apercu.py` : les montrent de près. `outil/controle.py` : signale une main dans la tête ou un mouvement trop brusque.
- `gestes.py` a besoin de [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer) et du squelette du jeu, qui ne sont pas dans ce dépôt.
