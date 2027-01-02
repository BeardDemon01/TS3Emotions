#!/usr/bin/env python3
"""Dessine les icones des attirances (page du CAS et de la fenetre en jeu). Necessite Pillow et la police Noto Color Emoji (licence OFL)."""
import math, os
from PIL import Image, ImageDraw, ImageFont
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
def hair(c):   # pastille de couleur, avec quelques meches
    im = new(S); m = Image.new('L', (S, S), 0); ImageDraw.Draw(m).ellipse((S*.03, S*.03, S*.97, S*.97), fill=255)
    e = Image.new('RGBA', (S, S), rgb(c)); d = ImageDraw.Draw(e)
    for i in range(-2, 9):
        pts = [(S*(i*.15 + .10*math.sin(t*.42)), S*t/14) for t in range(15)]
        d.line(pts, fill=dark(c, .72) if i % 2 else tuple(min(255, int(v*1.0 + 38)) for v in rgb(c)[:3]) + (255,), width=int(.035*S), joint='curve')
    im.paste(e, (0, 0), m); ImageDraw.Draw(im).ellipse((S*.03, S*.03, S*.97, S*.97), outline=dark(c, .55), width=int(.045*S))
    return im
def eye(c):    # un iris : la couleur d'abord
    im = new(S); d = ImageDraw.Draw(im); r = lambda k, f: d.ellipse((S*(.5-k), S*(.5-k), S*(.5+k), S*(.5+k)), fill=f)
    r(.47, dark(c, .5)); r(.425, rgb(c))
    for i in range(28):
        t = 2*math.pi*i/28; d.line([(S*(.5+.2*math.cos(t)), S*(.5+.2*math.sin(t))), (S*(.5+.40*math.cos(t)), S*(.5+.40*math.sin(t)))], fill=dark(c, .78), width=int(.018*S))
    r(.19, (20, 18, 28, 255)); d.ellipse((S*.56, S*.22, S*.72, S*.38), fill=(255, 255, 255, 235))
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
def plumbob():   # laisser le jeu decider : le cristal du jeu, pour ne pas le confondre avec le de du hasard
    im = new(S); d = ImageDraw.Draw(im); P = lambda *p: [(S*x, S*y) for x, y in p]
    for x0, x1, a, b in ((.20, .40, 0x7BE04A, 0x3FA32A), (.40, .62, 0xA8F573, 0x57C238), (.62, .80, 0x5CC93A, 0x2F8A20)):
        d.polygon(P((.5, .02), (x0, .46), (x1, .50)), fill=rgb(a)); d.polygon(P((.5, .98), (x0, .46), (x1, .50)), fill=rgb(b))
    d.line(P((.5, .02), (.20, .46), (.5, .98), (.80, .50), (.5, .02)), fill=(28, 90, 30, 255), width=int(.03*S), joint='curve')
    return im
def none():
    im = new(S); ImageDraw.Draw(im).rounded_rectangle((S*.28, S*.45, S*.72, S*.55), int(.05*S), fill=(120, 140, 180, 255)); return im
def more():   # page suivante
    im = new(S); ImageDraw.Draw(im).line([(S*.34, S*.18), (S*.66, S*.5), (S*.34, S*.82)], fill=(68, 79, 170, 255), width=int(.13*S), joint='curve'); return im
def heart(im, c, broken):
    n = im.width; d = ImageDraw.Draw(im)
    def shape(k, f): d.polygon([(n*.5 + n*k*16*math.sin(t)**3, n*.47 - n*k*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in [i*math.pi/60 for i in range(120)]], fill=f)
    shape(.029, (255, 255, 255, 255)); shape(.022, c)
    if broken: d.line([(n*.52, n*.20), (n*.42, n*.42), (n*.58, n*.55), (n*.48, n*.85)], fill=(255, 255, 255, 255), width=int(n*.09), joint='curve')
    return im
def box(w, h, radius, rim, edge, top, bottom):   # cadre arrondi, en taille reelle
    im = Image.new('RGBA', (w*K, h*K), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 0, w*K-1, h*K-1), radius*K, fill=rim); d.rounded_rectangle((K, K, w*K-K-1, h*K-K-1), (radius-1)*K, fill=edge)
    g = Image.new('RGBA', im.size); q = ImageDraw.Draw(g)
    for y in range(h*K): t = y/(h*K); q.line((0, y, w*K, y), fill=tuple(int(a+(b-a)*t) for a, b in zip(top, bottom)) + (255,))
    m = Image.new('L', im.size, 0); ImageDraw.Draw(m).rounded_rectangle((3*K, 3*K, (w-3)*K-1, (h-3)*K-1), (radius-2)*K, fill=255); im.paste(g, (0, 0), m)
    return im
LIGHT = ((122, 158, 205, 255), (206, 228, 250, 255), (246, 251, 255), (222, 239, 255))   # comme les favoris du jeu
ON = ((28, 60, 140, 255), (255, 200, 70, 255), (255, 250, 225), (255, 236, 176))         # choix en cours
def slot(on=False): return box(SLOT, SLOT, 6, *(ON if on else LIGHT))
def pair(a, b):
    im = new(S*2); im.alpha_composite(emoji(a).resize((int(S*1.25),)*2), (0, int(S*.12))); im.alpha_composite(emoji(b).resize((int(S*1.05),)*2), (int(S*.95), int(S*.85))); return im
