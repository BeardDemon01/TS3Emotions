#!/usr/bin/env python3
"""Dessine les icones des attirances (section du CAS). Necessite Pillow et la police Noto Color Emoji (licence OFL)."""
import math, os
from PIL import Image, ImageChops, ImageDraw, ImageFont
from make_icons import OUT
FONT = '/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf'
SLOT, ICON, BADGE, K = 44, 32, 16, 8   # taille reelle en jeu ; dessine en x8 puis reduit
S = ICON * K
EMOJI = {0: '💪', 3: '😄', 4: '💡', 5: '🎨', 6: '😈', 7: '🤗', 8: '✨', 9: '🍳', 10: '🎯', 11: '🙈', 12: '😘', 24: '🧔', 25: '👓', 26: '💎',
         27: '💄', 28: '👗', 29: '🎸', 30: '🌳', 31: '🧹', 32: '⭐', 33: '💰', 34: '💼', 35: '👻', 36: '🍕', 37: '😠'}
HAIR = {13: 0xEBC766, 14: 0x7A4A2A, 15: 0x2A2730, 16: 0xC8501E, 17: 0xC9CDD4, 18: 0xE45FC0}
EYES = {19: 0x3D8FE0, 20: 0x43A657, 21: 0x7B4A24, 22: 0x8C98A6, 23: 0xB04AE0}
INK = (28, 44, 85, 255)
rgb = lambda c: ((c >> 16) & 255, (c >> 8) & 255, c & 255, 255)
dark = lambda c, t=0.7: tuple(int(v * t) for v in rgb(c)[:3]) + (255,)

