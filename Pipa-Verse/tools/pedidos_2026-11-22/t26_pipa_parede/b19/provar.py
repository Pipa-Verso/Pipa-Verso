# -*- coding: utf-8 -*-
# T26 b19 — PROVA fora do Unity, tudo em CÓPIAS (pasta nova a cada vez, na pasta temporária): nada é gravado no projeto, a trava real
# não é tocada. Só roda sem tools/.PARAR_MEMORIA (conferido antes de cada compilação):
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python provar.py
# Faz e escreve em b19/PROVA_auto.txt (com horário):
#  1. aplicar --partes laco -> desfazer -> md5 igual ao original; idem laco,fita; idem laco e depois fita por cima (desfaz fita, laco)
#  2. recusa do --aplicar com dono.txt de outro dono na cópia (código 3, arquivos intactos) e aceite com dono.txt "T26"
#  3. compilação (csc do editor, lista do Unity em Library/Bee): laco + corpo (b19_corpo/aplicar.py); laco,fita + corpo; em cada uma o
#     t26_teste.cs da cópia, e os dois scripts de editor das guarnições, contra o Assembly-CSharp recém-compilado
# Também gera t26_guarnicoes_colisor_aplicar.cs (cópia do t26_guarnicoes_colisor.cs com MODO = "aplicar").
import os, sys, io, subprocess, shutil, hashlib, tempfile, datetime
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
P = os.path.join(RAIZ, "PipaVerse-Unity63"); SCR = os.path.join(P, r"Assets\PipaVerse\Scripts")
U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag")
PARAR = os.path.join(RAIZ, r"tools\.PARAR_MEMORIA")
ORIG = {"Pipa.cs": os.path.join(SCR, "Pipa.cs"), "CaudaFisica.cs": os.path.join(SCR, "CaudaFisica.cs"), "PipaParede.cs": os.path.join(SCR, "PipaParede.cs"),
        "t26_teste.cs": os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs")}
APL = os.path.join(AQUI, "aplicar.py"); CORPO = os.path.join(RAIZ, r"tools\pedidos_2026-11-22\t26_pipa_parede\b19_corpo\aplicar.py")
G1 = os.path.join(AQUI, "t26_guarnicoes_colisor.cs"); G2 = os.path.join(AQUI, "t26_guarnicoes_colisor_aplicar.cs")
SAI = []; RUIM = [0]


def L(s=""):
    print(s); SAI.append(s)


def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()


def copia():
    c = tempfile.mkdtemp(prefix="t26_b19_")
    for n, p in ORIG.items(): shutil.copyfile(p, os.path.join(c, n))
    return c


def py(script, *a):
    r = subprocess.run([sys.executable, script] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    return r.returncode, (r.stdout + r.stderr).strip()


def iguais(c): return all(md5(os.path.join(c, n)) == md5(p) for n, p in ORIG.items())


def confere(ok, texto):
    L(("  OK    " if ok else "  FALHA ") + texto); RUIM[0] += 0 if ok else 1


def csc(nome, linhas, c):
    if os.path.exists(PARAR): L("  NÃO COMPILADO (%s): tools/.PARAR_MEMORIA existe" % nome); RUIM[0] += 1; return -1
    rsp = os.path.join(c, nome + ".rsp"); io.open(rsp, "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    erros = [l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")]
    L("  %s %s: %d erros (código de saída %d) às %s" % ("OK    " if not erros and r.returncode == 0 else "FALHA ", nome, len(erros), r.returncode, datetime.datetime.now().strftime("%H:%M:%S")))
    for l in erros[:15]: L("        " + l[:300])
    RUIM[0] += 1 if erros or r.returncode else 0
    return len(erros)


def base(rsp, dll, c, troca):
    out = []
    for l in io.open(os.path.join(BEE, rsp), encoding="utf-8-sig").read().splitlines():
        if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:"): continue
        if l.startswith("-out:"): l = '-out:"%s"' % os.path.join(c, dll)
        k = l.strip('"').replace("\\", "/")
        if k in troca: l = '"%s"' % os.path.join(c, troca[k])
        out.append(l)
    return out


def compilar(c, rotulo, com_cauda):
    troca = {"Assets/PipaVerse/Scripts/Pipa.cs": "Pipa.cs", "Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede.cs"}
    if com_cauda: troca["Assets/PipaVerse/Scripts/CaudaFisica.cs"] = "CaudaFisica.cs"
    jogo = base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
    tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
    for d_, _, fs_ in os.walk(SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
        if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
        for f_ in fs_:
            rel = os.path.relpath(os.path.join(d_, f_), P).replace("\\", "/")
            if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
    if csc("Assembly-CSharp [%s]" % rotulo, jogo, c) != 0: return
    ed = base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
    ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
    ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
    for nome, arq in (("t26_teste.cs [%s]" % rotulo, os.path.join(c, "t26_teste.cs")), ("t26_guarnicoes_colisor.cs", G1), ("t26_guarnicoes_colisor_aplicar.cs", G2)):
        csc(nome, ed + ['-out:"%s"' % os.path.join(c, "ed_%d.dll" % len(SAI)), '"%s"' % arq], c)


def main():
    L("T26 b19 — PROVA automática (provar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    s = io.open(G1, encoding="utf-8").read(); a = 'const string MODO = "conferir";'
    assert s.count(a) == 1
    io.open(G2, "w", encoding="utf-8", newline="\n").write(s.replace(a, 'const string MODO = "aplicar";'))
    L("gerado t26_guarnicoes_colisor_aplicar.cs (MODO = \"aplicar\": MeshCollider com a malha do LOD2)")
    L("md5 dos originais: " + "; ".join("%s %s" % (n, md5(p)) for n, p in ORIG.items()))
    L(""); L("1. APLICAR -> DESFAZER (md5 igual ao original), em cópias")
    for partes in ("laco", "laco,fita"):
        c = copia(); r1, o1 = py(APL, "--aplicar", "--partes", partes, "--copia", c); mudou = not iguais(c)
        r2, o2 = py(APL, "--desfazer", "--partes", partes, "--copia", c)
        confere(r1 == 0 and mudou and r2 == 0 and iguais(c), "--partes %s: aplicar (código %d, %d arquivos gravados) -> desfazer (código %d) -> os 4 arquivos com md5 %s ao original" % (partes, r1, o1.count("gravado"), r2, "IGUAL" if iguais(c) else "DIFERENTE"))
    c = copia(); r1, _ = py(APL, "--aplicar", "--partes", "laco", "--copia", c); r2, _ = py(APL, "--aplicar", "--partes", "fita", "--copia", c)
    r3, o3 = py(APL, "--desfazer", "--partes", "laco", "--copia", c); meio = not iguais(c)
    r4, _ = py(APL, "--desfazer", "--partes", "fita", "--copia", c); r5, _ = py(APL, "--desfazer", "--partes", "laco", "--copia", c)
    confere(r1 == 0 and r2 == 0 and r3 != 0 and meio and r4 == 0 and r5 == 0 and iguais(c), "laco, depois fita por cima (códigos %d, %d); desfazer laco antes da fita é recusado para o arquivo que a fita mudou (código %d); desfazer fita e depois laco (códigos %d, %d) -> md5 %s ao original" % (r1, r2, r3, r4, r5, "IGUAL" if iguais(c) else "DIFERENTE"))
    c = copia(); r, o = py(APL, "--aplicar", "--partes", "fita", "--copia", c)
    confere(r != 0 and iguais(c), "--partes fita sem o laço aplicado: recusado (código %d), arquivos intactos" % r)
    L(""); L("2. TRAVA (dono.txt DENTRO da cópia; a trava real não é lida nem tocada)")
    c = copia(); io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("P03 — bancos — teste\n")
    r, o = py(APL, "--aplicar", "--partes", "laco,fita", "--copia", c)
    confere(r == 3 and iguais(c), "dono.txt de outro dono: --aplicar RECUSADO (código %d), arquivos intactos: %s" % (r, o.splitlines()[-1][:110] if o else ""))
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T26 — teste\n")
    r, o = py(APL, "--aplicar", "--partes", "laco,fita", "--copia", c)
    confere(r == 0 and not iguais(c), "dono.txt com T26: --aplicar aceito (código %d)" % r)
    for a_ in ([], ["--aplicar"], ["--aplcar", "--partes", "laco"], ["--help"]):
        r, o = py(APL, *a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso (nada gravado)" % (" ".join(a_) or "(sem argumento)", r))
    L(""); L("3. COMPILAÇÃO fora do Unity (csc do editor 6000.3.25f1), junto com o patch do CORPO (b19_corpo/aplicar.py)")
    for partes in ("laco", "laco,fita"):
        c = copia(); r1, o1 = py(APL, "--aplicar", "--partes", partes, "--copia", c); r2, o2 = py(CORPO, "--aplicar", "--copia", c)
        confere(r1 == 0 and r2 == 0, "cópia com --partes %s (código %d) + corpo por cima (código %d)%s" % (partes, r1, r2, "" if r2 == 0 else ": " + " | ".join(o2.splitlines()[:6])[:500]))
        if r1 == 0 and r2 == 0: compilar(c, partes + " + corpo", "fita" in partes)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if RUIM[0] == 0 else "%d FALHA(S)" % RUIM[0]))
    io.open(os.path.join(AQUI, "PROVA_auto.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
    sys.exit(1 if RUIM[0] else 0)


if __name__ == "__main__":
    main()
