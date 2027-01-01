# Sims 4 animations

A separate tool creates an animation package for EmotionsTS3 from the games installed on your computer. Your Sims then play 47 emotion animations from The Sims 4, with their voices, alternating with the Sims 3 gestures. Without it, the mod works as usual.

## What you need
- The Sims 3 and The Sims 4 installed on the same computer.
- EmotionsTS3 0.16.0 or later.

## Running the tool
1. Download it from the [releases](https://github.com/BeardDemon01/TS3Emotions/releases): `EmotionsTS3-Animations.exe` for Windows, `EmotionsTS3-Animations-Linux` for Linux. There is nothing else to install.
2. Close The Sims 3, then start the tool. On Windows, double-click it. On Linux, open a terminal in the folder that holds the file:
   ```
   chmod +x EmotionsTS3-Animations-Linux
   ./EmotionsTS3-Animations-Linux
   ```
3. A window opens. The tool looks for both games and your Mods folder. If it cannot find a game, choose its folder with Browse.
4. Click "Create the animations". It usually takes less than two minutes.

It writes `EmotionsTS3_Animations.package` (about 27 MB) to `Mods/Packages`, or to the folder of your choice. If `EmotionsTS3.package` is already in that folder, you can tick the box to put the animations inside it and have a single file. You then have to run the tool again after each update of the mod.

Windows may show a warning, because the program is not signed. The code is in [outil-animations](../outil-animations).

## Good to know
- The tool does not change either game and sends nothing.
- It contains no EA files. The package it creates does: keep it to yourself and do not share it.
- EA's user agreement does not allow extracting its files. Whether to use the tool is your decision.
- Near the body, the hands follow the Sim's body shape and the thickness of their clothes. A few outfits, mostly custom content, have misplaced markers, so hands may still go through them.
- Only teens and adults play these animations.
- To remove them, delete `EmotionsTS3_Animations.package`. If they are inside the mod, replace `EmotionsTS3.package` with the one from the release.

## With Python
`python3 outil-animations/emotions_animations.py` does the same, with Python 3.9 or later, `numpy` and `tkinter` (`python3-tk` on Linux). With options, everything happens in the terminal: `--sims3`, `--sims4`, `--output`, `--merge`, `--yes`, `--lang`, `--terminal`.

The tool uses part of [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer) by XSauroxPlayer (MIT licence).
