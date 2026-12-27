import sys
from inspect_adb import read_adb
before=read_adb(sys.argv[1]); after=read_adb(sys.argv[2])
assert before.keys()==after.keys(), 'ID mismatch'
for k in before:
    assert before[k]==after[k], 'record or media differs: '+str(k)
print('equal records and embedded media:',len(before))
