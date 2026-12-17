# -*- coding: utf-8 -*-
"""P09: compilação A SECO do Assembly-CSharp com o patch do P09, sem tocar no Assets nem no Unity.
Aplica o aplicar.py numa CÓPIA (--copia), monta um .rsp a partir do último do Bee (Library/Bee/artifacts/1900b0aE.dag), troca os
arquivos mexidos pelos da cópia, junta os novos e roda o csc do próprio Unity 6000.3.25f1. Saída (dll) só na pasta temporária.
Uso: python -I compilar_seco.py [--fonte DIR]   (DIR = árvore Scripts já com o patch do P04, para testar por cima dele)
"""
import os, re, subprocess, sys, tempfile, shutil

PROJ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
RSP = PROJ + "/Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp"
UNITY = r"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
AQUI = os.path.dirname(os.path.abspath(__file__))
PREF = "Assets/PipaVerse/Scripts/"

def main():
    tmp = os.path.join(tempfile.gettempdir(), "p09_compilar_seco"); shutil.rmtree(tmp, ignore_errors=True); os.makedirs(tmp)
    scr = os.path.join(tmp, "Scripts").replace("\\", "/")
    extra = []
    if "--fonte" in sys.argv: extra = ["--fonte", sys.argv[sys.argv.index("--fonte") + 1]]
    r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, "aplicar.py"), "--copia", scr] + extra, capture_output=True, text=True)
    print(r.stdout.strip(), r.stderr.strip())
    if r.returncode != 0: return 1
    # o conserto do PovoarCidade (só com --nav, depois de refazer o NavMesh) também entra na compilação a seco
    r = subprocess.run([sys.executable, "-I", os.path.join(AQUI, "aplicar.py"), "--nav", "--copia", scr] + extra, capture_output=True, text=True)
    print(r.stdout.strip(), r.stderr.strip())
    if r.returncode != 0: return 1
    trocados = {}
    for raiz, _, fs in os.walk(scr):
        for f in fs:
            full = os.path.join(raiz, f).replace("\\", "/"); trocados[PREF + full[len(scr) + 1:]] = full
    # fonte alternativa (patch do P04): os arquivos dela que não são do P09 também entram
    if extra:
        src = extra[1].replace("\\", "/")
        for raiz, _, fs in os.walk(src):
            for f in fs:
                if f.endswith(".cs"):
                    full = os.path.join(raiz, f).replace("\\", "/"); trocados.setdefault(PREF + full[len(src) + 1:], full)
    linhas = open(RSP, encoding="utf-8").read().splitlines()
    out, fontes = [], set()
    for l in linhas:
        if l.startswith("-out:"): l = f'-out:"{tmp}/Assembly-CSharp.dll"'
        elif l.startswith("-refout:"): l = f'-refout:"{tmp}/Assembly-CSharp.ref.dll"'
        elif l.startswith('"Assets/') and l.endswith('.cs"'):
            rel = l.strip('"'); fontes.add(rel)
            if rel in trocados: l = f'"{trocados[rel]}"'
            elif not os.path.exists(os.path.join(PROJ, rel)): continue   # apagado depois do último build do editor
        out.append(l)
    for rel, full in trocados.items():
        if rel not in fontes: out.append(f'"{full}"')
    # .cs de jogo criados depois do último rsp (fora de Editor/ e de asmdef) também entram
    novosDisco = []
    for raiz, _, fs in os.walk(PROJ + "/Assets/PipaVerse/Scripts"):
        for f in fs:
            if not f.endswith(".cs"): continue
            rel = os.path.join(raiz, f).replace("\\", "/")[len(PROJ) + 1:]
            if "/Editor/" in rel or rel in fontes or rel in trocados: continue
            out.append(f'"{rel}"'); novosDisco.append(rel)
    if novosDisco: print("também entram (novos no disco desde o rsp):", novosDisco)
    rsp2 = os.path.join(tmp, "p09.rsp"); open(rsp2, "w", encoding="utf-8").write("\n".join(out) + "\n")
    r = subprocess.run([UNITY + "/NetCoreRuntime/dotnet.exe", "exec", UNITY + "/DotNetSdkRoslyn/csc.dll", "/nostdlib", "/noconfig", "/shared", "@" + rsp2],
                       cwd=PROJ, capture_output=True, text=True, encoding="utf-8", errors="replace")
    txt = r.stdout + r.stderr
    erros = [l for l in txt.splitlines() if "error CS" in l]
    nossos = [l for l in txt.splitlines() if "warning CS" in l and ("p09_compilar_seco" in l)]
    print(f"csc saída {r.returncode}; erros {len(erros)}; avisos nos arquivos do P09 {len(nossos)}")
    for l in erros[:40]: print("  ", l)
    for l in nossos[:20]: print("  aviso:", l)
    print("dll:", os.path.exists(os.path.join(tmp, "Assembly-CSharp.dll")))
    return 0 if not erros else 2

if __name__ == "__main__": sys.exit(main())
