from pathlib import Path
import sys,subprocess,shutil,os
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
web=root.parent/'PipaVerse-Web'
unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor')
assert not (web/'Temp/UnityLockfile').exists()
driver=web/'Assets/WebOtimizar/Editor/ModosBuild.cs'
new=(d/'And4.cs').read_bytes().replace(b'bundleVersionCode = 4;',b'bundleVersionCode = 5;')
assert b'bundleVersionCode = 5;' in new and not driver.exists()
driver.write_bytes(new)
(d/'And5.cs').write_bytes(new)
apk=web/'Build/Android/PipaVerse.apk'
apk.rename(str(apk)+'.v4')
shutil.copy2(web/'Build/Android/build_report_codex.txt',d/'report_and4.txt')
print('Android 5',flush=True)
sys.exit(subprocess.call([unity/'Unity.exe','-batchmode','-quit','-buildTarget','Android','-projectPath',web,'-executeMethod','PipaVerse.Web.ModosBuild.Build','-logFile',d/'and5.log'],creationflags=subprocess.CREATE_NO_WINDOW))
