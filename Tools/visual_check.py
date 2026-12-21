"""Render the same atlas and C# UI as the game without starting an Editor."""
from pathlib import Path
from PIL import Image
import argparse
import subprocess

ROOT = Path(__file__).resolve().parents[1]
CHECKS = ROOT/'Tools/Checks'
DLL = CHECKS/'bin/Release/net8.0/Starlit.Checks.dll'
OUT = ROOT/'Artifacts'
ATLAS = ROOT/'Assets/Starlit/Resources/Atlas.png'

def capture(height):
    folder = OUT/str(height)
    folder.mkdir(parents=True, exist_ok=True)
    (folder/'Atlas.rgba').write_bytes(Image.open(ATLAS).convert('RGBA').tobytes())
    subprocess.run(['dotnet', DLL, '--capture',str(folder),str(height)], cwd=ROOT,check=True)
    for ppm in folder.glob('*.ppm'):
        im = Image.open(ppm)
        assert im.size == (270,height)
        im.resize((810,height*3),Image.Resampling.NEAREST).save(ppm.with_suffix('.png'))
    return folder

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--skip-build',action='store_true')
    parser.add_argument('--heights',nargs='+',type=int,default=[432,480,540,600])
    args = parser.parse_args()
    if not args.skip_build:
        subprocess.run(['dotnet','build',CHECKS,'-c','Release'],cwd=ROOT,check=True)
    for h in args.heights:
        print('Rendered:',capture(h))
