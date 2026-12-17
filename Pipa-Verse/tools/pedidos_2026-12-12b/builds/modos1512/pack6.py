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
 print((d/'and6.log').read_text(errors='replace')[-320:])
 print(check(adb,'-d','shell','dumpsys','package','com.PipaVerse.PipaVerse').split('versionCode=')[-1][:3])
 print(check(adb,'-d','shell','ls','-l','/sdcard/Download/PipaVerse-modos*'))
 sys.exit()
assert '[ModosBuild] result=Succeeded errors=0' in (d/'and6.log').read_text(errors='replace')
assert sig(apk)==sig(str(apk)+'.v2')
check(bt/'zipalign.exe','-c','4',apk)
pkg=check(bt/'aapt.exe','dump','badging',apk).splitlines()[0]
assert "versionCode='6'" in pkg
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

v='6'

print('SHA256',hashlib.file_digest(apk.open('rb'),'sha256').hexdigest(),flush=True)
driver=web/'Assets/WebOtimizar/Editor/ModosBuild.cs'
if driver.exists() and driver.read_bytes()==(d/'And6.cs').read_bytes():
 for p in [driver,Path(str(driver)+'.meta')]:
  if p.exists():p.rename(d/p.name.replace('ModosBuild','FinalBuild6'))
sp.run([sys.executable,'tools/web/sincronizar.py','--conferir-pipeline'],check=True)
