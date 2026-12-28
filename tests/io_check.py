from pathlib import Path
import ctypes as c, tempfile,sys
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'tools'))
from inspect_adb import read_adb
d=c.CDLL(str(root/'adstore.dll'))
ptr=c.c_void_p
d.store_load.argtypes=[c.c_wchar_p];d.store_load.restype=ptr
d.store_save.argtypes=[ptr,c.c_wchar_p];d.store_free.argtypes=[ptr]
d.store_stats.argtypes=[ptr,c.POINTER(c.c_int)]
def check(path,expected):
 h=d.store_load(str(path))
 if not h:
  assert expected is None
  print('PASS',path.name,'NULL');return
 try:
  a=(c.c_int*6)();d.store_stats(h,a)
  assert list(a[:2])==expected
  print('PASS',path.name,list(a))
 finally:d.store_free(h)
with tempfile.TemporaryDirectory() as t:
 p=Path(t);a=root/'samples'/'千禧广告集市.adb';b=p/'copy.adb'
 check(a,[48,47]);check(root/'samples'/'empty.adb',[0,0]);check(p/'missing.adb',None)
 h=d.store_load(str(a))
 try:
  result=d.store_save(h,str(b));assert result==1;print('PASS store_save',result)
 finally:d.store_free(h)
 check(b,[48,47]);assert read_adb(a)==read_adb(b);print('PASS 48 records including media')
 raw=a.read_bytes()
 for name,data in [('short',raw[:-10]),('changed',raw[:-1]+bytes([raw[-1]^1]))]:
  path=p/(name+'.adb');path.write_bytes(data);check(path,None)
