#!/usr/bin/env python3
"""Dessine la fenêtre du caractère : cadre, jauges, icônes des cinq valeurs et des traits. Dessins originaux. Nécessite Pillow."""
import math, os
from PIL import Image, ImageDraw
from make_icons import OUT
from make_option_icons import K, new, box, fade
W, H = 500, 566                  # comme GrowthWindow.cs
GAUGE, ICON, TRAIT = 92, 46, 30
STEPS = 20                       # de chaque côté de zéro, comme GrowthWindow.cs
GOOD, BAD, TRACK = (96, 186, 42), (232, 104, 62), (132, 152, 190)
TINT = [(126, 87, 194), (38, 132, 196), (226, 74, 122), (20, 150, 136), (224, 142, 28)]
INK = (28, 44, 85, 255)
white = (255, 255, 255, 255)
dark = lambda c, t=.68: tuple(int(v * t) for v in c[:3]) + (255,)
light = lambda c, t=.45: tuple(int(v + (255 - v) * t) for v in c[:3]) + (255,)

def save(name, im, scale=K): im.resize((im.width // scale, im.height // scale), Image.LANCZOS).save(os.path.join(OUT, 'emotionsts3_growth_' + name + '.png'), optimize=True)

def heart(d, cx, cy, k, fill, edge, w):
    p = [(cx + k * 16 * math.sin(t) ** 3, cy - k * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in [i * math.pi / 60 for i in range(120)]]
    d.polygon(p, fill=fill); d.line(p + p[:2], fill=edge, width=w, joint='curve')

def glyph(i, s):                 # s : côté en pixels dessinés
    im = Image.new('RGBA', (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); c = TINT[i]; e = dark(c); w = max(2, int(s * .045))
    P = lambda *p: [(x * s, y * s) for x, y in p]
    B = lambda *v: tuple(x * s for x in v)
    if i == 0:                   # un nœud papillon
        for m in (1, -1):
            pts = P(*[(.5 + m * x, y) for x, y in ((.06, .44), (.40, .22), (.46, .30), (.46, .70), (.40, .78), (.06, .56))])
            d.polygon(pts, fill=c + (255,)); d.line(pts + pts[:1], fill=e, width=w, joint='curve')
            d.line(P((.5 + m * .14, .47), (.5 + m * .32, .40)), fill=e, width=w); d.line(P((.5 + m * .14, .53), (.5 + m * .32, .60)), fill=e, width=w)
        d.rounded_rectangle(B(.39, .37, .61, .63), .07 * s, fill=light(c), outline=e, width=w)
    elif i == 1:                 # une liste cochée
        d.rounded_rectangle(B(.16, .14, .84, .94), .09 * s, fill=c + (255,), outline=e, width=w)
        d.rounded_rectangle(B(.25, .25, .75, .85), .03 * s, fill=white)
        d.rounded_rectangle(B(.34, .05, .66, .23), .06 * s, fill=light(c), outline=e, width=w)
        for y in (.38, .55, .72):
            d.line(P((.30, y), (.35, y + .05), (.43, y - .06)), fill=GOOD + (255,), width=int(w * 1.3), joint='curve'); d.line(P((.50, y), (.69, y)), fill=(150, 166, 196, 255), width=w)
    elif i == 2:                 # un cœur qui en abrite un autre
        heart(d, .5 * s, .47 * s, .0285 * s, c + (255,), e, w); heart(d, .5 * s, .47 * s, .0135 * s, (255, 226, 234, 255), (255, 226, 234, 255), 1)
    elif i == 3:                 # des galets en équilibre
        for x0, y0, x1, y1, t in ((.10, .68, .90, .94, 0), (.20, .45, .78, .70, .25), (.34, .25, .70, .47, .45), (.42, .08, .62, .27, .62)):
            d.ellipse(B(x0, y0, x1, y1), fill=light(c, t) if t else c + (255,), outline=e, width=w)
    else:                        # deux bulles qui se rejoignent
        d.polygon(P((.16, .55), (.14, .86), (.38, .64)), fill=e); d.polygon(P((.84, .68), (.88, .96), (.60, .78)), fill=dark(TINT[1]))
        d.ellipse(B(.04, .12, .66, .70), fill=c + (255,), outline=e, width=w)
        over = Image.new('RGBA', im.size, (0, 0, 0, 0)); o = ImageDraw.Draw(over)
        o.ellipse(B(.34, .28, .96, .86), fill=TINT[1] + (255,), outline=dark(TINT[1]), width=w); im.alpha_composite(over)
        a = Image.new('L', im.size, 0); ImageDraw.Draw(a).ellipse(B(.04, .12, .66, .70), fill=255)
        b = Image.new('L', im.size, 0); ImageDraw.Draw(b).ellipse(B(.34, .28, .96, .86), fill=255)
        both = Image.composite(a, Image.new('L', im.size, 0), b); im.paste(Image.new('RGBA', im.size, white), (0, 0), both)
        d = ImageDraw.Draw(im); d.line(P((.41, .49), (.48, .57), (.60, .41)), fill=GOOD + (255,), width=int(w * 1.7), joint='curve')
    return im

def band(d, r, w, a, b, fill):   # un arc aux bouts ronds ; 90 = en bas
    n = GAUGE * K / 2; a, b = sorted((a, b))
    d.arc((n - r, n - r, n + r, n + r), a, b, fill=fill, width=w)
    for t in (a, b):
        x, y = n + (r - w / 2) * math.cos(math.radians(t)), n + (r - w / 2) * math.sin(math.radians(t)); d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=fill)

def gauge(step):                 # zéro en bas ; le bon côté monte à droite, le mauvais à gauche
    im = new(GAUGE); d = ImageDraw.Draw(im); r, w, n, span = 44 * K, 9 * K, GAUGE * K / 2, 148
    band(d, r + K, w + 2 * K, 90 - span, 90 + span, (58, 84, 140, 255)); band(d, r, w, 90 - span, 90 + span, TRACK + (255,))
    if step: band(d, r, w, 90, 90 - span * step / STEPS, (GOOD if step > 0 else BAD) + (255,))
    for side in (-1, 1):         # repère du trait, à mi-chemin
        t = math.radians(90 - side * span / 2); d.line([(n + q * math.cos(t), n + q * math.sin(t)) for q in (r - w - K, r + K)], fill=white, width=2 * K)
    d.line((n, n + r - w - K, n, n + r + K), fill=INK, width=2 * K)
    d.ellipse((n - 31 * K, n - 31 * K, n + 31 * K, n + 31 * K), fill=(236, 245, 255, 255), outline=(150, 178, 222, 255), width=K)
    return im

def trait(i, high):
    im = new(TRAIT); d = ImageDraw.Draw(im); c = (255, 206, 70) if high else (186, 192, 206)
    d.rounded_rectangle(box(0, 0, TRAIT, TRAIT), 8 * K, fill=dark(c, .72)); d.rounded_rectangle(box(1.5, 1.5, TRAIT - 1.5, TRAIT - 1.5), 6.5 * K, fill=light(c, .35))
    g = glyph(i, 22 * K); im.alpha_composite(g, (4 * K, 4 * K))
    if not high: d = ImageDraw.Draw(im); d.ellipse(box(19, 19, 30, 30), fill=BAD + (255,), outline=white, width=K); d.line(box(21.5, 24.5, 27.5, 24.5), fill=white, width=2 * K)
    return im

def sprout(d, cx, top, h):       # une jeune pousse : le caractère grandit
    c, leaf = (255, 255, 255, 235), (255, 255, 255, 235); b = top + h
    d.line([(cx * K + 3 * K * math.sin(t / 6), (b - h * .72 * t / 20) * K) for t in range(21)], fill=c, width=5 * K, joint='curve')
    for s, y, l in ((-1, b - h * .42, 30), (1, b - h * .56, 34), (-1, b - h * .74, 22), (1, b - h * .76, 20)):
        p = [(cx + s * l * t / 20, y - l * .62 * t / 20 - 9 * math.sin(math.pi * t / 20)) for t in range(21)] + [(cx + s * l * t / 20, y - l * .62 * t / 20 + 7 * math.sin(math.pi * t / 20)) for t in range(20, -1, -1)]
        d.polygon([(x * K, v * K) for x, v in p], fill=leaf)
    d.chord(box(cx - 34, b - 9, cx + 34, b + 13), 180, 360, fill=c)

def panel():
    im = new(W, H); d = ImageDraw.Draw(im)
    d.rounded_rectangle(box(0, 0, W, H), 20 * K, fill=(28, 52, 104, 255))
    fade(im, box(2, 2, W - 2, H - 2), 18, (66, 104, 176), (42, 70, 136))
    fade(im, box(7, 6, W - 7, H - 8), 15, (150, 205, 245), (140, 178, 238))
    d.rounded_rectangle(box(16, 42, W - 16, H - 18), 9 * K, fill=(40, 76, 160, 255))
    fade(im, box(17, 43, W - 17, H - 19), 8, (176, 210, 246), (150, 182, 228))
    rays = Image.new('RGBA', im.size, (0, 0, 0, 0)); r = ImageDraw.Draw(rays); cx, cy = 250 * K, 236 * K
    for i in range(16):
        t = 2 * math.pi * i / 16; r.polygon([(cx, cy), (cx + 700 * K * math.cos(t - .07), cy + 700 * K * math.sin(t - .07)), (cx + 700 * K * math.cos(t + .07), cy + 700 * K * math.sin(t + .07))], fill=(255, 255, 255, 46))
    page = Image.new('L', im.size, 0); ImageDraw.Draw(page).rectangle(box(17, 43, W - 17, 396), fill=255)
    im = Image.composite(Image.alpha_composite(im, rays), im, page); d = ImageDraw.Draw(im)
    sprout(d, 250, 192, 88)
    d.rectangle(box(17, 396, W - 17, 424), fill=(92, 128, 196, 255))
    return im

if __name__ == '__main__':
    save('panel', panel())
    for i in range(5):
        save('value_%d' % i, glyph(i, ICON * K)); save('high_%d' % i, trait(i, True)); save('low_%d' % i, trait(i, False))
    for s in range(-STEPS, STEPS + 1): save('gauge_%d' % (s + STEPS), gauge(s))
