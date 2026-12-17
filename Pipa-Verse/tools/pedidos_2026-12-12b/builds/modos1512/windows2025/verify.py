import json,hashlib,sys
from pathlib import Path
qa=Path(__file__).resolve().parent
v=sys.argv[1]
files=json.loads((qa.parent/'release/versoes'/v/'manifesto.json').read_text())['arquivos']
base=Path('D:/Jogos/Pipa Verso')
errors=[]
for f in files:
 p=base/f['caminho']
 if not p.is_file() or p.stat().st_size!=f['tamanho'] or hashlib.sha256(p.read_bytes()).hexdigest()!=f['sha256']:errors.append(f['caminho'])
result=[v,len(files),len(errors),errors[:5]]
print(result)
(qa/(v+'.verification.json')).write_text(json.dumps(result))
