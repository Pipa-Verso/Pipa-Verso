from pathlib import Path
import sys,subprocess,shutil,os
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
web=root.parent/'PipaVerse-Web'
unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor')
assert not (web/'Temp/UnityLockfile').exists()
driver=web/'Assets/WebOtimizar/Editor/ModosBuild.cs'
new=(d/'And5.cs').read_bytes().replace(b'bundleVersionCode = 5;',b'bundleVersionCode = 6;')
assert b'bundleVersionCode = 6;' in new and not driver.exists()
driver.write_bytes(new)
(d/'And6.cs').write_bytes(new)
apk=web/'Build/Android/PipaVerse.apk'
apk.rename(str(apk)+'.v5')
shutil.copy2(web/'Build/Android/build_report_codex.txt',d/'report_and5.txt')
print('Android 6',flush=True)
sys.exit(subprocess.call([unity/'Unity.exe','-batchmode','-quit','-buildTarget','Android','-projectPath',web,'-executeMethod','PipaVerse.Web.ModosBuild.Build','-logFile',d/'and6.log'],creationflags=subprocess.CREATE_NO_WINDOW))
