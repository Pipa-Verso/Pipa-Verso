from pathlib import Path
import os,sys,hashlib,base64,json,subprocess,urllib.request,urllib.parse,concurrent.futures as cf,time
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PublicKey
import boto3
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
sys.path.insert(0,str(root/'tools/pedidos_2026-12-03/03_build_limpa'))
import subir_r2 as u
out=d/'release'
base='https://downloads.pipa-verso.com/'
pub=Ed25519PublicKey.from_public_bytes(base64.b64decode(u.PUB.read_text().strip()))
def get(k):
 with urllib.request.urlopen(urllib.request.Request(base+k,headers={'User-Agent':'pv-conferir'}),timeout=60) as r:return r.read()
def check():
 t=time.monotonic()
 try: print('PowerShell',subprocess.run(['powershell.exe','-NoProfile','-NonInteractive','-Command','exit 0'],timeout=12).returncode,time.monotonic()-t)
 except subprocess.TimeoutExpired:print('PowerShell startup timeout >12s')
 print('objetos',sum(p.is_file() for p in out.rglob('*')),flush=True)
 print('build',(d/'and3.log').read_text(errors='replace')[-210:])
 print('env',u.ENV_PADRAO.exists())
 p=Path(os.environ['APPDATA'])/'orca/logs/main.trace.ndjson'
 if p.exists():
  with p.open('rb') as f:
   f.seek(max(0,p.stat().st_size-2000000))
   ls=[l.lower() for l in f if b'hook' in l.lower()]
   print('events',len(ls),'timeouts',sum(b'timeout' in l for l in ls))
def main():
 e=u.ler_env(u.ENV_PADRAO)
 s=boto3.client('s3',endpoint_url='https://'+e['R2_CONTA']+'.r2.cloudflarestorage.com',region_name='auto',aws_access_key_id=e['R2_ESCRITA_ID'],aws_secret_access_key=e['R2_ESCRITA_SEGREDO'])
 b=e['R2_BALDE']
 key='canal/estavel.json'
 def read(k):return s.get_object(Bucket=b,Key=k)['Body'].read()
 def put(k,data,**kw):return s.put_object(Bucket=b,Key=k,Body=data,CacheControl='no-cache',ContentType='text/plain' if k.endswith('.sig') else 'application/json',**kw)
 old=s.get_object(Bucket=b,Key=key)
 raw=old['Body'].read()
 backup=d/'canal-0.1.0.json'
 if 'rollback' in sys.argv:
  assert raw==(out/key).read_bytes()
  put(key,backup.read_bytes(),IfMatch=old['ETag'])
  assert read(key)==backup.read_bytes()
  return
 assert json.loads(raw)==json.loads(get(key))=={'versao':'0.1.0','manifesto':'versoes/0.1.0/manifesto.json'}
 if not backup.exists():backup.write_bytes(raw)
 assert backup.read_bytes()==raw
 before=json.loads(raw)['manifesto']
 pub.verify(base64.b64decode(get(before+'.sig')),get(before))
 print('canal anterior verificado',flush=True)
 if 'audit' in sys.argv:return
 subprocess.run([sys.executable,'tools/distribuicao/empacotar.py','conferir','--saida',out,'--chave-publica',u.PUB],check=True)
 c,objs,vers,can=u.arquivos(out,'estavel')
 assert c['versao']=='0.1.1'
 man=json.loads(vers[0].read_bytes())
 source=root.parent/'PipaVerse-Web/Build/Windows-Modos'
 paths={r['caminho'] for r in man['arquivos']}
 assert {'PipaVerse.exe','GameAssembly.dll','UnityPlayer.dll'}<=paths
 assert sum(p.startswith('PipaVerse_Data/StreamingAssets/aa/') for p in paths)==2480
 assert not any(p.lower().endswith(('.log','.pdb','.key','.env','.bak')) or 'DontShip' in p or 'DoNotShip' in p or 'build_report' in p for p in paths)
 assert hashlib.sha256((source/'GameAssembly.dll').read_bytes()).hexdigest()=='d827b86a49122b03570043b645d74b05b48a3e37903ccb775c4fb564f508ce33'
 files={u.chave(out,f):f for f in objs}
 expected={urllib.parse.urljoin(base+c['manifesto'],r['url'])[len(base):]:r.get('sha256_baixado',r['sha256']) for r in man['arquivos']}
 assert files.keys()==expected.keys()
 print('objects',len(files),flush=True)
 def upload(k):
  f=files[k]
  try:
   h=s.head_object(Bucket=b,Key=k)
   assert h['ContentLength']==f.stat().st_size
   return 0
  except s.exceptions.ClientError as ex:
   if ex.response['ResponseMetadata']['HTTPStatusCode']!=404:raise
  s.upload_file(str(f),b,k,ExtraArgs={'ContentType':'application/octet-stream','CacheControl':'public, max-age=31536000, immutable'})
  assert s.head_object(Bucket=b,Key=k)['ContentLength']==f.stat().st_size
  return f.stat().st_size
 def verify(k):
  with urllib.request.urlopen(urllib.request.Request(base+k,headers={'User-Agent':'pv-conferir'}),timeout=120) as r:
   h=hashlib.sha256()
   for part in iter(lambda:r.read(1048576),b''):h.update(part)
   assert h.hexdigest()==expected[k]
 with cf.ThreadPoolExecutor(6) as pool:
  sent=list(pool.map(upload,sorted(files,key=lambda k:-files[k].stat().st_size)))
  print('uploaded',sum(bool(n) for n in sent),sum(sent),flush=True)
  for f in vers:
   k=u.chave(out,f)
   try:put(k,f.read_bytes(),IfNoneMatch='*')
   except s.exceptions.ClientError as ex:
    if ex.response['ResponseMetadata']['HTTPStatusCode']!=412:raise
   assert read(k)==f.read_bytes()==get(k)
  pub.verify(base64.b64decode(get(c['manifesto']+'.sig')),get(c['manifesto']))
  installed={r['sha256'] for r in json.loads(get(before))['arquivos']}
  checks={urllib.parse.urljoin(base+c['manifesto'],r['url'])[len(base):] for r in man['arquivos'] if r['sha256'] not in installed or r['caminho'] in ('PipaVerse.exe','UnityPlayer.dll','GameAssembly.dll')}
  print('checking public downloads',len(checks),flush=True)
  list(pool.map(verify,checks))
 assert read(key)==raw
 put(key,can.read_bytes(),IfMatch=old['ETag'])
 assert read(key)==can.read_bytes()
 print('R2 updated',flush=True)
 assert get(key)==can.read_bytes()
 print('0.1.1 public OK',flush=True)
try:
 if 'audit' in sys.argv:check()
 main()
except Exception as ex:
 import traceback
 print(type(ex).__name__,[f.lineno for f in traceback.extract_tb(ex.__traceback__) if f.filename==__file__],getattr(ex,'response',{}).get('ResponseMetadata',{}).get('HTTPStatusCode'),getattr(ex,'code',None),flush=True)
 sys.exit(1)
