# -*- coding: utf-8 -*-
# T26 b33 — PROVA fora do Unity do aplicar.py (jogo + teste), tudo em CÓPIA nova (pasta temporária): nada é gravado no projeto nem
# em tools/ue; a trava real não é tocada. UMA compilação por vez; recusa com tools/.PARAR_MEMORIA:
#   [ ! -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && python compilar.py
# Usa as funções do b19/provar.py (csc do editor 6000.3.25f1 e a lista do Unity em Library/Bee). Grava b33_fita/compilacao.txt e
# guarda em b33_fita/copia_b33/ os dois arquivos COM o b33 (para citar arquivo:linha):
#  1. aplicador: sem argumento/erro/dois modos -> 2; dono.txt de outro dono -> 3; --conferir 0; --aplicar 0; 2º --aplicar 3
#  2. b33 -> lote -> fotos; compila o Assembly-CSharp (CaudaFisica com o b33) e, contra ele, o t26_teste.cs (0 erros)
#  3. desfaz fotos -> lote -> b33 e confere os md5 com os do começo
import os, sys, io, shutil, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); PP = os.path.dirname(AQUI); B19 = os.path.join(PP, "b19")
sys.path.insert(0, B19)
import provar as P   # só funções e constantes; o main() dele não roda no import

B33 = os.path.join(AQUI, "aplicar.py"); LOTE = os.path.join(PP, "b20", "lote.py"); FOTOS = os.path.join(PP, "b23_fotos", "fotos.py")
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
L = P.L; confere = P.confere; T = "t26_teste.cs"; C = "CaudaFisica.cs"; md5 = P.md5
MD5_JOGO = "f93e3085d8fc8dc0fdf36a1a0d1e83a5"; MD5_TESTE = "d35f157f31c65a0fb646fc325f1b2ffa"


