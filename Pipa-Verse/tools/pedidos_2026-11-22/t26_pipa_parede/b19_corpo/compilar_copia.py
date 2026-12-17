# -*- coding: utf-8 -*-
# T26 b19_corpo: compila FORA do Unity (csc do próprio editor, com o arquivo de resposta que o Unity gerou em Library/Bee) o
# Assembly-CSharp trocando os arquivos pelos da CÓPIA. Não grava nada no projeto: as saídas vão para a pasta da cópia.
#   python compilar_copia.py PASTA_DA_COPIA
# PASTA_DA_COPIA tem PipaParede.cs (já com o patch: aplicar.py --aplicar --copia PASTA). Se a pasta também tiver Pipa.cs e/ou
# CaudaFisica.cs (cópias com o patch da cauda), eles entram no lugar dos do projeto: é a prova de que os dois patches convivem.
# Rodar só sem tools/.PARAR_MEMORIA:  [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar_copia.py PASTA
import os, sys, subprocess, io
P = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
if os.path.exists(r"D:\Pipa Verse\Pipa-Verse\tools\.PARAR_MEMORIA"):
    print("tools/.PARAR_MEMORIA existe: não compilo agora."); sys.exit(4)
C = os.path.abspath(sys.argv[1])
TROCA = {"Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede", "Assets/PipaVerse/Scripts/Pipa.cs": "Pipa", "Assets/PipaVerse/Scripts/CaudaFisica.cs": "CaudaFisica"}
out = []; trocados = []
for l in io.open(os.path.join(BEE, "Assembly-CSharp.rsp"), encoding="utf-8-sig").read().splitlines():
    if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:"): continue
    if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(C, "Assembly-CSharp.dll")
    k = l.strip('"').replace("\\", "/")
    if k in TROCA and os.path.exists(os.path.join(C, TROCA[k] + ".cs")): l = '"%s"' % os.path.join(C, TROCA[k] + ".cs"); trocados.append(TROCA[k])
    out.append(l)
assert "PipaParede" in trocados, "PipaParede.cs tem que estar na lista do Unity e na pasta da cópia"
# .cs novo no disco que a lista do Unity ainda não tem (outra sessão): entra, senão o erro é do arquivo dela e não deste patch
tem = {l.strip('"').replace("\\", "/").lower() for l in out if l.endswith('.cs"')}; novos_cs = []
for d_, _, fs_ in os.walk(os.path.join(P, "Assets", "PipaVerse", "Scripts")):
    if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
    for f_ in fs_:
        rel = os.path.relpath(os.path.join(d_, f_), P).replace("\\", "/")
        if f_.endswith(".cs") and rel.lower() not in tem and rel not in TROCA: novos_cs.append(rel)
if novos_cs:
    print("arquivos .cs novos no disco que a lista do Unity ainda não tem (acrescentados): %s" % ", ".join(novos_cs)); out += ['"%s"' % r for r in novos_cs]
rsp = os.path.join(C, "Assembly-CSharp.rsp")
io.open(rsp, "w", encoding="utf-8").write("\n".join(out) + "\n")
r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
avisos = [l for l in (r.stdout + r.stderr).splitlines() if ": warning " in l and "PipaParede" in l and C.lower() in l.lower()]
print("Assembly-CSharp com a cópia de %s: %d arquivos .cs, %d erros, %d avisos no PipaParede.cs da cópia (código de saída %d)" % (" + ".join(trocados), sum(1 for l in out if l.startswith('"') and l.endswith('.cs"')), len(erros), len(avisos), r.returncode))
for l in erros[:30] + avisos[:10]: print("   ", l)
sys.exit(1 if erros or r.returncode else 0)
