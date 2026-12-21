"""Offline project integrity checks, independent of the Unity license and platform modules."""
from pathlib import Path
import base64
import gzip
import json
import xml.etree.ElementTree as ET
import re

import yaml
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT/'Assets'
GAME = ASSETS/'Starlit'
SETTINGS = ROOT/'ProjectSettings'
PACKAGES = ROOT/'Packages'

def check(condition, message):
    if not condition:
        raise ValueError(message)

def unique(pairs):
    result = {}
    for key, value in pairs:
        check(key not in result, 'Duplicate JSON key '+key)
        result[key] = value
    return result

def read_json(path):
    return json.loads(path.read_text('utf-8'), object_pairs_hook=unique)

def documents(path):
    # PyYAML resets the custom !u! tag handle for each document in Unity's scene.
    s = path.read_text('utf-8')
    s = re.sub(r'^%.*\n', '', s, flags=re.M)
    s = re.sub(r'^--- !u!\d+ &\d+.*$', '---', s, flags=re.M)
    return list(yaml.load_all(s, Loader=yaml.BaseLoader))

def validate_assets():
    assets = sorted(ASSETS.rglob('*'))
    guids = {}
    for path in assets:
        if path.suffix == '.meta':
            check(path.with_suffix('').exists(), 'Orphan meta: '+str(path))
            continue
        meta = Path(str(path)+'.meta')
        check(meta.exists(), 'Missing meta: '+str(path))
        data = documents(meta)[0]
        guid = data['guid']
        check(re.fullmatch('[0-9a-f]{32}', guid) and guid not in guids, 'Missing/duplicate GUID '+guid)
        check((data.get('folderAsset') == 'yes') == path.is_dir(), 'Invalid folder meta: '+str(path))
        guids[guid] = path
    yamls = [*SETTINGS.glob('*.asset'), *ASSETS.rglob('*.unity')]
    for path in yamls:
        check(documents(path), 'Empty serialized asset '+str(path))
        for guid in re.findall(r'guid: ([0-9a-f]{32})',path.read_text('utf-8')):
            check(guid in guids or guid in ('0000000000000000e000000000000000','0000000000000000f000000000000000'),
                  'Dangling reference in '+str(path)+': '+guid)
    print('PASS', len(guids), 'asset/folder GUIDs and',len(yamls),'serialized Unity files')
    return guids

def validate_scene(guids):
    build = documents(SETTINGS/'EditorBuildSettings.asset')[0]['EditorBuildSettings']
    main = build['m_Scenes'][0]
    scene = ROOT/main['path']
    check(main['enabled'] == '1' and guids[main['guid']] == scene == GAME/'Scenes/Grove.unity','Build scene')
    docs = documents(scene)
    ids = re.findall(r'^--- !u!\d+ &(\d+)', scene.read_text('utf-8'), re.M)
    check(len(ids)==len(docs) and len(set(ids))==len(ids), 'Scene IDs')
    nodes = dict(zip(ids,docs))
    root = next(d['SceneRoots'] for d in docs if 'SceneRoots' in d)
    transform = nodes[root['m_Roots'][0]['fileID']]['Transform']
    go_id = transform['m_GameObject']['fileID']
    go = nodes[go_id]['GameObject']
    scripts = [nodes[item['component']['fileID']] for item in go['m_Component']]
    boot = next(node['MonoBehaviour'] for node in scripts if 'MonoBehaviour' in node)
    check(go['m_IsActive']=='1' and boot['m_Enabled']=='1' and boot['m_GameObject']['fileID']==go_id,
          'Disabled root or script')
    check(guids[boot['m_Script']['guid']] == GAME/'Runtime/StarlitGame.cs', 'Scene entry point')
    print('PASS enabled scene, root, attached runtime, build list')

def validate_mobile(guids):
    settings = documents(SETTINGS/'ProjectSettings.asset')[0]['PlayerSettings']
    for key, value in {
        'defaultScreenOrientation':'0', 'allowedAutorotateToPortrait':'1',
        'allowedAutorotateToLandscapeLeft':'0','allowedAutorotateToLandscapeRight':'0',
        'allowedAutorotateToPortraitUpsideDown':'0','AndroidTargetArchitectures':'2',
        'iPhoneSdkVersion':'988','uIRequiresFullScreen':'1','activeInputHandler':'1',
        'submitAnalytics':'0','cloudEnabled':'0','ForceInternetPermission':'0'
    }.items():
        check(settings[key]==value, 'Unexpected PlayerSettings.'+key)
    check(int(settings['AndroidMinSdkVersion'])>=26 and float(settings['iOSTargetOSVersionString'])>=16,'Min OS')
    for target in ['Android','iPhone']:
        check(settings['scriptingBackend'][target]=='1', 'IL2CPP '+target)
        check(settings['applicationIdentifier'][target].count('.')>=2, 'App ID '+target)
    for secret in ['appleDeveloperTeamID','iOSManualSigningProvisioningProfileID','AndroidKeystoreName','AndroidKeyaliasName']:
        check(not settings.get(secret), 'Local signing data should stay outside version control')
    icon = settings['m_BuildTargetIcons'][0]['m_Icons'][0]['m_Icon']
    with Image.open(guids[icon['guid']]) as image:
        check(image.size==(1024,1024) and image.mode=='RGB','Opaque app icon')
    version = yaml.safe_load((SETTINGS/'ProjectVersion.txt').read_text())
    check(version['m_EditorVersion']=='6000.7.1f1' and 'd6f3d73be958' in version['m_EditorVersionWithRevision'], 'Unity version')
    print('PASS Unity version, portrait, mobile targets, default icon, signing placeholders')

