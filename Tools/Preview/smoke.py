"""Exercise the published HTML with real DOM pointer events and no network access."""
from pathlib import Path
import argparse
import re
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[2]
URL = 'http://127.0.0.1/Starlit-preview.html'


def play(browser, touch):
    mode = 'touch' if touch else 'mouse'
    folder = ROOT/'Artifacts'/'Browser'/mode
    folder.mkdir(parents=True, exist_ok=True)
    size = dict(width=393, height=852) if touch else dict(width=1180, height=760)
    context = browser.new_context(viewport=size, has_touch=touch, is_mobile=touch,
                                  device_scale_factor=1, offline=True)
    page = context.new_page()
    errors, requests = [], []
    page.on('pageerror', lambda exc: errors.append(str(exc)[:500]))
    page.on('console', lambda m: errors.append(m.text[:300]) if m.type == 'error' else None)
    page.on('request', lambda req: requests.append(req.url[:150])
            if req.url.startswith(('http://', 'https://')) else None)
    page.route(URL, lambda route: route.fulfill(path=ROOT/'Starlit-preview.html',
                                               content_type='text/html; charset=utf-8'))
    page.goto(URL)
    canvas = page.locator('canvas')

    def state():
        return canvas.get_attribute('data-state') or ''

    def wait(pattern, seconds=25):
        try:
            page.wait_for_function('pattern => new RegExp(pattern).test('
                                   "document.querySelector('canvas').dataset.state || '')",
                                   arg=pattern, timeout=seconds*1000)
        except Exception as exc:
            raise RuntimeError((pattern, state(), errors, requests)) from exc
        print(mode, state(), flush=True)

    def point(x, y):
        b = canvas.bounding_box()
        return (b['x'] + b['width']*x/270, b['y'] + b['height']*y/height)

    def tap(x, y):
        px, py = point(x, y)
        if touch:
            page.touchscreen.tap(px, py)
        else:
            page.mouse.click(px, py)

    def shot(name):
        page.screenshot(path=folder/(name+'.png'))

    def place_remaining():
        for i in range(10):
            if not state().startswith('Puzzle-'):
                return
            tap(25 + 24*((i*2) % 6), middle)

    wait('^Field-0-0-Bloom-Trail')
    height = canvas.evaluate('e => e.height')
    deck = height//3
    middle = deck + (height-deck)//2
    skill = height - 6 - 2*(57 + (height-deck-288)//6) - 28
    tap(245, 21)
    wait('^Pause-')
    tap(135, middle+31)
    tap(135, middle+31)
    tap(135, middle-24)
    wait('^Field-')
    tap(135, skill)
    wait('^Ready-0-0-Bloom-Elite-Armed')
    shot('ready')
    tap(135, skill)
    wait('^Puzzle-0-0-Bloom-Elite')
    tap(100, deck-21)
    page.wait_for_timeout(550)
    assert state().startswith('Puzzle-0-0'), 'field tap must not drop a block'
    shot('board')
    tap(218, height-26)
    wait('^Puzzle-0-1')
    tap(145, height-26)
    if touch:
        place_remaining()
    else:
        page.mouse.move(*point(33, middle))
        page.mouse.down()
        page.mouse.move(*point(119, middle), steps=6)
        page.mouse.up()
        wait('^Puzzle-0-2')
        for key in ('ArrowLeft', 'ArrowRight', 'ArrowUp', 'Space'):
            page.keyboard.press(key)
        wait('^Puzzle-0-3')
    wait('^Impact-1-')
    wait('^Ready-1-.*-Arc-Elite-Armed')
    if touch:
        tap(135, skill)
    else:
        page.keyboard.press('s')
    wait('^Puzzle-1-0-Arc-Elite')
    page.wait_for_timeout(950)
    shot('triple')
    if touch:
        tap(218, height-26)
        wait('^Puzzle-1-1-')
        place_remaining()
    else:
        wait('^Puzzle-1-1-', 6)  # Gravity committed the guided triple.
    wait('^Impact-2-')
    shot('result')
    wait('^Choice-2-')
    tap(135, middle-35)
    wait('^Field-2-.*-Bloom-Boss')
    tap(228, height-31)
    wait('^Field-2-.*-Star-Boss-Armed')
    shot('skill')
    # Even after the full tutorial assist interval, boss charge must be held.
    if not touch:
        page.wait_for_timeout(8100)
        assert state().endswith('Star-Boss-Armed')
    tap(135, skill)
    wait('^Puzzle-2-0-Star-Boss')
    page.wait_for_timeout(650)
    shot('boss-puzzle')
    if touch:
        for _ in range(12):
            if state().startswith('Puzzle-'):
                place_remaining()
                wait('^Impact-')
            wait('^(Victory|Defeat)|^Field-.*-Armed$', 45)
            if re.match('^(Victory|Defeat)', state()):
                break
            tap(135, skill)
            wait('^Puzzle-')
    else:
        wait('^Impact-3-')
        wait('^(Defeat|Victory)', 60)
    assert re.match('^(Victory|Defeat)', state()), state()
    shot('end')
    tap(135, middle+91)
    wait('^Field-0-0-Bloom-Trail')
    page.set_viewport_size(dict(width=400, height=915))
    page.wait_for_function("document.querySelector('canvas').height === 600")
    assert requests == [URL] and not errors, (requests, errors)
    context.close()
    print(mode, 'PASS - only the intercepted HTML, no page errors')


if __name__ == '__main__':
    cli = argparse.ArgumentParser()
    cli.add_argument('--mode', choices=('touch', 'mouse', 'both'), default='both')
    cli.add_argument('--chromium', help='Optional path to a local Chromium executable')
    args = cli.parse_args()
    with sync_playwright() as pw:
        chromium = pw.chromium.launch(executable_path=args.chromium, headless=True)
        for touch in (True, False):
            if args.mode == 'both' or (args.mode == 'touch') == touch:
                play(chromium, touch)
        chromium.close()
