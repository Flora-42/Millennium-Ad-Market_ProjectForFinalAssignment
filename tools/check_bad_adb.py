from pathlib import Path
import sys, tempfile
from inspect_adb import read_adb
source=Path(sys.argv[1]); data=source.read_bytes(); read_adb(source)
with tempfile.TemporaryDirectory() as temp:
    for name, payload in [('truncated',data[:-1]),('corrupt',data[:-1]+bytes([data[-1]^1]))]:
        p=Path(temp)/(name+'.adb'); p.write_bytes(payload)
        try: read_adb(p)
        except ValueError as e: print(name,'rejected:',e)
        else: raise AssertionError(name+' unexpectedly accepted')
print('original unchanged:',source.read_bytes()==data)
