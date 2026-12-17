from pathlib import Path
import json,sys,hashlib
q=Path(sys.argv[1])
new=q/'release/versoes/0.1.2/manifesto.json'
m=json.loads(new.read_bytes())
prev={r['caminho']:r['sha256'] for r in json.loads((q.parent/'release/versoes/0.1.1/manifesto.json').read_bytes())['arquivos']}
changes=[r for r in m['arquivos'] if r['sha256']!=prev[r['caminho']]]
print('alterados',len(changes),'download',sum(r.get('tamanho_baixado',r['tamanho']) for r in changes))
w=Path('../PipaVerse-Web/Build/Windows-Online1512')
assert len(m['arquivos'])==2521 and m['versao']=='0.1.2' and m['executavel']=='PipaVerse.exe'
assert all(hashlib.sha256((w/r['caminho']).read_bytes()).hexdigest()==r['sha256'] for r in changes)
(w/'.pipaverso').mkdir(exist_ok=True)
(w/'.pipaverso/estado.json').write_text(json.dumps(dict(versao=m['versao'],manifesto=m)))
