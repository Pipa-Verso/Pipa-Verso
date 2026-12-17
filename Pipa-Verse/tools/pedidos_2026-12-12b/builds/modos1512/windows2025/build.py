from pathlib import Path
import subprocess,sys,shutil
qa=Path(__file__).resolve().parent
d=qa.parent
web=Path('../PipaVerse-Web').resolve()
s=Path('PipaVerse-Unity63/Assets/PipaVerse/Scripts')
dest=web/'Assets/PipaVerse/Scripts'
assert not (web/'Temp/UnityLockfile').exists()
driver=web/'Assets/WebOtimizar/Editor/ModosBuild.cs'
assert not driver.exists()
for k in ['JogoGrupoCidade.cs','Demo/TelaAbertura.cs','Online/Unity/GrupoOnline.cs']:
 if not (qa/Path(k).name).exists():shutil.copy2(dest/k,qa/Path(k).name)
 shutil.copy2(s/k,dest/k)
new=(d/'Win3.cs').read_bytes().replace(b'Windows-Modos',b'Windows-Online1512')
driver.write_bytes(new)
log=qa/'win.log'
try:
 sys.exit(subprocess.call(['C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe','-batchmode','-quit','-buildTarget','Win64','-projectPath',web,'-executeMethod','PipaVerse.Web.ModosBuild.Build','-logFile',log],creationflags=subprocess.CREATE_NO_WINDOW))
finally:
 if driver.read_bytes()==new:
  for f in (driver,Path(str(driver)+'.meta')):
   if f.exists():f.rename(qa/(str(log.stat().st_mtime_ns)+f.name))
