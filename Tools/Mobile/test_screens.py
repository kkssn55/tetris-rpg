"""Exercise tap targeting with the shared renderer's actual frames and Android system bars."""
from PIL import Image
from smoke import ROOT, landmarks, skill_button


def check(height, name):
    with Image.open(ROOT / 'Artifacts' / str(height) / f'{name}.ppm') as canvas:
        crop = canvas.resize((720, round(height * 720 / 270)), Image.Resampling.NEAREST)
        screen = Image.new('RGB', (720, crop.height + 120))
        screen.paste(crop, (0, 60))
    assert landmarks(screen) == (True, name in ('opening', 'bossboard')), (name, height)
    button = skill_button(screen)
    assert (button is not None) == (name in ('charged', 'skill')), (name, height, button)
    if button:
        x, y = button
        assert x == 360 and y > screen.height//2
        assert screen.getpixel((x-245, y))[0] > 220, 'Would miss the gold skill button'


if __name__ == '__main__':
    for h in (432, 480, 540, 600):
        for state in ('field', 'pickup', 'stored', 'charged', 'opening', 'skill', 'bossboard'):
            check(h, state)
    print('PASS Android screen landmarks and skill targets in 28 rendered states')
