"""Install one native playtest and require the live field and a naturally falling puzzle."""
import io
import json
from pathlib import Path
import subprocess
import sys
import time
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Artifacts/Playtest'
APP = 'com.example.starlitgrove.playtest'


def run(*command, seconds=90):
    return subprocess.check_output(command, timeout=seconds)


def simulator():
    devices = json.loads(run('xcrun', 'simctl', 'list', 'devices', 'available', '-j'))['devices']
    phones = [(runtime, device) for runtime, available in devices.items()
              if '.iOS-27-' in runtime for device in available if device['name'].startswith('iPhone ')]
    if not phones:
        raise RuntimeError('No iOS 27 Simulator runtime on this runner')
    runtime, phone = max(phones, key=lambda item: (item[0].endswith('27-2'), item[1]['name'] == 'iPhone 17'))
    print('Simulator', runtime, phone['name'], flush=True)
    device = phone['udid']
    run('xcrun', 'simctl', 'bootstatus', device, '-b', seconds=300)
    bundle = ROOT / 'Tools/Mobile/iOS/bin/Release/net10.0-ios27.2/iossimulator-arm64/Starlit.app'
    run('xcrun', 'simctl', 'install', device, str(bundle))
    print(run('xcrun', 'simctl', 'launch', device, APP).decode(), flush=True)
    return lambda: run('xcrun', 'simctl', 'io', device, 'screenshot', '--type=png', '-')


def emulator():
    run('adb', 'install', str(OUT / 'Starlit-Android.apk'))
    print(run('adb', 'shell', 'am', 'start', '-W', '-n', APP+'/.MainActivity').decode(), flush=True)
    return lambda: run('adb', 'exec-out', 'screencap', '-p')


def landmarks(image):
    # Sample colors with slack for conversion between device color profiles.
    w, h = image.size
    im = image.convert('RGB').resize((270, round(h * 270 / w)), Image.Resampling.NEAREST)
    def count(area, rgb, tolerance=25):
        region = im.crop(area)
        return sum(n for n, color in region.getcolors(region.width * region.height)
                   if all(abs(x-y) <= tolerance for x, y in zip(color, rgb)))
    hp = count((0, 0, 155, im.height//5), (239, 82, 107))
    sunset = count((80, im.height//10, 210, im.height*36//100), (255, 242, 188))
    drop = count((160, im.height*83//100, 265, im.height), (255, 189, 87))
    action = count((10, im.height*37//100, 180, im.height*82//100), (40, 198, 172))
    return hp > 90 and sunset > 160, drop > 510 and action > 100


def smoke(platform):
    capture = simulator() if platform == 'ios' else emulator()
    end = time.monotonic() + 45
    saw_field = False
    while time.monotonic() < end:
        time.sleep(1.3)
        shot = capture()
        image = Image.open(io.BytesIO(shot))
        assert image.height > image.width, 'Not in portrait orientation'
        field, puzzle = landmarks(image)
        if field and not puzzle and not saw_field:
            (OUT / f'{platform}-field.png').write_bytes(shot)
            saw_field = True
            print('PASS portrait field and health bar', flush=True)
        elif saw_field and field and puzzle:
            (OUT / f'{platform}-puzzle.png').write_bytes(shot)
            print('PASS puzzle below visible battle', flush=True)
            return
    (OUT / f'{platform}-last.png').write_bytes(shot)
    raise RuntimeError('The app did not display both battle and puzzle during the first lesson')


if __name__ == '__main__':
    assert sys.argv[1] in ('ios', 'android')
    smoke(sys.argv[1])
