#!/usr/bin/env python3
"""Dessine les halos places derriere le portrait (un par niveau), en blanc : le jeu les teinte a la couleur de l'emotion. Necessite Pillow."""
import os
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from make_icons import OUT
S, K = 160, 4   # taille en jeu (EmotionColors.kHaloSize), centre sur la tete

def halo(strength):
    m = Image.new('L', (S*K, S*K), 0)
    d = ImageDraw.Draw(m)
    def ellipse(x, y, rx, ry): d.ellipse(((x-rx)*K, (y-ry)*K, (x+rx)*K, (y+ry)*K), fill=255)
    ellipse(80, 80, 32, 40)      # tete et coiffure
    ellipse(80, 122, 40, 14)     # epaules
    m = m.filter(ImageFilter.GaussianBlur(11*K)).resize((S, S), Image.LANCZOS)
    # Rien au bord de l'image, sinon son cadre se verrait.
    edge = Image.new('L', (S, S), 0)
    edge.putdata([min(255, min(x, y, S-1-x, S-1-y) * 12) for y in range(S) for x in range(S)])
    alpha = ImageChops.multiply(m, edge).point(lambda a: int(a * strength))
    im = Image.new('RGBA', (S, S), (255, 255, 255, 0))   # blanc partout, meme la ou c'est transparent
    im.putalpha(alpha)
    return im

if __name__ == '__main__':
    for level, strength in enumerate((0.6, 0.8, 1.0), 1): halo(strength).save(os.path.join(OUT, 'emotionsts3_halo_%d.png' % level))