def tab(on):   # memes couleurs que les trois onglets du jeu
    w, h = 36*K, 38*K; im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); m = Image.new('L', (w, h), 0)
    ImageDraw.Draw(im).rounded_rectangle((0, 0, w+9*K, h-1), 6*K, fill=(28, 52, 100, 255)); ImageDraw.Draw(m).rounded_rectangle((int(1.2*K), int(1.2*K), w+9*K, h-int(1.2*K)-1), 5*K, fill=255)
    stops = [(202, 253, 255), (140, 196, 240), (136, 183, 237)] if on else [(154, 212, 255), (108, 154, 248), (92, 131, 217)]
    g = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(g)
    for x in range(w):
        t = x/w*2; i = min(int(t), 1); d.line((x, 0, x, h), fill=tuple(int(a+(b-a)*(t-i)) for a, b in zip(stops[i], stops[i+1])) + (255,))
    im.paste(g, (0, 0), m); d = ImageDraw.Draw(im); c = (255, 255, 255, 255) if on else (0, 46, 116, 255); base = im.copy()
    X = lambda v: int(v*K)   # un aimant, et un petit coeur entre ses poles
    d.pieslice((X(8), X(12), X(28), X(32)), 0, 180, fill=c); d.rectangle((X(8), X(12), X(14), X(22)), fill=c); d.rectangle((X(22), X(12), X(28), X(22)), fill=c)
    hole = Image.new('L', (w, h), 0); q = ImageDraw.Draw(hole); q.pieslice((X(14), X(18), X(22), X(26)), 0, 180, fill=255); q.rectangle((X(14), X(12), X(22), X(22)), fill=255)
    for x in (8, 22): q.rectangle((X(x), X(16), X(x+6), X(17)), fill=255)
    im.paste(base, (0, 0), hole); n = 11*K
    ImageDraw.Draw(im).polygon([(X(18) + n*.028*16*math.sin(t)**3, X(10.5) - n*.028*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in [i*math.pi/60 for i in range(120)]], fill=c)
    return im
def panel(w=316, h=414): return box(w, h, 14, (22, 40, 88, 255), (74, 112, 186, 255), (166, 211, 255), (146, 197, 255))
def close():
    im = new(24*K); d = ImageDraw.Draw(im); d.ellipse((0, 0, 24*K-1, 24*K-1), fill=(20, 30, 74, 255)); d.ellipse((2*K, 2*K, 22*K, 22*K), fill=(52, 70, 140, 255))
    for a, b in (((8, 8), (16, 16)), ((16, 8), (8, 16))): d.line([(a[0]*K, a[1]*K), (b[0]*K, b[1]*K)], fill=(235, 244, 255, 255), width=int(2.8*K))
    return im
def put(name, im, w, h): im.resize((w, h), Image.LANCZOS).save(os.path.join(OUT, 'emotionsts3_' + name + '.png'), optimize=True)
def save(name, im, size): im.resize((size, size), Image.LANCZOS).save(os.path.join(OUT, 'emotionsts3_' + name + '.png'))

if __name__ == '__main__':
    for i in range(38):
        im = emoji(EMOJI[i]) if i in EMOJI else hair(HAIR[i]) if i in HAIR else eye(EYES[i]) if i in EYES else body(i == 1)
        save('taste_%d' % i, im, ICON)
    save('taste_none', none(), ICON); save('orient_0', plumbob(), ICON)
    for i in range(1, 5): save('orient_%d' % i, gender(i), ICON)
    save('taste_custom', emoji('💘'), ICON); save('taste_more', more(), ICON); save('group_5', emoji('🧩'), 22)
    save('slot', slot(), SLOT); save('slot_on', slot(True), SLOT)
    for i, e in enumerate((hair(HAIR[14]), eye(EYES[19]), emoji('👗'), emoji('😄'), emoji('🏆'))): save('group_%d' % i, e, 22)
    put('group', box(44, 28, 6, *LIGHT), 44, 28); put('group_on', box(44, 28, 6, *ON), 44, 28)
    save('dice', emoji('🎲'), 22)
    save('love_0', pair('❤️', '🔥'), ICON); save('love_1', emoji('❤️'), ICON); save('love_2', emoji('🔥'), ICON)
    put('tab', tab(False), 36, 38); put('tab_on', tab(True), 36, 38); put('panel', panel(), 316, 414); put('close', close(), 24, 24)
    save('badge_like', heart(new(BADGE*K), (226, 48, 92, 255), False), BADGE); save('badge_off', heart(new(BADGE*K), (92, 98, 120, 255), True), BADGE)
    for name, w in (('line', 268), ('line_off', 144), ('line_orient', 108)):
        line = Image.new('RGBA', (w, 3), (0, 0, 0, 0)); d = ImageDraw.Draw(line)
        d.line((0, 0, w, 0), fill=(104, 140, 196, 255)); d.line((0, 1, w, 1), fill=(190, 218, 250, 255)); line.save(os.path.join(OUT, 'emotionsts3_' + name + '.png'))
