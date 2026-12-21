from pathlib import Path
from struct import unpack_from
import xml.etree.ElementTree as ET
binary=Path('WindowsUpdatePause.exe').read_bytes()
pe=unpack_from('<I',binary,60)[0]
assert binary[pe:pe+6]==b'PE\0\0\x64\x86'
assert unpack_from('<H',binary,pe+24+68)[0]==2
assert Path('app.manifest').read_bytes() in binary
ET.parse('app.manifest')
for name in ['Controller','Install','Undo','Refresh-Pause']:
    data=Path(name+'.ps1').read_bytes()
    assert data in binary and data.isascii(),name
    print(name,len(data),'OK')
assert b'requireAdministrator' in binary
assert b'New-Item -Path $key -Force' not in binary
assert b'CreateSubKey' in binary
assert (Path('Controller.ps1').stat().st_size+30)*8/3 < 30000
print('PE x64 GUI, manifest, resources OK')
