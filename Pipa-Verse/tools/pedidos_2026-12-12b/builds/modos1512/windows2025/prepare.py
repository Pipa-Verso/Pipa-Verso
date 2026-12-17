from pathlib import Path
import sys,zipfile,shutil,hashlib,json
d=Path(sys.argv[1]);qa=d/'windows2025'
web=Path('../PipaVerse-Web')
assert not (web/'Temp/UnityLockfile').exists()
s=Path('PipaVerse-Unity63/Assets/PipaVerse/Scripts')
dest=web/'Assets/PipaVerse/Scripts'
print('diff',[str(p.relative_to(s)) for p in s.rglob('*.cs') if not (dest/p.relative_to(s)).exists() or p.read_bytes()!=(dest/p.relative_to(s)).read_bytes()][:35],flush=True)
a,b=[zipfile.ZipFile(d/(n+'.zip')) for n in ['android','pc']]
root=web/'Assets/PipaVerse/AvatarProprio'
for k in a.namelist():
 p=root/k
 assert p.resolve().is_relative_to(root.resolve())
 content=p.read_bytes()
 if content!=b.read(k):
  assert content==a.read(k)
  p.write_bytes(b.read(k))
print('pc restored',flush=True)
