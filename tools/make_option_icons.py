#!/usr/bin/env python3
"""Dessine l'onglet « Émotions » de la fenêtre Options : icône, cases, boutons ronds, trait. Nécessite Pillow."""
import math, os
from PIL import Image, ImageDraw, ImageFilter
from make_icons import OUT
K = 8
INK = (4, 28, 140, 255)          # bleu des coches du jeu

def new(w, h=None): return Image.new('RGBA', (w * K, (h or w) * K), (0, 0, 0, 0))
def box(*v): return tuple(x * K for x in v)
def save(name, im): im.resize((im.width // K, im.height // K), Image.LANCZOS).save(os.path.join(OUT, 'emotionsts3_opt_' + name + '.png'), optimize=True)

def icon():     # blanche : le jeu teinte lui-même les icônes de ses onglets
    im = new(32); cut = Image.new('L', im.size, 0)
    ImageDraw.Draw(im).ellipse(box(3, 3, 29, 29), fill=(255, 255, 255, 255))
    d = ImageDraw.Draw(cut)
    for x in (11.5, 20.5): d.ellipse(box(x - 2, 9.5, x + 2, 15), fill=255)
    d.chord(box(8.5, 11, 23.5, 25.5), 12, 168, fill=255)
    im.paste((0, 0, 0, 0), (0, 0), cut)
    return im

def well(round_):   # le creux clair des cases du jeu : ombre en haut, blanc bleuté au centre
    im = new(26); area = box(2, 4, 22, 24)
    def shape(d, a, fill): d.ellipse(a, fill=fill) if round_ else d.rounded_rectangle(a, 5 * K, fill=fill)
    shape(ImageDraw.Draw(im), area, (92, 116, 158, 255))
    inner = Image.new('L', im.size, 0); shape(ImageDraw.Draw(inner), box(3.2, 6, 21, 23.4), 255)
    mask = Image.new('L', im.size, 0); shape(ImageDraw.Draw(mask), area, 255)
    inner = inner.filter(ImageFilter.GaussianBlur(1.1 * K))
    light = Image.new('RGBA', im.size, (232, 252, 255, 255))
    full = Image.composite(light, im, inner); full.putalpha(mask)
    return full

def check():
    im = well(False)
    ImageDraw.Draw(im).polygon([(x * K, y * K) for x, y in ((5, 13), (8.5, 10.8), (11.3, 14.2), (19.5, 3.2), (24.5, 1), (24, 5.5), (12, 20.5))], fill=INK)
    return im

def radio():
    im = well(True); ImageDraw.Draw(im).ellipse(box(7, 9, 17, 19), fill=INK); return im

if __name__ == '__main__':
    save('icon', icon()); save('check', well(False)); save('check_on', check()); save('radio', well(True)); save('radio_on', radio())
    line = Image.new('RGBA', (562, 3), (0x43, 0x61, 0xBF, 255)); ImageDraw.Draw(line).line((1, 1, 560, 1), fill=(0x88, 0xAE, 0xE2, 255))
    line.save(os.path.join(OUT, 'emotionsts3_opt_line.png'), optimize=True)
