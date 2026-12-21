"""Tiny integer-space drawing library. All artwork is generated from geometry here."""
from PIL import Image, ImageDraw
from functools import lru_cache
from math import hypot

@lru_cache(None)
def color(value):
    if isinstance(value, tuple):
        return value
    return tuple(bytes.fromhex(value)) + (255,)

def mix(a, b, t):
    t = min(1, max(t, 0))
    return tuple(round(v * (1-t) + u*t) for v, u in zip(color(a), color(b)))

class Canvas:
    def __init__(self, w, h, fill='00000000'):
        self.w, self.h = w, h
        self.im = Image.new('RGBA', (w, h), color(fill)[:4])
        self.draw = ImageDraw.Draw(self.im)

    def dot(self, c, x, y):
        self.draw.point((x, y), color(c)[:4])

    def rect(self, c, x, y, w, h):
        if w > 0 and h > 0:
            self.draw.rectangle((x, y, x+w-1, y+h-1), color(c)[:4])

    def poly(self, c, *pts):
        self.draw.polygon(pts, color(c)[:4])

    def line(self, c, *pts, width=1):
        self.draw.line(pts, fill=color(c)[:4], width=width)

    def oval(self, c, x, y, rx, ry):
        self.draw.ellipse((x-rx, y-ry, x+rx, y+ry), color(c)[:4])

    def glow(self, c, x, y, r, strength):
        px = self.im.load()
        for j in range(max(0, y-r), min(y+r+1, self.h)):
            for i in range(max(0, x-r), min(x+r+1, self.w)):
                dist = hypot(x-i, y-j)
                if dist < r:
                    px[i, j] = mix(px[i, j], c, strength*(1-dist/r)**2)[:4]

    def star(self, c, x, y, r):
        self.rect(c, x-r, y, 2*r+1, 1)
        self.rect(c, x, y-r, 1, 2*r+1)

    def gradient(self, stops):
        for (y, a), (yy, b) in zip(stops, stops[1:]):
            for k in range(y, yy):
                self.rect(mix(a, b, (k-y)/(yy-y)), 0, k, self.w, 1)

    def paste(self, obj, x, y):
        self.im.alpha_composite(obj.im, (x, y))
