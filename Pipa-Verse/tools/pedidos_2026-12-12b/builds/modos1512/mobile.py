from pathlib import Path
import sys,subprocess,shutil,os
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
web=root.parent/'PipaVerse-Web'
unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor')
assert not (web/'Temp/UnityLockfile').exists()
rel='Assets/PipaVerse/Scripts/Mundo/OrcamentoVideo.cs'
src=root/'PipaVerse-Unity63'/rel
dst=web/rel
bak=d/'OrcamentoVideo.v3.cs'
if not bak.exists():
 assert src.read_bytes()==dst.read_bytes()
 shutil.copy2(src,bak)
s=bak.read_text('utf-8-sig')
s=s.replace('        public static bool Minimo => VramMb', '''        // O Android compartilha memória. Usar o orçamento leve também quando
        // o driver reporta mais VRAM que a faixa das placas integradas de PC.
#if UNITY_ANDROID && !UNITY_EDITOR
        static bool Celular => true;
#else
        static bool Celular => false;
#endif
        public static bool Minimo => Celular || VramMb''')
s=s.replace('600f / Screen.height','(Celular ? 480f : 600f) / Screen.height').replace('            if (!Arg("-hdr-on"))','''            // Reconstrução da cena sem o passe FSR. O Canvas de sobreposição mantém a resolução.
            if (Celular) urp.upscalingFilter = UpscalingFilterSelection.Linear;
            if (!Arg("-hdr-on"))''')
s=s.replace('Mathf.Min(normal, RAIO_MORADORES_MINIMO)','Mathf.Min(normal, Celular ? 32f : RAIO_MORADORES_MINIMO)').replace('Mathf.Min(normal, 30)','Mathf.Min(normal, Celular ? 15 : 30)')
assert s.count('Celular')==7
data=(s.replace('\n','\r\n') if b'\r\n' in bak.read_bytes() else s).encode('utf-8-sig' if bak.read_bytes().startswith(b'\xef\xbb\xbf') else 'utf8')
for f in [src,dst]:assert f.read_bytes() in [bak.read_bytes(),data]
for f in [src,dst]:f.write_bytes(data)
driver=web/'Assets/WebOtimizar/Editor/ModosBuild.cs'
new=(d/'And3.cs').read_bytes().replace(b'bundleVersionCode = 3;',b'bundleVersionCode = 4;')
assert b'bundleVersionCode = 4;' in new and driver.read_bytes() in [new,(d/'And3.cs').read_bytes()]
driver.write_bytes(new)
(d/'And4.cs').write_bytes(new)
apk=web/'Build/Android/PipaVerse.apk'

apk.rename(str(apk)+'.v3')
shutil.copy2(web/'Build/Android/build_report_codex.txt',d/'report_and3.txt')
print('Android 4',flush=True)
sys.exit(subprocess.call([unity/'Unity.exe','-batchmode','-quit','-buildTarget','Android','-projectPath',web,'-executeMethod','PipaVerse.Web.ModosBuild.Build','-logFile',d/'and4.log'],creationflags=subprocess.CREATE_NO_WINDOW))
