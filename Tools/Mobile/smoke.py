"""Install one native playtest and require the live field and a naturally falling puzzle."""
import io
import json
import os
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
    devices = json.loads(run('xcrun', 'simctl', 'list', 'devices', 'available', '-j', seconds=240))['devices']
    phones = [(runtime, device) for runtime, available in devices.items()
              if '.iOS-18-' in runtime for device in available if device['name'].startswith('iPhone ')]
    if not phones:
        raise RuntimeError('No iOS 18 Simulator runtime on this runner')
    runtime, phone = max(phones, key=lambda item: (item[0].endswith('18-6'), item[1]['name'] == 'iPhone 16'))
    print('Simulator', runtime, phone['name'], flush=True)
    return phone['udid']


def simulator(device):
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
    def capture():
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / 'screen.png'
            run('xcrun', 'simctl', 'io', device, 'screenshot', '--type=png', str(path))
            return path.read_bytes()

    print('Installed. Waiting for the screen and launching the game', flush=True)
    capture()
    for attempt in range(2):
        try:
            print(run('xcrun', 'simctl', 'launch', '--terminate-running-process',
                      device, APP, seconds=180).decode(), flush=True)
            break
        except subprocess.CalledProcessError as exc:
            if attempt or exc.returncode != 3:
                raise
            print('Simulator did not hand back a process handle. Checking readiness.', flush=True)
            run('xcrun', 'simctl', 'bootstatus', device, seconds=180)
            run('xcrun', 'simctl', 'get_app_container', device, APP, 'app')
    return capture


def emulator():
    if os.environ.get('RUNNER_ENVIRONMENT') != 'github-hosted':
        raise RuntimeError('This check requires a temporary GitHub-hosted Android emulator')
    if not run('adb', 'get-serialno').strip().startswith(b'emulator-'):
        raise RuntimeError('Refusing to operate a physical device')
    result = run('adb', 'install', str(OUT / 'Starlit-Android.apk'))
    if b'Success' not in result:
        raise RuntimeError(result.decode())
    print(run('adb', 'shell', 'am', 'start', '-W', '-n', APP+'/.MainActivity').decode(), flush=True)

    def capture():
        windows = run('adb', 'shell', 'dumpsys', 'window', 'windows').decode()
        # Only the AOSP home screen on this fresh emulator can be restarted here.
        # Never suppress a crash or ANR from the game under test.
        if any(f'{kind}: com.android.launcher3' in windows for kind in ('ANR', 'Application Not Responding')):
            print('Stopping unresponsive AOSP launcher on the temporary emulator', flush=True)
            run('adb', 'shell', 'am', 'force-stop', 'com.android.launcher3')
        return run('adb', 'exec-out', 'screencap', '-p')
    return capture


def skill_button(image):
    # Locate the enabled wide gold button from the actual screen, including system insets.
    im = image.convert('RGB').resize((270, round(270 * image.height / image.width)), Image.Resampling.NEAREST)
    def gold(rgb):
        return all(abs(a-b) < 10 for a, b in zip(rgb, (255, 189, 87)))
    rows = [y for y in range(im.height//2, 4*im.height//5)
            if sum(gold(im.getpixel((x, y))) for x in range(25, 245, 3)) >= 55]
    if len(rows) < 10:
        return None
    return image.width // 2, round((min(rows) + max(rows)) * image.height / (2 * im.height))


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


def smoke(platform, capture):
    end = time.monotonic() + 65
    saw_field = False
    tapped_at = None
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
        if platform == 'android' and field and not puzzle and tapped_at is None:
            button = skill_button(image)
            if button is not None:
                (OUT / 'android-armed.png').write_bytes(shot)
                tapped_at = time.monotonic()
                run('adb', 'shell', 'input', 'tap', *map(str, button))
                print('Tapped the active skill at', button, flush=True)
        if saw_field and field and puzzle:
            (OUT / f'{platform}-puzzle.png').write_bytes(shot)
            if platform == 'android' and (tapped_at is None or time.monotonic() - tapped_at >= 6):
                raise RuntimeError('Could not confirm the skill touch before the tutorial assist')
            print('PASS puzzle below visible battle', flush=True)
            return
    (OUT / f'{platform}-last.png').write_bytes(shot)
    raise RuntimeError('The app did not display both battle and puzzle during the first lesson')


if __name__ == '__main__':
    if sys.argv[1] == 'ios':
        phone = phone_id()
        try:
            smoke('ios', simulator(phone))
        finally:
            if os.environ.get('RUNNER_ENVIRONMENT') == 'github-hosted':
                subprocess.run(['xcrun', 'simctl', 'shutdown', phone], timeout=120, check=False)
    elif sys.argv[1] == 'android':
        smoke('android', emulator())
    else:
        sys.exit('Expected ios or android')
