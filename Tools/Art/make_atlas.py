"""Rebuild the checked-in, point-sampled RGBA atlas from original pixel art."""
from pathlib import Path
from PIL import Image
import argparse
import re
from actors import keeper, bramble, moth, warden, app_icon
from emblems import relics, pickup
from world import valley, crossing
from glyphs import LATIN, glyph

ROOT = Path(__file__).resolve().parents[2] / 'Assets' / 'Starlit'
OUT = ROOT / 'Resources'

def sprites():
    yield 'valley', valley()
    yield 'bridge', crossing()
    for label, factory, frames in [('fox',keeper,3),('thorn',bramble,2),
                                    ('moth',moth,2),('boss',warden,2)]:
        for i in range(frames):
            yield label+str(i), factory(i)
    for i, icon in enumerate(relics()):
        yield 'relic'+str(i), icon
    yield 'pickup', pickup()
    chars = set(LATIN)
    sources = [OUT/'Balance.json'] + list((ROOT/'View').glob('*.cs'))
    for src in sources:
        chars.update(re.findall('[가-힣]', src.read_text('utf-8')))
    for c in sorted(chars):
        yield 'u'+str(ord(c)), glyph(c)

def build():
    sheet = Image.new('RGBA', (512, 512))
    lines = []
    # Place art and Hangul in the space to the right and below the background.
    x, y, line = 271, 0, 0
    for name, sprite in sprites():
        if name == 'valley':
            px, py = 0, 0
        elif name == 'bridge':
            px, py = 0, 411
        else:
            if x+sprite.w > sheet.width:
                y += line + 1
                x, line = (271 if y < 500 else 0), 0
            px, py = x, y
            x += sprite.w+1
            line = max(line,sprite.h)
        assert py+sprite.h <= sheet.height, "Atlas full"
        sheet.paste(sprite.im, (px,py))
        lines.append(f'{name} {px} {py} {sprite.w} {sprite.h}')
    return sheet, '\n'.join(lines)+'\n'

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    sheet, text = build()
    path = OUT/'Atlas.png'
    idx = OUT/'AtlasMap.txt'
    icon = ROOT/'AppIcon.png'
    if args.check:
        assert Image.open(icon).tobytes() == app_icon().tobytes(), 'Stale app icon'
        assert Image.open(path).convert('RGBA').tobytes() == sheet.tobytes(), 'Stale atlas'
        assert idx.read_text(encoding='ascii') == text, 'Stale atlas map'
    else:
        app_icon().save(icon, compress_level=9)
        sheet.save(path, compress_level=9)
        idx.write_bytes(text.encode('ascii'))
    print(f'{sheet.width}x{sheet.height}: {len(text.splitlines())} sprites and glyphs')

if __name__ == '__main__':
    main()