def main():
    L("T26 b33 — compilação e prova do aplicador (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    for n in sorted(P.ORIG): L("projeto: %s md5 %s" % (n, md5(P.ORIG[n])))
    L(""); L("1. aplicar.py em cópia")
    for a_ in ([], ["--aplcar"], ["--aplicar", "--conferir"], ["--copia"]):
        r, o = P.py(B33, *a_); confere(r == 2, "aplicar.py %s -> código %d, só mostra o uso, não grava" % (" ".join(a_) or "(sem argumento)", r))
    c = P.copia()
    for n, m_ in ((C, MD5_JOGO), (T, MD5_TESTE)):   # o projeto pode estar com outra rodada aplicada agora: a cópia parte dos originais guardados
        if md5(os.path.join(c, n)) != m_:
            g_ = os.path.join(PP, "b31_fita", "partida", n)
            confere(os.path.exists(g_) and md5(g_) == m_, "o projeto está com %s md5 %s (outra rodada aplicada agora): a cópia usa b31_fita/partida/%s (md5 %s)" % (n, md5(os.path.join(c, n)), n, m_))
            io.open(os.path.join(c, n), "wb").write(io.open(g_, "rb").read())
    m_ini = {n: md5(os.path.join(c, n)) for n in P.ORIG}; m0 = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("P05 — outra sessão — teste\n")
    r, o = P.py(B33, "--aplicar", "--copia", c)
    confere(r == 3 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m0, "dono.txt de outro dono: --aplicar RECUSADO (código %d), arquivos intactos" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("RODADA_b33 T26\n")
    r5, o5 = P.py(B33, "--conferir", "--copia", c); r6, o6 = P.py(B33, "--aplicar", "--copia", c); m_dep = (md5(os.path.join(c, C)), md5(os.path.join(c, T)))
    confere(r5 == 0 and r6 == 0 and m_dep[0] != m0[0] and m_dep[1] != m0[1], "cópia %s, dono.txt \"RODADA_b33 T26\": --conferir %d; --aplicar %d -> CaudaFisica md5 %s (era %s), teste md5 %s (era %s)" % (c, r5, r6, m_dep[0], m0[0], m_dep[1], m0[1]))
    if r5 != 0 or r6 != 0: L("        " + (o5 + o6)[:2500])
    if r6 == 0:
        d_ = os.path.join(AQUI, "copia_b33")
        if not os.path.isdir(d_): os.makedirs(d_)
        for n in (C, T): shutil.copyfile(os.path.join(c, n), os.path.join(d_, n))
        L("  guardados em b33_fita/copia_b33/: %s (md5 %s) e %s (md5 %s) — os dois COM o b33, para citar arquivo:linha" % (C, m_dep[0], T, m_dep[1]))
    r7, o7 = P.py(B33, "--aplicar", "--copia", c)
    confere(r7 == 3 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_dep, "2º --aplicar RECUSADO (código %d), arquivos intactos" % r7)
    os.remove(os.path.join(c, "dono.txt"))

    L(""); L("2. b33 -> lote -> fotos + COMPILAÇÃO fora do Unity (csc do editor 6000.3.25f1)")
    r3, o3 = P.py(LOTE, "--aplicar", "--copia", c); r4, o4 = (P.py(FOTOS, "--aplicar", "--copia", c) if r3 == 0 else (-1, ""))
    confere(r3 == 0, "por cima do b33: b20/lote.py --aplicar (%d); teste md5 %s" % (r3, md5(os.path.join(c, T))))
    confere(r4 == 0, "por cima do b33 + lote: b23_fotos/fotos.py --aplicar (%d) — COMBINA com as fotos: %s" % (r4, "sim" if r4 == 0 else "NÃO"))
    if r3 != 0 or r4 != 0: L("        " + (o3 + o4)[:1500])
    io.open(os.path.join(AQUI, "combina_fotos.txt"), "w", encoding="utf-8", newline="\n").write("sim\n" if r4 == 0 else "nao\n")
    if r6 == 0:
        troca = {"Assets/PipaVerse/Scripts/Pipa.cs": "Pipa.cs", "Assets/PipaVerse/Scripts/PipaParede.cs": "PipaParede.cs", "Assets/PipaVerse/Scripts/CaudaFisica.cs": "CaudaFisica.cs"}
        jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
        # a lista do Unity (Library/Bee) é a da última compilação DELE: um .cs apagado depois por outra sessão ainda está nela
        # (25/11 08:47: ClipesPipaNpc.cs, apagado pelo revert 1d0b8eaa5). Sai da lista, com aviso — se alguém ainda o usa, o csc acusa.
        some = [l for l in jogo if l.startswith('"Assets/') and l.endswith('.cs"') and not os.path.exists(os.path.join(P.P, l.strip('"')))]
        for l in some: L("  AVISO: %s está na lista do Unity mas NÃO existe no disco (apagado por outra sessão depois da última compilação do Unity): fora da compilação" % l.strip('"'))
        jogo = [l for l in jogo if l not in some]
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs novo no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
        L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
        if P.csc("Assembly-CSharp [Pipa e PipaParede do projeto + CaudaFisica com o b33]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
            ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.csc("t26_teste.cs [b33%s%s]" % (" + lote" if r3 == 0 else "", " + fotos" if r4 == 0 else ""), ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % os.path.join(c, T)], c)

    L(""); L("3. desfazer")
    d4, _ = (P.py(FOTOS, "--desfazer", "--copia", c) if r4 == 0 else (0, "")); d3, _ = (P.py(LOTE, "--desfazer", "--copia", c) if r3 == 0 else (0, ""))
    confere(d4 == 0 and d3 == 0 and (md5(os.path.join(c, C)), md5(os.path.join(c, T))) == m_dep, "desfazer fotos (%d) -> lote (%d): CaudaFisica e teste com o md5 do b33" % (d4, d3))
    d1, o1 = P.py(B33, "--desfazer", "--copia", c)
    confere(d1 == 0, "desfazer b33 (%d)" % d1)
    if d1 != 0: L("        " + o1[:900])
    for n in sorted(P.ORIG):
        m = md5(os.path.join(c, n)); confere(m == m_ini[n], "%s de volta: md5 %s = o do começo da cópia" % (n, m))
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()
