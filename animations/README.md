# Animations des activités en solo

Une animation par activité, créées entièrement pour ce mod : aucun mouvement du jeu n'y est repris. Les sons sont cités par leur nom et restent ceux du jeu de base, sauf le cri dans l'oreiller (`cri.package`).

- `a_EmotionsTS3_Alone<numéro>_x.clip` : animation de l'activité `Alone<numéro>` (textes dans `strings/`), déjà compressée (RefPack). `tools/make_package.py` les met dans le package.
- `c_EmotionsTS3_Alone<numéro>_x.clip` : la même activité pour un enfant, dont le squelette est différent. Les numéros 29 à 36 n'en ont pas : ce sont des activités d'ados ou d'adultes.
- `a_EmotionsTS3_Alone60_x.clip` (et `c_`) : lire la lettre retrouvée (`src/Letters.cs`), et non une activité.
- `a_EmotionsTS3_Idle_<émotion>_x.clip` : l'attente debout des neuf émotions qui ont leur démarche. Le jeu les choisit lui-même parmi les siennes (`Idles`, `src/Attitudes.cs`).
- `a_EmotionsTS3_StairsUp_<allure>_x.clip` et `StairsDown` : le haut du corps dans les escaliers, pour les allures `Sad`, `Proud` et `Fast`. Ces clips n'ont ni jambes ni bassin : les pas restent ceux du jeu, calés sur les marches (`StairWalks`, `src/Attitudes.cs`).
- `a_EmotionsTS3_Walk_Sad_x.clip` : le haut du corps de la démarche triste à plat, par-dessus les pas ordinaires du jeu (`kSadPace`).
- `objets.package` : les objets tenus en main (formes, images et fichiers du jeu), dessinés pour ce mod. Leur point zéro est la main du Sim. `src/HandProps.cs` dit lesquels vont avec chaque activité ; l'animation contient un événement (900, 901...) à chaque changement, comme la lettre qui se déchire.
- `cri.package` : le cri étouffé de l'activité 1, pour les six voix d'adulte. C'est un cri du jeu de base (EA) dont les aigus ont été baissés, sous un nouveau nom : il ne remplace aucun son du jeu. Fabriqué par `outil/cri.py` et `outil/etouffe.py`.
- Vitesse des bras : `energy`, à la fin de `outil/choregraphies.py`, règle la vivacité de chaque activité (1 : comme le jeu ; plus : joie ou colère ; moins : calme ; 0 : aucun changement).
- Les objets en `Child...` de `objets.package` sont les mêmes, réduits à 75 % pour la main d'un enfant.
- Pour calculer les clips des enfants : `ENFANT=1 python3 outil/gestes.py ...`. La chorégraphie et les sons sont les mêmes, avec des voix d'enfant.
- `outil/choregraphies.py` : les poses clés. `outil/bruits.py` : les sons. `outil/gestes.py` : calcule les animations. `outil/attitudes.py` : les attentes et les escaliers, avec les mêmes poses clés. `outil/paquet.py` : les compresse. `outil/groupes.py` : les montre en GIF. `outil/objets.py` : les formes, les images et le plan des objets. `outil/fichiers.py` : écrit `objets.package`. `outil/zoom.py` et `outil/apercu.py` : les montrent de près. `outil/controle.py` : signale une main dans la tête ou un mouvement trop brusque. `outil/articule.py` : garde les poignets dans ce que font les animations du jeu, en tournant d'abord le coude. `outil/poignets.py` : mesure ces angles.
- `gestes.py` a besoin de [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer) et du squelette du jeu, qui ne sont pas dans ce dépôt.
