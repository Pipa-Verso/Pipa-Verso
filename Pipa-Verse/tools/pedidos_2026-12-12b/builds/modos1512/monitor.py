from pathlib import Path
import subprocess as sp,datetime
print(datetime.datetime.now(),flush=True)
print((Path(__file__).parent/'and3.log').read_bytes()[-450:].decode('utf8','replace'),flush=True)
import psutil
print(psutil.virtual_memory().available)
for p in psutil.process_iter(['name','pid']):
 if p.name().lower() in ('unity.exe','java.exe','adb.exe','pipaverse.exe','bee_backend.exe','il2cpp.exe','powershell.exe'):
  print(p.pid,p.name(),p.cpu_times().user,p.io_counters().write_bytes,flush=True)
adb='C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
pid=sp.check_output([adb,'-d','shell','pidof','com.PipaVerse.PipaVerse'],timeout=10).decode().strip()
lines=sp.check_output([adb,'-d','logcat','-d','--pid='+pid,'-s','Unity'],timeout=12).decode('utf8','replace')
for tag in ['[MenuLeve]','[Lobby] sala','[Ativacao] FIM','Exception','[RedeCidade]']:print(tag,lines.count(tag))
