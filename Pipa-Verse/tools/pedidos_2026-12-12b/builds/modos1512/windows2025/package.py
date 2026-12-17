from pathlib import Path
import shutil,sys,json,hashlib,subprocess,os
qa=Path(__file__).resolve().parent
d=qa.parent
w=Path('../PipaVerse-Web/Build/Windows-Online1512').resolve()
assert '[ModosBuild] result=Succeeded errors=0' in (qa/'win.log').read_text(errors='replace')
if (w/'build_report_codex.txt').exists():(w/'build_report_codex.txt').rename(qa/'report.txt')
assert 'Succeeded' in (qa/'report.txt').read_text()
aa=w/'PipaVerse_Data/StreamingAssets/aa'
print('arquivos aa',sum(p.is_file() for p in aa.rglob('*')),flush=True)
old=json.loads((d/'release/versoes/0.1.1/manifesto.json').read_text())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
for r in old['arquivos']:
 k=r['caminho'];p=w/k
 if k.startswith('PipaVerse_Data/StreamingAssets/aa/'):
  if not p.exists():
   src=Path('../PipaVerse-Web/Build/Windows-Modos')/k
   assert sha(src)==r['sha256']
   p.parent.mkdir(parents=True,exist_ok=True)
   shutil.copy2(src,p)
  assert sha(p)==r['sha256'],k
out=qa/'release'
sys.path.insert(0,str(Path('tools/distribuicao').resolve()))
import empacotar as emp
names=set(p.relative_to(w).as_posix() for p in emp.listar(w))
diff=names.symmetric_difference(r['caminho'] for r in old['arquivos'])
print('diferenças',len(diff),sorted(diff)[:10],flush=True)
assert not diff
for r in old['arquivos']:
 k=r['caminho']
 if sha(w/k)!=r['sha256']:continue
 src=(d/'release/versoes/0.1.1'/r['url']).resolve()
 dst=out/src.relative_to((d/'release').resolve())
 dst.parent.mkdir(parents=True,exist_ok=True)
 if not dst.exists():os.link(src,dst)
subprocess.run([sys.executable,'tools/distribuicao/empacotar.py','build','--entrada',w,'--saida',out,'--comprimir','--versao','0.1.2'],check=True)
subprocess.run([sys.executable,'tools/distribuicao/empacotar.py','conferir','--saida',out],check=True)
