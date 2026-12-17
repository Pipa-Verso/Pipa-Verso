import re,sys
P="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
g=sys.argv[1]
txt=open(P,encoding='utf-8',errors='replace').read()
for m in re.finditer(r'--- !u!23 &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!)',txt,re.S):
    if g in m.group(2):
        go=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',m.group(2)).group(1)
        n=re.search(r'--- !u!1 &'+go+r'\n.*?m_Name: ([^\n]*)',txt,re.S)
        print(n.group(1) if n else go)
