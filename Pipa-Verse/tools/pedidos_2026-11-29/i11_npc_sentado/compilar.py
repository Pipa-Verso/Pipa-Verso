# -*- coding: utf-8 -*-
# i11 (29/11/2026): prova fora do Unity, tudo em CÓPIA (pasta temporária nova): aplicador (conferir/aplicar/desfazer/trava) e
# compilação a seco (csc do editor 6000.3.25f1, lista do Unity em Library/Bee) do Assembly-CSharp com os 4 arquivos do i11.
# Grava compilacao.txt. Usar com a trava de compilação:
#   [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, shutil, tempfile, datetime
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(AQUI, "..", "..", "pedidos_2026-11-22", "t26_pipa_parede", "b19"))
import provar as P   # só as funções (csc, base, py, md5); o main() dele não roda no import

L = P.L; confere = P.confere; APL = os.path.join(AQUI, "aplicar.py")
ARQS = {"Morador.cs": "Morador.cs", "AssentoNpc.cs": "Mundo/AssentoNpc.cs", "VidaNpc.cs": "Mundo/VidaNpc.cs",
        "OcupanteCenario.cs": "GTA4/Populacao/OcupanteCenario.cs"}


def copia():
    c = tempfile.mkdtemp(prefix="i11_")
    for n, r in ARQS.items(): shutil.copyfile(os.path.join(P.SCR, r), os.path.join(c, n))
    return c


def main():
    if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
    L("i11 — prova do aplicador e compilação a seco em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    for n, r in ARQS.items(): L("projeto: %s md5 %s" % (r, P.md5(os.path.join(P.SCR, r))))
    L(""); L("1. aplicar.py")
    for a_ in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = P.py(APL, *a_); confere(r == 2, "aplicar.py %s -> código %d (só o uso)" % (" ".join(a_) or "(sem argumento)", r))
    c = copia(); m0 = {n: P.md5(os.path.join(c, n)) for n in ARQS}
    r, o = P.py(APL, "--conferir", "--copia", c)
    confere(r == 0 and all(P.md5(os.path.join(c, n)) == m0[n] for n in ARQS), "--conferir na cópia: código %d, nada gravado" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i08 — outra tarefa\n")
    r, _ = P.py(APL, "--aplicar", "--copia", c)
    confere(r == 3 and all(P.md5(os.path.join(c, n)) == m0[n] for n in ARQS), "dono.txt de outra tarefa: --aplicar RECUSADO (código %d)" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("i11 npc sentado\n")
    r, _ = P.py(APL, "--aplicar", "--copia", c)
    m1 = {n: P.md5(os.path.join(c, n)) for n in ARQS}
    confere(r == 0 and all(m1[n] == P.md5(os.path.join(AQUI, "novo", n)) for n in ARQS), "dono.txt i11: --aplicar código %d, arquivos = novo/" % r)
    r2, _ = P.py(APL, "--aplicar", "--copia", c)
    confere(r2 == 1, "2º --aplicar RECUSADO (código %d)" % r2)
    L(""); L("2. compilação (Assembly-CSharp com os 4 arquivos do i11)")
    troca = {"Assets/PipaVerse/Scripts/%s" % r: n for n, r in ARQS.items()}
    jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
    tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
    for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem
        if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
        for f_ in fs_:
            rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
            if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
    L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
    trocados = sum(1 for l in jogo if any(l.strip('"').replace("\\", "/") == os.path.join(c, n).replace("\\", "/") for n in ARQS))
    confere(trocados == len(ARQS), "os %d arquivos do i11 entraram no lugar dos do projeto (%d)" % (len(ARQS), trocados))
    P.csc("Assembly-CSharp [i11]", jogo, c)
    L(""); L("3. desfazer")
    r, _ = P.py(APL, "--desfazer", "--copia", c)
    confere(r == 0 and all(P.md5(os.path.join(c, n)) == m0[n] for n in ARQS), "--desfazer código %d, md5 de volta ao original" % r)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
