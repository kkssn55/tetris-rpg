"""Turn the Unity project's original textures into uncompressed game pixels and launcher icons."""
from pathlib import Path
import json
from PIL import Image

root = Path(__file__).resolve().parents[2]
game = root / 'Assets/Starlit'
out = root / 'Artifacts/MobileAssets'
icons = out / 'Assets.xcassets/AppIcon.appiconset'
icons.mkdir(parents=True, exist_ok=True)
with Image.open(game / 'Resources/Atlas.png') as atlas:
    assert atlas.size == (512, 512) and atlas.mode == 'RGBA'
    (out / 'Atlas.rgba').write_bytes(atlas.tobytes())
with Image.open(game / 'AppIcon.png') as icon:
    assert icon.size == (1024, 1024) and icon.mode == 'RGB'
    icon.resize((192, 192), Image.Resampling.NEAREST).save(out / 'starlit.png')
    icon.save(icons / 'icon.png')
meta = {'info': {'author': 'xcode', 'version': 1}}
(icons.parent / 'Contents.json').write_text(json.dumps(meta))
meta['images'] = [{'filename': 'icon.png', 'idiom': 'universal', 'platform': 'ios', 'size': '1024x1024'}]
(icons / 'Contents.json').write_text(json.dumps(meta))
print('Prepared', out)
