import re,glob,os
D=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade"
cab=re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?",re.M)
for f in glob.glob(D+"/Setores/Perto_*.unity")+[D+"/ReeloCity.unity"]:
    parts=cab.split(open(f,encoding='utf-8',errors='replace').read())
    for k in range(1,len(parts),4):
        t,i,b=parts[k],parts[k+1],parts[k+3]
        if t!="1": continue
        n=re.search(r"m_Name: (.*)",b); n=n.group(1).strip() if n else ''
        if 'oste' in n and re.search(r"m_IsActive: 0",b): print(os.path.basename(f),n)
