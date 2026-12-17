import subprocess as sp  
adb='C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
pid=sp.check_output([adb,'-d','shell','pidof','com.PipaVerse.PipaVerse'],timeout=10).decode().strip()
lines=sp.check_output([adb,'-d','logcat','-d','--pid='+pid,'-s','Unity'],timeout=12).decode('utf8','replace')
for tag in ['[MenuLeve]','[Lobby] sala','[Ativacao] FIM','Exception','[RedeCidade]']:print(tag,lines.count(tag))
