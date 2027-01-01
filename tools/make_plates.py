#!/usr/bin/env python3
"""Dessine les plaques du panneau (une par emotion et par niveau), dans le style du panneau des Sims 3. Necessite Pillow."""
import os
from PIL import Image, ImageDraw
from make_icons import C, OUT, rgb, mix
W, H, K = 96, 30, 8

def plate(e, level):
    base = rgb(C[e]) if e else (176, 214, 240)
    im = Image.new('RGBA', (W*K, H*K), (0, 0, 0, 0))
    def layer(inset, radius, top, bottom):
        box = (int(inset*K), int(inset*K), int((W-inset)*K)-1, int((H-inset)*K)-1)
        m = Image.new('L', im.size, 0); ImageDraw.Draw(m).rounded_rectangle(box, radius*K, fill=255)
        g = Image.new('RGBA', im.size); d = ImageDraw.Draw(g)
        for y in range(box[1], box[3]+1): d.line((0, y, W*K, y), fill=mix(top, bottom, (y-box[1])/(box[3]-box[1])) + (255,))
        im.paste(g, (0, 0), m)
    layer(0, 7, (40, 62, 112), (46, 75, 125))                    # contour bleu nuit du panneau
    layer(1.6, 5.6, (186, 238, 246), (130, 184, 206))            # biseau clair du panneau
    layer(3.4, 4.2, mix(base, (30, 45, 90), 0.45), mix(base, (30, 45, 90), 0.15))   # bord creuse, comme l'horloge
    layer(4.2, 3.6, mix(base, (255, 255, 255), 0.62), mix(base, (255, 255, 255), 0.28))
    gloss = Image.new('RGBA', im.size, (0, 0, 0, 0))
    ImageDraw.Draw(gloss).rounded_rectangle((int(5.5*K), int(5*K), int((W-5.5)*K), int(13*K)), 3*K, fill=(255, 255, 255, 60))
    im.alpha_composite(gloss)
    if e:
        d = ImageDraw.Draw(im)
        for i in range(3):
            x, y, r = (W/2 + (i-1)*7)*K, 23*K, 1.9*K
            d.ellipse((x-r, y-r, x+r, y+r), fill=(28, 44, 85, 255) if i < level else mix(base, (255, 255, 255), 0.75) + (255,))
    return im.resize((W, H), Image.LANCZOS)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for e in range(len(C)):
        for l in (1, 2, 3) if e else (1,): plate(e, l).save(os.path.join(OUT, 'emotionsts3_plate_%d_%d.png' % (e, l)))
    Image.new('RGBA', (16, 16), (0, 0, 0, 0)).save(os.path.join(OUT, 'emotionsts3_empty.png'))
