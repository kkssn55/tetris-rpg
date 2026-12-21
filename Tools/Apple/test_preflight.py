"""Verify the version checks without attempting any real signing, build or upload."""
from pathlib import Path
import os
import subprocess
import tempfile
import unittest

CHECK = Path(__file__).resolve().with_name("check_ios.sh")


class PreflightTest(unittest.TestCase):
    def test_xcode_and_ios_sdk(self):
        with tempfile.TemporaryDirectory(prefix="sample export ") as folder:
            project = Path(folder) / 'Unity-iPhone.xcodeproj'
            project.mkdir()
            (project / 'project.pbxproj').write_text('Placeholder for local command tests')
            stubs = {
                "xcrun": 'echo "$SDK_VERSION"',
                "xcodebuild": '''
if [ "$1" = "-version" ]; then
    echo "Xcode $XCODE_VERSION"
else
    for opt in "$@"; do printf "ARG=%s\\n" "$opt"; done
fi''',
            }
            for cmd, body in stubs.items():
                stub = Path(folder) / cmd
                stub.write_text("#!/bin/sh\n" + body + "\n")
                stub.chmod(0o700)

            for xcode, sdk, expected in (
                ("26.4", "27", 65), ("27", "26.1", 65), ("27", "27", 0),
                ("27.3", "27.3", 0), ("28", "28.0", 0), ("unknown", "27", 65),
                ("27", "invalid", 65)
            ):
                with self.subTest(xcode=xcode, sdk=sdk):
                    env = dict(os.environ, PATH=folder + os.pathsep + os.environ['PATH'],
                               XCODE_VERSION=xcode, SDK_VERSION=sdk)
                    result = subprocess.run(['bash', CHECK, folder], env=env, capture_output=True, text=True)
                    self.assertEqual(result.returncode, expected, result.stderr)
                    args = [s[4:] for s in result.stdout.splitlines() if s.startswith('ARG=')]
                    if expected:
                        self.assertEqual([], args)
                    else:
                        self.assertIn(str(project), args, 'folder names with spaces must survive')
                        for opt in ('Release', 'iphoneos', 'generic/platform=iOS',
                                    'CODE_SIGNING_ALLOWED=NO', 'CODE_SIGNING_REQUIRED=NO', 'build'):
                            self.assertIn(opt, args)
                        self.assertFalse(set(args) & {'archive', '-exportArchive', '-allowProvisioningUpdates'})


if __name__ == '__main__':
    unittest.main()
