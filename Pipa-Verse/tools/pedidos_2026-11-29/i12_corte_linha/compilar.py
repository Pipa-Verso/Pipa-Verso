# -*- coding: utf-8 -*-
# i12 (29/11/2026): prova fora do Unity, tudo em CÓPIA (pasta temporária nova): aplicador (conferir/aplicar/desfazer/trava) e
# compilação a seco (csc do editor 6000.3.25f1, lista do Unity em Library/Bee) do Assembly-CSharp com os 2 arquivos do i12 e,
# contra ele, do i12_teste.cs. Grava compilacao.txt. Usar com a trava de compilação:
#   [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, shutil, tempfile, datetime
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(AQUI, "..", "..", "pedidos_2026-11-22", "t26_pipa_parede", "b19"))
import provar as P   # só as funções (csc, base, py, md5); o main() dele não roda no import

L = P.L; confere = P.confere; APL = os.path.join(AQUI, "aplicar.py"); ARQS = ["CombateLinha.cs", "AjustesCorteLinha.cs"]


def copia():
    c = tempfile.mkdtemp(prefix="i12_")
    for n in ARQS: shutil.copyfile(os.path.join(P.SCR, n), os.path.join(c, n))
    return c


def main():
    if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    L("i12 — prova do aplicador e compilação a seco em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    for n in ARQS: L("projeto: %s md5 %s" % (n, P.md5(os.path.join(P.SCR, n))))
    L(""); L("1. aplicar.py")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = P.py(APL, *a_); confere(r == 2, "aplicar.py %s -> código %d (só o uso)" % (" ".join(a_) or "(sem argumento)", r))
    c = copia(); m0 = {n: P.md5(os.path.join(c, n)) for n in ARQS}
    r, o = P.py(APL, "--conferir", "--copia", c)
    confere(r == 0 and all(P.md5(os.path.join(c, n)) == m0[n] for n in ARQS), "--conferir na cópia: código %d, nada gravado" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i08 — outra tarefa\n")
    r, _ = P.py(APL, "--aplicar", "--copia", c)
    confere(r == 3 and all(P.md5(os.path.join(c, n)) == m0[n] for n in ARQS), "dono.txt de outra tarefa: --aplicar RECUSADO (código %d)" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i12 corte da linha\n")
    r, _ = P.py(APL, "--aplicar", "--copia", c)
    m1 = {n: P.md5(os.path.join(c, n)) for n in ARQS}
    confere(r == 0 and all(m1[n] == P.md5(os.path.join(AQUI, "novo", n)) for n in ARQS), "dono.txt i12: --aplicar código %d, arquivos = novo/" % r)
    r2, _ = P.py(APL, "--aplicar", "--copia", c)
    confere(r2 == 1, "2º --aplicar RECUSADO (código %d)" % r2)
    L(""); L("2. compilação (Assembly-CSharp com os 2 arquivos do i12 + i12_teste.cs contra ele)")
    troca = {"Assets/PipaVerse/Scripts/%s" % n: n for n in ARQS}
    jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
    tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
    for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem
        if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
        for f_ in fs_:
            rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
            if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
    L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
    if P.csc("Assembly-CSharp [i12]", jogo, c) == 0:
        ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
        ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
        ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll"), '-out:"%s"' % os.path.join(c, "i12_teste.dll"), '"%s"' % os.path.join(AQUI, "i12_teste.cs")]
        P.csc("i12_teste.cs", ed, c)
    L(""); L("3. desfazer")
    r, _ = P.py(APL, "--desfazer", "--copia", c)
    confere(r == 0 and all(P.md5(os.path.join(c, n)) == m0[n] for n in ARQS), "--desfazer código %d, md5 de volta ao original" % r)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
