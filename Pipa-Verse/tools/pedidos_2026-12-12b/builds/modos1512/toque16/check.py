from pathlib import Path
import subprocess as sp,sys
d=Path(__file__).resolve().parent
ed=Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data')
root=Path('PipaVerse-Unity63')
def read(k):return (root/('Library/Bee/artifacts/'+k+'b0a'+('E' if k=='1900E' else 'P')+'.dag/Assembly-CSharp.rsp')).read_text(encoding='utf-8-sig').splitlines()
live=(root/'Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp').read_text(encoding='utf-8-sig').splitlines()
src=[x for x in live if x.startswith('"Assets/PipaVerse/Scripts/') and x.endswith('.cs"')]
for k in ('1300','1900'):
 rsp=d/(k+'.rsp')
 flags=[x for x in read(k) if not x.startswith(('-out:', '-refout:', '"Assets/PipaVerse/Scripts/'))]
 rsp.write_text('\n'.join(flags+src+['-out:"'+str(d/(k+'.dll'))+'"']),encoding='utf8')
 log=d/(k+'.log')
 with log.open('wb') as out:
  r=sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=root,stdout=out,stderr=sp.STDOUT)
 print(k,len(src),r.returncode,[x[:220] for x in log.read_text(errors='replace').splitlines() if 'error ' in x][:5],flush=True)
