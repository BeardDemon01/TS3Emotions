#!/usr/bin/env python3
"""Dessine le coin des actions d'emotion du menu circulaire (gauche et droite), en blanc : le jeu le teinte. Necessite Pillow."""
import os
from PIL import Image, ImageChops, ImageDraw
from make_icons import OUT
S, K, R = 16, 8, 8   # taille en jeu (ActionCorners.kSize), echelle de dessin, arrondi des boutons du jeu (9) moins le pixel de bord

def corner():
    def triangle(leg): # coin en haut a gauche
        m = Image.new('L', (S*K, S*K), 0)
        ImageDraw.Draw(m).polygon([(0, 0), (leg*K, 0), (0, leg*K)], fill=255)
        return m
    rounded = Image.new('L', (S*K, S*K), 0)
    ImageDraw.Draw(rounded).rounded_rectangle((0, 0, 3*S*K, 3*S*K), R*K, fill=255)
    shade = Image.new('L', (S*K, S*K), 90)           # trait sombre, pour detacher les emotions bleues du bouton bleu
    shade.paste(255, (0, 0), triangle(14))
    im = Image.merge('RGBA', (shade, shade, shade, ImageChops.multiply(rounded, triangle(16))))
    return im.resize((S, S), Image.LANCZOS)

if __name__ == '__main__':
    im = corner()
    im.save(os.path.join(OUT, 'emotionsts3_corner_left.png'))
    im.transpose(Image.Transpose.FLIP_LEFT_RIGHT).save(os.path.join(OUT, 'emotionsts3_corner_right.png'))
