"""Install one native playtest and require the live field and a naturally falling puzzle."""
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Artifacts/Playtest'
APP = 'com.example.starlitgrove.playtest'


def run(*command, seconds=90):
    return subprocess.check_output(command, timeout=seconds)


def phone_id():
    devices = json.loads(run('xcrun', 'simctl', 'list', 'devices', 'available', '-j'))['devices']
    phones = [(runtime, device) for runtime, available in devices.items()
              if '.iOS-27-' in runtime for device in available if device['name'].startswith('iPhone ')]
    if not phones:
        raise RuntimeError('No iOS 27 Simulator runtime on this runner')
    runtime, phone = max(phones, key=lambda item: (item[0].endswith('27-2'), item[1]['name'] == 'iPhone 17'))
    print('Simulator', runtime, phone['name'], flush=True)
    return phone['udid']


def simulator():
    device = phone_id()
    status = run('xcrun', 'simctl', 'bootstatus', device, '-b', seconds=420)
    print(status.decode()[-320:], flush=True)
    # Exercise the same .app, executable bits and simulator signature that the player downloads.
    with tempfile.TemporaryDirectory() as tmp:
        run('ditto', '-x', '-k', str(OUT / 'Starlit-iOS-Simulator.zip'), tmp)
        bundle = str(Path(tmp) / 'Starlit.app')
        run('codesign', '--verify', '--deep', '--strict', bundle)
        print('Installing the unpacked simulator app', flush=True)
        try:
            run('xcrun', 'simctl', 'install', device, bundle, seconds=300)
        except subprocess.TimeoutExpired:
            # On first boot the installer can finish after the client has timed out.
            run('xcrun', 'simctl', 'get_app_container', device, APP, 'app')
    print('Installed. Starting app', flush=True)
    print(run('xcrun', 'simctl', 'launch', device, APP, seconds=180).decode(), flush=True)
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
    end = time.monotonic() + 65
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
    if sys.argv[1] == 'boot-ios':
        run('xcrun', 'simctl', 'boot', phone_id(), seconds=180)
        sys.exit()
    assert sys.argv[1] in ('ios', 'android')
    smoke(sys.argv[1])
