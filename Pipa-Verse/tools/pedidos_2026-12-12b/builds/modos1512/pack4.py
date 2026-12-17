from pathlib import Path
import subprocess as sp,sys,time,hashlib,pathlib,zipfile,json,os
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
web=root.parent/'PipaVerse-Web'
apk=web/'Build/Android/PipaVerse.apk'
eng=Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data/PlaybackEngines/AndroidPlayer')
bt=eng/'SDK/build-tools/36.0.0'
adb=str(eng/'SDK/platform-tools/adb.exe')
os.environ['JAVA_HOME']=str(eng/'OpenJDK')
def check(*args):return sp.check_output(list(map(str,args))).decode('utf8','replace')
def sig(path):
 x=check(eng/'OpenJDK/bin/java.exe','-jar',bt/'lib/apksigner.jar','verify','--print-certs',path)
 return next(t for t in x.splitlines() if 'certificate SHA-256 digest:' in t)
if 'status' in sys.argv:
 print(time.ctime(),flush=True)
 print((d/'and4.log').read_text(errors='replace')[-320:])
 print(check(adb,'-d','shell','dumpsys','package','com.PipaVerse.PipaVerse').split('versionCode=')[-1][:3])
 print(check(adb,'-d','shell','ls','-l','/sdcard/Download/PipaVerse-modos*'))
 sys.exit()
assert '[ModosBuild] result=Succeeded errors=0' in (d/'and4.log').read_text(errors='replace')
assert sig(apk)==sig(str(apk)+'.v2')
check(bt/'zipalign.exe','-c','4',apk)
pkg=check(bt/'aapt.exe','dump','badging',apk).splitlines()[0]
assert "versionCode='4'" in pkg
print(pkg,flush=True)
p=apk

src=Path('../PipaVerse-Web/Library/com.unity.addressables/aa/Android')
with zipfile.ZipFile(p) as z:
 names=set(z.namelist())
 assert z.testzip() is None
 assert json.loads(z.read('assets/aa/settings.json'))['m_buildTarget']=='Android'
 assert all('lib/arm64-v8a/'+n in names for n in ['libunity.so','libil2cpp.so'])
 assert any('cidadenucleo_scenes_reelocity' in n for n in names)
 assert z.read('assets/aa/catalog.bin')==(src/'catalog.bin').read_bytes()
 files=[f for f in src.rglob('*') if f.is_file()]
 assert len(files)==2480
 for f in files:assert z.getinfo('assets/aa/'+f.relative_to(src).as_posix()).file_size==f.stat().st_size
 print('CRC OK, ARM64, catalogo e',len(files),'arquivos da cidade',p.stat().st_size)

v='4'

print('SHA256',hashlib.file_digest(apk.open('rb'),'sha256').hexdigest(),flush=True)
driver=web/'Assets/WebOtimizar/Editor/ModosBuild.cs'
if driver.exists() and driver.read_bytes()==(d/'And4.cs').read_bytes():
 for p in [driver,Path(str(driver)+'.meta')]:
  if p.exists():p.rename(d/p.name.replace('ModosBuild','FinalBuild'))
sp.run([sys.executable,'tools/web/sincronizar.py','--conferir-pipeline'],check=True)
if sp.run([adb,'-d','get-state']).returncode:sys.exit(2)
tmp='/data/local/tmp/pv1512v'+v
dst='/sdcard/Download/PipaVerse-modos'+v+'.apk'
part=pathlib.Path('tools/pedidos_2026-12-12b/builds/modos1512/usb'+v+'.part')
def run(*args):
 return sp.check_output([adb,'-d',*args],timeout=200,stderr=sp.STDOUT).decode().strip()
def sh(cmd):return run('shell',cmd)
def sha(path):return sh('sha256sum '+path).split()[0]
sh('mkdir -p '+tmp+' && test ! -e '+dst)
total=hashlib.sha256()
with open(apk,'rb') as f:
 i=0
 while data:=f.read(64*1024*1024):
  total.update(data)
  path=tmp+'/%03d'%i
  part.write_bytes(data)
  for retry in range(8):
   try:
    if sh('stat -c %s '+path+' 2>/dev/null || echo 0')!=str(len(data)):run('push','-Z',str(part),path)
    if sh('stat -c %s '+path)==str(len(data)):break
   except Exception as e:print(type(e).__name__,flush=True);time.sleep(3)
  else:raise RuntimeError(path)
  i+=1
  if i%10==0:print(i,flush=True)
part.unlink()
print('joining',i,flush=True)
sh('cat '+tmp+'/[0-9][0-9][0-9] > '+dst+'.part')
assert sha(dst+'.part')==total.hexdigest()
sh('test ! -e '+dst+' && mv '+dst+'.part '+dst)
print('OK',dst,total.hexdigest(),flush=True)
sh('rm '+' '.join(tmp+'/%03d'%j for j in range(i))+' && rmdir '+tmp)
