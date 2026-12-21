"""Bundle the license and notices from the exact runtime packs selected by the SDK."""
import json
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / 'Artifacts/MobileAssets'


def collect(project, rid):
    OUT.mkdir(parents=True, exist_ok=True)
    metadata = OUT / f'{rid}-packs.json'
    subprocess.run([
        'dotnet', 'msbuild', project, '-restore', '-target:ResolveFrameworkReferences',
        '-property:Configuration=Release', f'-property:RuntimeIdentifier={rid}',
        '-property:EnableCodeSigning=false', '-property:CodesignRequireProvisioningProfile=false',
        '-getItem:RuntimePack', f'-getResultOutputFile:{metadata}', '-verbosity:quiet'
    ], cwd=HERE, check=True)

    packs = json.loads(metadata.read_text(encoding='utf-8-sig'))['Items']['RuntimePack']
    names = []
    texts = {}
    for pack in packs:
        path = Path(pack['PackageDirectory'])
        name = f"{pack['NuGetPackageId']} {pack['NuGetPackageVersion']}"
        names.append(name)
        for file in sorted(path.iterdir()):
            if file.name.lower() in ('license', 'license.txt', 'third-party-notices.txt', 'thirdpartynotices.txt'):
                texts.setdefault(file.read_text(encoding='utf-8-sig'), []).append(name)
    if not texts or not any('Permission is hereby granted' in text for text in texts):
        raise RuntimeError('Cannot find .NET runtime notices')
    blocks = ['Starlit playtest runtime components', *names]
    for text, sources in texts.items():
        blocks.extend(['', ' / '.join(sources), '', text])
    (OUT / 'RuntimeNotices.txt').write_text('\n'.join(blocks), encoding='utf-8')
    print(f'Included {len(texts)} license and notice texts for {rid}')


if __name__ == '__main__':
    collect(*sys.argv[1:])
