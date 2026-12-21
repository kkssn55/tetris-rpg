"""Make one offline C# smoke-test page. No hosting or network calls at play time."""
import argparse
import base64
import gzip
import html
import io
import json
import os
import re
import subprocess
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ASSETS = ROOT/'Assets/Starlit'
OUTPUT = ROOT/'Artifacts/Preview'

def runtime_notices(boot):
    name = next(iter(boot['resources']['jsModuleRuntime']))
    version = re.search(r'dotnet\.runtime\.(\d+\.\d+\.\d+)\.',name).group(1)
    env = os.environ
    candidates = [Path(env.get('NUGET_PACKAGES', Path.home()/'.nuget/packages'))/
                  'microsoft.netcore.app.runtime.mono.browser-wasm'/version]
    sdks = subprocess.check_output(['dotnet','--list-sdks'], cwd=HERE, text=True)
    for sdk in re.findall(r'\[(.+?)\]',sdks):
        candidates.append(Path(sdk).parent/'packs/Microsoft.NETCore.App.Runtime.Mono.browser-wasm'/version)
    for directory in candidates:
        if (directory/'THIRD-PARTY-NOTICES.TXT').is_file():
            texts = [(directory/f).read_text('utf-8-sig') for f in ('LICENSE.TXT','THIRD-PARTY-NOTICES.TXT')]
            return html.escape('\n\n'.join(texts))
    raise FileNotFoundError('Cannot locate .NET runtime license and notices')

def compress(data):
    return base64.b64encode(gzip.compress(data,mtime=0)).decode('ascii')

def pack():
    resources = ASSETS/'Resources'
    files = OUTPUT/'wwwroot/_framework'
    boot = json.loads((files/'blazor.boot.json').read_text(encoding='utf-8-sig'))
    names = ['dotnet.js']
    for group in ('jsModuleRuntime','jsModuleNative','wasmNative','assembly'):
        names.extend(boot['resources'][group].keys())
    pack = {name:compress((files/name).read_bytes()) for name in sorted(names)}
    pack['Atlas.rgba'] = compress(Image.open(resources/'Atlas.png').convert('RGBA').tobytes())
    icon = io.BytesIO()
    Image.open(ASSETS/'AppIcon.png').resize((128,128),Image.Resampling.NEAREST).save(icon,format='PNG')
    text = (HERE/'template.html').read_text('utf-8')
    text = text.replace('ICON_DATA',base64.b64encode(icon.getvalue()).decode('ascii'))
    text = text.replace('BOOT_JSON',json.dumps(boot))
    text = text.replace('GAME_SETTINGS',json.dumps((resources/'Balance.json').read_text('utf-8')))
    text = text.replace('GAME_MAP',json.dumps((resources/'AtlasMap.txt').read_text('ascii')))
    text = text.replace('RUNTIME_NOTICES',runtime_notices(boot))
    text = text.replace('RESOURCES_HERE',json.dumps(pack,separators=(',',':')))
    path = ROOT/'Starlit-preview.html'
    path.write_bytes(text.encode('utf-8'))
    print(path.name, path.stat().st_size, 'bytes;', len(pack), 'embedded files')

if __name__=='__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--skip-build',action='store_true')
    if not parser.parse_args().skip_build:
        subprocess.run(['dotnet','publish','Grove.csproj','-c','Release','-o',OUTPUT],cwd=HERE,check=True)
    pack()
