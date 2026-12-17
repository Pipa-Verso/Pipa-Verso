# 11/11/2026 (T13 som dos carros, copiado de tools/perseguicao): compila o Assembly-CSharp FORA do editor com o .rsp do próprio Unity (Library/Bee, o mais novo),
# trocando os .cs que a perseguição altera/acrescenta pelas cópias de tools/perseguicao/unity/Scripts. Não grava nada no Assets.
#   python "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/compilar.py"
import glob, os, subprocess, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
AQUI = os.path.dirname(os.path.abspath(__file__))
NOVO = os.path.join(AQUI, "unity", "Scripts")
SAIDA = os.path.join(AQUI, "compilado"); os.makedirs(SAIDA, exist_ok=True)
rsps = sorted(glob.glob(os.path.join(RAIZ, "Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp")), key=os.path.getmtime)
rsp = rsps[-1]
linhas = open(rsp, encoding="utf-8-sig").read().splitlines()
novos = {}
for g in glob.glob(os.path.join(NOVO, "**/*.cs"), recursive=True):
    rel = "Assets/PipaVerse/Scripts/" + os.path.relpath(g, NOVO).replace(os.sep, "/")
    novos[rel] = g.replace(os.sep, "/")
out, vistos = [], set()
for l in linhas:
    if l.startswith("-out:"): out.append('-out:"%s"' % os.path.join(SAIDA, "Assembly-CSharp.dll").replace(os.sep, "/")); continue
    if l.startswith("-refout:"): out.append('-refout:"%s"' % os.path.join(SAIDA, "Assembly-CSharp.ref.dll").replace(os.sep, "/")); continue
    if l.startswith('"') and l.endswith('.cs"'):
        rel = l.strip('"')
        if rel in novos: out.append('"%s"' % novos[rel]); vistos.add(rel); continue
        if not os.path.exists(os.path.join(RAIZ, rel)): continue   # apagado depois do rsp
        out.append(l); continue
    out.append(l)
# .cs do Assets que entraram depois do rsp (outros agentes)
listados = set(l.strip('"') for l in linhas if l.startswith('"') and l.endswith('.cs"'))
for f in glob.glob(os.path.join(RAIZ, "Assets/PipaVerse/Scripts/**/*.cs"), recursive=True):
    rel = os.path.relpath(f, RAIZ).replace(os.sep, "/")
    if rel not in listados and "/Editor/" not in rel and rel not in novos: out.append('"%s"' % rel)
for rel, g in novos.items():
    if rel not in vistos: out.append('"%s"' % g)
for extra in sys.argv[1:]: out.append('"%s"' % extra.replace(os.sep, "/"))   # ex.: o teste em Play (só para conferir que compila)
meu = os.path.join(SAIDA, "a.rsp")
open(meu, "w", encoding="utf-8").write("\n".join(out) + "\n")
ed = r"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
r = subprocess.run([ed + "/NetCoreRuntime/dotnet.exe", "exec", ed + "/DotNetSdkRoslyn/csc.dll", "@" + meu], cwd=RAIZ, capture_output=True, text=True, encoding="utf-8", errors="replace")
txt = r.stdout + r.stderr
erros = sorted(set(l for l in txt.splitlines() if "error CS" in l))
avisos_meus = sorted(set(l for l in txt.splitlines() if "warning CS" in l and "somveiculos" in l.lower() or "sonscidade" in l.lower()))
print("rsp:", rsp)
print("arquivos do T13:", len(novos), "| saída", r.returncode, "| error CS:", len(erros))
for l in erros[:80]: print(l)
for l in avisos_meus[:40]: print(l)
sys.exit(1 if erros else 0)
