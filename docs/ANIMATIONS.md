# Animations des Sims 4

Un outil à part crée un package d'animations pour EmotionsTS3, à partir des jeux installés sur ton ordinateur. Tes Sims jouent alors 47 animations d'émotion des Sims 4, avec leurs voix, en alternance avec les gestes des Sims 3. Sans lui, le mod marche normalement.

## Il te faut
- Les Sims 3 et Les Sims 4 installés sur le même ordinateur.
- EmotionsTS3 0.16.0 ou plus récent.

## Lancer l'outil
1. Télécharge-le depuis les [releases](https://github.com/BeardDemon01/TS3Emotions/releases) : `EmotionsTS3-Animations.exe` pour Windows, `EmotionsTS3-Animations-Linux` pour Linux. Il n'y a rien d'autre à installer.
2. Ferme Les Sims 3, puis lance l'outil. Sous Windows, double-clique dessus. Sous Linux, ouvre un terminal dans le dossier du fichier :
   ```
   chmod +x EmotionsTS3-Animations-Linux
   ./EmotionsTS3-Animations-Linux
   ```
3. Une fenêtre s'ouvre. L'outil cherche les deux jeux et ton dossier Mods. S'il ne trouve pas un jeu, choisis son dossier avec « Parcourir ».
4. Clique sur « Créer les animations ». Cela prend en général moins de deux minutes.

Il écrit `EmotionsTS3_Animations.package` (environ 27 Mo) dans `Mods/Packages`, ou dans le dossier de ton choix. Si `EmotionsTS3.package` est déjà dans ce dossier, tu peux cocher la case pour mettre les animations dedans et n'avoir qu'un seul fichier. Il faut alors relancer l'outil après chaque mise à jour du mod.

Windows peut afficher un avertissement, car le programme n'est pas signé. Le code est dans [outil-animations](../outil-animations).

## À savoir
- L'outil ne modifie aucun des deux jeux et n'envoie rien.
- Il ne contient aucun fichier d'EA. Le package qu'il crée, si : garde-le pour toi, ne le partage pas.
- L'accord d'utilisation d'EA n'autorise pas l'extraction de ses fichiers. À toi de décider si tu l'utilises.
- Près du corps, les mains suivent la corpulence du Sim et l'épaisseur de ses vêtements. Quelques tenues, surtout certaines créations de joueurs, placent mal leurs repères : les mains peuvent alors les traverser.
- Seuls les ados et les adultes jouent ces animations.
- Pour les retirer, supprime `EmotionsTS3_Animations.package`. Si elles sont dans le mod, remplace `EmotionsTS3.package` par celui de la release.

## Avec Python
`python3 outil-animations/emotions_animations.py` fait la même chose, avec Python 3.9 ou plus récent, `numpy` et `tkinter` (`python3-tk` sous Linux). Avec des options, tout se passe dans le terminal : `--sims3`, `--sims4`, `--output`, `--merge`, `--yes`, `--lang`, `--terminal`.

L'outil utilise une partie de [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer), de XSauroxPlayer (licence MIT).