def validate_packages():
    files = [*PACKAGES.glob('*.json'), *ASSETS.rglob('*.json'), *ASSETS.rglob('*.asmdef')]
    for path in files:
        read_json(path)
    manifest = read_json(PACKAGES/'manifest.json')['dependencies']
    lock = read_json(PACKAGES/'packages-lock.json')['dependencies']
    for name,version in manifest.items():
        check(lock[name]['version']==version and lock[name]['depth']==0,'Dependency '+name)
    for name,dep in lock.items():
        check(dep['source']=='builtin' and dep['dependencies'].keys()<=lock.keys(),'Transitive dependency '+name)
    for dep in ['inputsystem','test-framework','modules.audio','modules.imgui','modules.jsonserialize']:
        check('com.unity.'+dep in manifest,'Missing package '+dep)
    definitions = [read_json(path) for path in ASSETS.rglob('*.asmdef')]
    by_name = {a['name']:a for a in definitions}
    external = {'Unity.InputSystem','UnityEngine.TestRunner','UnityEditor.TestRunner'}
    for name, entry in by_name.items():
        check(set(entry.get('references',[])) <= by_name.keys() | external,'Assembly reference '+name)
    for layer in ['Core','View']:
        check(by_name['Starlit.'+layer]['noEngineReferences'],'Layer imports Unity: '+layer)
    check(by_name['Starlit.Tests']['includePlatforms']==['Editor'], 'Player must exclude editor tests')
    print('PASS', len(files), 'JSON/assembly files and',len(lock),'built-in packages')

def validate_atlas():
    folder = GAME/'Resources'
    importer = documents(folder/'Atlas.png.meta')[0]['TextureImporter']
    platform = importer['platformSettings'][0]
    check(importer['textureSettings']['filterMode']=='0' and importer['mipmaps']['enableMipMap']=='0' and
          platform['textureCompression']=='0' and platform['textureFormat']=='4' and importer['isReadable']=='1',
          'Point, readable RGBA32, no mipmaps, uncompressed')
    with Image.open(folder/'Atlas.png') as atlas:
        check(atlas.size==(512,512) and atlas.mode=='RGBA','Atlas format')
        names = set()
        used = set()
        for line in (folder/'AtlasMap.txt').read_text().splitlines():
            key, *fields = line.split()
            x,y,w,h = map(int,fields)
            check(key not in names, 'Duplicate atlas key '+key)
            check(x>=0 and y>=0 and x+w<=512 and y+h<=512, 'Bounds '+key)
            check(atlas.crop((x,y,x+w,y+h)).getbbox() is not None, 'Blank sprite '+key)
            indices={j*512+i for j in range(y,y+h) for i in range(x,x+w)}
            check(not used.intersection(indices), 'Overlap '+key)
            used.update(indices)
            names.add(key)
    required = {'valley','bridge','pickup','fox0','fox1','fox2','boss0','boss1','thorn0','thorn1','moth0','moth1'}
    items = read_json(folder/'Balance.json')['prototype']['items']
    required.update('relic'+str(i) for i in range(len(items)))
    for path in [folder/'Balance.json',*(GAME/'View').glob('*.cs')]:
        required.update('u'+str(ord(c)) for c in re.findall('[가-힣]',path.read_text('utf-8')))
    check(required <= names,'Atlas missing '+str(required-names))
    print('PASS', len(names),'sprite/glyph regions, Korean coverage and import flags')

def validate_preview():
    source = (ROOT/'Starlit-preview.html').read_text('utf-8')
    loader = (ROOT/'Tools/Preview/template.html').read_text('utf-8')
    # Read only literal strings and JSON. Never run scripts embedded in the document.
    packed = json.loads(re.search(r'^const pack = (.*);$', source, re.M)[1],
                        object_pairs_hook=unique)
    boot = json.loads(re.search(r'^const bootInfo = (.*);$', source, re.M)[1])
    required = {'dotnet.js', 'Atlas.rgba'}
    for group in ('jsModuleRuntime', 'jsModuleNative', 'wasmNative', 'assembly'):
        required.update(boot['resources'][group])
    check(set(packed) == required and 'Grove.wasm' in required, 'Incomplete preview')
    for name, data in packed.items():
        raw = gzip.decompress(base64.b64decode(data, validate=True))
        check(len(raw)>0, 'Blank preview resource '+name)
        if name.endswith('.wasm'):
            check(raw[:4]==b'\x00asm', 'Invalid WebAssembly '+name)
        elif name=='Atlas.rgba':
            with Image.open(GAME/'Resources/Atlas.png') as image:
                check(raw==image.convert('RGBA').tobytes(), 'Stale preview art')
    settings, mapping = re.search(r"api.Start\((.*?),data\['Atlas.rgba'\],(.*?),height,",source).groups()
    check(json.loads(settings)==(GAME/'Resources/Balance.json').read_text('utf-8'), 'Stale preview rules')
    check(json.loads(mapping)==(GAME/'Resources/AtlasMap.txt').read_text('ascii'), 'Stale sprite map')
    for line in loader.splitlines():
        if any(key in line for key in ('ICON_DATA','RESOURCES_HERE','BOOT_JSON','GAME_SETTINGS','RUNTIME_NOTICES')):
            continue
        check(line in source, 'Stale preview template '+line[:48])
    check('THIRD PARTY' in source.upper(), 'Missing runtime notices')
    read_json(ROOT/'Tools/Preview/global.json')
    for project in ('Tools/Checks/Starlit.Checks.csproj', 'Tools/Preview/Grove.csproj'):
        check(ET.parse(ROOT/project).getroot().tag == 'Project', project)
    print('PASS',len(packed),'preview resources, embedded settings, sprites, SDK and project XML')


if __name__=='__main__':
    guids=validate_assets()
    validate_scene(guids)
    validate_mobile(guids)
    validate_packages()
    validate_atlas()
    validate_preview()
