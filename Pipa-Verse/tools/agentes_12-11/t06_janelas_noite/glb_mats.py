import json,struct,sys,glob,os,collections
root=sys.argv[1]
cnt=collections.Counter()
for f in glob.glob(root+'/**/*.glb',recursive=True):
    if 'LOD1' in f: continue
    with open(f,'rb') as h:
        h.read(12); ln,=struct.unpack('<I',h.read(4)); h.read(4); j=json.loads(h.read(ln))
    ms=[m.get('name','') for m in j.get('materials',[])]
    print(os.path.relpath(f,root), '|', ', '.join(ms)[:300])