def new(size): return Image.new('RGBA', (size, size), (0, 0, 0, 0))
def emoji(text):
    im = Image.new('RGBA', (136, 128), (0, 0, 0, 0))
    ImageDraw.Draw(im).text((0, 0), text, font=ImageFont.truetype(FONT, 109), embedded_color=True)
    im = im.crop(im.getbbox()); side = max(im.size); out = new(side)
    out.paste(im, ((side - im.width) // 2, (side - im.height) // 2))
    return out
def hair(c):
    im = new(S); d = ImageDraw.Draw(im); p = lambda *v: tuple(int(x * S) for x in v)
    d.ellipse(p(.10, .04, .90, .80), fill=rgb(c)); d.rounded_rectangle(p(.10, .40, .90, .95), int(.12*S), fill=rgb(c))
    d.ellipse(p(.27, .24, .73, .82), fill=(247, 214, 186, 255))
    d.pieslice(p(.20, .10, .80, .62), 180, 360, fill=rgb(c)); d.polygon([p(.24, .34), p(.76, .34), p(.66, .46), p(.44, .36), p(.27, .50)], fill=rgb(c))
    d.arc(p(.18, .10, .82, .74), 205, 300, fill=dark(c, 1.25 if c == 0x2A2730 else .82), width=int(.035*S))
    return im
def eye(c):
    im = new(S); d = ImageDraw.Draw(im); m = Image.new('L', (S, S), 0); q = ImageDraw.Draw(m)
    a = Image.new('L', (S, S), 0); ImageDraw.Draw(a).ellipse((int(-.06*S), int(.20*S), int(1.06*S), int(1.32*S)), fill=255)
    q.ellipse((int(-.06*S), int(-.32*S), int(1.06*S), int(.80*S)), fill=255)

    m = ImageChops.multiply(m, a); e = new(S); d = ImageDraw.Draw(e); d.rectangle((0, 0, S, S), fill=(255, 255, 255, 255))
    r = lambda k, f: d.ellipse((S*(.5-k), S*(.5-k), S*(.5+k), S*(.5+k)), fill=f)
    r(.27, dark(c, .6)); r(.24, rgb(c)); r(.11, (20, 18, 28, 255)); d.ellipse((S*.54, S*.32, S*.66, S*.44), fill=(255, 255, 255, 255))
    im.paste(e, (0, 0), m); d = ImageDraw.Draw(im); d.arc((int(-.06*S), int(.20*S), int(1.06*S), int(1.32*S)), 200, 340, fill=INK, width=int(.06*S))
    return im
def body(wide):
    im = new(S); d = ImageDraw.Draw(im); w = .30 if wide else .15; f = (70, 120, 200, 255)
    d.ellipse((S*.39, S*.03, S*.61, S*.25), fill=f)
    d.ellipse((S*(.5-w*.85), S*.28, S*(.5+w*.85), S*.62), fill=f); d.ellipse((S*(.5-w), S*.42, S*(.5+w), S*.82), fill=f)
    for s in (-1, 1): d.rounded_rectangle((S*(.5+s*w*.5-.065), S*.68, S*(.5+s*w*.5+.065), S*.98), int(.06*S), fill=f)
    return im
def gender(kind):
    im = new(S); d = ImageDraw.Draw(im); w = int(.085*S); blue, pink = (40, 110, 200, 255), (214, 70, 140, 255)
    def ring(x, y, r, c): d.ellipse((S*(x-r), S*(y-r), S*(x+r), S*(y+r)), outline=c, width=w)
    def seg(c, *p): d.line([(S*x, S*y) for x, y in p], fill=c, width=w, joint='curve')
    def man(x, y, r, c): k = r*.70; seg(c, (x+k, y-k), (x+k+.21, y-k-.21)); seg(c, (x+k+.03, y-k-.21), (x+k+.23, y-k-.21), (x+k+.23, y-k-.01)); ring(x, y, r, c)
    def woman(x, y, r, c): seg(c, (x, y+r-.02), (x, y+r+.32)); seg(c, (x-.13, y+r+.17), (x+.13, y+r+.17)); ring(x, y, r, c)
    if kind == 1: man(.40, .60, .27, blue)
    if kind == 2: woman(.5, .33, .25, pink)
    if kind == 3: woman(.33, .46, .19, pink); man(.57, .46, .19, blue)
    if kind == 4: ring(.5, .5, .33, (110, 122, 150, 255)); seg((110, 122, 150, 255), (.27, .73), (.73, .27))
    return im
def none():
    im = new(S); ImageDraw.Draw(im).rounded_rectangle((S*.28, S*.45, S*.72, S*.55), int(.05*S), fill=(120, 140, 180, 255)); return im
def heart(im, c, broken):
    n = im.width; d = ImageDraw.Draw(im)
    def shape(k, f): d.polygon([(n*.5 + n*k*16*math.sin(t)**3, n*.47 - n*k*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in [i*math.pi/60 for i in range(120)]], fill=f)
    shape(.029, (255, 255, 255, 255)); shape(.022, c)
    if broken: d.line([(n*.52, n*.20), (n*.42, n*.42), (n*.58, n*.55), (n*.48, n*.85)], fill=(255, 255, 255, 255), width=int(n*.09), joint='curve')
    return im
def slot():   # carre clair, comme les favoris du jeu
    n = SLOT*K; im = new(n); d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 0, n-1, n-1), 6*K, fill=(122, 158, 205, 255)); d.rounded_rectangle((K, K, n-K-1, n-K-1), 5*K, fill=(206, 228, 250, 255))
    g = new(n); q = ImageDraw.Draw(g)
    for y in range(n): t = y/n; q.line((0, y, n, y), fill=(int(246-24*t), int(251-12*t), 255, 255))
    m = Image.new('L', (n, n), 0); ImageDraw.Draw(m).rounded_rectangle((3*K, 3*K, n-3*K-1, n-3*K-1), 4*K, fill=255); im.paste(g, (0, 0), m)
    return im
def save(name, im, size): im.resize((size, size), Image.LANCZOS).save(os.path.join(OUT, 'emotionsts3_' + name + '.png'))

if __name__ == '__main__':
    for i in range(38):
        im = emoji(EMOJI[i]) if i in EMOJI else hair(HAIR[i]) if i in HAIR else eye(EYES[i]) if i in EYES else body(i == 1)
        save('taste_%d' % i, im, ICON)
    save('taste_none', none(), ICON); save('orient_0', emoji('🎲'), ICON)
    for i in range(1, 5): save('orient_%d' % i, gender(i), ICON)
    save('slot', slot(), SLOT)
    save('badge_like', heart(new(BADGE*K), (226, 48, 92, 255), False), BADGE); save('badge_off', heart(new(BADGE*K), (92, 98, 120, 255), True), BADGE)
    line = Image.new('RGBA', (268, 3), (0, 0, 0, 0)); d = ImageDraw.Draw(line)
    d.line((0, 0, 268, 0), fill=(104, 140, 196, 255)); d.line((0, 1, 268, 1), fill=(190, 218, 250, 255)); line.save(os.path.join(OUT, 'emotionsts3_line.png'))
