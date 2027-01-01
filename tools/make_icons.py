#!/usr/bin/env python3
"""Dessine les 78 icones (26 emotions x 3 niveaux). Dessins originaux. Necessite Pillow."""
import math, os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'icons')
C = [None, 0x8BD450, 0x6FA8F5, 0xF5923E, 0xF578B4, 0x9A86EA, 0x4FCFC4, 0xF9CF45, 0xEB5545, 0xA3AAB3, 0xBE9BD8, 0xF2AE8C, 0x5B86CF, 0x7C6BA6, 0xD98A4A, 0xB3B45C,
     0xE0366B, 0xFF8FA3, 0x6FAE4E, 0xB5568F, 0xFFB37A,
     0xB8860B, 0xB08968, 0x2FA8D8, 0xA8E0C0, 0x7A5C61, 0x4A6A7C]
S, W, INK = 432, 255, (52, 46, 66, 255)   # dessine en x8 puis reduit a 54
rgb = lambda c: ((c >> 16) & 255, (c >> 8) & 255, c & 255)
mix = lambda a, b, t: tuple(int(x + (y - x) * t) for x, y in zip(a, b))
WHITE = (255, 255, 255, 255)

def eyes(d, y=178, r=17, dx=58):
    for s in (-1, 1): d.ellipse((216 + s*dx - r, y - r*1.25, 216 + s*dx + r, y + r*1.25), fill=INK)
def face(d): d.ellipse((92, 62, 340, 310), fill=WHITE)
def line(d, pts, w=20, fill=INK):
    d.line(pts, fill=fill, width=w, joint='curve')
    for x, y in (pts[0], pts[-1]): d.ellipse((x-w/2, y-w/2, x+w/2, y+w/2), fill=fill)
def arc(cx, cy, rx, ry, a, b, n=40):
    return [(cx + rx*math.cos(math.radians(a+(b-a)*i/n)), cy + ry*math.sin(math.radians(a+(b-a)*i/n))) for i in range(n+1)]

