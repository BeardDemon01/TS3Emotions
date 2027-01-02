#!/usr/bin/env python3
"""Dessine la fenêtre des réglages : cadre, boutons, cases, boutons ronds, trait. Nécessite Pillow."""
import math, os
from PIL import Image, ImageDraw, ImageFilter
from make_icons import OUT
K = 8
INK = (4, 28, 140, 255)          # bleu des coches du jeu

def new(w, h=None): return Image.new('RGBA', (w * K, (h or w) * K), (0, 0, 0, 0))
def box(*v): return tuple(x * K for x in v)
def save(name, im): im.resize((im.width // K, im.height // K), Image.LANCZOS).save(os.path.join(OUT, 'emotionsts3_opt_' + name + '.png'), optimize=True)

def fade(im, area, radius, top, bottom):
    g = Image.new('RGBA', im.size); d = ImageDraw.Draw(g); y0, y1 = area[1], area[3]
    for y in range(y0, y1): t = (y - y0) / (y1 - y0); d.line((0, y, im.width, y), fill=tuple(int(p + (q - p) * t) for p, q in zip(top, bottom)) + (255,))
    m = Image.new('L', im.size, 0); ImageDraw.Draw(m).rounded_rectangle(area, radius * K, fill=255); im.paste(g, (0, 0), m)

def panel(w=610, h=578):    # le cadre des options du jeu : bord sombre, fond clair, page plus foncée
    im = new(w, h); d = ImageDraw.Draw(im)
    d.rounded_rectangle(box(0, 0, w, h), 20 * K, fill=(28, 52, 104, 255))
    fade(im, box(2, 2, w - 2, h - 2), 18, (66, 104, 176), (42, 70, 136))
    fade(im, box(7, 6, w - 7, h - 8), 15, (150, 205, 245), (140, 178, 238))
    d.rounded_rectangle(box(18, 42, w - 18, h - 56), 9 * K, fill=(40, 76, 160, 255))
    fade(im, box(19, 43, w - 19, h - 57), 8, (145, 187, 238), (107, 131, 186))
    return im

def round_button(n, mark):
    im = new(n); d = ImageDraw.Draw(im); d.ellipse(box(0, 0, n, n), fill=(24, 46, 100, 255)); d.ellipse(box(1.5, 1.5, n - 1.5, n - 1.5), fill=(190, 228, 250, 255))
    fade(im, box(3, 3, n - 3, n - 3), (n - 6) / 2, (92, 178, 232), (40, 92, 176)); mark(ImageDraw.Draw(im)); return im
def cross(d):
    for p in ((9, 9, 19, 19), (19, 9, 9, 19)): d.line(box(*p), fill=(240, 250, 255, 255), width=3 * K)
def minus(d): d.line(box(8, 13, 18, 13), fill=(240, 250, 255, 255), width=3 * K)
def plus(d): minus(d); d.line(box(13, 8, 13, 18), fill=(240, 250, 255, 255), width=3 * K)
def arrow(d, way): d.polygon([((14 + way * x) * K, y * K) for x, y in ((6, 14), (-4, 8), (-4, 20))], fill=(240, 250, 255, 255))
def tick(d): d.polygon([(x * K, y * K) for x, y in ((10, 22), (14.5, 18), (19, 23), (29, 10), (33, 13), (19.5, 32))], fill=(240, 250, 255, 255))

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
    save('panel', panel()); save('cancel', round_button(28, cross)); save('ok', round_button(42, tick)); save('check', well(False)); save('minus', round_button(26, minus)); save('plus', round_button(26, plus)); save('prev', round_button(28, lambda d: arrow(d, -1))); save('next', round_button(28, lambda d: arrow(d, 1))); save('check_on', check()); save('radio', well(True)); save('radio_on', radio())
    line = Image.new('RGBA', (542, 3), (0x43, 0x61, 0xBF, 255)); ImageDraw.Draw(line).line((1, 1, 540, 1), fill=(0x88, 0xAE, 0xE2, 255))
    line.save(os.path.join(OUT, 'emotionsts3_opt_line.png'), optimize=True)
