# -*- coding: utf-8 -*-
# T26 b18 rev4: compila FORA do Unity (csc do próprio editor, com o arquivo de resposta que o Unity gerou em Library/Bee) uma CÓPIA
# dos arquivos com o patch aplicado. Não grava nada no projeto: as saídas vão para a pasta da cópia.
#   python compilar_copia.py PASTA_DA_COPIA [--sem-patch]
# PASTA_DA_COPIA tem Pipa.cs, CaudaFisica.cs, PipaParede.cs e t26_teste.cs (já com o patch: aplicar.py --aplicar --copia PASTA).
# --sem-patch: usa os arquivos de PASTA\antes (para separar erro que já existe no projeto de erro do patch).
import os, sys, subprocess, io
P = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
C = os.path.abspath(sys.argv[1]); SEM = "--sem-patch" in sys.argv
TROCA = {"Assets/PipaVerse/Scripts/Pipa.cs": "Pipa", "Assets/PipaVerse/Scripts/CaudaFisica.cs": "CaudaFisica", "Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede"}


def arq(nome):
    return os.path.join(C, "antes", nome + "_2026-11-23_antes_b18.cs") if SEM else os.path.join(C, nome + ".cs")


def rodar(nome, linhas):
    rsp = os.path.join(C, nome + ("_sem" if SEM else "") + ".rsp")
    io.open(rsp, "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
    print("%s%s: %d arquivos .cs, %d erros (código de saída %d)" % (nome, " SEM o patch" if SEM else " COM o patch", sum(1 for l in linhas if l.startswith('"') and l.endswith('.cs"')), len(erros), r.returncode))
    for l in erros[:30]: print("   ", l)
    return len(erros)


def base(rsp, dll):
    out = []; trocados = 0
    for l in io.open(os.path.join(BEE, rsp), encoding="utf-8-sig").read().splitlines():
        if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:"): continue
        if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(C, dll);
        k = l.strip('"').replace("\\", "/")
        if k in TROCA: l = '"%s"' % arq(TROCA[k]); trocados += 1
        out.append(l)
    return out, trocados


jogo, n = base("Assembly-CSharp.rsp", "Assembly-CSharp.dll")
assert n == 3, "os 3 arquivos do patch têm que estar na lista do Unity (achei %d)" % n
# 24/11: outra sessão pode ter criado .cs que o Unity ainda não pôs na lista dele (Library/Bee): entram na compilação da cópia,
# senão os erros são dos arquivos dela (tipo não encontrado) e não deste patch
tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}; novos_cs = []
for d_, _, fs_ in os.walk(os.path.join(P, "Assets", "PipaVerse", "Scripts")):
    if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
    for f_ in fs_:
        rel = os.path.relpath(os.path.join(d_, f_), P).replace("\\", "/")
        if f_.endswith(".cs") and rel.lower() not in tem and rel not in TROCA: novos_cs.append(rel)
if novos_cs:
    print("arquivos .cs novos no disco que a lista do Unity ainda não tem (acrescentados à compilação): %s" % ", ".join(novos_cs)); jogo += ['"%s"' % r for r in novos_cs]
e1 = rodar("Assembly-CSharp", jogo)
# o teste (tools/ue/rs/t26_teste.cs é compilado pelo relay dentro do editor): só ele, contra o Assembly-CSharp recém-compilado
ed, _ = base("Assembly-CSharp-Editor.rsp", "t26_teste.dll")
ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"'))]
ed = [l for l in ed if "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l]
ed += ['-r:"%s"' % os.path.join(C, "Assembly-CSharp.dll"), '"%s"' % arq("t26_teste")]
e2 = rodar("t26_teste", ed) if e1 == 0 else -1
sys.exit(1 if e1 or e2 else 0)