def glyph(d, e):
    if e == 1: face(d); eyes(d); line(d, arc(216, 205, 68, 58, 15, 165))
    elif e == 2:
        d.polygon([(216 + r*math.sin(math.pi*i/5), 192 - r*math.cos(math.pi*i/5)) for i in range(10) for r in ((138, 62)[i % 2],)], fill=WHITE)
    elif e == 3: d.polygon([(250, 48), (118, 212), (200, 212), (172, 328), (314, 152), (228, 152)], fill=WHITE)
    elif e == 4:
        p = [(216 + 8.4*16*math.sin(t)**3, 180 - 8.4*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in [i*math.pi/60 for i in range(120)]]
        d.polygon(p, fill=WHITE)
    elif e == 5:
        for r, f in ((130, WHITE), (96, None), (62, WHITE), (28, None)):
            d.ellipse((216-r, 188-r, 216+r, 188+r), fill=f or rgb(C[5]) + (255,))
    elif e == 6:
        d.ellipse((126, 50, 306, 230), fill=WHITE); d.polygon([(158, 200), (274, 200), (254, 258), (178, 258)], fill=WHITE)
        for y in (272, 298): d.rounded_rectangle((180, y, 252, y+16), 8, fill=WHITE)
        line(d, [(186, 150), (204, 178), (216, 150), (228, 178), (246, 150)], 11, rgb(C[6]) + (255,))
    elif e == 7:
        face(d); d.ellipse((142, 158, 176, 200), fill=INK); line(d, [(250, 182), (296, 172)], 18)
        d.chord((150, 160, 282, 284), 8, 172, fill=INK); d.ellipse((196, 240, 254, 296), fill=(240, 110, 120, 255))
    elif e == 8:
        face(d); eyes(d, 196); line(d, [(122, 132), (192, 164)]); line(d, [(310, 132), (240, 164)]); line(d, arc(216, 282, 58, 40, 200, 340))
    elif e == 9:
        face(d)
        for s in (-1, 1): d.chord((216+s*58-26, 152, 216+s*58+26, 204), 0, 180, fill=INK); line(d, [(216+s*58-30, 178), (216+s*58+30, 178)], 12)
        line(d, [(160, 250), (262, 250)])
    elif e == 10:
        line(d, [(216 + (8+i*0.72)*math.cos(i/9), 188 + (8+i*0.72)*math.sin(i/9)) for i in range(170)], 24, WHITE)
    elif e == 11:
        face(d); eyes(d, 172, 14)
        for s in (-1, 1): d.ellipse((216+s*78-30, 204, 216+s*78+30, 240), fill=(245, 130, 130, 255))
        line(d, [(178, 262), (198, 252), (216, 262), (234, 252), (254, 262)], 15)
    elif e == 12:
        d.ellipse((130, 140, 302, 312), fill=WHITE); d.polygon([(216, 44), (142, 188), (290, 188)], fill=WHITE)
        line(d, arc(216, 226, 54, 54, 100, 165), 16, rgb(C[12]) + (255,))
    elif e == 13:
        face(d)
        for s in (-1, 1): d.ellipse((216+s*56-34, 128, 216+s*56+34, 204), outline=INK, width=12); d.ellipse((216+s*56-9, 157, 216+s*56+9, 177), fill=INK)
        d.ellipse((186, 222, 246, 292), fill=INK)
    elif e == 14:
        for y in (108, 188, 268): line(d, [(96, y+22), (144, y-24), (192, y+22), (240, y-24), (288, y+22), (336, y-24)], 24, WHITE)
    elif e == 15:
        face(d); line(d, [(132, 164), (184, 182)], 18); line(d, [(300, 164), (248, 182)], 18)
        line(d, [(148, 250), (182, 232), (216, 254), (250, 232), (284, 250)], 18)

def heart(cx, cy, k):
    return [(cx + k*16*math.sin(t)**3, cy - k*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in [i*math.pi/60 for i in range(120)]]
def flame(cx, base, w, h):
    return [(cx + w*x, base - h*y) for x, y in ((0, 0), (-.34, .03), (-.5, .22), (-.47, .42), (-.3, .6), (-.26, .45), (-.12, .72), (.06, 1), (.1, .74), (.28, .58), (.44, .4), (.5, .22), (.34, .03))]
def adult(d, e):
    c = rgb(C[e]) + (255,)
    if e == 16: d.polygon(flame(216, 324, 236, 286), fill=WHITE); d.polygon(heart(216, 236, 4.2), fill=c)
    elif e == 17: d.polygon(heart(172, 168, 7), fill=WHITE); d.polygon(heart(282, 236, 5.4), fill=c); d.polygon(heart(282, 236, 4.4), fill=WHITE)
    elif e == 18:
        d.polygon([(60, 188), (140, 104), (216, 84), (292, 104), (372, 188), (292, 272), (216, 292), (140, 272)], fill=WHITE)
        d.ellipse((158, 130, 274, 246), fill=c); d.ellipse((190, 162, 242, 214), fill=INK)
    elif e == 19: d.polygon(heart(216, 184, 8.4), fill=WHITE); d.polygon(heart(216, 182, 6.2), fill=c)
    elif e == 20:
        face(d)
        for s in (-1, 1): line(d, arc(216+s*56, 184, 28, 20, 190, 350), 16); d.ellipse((216+s*82-24, 204, 216+s*82+24, 234), fill=(255, 150, 150, 255))
        line(d, arc(216, 214, 52, 42, 15, 165), 18)

def later(d, e):
    c = rgb(C[e]) + (255,)
    if e == 21:     # medaille et son ruban
        d.polygon([(136, 44), (200, 44), (236, 168), (172, 168)], fill=WHITE); d.polygon([(296, 44), (232, 44), (196, 168), (260, 168)], fill=(255, 232, 180, 255))
        d.ellipse((130, 132, 302, 304), fill=WHITE); d.ellipse((150, 152, 282, 284), fill=c)
        d.polygon([(216 + q*math.sin(math.pi*i/5), 220 - q*math.cos(math.pi*i/5)) for i in range(10) for q in ((52, 23)[i % 2],)], fill=WHITE)
    elif e == 22:   # photo ancienne
        d.polygon([(118, 84), (300, 54), (338, 284), (156, 314)], fill=WHITE); d.polygon([(142, 102), (286, 78), (310, 222), (166, 246)], fill=c)
        d.polygon(heart(226, 166, 3.6), fill=WHITE)
    elif e == 23:   # loupe
        line(d, [(262, 234), (322, 300)], 40, WHITE); d.ellipse((98, 58, 290, 250), fill=WHITE); d.ellipse((122, 82, 266, 226), fill=c)
        line(d, arc(194, 138, 30, 28, 180, 400) + [(196, 176)], 17, WHITE); d.ellipse((185, 190, 207, 212), fill=WHITE)
    elif e == 24:   # yeux fermes, un souffle
        face(d)
        for s in (-1, 1): line(d, arc(216+s*56, 166, 27, 20, 15, 165), 16)
        d.ellipse((192, 226, 228, 262), fill=INK)
        for y, x in ((230, 330), (262, 352)): line(d, [(262, y), (x, y+10)], 14, WHITE); line(d, [(262, y), (330, y+9)], 10)
    elif e == 25:   # regard fuyant, mains devant la bouche
        face(d)
        for s in (-1, 1): d.ellipse((216+s*56-30, 138, 216+s*56+30, 194), outline=INK, width=10); d.ellipse((216+s*56-24, 166, 216+s*56-4, 188), fill=INK)
        line(d, [(128, 118), (182, 100)], 15); line(d, [(304, 118), (250, 100)], 15); line(d, [(184, 252), (210, 244), (248, 256)], 16)
    elif e == 26:   # une silhouette, et la place vide a cote
        d.ellipse((120, 110, 200, 190), fill=WHITE); d.pieslice((88, 204, 232, 404), 180, 360, fill=WHITE)
        for a in range(0, 360, 45): line(d, arc(294, 150, 36, 36, a, a+18, 6), 9, WHITE)
        for a in range(180, 360, 30): line(d, arc(294, 304, 62, 90, a, a+14, 6), 9, WHITE)

def icon(e, level):
    base = rgb(C[e]); im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    grad = Image.new('RGBA', (S, S)); g = ImageDraw.Draw(grad)
    top, bottom = mix(base, (255, 255, 255), 0.18), mix(base, (0, 0, 0), 0.10 + 0.08*level)
    for y in range(S): g.line((0, y, S, y), fill=mix(top, bottom, y / S) + (255,))
    mask = Image.new('L', (S, S), 0); ImageDraw.Draw(mask).rounded_rectangle((8, 8, S-9, S-9), 84, fill=255)
    im.paste(grad, (0, 0), mask); d = ImageDraw.Draw(im); (glyph if e < 16 else adult if e < 21 else later)(d, e)
    for i in range(3):   # niveau : un a trois points pleins
        x = 216 + (i-1)*62; d.ellipse((x-20, 344, x+20, 384), fill=WHITE if i < level else mix(bottom, (0, 0, 0), 0.25) + (255,))
    return im.resize((54, 54), Image.LANCZOS)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    sheet = Image.new('RGBA', ((len(C)-1)*60+6, 3*60+6), (40, 60, 90, 255))
    for e in range(1, len(C)):
        for l in (1, 2, 3):
            im = icon(e, l); im.save(os.path.join(OUT, 'emotionsts3_%d_%d.png' % (e, l))); sheet.alpha_composite(im, ((e-1)*60+6, (l-1)*60+6))
    sheet.save('/tmp/sheet.png')
