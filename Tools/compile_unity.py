"""Compile against the installed Unity 6.7 reference libraries. No Editor is started."""
import argparse
from pathlib import Path
import subprocess
import os

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT/'Assets/Starlit'
OUT = ROOT/'Artifacts/RefCheck'

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('data', type=Path, help='Path to Unity Editor/Data (macOS: Unity.app/Contents)')
    args = parser.parse_args()
    data = args.data.resolve()
    manager = data/'Resources/PackageManager'
    templates = manager/'ProjectTemplates/libcache'
    samples = sorted(templates.glob('com.unity.template.2d-*/ScriptAssemblies'))
    if not samples:
        raise SystemExit('Unity 6.7 2D template ScriptAssemblies are needed for the Input System DLL.')
    compiled = samples[-1]
    engine = data/'Managed/UnityEngine'
    packages = manager/'BuiltInPackages'
    sdk = data/'DotNetSdk'
    dotnet = sdk/('dotnet.exe' if os.name == 'nt' else 'dotnet')
    compiler = sorted(sdk.glob('sdk/*/Roslyn/bincore/csc.dll'))[-1]
    lib = data/'NetStandard'
    net = [lib/'ref/2.1.0/netstandard.dll', *sorted((lib/'compat/2.1.0/shims').rglob('*.dll'))]
    player = [*sorted(engine.glob('UnityEngine.*.dll'))]
    editor = [*player, *sorted(engine.glob('UnityEditor.*.dll'))]
    nunit = next((packages/'com.unity.ext.nunit').rglob('nunit.framework.dll'))
    OUT.mkdir(parents=True, exist_ok=True)

    def compile_assembly(name, folder, refs=(), defines=()):
        output = OUT/(name+'.dll')
        response = OUT/(name+'.rsp')
        args = ['-nologo','-target:library','-nostdlib+','-langversion:9.0','-warnaserror+',
                '-out:"'+str(output)+'"']
        args += ['-define:'+d for d in defines]
        args += ['-reference:"'+str(lib)+'"' for lib in [*net, *refs]]
        sources = sorted((SRC/folder).rglob('*.cs'))
        assert sources, folder
        args += ['"'+str(src)+'"' for src in sources]
        response.write_text('\n'.join(args)+'\n',encoding='utf-8')
        subprocess.run([dotnet, compiler, '-noconfig', '@'+str(response)],cwd=ROOT,check=True)
        print('Compiled',name,flush=True)
        return output

    core = compile_assembly('Starlit.Core', 'Core')
    view = compile_assembly('Starlit.View', 'View', [core])
    for target in ['UNITY_ANDROID','UNITY_IOS']:
        compile_assembly('Starlit.Runtime.'+target, 'Runtime',
                         [core, view, *player, compiled/'Unity.InputSystem.dll'], [target,'ENABLE_INPUT_SYSTEM'])
    runtime = compile_assembly('Starlit.Runtime', 'Runtime',
                               [core, view, *editor, compiled/'Unity.InputSystem.dll'],
                               ['UNITY_EDITOR','ENABLE_INPUT_SYSTEM'])
    compile_assembly('Starlit.PlayModeTests', 'Tests/PlayMode', [runtime, *editor, nunit,
                     compiled/'UnityEngine.TestRunner.dll',compiled/'UnityEditor.TestRunner.dll'],
                     ['UNITY_EDITOR','UNITY_INCLUDE_TESTS'])
    compile_assembly('Starlit.Tests', 'Tests/Editor', [core, view, *editor, nunit,
                     compiled/'UnityEngine.TestRunner.dll',compiled/'UnityEditor.TestRunner.dll'],
                     ['UNITY_EDITOR','UNITY_INCLUDE_TESTS'])
    if list((SRC/'Editor').glob('*.cs')):
        compile_assembly('Starlit.Editor','Editor',[core,view,*editor],['UNITY_EDITOR'])

if __name__ == '__main__':
    main()
