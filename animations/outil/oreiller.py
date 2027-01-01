#!/usr/bin/env python3
"""Le geste 1 avec le cri etouffe que fabrique l'outil des animations : oreiller.py <TS3Renderer> <reference-ts3.zip> <dossier de sortie>"""
import os, sys
import bruits, gestes
if __name__ == '__main__':
    g = gestes.Rig(os.path.abspath(sys.argv[1]), sys.argv[2]); c = gestes.every()[1]; Q, T = gestes.build(g, c['pose'], c['length'])
    bruits.SONS[1] = [(t, 'vo_EmotionsTS3_pillowA' if s == 'vo_fire_panic_lpaA' else s) for t, s in bruits.SONS[1]]
    name = 'a_EmotionsTS3_Alone1_pillow_x'
    with open(os.path.join(sys.argv[3], name + '.clip'), 'wb') as f: f.write(g.write(name, Q, T))
